#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for scripts/validate-repo-docs.py."""
from __future__ import annotations

from contextlib import redirect_stderr, redirect_stdout
import importlib.util
import io
import json
from pathlib import Path
import tempfile
import unittest

SCRIPTS_DIR = Path(__file__).resolve().parent
REPO_ROOT = SCRIPTS_DIR.parent


def _load_validator():
    spec = importlib.util.spec_from_file_location("validate_repo_docs", SCRIPTS_DIR / "validate-repo-docs.py")
    assert spec is not None and spec.loader is not None
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


validator = _load_validator()


def _write(path: Path, text: str) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8")


def _make_valid_repo(root: Path) -> None:
    _write(root / "global.json", json.dumps({"sdk": {"version": "10.0.403"}}))
    _write(root / "tools/gframework-game-tools/pyproject.toml", '[project]\nversion = "2.3.1"\n')
    _write(root / "tools/gframework-game-tools/README.md", "# Tools\n\nVersion 2.3.1.\n")
    _write(root / "tools/gframework-game-tools/AGENTS.md", "# Tools Agents\n\n- Keep pure stdlib.\n")
    _write(root / "docs/AGENTS.md", "# Docs Agents\n\n- Keep bilingual parity.\n")
    _write(root / "Samples/AGENTS.md", "# Samples Agents\n\n- Keep regions non-nested.\n")
    _write(root / "GFramework.Analyzers/AGENTS.md", "# Analyzers Agents\n\n- Track releases.\n")
    _write(
        root / "GFramework.Analyzers/AnalyzerReleases.Shipped.md",
        "### New Rules\n\nRule ID | Category | Severity | Notes\n---|---|---|---\n"
        "GF_Size_001 | Size | Warning | FileSize\n"
        "GF_Arch_001 | Arch | Error | Layer\n",
    )
    _write(
        root / "GFramework.Analyzers/CodeFixes/SampleCodeFixProvider.cs",
        "public sealed class SampleCodeFixProvider : CodeFixProvider {}\n",
    )
    _write(root / "AGENTS.md", "# AGENTS.md\n\n- See [engineering/README.md](engineering/README.md).\n")
    _write(root / "CLAUDE.md", "# CLAUDE.md\n\n@AGENTS.md\n")
    _write(root / "README.md", "# GFramework\n\nUses 2.3.1 with 2 GF_* rules and 1 CodeFix.\n")
    _write(root / "README.zh-CN.md", "# GFramework\n\n包含 2.3.1、2 条 GF_* 规则与 1 项自动修复。\n")
    _write(
        root / "docs/.vitepress/theme/DocsHome.vue",
        "<script>const x = 'gft 2.3.1 · 2 GF_* Rules · 1 CodeFix · 2 条 GF_* 规则 · 1 项自动修复';</script>\n",
    )
    _write(root / "engineering/README.md", "# Engineering\n\n- [Workflow](development/workflow.md)\n")
    _write(root / "engineering/development/workflow.md", "# Workflow\n\nSDK `10.0.403`.\n")
    _write(root / "docs/contributor/development-environment.md", "# Dev\n\nSDK `10.0.403`.\n")
    _write(root / "docs/zh-CN/contributor/development-environment.md", "# 开发\n\nSDK `10.0.403`。\n")


class ValidateRepoDocsTests(unittest.TestCase):
    def test_current_repository_passes(self) -> None:
        diags, stats = validator.validate_repo_docs(REPO_ROOT)
        self.assertEqual(stats["errors"], 0, diags)

    def test_detects_budgets_orphans_casing_and_ssot_drift(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _make_valid_repo(root)

            ok_diags, ok_stats = validator.validate_repo_docs(root)
            self.assertEqual(ok_stats["errors"], 0, ok_diags)

            # Inject violations across DOC001, DOC002, DOC003, DOC005
            _write(root / "CLAUDE.md", "# CLAUDE\n\n" + ("x" * 700) + "\n")
            _write(root / "docs/AGENTS.md", "\n".join(f"- rule {i}" for i in range(60)) + "\n")
            _write(root / "engineering/orphan.md", "# Orphan\n\nUnlinked.\n")
            _write(root / "GFramework.Game/Storage/ReadMe.md", "# Bad Casing\n")
            _write(
                root / "docs/.vitepress/theme/DocsHome.vue",
                "<script>const x = 'gft 2.3.0 · 97 GF_* Rules · 7 CodeFixes';</script>\n",
            )

            out = io.StringIO()
            with redirect_stdout(out), redirect_stderr(io.StringIO()):
                rc = validator.main(["--root", str(root), "--json"])
            self.assertEqual(rc, 1)
            payload = json.loads(out.getvalue())
            diags = payload["diagnostics"]

            self.assertTrue(any(d["code"] == "DOC002" and d["path"] == "CLAUDE.md" for d in diags), diags)
            self.assertTrue(any(d["code"] == "DOC002" and d["path"] == "docs/AGENTS.md" for d in diags), diags)
            self.assertTrue(any(d["code"] == "DOC005" and d["path"] == "engineering/orphan.md" for d in diags), diags)
            self.assertTrue(any(d["code"] == "DOC005" and "ReadMe.md" in d["path"] for d in diags), diags)
            self.assertTrue(any(d["code"] == "DOC003" and "2.3.1" in d["message"] for d in diags), diags)
            self.assertTrue(any(d["code"] == "DOC003" and "Claimed 97 GF_* rules" in d["message"] for d in diags), diags)
            self.assertTrue(any(d["code"] == "DOC003" and "Claimed 7 CodeFixes" in d["message"] for d in diags), diags)

    def test_enforces_exact_published_budget_boundaries(self) -> None:
        def exact_payload(lines: int, total_bytes: int) -> str:
            # Build a deterministic Markdown payload with exact physical line count and UTF-8 byte length
            # while keeping every line well below max_line_chars=350.
            base = ["# T"] + ["- x" for _ in range(lines - 1)]
            text = "\n".join(base) + "\n"
            pad = total_bytes - len(text.encode("utf-8"))
            self.assertGreaterEqual(pad, 0)
            i = 1
            while pad > 0:
                chunk = min(pad, 200)
                base[i] += "a" * chunk
                pad -= chunk
                i += 1
            result = "\n".join(base) + "\n"
            self.assertEqual(len(result.splitlines()), lines)
            self.assertEqual(len(result.encode("utf-8")), total_bytes)
            return result

        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _make_valid_repo(root)

            # Exact upper boundaries MUST pass: root 120L/7500B, nested 50L/3500B, CLAUDE.md 12L/500B
            _write(root / "AGENTS.md", exact_payload(120, 7500))
            _write(root / "docs/AGENTS.md", exact_payload(50, 3500))
            _write(root / "CLAUDE.md", exact_payload(12, 500))
            diags, stats = validator.validate_repo_docs(root)
            self.assertEqual(stats["errors"], 0, diags)

            # Exceeding line limits by +1 MUST fail DOC002
            _write(root / "AGENTS.md", exact_payload(121, 7500))
            _write(root / "docs/AGENTS.md", exact_payload(51, 3500))
            _write(root / "CLAUDE.md", exact_payload(13, 500))
            diags_lines, _ = validator.validate_repo_docs(root)
            doc002_lines = [d for d in diags_lines if d.code == "DOC002"]
            self.assertTrue(any(d.path == "AGENTS.md" and "max_lines=120" in d.message for d in doc002_lines), doc002_lines)
            self.assertTrue(any(d.path == "docs/AGENTS.md" and "max_nested_agents_lines=50" in d.message for d in doc002_lines), doc002_lines)
            self.assertTrue(any(d.path == "CLAUDE.md" and "max_lines=12" in d.message for d in doc002_lines), doc002_lines)

            # Exceeding byte limits by +1 MUST fail DOC002
            _write(root / "AGENTS.md", exact_payload(120, 7501))
            _write(root / "docs/AGENTS.md", exact_payload(50, 3501))
            _write(root / "CLAUDE.md", exact_payload(12, 501))
            diags_bytes, _ = validator.validate_repo_docs(root)
            doc002_bytes = [d for d in diags_bytes if d.code == "DOC002"]
            self.assertTrue(any(d.path == "AGENTS.md" and "7500 B" in d.message for d in doc002_bytes), doc002_bytes)
            self.assertTrue(any(d.path == "docs/AGENTS.md" and "3500 B" in d.message for d in doc002_bytes), doc002_bytes)
            self.assertTrue(any(d.path == "CLAUDE.md" and "500 B" in d.message for d in doc002_bytes), doc002_bytes)


if __name__ == "__main__":
    unittest.main()
