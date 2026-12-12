# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Exercise the published Python interfaces without installing an editor."""
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch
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
