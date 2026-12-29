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

    def test_typed_localization_keys_and_accessors_prevent_unused_false_positives(self) -> None:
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
                        {"name": "ui", "prefixes": ["ui", "hud", "localization_keys"]},
                    ],
                }),
                encoding="utf-8",
            )
            (root / "loc/en/ui.po").write_text(
                'msgid "ui.main_menu.start_button"\nmsgstr "Start"\n\n'
                'msgid "ui.foo-bar"\nmsgstr "Dash"\n\n'
                'msgid "ui.foo_bar"\nmsgstr "Underscore"\n\n'
                'msgid "ui.ui"\nmsgstr "Self"\n\n'
                'msgid "ui.to_string"\nmsgstr "ToString"\n\n'
                'msgid "ui.99_bottles"\nmsgstr "Bottles"\n\n'
                'msgid "hud.hp_label"\nmsgstr "HP: {0}"\n\n'
                'msgid "localization_keys.banner"\nmsgstr "Banner"\n\n'
                'msgid "plain_key"\nmsgstr "Plain"\n\n'
                'msgid "ui.truly_unused"\nmsgstr "Unused"\n',
                encoding="utf-8",
            )
            (root / "src").mkdir()
            (root / "src/TypedConsumer.cs").write_text(
                'public static class TypedConsumer {\n'
                '    public static void Render(object gameText, object text, object loc) {\n'
                '        // Commented reference must be ignored: LocalizationKeys.Ui.TrulyUnused\n'
                '        var ignoredString = "fake.Ui.TrulyUnused";\n'
                '        var k1 = LocalizationKeys.Ui.MainMenuStartButton;\n'
                '        var k2 = MyGame.Generated.LocalizationKeys.Ui.FooBar;\n'
                '        var k3 = GameText.Text.Ui.FooBar_2();\n'
                '        var k4 = text.Ui.UiKey();\n'
                '        var k5 = loc.Ui.ToStringText();\n'
                '        var k6 = LocalizationKeys.Ui.Key99Bottles;\n'
                '        var k7 = loc.Typed().Hud.HpLabel(100);\n'
                '        var k8 = LocalizationKeys.LocalizationKeysGroup.Banner;\n'
                '        var k9 = Text.General.PlainKey();\n'
                '    }\n'
                '}\n',
                encoding="utf-8",
            )

            cfg = ref_check.LocalizationRefCheckConfig(
                source_dirs=("src",),
                check_unused_keys=True,
            )
            diags, stats = ref_check.check_localization_references(root, manifest_path, cfg)

            self.assertEqual(stats["typedRefs"], 9)
            self.assertEqual(stats["referencedKeys"], 9)
            self.assertEqual(len(diags), 1)
            self.assertEqual(diags[0].code, "L10N106")
            self.assertIn("ui.truly_unused", diags[0].message)

    def test_sanitization_helpers_mirror_po_localization_generator_rules(self) -> None:
        self.assertEqual(ref_check.sanitize_group_identifier("ui"), "Ui")
        self.assertEqual(ref_check.sanitize_group_identifier("LocalizationKeys"), "LocalizationKeysGroup")
        self.assertEqual(ref_check.sanitize_group_identifier("HudGroupAccessor"), "HudGroupAccessorGroup")
        self.assertEqual(ref_check.sanitize_group_identifier("123"), "Group123")
        self.assertEqual(ref_check.sanitize_identifier("to_string", "Key"), "ToStringText")
        self.assertEqual(ref_check.sanitize_identifier("class", "Key"), "Class")
        self.assertEqual(ref_check.sanitize_identifier("99_items", "Key"), "Key99Items")

        mapping = ref_check.build_typed_localization_map([
            "ui.alpha-beta",
            "ui.alpha_beta",
            "ui.alpha.beta",
        ])
        # Ordinal sort puts '.' (46) after '-' (45) and before '_' (95).
        self.assertEqual(mapping[("Ui", "AlphaBeta")], "ui.alpha-beta")
        self.assertEqual(mapping[("Ui", "AlphaBeta_2")], "ui.alpha.beta")
        self.assertEqual(mapping[("Ui", "AlphaBeta_3")], "ui.alpha_beta")

    def test_typed_references_inside_interpolated_strings_are_preserved(self) -> None:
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
                    "domains": [{"name": "ui", "prefixes": ["ui"]}],
                }),
                encoding="utf-8",
            )
            (root / "loc/en/ui.po").write_text(
                'msgid "ui.ready"\nmsgstr "Ready"\n\n'
                'msgid "ui.title"\nmsgstr "Title"\n\n'
                'msgid "ui.verbatim"\nmsgstr "Verbatim"\n\n'
                'msgid "ui.global_ref"\nmsgstr "Global"\n\n'
                'msgid "ui.raw_hole"\nmsgstr "Raw"\n\n'
                'msgid "ui.outer"\nmsgstr "Outer {0}"\n\n'
                'msgid "ui.inner"\nmsgstr "Inner"\n\n'
                'msgid "ui.escaped_only"\nmsgstr "Escaped"\n\n'
                'msgid "ui.raw_not_hole"\nmsgstr "NotHole"\n',
                encoding="utf-8",
            )
            (root / "src").mkdir()
            (root / "src/Interpolated.cs").write_text(
                'public static class Interpolated {\n'
                '    public static void Build(dynamic text, dynamic gameText) {\n'
                '        var s1 = $"Status: {text.Ui.Ready()} / {LocalizationKeys.Ui.Title:F0} {{text.Ui.EscapedOnly}}";\n'
                '        var s2 = $@"Verbatim: {gameText.Ui.Verbatim()}";\n'
                '        var s3 = @$"Global: {global::MyGame.Generated.LocalizationKeys.Ui.GlobalRef}";\n'
                '        var s4 = $$"""Raw {text.Ui.RawNotHole} {{text.Ui.RawHole()}}""";\n'
                '        var s5 = $"Nested: {text.Ui.Outer($"Inner: {text.Ui.Inner()}")}";\n'
                '    }\n'
                '}\n',
                encoding="utf-8",
            )
            cfg = ref_check.LocalizationRefCheckConfig(source_dirs=("src",), check_unused_keys=True)
            diags, stats = ref_check.check_localization_references(root, manifest_path, cfg)

            self.assertEqual(stats["typedRefs"], 7)
            self.assertEqual(stats["referencedKeys"], 7)
            unused_msgs = [d.message for d in diags if d.code == "L10N106"]
            self.assertEqual(len(unused_msgs), 2)
            self.assertTrue(any("ui.escaped_only" in m for m in unused_msgs))
            self.assertTrue(any("ui.raw_not_hole" in m for m in unused_msgs))


if __name__ == "__main__":
    unittest.main()
