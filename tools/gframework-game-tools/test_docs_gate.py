# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for pure-stdlib documentation hygiene gate (DOC001..DOC006)."""
from __future__ import annotations

from contextlib import redirect_stderr, redirect_stdout
import io
import json
from pathlib import Path
import tempfile
import unittest

from gframework_game_tools import ai_sync, cli, docs_gate


def _write(path: Path, text: str) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8")


class DocsGateTests(unittest.TestCase):
    def test_doc001_links_anchors_and_backtick_repo_paths(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(root / "src/Core/Engine.cs", "class Engine {}\n")
            _write(
                root / "docs/guide.md",
                "# 架构说明 {#arch}\n\n## 快速开始\n\nSee `src/Core/Engine.cs`.\n",
            )
            _write(
                root / "README.md",
                "# Home\n\n"
                "- [OK Anchor](docs/guide.md#arch)\n"
                "- [OK GFM Anchor](docs/guide.md#快速开始)\n"
                "- [Broken Link](docs/missing.md)\n"
                "- [Broken Anchor](docs/guide.md#nope)\n"
                "- Existing path `src/Core/Engine.cs` and glob `src/**/*.cs`\n"
                "- Missing path `src/Core/DoesNotExist.cs`\n"
                "```md\n[Ignored](docs/does-not-exist.md) `src/Nope.cs`\n```\n",
            )
            diags, _ = docs_gate.check_docs_gate(root, docs_gate.DocsGateConfig(check_orphan_docs=False))
            doc001 = [d for d in diags if d.code == "DOC001"]
            messages = [d.message for d in doc001]
            self.assertEqual(len(doc001), 3, doc001)
            self.assertTrue(any("docs/missing.md" in m for m in messages))
            self.assertTrue(any("#nope" in m for m in messages))
            self.assertTrue(any("src/Core/DoesNotExist.cs" in m for m in messages))

    def test_doc001_site_root_links_and_custom_entrypoint_docs(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(root / "docs/zh-CN/getting-started/index.md", "# 快速开始 {#intro}\n")
            _write(root / "docs/guide/setup.md", "# Setup\n")
            _write(root / "docs/spec.md", "# Spec\n")
            logo = root / "docs/public/images/logo.png"
            logo.parent.mkdir(parents=True)
            logo.write_bytes(b"\x89PNG\r\n")
            _write(
                root / "README.md",
                "# Home\n\n"
                "- [ZH](/zh-CN/getting-started/#intro)\n"
                "- [Setup](/guide/setup.html)\n"
                "- ![Logo](/images/logo.png)\n"
                "- [Broken Site Anchor](/zh-CN/getting-started/#missing)\n"
                "- ![Broken Asset](/images/missing.png)\n",
            )
            _write(root / "engineering/README.md", "# Engineering\n\n- [Spec](../docs/spec.md)\n")

            cfg = docs_gate.DocsGateConfig(
                entrypoint_docs=("README.md", "engineering/README.md"),
                check_orphan_docs=True,
            )
            diags, _ = docs_gate.check_docs_gate(root, cfg)
            doc001 = [d for d in diags if d.code == "DOC001"]
            doc005 = [d for d in diags if d.code == "DOC005"]
            # Zero orphans: site-root links reach docs/zh-CN/... & docs/guide/setup.md, and engineering/README.md reaches docs/spec.md.
            self.assertEqual(doc005, [], doc005)
            self.assertEqual(len(doc001), 2, doc001)
            self.assertTrue(any("#missing" in d.message for d in doc001))
            self.assertTrue(any("/images/missing.png" in d.message for d in doc001))

    def test_doc002_agents_byte_and_line_density_budgets(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            managed = f"{ai_sync.AI_INDEX_START}\n## GFramework AI Index (v5.3.0)\n" + ("x" * 600) + f"\n{ai_sync.AI_INDEX_END}\n"
            long_bullet = "- " + ("a" * 380) + "\n"
            long_table = "| " + ("b" * 400) + " |\n"
            _write(root / "AGENTS.md", "# Rules\n\n" + long_bullet + long_table + "\n" + managed)

            cfg = docs_gate.DocsGateConfig(
                max_total_bytes=1200,
                max_handwritten_bytes=500,
                max_line_chars=350,
                check_ai_index_offline=False,
            )
            diags, _ = docs_gate.check_docs_gate(root, cfg)
            doc002 = [d for d in diags if d.code == "DOC002"]
            # Exceeds total bytes (>1200), handwritten bytes (>500), and prose line >350 (table ignored!)
            self.assertEqual(len(doc002), 3, doc002)
            self.assertTrue(any("total size" in d.message for d in doc002))
            self.assertTrue(any("handwritten size" in d.message for d in doc002))
            self.assertTrue(any("max_line_chars=350" in d.message for d in doc002))

    def test_doc003_ssot_constant_parity_and_banned_stale_terms(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(root / "Directory.Build.props", "<Project><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>\n")
            _write(root / "src/Rules.cs", "public const int MaxPartySize = 6;\n")
            _write(root / "meta.json", json.dumps({"tool": {"version": "2.3.0"}}))
            _write(root / "README.md", "# App\n\nTargets net10.0, MaxPartySize=5, tool 2.3.0.\nOldTerm here.\n")
            _write(root / "docs/archive/old.md", "> Read-only archive\n\nOldTerm allowed in archive.\n")

            cfg = docs_gate.DocsGateConfig(
                ssot=(
                    docs_gate.DocsSsotRule(name="tfm", source="Directory.Build.props", targets=("README.md",), xml_tag="TargetFramework"),
                    docs_gate.DocsSsotRule(name="party", source="src/Rules.cs", targets=("README.md",), pattern=r"MaxPartySize\s*=\s*(\d+)", doc_pattern="MaxPartySize={value}"),
                    docs_gate.DocsSsotRule(name="tool", source="meta.json", targets=("README.md",), json_path="tool.version"),
                ),
                banned_stale_terms=("OldTerm",),
                check_orphan_docs=False,
            )
            diags, _ = docs_gate.check_docs_gate(root, cfg)
            doc003 = [d for d in diags if d.code == "DOC003"]
            self.assertEqual(len(doc003), 2, doc003)
            self.assertTrue(any("party" in d.message and "'6'" in d.message for d in doc003))
            self.assertTrue(any("OldTerm" in d.message and d.path == "README.md" for d in doc003))

    def test_doc004_dual_ci_wheel_parity_editorconfig_and_gate_ranges(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(root / ".github/workflows/ci.yml", "pip install gframework_game_tools-2.3.0-py3-none-any.whl\n")
            _write(root / ".gitea/workflows/ci.yml", "pip install gframework_game_tools-2.2.1-py3-none-any.whl\n")
            _write(root / ".editorconfig", "[*.cs]\ndotnet_diagnostic.GF_Godot_001.severity = error\n")
            _write(
                root / "README.md",
                "# Docs\n\n`GF_Godot_001` = `warning`\nBad range UIB005-UIB001 and drifted DOC001-DOC004.\n",
            )
            cfg = docs_gate.DocsGateConfig(
                expected_gate_ranges={"DOC": "DOC001-DOC006"},
                check_orphan_docs=False,
            )
            diags, _ = docs_gate.check_docs_gate(root, cfg)
            doc004 = [d for d in diags if d.code == "DOC004"]
            self.assertEqual(len(doc004), 4, doc004)
            self.assertTrue(any("Dual-CI gft wheel version mismatch" in d.message for d in doc004))
            self.assertTrue(any("GF_Godot_001" in d.message for d in doc004))
            self.assertTrue(any("Inverted gate ID range" in d.message for d in doc004))
            self.assertTrue(any("drifts from configured SSOT" in d.message for d in doc004))

    def test_doc005_topology_orphans_archive_banner_wall_of_text_and_large_binary(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(root / "README.md", "# Home\n\n- [Active](docs/active.md)\n- [Old](docs/archive/old.md)\n")
            long_para = "word " * 350  # 1750 chars > 1600
            _write(root / "docs/active.md", f"# Active\n\n{long_para}\n")
            _write(root / "docs/orphan.md", "# Orphan\n\nUnlinked.\n")
            _write(root / "docs/archive/old.md", "# Old Spec\n\nMissing banner!\n")
            big_bin = root / "docs/assets/huge.png"
            big_bin.parent.mkdir(parents=True)
            big_bin.write_bytes(b"\x89PNG" + b"\x00" * 2048)

            cfg = docs_gate.DocsGateConfig(max_binary_file_bytes=1024, max_paragraph_chars=1600)
            diags, stats = docs_gate.check_docs_gate(root, cfg)
            doc005 = [d for d in diags if d.code == "DOC005"]
            self.assertTrue(any("Orphan documentation file 'docs/orphan.md'" in d.message for d in doc005), doc005)
            self.assertTrue(any("archive banner" in d.message and d.path == "docs/archive/old.md" for d in doc005), doc005)
            self.assertTrue(any("Wall-of-text paragraph" in d.message and d.path == "docs/active.md" for d in doc005), doc005)
            warnings = [d for d in doc005 if d.severity == "warning"]
            self.assertEqual(len(warnings), 1)
            self.assertEqual(stats["warnings"], 1)

    def test_doc006_ai_index_offline_and_gft_check_docs_cli_via_toml(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(
                root / "game/packages.Release.lock.json",
                json.dumps({
                    "version": 1,
                    "dependencies": {
                        "net10.0": {
                            "GeWuYou.GFramework.Godot.All": {"type": "Direct", "resolved": "5.3.0"},
                        }
                    },
                }),
            )
            _write(
                root / "AGENTS.md",
                f"# Agents\n\n{ai_sync.AI_INDEX_START}\n## GFramework AI Index (v5.2.1)\n{ai_sync.AI_INDEX_END}\n",
            )
            _write(root / "README.md", "# Project\n\nCurrent version: 5.3.0\n")
            _write(root / "Directory.Build.props", "<Project><PropertyGroup><Version>5.3.0</Version></PropertyGroup></Project>\n")
            _write(
                root / "game_tools.toml",
                '[project]\nname = "Sample"\n\n'
                '[gates.docs]\n'
                'enabled = true\n'
                '[[gates.docs.ssot]]\n'
                'name = "version"\n'
                'source = "Directory.Build.props"\n'
                'xml_tag = "Version"\n'
                'targets = ["README.md"]\n',
            )

            out = io.StringIO()
            err = io.StringIO()
            with redirect_stdout(out), redirect_stderr(err):
                rc = cli.main(["--config", str(root / "game_tools.toml"), "check-docs", "--json"])
            self.assertEqual(rc, 1)
            payload = json.loads(out.getvalue())
            self.assertTrue(any(d["code"] == "DOC006" and "5.3.0" in d["message"] for d in payload["diagnostics"]), payload)

            # Unrestored or malformed managed AI index header must fail DOC006 when lockfile resolves a version
            for bad_header in (
                "## GFramework AI Index (unrestored)",
                "## Custom Header Without Version",
            ):
                _write(
                    root / "AGENTS.md",
                    f"# Agents\n\n{ai_sync.AI_INDEX_START}\n{bad_header}\n{ai_sync.AI_INDEX_END}\n",
                )
                diags_bad, _ = docs_gate.check_docs_gate(root, docs_gate.DocsGateConfig(check_orphan_docs=False))
                self.assertTrue(
                    any(d.code == "DOC006" and "5.3.0" in d.message for d in diags_bad),
                    (bad_header, diags_bad),
                )

            # Fix AGENTS.md header version -> passes completely offline
            _write(
                root / "AGENTS.md",
                f"# Agents\n\n{ai_sync.AI_INDEX_START}\n## GFramework AI Index (v5.3.0)\n{ai_sync.AI_INDEX_END}\n",
            )
            out2 = io.StringIO()
            with redirect_stdout(out2), redirect_stderr(io.StringIO()):
                rc2 = cli.main(["--config", str(root / "game_tools.toml"), "check-docs", "--json"])
            self.assertEqual(rc2, 0, out2.getvalue())
            self.assertEqual(json.loads(out2.getvalue())["verdict"], "pass")

    def test_doc001_skips_ephemeral_skip_dir_segments_for_clean_checkout_parity(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(root / "src/Core/Engine.cs", "class Engine {}\n")
            _write(
                root / "README.md",
                "# Clean Checkout Parity\n\n"
                "- Never commit `game/.godot/`, `game/.godot/mono/temp`, `src/Core/obj/`, "
                "`src/Core/bin/Release/`, or `docs/.vitepress/dist/`.\n"
                "- Valid source: `src/Core/Engine.cs`.\n"
                "- Lookalike missing sources MUST still fail: `src/Core/BinarySearch.cs` and `src/Core/Objects/Missing.cs`.\n",
            )
            diags, _ = docs_gate.check_docs_gate(root, docs_gate.DocsGateConfig(check_orphan_docs=False))
            doc001 = [d for d in diags if d.code == "DOC001"]
            messages = [d.message for d in doc001]
            self.assertEqual(len(doc001), 2, doc001)
            self.assertTrue(any("src/Core/BinarySearch.cs" in m for m in messages), messages)
            self.assertTrue(any("src/Core/Objects/Missing.cs" in m for m in messages), messages)

    def test_doc001_custom_skip_dir_segments_via_toml(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(root / "README.md", "# Docs\n\nIgnore `src/Core/.generated/Foo.cs`, flag `src/Core/Missing.cs`.\n")
            _write(
                root / "game_tools.toml",
                '[project]\nname = "Sample"\n\n'
                '[gates.docs]\n'
                'enabled = true\n'
                'check_orphan_docs = false\n'
                'skip_dir_segments = [".generated"]\n',
            )
            out = io.StringIO()
            err = io.StringIO()
            with redirect_stdout(out), redirect_stderr(err):
                rc = cli.main(["--config", str(root / "game_tools.toml"), "check-docs", "--json"])
            self.assertEqual(rc, 1)
            payload = json.loads(out.getvalue())
            doc001 = [d for d in payload["diagnostics"] if d["code"] == "DOC001"]
            self.assertEqual(len(doc001), 1, doc001)
            self.assertIn("src/Core/Missing.cs", doc001[0]["message"])

    def test_doc002_max_lines_nested_agents_and_companion_budgets(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(root / "AGENTS.md", "\n".join(f"- rule {i}" for i in range(12)) + "\n")
            _write(root / "CLAUDE.md", "# CLAUDE\n\n" + ("y" * 260) + "\n")
            _write(
                root / "docs/AGENTS.md",
                "# Docs\n\n- [Broken](missing.md)\n" + "\n".join(f"- d{i}" for i in range(8)) + "\n" + ("z" * 250) + "\n",
            )
            _write(root / "sub/AGENTS.md", "# Sub\n\nShort.\n")
            # Skipped directories must never be scanned as nested AGENTS.md
            _write(root / ".local/AGENTS.md", "x" * 5000 + "\n")

            cfg = docs_gate.DocsGateConfig(
                max_total_bytes=4096,
                max_handwritten_bytes=4096,
                max_lines=10,
                max_nested_agents_bytes=200,
                max_nested_agents_lines=5,
                companion_files={"CLAUDE.md": 200},
                check_orphan_docs=True,
                check_ai_index_offline=False,
            )
            diags, _ = docs_gate.check_docs_gate(root, cfg)
            doc001 = [d for d in diags if d.code == "DOC001"]
            doc002 = [d for d in diags if d.code == "DOC002"]
            doc005 = [d for d in diags if d.code == "DOC005"]

            # Nested docs/AGENTS.md is scanned by DOC001 but never flagged as a DOC005 orphan user doc
            self.assertEqual(doc005, [], doc005)
            self.assertTrue(any(d.path == "docs/AGENTS.md" and "missing.md" in d.message for d in doc001), doc001)
            self.assertTrue(any(d.path == "AGENTS.md" and "max_lines=10" in d.message for d in doc002), doc002)
            self.assertTrue(any(d.path == "CLAUDE.md" and "companion budget 200 B" in d.message for d in doc002), doc002)
            self.assertTrue(any(d.path == "docs/AGENTS.md" and "nested AGENTS.md budget 200 B" in d.message for d in doc002), doc002)
            self.assertTrue(any(d.path == "docs/AGENTS.md" and "max_nested_agents_lines=5" in d.message for d in doc002), doc002)
            self.assertFalse(any(".local/" in d.path for d in diags), diags)
            self.assertFalse(any(d.path == "sub/AGENTS.md" for d in doc002), doc002)

    def test_doc002_extended_budgets_via_toml_cli(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(root / "AGENTS.md", "# Root\n\n- ok\n")
            _write(root / "CLAUDE.md", "# Claude\n\n" + ("a" * 180) + "\n")
            _write(root / "game/AGENTS.md", "# Game\n\n" + ("b" * 180) + "\n")
            _write(
                root / "game_tools.toml",
                '[project]\nname = "Sample"\n\n'
                '[gates.docs]\n'
                'enabled = true\n'
                'check_orphan_docs = false\n'
                'check_ai_index_offline = false\n'
                'max_lines = 50\n'
                'max_nested_agents_bytes = 120\n'
                'max_nested_agents_lines = 20\n'
                'companion_files = { "CLAUDE.md" = 120 }\n',
            )
            out = io.StringIO()
            with redirect_stdout(out), redirect_stderr(io.StringIO()):
                rc = cli.main(["--config", str(root / "game_tools.toml"), "check-docs", "--json"])
            self.assertEqual(rc, 1)
            payload = json.loads(out.getvalue())
            doc002 = [d for d in payload["diagnostics"] if d["code"] == "DOC002"]
            self.assertEqual(len(doc002), 2, doc002)
            self.assertTrue(any(d["path"] == "CLAUDE.md" for d in doc002))
            self.assertTrue(any(d["path"] == "game/AGENTS.md" for d in doc002))

    def test_doc001_preserves_dot_directory_prefixes(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write(root / ".agents/skills/demo/SKILL.md", "# Demo\n")
            _write(
                root / "README.md",
                "# Dot dirs\n\n"
                "- Exists: `.agents/skills/demo/SKILL.md`\n"
                "- Ignored dot dir: `.ai/environment/tools.ai.yaml`\n"
                "- Missing: `.agents/skills/missing/SKILL.md`\n",
            )
            cfg = docs_gate.DocsGateConfig(
                repo_path_prefixes=("ai/", ".agents/"),
                check_orphan_docs=False,
                check_ai_index_offline=False,
            )
            diags, _ = docs_gate.check_docs_gate(root, cfg)
            doc001 = [d for d in diags if d.code == "DOC001"]
            self.assertEqual(len(doc001), 1, doc001)
            self.assertIn(".agents/skills/missing/SKILL.md", doc001[0].message)


if __name__ == "__main__":
    unittest.main()
