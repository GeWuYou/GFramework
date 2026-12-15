# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for gframework_game_tools.localization_ref_check."""
from __future__ import annotations

import json
from pathlib import Path
import tempfile
import unittest

from gframework_game_tools import localization_ref_check as ref_check


class LocalizationRefCheckTests(unittest.TestCase):
    def test_checks_direct_calls_arity_enums_and_ui_probe_generated_pattern(self) -> None:
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            (root / "loc/en").mkdir(parents=True)
            manifest_path = root / "loc/domains.json"
            manifest_path.write_text(
                json.dumps({
                    "schemaVersion": 1,
                    "defaultLocale": "en",
                    "locales": [{"code": "en", "pluralForms": "nplurals=2; plural=(n != 1);", "disallowHan": False}],
                    "localizationDir": "loc",
                    "domains": [
                        {"name": "ui", "prefixes": ["ui", "unit"]},
                    ],
                }),
                encoding="utf-8",
            )
            (root / "loc/en/ui.po").write_text(
                'msgid "ui.greeting"\nmsgstr "Hello {0}"\n\n'
                'msgid "unit.Scout"\nmsgstr "Scout"\n',
                encoding="utf-8",
            )
            (root / "src").mkdir()
            (root / "src/Sample.cs").write_text(
                'public enum UnitKind { None, Scout, Tank }\n'
                'public static class Demo {\n'
                '    public static void Run() {\n'
                '        _ = Text.Get("ui.greeting", "Player");\n'
                '        _ = Text.Get("ui.greeting");\n'
                '        _ = Text.Get("ui.missing");\n'
                '    }\n'
                '}\n',
                encoding="utf-8",
            )
            (root / "game").mkdir()
            (root / "game/Probe.cs").write_text(
                'public static class Probe {\n'
                '    public static readonly string[] RawKeyRegexPatterns = [LocalizationKeys.RawKeyPattern, @"\\{\\d+\\}"];\n'
                '}\n',
                encoding="utf-8",
            )

            cfg = ref_check.LocalizationRefCheckConfig(
                source_dirs=("src",),
                call_heads=("Text.Get",),
                enum_key_families=(ref_check.EnumKeyFamily("unit.", "", "UnitKind", frozenset({"None"})),),
                ui_probe_file="game/Probe.cs",
            )
            diags, stats = ref_check.check_localization_references(root, manifest_path, cfg)
            codes = [d.code for d in diags]
            self.assertEqual(stats["directCalls"], 3)
            self.assertIn("L10N101", codes)  # ui.missing
            self.assertIn("L10N102", codes)  # wrong arity for ui.greeting
            self.assertIn("L10N104", codes)  # missing unit.Tank
            self.assertNotIn("L10N105", codes)  # LocalizationKeys.RawKeyPattern satisfies UI probe sync


if __name__ == "__main__":
    unittest.main()
