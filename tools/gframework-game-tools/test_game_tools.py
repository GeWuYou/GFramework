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

from gframework_game_tools import development as dev, export, quality, runtime, toolchain, __version__


class GameToolsTests(unittest.TestCase):
    def test_vendor_snapshot_detects_changes(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            (root / "dev.py").touch()
            command = [sys.executable, str(Path(__file__).with_name("vendor.py")), work, "--version", __version__]
            subprocess.run(command, check=True)
            subprocess.run(command + ["--check"], check=True)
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
