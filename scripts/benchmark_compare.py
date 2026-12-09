#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Render BenchmarkDotNet Full JSON summaries and optional baseline regression diffs."""
from __future__ import annotations

import argparse
from dataclasses import dataclass
import json
from pathlib import Path
import sys


@dataclass(frozen=True)
class BenchmarkEntry:
    """Normalized performance observation parsed from a BenchmarkDotNet Full JSON report."""

    name: str
    mean_ns: float | None
    error_ns: float | None
    stddev_ns: float | None
    allocated_bytes: int | None


def discover_reports(paths: list[Path]) -> list[Path]:
    """Expand directories and explicit JSON files into a sorted, deduplicated report list."""
    reports: set[Path] = set()
    for raw in paths:
        if raw.is_file():
            reports.add(raw.resolve())
        elif raw.is_dir():
            for match in raw.rglob("*-report-full.json"):
                if match.is_file():
                    reports.add(match.resolve())
    return sorted(reports)


def build_display_name(raw_benchmark: dict) -> str:
    """Build a stable, readable benchmark identifier preserving parameters."""
    full_name = raw_benchmark.get("FullName")
    if isinstance(full_name, str) and full_name.strip():
        return full_name.strip()

    type_name = str(raw_benchmark.get("Type") or "").strip()
    method_name = str(raw_benchmark.get("Method") or "").strip()
    parameters = str(raw_benchmark.get("Parameters") or "").strip()
    base = ".".join(part for part in (type_name, method_name) if part) or "UnknownBenchmark"
    return f"{base} [{parameters}]" if parameters else base


def load_entries(report_paths: list[Path]) -> dict[str, BenchmarkEntry]:
    """Load BenchmarkDotNet Full JSON reports keyed by normalized benchmark name."""
    entries: dict[str, BenchmarkEntry] = {}
    for path in report_paths:
        payload = json.loads(path.read_text(encoding="utf-8-sig"))
        for raw in payload.get("Benchmarks") or []:
            if not isinstance(raw, dict):
                continue
            name = build_display_name(raw)
            stats = raw.get("Statistics") if isinstance(raw.get("Statistics"), dict) else {}
            memory = raw.get("Memory") if isinstance(raw.get("Memory"), dict) else {}
            mean_ns = _to_float(stats.get("Mean"))
            error_ns = _to_float(stats.get("StandardError"))
            stddev_ns = _to_float(stats.get("StandardDeviation"))
            allocated = _to_int(memory.get("BytesAllocatedPerOperation"))
            entries[name] = BenchmarkEntry(
                name=name,
                mean_ns=mean_ns,
                error_ns=error_ns,
                stddev_ns=stddev_ns,
                allocated_bytes=allocated,
            )
    return entries


def _to_float(value: object) -> float | None:
    if isinstance(value, (int, float)) and not isinstance(value, bool):
        return float(value)
    return None


def _to_int(value: object) -> int | None:
    if isinstance(value, bool):
        return None
    if isinstance(value, int):
        return value
    if isinstance(value, float):
        return int(round(value))
    return None


def format_duration_ns(value: float | None) -> str:
    """Format nanoseconds using human-readable units."""
    if value is None:
        return "N/A"
    abs_val = abs(value)
    if abs_val >= 1_000_000_000.0:
        return f"{value / 1_000_000_000.0:.2f} s"
    if abs_val >= 1_000_000.0:
        return f"{value / 1_000_000.0:.2f} ms"
    if abs_val >= 1_000.0:
        return f"{value / 1_000.0:.2f} us"
    return f"{value:.2f} ns"


def format_bytes(value: int | None) -> str:
    """Format allocation counts using human-readable binary units."""
    if value is None:
        return "N/A"
    abs_val = abs(value)
    if abs_val >= 1024 * 1024:
        return f"{value / (1024 * 1024):.2f} MB"
    if abs_val >= 1024:
        return f"{value / 1024:.2f} KB"
    return f"{value} B"


def format_signed_bytes(delta: int | None) -> str:
    """Format byte deltas with an explicit leading sign when non-zero."""
    if delta is None:
        return "N/A"
    if delta == 0:
        return "0 B"
    prefix = "+" if delta > 0 else "-"
    return f"{prefix}{format_bytes(abs(delta))}"


def render_summary(entries: dict[str, BenchmarkEntry], title: str) -> str:
    """Render a standalone Markdown summary table."""
    lines = [
        f"## {title}",
        "",
        "| Benchmark | Mean | Error | StdDev | Allocated |",
        "| --- | ---: | ---: | ---: | ---: |",
    ]
    for name in sorted(entries):
        entry = entries[name]
        lines.append(
            f"| `{entry.name}` | {format_duration_ns(entry.mean_ns)} | "
            f"{format_duration_ns(entry.error_ns)} | {format_duration_ns(entry.stddev_ns)} | "
            f"{format_bytes(entry.allocated_bytes)} |"
        )
    return "\n".join(lines) + "\n"


def render_comparison(
    current: dict[str, BenchmarkEntry],
    baseline: dict[str, BenchmarkEntry],
    title: str,
    mean_threshold_pct: float,
    alloc_threshold_bytes: int,
) -> tuple[str, int]:
    """Compare current benchmarks against a baseline and return (markdown, regression_count)."""
    lines = [
        f"## {title}",
        "",
        "| Benchmark | Baseline Mean | Current Mean | Mean Δ | Baseline Alloc | Current Alloc | Alloc Δ | Status |",
        "| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |",
    ]
    regressions = 0
    all_names = sorted(set(current) | set(baseline))

    for name in all_names:
        curr = current.get(name)
        base = baseline.get(name)
        if curr is None and base is not None:
            lines.append(
                f"| `{name}` | {format_duration_ns(base.mean_ns)} | N/A | N/A | "
                f"{format_bytes(base.allocated_bytes)} | N/A | N/A | REMOVED |"
            )
            continue
        if curr is not None and base is None:
            lines.append(
                f"| `{name}` | N/A | {format_duration_ns(curr.mean_ns)} | N/A | "
                f"N/A | {format_bytes(curr.allocated_bytes)} | N/A | NEW |"
            )
            continue

        assert curr is not None and base is not None
        mean_delta_pct: float | None = None
        if base.mean_ns is not None and base.mean_ns > 0 and curr.mean_ns is not None:
            mean_delta_pct = ((curr.mean_ns - base.mean_ns) / base.mean_ns) * 100.0

        alloc_delta: int | None = None
        if base.allocated_bytes is not None and curr.allocated_bytes is not None:
            alloc_delta = curr.allocated_bytes - base.allocated_bytes

        mean_regressed = mean_delta_pct is not None and mean_delta_pct > mean_threshold_pct
        alloc_regressed = alloc_delta is not None and alloc_delta > alloc_threshold_bytes
        mean_improved = mean_delta_pct is not None and mean_delta_pct < -mean_threshold_pct
        alloc_improved = alloc_delta is not None and alloc_delta < -alloc_threshold_bytes

        if mean_regressed or alloc_regressed:
            status = "REGRESSION"
            regressions += 1
        elif mean_improved or alloc_improved:
            status = "IMPROVED"
        else:
            status = "OK"

        mean_delta_text = f"{mean_delta_pct:+.2f}%" if mean_delta_pct is not None else "N/A"
        lines.append(
            f"| `{name}` | {format_duration_ns(base.mean_ns)} | {format_duration_ns(curr.mean_ns)} | "
            f"{mean_delta_text} | {format_bytes(base.allocated_bytes)} | "
            f"{format_bytes(curr.allocated_bytes)} | {format_signed_bytes(alloc_delta)} | {status} |"
        )

    return "\n".join(lines) + "\n", regressions


def parse_args(argv: list[str] | None = None) -> argparse.Namespace:
    """Parse CLI arguments."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "inputs",
        nargs="+",
        type=Path,
        help="BenchmarkDotNet Full JSON report files or artifact directories.",
    )
    parser.add_argument(
        "--baseline",
        type=Path,
        default=None,
        help="Optional baseline Full JSON file or directory for regression comparison.",
    )
    parser.add_argument(
        "--title",
        default="BenchmarkDotNet Summary",
        help="Markdown heading title.",
    )
    parser.add_argument(
        "--output",
        type=Path,
        default=None,
        help="Optional output file path to write the rendered Markdown report.",
    )
    parser.add_argument(
        "--mean-threshold",
        type=float,
        default=15.0,
        help="Mean latency regression threshold percentage (default: 15.0).",
    )
    parser.add_argument(
        "--alloc-threshold",
        type=int,
        default=0,
        help="Allocated bytes regression threshold in bytes (default: 0).",
    )
    parser.add_argument(
        "--fail-on-regression",
        action="store_true",
        help="Exit with code 1 when any benchmark exceeds regression thresholds.",
    )
    return parser.parse_args(argv)


def main(argv: list[str] | None = None) -> int:
    """CLI entrypoint."""
    args = parse_args(argv)
    current_reports = discover_reports(args.inputs)
    if not current_reports:
        print("No BenchmarkDotNet Full JSON reports (*-report-full.json) found.", file=sys.stderr)
        return 2

    current_entries = load_entries(current_reports)
    if not current_entries:
        print("BenchmarkDotNet Full JSON reports contained no benchmark entries.", file=sys.stderr)
        return 2

    regressions = 0
    if args.baseline is not None:
        baseline_reports = discover_reports([args.baseline])
        if not baseline_reports:
            print(f"No baseline Full JSON reports found under: {args.baseline}", file=sys.stderr)
            return 2
        baseline_entries = load_entries(baseline_reports)
        markdown, regressions = render_comparison(
            current_entries,
            baseline_entries,
            title=args.title,
            mean_threshold_pct=args.mean_threshold,
            alloc_threshold_bytes=args.alloc_threshold,
        )
    else:
        markdown = render_summary(current_entries, title=args.title)

    if args.output is not None:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(markdown, encoding="utf-8")

    sys.stdout.write(markdown)
    if args.fail_on_regression and regressions > 0:
        print(f"Detected {regressions} benchmark regression(s).", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
