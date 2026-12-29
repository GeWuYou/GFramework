# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for gframework_game_tools.ai_discovery and gft api/ai/ai-editor CLI wiring."""
from __future__ import annotations

from contextlib import redirect_stderr, redirect_stdout
import io
import json
import os
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest import mock

from gframework_game_tools import ai_discovery, ai_editor, cli


def _run_cli(argv: list[str]) -> tuple[int, str, str]:
    out = io.StringIO()
    err = io.StringIO()
    with redirect_stdout(out), redirect_stderr(err):
        rc = cli.main(argv)
    return rc, out.getvalue(), err.getvalue()


def _write_json(path: Path, payload: object) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(payload, indent=2), encoding="utf-8")


def _create_fake_workspace(tmp: Path) -> tuple[Path, Path]:
    """Create a realistic Godot + .NET consumer repo and populated NuGet cache."""
    repo = tmp / "consumer-game"
    nuget = tmp / "nuget-cache"
    repo.mkdir()
    nuget.mkdir()

    # 1. Godot SDK project.assets.json under game/.godot/mono/temp/obj/
    _write_json(
        repo / "game/.godot/mono/temp/obj/project.assets.json",
        {
            "version": 3,
            "libraries": {
                "GeWuYou.GFramework.Godot.All/5.1.0": {"type": "package"},
                "GeWuYou.GFramework.Analyzers/5.1.0": {"type": "package"},
                "GodotSharp/4.8.0": {"type": "package"},
            },
            "project": {
                "restore": {
                    "projectName": "SampleGame",
                    "packagesPath": str(nuget),
                }
            },
        },
    )

    # 2. Standard .NET Core project.assets.json under src/SampleGame.Core/obj/
    _write_json(
        repo / "src/SampleGame.Core/obj/project.assets.json",
        {
            "version": 3,
            "libraries": {
                "GeWuYou.GFramework.Core/5.1.0": {"type": "package"},
                "GeWuYou.GFramework.Analyzers/5.1.0": {"type": "package"},
            },
            "project": {
                "restore": {
                    "projectName": "SampleGame.Core",
                    "packagesPath": str(nuget),
                }
            },
        },
    )

    # 3. NuGet lockfile fallback in an unrestored test project
    (repo / "tests/SampleGame.Tests").mkdir(parents=True)
    (repo / "tests/SampleGame.Tests/SampleGame.Tests.csproj").write_text("<Project />", encoding="utf-8")
    _write_json(
        repo / "tests/SampleGame.Tests/packages.Release.lock.json",
        {
            "version": 1,
            "dependencies": {
                "net10.0": {
                    "GeWuYou.GFramework.Testing": {
                        "type": "Direct",
                        "requested": "[5.1.0, )",
                        "resolved": "5.1.0",
                    }
                }
            },
        },
    )

    # 4. Ignored directories (.git, artifacts, node_modules) must be skipped
    for ignored in (".git", "artifacts", "node_modules"):
        _write_json(
            repo / ignored / "sub/obj/project.assets.json",
            {
                "version": 3,
                "libraries": {"GeWuYou.GFramework.Ignored/9.9.9": {"type": "package"}},
                "project": {"restore": {"projectName": "IgnoredProj"}},
            },
        )

    # 5. Populate NuGet cache metadata in GeWuYou.GFramework.Analyzers/5.1.0
    analyzers_dir = nuget / "gewuyou.gframework.analyzers" / "5.1.0"
    _write_json(
        analyzers_dir / "ai/capability-map.json",
        {
            "schemaVersion": 1,
            "capabilities": [
                {
                    "id": "architecture-ioc",
                    "domain": "core",
                    "intent": "Dependency injection container and architecture bootstrap",
                    "packageId": "GeWuYou.GFramework.Core",
                    "entryTypes": ["GFramework.Core.Architecture.Architecture"],
                    "headlessEscapeHatch": "GFramework.Core.Architecture.Architecture",
                    "neverHandRoll": ["custom global service locator", "manual singleton registry"],
                    "skill": "gframework-architecture",
                },
                {
                    "id": "godot-vfx",
                    "domain": "presentation",
                    "intent": "Procedural 2D VFX shaders and hitstop feedback",
                    "packageId": "GeWuYou.GFramework.Godot.All",
                    "entryTypes": ["GFramework.Godot.Vfx.VfxPlaybackService"],
                    "headlessEscapeHatch": "IVfxPlaybackService",
                    "neverHandRoll": ["ad-hoc tween camera shake"],
                },
                {
                    "id": "steam-networking",
                    "domain": "networking",
                    "intent": "Steam P2P transport and lobby synchronization",
                    "packageId": "GeWuYou.GFramework.Networking.Steam",
                    "entryTypes": ["GFramework.Networking.Steam.SteamTransport"],
                    "headlessEscapeHatch": "INetworkTransport",
                    "neverHandRoll": ["raw Steamworks packet framing"],
                    "optional": True,
                    "whenNotToUse": "Do not install for single-player offline games.",
                },
            ],
        },
    )
    (analyzers_dir / "skills/gframework-architecture").mkdir(parents=True)
    (analyzers_dir / "skills/gframework-architecture/SKILL.md").write_text(
        "# GFramework Architecture\nUse IArchitecture.\n",
        encoding="utf-8",
    )
    (analyzers_dir / "skills/gframework-localization").mkdir(parents=True)
    (analyzers_dir / "skills/gframework-localization/SKILL.md").write_text(
        "# GFramework Localization\nUse LocalizationKeys.\n",
        encoding="utf-8",
    )

    # 6. Populate XML docs and dummy DLL in GeWuYou.GFramework.Core/5.1.0/lib/net10.0/
    core_lib = nuget / "gewuyou.gframework.core" / "5.1.0" / "lib" / "net10.0"
    core_lib.mkdir(parents=True)
    (core_lib / "GeWuYou.GFramework.Core.dll").write_bytes(b"MZ")
    (core_lib / "GeWuYou.GFramework.Core.xml").write_text(
        """<?xml version="1.0" encoding="utf-8"?>
<doc>
  <assembly><name>GeWuYou.GFramework.Core</name></assembly>
  <members>
    <member name="T:GFramework.Core.Architecture.Architecture">
      <summary>Base architecture container coordinating models, systems, and utilities.</summary>
      <remarks>Override <see cref="M:GFramework.Core.Architecture.Architecture.OnInitialize"/> to register modules.</remarks>
    </member>
    <member name="M:GFramework.Core.Architecture.Architecture.RegisterSystem``1(``0)">
      <summary>Registers a <paramref name="system"/> instance in the container.</summary>
      <param name="system">The system instance to register.</param>
      <returns>The registered system instance.</returns>
      <exception cref="T:System.ArgumentNullException">Thrown when <paramref name="system"/> is null.</exception>
    </member>
    <member name="P:GFramework.Core.Architecture.Architecture.IsInitialized">
      <summary>Gets whether the architecture has completed initialization.</summary>
    </member>
  </members>
</doc>
""",
        encoding="utf-8",
    )
    return repo, nuget


class PackageGraphDiscoveryTests(unittest.TestCase):
    def test_merges_godot_assets_standard_assets_and_lockfile_skipping_ignored_dirs(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            repo, nuget = _create_fake_workspace(Path(tmp))
            with mock.patch.dict(os.environ, {"NUGET_PACKAGES": ""}, clear=False):
                graph = ai_discovery.discover_package_graph(repo)

            self.assertEqual(graph.nuget_packages_dir, nuget.resolve())
            self.assertEqual(graph.primary_version, "5.1.0")
            self.assertIn("gewuyou.gframework.godot.all", graph.packages)
            self.assertIn("gewuyou.gframework.core", graph.packages)
            self.assertIn("gewuyou.gframework.analyzers", graph.packages)
            self.assertIn("gewuyou.gframework.testing", graph.packages)
            self.assertNotIn("gewuyou.gframework.ignored", graph.packages)

            analyzers = graph.packages["gewuyou.gframework.analyzers"]
            self.assertEqual(analyzers.projects, ("SampleGame", "SampleGame.Core"))
            self.assertEqual(graph.packages["gewuyou.gframework.testing"].projects, ("SampleGame.Tests",))
            self.assertEqual(
                graph.capability_map_path,
                (nuget / "gewuyou.gframework.analyzers/5.1.0/ai/capability-map.json").resolve(),
            )
            self.assertEqual(
                graph.skills_source_dir,
                (nuget / "gewuyou.gframework.analyzers/5.1.0/skills").resolve(),
            )

    def test_nuget_packages_env_takes_precedence_over_assets_packages_path(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            repo, _ = _create_fake_workspace(tmp_path)
            alt_cache = tmp_path / "env-cache"
            alt_cache.mkdir()
            with mock.patch.dict(os.environ, {"NUGET_PACKAGES": str(alt_cache)}, clear=False):
                graph = ai_discovery.discover_package_graph(repo)
            self.assertEqual(graph.nuget_packages_dir, alt_cache.resolve())


class ApiSearchAndShowTests(unittest.TestCase):
    def test_api_search_combines_capabilities_and_xml_docs_with_install_tags(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            repo, _ = _create_fake_workspace(Path(tmp))
            with mock.patch.dict(os.environ, {"NUGET_PACKAGES": ""}, clear=False):
                rc, out, err = _run_cli(["--root", str(repo), "api", "search", "Architecture", "--json"])
                self.assertEqual(rc, 0, err)
                payload = json.loads(out)
                self.assertEqual(payload["primaryVersion"], "5.1.0")
                sources = {item["source"] for item in payload["results"]}
                self.assertIn("capability", sources)
                self.assertIn("xml_doc", sources)
                cap = next(i for i in payload["results"] if i["source"] == "capability")
                self.assertEqual(cap["statusTag"], "[INSTALLED in SampleGame.Core]")
                self.assertTrue(cap["installed"])

                # Uninstalled package shows [AVAILABLE: ...] and is hidden by --installed-only
                rc_avail, out_avail, err_avail = _run_cli(["--root", str(repo), "api", "search", "Steam"])
                self.assertEqual(rc_avail, 0, err_avail)
                self.assertIn("[AVAILABLE: GeWuYou.GFramework.Networking.Steam]", out_avail)

                rc_only, out_only, err_only = _run_cli([
                    "--root", str(repo), "api", "search", "Steam", "--installed-only", "--json",
                ])
                self.assertEqual(rc_only, 0, err_only)
                self.assertEqual(json.loads(out_only)["results"], [])

    def test_api_show_xml_members_and_signatures_mocked_and_missing_dnx(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            repo, nuget = _create_fake_workspace(Path(tmp))
            dll_expected = str((nuget / "gewuyou.gframework.core/5.1.0/lib/net10.0/GeWuYou.GFramework.Core.dll").resolve())
            with mock.patch.dict(os.environ, {"NUGET_PACKAGES": ""}, clear=False):
                # 1. Show type with mocked dnx success
                fake_proc = subprocess.CompletedProcess(
                    args=["dnx"],
                    returncode=0,
                    stdout="public abstract class Architecture\n  public bool IsInitialized { get; }\n",
                    stderr="",
                )
                with (
                    mock.patch.object(ai_discovery.shutil, "which", return_value="/usr/bin/dnx"),
                    mock.patch.object(ai_discovery.subprocess, "run", return_value=fake_proc) as run_mock,
                ):
                    rc, out, err = _run_cli([
                        "--root", str(repo), "api", "show", "Architecture", "--signatures", "--json",
                    ])
                self.assertEqual(rc, 0, err)
                payload = json.loads(out)
                self.assertTrue(payload["found"])
                self.assertEqual(payload["packageId"], "GeWuYou.GFramework.Core")
                self.assertEqual(payload["version"], "5.1.0")
                self.assertIn("Base architecture container", payload["summary"])
                self.assertIn("OnInitialize", payload["remarks"])
                self.assertEqual(len(payload["members"]), 2)
                self.assertTrue(payload["signatures"]["available"])
                self.assertIn("public abstract class Architecture", payload["signatures"]["output"])
                invoked_cmd = run_mock.call_args[0][0]
                self.assertEqual(
                    invoked_cmd,
                    ["dnx", "dotnet-inspect", "-y", "--", "type", "GFramework.Core.Architecture.Architecture", "--dll", dll_expected],
                )

                # 2. Show method with missing dnx (graceful note, no crash)
                with mock.patch.object(ai_discovery.shutil, "which", return_value=None):
                    rc_m, out_m, err_m = _run_cli([
                        "--root", str(repo), "api", "show", "Architecture.RegisterSystem``1", "--signatures",
                    ])
                self.assertEqual(rc_m, 0, err_m)
                self.assertIn("`system`", out_m)
                self.assertIn("System.ArgumentNullException", out_m)
                self.assertIn("dnx is not available on PATH", out_m)

                # 3. Unknown symbol returns exit 1
                rc_miss, _, err_miss = _run_cli(["--root", str(repo), "api", "show", "NoSuchFrameworkType"])
                self.assertEqual(rc_miss, 1)
                self.assertIn("No installed XML documentation", err_miss)


class AiSyncAndBudgetTests(unittest.TestCase):
    def test_ai_sync_idempotency_preserves_user_content_and_check_detects_drift(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            repo, _ = _create_fake_workspace(Path(tmp))
            agents = repo / "AGENTS.md"
            agents.write_text("# My Game Agents\n\nKeep custom user rule.\n", encoding="utf-8")

            # Existing user skill + stale gframework skill
            skills_dir = repo / ".agents/skills"
            (skills_dir / "my-custom-skill").mkdir(parents=True)
            (skills_dir / "my-custom-skill/SKILL.md").write_text("# Custom\n", encoding="utf-8")
            (skills_dir / "gframework-obsolete").mkdir(parents=True)
            (skills_dir / "gframework-obsolete/SKILL.md").write_text("# Old\n", encoding="utf-8")

            with mock.patch.dict(os.environ, {"NUGET_PACKAGES": ""}, clear=False):
                # --check before sync fails without writing anything
                rc_pre, out_pre, _ = _run_cli(["--root", str(repo), "ai", "sync", "--check", "--json"])
                self.assertEqual(rc_pre, 1)
                pre_payload = json.loads(out_pre)
                self.assertFalse(pre_payload["inSync"])
                self.assertTrue(pre_payload["drifts"])
                self.assertEqual(agents.read_text(encoding="utf-8"), "# My Game Agents\n\nKeep custom user rule.\n")
                self.assertTrue((skills_dir / "gframework-obsolete").is_dir())

                # Run sync
                rc_sync, out_sync, err_sync = _run_cli(["--root", str(repo), "ai", "sync", "--json"])
                self.assertEqual(rc_sync, 0, err_sync)
                sync_payload = json.loads(out_sync)
                self.assertLessEqual(sync_payload["blockBytes"], 4096)
                self.assertEqual(sync_payload["skillsRemoved"], ["gframework-obsolete"])
                self.assertEqual(sorted(sync_payload["skillsAdded"]), ["gframework-architecture", "gframework-localization"])

                # User content and non-gframework skill preserved; obsolete gframework skill pruned
                updated_agents = agents.read_text(encoding="utf-8")
                self.assertIn("# My Game Agents\n\nKeep custom user rule.", updated_agents)
                self.assertIn(ai_discovery.AI_INDEX_START, updated_agents)
                self.assertIn(ai_discovery.AI_INDEX_END, updated_agents)
                self.assertIn("Optional / When NOT to Use", updated_agents)
                self.assertIn("gframework-architecture", updated_agents)
                self.assertTrue((skills_dir / "my-custom-skill/SKILL.md").is_file())
                self.assertFalse((skills_dir / "gframework-obsolete").exists())

                # --check after sync passes with 0 drift
                rc_chk, out_chk, err_chk = _run_cli(["--root", str(repo), "ai", "sync", "--check", "--json"])
                self.assertEqual(rc_chk, 0, err_chk)
                chk_payload = json.loads(out_chk)
                self.assertTrue(chk_payload["inSync"])
                self.assertEqual(chk_payload["drifts"], [])

                # Second sync is byte-for-byte idempotent
                rc_again, out_again, err_again = _run_cli(["--root", str(repo), "ai", "sync", "--json"])
                self.assertEqual(rc_again, 0, err_again)
                self.assertFalse(json.loads(out_again)["changed"])
                self.assertEqual(agents.read_text(encoding="utf-8"), updated_agents)

                # Mutating a synced skill file is caught by --check without modifying it
                skill_md = skills_dir / "gframework-architecture/SKILL.md"
                skill_md.write_text("# Tampered\n", encoding="utf-8")
                rc_drift, out_drift, _ = _run_cli(["--root", str(repo), "ai", "sync", "--check", "--json"])
                self.assertEqual(rc_drift, 1)
                self.assertTrue(any("skill_file_differs" in d for d in json.loads(out_drift)["drifts"]))
                self.assertEqual(skill_md.read_text(encoding="utf-8"), "# Tampered\n")

    def test_managed_block_enforces_4096_byte_ceiling_on_large_capability_map(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            huge_caps = [
                {
                    "id": f"cap-{i:03d}",
                    "domain": "gameplay",
                    "intent": f"Managed subsystem number {i} with detailed intent description for discovery",
                    "packageId": f"GeWuYou.GFramework.Module{i:03d}",
                    "entryTypes": [f"GFramework.Module{i:03d}.SubsystemService{i:03d}"],
                    "neverHandRoll": [f"custom subsystem {i}", f"manual boilerplate {i}"],
                }
                for i in range(80)
            ]
            cap_path = root / "ai/capability-map.json"
            _write_json(cap_path, {"schemaVersion": 1, "capabilities": huge_caps})

            rc, out, err = _run_cli(["--root", str(root), "ai", "sync", "--json"])
            self.assertEqual(rc, 0, err)
            payload = json.loads(out)
            self.assertLessEqual(payload["blockBytes"], 4096)
            content = (root / "AGENTS.md").read_text(encoding="utf-8")
            self.assertIn(ai_discovery.AI_INDEX_START, content)
            self.assertIn(ai_discovery.AI_INDEX_END, content)
            self.assertIn("gft api search", content)
            start = content.index(ai_discovery.AI_INDEX_START)
            end = content.index(ai_discovery.AI_INDEX_END) + len(ai_discovery.AI_INDEX_END)
            self.assertLessEqual(len(content[start:end].encode("utf-8")), 4096)


class AiEditorCliTests(unittest.TestCase):
    def test_ai_editor_help_status_install_and_call_wiring(self) -> None:
        parser = cli.build_parser()
        buf = io.StringIO()
        with redirect_stdout(buf):
            with self.assertRaises(SystemExit) as ctx:
                parser.parse_args(["ai-editor", "--help"])
        self.assertEqual(ctx.exception.code, 0)
        help_text = buf.getvalue()
        self.assertIn("install", help_text)
        self.assertIn("status", help_text)
        self.assertIn("call", help_text)

        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            rc_st, out_st, err_st = _run_cli(["--root", str(root), "ai-editor", "status", "--json"])
            self.assertEqual(rc_st, 0, err_st)
            st_payload = json.loads(out_st)
            self.assertEqual(st_payload["version"], ai_editor.VERSION)
            self.assertFalse(st_payload["installed"])
            self.assertFalse(st_payload["ready"])

            with mock.patch.object(
                ai_editor,
                "install",
                return_value={"version": ai_editor.VERSION, "plugin": "game/addons/godot_ai", "python": "venv/python"},
            ) as install_mock:
                rc_in, out_in, err_in = _run_cli(["--root", str(root), "ai-editor", "install", "--timeout", "120", "--json"])
            self.assertEqual(rc_in, 0, err_in)
            self.assertEqual(json.loads(out_in)["version"], ai_editor.VERSION)
            install_mock.assert_called_once_with(root.resolve(), 120, game_subdir="game")

            with mock.patch.object(ai_editor, "bridge_cli_main", return_value=0) as call_mock:
                rc_call, _, err_call = _run_cli([
                    "--root", str(root), "ai-editor", "call", "scene_tree", "--arguments", '{"depth":2}', "--timeout", "45",
                ])
            self.assertEqual(rc_call, 0, err_call)
            call_mock.assert_called_once_with(
                root.resolve(),
                ["scene_tree", "--arguments", '{"depth":2}', "--timeout", "45"],
                game_subdir="game",
            )


if __name__ == "__main__":
    unittest.main()
