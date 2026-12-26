# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Exercise the published Python interfaces without installing an editor."""
from pathlib import Path
import subprocess
import json
import hashlib
import shutil
import re
import os
from concurrent.futures import ThreadPoolExecutor
from threading import Event
import sys
import tempfile
import unittest
from unittest.mock import patch, Mock
import zipfile

from gframework_game_tools import (
    ai_editor,
    audit,
    development as dev,
    export,
    quality,
    release,
    runtime,
    snapshot,
    snapshot_gitea,
    snapshot_release,
    test_runners,
    toolchain,
    __version__,
)


class GameToolsTests(unittest.TestCase):
    def test_vendor_snapshot_detects_changes(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            (root / "dev.py").touch()
            command = [sys.executable, str(Path(__file__).with_name("vendor.py")), work, "--version", __version__]
            subprocess.run(command, check=True)
            subprocess.run(command + ["--check"], check=True)
            license_path = root / "gframework_game_tools" / "LICENSE"
            self.assertTrue(license_path.is_file())
            self.assertIn("Apache License", license_path.read_text(encoding="utf-8"))
            source = root / "gframework_game_tools" / "runtime.py"
            original = source.read_bytes()
            source.write_bytes(original.replace(b"\n", b"\r\n"))
            self.assertNotEqual(subprocess.run(command + ["--check"], capture_output=True).returncode, 0)
            source.write_bytes(original)
            extra = root / "gframework_game_tools" / "obsolete.py"
            extra.touch()
            self.assertNotEqual(subprocess.run(command + ["--check"], capture_output=True).returncode, 0)
            extra.unlink()
            (root / "gframework_game_tools" / "runtime.py").write_text("changed")
            self.assertNotEqual(subprocess.run(command + ["--check"], capture_output=True).returncode, 0)

    def test_restore_is_locked_and_explicit(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            commands = []
            args = dict(solution=root / "App.sln", game_project=root / "Game.csproj",
                        core_project=root / "Rules.csproj", test_projects=(), runtime_platforms={},
                        execute=lambda cmd, *_: commands.append(cmd))
            with self.assertRaises(toolchain.ToolError):
                dev.restore_profile("dotnet", {}, "Release", None, False, 20, **args)
            (root / "packages.Release.lock.json").touch()
            dev.restore_profile("dotnet", {}, "Release", None, False, 20, **args)
            self.assertIn("--locked-mode", commands[0])
            self.assertIn("--no-build", dev.dotnet_command("dotnet", "test", root / "App.sln"))

    def test_capture_drops_desktop_and_disables_audio(self):
        with patch.object(dev.shutil, "which", return_value="/bin/xvfb-run"):
            def verify(cmd, env, *_args, **kwargs):
                self.assertNotIn("DISPLAY", env)
                self.assertNotIn("WAYLAND_DISPLAY", env)
                self.assertIn("Dummy", cmd)
                self.assertTrue(kwargs["require_marker"])
            dev.run_isolated_capture(Path("godot"), {"DISPLAY": ":0", "WAYLAND_DISPLAY": "test"},
                                     "1280x720", ["--capture", "test.png"], 20, game=Path("game"), execute=verify)
        with self.assertRaises(toolchain.ToolError):
            dev.check_marker("PASSING", "PASS", "smoke")

    def test_archive_and_quality_policy(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            archive = root / "fixture.zip"
            with zipfile.ZipFile(archive, "w") as output:
                output.writestr("../outside", "x")
            with self.assertRaises(toolchain.ToolError):
                toolchain.extract_checked(archive, root / "dest")
            shader = root / "game/addons/a.gdshader"
            shader.parent.mkdir(parents=True)
            shader.touch()
            self.assertNotIn("game/addons/a.gdshader", quality.discover_files(root))
            self.assertIn("game/addons/a.gdshader", quality.discover_files(root, excluded_prefixes=()))
            self.assertEqual(runtime.status(root)["status"], "stopped")
            with self.assertRaises(toolchain.ToolError):
                export.validate_pe_version("1.2")

    def test_partial_templates_cannot_satisfy_all(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            (root / "version.txt").write_text(toolchain.EXPORT_TEMPLATES_VERSION)
            (root / "windows_release_x86_64.exe").write_bytes(b"stub")
            self.assertTrue(toolchain._templates_ready(root, toolchain.TEMPLATE_PROFILES["windows"]))
            self.assertFalse(toolchain._templates_ready(root, None))
            files = {p.name: p.stat().st_size for p in root.iterdir()}
            (root / ".gframework-all.json").write_text(json.dumps({
                "sha512": toolchain.EXPORT_TEMPLATES_ARCHIVE[1], "files": files}))
            self.assertTrue(toolchain._templates_ready(root, None))
            (root / "windows_release_x86_64.exe").unlink()
            self.assertFalse(toolchain._templates_ready(root, None))

    @unittest.skipUnless(sys.platform.startswith("linux") or os.name == "nt", "Desktop export hosts")
    def test_smoke_never_accepts_past_output(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            platform = "windows" if os.name == "nt" else "linux"
            exe = root / ("game.exe" if os.name == "nt" else "game.x86_64")
            exe.touch()
            exe.with_suffix(".pck").touch()
            log = root / "artifacts/logs" / f"godot-export-opening-{platform}.log"
            log.parent.mkdir(parents=True)
            log.write_text("OK\n")
            def execute(args, *_):
                Path(args[args.index("--log-file") + 1]).write_text("no result\n")
                return ""
            run = Mock(side_effect=execute)
            with self.assertRaises(toolchain.ToolError):
                export.run_export_smoke_impl(root, exe, 30, execute_fn=run,
                                             error_line_re=re.compile("ERROR:"), marker="OK")
            run.assert_called_once()
            self.assertNotIn("OK", log.read_text())

    def test_quality_scans_only_governed_files(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            subprocess.run(["git", "init", "-q"], cwd=root, check=True)
            (root / "scripts").mkdir()
            name = "scripts/sample.py" if os.name == "nt" else 'scripts/a"\nb.py'
            (root / name).write_text('s = "<auto-generated>"\n')
            (root / "scripts/auto.py").write_text("# <auto-generated />\n")
            (root / "large.zip").touch()
            read = Path.read_text
            def checked(path, **kwargs):
                self.assertNotEqual(path.suffix, ".zip")
                return read(path, **kwargs)
            with patch.object(Path, "read_text", checked):
                self.assertEqual(list(quality.scan_repository(root)["measured"]), [name])
            with self.assertRaises(SystemExit), patch.object(sys, "stderr"):
                quality.main([str(root), "--write-baseline", "--check-monotonicity"])
            self.assertFalse((root / quality.DEFAULT_BASELINE_REL).exists())
            scan = {"measured": {name: {"lines": 650, "category": "script_py"}}, "exempt_paths": set()}
            baseline = {"limits": quality.DEFAULT_LIMITS, "files": {name: 600}}
            self.assertFalse(quality.tighten_baseline(scan, baseline)["files"])

    def test_concurrent_export_never_reads_another_stamp(self):
        with tempfile.TemporaryDirectory() as work, ThreadPoolExecutor(max_workers=1) as executor:
            path = Path(work) / "export_presets.cfg"
            original = b'[preset.0]\r\nname="Windows Desktop"\r\n[preset.0.options]\r\n'
            path.write_bytes(original)
            waiting = Event()
            actual = export.state_lock

            def observe_lock(directory, **kwargs):
                waiting.set()
                return actual(directory, **kwargs)

            def second():
                with export.temporary_export_preset_version(path, "Windows Desktop", "2.0.0.0"):
                    self.assertIn("2.0.0.0", path.read_text())
                    raise RuntimeError("failed export")

            with export.temporary_export_preset_version(path, "Windows Desktop", "1.0.0.0"):
                with patch.object(export, "state_lock", side_effect=observe_lock):
                    result = executor.submit(second)
                    self.assertTrue(waiting.wait(5))
                    self.assertFalse(result.done())
                    self.assertIn("1.0.0.0", path.read_text())
            with self.assertRaisesRegex(RuntimeError, "failed export"):
                result.result(timeout=5)
            self.assertEqual(path.read_bytes(), original)

    def test_preset_without_final_newline(self):
        raw = '[preset.0]\nname="Windows Desktop"\n[preset.0.options]\nlast=true'
        updated = export._stamp_export_preset_version(raw, "Windows Desktop", "1.0.0.0")
        self.assertIn("\nlast=true\napplication/file_version=", updated)

    def test_python_exemption_requires_comment_token(self):
        marker = "# file-size:ignore reason=fixture"
        self.assertFalse(quality.parse_ignore_markers("scripts/a.py", '"""\n' + marker + '\n"""')[0])
        self.assertTrue(quality.parse_ignore_markers("scripts/a.py", marker)[0])

    def test_sdk_selected_in_project_directory(self):
        root = Path.cwd()
        with patch.object(toolchain.subprocess, "run") as run, patch.object(Path, "is_file", return_value=True):
            run.return_value = subprocess.CompletedProcess([], 0, "10.0.115\n")
            with self.assertRaisesRegex(toolchain.ToolError, "global.json"):
                toolchain.dotnet_environment(root)
            run.return_value = subprocess.CompletedProcess([], 0, toolchain.SDK_VERSION + "\n")
            toolchain.dotnet_environment(root)
            self.assertEqual(run.call_args.kwargs["cwd"], root)
            self.assertEqual(run.call_args.args[0][-1], "--version")

    def test_portable_editor_templates(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work).resolve()
            binary = root / "engine"
            (root / "._sc_").touch()
            expected = root / "editor_data" / "export_templates" / toolchain.EXPORT_TEMPLATES_VERSION
            with patch.dict(os.environ, {"GODOT_BIN": str(binary)}):
                self.assertEqual(toolchain.export_templates_dir(), expected)
            self.assertEqual(toolchain.export_templates_dir(binary), expected)

    @unittest.skipUnless(sys.platform.startswith("linux"), "Separate Linux filesystems")
    def test_install_templates_to_symlink_on_another_volume(self):
        ram = Path("/dev/shm")
        if not ram.is_dir() or not os.access(ram, os.W_OK):
            self.skipTest("No writable tmpfs")
        with tempfile.TemporaryDirectory() as local, tempfile.TemporaryDirectory(dir=ram) as remote:
            root = Path(local)
            if root.stat().st_dev == Path(remote).stat().st_dev:
                self.skipTest("Second filesystem unavailable")
            link = root / "linked-templates"
            link.symlink_to(remote, target_is_directory=True)
            payload = root / "new-template"
            payload.write_bytes(b"new")
            existing = link / "existing"
            existing.write_bytes(b"old")
            with patch.object(shutil, "copy2", side_effect=OSError("simulated copy error")):
                with self.assertRaisesRegex(OSError, "simulated copy error"):
                    toolchain._publish_template(payload, existing)
            self.assertEqual(existing.read_bytes(), b"old")
            self.assertFalse(list(link.glob(".publish-*")))
            toolchain._publish_template(payload, existing)
            self.assertEqual(existing.read_bytes(), b"new")
            archive = root / "fixture.tpz"
            with zipfile.ZipFile(archive, "w") as output:
                output.writestr("templates/version.txt", toolchain.EXPORT_TEMPLATES_VERSION)
                output.writestr("templates/linux_release.x86_64", b"binary")
                output.writestr("templates/subdir/optional", b"extra")
            digest = hashlib.sha512(archive.read_bytes()).hexdigest()

            def copy_fixture(_url, target, **_kwargs):
                shutil.copyfile(archive, target)

            with patch.object(toolchain, "export_templates_dir", return_value=link), \
                    patch.object(toolchain, "EXPORT_TEMPLATES_ARCHIVE", ("fixture.tpz", digest)), \
                    patch.object(toolchain, "download", side_effect=copy_fixture) as download:
                self.assertEqual(toolchain.bootstrap_templates("all"), link)
                self.assertEqual((link / "subdir/optional").read_bytes(), b"extra")
                self.assertTrue(toolchain._templates_ready(link, None))
                self.assertEqual(toolchain.bootstrap_templates("all"), link)
                download.assert_called_once()
                self.assertFalse(list(link.rglob("*.tmp")))

    def test_release_semver_and_pre_1_0_rules(self):
        self.assertEqual(release.release_level([("feat(ui): add panel", "")]), "minor")
        self.assertEqual(release.release_level([("fix: bug", "")]), "patch")
        self.assertEqual(release.release_level([("feat!: breaking", "")]), "major")
        self.assertEqual(release.release_level([("chore: docs", "")]), None)

        pre1 = release.next_stable_version(["v0.1.0"], [("feat!: big break", "")], "0.1.0")
        self.assertEqual(pre1["tag"], "v0.2.0")
        self.assertTrue(pre1["prerelease"])

        promoted = release.next_stable_version(["v0.2.0"], [], "0.1.0", release_mode="promote_1_0_0")
        self.assertEqual(promoted["tag"], "v1.0.0")
        self.assertFalse(promoted["prerelease"])

        post1 = release.next_stable_version(["v1.0.0"], [("feat!: major change", "")], "0.1.0")
        self.assertEqual(post1["tag"], "v2.0.0")
        self.assertFalse(post1["prerelease"])

        no_rel = release.next_stable_version(["v1.0.0"], [("docs: readme", ""), ("chore: ci", "")], "0.1.0")
        self.assertFalse(no_rel["releasable"])
        self.assertIsNone(no_rel["tag"])

    def test_snapshot_packaging_and_pruning_rules(self):
        cfg = snapshot.SnapshotConfig(app_name="SampleApp", exe_name="SampleApp.exe")
        self.assertEqual(
            snapshot.parse_snapshot_artifact_name("SampleApp-0.1.0-dev.12-abcdef1-win-x64", cfg),
            (0, 1, 0, 12),
        )
        self.assertIsNone(snapshot.parse_snapshot_artifact_name("OtherApp-0.1.0-dev.12-abcdef1-win-x64", cfg))

        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            bundle = root / "SampleApp-0.1.0-dev.1-abcdef1-win-x64"
            (bundle / "data_SampleApp_windows_x86_64").mkdir(parents=True)
            (bundle / "SampleApp.exe").write_bytes(b"exe")
            (bundle / "SampleApp.pck").write_bytes(b"pck")
            (bundle / "data_SampleApp_windows_x86_64" / "SampleApp.dll").write_bytes(b"dll")
            checked = snapshot.verify_export_bundle(bundle, "SampleApp.exe")
            self.assertEqual(checked["data_file_count"], 1)
            archive = root / "out.zip"
            digest, size = snapshot.create_verified_zip(bundle, archive)
            self.assertEqual(len(digest), 64)
            self.assertGreater(size, 0)

        self.assertEqual(snapshot_gitea.validate_server_origin("https://git.example.test/"), "https://git.example.test")
        with self.assertRaises(snapshot.SnapshotError):
            snapshot_gitea.validate_server_origin("https://" + "alice" + "@" + "git.example.test")
        with self.assertRaises(snapshot.SnapshotError):
            snapshot_gitea.validate_server_origin("https://git.example.test?query=1")

        fake_api = Mock()
        fake_api.run_artifacts.return_value = [
            {"id": 30, "name": "SampleApp-0.1.0-dev.3-aaaaaaa-win-x64", "size_in_bytes": 100, "expired": False},
        ]
        fake_api.repo_artifacts.return_value = [
            {"id": 10, "name": "SampleApp-0.1.0-dev.1-1111111-win-x64", "size_in_bytes": 100, "created_at": "2026-01-01"},
            {"id": 20, "name": "SampleApp-0.1.0-dev.2-2222222-win-x64", "size_in_bytes": 100, "created_at": "2026-01-02"},
            {"id": 30, "name": "SampleApp-0.1.0-dev.3-aaaaaaa-win-x64", "size_in_bytes": 100, "created_at": "2026-01-03"},
            {"id": 99, "name": "unrelated-artifact", "size_in_bytes": 50},
        ]
        report = snapshot_gitea.prune_snapshot_artifacts(
            fake_api,
            "owner/sample",
            config=cfg,
            run_id=7,
            expected_name="SampleApp-0.1.0-dev.3-aaaaaaa-win-x64",
            keep=2,
            dry_run=False,
        )
        self.assertEqual([item["id"] for item in report["kept"]], [30, 20])
        self.assertEqual([item["id"] for item in report["deleted"]], [10])
        fake_api.delete_artifact.assert_called_once_with("owner/sample", 10)
        notes = snapshot_release.render_release_notes({
            "app": "SampleApp",
            "tag": "v0.1.0",
            "version": "0.1.0",
            "pe_version": "0.1.0.0",
            "revision": "a" * 40,
            "archive_name": "SampleApp.zip",
            "archive_size": 123,
            "archive_sha256": "b" * 64,
        })
        self.assertIn("SampleApp v0.1.0", notes)

    def test_ai_editor_audit_and_test_runners(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            pair = ai_editor.choose_ports(root, None, None)
            self.assertNotEqual(pair["http_port"], pair["ws_port"])
            ai_editor.configure(root, pair, mcp_server_name="sample-godot")
            mcp_cfg = json.loads((root / ".local/mcp.wsl.json").read_text(encoding="utf-8"))
            self.assertIn("sample-godot", mcp_cfg["mcpServers"])

            out_dir = root / "audit-out"
            out_dir.mkdir()
            (out_dir / "01_screen.png").write_bytes(b"png")
            manifest = {
                "schemaVersion": 1,
                "resolution": "1280x720",
                "viewportWidth": 1280,
                "viewportHeight": 720,
                "generatedAtUtc": "2026-01-01T00:00:00Z",
                "overallPass": True,
                "totalErrors": 0,
                "totalWarnings": 0,
                "screens": [
                    {
                        "screenId": "opening",
                        "fileName": "01_screen.png",
                        "title": "Opening",
                        "width": 1280,
                        "height": 720,
                        "fileSizeBytes": 3,
                        "isNonBlank": True,
                        "hudCoveragePercent": 12.5,
                        "visibleControls": 10,
                        "overlapCount": 0,
                        "viewportClipCount": 0,
                        "labelTruncationCount": 0,
                        "unlocalizedKeyCount": 0,
                        "smallButtonCount": 0,
                        "contrast": {"minContrastRatio": 5.2, "meanContrastRatio": 7.1},
                        "issues": [],
                        "metadata": {"phase": "Title"},
                    }
                ],
            }
            (out_dir / "audit_manifest.json").write_text(json.dumps(manifest), encoding="utf-8")
            parsed = audit.verify_and_render_manifest(
                out_dir,
                ("01_screen.png",),
                title="Sample Audit",
                metadata_columns=(("Phase", "phase"),),
            )
            self.assertTrue(parsed["overallPass"])
            report_text = (out_dir / "audit-report.md").read_text(encoding="utf-8")
            self.assertIn("Sample Audit", report_text)
            self.assertIn("Title", report_text)

            # Empty screens or unsupported schemaVersion must be rejected even when overallPass is True.
            bad_manifest = dict(manifest, screens=[])
            (out_dir / "audit_manifest.json").write_text(json.dumps(bad_manifest), encoding="utf-8")
            with self.assertRaises(toolchain.ToolError):
                audit.verify_and_render_manifest(out_dir, ("01_screen.png",))

            # Multiline PackedStringArray plugins must be preserved across ai_editor enable/cleanup.
            (root / "game").mkdir()
            project_godot = root / "game/project.godot"
            original_project = (
                '[editor_plugins]\n\n'
                'enabled=PackedStringArray(\n'
                '"res://addons/other/plugin.cfg"\n'
                ')\n'
            )
            project_godot.write_text(original_project, encoding="utf-8")
            ai_editor.enable(root)
            enabled_text = project_godot.read_text(encoding="utf-8")
            self.assertIn("res://addons/other/plugin.cfg", enabled_text)
            self.assertIn(ai_editor.PLUGIN_ENTRY, enabled_text)
            ai_editor.cleanup(root)
            self.assertEqual(project_godot.read_text(encoding="utf-8"), original_project)

            port = test_runners.allocate_udp_port()
            self.assertGreater(port, 0)
            captured: list[tuple[list[str], dict[str, str]]] = []
            (root / "reports").mkdir()
            (root / "reports/out.json").write_text("stale", encoding="utf-8")

            def fake_nunit_run(cmd, env, _label, _timeout):
                captured.append((cmd, env))
                res_dir = Path(cmd[cmd.index("--results-directory") + 1])
                (res_dir / "results.trx").write_text(
                    '<TestRun><ResultSummary><Counters total="2" executed="2" passed="2" /></ResultSummary></TestRun>',
                    encoding="utf-8",
                )
                (root / "reports/out.json").write_text("{}", encoding="utf-8")

            test_runners.run_nunit_category_suite(
                root,
                root / "Tests.csproj",
                "BalanceSim",
                "dotnet",
                {"BASE": "1"},
                env_overrides={"RUNS": "5"},
                out_dir=Path("reports"),
                report_dir_env="REPORT_DIR",
                expected_files=("out.json",),
                execute_fn=fake_nunit_run,
            )
            self.assertIn("Category=BalanceSim", captured[0][0])
            self.assertEqual(captured[0][1]["RUNS"], "5")
            self.assertEqual(captured[0][1]["REPORT_DIR"], str((root / "reports").resolve()))

            # 0 executed tests must fail even with a zero exit code.
            def fake_empty_run(cmd, _env, _label, _timeout):
                res_dir = Path(cmd[cmd.index("--results-directory") + 1])
                (res_dir / "results.trx").write_text(
                    '<TestRun><ResultSummary><Counters total="0" executed="0" passed="0" /></ResultSummary></TestRun>',
                    encoding="utf-8",
                )

            with self.assertRaises(toolchain.ToolError):
                test_runners.run_nunit_category_suite(
                    root, root / "Tests.csproj", "MissingCategory", "dotnet", {}, execute_fn=fake_empty_run
                )

            host_text, client_text = test_runners.run_dual_process_smoke(
                root=root,
                environment=dict(os.environ),
                timeout=15,
                label="dual-smoke",
                host_cmd=[sys.executable, "-c", "print('HOST_OK')"],
                client_cmd=[sys.executable, "-c", "print('CLIENT_OK')"],
                host_log=root / "logs/host.log",
                client_log=root / "logs/client.log",
                host_marker="HOST_OK",
                client_marker="CLIENT_OK",
                error_line_re=re.compile(r"^ERROR:", re.M),
            )
            self.assertIn("HOST_OK", host_text)
            self.assertIn("CLIENT_OK", client_text)

    def test_publish_release_lifecycle_and_guards(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            archive = root / "SampleApp-v0.1.0-win-x64.zip"
            archive.write_bytes(b"zip-payload")
            archive_sha = snapshot.sha256_file(archive)
            checksums = root / "SHA256SUMS.txt"
            checksums.write_text(f"{archive_sha}  {archive.name}\n", encoding="utf-8")
            checksums_sha = snapshot.sha256_file(checksums)
            revision = "a" * 40
            manifest = {
                "app": "SampleApp",
                "tag": "v0.1.0",
                "version": "0.1.0",
                "major": 0,
                "pe_version": "0.1.0.0",
                "prerelease": True,
                "revision": revision,
                "archive_path": str(archive),
                "archive_name": archive.name,
                "archive_sha256": archive_sha,
                "archive_size": archive.stat().st_size,
                "checksums_path": str(checksums),
            }

            # 1. Fresh publication creates tag, draft release, uploads both assets, and publishes.
            api = Mock()
            api.tag.side_effect = [None, {"commit": {"sha": revision}}]
            api.release_by_tag.return_value = None
            api.create_release.return_value = {"id": 42, "assets": []}
            api.release_by_id.return_value = {
                "id": 42,
                "html_url": "https://git.example.test/o/r/releases/v0.1.0",
                "assets": [
                    {"name": archive.name, "size": archive.stat().st_size},
                    {"name": checksums.name, "size": checksums.stat().st_size},
                ],
            }
            api.update_release.return_value = {"html_url": "https://git.example.test/o/r/releases/v0.1.0"}
            receipt = snapshot_release.publish_release(api, "owner/sample", manifest)
            self.assertEqual(receipt["release_id"], 42)
            self.assertEqual(api.upload_release_asset.call_count, 2)
            api.create_tag.assert_called_once()
            api.update_release.assert_called_once()

            # 2. Tag pointing to another commit is rejected.
            bad_tag_api = Mock()
            bad_tag_api.tag.return_value = {"commit": {"sha": "b" * 40}}
            with self.assertRaises(snapshot.SnapshotError):
                snapshot_release.publish_release(bad_tag_api, "owner/sample", manifest)

            # 3. Partial-upload retry verifies existing archive SHA-256 and uploads only missing checksums.
            retry_api = Mock()
            retry_api.tag.return_value = {"commit": {"sha": revision}}
            retry_api.release_by_tag.return_value = {
                "id": 42,
                "assets": [{
                    "name": archive.name,
                    "size": archive.stat().st_size,
                    "browser_download_url": "https://git.example.test/a.zip",
                }],
            }
            retry_api.download_asset_sha256.return_value = archive_sha
            retry_api.release_by_id.return_value = api.release_by_id.return_value
            retry_api.update_release.return_value = api.update_release.return_value
            snapshot_release.publish_release(retry_api, "owner/sample", manifest)
            retry_api.upload_release_asset.assert_called_once_with("owner/sample", 42, checksums)

            # 4. Existing asset with matching size but mismatched SHA-256 is rejected.
            mismatch_api = Mock()
            mismatch_api.tag.return_value = {"commit": {"sha": revision}}
            mismatch_api.release_by_tag.return_value = {
                "id": 42,
                "assets": [{
                    "name": archive.name,
                    "size": archive.stat().st_size,
                    "browser_download_url": "https://git.example.test/a.zip",
                }],
            }
            mismatch_api.download_asset_sha256.return_value = checksums_sha
            with self.assertRaises(snapshot.SnapshotError):
                snapshot_release.publish_release(mismatch_api, "owner/sample", manifest)

            # 5. SHA256SUMS.txt naming a different archive/hash is rejected before any API call.
            checksums.write_text(f"{archive_sha}  OtherApp.zip\n", encoding="utf-8")
            with self.assertRaises(snapshot.SnapshotError):
                snapshot_release.publish_release(Mock(), "owner/sample", manifest)
