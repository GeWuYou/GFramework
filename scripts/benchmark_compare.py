#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Render BenchmarkDotNet Full JSON summaries and optional baseline regression diffs."""
from __future__ import annotations

import argparse
from dataclasses import dataclass
import json
import math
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


def _load_raw_entries(report_paths: list[Path]) -> list[tuple[str, dict]]:
    raw_items: list[tuple[str, dict]] = []
    for path in report_paths:
        payload = json.loads(path.read_text(encoding="utf-8-sig"))
        for raw in payload.get("Benchmarks") or []:
            if not isinstance(raw, dict):
                continue
            raw_items.append((build_display_name(raw), raw))
    return raw_items


def _duplicate_base_names(*raw_groups: list[tuple[str, dict]]) -> set[str]:
    duplicates: set[str] = set()
    for group in raw_groups:
        counts: dict[str, int] = {}
        for base_name, _ in group:
            counts[base_name] = counts.get(base_name, 0) + 1
        duplicates.update(name for name, count in counts.items() if count > 1)
    return duplicates


def _build_entries(
    raw_items: list[tuple[str, dict]],
    qualified_names: set[str],
) -> dict[str, BenchmarkEntry]:
    entries: dict[str, BenchmarkEntry] = {}
    for base_name, raw in raw_items:
        key = base_name
        if base_name in qualified_names:
            display_info = str(raw.get("DisplayInfo") or "").strip()
            job_label = str(raw.get("Job") or "").strip()
            qualifier = display_info or job_label
            if qualifier:
                key = f"{base_name} [{qualifier}]" if qualifier != base_name else base_name
        if key in entries:
            raise ValueError(
                f"Duplicate benchmark key '{key}' detected across loaded reports; "
                "cannot disambiguate observations safely."
            )
        stats = raw.get("Statistics") if isinstance(raw.get("Statistics"), dict) else {}
        memory = raw.get("Memory") if isinstance(raw.get("Memory"), dict) else {}
        mean_ns = _to_float(stats.get("Mean"))
        error_ns = _to_float(stats.get("StandardError"))
        stddev_ns = _to_float(stats.get("StandardDeviation"))
        allocated = _to_int(memory.get("BytesAllocatedPerOperation"))
        entries[key] = BenchmarkEntry(
            name=key,
            mean_ns=mean_ns,
            error_ns=error_ns,
            stddev_ns=stddev_ns,
            allocated_bytes=allocated,
        )
    return entries


def load_entries(report_paths: list[Path]) -> dict[str, BenchmarkEntry]:
    """Load BenchmarkDotNet Full JSON reports keyed by stable benchmark name without silent overwrites."""
    raw_items = _load_raw_entries(report_paths)
    return _build_entries(raw_items, _duplicate_base_names(raw_items))


def _to_float(value: object) -> float | None:
    if isinstance(value, (int, float)) and not isinstance(value, bool):
        number = float(value)
        return number if math.isfinite(number) else None
    return None


def _to_int(value: object) -> int | None:
    if isinstance(value, bool):
        return None
    if isinstance(value, int):
        return value
    if isinstance(value, float) and math.isfinite(value):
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


def render_summary(entries: dict[str, BenchmarkEntry], title: str) -> tuple[str, int]:
    """Render a standalone Markdown summary table and return (markdown, failed_count)."""
    lines = [
        f"## {title}",
        "",
        "| Benchmark | Mean | Error | StdDev | Allocated | Status |",
        "| --- | ---: | ---: | ---: | ---: | --- |",
    ]
    failed = 0
    for name in sorted(entries):
        entry = entries[name]
        if entry.mean_ns is None:
            status = "FAILED"
            failed += 1
        else:
            status = "OK"
        lines.append(
            f"| `{entry.name}` | {format_duration_ns(entry.mean_ns)} | "
            f"{format_duration_ns(entry.error_ns)} | {format_duration_ns(entry.stddev_ns)} | "
            f"{format_bytes(entry.allocated_bytes)} | {status} |"
        )
    return "\n".join(lines) + "\n", failed


def render_comparison(
    current: dict[str, BenchmarkEntry],
    baseline: dict[str, BenchmarkEntry],
    title: str,
    mean_threshold_pct: float,
    alloc_threshold_bytes: int,
) -> tuple[str, int, int, int]:
    """Compare current benchmarks against a baseline and return (markdown, regressions, incomplete, failed)."""
    lines = [
        f"## {title}",
        "",
        "| Benchmark | Baseline Mean | Current Mean | Mean Δ | Baseline Alloc | Current Alloc | Alloc Δ | Status |",
        "| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |",
    ]
    regressions = 0
    incomplete = 0
    failed = 0
    all_names = sorted(set(current) | set(baseline))

    for name in all_names:
        curr = current.get(name)
        base = baseline.get(name)
        if curr is None and base is not None:
            if base.mean_ns is None:
                status = "FAILED"
                failed += 1
            else:
                status = "REMOVED"
            lines.append(
                f"| `{name}` | {format_duration_ns(base.mean_ns)} | N/A | N/A | "
                f"{format_bytes(base.allocated_bytes)} | N/A | N/A | {status} |"
            )
            continue
        if curr is not None and base is None:
            if curr.mean_ns is None:
                status = "FAILED"
                failed += 1
            else:
                status = "NEW"
            lines.append(
                f"| `{name}` | N/A | {format_duration_ns(curr.mean_ns)} | N/A | "
                f"N/A | {format_bytes(curr.allocated_bytes)} | N/A | {status} |"
            )
            continue

        assert curr is not None and base is not None
        alloc_delta: int | None = None
        if base.allocated_bytes is not None and curr.allocated_bytes is not None:
            alloc_delta = curr.allocated_bytes - base.allocated_bytes

        if base.mean_ns is None or curr.mean_ns is None:
            status = "FAILED"
            failed += 1
            mean_delta_text = "N/A"
        else:
            mean_delta_pct: float | None = None
            if base.mean_ns > 0:
                mean_delta_pct = ((curr.mean_ns - base.mean_ns) / base.mean_ns) * 100.0
            elif base.mean_ns == 0 and curr.mean_ns == 0:
                mean_delta_pct = 0.0

            mean_regressed = mean_delta_pct is not None and mean_delta_pct > mean_threshold_pct
            alloc_regressed = alloc_delta is not None and alloc_delta > alloc_threshold_bytes
            mean_improved = mean_delta_pct is not None and mean_delta_pct < -mean_threshold_pct
            alloc_improved = alloc_delta is not None and alloc_delta < -alloc_threshold_bytes
            one_sided_alloc = (base.allocated_bytes is None) != (curr.allocated_bytes is None)

            if mean_regressed or alloc_regressed:
                status = "REGRESSION"
                regressions += 1
            elif mean_delta_pct is None or one_sided_alloc:
                status = "INCOMPLETE"
                incomplete += 1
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

    return "\n".join(lines) + "\n", regressions, incomplete, failed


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

    current_raw = _load_raw_entries(current_reports)
    if not current_raw:
        print("BenchmarkDotNet Full JSON reports contained no benchmark entries.", file=sys.stderr)
        return 2

    regressions = 0
    incomplete = 0
    failed_measurements = 0
    if args.baseline is not None:
        baseline_reports = discover_reports([args.baseline])
        if not baseline_reports:
            print(f"No baseline Full JSON reports found under: {args.baseline}", file=sys.stderr)
            return 2
        baseline_raw = _load_raw_entries(baseline_reports)
        if not baseline_raw:
            print(f"Baseline Full JSON reports contained no benchmark entries: {args.baseline}", file=sys.stderr)
            return 2
        qualified_names = _duplicate_base_names(current_raw, baseline_raw)
        try:
            current_entries = _build_entries(current_raw, qualified_names)
            baseline_entries = _build_entries(baseline_raw, qualified_names)
        except ValueError as error:
            print(str(error), file=sys.stderr)
            return 2
        markdown, regressions, incomplete, failed_measurements = render_comparison(
            current_entries,
            baseline_entries,
            title=args.title,
            mean_threshold_pct=args.mean_threshold,
            alloc_threshold_bytes=args.alloc_threshold,
        )
    else:
        try:
            current_entries = _build_entries(current_raw, _duplicate_base_names(current_raw))
        except ValueError as error:
            print(str(error), file=sys.stderr)
            return 2
        markdown, failed_measurements = render_summary(current_entries, title=args.title)

    if args.output is not None:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(markdown, encoding="utf-8")

    sys.stdout.write(markdown)
    if failed_measurements > 0:
        print(f"Detected {failed_measurements} benchmark(s) without valid timing measurements.", file=sys.stderr)
        return 1
    if incomplete > 0:
        print(f"Detected {incomplete} benchmark comparison(s) with incomplete measurements.", file=sys.stderr)
        if args.fail_on_regression:
            return 1
    if args.fail_on_regression and regressions > 0:
        print(f"Detected {regressions} benchmark regression(s).", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
