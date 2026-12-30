#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Validate GFramework repository documentation, AGENTS.md budgets, and SSoT facts."""
from __future__ import annotations

import argparse
import json
import os
from pathlib import Path
import re
import sys

REPO_ROOT = Path(__file__).resolve().parent.parent
TOOLS_ROOT = REPO_ROOT / "tools" / "gframework-game-tools"
if str(TOOLS_ROOT) not in sys.path:
    sys.path.insert(0, str(TOOLS_ROOT))

from gframework_game_tools import docs_gate  # noqa: E402

SKIP_DIR_NAMES: frozenset[str] = frozenset({
    ".git",
    ".worktrees",
    ".local",
    ".idea",
    "node_modules",
    "bin",
    "obj",
    "ai-libs",
    "third-party-licenses",
    "artifacts",
    "TestResults",
    "BenchmarkDotNet.Artifacts",
    "dist",
    "cache",
})

REPO_SKIP_SEGMENTS: tuple[str, ...] = (
    *docs_gate.DEFAULT_SKIP_DIR_SEGMENTS,
    "/.ai/",
    "/.worktrees/",
    "/ai-libs/",
    "/third-party-licenses/",
    "/TestResults/",
    "/BenchmarkDotNet.Artifacts/",
    "/.idea/",
)

_ANALYZER_RULE_RE = re.compile(r"^\s*(GF_[A-Za-z0-9_]+)\s*\|")
_CODEFIX_CLASS_RE = re.compile(r"\bclass\s+\w+\s*:\s*CodeFixProvider\b")
_RULE_COUNT_CLAIM_PATTERNS: tuple[re.Pattern[str], ...] = (
    re.compile(r"\b(\d+)\s+(?:normalized\s+)?`?GF_\*`?\s+(?:rules?|diagnostics?)\b", re.IGNORECASE),
    re.compile(r"(\d+)\s*条(?:统一)?\s*(?:`?GF_\*`?\s*规则|诊断\s*ID)"),
)
_CODEFIX_COUNT_CLAIM_PATTERNS: tuple[re.Pattern[str], ...] = (
    re.compile(r"\b(\d+)\s+(?:built-in\s+)?(?:Roslyn\s+)?CodeFix(?:es)?\b"),
    re.compile(r"(\d+)\s*项\s*(?:Roslyn\s*)?自动修复"),
)
_COUNT_SSOT_TARGETS: tuple[str, ...] = (
    "README.md",
    "README.zh-CN.md",
    "docs/.vitepress/theme/DocsHome.vue",
)
COMPANION_MAX_LINES: dict[str, int] = {"CLAUDE.md": 12}


def build_repo_docs_config() -> docs_gate.DocsGateConfig:
    """Construct GFramework's repository-level DOC001..DOC005 configuration."""
    return docs_gate.DocsGateConfig(
        agents_file="AGENTS.md",
        docs_dir="engineering",
        archive_dir="",
        skills_dir=".agents/skills",
        entrypoint_docs=(
            "AGENTS.md",
            "CLAUDE.md",
            "README.md",
            "README.zh-CN.md",
            "engineering/README.md",
            "docs/AGENTS.md",
            "tools/gframework-game-tools/AGENTS.md",
            "Samples/AGENTS.md",
            "GFramework.Analyzers/AGENTS.md",
        ),
        repo_path_prefixes=(
            "Samples/",
            "scripts/",
            "engineering/",
            "tools/",
            "ai/",
            ".agents/",
            "docs/",
        ),
        max_total_bytes=7500,
        max_handwritten_bytes=7500,
        max_lines=120,
        max_nested_agents_bytes=3500,
        max_nested_agents_lines=50,
        companion_files={"CLAUDE.md": 500},
        max_line_chars=350,
        max_paragraph_chars=1600,
        max_binary_file_bytes=2 * 1024 * 1024,
        ssot=(
            docs_gate.DocsSsotRule(
                name="gft-version",
                source="tools/gframework-game-tools/pyproject.toml",
                pattern=r'^version\s*=\s*"([^"]+)"',
                targets=(
                    "README.md",
                    "README.zh-CN.md",
                    "tools/gframework-game-tools/README.md",
                    "docs/.vitepress/theme/DocsHome.vue",
                ),
            ),
            docs_gate.DocsSsotRule(
                name="dotnet-sdk-version",
                source="global.json",
                json_path="sdk.version",
                targets=(
                    "engineering/development/workflow.md",
                    "docs/contributor/development-environment.md",
                    "docs/zh-CN/contributor/development-environment.md",
                ),
            ),
        ),
        banned_stale_terms=("migration-v4", "v4 升级"),
        check_ci_wheel_parity=False,
        check_editorconfig_parity=True,
        check_orphan_docs=True,
        check_ai_index_offline=False,
        skip_dir_segments=REPO_SKIP_SEGMENTS,
    )


def discover_active_analyzer_counts(root: Path) -> tuple[int, int]:
    """Compute ``(active_gf_rule_count, codefix_provider_count)`` from source SSoT."""
    added: set[str] = set()
    removed: set[str] = set()
    for dirpath, dirnames, filenames in os.walk(root):
        dirnames[:] = sorted(d for d in dirnames if d not in SKIP_DIR_NAMES)
        cur = Path(dirpath)
        for fname in sorted(filenames):
            if fname not in ("AnalyzerReleases.Shipped.md", "AnalyzerReleases.Unshipped.md"):
                continue
            section = ""
            for line in (cur / fname).read_text(encoding="utf-8", errors="replace").splitlines():
                if line.startswith("### "):
                    section = line.strip()
                    continue
                match = _ANALYZER_RULE_RE.match(line)
                if not match:
                    continue
                rule_id = match.group(1)
                if "Removed" in section:
                    removed.add(rule_id)
                elif "New" in section:
                    added.add(rule_id)

    codefixes = 0
    codefix_dir = root / "GFramework.Analyzers" / "CodeFixes"
    if codefix_dir.is_dir():
        for cs_file in sorted(codefix_dir.rglob("*.cs")):
            text = cs_file.read_text(encoding="utf-8", errors="replace")
            codefixes += len(_CODEFIX_CLASS_RE.findall(text))

    return len(added - removed), codefixes


def check_readme_casing(root: Path) -> list[docs_gate.DocsDiagnostic]:
    """Reject non-canonical ``ReadMe.md`` / ``readme.md`` filename casing variants."""
    diags: list[docs_gate.DocsDiagnostic] = []
    for dirpath, dirnames, filenames in os.walk(root):
        dirnames[:] = sorted(d for d in dirnames if d not in SKIP_DIR_NAMES)
        cur = Path(dirpath)
        for fname in sorted(filenames):
            if fname.lower() == "readme.md" and fname != "README.md":
                rel = (cur / fname).relative_to(root).as_posix()
                diags.append(
                    docs_gate.DocsDiagnostic(
                        rel,
                        1,
                        "DOC005",
                        f"Non-canonical README filename '{rel}'; rename to 'README.md' or remove if redundant.",
                    )
                )
    return diags


def check_analyzer_count_ssot(root: Path) -> list[docs_gate.DocsDiagnostic]:
    """Verify GF_* diagnostic and CodeFix count claims in headline docs match source."""
    active_rules, codefixes = discover_active_analyzer_counts(root)
    if active_rules == 0 and codefixes == 0:
        return []

    diags: list[docs_gate.DocsDiagnostic] = []
    for rel in _COUNT_SSOT_TARGETS:
        target = root / rel
        if not target.is_file():
            continue
        lines = target.read_text(encoding="utf-8", errors="replace").splitlines()
        for line_no, line in enumerate(lines, start=1):
            if "docs-gate:ignore" in line:
                continue
            if active_rules > 0:
                for rx in _RULE_COUNT_CLAIM_PATTERNS:
                    for match in rx.finditer(line):
                        claimed = int(match.group(1))
                        if claimed != active_rules:
                            diags.append(
                                docs_gate.DocsDiagnostic(
                                    rel,
                                    line_no,
                                    "DOC003",
                                    f"Claimed {claimed} GF_* rules in '{rel}', but AnalyzerReleases define {active_rules} active rules.",
                                )
                            )
            if codefixes > 0:
                for rx in _CODEFIX_COUNT_CLAIM_PATTERNS:
                    for match in rx.finditer(line):
                        claimed = int(match.group(1))
                        if claimed != codefixes:
                            diags.append(
                                docs_gate.DocsDiagnostic(
                                    rel,
                                    line_no,
                                    "DOC003",
                                    f"Claimed {claimed} CodeFixes in '{rel}', but GFramework.Analyzers defines {codefixes} CodeFixProviders.",
                                )
                            )
    return diags


def check_companion_line_limits(root: Path) -> list[docs_gate.DocsDiagnostic]:
    """Enforce maximum line counts on companion instruction files such as CLAUDE.md."""
    diags: list[docs_gate.DocsDiagnostic] = []
    resolved_root = root.resolve()
    for comp_rel, max_lines in sorted(COMPANION_MAX_LINES.items()):
        if max_lines <= 0:
            continue
        comp_path = (resolved_root / comp_rel).resolve()
        if not comp_path.is_relative_to(resolved_root) or not comp_path.is_file():
            continue
        line_count = len(comp_path.read_text(encoding="utf-8", errors="replace").splitlines())
        if line_count > max_lines:
            diags.append(
                docs_gate.DocsDiagnostic(
                    comp_path.relative_to(resolved_root).as_posix(),
                    1,
                    "DOC002",
                    f"{comp_rel} line count {line_count} exceeds companion budget max_lines={max_lines}.",
                )
            )
    return diags


def validate_repo_docs(root: Path) -> tuple[list[docs_gate.DocsDiagnostic], dict[str, int]]:
    """Run all GFramework repository documentation and AGENTS.md budget checks."""
    resolved = root.resolve()
    cfg = build_repo_docs_config()
    diags, stats = docs_gate.check_docs_gate(resolved, cfg)
    extra = (
        check_readme_casing(resolved)
        + check_analyzer_count_ssot(resolved)
        + check_companion_line_limits(resolved)
    )
    merged = sorted(set(diags + extra), key=lambda d: (d.path, d.line, d.code, d.severity, d.message))
    stats = {
        **stats,
        "errors": sum(1 for d in merged if d.severity == "error"),
        "warnings": sum(1 for d in merged if d.severity != "error"),
    }
    return merged, stats


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=REPO_ROOT, help="Repository root directory.")
    parser.add_argument("--json", action="store_true", help="Emit structured JSON report.")
    args = parser.parse_args(argv)

    diags, stats = validate_repo_docs(args.root)
    failed = stats["errors"] > 0
    if args.json:
        print(json.dumps({
            "verdict": "fail" if failed else "pass",
            "stats": stats,
            "diagnostics": [
                {
                    "path": d.path,
                    "line": d.line,
                    "code": d.code,
                    "severity": d.severity,
                    "message": d.message,
                }
                for d in diags
            ],
        }, indent=2, ensure_ascii=False))
    else:
        for d in diags:
            stream = sys.stderr if d.severity == "error" else sys.stdout
            print(f"{d.path}:{d.line}:1: {d.code} [{d.severity}] {d.message}", file=stream)
        print(
            f"RepoDocsGate: {stats['markdownFilesScanned']} markdown file(s), "
            f"{stats['errors']} error(s), {stats['warnings']} warning(s)."
        )
    return 1 if failed else 0


if __name__ == "__main__":
    raise SystemExit(main())
