# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Check isolated execution without launching an editor."""
import tempfile
import unittest
from pathlib import Path
from unittest.mock import Mock, patch

from gframework_game_tools import development as dev


class NativeExecutionTests(unittest.TestCase):
    def test_import_retry_is_bounded_and_specific(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            log = root / "artifacts/logs/godot-import.log"
            log.parent.mkdir(parents=True)
            for code, marker, expected in [(-6, "", 1), (-60, dev.MONO_IMPORT_TEARDOWN_MARKER, 1),
                                            (-6, dev.MONO_IMPORT_TEARDOWN_MARKER, 2)]:
                log.write_text("loading_editor_layout " + marker)
                execute = Mock(side_effect=dev.ToolError(f"godot-import failed with exit {code}"))
                with self.assertRaises(dev.ToolError):
                    dev.run_godot_import(root, root, {}, 30, native_args_fn=lambda *_: [], execute_fn=execute)
                self.assertEqual(execute.call_count, expected)

    def test_invalid_launch_rejects_success_and_writes(self):
        def run(output, write=False):
            def execute(argv, env, label, timeout, **kwargs):
                self.assertEqual(kwargs["expected_exit"], 7)
                if write:
                    Path(env["APPDATA"], "save.json").touch()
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
