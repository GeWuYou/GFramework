#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Merge Cobertura XML coverage reports across test projects and render a concise summary."""
from __future__ import annotations

import argparse
from collections import defaultdict
import json
import os
from pathlib import Path
import posixpath
import re
import sys
import xml.etree.ElementTree as ET

REPO_ROOT = Path(__file__).resolve().parent.parent
CONDITION_RE = re.compile(r"\((\d+)/(\d+)\)")
EXCLUDED_ASSEMBLY_NAMES = {"GFramework.Tests.Common"}


def is_excluded_assembly(name: str) -> bool:
    return (
        not name
        or name in EXCLUDED_ASSEMBLY_NAMES
        or name.endswith(".Tests")
        or name.startswith("Fixture")
    )


def discover_cobertura_files(results_dir: Path) -> list[Path]:
    """Find unique Cobertura reports while skipping VSTest's duplicated In/<host>/ mirror."""
    if not results_dir.is_dir():
        return []
    discovered = []
    for path in sorted(results_dir.rglob("coverage.cobertura.xml")):
        try:
            rel_parts = path.relative_to(results_dir).parts
        except ValueError:
            rel_parts = path.parts
        if "In" in rel_parts:
            continue
        discovered.append(path)
    return discovered


def normalize_source_path(sources: list[str], filename: str, repo_root: Path) -> str:
    """Resolve Coverlet source/filename pairs into a stable repo-relative POSIX path."""
    raw = filename.replace("\\", "/")
    if sources:
        base = sources[0].replace("\\", "/")
        if not posixpath.isabs(raw):
            raw = posixpath.normpath(posixpath.join(base, raw))
        else:
            raw = posixpath.normpath(raw)
    else:
        raw = posixpath.normpath(raw)

    root_posix = repo_root.resolve().as_posix().rstrip("/") + "/"
    if raw.startswith(root_posix):
        return raw[len(root_posix):]
    if raw.startswith("/") and root_posix.lstrip("/") in raw:
        idx = raw.find(root_posix.lstrip("/"))
        return raw[idx + len(root_posix.lstrip("/")):]
    return raw.lstrip("/")


def is_generated_build_file(rel_path: str) -> bool:
    parts = rel_path.split("/")
    return "obj" in parts or "bin" in parts


def merge_cobertura(files: list[Path], repo_root: Path = REPO_ROOT) -> dict:
    """Merge line and branch hits across all Cobertura XML files without double-counting."""
    file_lines: dict[str, dict[str, dict[int, int]]] = defaultdict(lambda: defaultdict(dict))
    file_branches: dict[str, dict[str, dict[int, tuple[int, int]]]] = defaultdict(lambda: defaultdict(dict))

    for report_file in files:
        root = ET.parse(report_file).getroot()
        sources = [elem.text for elem in root.findall(".//source") if elem.text]
        for package in root.findall(".//package"):
            assembly = (package.get("name") or "").strip()
            if is_excluded_assembly(assembly):
                continue
            for cls in package.findall(".//class"):
                rel_path = normalize_source_path(sources, cls.get("filename") or "", repo_root)
                if not rel_path or is_generated_build_file(rel_path):
                    continue
                for line in cls.findall(".//line"):
                    number_text = line.get("number")
                    if not number_text:
                        continue
                    line_no = int(number_text)
                    hits = int(line.get("hits", "0"))
                    existing = file_lines[assembly][rel_path].get(line_no, 0)
                    file_lines[assembly][rel_path][line_no] = max(existing, hits)
                    if (line.get("branch") or "").lower() == "true":
                        match = CONDITION_RE.search(line.get("condition-coverage") or "")
                        if match:
                            covered, total = int(match.group(1)), int(match.group(2))
                            prev_cov, prev_tot = file_branches[assembly][rel_path].get(line_no, (0, total))
                            file_branches[assembly][rel_path][line_no] = (
                                max(prev_cov, covered),
                                max(prev_tot, total),
                            )

    assemblies = []
    total_lines_covered = 0
    total_lines = 0
    total_branches_covered = 0
    total_branches = 0

    for assembly in sorted(file_lines):
        line_covered = sum(1 for f in file_lines[assembly].values() for h in f.values() if h > 0)
        line_total = sum(len(f) for f in file_lines[assembly].values())
        branch_covered = sum(v[0] for f in file_branches[assembly].values() for v in f.values())
        branch_total = sum(v[1] for f in file_branches[assembly].values() for v in f.values())
        if line_total == 0:
            continue
        total_lines_covered += line_covered
        total_lines += line_total
        total_branches_covered += branch_covered
        total_branches += branch_total
        assemblies.append({
            "assembly": assembly,
            "lines_covered": line_covered,
            "lines_total": line_total,
            "line_rate": round(line_covered / line_total * 100.0, 2),
            "branches_covered": branch_covered,
            "branches_total": branch_total,
            "branch_rate": round(branch_covered / branch_total * 100.0, 2) if branch_total else 0.0,
        })

    return {
        "schema_version": 1,
        "files_merged": len(files),
        "assemblies": assemblies,
        "total": {
            "lines_covered": total_lines_covered,
            "lines_total": total_lines,
            "line_rate": round(total_lines_covered / total_lines * 100.0, 2) if total_lines else 0.0,
            "branches_covered": total_branches_covered,
            "branches_total": total_branches,
            "branch_rate": round(total_branches_covered / total_branches * 100.0, 2) if total_branches else 0.0,
        },
    }


def render_markdown(summary: dict) -> str:
    lines = [
        "## .NET Code Coverage Summary",
        "",
        "| Assembly | Line % | Lines | Branch % | Branches |",
        "| --- | ---: | ---: | ---: | ---: |",
    ]
    for item in summary["assemblies"]:
        lines.append(
            f"| `{item['assembly']}` | {item['line_rate']:.2f}% | "
            f"{item['lines_covered']} / {item['lines_total']} | "
            f"{item['branch_rate']:.2f}% | "
            f"{item['branches_covered']} / {item['branches_total']} |"
        )
    tot = summary["total"]
    lines.append(
        f"| **Total ({summary['files_merged']} reports)** | **{tot['line_rate']:.2f}%** | "
        f"**{tot['lines_covered']} / {tot['lines_total']}** | "
        f"**{tot['branch_rate']:.2f}%** | "
        f"**{tot['branches_covered']} / {tot['branches_total']}** |"
    )
    lines.append("")
    return "\n".join(lines)


def generate_report(
    results_dir: Path,
    *,
    repo_root: Path = REPO_ROOT,
    output_path: Path | None = None,
    summary_file: Path | None = None,
    json_output: Path | None = None,
    min_line: float | None = None,
) -> tuple[dict | None, int]:
    files = discover_cobertura_files(results_dir)
    if not files:
        print(f"No Cobertura coverage files found under {results_dir}")
        return None, 0
    summary = merge_cobertura(files, repo_root=repo_root)
    markdown = render_markdown(summary)
    print(markdown, flush=True)
    if output_path is not None:
        output_path.parent.mkdir(parents=True, exist_ok=True)
        output_path.write_text(markdown, encoding="utf-8")
    if summary_file is not None:
        with summary_file.open("a", encoding="utf-8") as handle:
            handle.write("\n" + markdown)
    if json_output is not None:
        json_output.parent.mkdir(parents=True, exist_ok=True)
        json_output.write_text(json.dumps(summary, indent=2) + "\n", encoding="utf-8")
    if min_line is not None and summary["total"]["line_rate"] < min_line:
        print(
            f"Line coverage {summary['total']['line_rate']:.2f}% is below threshold {min_line:.2f}%",
            file=sys.stderr,
        )
        return summary, 1
    return summary, 0


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("results_dir", nargs="?", type=Path, default=Path("TestResults"))
    parser.add_argument("--repo-root", type=Path, default=REPO_ROOT)
    parser.add_argument("--output", type=Path, default=None)
    parser.add_argument("--summary-file", type=Path, default=None)
    parser.add_argument("--json-output", type=Path, default=None)
    parser.add_argument("--min-line", type=float, default=None)
    args = parser.parse_args()
    summary_file = args.summary_file
    if summary_file is None and os.environ.get("GITHUB_STEP_SUMMARY"):
        summary_file = Path(os.environ["GITHUB_STEP_SUMMARY"])
    _, code = generate_report(
        args.results_dir,
        repo_root=args.repo_root,
        output_path=args.output,
        summary_file=summary_file,
        json_output=args.json_output,
        min_line=args.min_line,
    )
    return code


if __name__ == "__main__":
    raise SystemExit(main())
