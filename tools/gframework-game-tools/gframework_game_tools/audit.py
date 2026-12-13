# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Isolated Linux Xvfb UI readability audit capture, manifest verification, and Markdown report rendering."""
from __future__ import annotations

from collections.abc import Callable
import json
from pathlib import Path
import sys
from typing import Any

from . import development
from .toolchain import ToolError


def render_audit_markdown(
    manifest: dict[str, Any],
    *,
    title: str = "UI Readability Audit Report",
    out_dir: Path | None = None,
    metadata_columns: tuple[tuple[str, str], ...] = (),
) -> str:
    """Render a unified UiAuditManifest (schemaVersion 1, camelCase) to Markdown."""
    overall = "PASS" if manifest.get("overallPass") else "FAIL"
    lines = [
        f"# {title}",
        "",
        f"- Resolution: `{manifest.get('resolution', 'unknown')}`",
        f"- Generated (UTC): `{manifest.get('generatedAtUtc', '')}`",
        f"- Overall Pass: `{overall}`",
        f"- Errors: `{manifest.get('totalErrors', 0)}` | Warnings: `{manifest.get('totalWarnings', 0)}`",
    ]
    if out_dir is not None:
        lines.append(f"- Artifact Directory: `{out_dir}`")

    extra_headers = [header for header, _ in metadata_columns]
    headers = [
        "Screen",
        "Size",
        "Bytes",
        "Non-Blank",
        "HUD%",
        "Controls",
        "Overlaps",
        "Clips",
        "Trunc",
        "Unloc",
        "SmallBtn",
        "Contrast(min/mean)",
        *extra_headers,
        "Issues(E/W)",
    ]
    align = ["---", "---", "---:", ":---:", "---:", "---:", "---:", "---:", "---:", "---:", "---:", "---:", *(["---"] * len(extra_headers)), "---:"]
    lines.extend([
        "",
        "## Screen Readability Summary",
        "",
        "| " + " | ".join(headers) + " |",
        "| " + " | ".join(align) + " |",
    ])

    screens = manifest.get("screens", [])
    for screen in screens:
        contrast = screen.get("contrast") or {}
        c_min = float(contrast.get("minContrastRatio", 0.0))
        c_mean = float(contrast.get("meanContrastRatio", 0.0))
        issues = screen.get("issues") or []
        errs = sum(1 for item in issues if str(item.get("severity", "")).lower() == "error")
        warns = len(issues) - errs
        meta = screen.get("metadata") or {}
        extra_cells = [str(meta.get(key, "")) for _, key in metadata_columns]
        row = [
            f"`{screen.get('fileName') or screen.get('screenId', '')}`",
            f"{screen.get('width', 0)}x{screen.get('height', 0)}",
            str(screen.get("fileSizeBytes", 0)),
            "OK" if screen.get("isNonBlank") else "BLANK",
            f"{float(screen.get('hudCoveragePercent', 0.0)):.1f}%",
            str(screen.get("visibleControls", 0)),
            str(screen.get("overlapCount", 0)),
            str(screen.get("viewportClipCount", 0)),
            str(screen.get("labelTruncationCount", 0)),
            str(screen.get("unlocalizedKeyCount", 0)),
            str(screen.get("smallButtonCount", 0)),
            f"{c_min:.2f} / {c_mean:.2f}",
            *extra_cells,
            f"{errs} / {warns}",
        ]
        lines.append("| " + " | ".join(row) + " |")

    lines.extend(["", "## Detailed Findings", ""])
    any_findings = False
    for screen in screens:
        issues = screen.get("issues") or []
        if not issues:
            continue
        any_findings = True
        heading = screen.get("screenId", "screen")
        screen_title = screen.get("title")
        if screen_title and screen_title != heading:
            lines.append(f"### `{heading}` — {screen_title}")
        else:
            lines.append(f"### `{heading}`")
        for item in issues[:25]:
            sev = str(item.get("severity", "warning")).upper()
            cat = item.get("category", "issue")
            node = item.get("nodePath", "")
            msg = item.get("message", "")
            lines.append(f"- **[{sev}]** `{cat}` (`{node}`): {msg}")
        if len(issues) > 25:
            lines.append(f"- ... and {len(issues) - 25} more findings")
        lines.append("")

    if not any_findings:
        lines.append("No readability errors or warnings detected across all captured screens.")
        lines.append("")

    return "\n".join(lines)


def verify_and_render_manifest(
    out_dir: Path,
    expected_pngs: tuple[str, ...],
    *,
    title: str = "UI Readability Audit Report",
    metadata_columns: tuple[tuple[str, str], ...] = (),
    fail_on_errors: bool = True,
) -> dict[str, Any]:
    """Validate audit_manifest.json and expected PNG outputs, write audit-report.md, and check pass status."""
    manifest_path = out_dir / "audit_manifest.json"
    if not manifest_path.is_file():
        raise ToolError(f"Missing UI audit manifest: {manifest_path}")

    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    missing = [
        name for name in expected_pngs
        if not (out_dir / name).is_file() or (out_dir / name).stat().st_size <= 0
    ]
    if missing:
        raise ToolError(f"Missing or empty UI audit PNG(s) in {out_dir}: {', '.join(missing)}")

    report_path = out_dir / "audit-report.md"
    report_path.write_text(
        render_audit_markdown(manifest, title=title, out_dir=out_dir, metadata_columns=metadata_columns),
        encoding="utf-8",
    )

    screens = manifest.get("screens") or []
    blank_count = sum(1 for item in screens if not item.get("isNonBlank"))
    total_errors = int(manifest.get("totalErrors", 0))
    total_warnings = int(manifest.get("totalWarnings", 0))
    summary = {
        "resolution": manifest.get("resolution"),
        "overall_pass": bool(manifest.get("overallPass")),
        "screens": len(screens),
        "blank_screens": blank_count,
        "total_errors": total_errors,
        "total_warnings": total_warnings,
        "manifest": str(manifest_path),
        "report": str(report_path),
    }
    print(json.dumps(summary, ensure_ascii=False, indent=2))

    if blank_count > 0:
        raise ToolError(f"UI audit detected {blank_count} blank screen(s) in {out_dir}. See {report_path}")
    if fail_on_errors and (total_errors > 0 or not manifest.get("overallPass")):
        raise ToolError(f"UI readability audit failed with {total_errors} error(s). See {report_path}")
    return manifest


def run_ui_audit(
    binary: Path,
    environment: dict[str, str],
    *,
    root: Path,
    game_dir: Path,
    resolution: str,
    out_dir: Path,
    timeout: int,
    expected_pngs: tuple[str, ...],
    capture_flag: str = "--newbie-audit-capture",
    title: str = "UI Readability Audit Report",
    metadata_columns: tuple[tuple[str, str], ...] = (),
    fail_on_errors: bool = True,
    execute_fn: Callable,
    before_capture_fn: Callable[[], None] | None = None,
) -> dict[str, Any]:
    """Capture UI audit screens inside an isolated Linux Xvfb display and render audit-report.md."""
    if not sys.platform.startswith("linux"):
        raise ToolError("Non-intrusive isolated Xvfb ui-audit requires Linux with xvfb-run.")

    development.parse_resolution(resolution)
    resolved_out = out_dir.expanduser()
    if not resolved_out.is_absolute():
        resolved_out = (root / resolved_out).resolve()
    else:
        resolved_out = resolved_out.resolve()
    resolved_out.mkdir(parents=True, exist_ok=True)

    if before_capture_fn is not None:
        before_capture_fn()

    development.run_isolated_capture(
        binary,
        environment,
        resolution,
        [capture_flag, str(resolved_out)],
        timeout,
        game=game_dir,
        execute=execute_fn,
    )
    return verify_and_render_manifest(
        resolved_out,
        expected_pngs,
        title=title,
        metadata_columns=metadata_columns,
        fail_on_errors=fail_on_errors,
    )
