# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Check isolated execution without launching an editor."""
import unittest
from pathlib import Path
from unittest.mock import Mock, patch

from gframework_game_tools import development as dev


class NativeExecutionTests(unittest.TestCase):
    def test_import_retry_is_bounded_and_specific(self):
        signature = "loading_editor_layout " + dev.MONO_IMPORT_TEARDOWN_MARKER
        for code, output, expected in [(-6, "loading_editor_layout", 1),
                                       (-6, dev.MONO_IMPORT_TEARDOWN_MARKER, 1),
                                       (-60, signature, 1), (-6, signature, 2)]:
            execute = Mock(side_effect=dev.NativeProcessError("import failed", code, output))
            with self.assertRaises(dev.NativeProcessError):
                dev.run_godot_import(Path("editor"), {}, 30, native_args_fn=lambda *_: [], execute_fn=execute)
            self.assertEqual(execute.call_count, expected)
        execute = Mock(side_effect=[dev.NativeProcessError("failed", -6, signature), "ok"])
        result = dev.run_godot_import(Path("editor"), {}, 30, native_args_fn=lambda *_: [], execute_fn=execute)
        self.assertEqual(result, "ok")

    def test_invalid_launch_rejects_success_and_writes(self):
        def run(output, write=False):
            def execute(argv, env, label, timeout, **kwargs):
                self.assertEqual(kwargs["expected_exit"], 7)
                self.assertEqual(env["HOME"], env["APPDATA"])
                if write:
                    Path(env["HOME"], "save.json").touch()
                return output
            dev.verify_invalid_launch(Path("editor"), {}, 60, native_args_fn=lambda *_: [],
                                      execute_fn=execute, cases=(("--invalid",),), expected_exit=7,
                                      rejection_marker="BAD", success_marker="PASS")
        run("BAD")
        for output, write in [("BAD PASS", False), ("", False), ("BAD", True)]:
            with self.assertRaises(dev.ToolError):
                run(output, write)

    @patch("shutil.which", return_value="/bin/xvfb-run")
    def test_isolation(self, _):
        with dev.isolated_xvfb_env({"DISPLAY": "desktop"}) as (_, env):
            self.assertNotIn("DISPLAY", env)
            path = Path(env["APPDATA"])
            self.assertTrue(path.is_dir())
        self.assertFalse(path.exists())
