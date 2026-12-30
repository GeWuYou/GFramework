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

from gframework_game_tools import ai_discovery, ai_editor, ai_query, ai_sync, cli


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
    <member name="T:Example.Widget">
      <summary>Widget with overloaded Run methods.</summary>
    </member>
    <member name="M:Example.Widget.Run(System.Int32)">
      <summary>Runs widget with an integer count.</summary>
    </member>
    <member name="M:Example.Widget.Run(System.String)">
      <summary>Runs widget with a string command.</summary>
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

    def test_mixed_versions_across_projects_are_tracked_and_reported_as_conflicts(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            repo = tmp_path / "split-repo"
            nuget = tmp_path / "nuget"
            repo.mkdir()
            nuget.mkdir()

            _write_json(
                repo / "game/.godot/mono/temp/obj/project.assets.json",
                {
                    "version": 3,
                    "libraries": {"GeWuYou.GFramework.Core/5.0.0": {"type": "package"}},
                    "project": {"restore": {"projectName": "ProjectA", "packagesPath": str(nuget)}},
                },
            )
            _write_json(
                repo / "src/Core/obj/project.assets.json",
                {
                    "version": 3,
                    "libraries": {"GeWuYou.GFramework.Core/5.1.0": {"type": "package"}},
                    "project": {"restore": {"projectName": "ProjectB", "packagesPath": str(nuget)}},
                },
            )
            _write_json(
                repo / "ai/capability-map.json",
                {
                    "schemaVersion": 1,
                    "capabilities": [
                        {
                            "id": "core-di",
                            "domain": "core",
                            "intent": "Core container",
                            "packageId": "GeWuYou.GFramework.Core",
                            "entryTypes": ["GFramework.Core.Container"],
                        }
                    ],
                },
            )

            with mock.patch.dict(os.environ, {"NUGET_PACKAGES": ""}, clear=False):
                graph = ai_discovery.discover_package_graph(repo)
                self.assertEqual(len(graph.package_instances), 2)
                by_ver = {inst.version: inst.projects for inst in graph.package_instances}
                self.assertEqual(by_ver, {"5.0.0": ("ProjectA",), "5.1.0": ("ProjectB",)})
                self.assertEqual(
                    graph.version_conflicts,
                    {"GeWuYou.GFramework.Core": {"5.0.0": ("ProjectA",), "5.1.0": ("ProjectB",)}},
                )
                # Primary lookup entry must not mislabel ProjectA as 5.1.0.
                self.assertEqual(graph.packages["gewuyou.gframework.core"].version, "5.1.0")
                self.assertEqual(graph.packages["gewuyou.gframework.core"].projects, ("ProjectB",))

                rc_s, out_s, err_s = _run_cli(["--root", str(repo), "api", "search", "Core", "--json"])
                self.assertEqual(rc_s, 0, err_s)
                search_payload = json.loads(out_s)
                self.assertIn("GeWuYou.GFramework.Core", search_payload["versionConflicts"])
                self.assertEqual(len(search_payload["installedPackages"]), 2)
                cap_res = search_payload["results"][0]
                self.assertTrue(cap_res["versionConflict"])
                self.assertIn("CONFLICT", cap_res["statusTag"])

                # ai sync must fail fast without writing AGENTS.md when versions conflict.
                rc_sync, out_sync, _ = _run_cli(["--root", str(repo), "ai", "sync", "--json"])
                self.assertEqual(rc_sync, 1)
                sync_err = json.loads(out_sync)
                self.assertIn("GeWuYou.GFramework.Core", sync_err["versionConflicts"])
                self.assertFalse((repo / "AGENTS.md").exists())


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
                    mock.patch.object(ai_query.shutil, "which", return_value="/usr/bin/dnx"),
                    mock.patch.object(ai_query.subprocess, "run", return_value=fake_proc) as run_mock,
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
                    [
                        "dnx", "-y", "dotnet-inspect", "--", "member",
                        "GFramework.Core.Architecture.Architecture",
                        "--library", dll_expected, "--offline", "-v", "d",
                    ],
                )

                # 2. Show method with missing dnx (graceful note, no crash)
                with mock.patch.object(ai_query.shutil, "which", return_value=None):
                    rc_m, out_m, err_m = _run_cli([
                        "--root", str(repo), "api", "show", "Architecture.RegisterSystem``1", "--signatures",
                    ])
                self.assertEqual(rc_m, 0, err_m)
                self.assertIn("`system`", out_m)
                self.assertIn("System.ArgumentNullException", out_m)
                self.assertIn("dnx is not available on PATH", out_m)

                # 3. Exact xml_id overload lookup picks the requested overload deterministically
                rc_ov, out_ov, err_ov = _run_cli([
                    "--root", str(repo), "api", "show", "M:Example.Widget.Run(System.String)", "--json",
                ])
                self.assertEqual(rc_ov, 0, err_ov)
                ov_payload = json.loads(out_ov)
                self.assertEqual(ov_payload["xmlId"], "M:Example.Widget.Run(System.String)")
                self.assertIn("string command", ov_payload["summary"])

                rc_ov2, out_ov2, err_ov2 = _run_cli([
                    "--root", str(repo), "api", "show", "Example.Widget.Run(System.Int32)", "--json",
                ])
                self.assertEqual(rc_ov2, 0, err_ov2)
                self.assertEqual(json.loads(out_ov2)["xmlId"], "M:Example.Widget.Run(System.Int32)")

                # 4. Unknown symbol returns exit 1
                rc_miss, _, err_miss = _run_cli(["--root", str(repo), "api", "show", "NoSuchFrameworkType"])
                self.assertEqual(rc_miss, 1)
                self.assertIn("No installed XML documentation", err_miss)

    def test_api_show_and_search_resolve_generic_types_by_bare_angle_and_clr_names(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            repo, nuget = _create_fake_workspace(Path(tmp))
            grid_xml = nuget / "gewuyou.gframework.core/5.1.0/lib/net10.0/GeWuYou.GFramework.Core.xml"
            existing_xml = grid_xml.read_text(encoding="utf-8")
            generic_members = (
                '    <member name="T:GFramework.Gameplay.Grid.UniformSpatialHashGrid`1">\n'
                '      <summary>Generic spatial hash grid.</summary>\n'
                '    </member>\n'
                '    <member name="M:GFramework.Gameplay.Grid.UniformSpatialHashGrid`1.Insert(`0)">\n'
                '      <summary>Inserts an item.</summary>\n'
                '    </member>\n'
            )
            grid_xml.write_text(existing_xml.replace("</members>", generic_members + "  </members>"), encoding="utf-8")

            cap_path = nuget / "gewuyou.gframework.analyzers/5.1.0/ai/capability-map.json"
            cap_data = json.loads(cap_path.read_text(encoding="utf-8"))
            cap_data["capabilities"].append({
                "id": "gameplay-grid",
                "domain": "Gameplay",
                "intent": "Spatial hash grid",
                "packageId": "GeWuYou.GFramework.Core",
                "entryTypes": ["GFramework.Gameplay.Grid.UniformSpatialHashGrid<TItem>"],
            })
            cap_path.write_text(json.dumps(cap_data), encoding="utf-8")

            with mock.patch.dict(os.environ, {"NUGET_PACKAGES": ""}, clear=False):
                for query_name in (
                    "UniformSpatialHashGrid",
                    "UniformSpatialHashGrid<TItem>",
                    "UniformSpatialHashGrid`1",
                    "GFramework.Gameplay.Grid.UniformSpatialHashGrid",
                ):
                    rc, out, err = _run_cli(["--root", str(repo), "api", "show", query_name, "--json"])
                    self.assertEqual(rc, 0, f"{query_name}: {err}")
                    payload = json.loads(out)
                    self.assertTrue(payload["found"])
                    self.assertEqual(payload["xmlId"], "T:GFramework.Gameplay.Grid.UniformSpatialHashGrid`1")
                    self.assertEqual(len(payload["members"]), 1)
                    self.assertTrue(any(c["id"] == "gameplay-grid" for c in payload["capabilities"]))

    def test_api_shorthand_routes_symbol_directly_to_show_and_preserves_search_and_help(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            repo, _ = _create_fake_workspace(Path(tmp))
            with mock.patch.dict(os.environ, {"NUGET_PACKAGES": ""}, clear=False):
                rc, out, err = _run_cli(["--root", str(repo), "api", "Architecture", "--json"])
                self.assertEqual(rc, 0, err)
                payload = json.loads(out)
                self.assertTrue(payload["found"])
                self.assertEqual(payload["name"], "GFramework.Core.Architecture.Architecture")

                rc_flag, out_flag, err_flag = _run_cli(["--root", str(repo), "api", "--json", "Architecture"])
                self.assertEqual(rc_flag, 0, err_flag)
                self.assertEqual(json.loads(out_flag)["name"], "GFramework.Core.Architecture.Architecture")

                rc_search, out_search, err_search = _run_cli(["--root", str(repo), "api", "search", "Architecture", "--json"])
                self.assertEqual(rc_search, 0, err_search)
                self.assertIn("results", json.loads(out_search))

                with self.assertRaises(SystemExit) as help_exc:
                    _run_cli(["api", "--help"])
                self.assertEqual(help_exc.exception.code, 0)

    def test_api_show_signatures_retries_transient_lock_error_and_filters_godot_xml_noise(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            repo, nuget = _create_fake_workspace(Path(tmp))
            core_xml = nuget / "gewuyou.gframework.core/5.1.0/lib/net10.0/GeWuYou.GFramework.Core.xml"
            existing_xml = core_xml.read_text(encoding="utf-8")
            godot_noise = (
                '    <member name="T:GFramework.Godot.UI.SamplePopover">\n'
                '      <summary>Sample popover.</summary>\n'
                '    </member>\n'
                '    <member name="M:GFramework.Godot.UI.SamplePopover.Show(System.String)">\n'
                '      <summary>Shows the popover.</summary>\n'
                '    </member>\n'
                '    <member name="M:GFramework.Godot.UI.SamplePopover.GetGodotMethodList">\n'
                '      <summary>Generated Godot metadata.</summary>\n'
                '    </member>\n'
                '    <member name="M:GFramework.Godot.UI.SamplePopover.GetGodotPropertyList">\n'
                '      <summary>Generated Godot metadata.</summary>\n'
                '    </member>\n'
                '    <member name="M:GFramework.Godot.UI.SamplePopover.SaveGodotObjectData(Godot.Bridge.GodotSerializationInfo)">\n'
                '      <summary>Generated Godot serialization.</summary>\n'
                '    </member>\n'
                '    <member name="M:GFramework.Godot.UI.SamplePopover.RestoreGodotObjectData(Godot.Bridge.GodotSerializationInfo)">\n'
                '      <summary>Generated Godot serialization.</summary>\n'
                '    </member>\n'
                '    <member name="T:GFramework.Godot.UI.SamplePopover.MethodName">\n'
                '      <summary>Generated method names.</summary>\n'
                '    </member>\n'
                '    <member name="F:GFramework.Godot.UI.SamplePopover.MethodName.Show">\n'
                '      <summary>Generated method name field.</summary>\n'
                '    </member>\n'
            )
            core_xml.write_text(existing_xml.replace("</members>", godot_noise + "  </members>"), encoding="utf-8")

            with mock.patch.dict(os.environ, {"NUGET_PACKAGES": ""}, clear=False):
                rc, out, err = _run_cli(["--root", str(repo), "api", "show", "SamplePopover", "--json"])
                self.assertEqual(rc, 0, err)
                payload = json.loads(out)
                member_names = [m["name"] for m in payload["members"]]
                self.assertEqual(member_names, ["Show"])
                self.assertEqual(payload["members"][0]["signature"], "Show(string)")

                # Search must also exclude Godot-generated noise types/methods
                rc_s, out_s, err_s = _run_cli(["--root", str(repo), "api", "search", "GetGodotMethodList", "--json"])
                self.assertEqual(rc_s, 0, err_s)
                self.assertEqual(json.loads(out_s)["results"], [])

                # Transient file lock failure retries once and succeeds
                lock_fail = subprocess.CompletedProcess(
                    args=["dnx"],
                    returncode=1,
                    stdout="",
                    stderr="System.IO.IOException: The process cannot access the file because it is being used by another process.",
                )
                ok_proc = subprocess.CompletedProcess(args=["dnx"], returncode=0, stdout="| Show | void |", stderr="")
                with (
                    mock.patch.object(ai_query.shutil, "which", return_value="/usr/bin/dnx"),
                    mock.patch.object(ai_query.time, "sleep") as sleep_mock,
                    mock.patch.object(ai_query.subprocess, "run", side_effect=[lock_fail, ok_proc]) as run_mock,
                ):
                    rc_sig, out_sig, err_sig = _run_cli([
                        "--root", str(repo), "api", "show", "SamplePopover", "--signatures", "--json",
                    ])
                self.assertEqual(rc_sig, 0, err_sig)
                sig_payload = json.loads(out_sig)["signatures"]
                self.assertTrue(sig_payload["available"])
                self.assertEqual(run_mock.call_count, 2)
                sleep_mock.assert_called_once()

    def test_dotnet_inspect_windows_lock_retry_and_timeout_skips_subprocess(self) -> None:
        import types

        with tempfile.TemporaryDirectory() as tmp:
            dll_path = Path(tmp) / "GeWuYou.GFramework.Core.dll"
            dll_path.write_bytes(b"stub-dll")

            # 1) Contention on Windows retries LK_NBLCK, acquires lock, runs dnx, and unlocks with LK_UNLCK
            lock_calls: list[int] = []
            state = {"attempts": 0}

            def fake_locking_contention(_fd: int, mode: int, _nbytes: int) -> None:
                lock_calls.append(mode)
                if mode == 2:  # LK_NBLCK
                    state["attempts"] += 1
                    if state["attempts"] < 3:
                        raise OSError("Resource deadlock avoided / lock busy")

            fake_msvcrt_ok = types.SimpleNamespace(LK_NBLCK=2, LK_UNLCK=0, locking=fake_locking_contention)
            ok_proc = subprocess.CompletedProcess(args=["dnx"], returncode=0, stdout="public class Demo", stderr="")
            with (
                mock.patch.object(ai_query.sys, "platform", "win32"),
                mock.patch.dict(ai_query.sys.modules, {"msvcrt": fake_msvcrt_ok}),
                mock.patch.object(ai_query.shutil, "which", return_value="/usr/bin/dnx"),
                mock.patch.object(ai_query.time, "sleep") as sleep_mock,
                mock.patch.object(ai_query.subprocess, "run", return_value=ok_proc) as run_mock,
            ):
                res = ai_query._inspect_signatures("GFramework.Core.Demo", dll_path)

            self.assertTrue(res["available"])
            self.assertEqual(res["output"], "public class Demo")
            self.assertEqual(run_mock.call_count, 1)
            self.assertEqual(sleep_mock.call_count, 2)
            self.assertEqual(lock_calls, [2, 2, 2, 0])

            # 2) Persistent contention times out and NEVER invokes subprocess.run or LK_UNLCK
            timeout_calls: list[int] = []

            def fake_locking_always_busy(_fd: int, mode: int, _nbytes: int) -> None:
                timeout_calls.append(mode)
                raise OSError("lock held by another process")

            fake_msvcrt_timeout = types.SimpleNamespace(LK_NBLCK=2, LK_UNLCK=0, locking=fake_locking_always_busy)
            monotonic_values = iter([100.0, 100.1, 150.0])
            with (
                mock.patch.object(ai_query.sys, "platform", "win32"),
                mock.patch.dict(ai_query.sys.modules, {"msvcrt": fake_msvcrt_timeout}),
                mock.patch.object(ai_query.shutil, "which", return_value="/usr/bin/dnx"),
                mock.patch.object(ai_query.time, "monotonic", side_effect=lambda: next(monotonic_values)),
                mock.patch.object(ai_query.time, "sleep") as sleep_timeout_mock,
                mock.patch.object(ai_query.subprocess, "run") as run_timeout_mock,
            ):
                res_timeout = ai_query._inspect_signatures("GFramework.Core.Demo", dll_path)

            self.assertFalse(res_timeout["available"])
            self.assertIn("Failed to acquire dotnet-inspect lock", res_timeout["note"])
            self.assertIn("Timed out", res_timeout["note"])
            run_timeout_mock.assert_not_called()
            sleep_timeout_mock.assert_called_once()
            self.assertEqual(timeout_calls, [2, 2])

    def test_api_search_and_show_resolve_zero_dll_generated_symbols(self) -> None:
        repo_root = Path(__file__).resolve().parents[2]
        cap_map = repo_root / "ai" / "capability-map.json"
        with tempfile.TemporaryDirectory() as tmp:
            repo, _ = _create_fake_workspace(Path(tmp))
            with mock.patch.dict(os.environ, {"NUGET_PACKAGES": ""}, clear=False):
                for query, expected_name, expect_installed in (
                    ("AudioBuses", "GFramework.Godot.Generated.AudioBuses", True),
                    ("AudioBuses.Master", "GFramework.Godot.Generated.AudioBuses", True),
                    ("InputActions", "GFramework.Godot.Generated.InputActions", True),
                    ("LocalizationKeys.RawKeyPattern", "GFramework.Godot.Generated.LocalizationKeys", True),
                    ("SceneTree", "GFramework.Godot.SourceGenerators.Abstractions.SceneTreeAttribute", True),
                    ("GetNode", "GFramework.Godot.SourceGenerators.Abstractions.GetNodeAttribute", True),
                    ("BindNodeSignal", "GFramework.Godot.SourceGenerators.Abstractions.BindNodeSignalAttribute", True),
                    ("GFramework.Core.SourceGenerators.Abstractions.Bases.PriorityAttribute", "GFramework.Core.SourceGenerators.Abstractions.Bases.PriorityAttribute", False),
                    ("GFramework.Generated.Cqrs.CqrsRegistration", "GFramework.Generated.Cqrs.CqrsRegistration", False),
                ):
                    rc, out, err = _run_cli([
                        "--root", str(repo), "api", "search", query,
                        "--capability-map", str(cap_map), "--json",
                    ])
                    self.assertEqual(rc, 0, f"{query}: {err}")
                    results = json.loads(out)["results"]
                    hit = next((r for r in results if r.get("source") == "generated_symbol" and r.get("name") == expected_name), None)
                    self.assertIsNotNone(hit, f"Expected generated_symbol {expected_name} for query {query}")
                    self.assertEqual(hit["installed"], expect_installed, f"Unexpected install state for {expected_name}")

                for show_target, expected_name in (
                    ("AudioBuses", "GFramework.Godot.Generated.AudioBuses"),
                    ("[SceneTree]", "GFramework.Godot.SourceGenerators.Abstractions.SceneTreeAttribute"),
                    ("LocalizationKeys.RawKeyPattern", "GFramework.Godot.Generated.LocalizationKeys"),
                ):
                    rc_sh, out_sh, err_sh = _run_cli([
                        "--root", str(repo), "api", "show", show_target,
                        "--capability-map", str(cap_map), "--json",
                    ])
                    self.assertEqual(rc_sh, 0, f"{show_target}: {err_sh}")
                    sh_payload = json.loads(out_sh)
                    self.assertTrue(sh_payload["found"])
                    self.assertEqual(sh_payload["name"], expected_name)
                    self.assertTrue(sh_payload["members"])

    def test_stale_project_assets_older_than_lockfile_uses_lockfile_and_warns_without_conflict(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            repo = tmp_path / "post-pull-repo"
            nuget = tmp_path / "nuget"
            repo.mkdir()
            nuget.mkdir()

            # Pre-pull stale project.assets.json at 5.1.0
            assets_path = repo / "game/.godot/mono/temp/obj/project.assets.json"
            _write_json(
                assets_path,
                {
                    "version": 3,
                    "libraries": {
                        "GeWuYou.GFramework.Godot.All/5.1.0": {"type": "package"},
                        "GeWuYou.GFramework.Analyzers/5.1.0": {"type": "package"},
                    },
                    "project": {"restore": {"projectName": "SampleGame", "packagesPath": str(nuget)}},
                },
            )
            os.utime(assets_path, (1_700_000_000, 1_700_000_000))

            # Post-pull git-tracked lockfiles upgraded to 5.2.0 (newer mtime)
            game_lock = repo / "game/packages.Release.lock.json"
            (repo / "game/SampleGame.csproj").write_text("<Project />", encoding="utf-8")
            _write_json(
                game_lock,
                {
                    "version": 1,
                    "dependencies": {
                        "net10.0": {
                            "GeWuYou.GFramework.Godot.All": {"type": "Direct", "resolved": "5.2.0"},
                            "GeWuYou.GFramework.Analyzers": {"type": "Direct", "resolved": "5.2.0"},
                        }
                    },
                },
            )
            os.utime(game_lock, (1_700_001_000, 1_700_001_000))

            # Second project has only lockfile at 5.2.0
            (repo / "tests/SampleGame.Tests").mkdir(parents=True)
            (repo / "tests/SampleGame.Tests/SampleGame.Tests.csproj").write_text("<Project />", encoding="utf-8")
            _write_json(
                repo / "tests/SampleGame.Tests/packages.Release.lock.json",
                {
                    "version": 1,
                    "dependencies": {
                        "net10.0": {
                            "GeWuYou.GFramework.Analyzers": {"type": "Direct", "resolved": "5.2.0"},
                        }
                    },
                },
            )

            # Populate 5.2.0 metadata in NuGet cache
            analyzers_dir = nuget / "gewuyou.gframework.analyzers" / "5.2.0"
            _write_json(analyzers_dir / "ai/capability-map.json", {"schemaVersion": 1, "capabilities": []})
            (analyzers_dir / "skills/gframework-demo").mkdir(parents=True)
            (analyzers_dir / "skills/gframework-demo/SKILL.md").write_text("# Demo\n", encoding="utf-8")

            with mock.patch.dict(os.environ, {"NUGET_PACKAGES": ""}, clear=False):
                graph = ai_discovery.discover_package_graph(repo)
                self.assertEqual(graph.primary_version, "5.2.0")
                self.assertEqual(graph.version_conflicts, {})
                self.assertTrue(any("gft restore" in w for w in graph.warnings))

                rc_sync, out_sync, err_sync = _run_cli(["--root", str(repo), "ai", "sync"])
                self.assertEqual(rc_sync, 0, err_sync)
                self.assertIn("gft restore", err_sync)

                rc_chk, out_chk, err_chk = _run_cli(["--root", str(repo), "ai", "sync", "--check"])
                self.assertEqual(rc_chk, 0, err_chk)
                self.assertIn("PASS", out_chk)
                self.assertIn("gft restore", err_chk)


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

    def test_ai_sync_fails_explicitly_when_no_metadata_discovered(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            rc, out, _ = _run_cli(["--root", str(root), "ai", "sync", "--json"])
            self.assertEqual(rc, 1)
            payload = json.loads(out)
            self.assertIn("No GFramework AI metadata found", payload["error"])
            self.assertFalse((root / "AGENTS.md").exists())

    def test_ai_sync_rejects_symlinks_in_agents_and_skills(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            repo, _ = _create_fake_workspace(tmp_path)
            outside = tmp_path / "outside-secret.txt"
            outside.write_text("DO NOT TOUCH\n", encoding="utf-8")
            outside_dir = tmp_path / "outside-dir"
            outside_dir.mkdir()
            (outside_dir / "keep.txt").write_text("KEEP\n", encoding="utf-8")

            with mock.patch.dict(os.environ, {"NUGET_PACKAGES": ""}, clear=False):
                # 1. Symlinked AGENTS.md
                (repo / "AGENTS.md").symlink_to(outside)
                rc_a, _, err_a = _run_cli(["--root", str(repo), "ai", "sync"])
                self.assertEqual(rc_a, 1)
                self.assertIn("symlink", err_a.lower())
                self.assertEqual(outside.read_text(encoding="utf-8"), "DO NOT TOUCH\n")
                (repo / "AGENTS.md").unlink()

                # 2. Symlinked managed skill directory pointing outside checkout
                skills_dir = repo / ".agents/skills"
                skills_dir.mkdir(parents=True)
                (skills_dir / "gframework-architecture").symlink_to(outside_dir)
                rc_s, _, err_s = _run_cli(["--root", str(repo), "ai", "sync"])
                self.assertEqual(rc_s, 1)
                self.assertIn("symlink", err_s.lower())
                self.assertTrue((outside_dir / "keep.txt").is_file())
                (skills_dir / "gframework-architecture").unlink()

                # 3. Nested symlink inside a managed skill directory
                nested_skill = skills_dir / "gframework-architecture"
                nested_skill.mkdir(parents=True)
                (nested_skill / "SKILL.md").symlink_to(outside)
                rc_n, _, err_n = _run_cli(["--root", str(repo), "ai", "sync"])
                self.assertEqual(rc_n, 1)
                self.assertIn("symlink", err_n.lower())
                self.assertEqual(outside.read_text(encoding="utf-8"), "DO NOT TOUCH\n")

    def test_ai_sync_handles_directory_file_replacement_and_empty_dir_pruning(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            repo, nuget = _create_fake_workspace(Path(tmp))
            # Add a nested file to source skill
            src_nested = nuget / "gewuyou.gframework.analyzers/5.1.0/skills/gframework-architecture/refs/guide.md"
            src_nested.parent.mkdir(parents=True)
            src_nested.write_text("# Guide\n", encoding="utf-8")

            # Create conflicting types in destination:
            # - SKILL.md is a directory instead of a file
            # - refs is a regular file instead of a directory
            # - stale_empty is a leftover empty directory
            dest_skill = repo / ".agents/skills/gframework-architecture"
            (dest_skill / "SKILL.md/sub").mkdir(parents=True)
            (dest_skill / "SKILL.md/sub/x.txt").write_text("x", encoding="utf-8")
            (dest_skill / "refs").write_text("file-blocking-dir", encoding="utf-8")
            (dest_skill / "stale_empty/deep").mkdir(parents=True)

            with mock.patch.dict(os.environ, {"NUGET_PACKAGES": ""}, clear=False):
                rc_sync, _, err_sync = _run_cli(["--root", str(repo), "ai", "sync"])
                self.assertEqual(rc_sync, 0, err_sync)
                self.assertTrue((dest_skill / "SKILL.md").is_file())
                self.assertTrue((dest_skill / "refs/guide.md").is_file())
                self.assertFalse((dest_skill / "stale_empty").exists())

                rc_chk, _, err_chk = _run_cli(["--root", str(repo), "ai", "sync", "--check"])
                self.assertEqual(rc_chk, 0, err_chk)

    def test_discover_package_graph_ignores_worktrees_and_build_dirs(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            repo, nuget = _create_fake_workspace(root)

            # Seed stale conflicting older-version lockfiles and assets inside .worktrees/ and bin/.
            stale_lock = repo / ".worktrees" / "01" / "game" / "packages.lock.json"
            stale_lock.parent.mkdir(parents=True)
            stale_lock.write_text(
                json.dumps({
                    "version": 1,
                    "dependencies": {
                        "net10.0": {
                            "GeWuYou.GFramework.Godot": {"resolved": "4.1.0"},
                            "GeWuYou.GFramework.Analyzers": {"resolved": "4.1.0"},
                        }
                    },
                }),
                encoding="utf-8",
            )
            stale_assets = repo / ".worktrees" / "02" / "game" / "obj" / "project.assets.json"
            stale_assets.parent.mkdir(parents=True)
            stale_assets.write_text(
                json.dumps({
                    "project": {"restore": {"projectName": "StaleWorktree", "packagesPath": str(nuget)}},
                    "libraries": {"GeWuYou.GFramework.Godot/3.8.1": {"type": "package"}},
                }),
                encoding="utf-8",
            )
            stale_bin = repo / "bin" / "obj" / "project.assets.json"
            stale_bin.parent.mkdir(parents=True)
            stale_bin.write_text(
                json.dumps({
                    "project": {"restore": {"projectName": "StaleBin", "packagesPath": str(nuget)}},
                    "libraries": {"GeWuYou.GFramework.Godot/3.5.0": {"type": "package"}},
                }),
                encoding="utf-8",
            )

            with mock.patch.dict(os.environ, {"NUGET_PACKAGES": str(nuget)}, clear=False):
                graph = ai_discovery.discover_package_graph(repo)
            self.assertEqual(graph.primary_version, "5.1.0")
            self.assertEqual(graph.version_conflicts, {})
            self.assertFalse(any(p.startswith(".worktrees/") or p.startswith("bin/") for p in graph.discovered_files))

    def test_repo_shipped_ai_capability_map_and_skills_sync_within_budget(self) -> None:
        repo_root = Path(__file__).resolve().parents[2]
        cap_map = repo_root / "ai" / "capability-map.json"
        skills_src = repo_root / "ai" / "skills"
        self.assertTrue(cap_map.is_file(), f"Expected shipped capability map at {cap_map}")
        self.assertTrue(skills_src.is_dir(), f"Expected shipped skills dir at {skills_src}")

        with tempfile.TemporaryDirectory() as tmp:
            workspace = Path(tmp)
            rc, out, err = _run_cli([
                "--root", str(workspace),
                "ai", "sync",
                "--capability-map", str(cap_map),
                "--skills-source", str(skills_src),
                "--json",
            ])
            self.assertEqual(rc, 0, err)
            payload = json.loads(out)
            self.assertLessEqual(payload["blockBytes"], 4096)
            self.assertEqual(
                sorted(payload["skillsAdded"]),
                [
                    "gframework-gameplay-determinism",
                    "gframework-godot-runtime",
                    "gframework-persistence-saves",
                    "gframework-sourcegen-analyzers",
                ],
            )
            rc_chk, _, err_chk = _run_cli([
                "--root", str(workspace),
                "ai", "sync", "--check",
                "--capability-map", str(cap_map),
                "--skills-source", str(skills_src),
            ])
            self.assertEqual(rc_chk, 0, err_chk)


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

            # Missing .local/ai-venv python fails with actionable message
            rc_missing, _, err_missing = _run_cli([
                "--root", str(root), "ai-editor", "call", "scene_tree",
            ])
            self.assertEqual(rc_missing, 1)
            self.assertIn("gft ai-editor install", err_missing)

            # Present .local/ai-venv python invokes subprocess.run using venv python and PYTHONPATH
            fake_venv_py = ai_editor.python(root)
            fake_venv_py.parent.mkdir(parents=True, exist_ok=True)
            fake_venv_py.write_text("", encoding="utf-8")
            fake_proc = subprocess.CompletedProcess(args=[str(fake_venv_py)], returncode=0)
            with mock.patch.object(cli.subprocess, "run", return_value=fake_proc) as run_mock:
                rc_call, _, err_call = _run_cli([
                    "--root", str(root), "ai-editor", "call", "scene_tree", "--arguments", '{"depth":2}', "--timeout", "45",
                ])
            self.assertEqual(rc_call, 0, err_call)
            run_mock.assert_called_once()
            cmd_args = run_mock.call_args[0][0]
            self.assertEqual(cmd_args[0], str(fake_venv_py))
            self.assertEqual(cmd_args[1], "-c")
            self.assertEqual(cmd_args[3], str(root.resolve()))
            self.assertEqual(
                json.loads(cmd_args[4]),
                ["scene_tree", "--arguments", '{"depth":2}', "--timeout", "45"],
            )
            self.assertEqual(cmd_args[5], "game")
            call_env = run_mock.call_args[1]["env"]
            expected_pkg_root = str(Path(cli.__file__).resolve().parent.parent)
            self.assertIn(expected_pkg_root, call_env["PYTHONPATH"].split(os.pathsep))


if __name__ == "__main__":
    unittest.main()
