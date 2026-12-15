# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for gframework_game_tools.dev_probe."""
from __future__ import annotations

import argparse
import json
from pathlib import Path
import tempfile
import unittest

from gframework_game_tools import dev_probe
from gframework_game_tools.toolchain import ToolError


class DevProbeTests(unittest.TestCase):
    def test_register_and_build_probe_args(self) -> None:
        parser = argparse.ArgumentParser()
        sub = parser.add_subparsers(dest="command")
        dev_probe.register_probe_subparser(sub)
        parsed = parser.parse_args(["probe", "--script", "wait 2f; quit", "--resolution", "1920x1080"])
        self.assertEqual(parsed.resolution, "1920x1080")
        with tempfile.TemporaryDirectory() as work:
            report = Path(work) / "report.json"
            argv = dev_probe.build_probe_args(parsed.script, None, report)
            self.assertEqual(argv[:2], ["--dev-script", "wait 2f; quit"])
            self.assertEqual(argv[2], "--dev-script-report")
            with self.assertRaises(ToolError):
                dev_probe.build_probe_args("   ", None, report)

    def test_verify_probe_report_accepts_ok_and_rejects_failure(self) -> None:
        with tempfile.TemporaryDirectory() as work:
            report = Path(work) / "report.json"
            report.write_text(json.dumps({"schemaVersion": 1, "ok": True, "passedSteps": 2, "totalDurationMs": 12.5}), encoding="utf-8")
            payload = dev_probe.verify_probe_report(report)
            self.assertTrue(payload["ok"])

            report.write_text(
                json.dumps({
                    "schemaVersion": 1,
                    "ok": False,
                    "steps": [{"index": 1, "command": "ui-audit", "succeeded": False, "message": "overlap"}],
                }),
                encoding="utf-8",
            )
            with self.assertRaisesRegex(ToolError, "overlap"):
                dev_probe.verify_probe_report(report)


if __name__ == "__main__":
    unittest.main()
