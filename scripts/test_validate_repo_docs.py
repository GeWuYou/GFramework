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


if __name__ == "__main__":
    unittest.main()
