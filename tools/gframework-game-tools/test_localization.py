# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for pure-Python GNU gettext PO codec and multi-domain catalog tools."""
from __future__ import annotations

import contextlib
import io
import json
from pathlib import Path
import tempfile
import unittest

from gframework_game_tools import localization, po_codec

ZH_HEADER = (
    'msgid ""\n'
    'msgstr ""\n'
    '"Language: zh_CN\\n"\n'
    '"Content-Type: text/plain; charset=UTF-8\\n"\n'
)
EN_HEADER = (
    'msgid ""\n'
    'msgstr ""\n'
    '"Language: en\\n"\n'
    '"Content-Type: text/plain; charset=UTF-8\\n"\n'
)


def _sample_manifest() -> dict[str, object]:
    return {
        "schemaVersion": 1,
        "localizationDir": "game/localization",
        "projectGodot": "game/project.godot",
        "defaultLocale": "zh_CN",
        "locales": [
            {"code": "zh_CN", "pluralForms": "nplurals=1; plural=0;", "disallowHan": False},
            {
                "code": "en",
                "pluralForms": "nplurals=2; plural=(n != 1);",
                "disallowHan": True,
                "allowHanKeys": ["l10n.ui.language.zh_cn"],
            },
        ],
        "keyPattern": r"^l10n(?:\.[a-z0-9][a-z0-9_]*){2,}$",
        "defaultDomain": None,
        "requireSorted": True,
        "domains": [
            {"name": "system", "prefixes": ["l10n.ui", "l10n.app"]},
            {"name": "gameplay", "prefixes": ["l10n.core"]},
        ],
    }


def _write_project(root: Path, resources: list[str], fallback: str = "zh_CN") -> None:
    quoted = ", ".join(json.dumps(item) for item in resources)
    project = root / "game/project.godot"
    project.parent.mkdir(parents=True, exist_ok=True)
    project.write_text(
        f'[application]\nconfig/name="Sample"\n\n[internationalization]\n'
        f'locale/fallback="{fallback}"\nlocale/translations=PackedStringArray({quoted})\n',
        encoding="utf-8",
    )


def _write_manifest(root: Path, data: dict[str, object] | None = None) -> Path:
    manifest = root / "scripts/localization/domains.json"
    manifest.parent.mkdir(parents=True, exist_ok=True)
    manifest.write_text(json.dumps(data or _sample_manifest(), indent=2), encoding="utf-8")
    return manifest


class PoCodecTests(unittest.TestCase):
    def test_dotnet_format_validator_accepts_valid_and_rejects_malformed(self) -> None:
        self.assertEqual(po_codec.parse_dotnet_format("Plain text"), (0, ()))
        self.assertEqual(po_codec.parse_dotnet_format("{{escaped}} {0} / {2:0.0} {0,-4}"), (3, (0, 2)))
        self.assertEqual(po_codec.parse_dotnet_format("{0 } {1 ,4} {2 :N2}"), (3, (0, 1, 2)))
        self.assertEqual(po_codec.parse_dotnet_format("{0,10} {0,9999999} {0,-9999999} {0,000000009999999} {00000000}"), (1, (0,)))
        for bad in ("{0", "bad } brace", "{}", "{-1}", "{abc}", "{0:{1}}", "{10000000}", "{0,10000000}", "{0,-10000000}", "{0,000000010000000}"):
            self.assertIsNone(po_codec.parse_dotnet_format(bad), f"Expected failure for {bad!r}")

    def test_parse_po_handles_multiline_fuzzy_obsolete_and_headers(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            po = Path(tmp) / "en.po"
            po.write_text(
                EN_HEADER
                + '\nmsgid "l10n.ui.multi"\nmsgstr ""\n"Line 1\\n"\n"Player\\\'s turn \\ud83d\\ude00"\n'
                + '\nmsgid "l10n.ui.lone_surrogate"\nmsgstr "Bad \\ud83d"\n'
                + '\n#, fuzzy\nmsgid "l10n.ui.fuzzy"\nmsgstr "Draft"\n'
                + '\n#, fuzzy\n\nmsgid "l10n.ui.clean"\nmsgstr "Clean"\n'
                + '\n#~ msgid "l10n.ui.old"\n#~ msgstr "Old"\n',
                encoding="utf-8",
            )
            parsed = po_codec.parse_po_file(po, "en.po", "en")
            self.assertEqual(parsed.language, "en")
            entries = {e.key: e for e in parsed.entries}
            self.assertEqual(entries["l10n.ui.multi"].value, "Line 1\nPlayer's turn \U0001f600")
            self.assertTrue(any(d.code == "L10N007" for d in parsed.diagnostics))
            self.assertTrue(entries["l10n.ui.fuzzy"].fuzzy)
            self.assertFalse(entries["l10n.ui.clean"].fuzzy)
            messages = [d.message for d in parsed.diagnostics]
            self.assertTrue(any("l10n.ui.fuzzy" in m for m in messages))
            self.assertTrue(any("obsolete" in m for m in messages))
            self.assertFalse(any("l10n.ui.clean" in m for m in messages))

    def test_render_po_sorts_ordinal_and_roundtrips_escapes(self) -> None:
        rendered = po_codec.render_po_file(
            "zh_CN",
            "nplurals=1; plural=0;",
            [("b.key", 'Quote "hi"\nLine 2\u2028Sep\u2029End'), ("a.key", "简单")],
        )
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "system.po"
            path.write_text(rendered, encoding="utf-8")
            parsed = po_codec.parse_po_file(path, "zh_CN/system.po", "zh_CN")
            self.assertEqual(parsed.diagnostics, ())
            self.assertEqual([e.key for e in parsed.entries], ["a.key", "b.key"])
            self.assertEqual(parsed.entries[1].value, 'Quote "hi"\nLine 2\u2028Sep\u2029End')


class LocalizationCatalogTests(unittest.TestCase):
    def test_prefix_routing_enforces_dot_boundaries_and_longest_match(self) -> None:
        data = _sample_manifest()
        data["domains"] = [
            {"name": "base", "prefixes": ["l10n.ui"]},
            {"name": "battle", "prefixes": ["l10n.ui.battle"]},
            {"name": "battlefield", "prefixes": ["l10n.ui.battlefield"]},
        ]
        with tempfile.TemporaryDirectory() as tmp:
            manifest = localization.load_manifest(_write_manifest(Path(tmp), data))
        self.assertEqual(localization.route_key("l10n.ui.battle.hp", manifest), "battle")
        self.assertEqual(localization.route_key("l10n.ui.battlefield.fog", manifest), "battlefield")
        self.assertEqual(localization.route_key("l10n.ui.menu.play", manifest), "base")
        self.assertIsNone(localization.route_key("l10n.other.item", manifest))

    def test_migrate_flat_splits_sorts_syncs_project_and_passes_check(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            manifest = _write_manifest(root)
            _write_project(root, ["res://localization/zh_CN.po", "res://localization/en.po"])
            loc = root / "game/localization"
            loc.mkdir(parents=True)
            (loc / "zh_CN.po").write_text(
                ZH_HEADER
                + '\nmsgid "l10n.ui.title"\nmsgstr "主标题"\n'
                + '\nmsgid "l10n.core.wave"\nmsgstr "第 {0} 波"\n'
                + '\nmsgid "l10n.ui.language.zh_cn"\nmsgstr "简体中文"\n'
                + '\nmsgid "l10n.app.boot"\nmsgstr "启动"\n',
                encoding="utf-8",
            )
            (loc / "en.po").write_text(
                EN_HEADER
                + '\nmsgid "l10n.ui.title"\nmsgstr "Title"\n'
                + '\nmsgid "l10n.core.wave"\nmsgstr "Wave {0}"\n'
                + '\nmsgid "l10n.ui.language.zh_cn"\nmsgstr "简体中文"\n'
                + '\nmsgid "l10n.app.boot"\nmsgstr "Boot"\n',
                encoding="utf-8",
            )

            result = localization.format_catalogs(root, manifest, migrate_flat=True)
            self.assertTrue(result["changed"])
            self.assertEqual(result["counts"], {"zh_CN": 4, "en": 4})
            self.assertFalse((loc / "zh_CN.po").exists())
            self.assertFalse((loc / "en.po").exists())
            self.assertTrue((loc / "zh_CN/system.po").is_file())
            self.assertTrue((loc / "zh_CN/gameplay.po").is_file())
            self.assertTrue((loc / "en/system.po").is_file())
            self.assertTrue((loc / "en/gameplay.po").is_file())

            diags, counts = localization.check_catalogs(root, manifest)
            self.assertEqual(diags, [], [d.format_line() for d in diags])
            self.assertEqual(counts, {"zh_CN": 4, "en": 4})

            check_fmt = localization.format_catalogs(root, manifest, check_only=True)
            self.assertFalse(check_fmt["changed"])

            project_text = (root / "game/project.godot").read_text(encoding="utf-8")
            self.assertIn(
                'locale/translations=PackedStringArray("res://localization/en/gameplay.po", '
                '"res://localization/en/system.po", "res://localization/zh_CN/gameplay.po", '
                '"res://localization/zh_CN/system.po")',
                project_text,
            )

    def test_check_detects_cross_file_duplicates_wrong_domain_unsorted_parity_han_and_registration(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            manifest = _write_manifest(root)
            _write_project(root, ["res://localization/zh_CN/system.po"], fallback="en")
            zh_dir = root / "game/localization/zh_CN"
            en_dir = root / "game/localization/en"
            zh_dir.mkdir(parents=True)
            en_dir.mkdir(parents=True)
            (root / "game/localization/zh_CN.po").write_text(ZH_HEADER, encoding="utf-8")

            (zh_dir / "system.po").write_text(
                ZH_HEADER
                + '\nmsgid "l10n.ui.z_item"\nmsgstr "条目 {0}"\n'
                + '\nmsgid "l10n.ui.a_item"\nmsgstr "先出现"\n'
                + '\nmsgid "l10n.core.misplaced"\nmsgstr "错域"\n',
                encoding="utf-8",
            )
            (zh_dir / "gameplay.po").write_text(
                ZH_HEADER
                + '\nmsgid "l10n.ui.a_item"\nmsgstr "跨文件重复"\n'
                + '\nmsgid "l10n.core.valid"\nmsgstr "有效 {0} / {1}"\n',
                encoding="utf-8",
            )
            (en_dir / "system.po").write_text(
                EN_HEADER
                + '\nmsgid "l10n.ui.a_item"\nmsgstr "Mixed 汉字"\n'
                + '\nmsgid "l10n.ui.z_item"\nmsgstr "Item {0}"\n',
                encoding="utf-8",
            )
            (en_dir / "gameplay.po").write_text(
                EN_HEADER
                + '\nmsgid "l10n.core.misplaced"\nmsgstr "Misplaced"\n'
                + '\nmsgid "l10n.core.valid"\nmsgstr "Valid {0}"\n'
                + '\nmsgid "l10n.core.extra"\nmsgstr "Extra"\n',
                encoding="utf-8",
            )

            diags, _counts = localization.check_catalogs(root, manifest)
            lines = "\n".join(d.format_line() for d in diags)
            self.assertIn("L10N006 Legacy flat catalog", lines)
            self.assertIn("L10N006 Set the Godot locale fallback to zh_CN", lines)
            self.assertIn("L10N006 locale/translations in game/project.godot is out of sync", lines)
            self.assertIn("L10N009 Key 'l10n.ui.a_item' is out of Ordinal sort order", lines)
            self.assertIn("L10N008 Key 'l10n.core.misplaced' belongs in 'game/localization/zh_CN/gameplay.po'", lines)
            self.assertIn("L10N003 Duplicate translation key 'l10n.ui.a_item'", lines)
            self.assertIn("L10N003 Untranslated Han character(s) found in en translation for 'l10n.ui.a_item'", lines)
            self.assertIn("L10N003 Key 'l10n.core.misplaced' is in 'gameplay.po' for en", lines)
            self.assertIn("L10N005 Placeholder mismatch for 'l10n.core.valid'", lines)
            self.assertIn("L10N003 Extra translation key 'l10n.core.extra'", lines)

    def test_format_fails_closed_on_duplicate_or_unmapped_key_without_modifying_files(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            manifest = _write_manifest(root)
            _write_project(root, ["res://localization/zh_CN/system.po", "res://localization/en/system.po"])
            zh_path = root / "game/localization/zh_CN/system.po"
            en_path = root / "game/localization/en/system.po"
            zh_path.parent.mkdir(parents=True)
            en_path.parent.mkdir(parents=True)
            original = ZH_HEADER + '\nmsgid "l10n.unknown.key"\nmsgstr "未映射"\n'
            zh_path.write_text(original, encoding="utf-8")
            en_path.write_text(EN_HEADER + '\nmsgid "l10n.unknown.key"\nmsgstr "Unmapped"\n', encoding="utf-8")
            with self.assertRaises(localization.LocalizationConfigError):
                localization.format_catalogs(root, manifest)
            self.assertEqual(zh_path.read_text(encoding="utf-8"), original)

    def test_cli_main_check_and_format_return_expected_codes(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            manifest = _write_manifest(root)
            _write_project(root, ["res://localization/en/system.po", "res://localization/zh_CN/system.po"])
            zh = root / "game/localization/zh_CN/system.po"
            en = root / "game/localization/en/system.po"
            zh.parent.mkdir(parents=True)
            en.parent.mkdir(parents=True)
            zh.write_text(ZH_HEADER + '\nmsgid "l10n.ui.b"\nmsgstr "乙"\n\nmsgid "l10n.ui.a"\nmsgstr "甲"\n', encoding="utf-8")
            en.write_text(EN_HEADER + '\nmsgid "l10n.ui.b"\nmsgstr "B"\n\nmsgid "l10n.ui.a"\nmsgstr "A"\n', encoding="utf-8")

            out = io.StringIO()
            with contextlib.redirect_stdout(out):
                self.assertEqual(localization.cli_main(["check", "--root", str(root), "--manifest", str(manifest)]), 1)
                self.assertEqual(localization.cli_main(["format", "--check", "--root", str(root), "--manifest", str(manifest)]), 1)
                self.assertEqual(localization.cli_main(["format", "--root", str(root), "--manifest", str(manifest)]), 0)
                self.assertEqual(localization.cli_main(["check", "--root", str(root), "--manifest", str(manifest)]), 0)

    def test_edge_cases_multiline_project_nested_catalogs_empty_catalogs_and_fallback_sync(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            manifest = _write_manifest(root)
            project = root / "game/project.godot"
            project.parent.mkdir(parents=True)
            project.write_text(
                '[internationalization]\n'
                'locale/fallback="en"\n'
                'locale/translations=PackedStringArray(\n'
                '  "res://localization/zh_CN.po",\n'
                '  "res://localization/en.po"\n'
                ')\n',
                encoding="utf-8",
            )
            zh_dir = root / "game/localization/zh_CN"
            en_dir = root / "game/localization/en"
            zh_dir.mkdir(parents=True)
            en_dir.mkdir(parents=True)
            (zh_dir / "system.po").write_text(ZH_HEADER + '\nmsgid "l10n.ui.ok"\nmsgstr "确定"\n', encoding="utf-8")
            (en_dir / "system.po").write_text(EN_HEADER + '\nmsgid "l10n.ui.ok"\nmsgstr "OK"\n', encoding="utf-8")

            # Nested catalog is rejected by both check and format before mutating files.
            nested = en_dir / "archive/extra.po"
            nested.parent.mkdir(parents=True)
            nested.write_text(EN_HEADER + '\nmsgid "l10n.ui.extra"\nmsgstr "Extra"\n', encoding="utf-8")
            diags, _ = localization.check_catalogs(root, manifest)
            self.assertTrue(any("Nested catalog" in d.message for d in diags))
            with self.assertRaises(localization.LocalizationConfigError):
                localization.format_catalogs(root, manifest)
            nested.unlink()
            nested.parent.rmdir()

            # Multiline PackedStringArray and mismatched fallback are both replaced cleanly.
            localization.format_catalogs(root, manifest)
            updated_project = project.read_text(encoding="utf-8")
            self.assertEqual(updated_project.count("locale/translations="), 1)
            self.assertIn('locale/fallback="zh_CN"', updated_project)
            diags2, _ = localization.check_catalogs(root, manifest)
            self.assertEqual(diags2, [], [d.format_line() for d in diags2])

            # Header-only catalogs with zero entries fail closed without deleting files.
            (zh_dir / "system.po").write_text(ZH_HEADER, encoding="utf-8")
            (en_dir / "system.po").write_text(EN_HEADER, encoding="utf-8")
            with self.assertRaises(localization.LocalizationConfigError):
                localization.format_catalogs(root, manifest)
            self.assertTrue((zh_dir / "system.po").is_file())
            self.assertTrue((en_dir / "system.po").is_file())

    def test_utf16_ordinal_parentheses_non_ascii_paths_and_plural_forms_guard(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            data = _sample_manifest()
            data["localizationDir"] = "game/本地化(ui)"
            data["keyPattern"] = None
            manifest = _write_manifest(root, data)
            project = root / "game/project.godot"
            project.parent.mkdir(parents=True)
            project.write_text(
                '[internationalization]\nlocale/fallback="zh_CN"\n'
                'locale/translations=PackedStringArray("res://本地化(ui)/en/system.po")\n',
                encoding="utf-8",
            )
            zh_dir = root / "game/本地化(ui)/zh_CN"
            en_dir = root / "game/本地化(ui)/en"
            zh_dir.mkdir(parents=True)
            en_dir.mkdir(parents=True)
            # In UTF-16 Ordinal (.NET), U+10000 (surrogate 0xD800) sorts BEFORE U+E000.
            k_sup = "l10n.ui.\U00010000"
            k_pua = "l10n.ui.\ue000"
            (zh_dir / "system.po").write_text(
                ZH_HEADER + f'\nmsgid "{k_pua}"\nmsgstr "私有"\n\nmsgid "{k_sup}"\nmsgstr "辅助"\n',
                encoding="utf-8",
            )
            (en_dir / "system.po").write_text(
                EN_HEADER + f'\nmsgid "{k_pua}"\nmsgstr "PUA"\n\nmsgid "{k_sup}"\nmsgstr "Sup"\n',
                encoding="utf-8",
            )
            localization.format_catalogs(root, manifest)
            parsed = po_codec.parse_po_file(zh_dir / "system.po", "zh_CN/system.po", "zh_CN")
            self.assertEqual([e.key for e in parsed.entries], [k_sup, k_pua])
            diags, _ = localization.check_catalogs(root, manifest)
            self.assertEqual(diags, [], [d.format_line() for d in diags])

            bad_data = _sample_manifest()
            bad_data["locales"][0]["pluralForms"] = "nplurals=1;\nplural=0;"
            bad_manifest = root / "scripts/localization/bad.json"
            bad_manifest.write_text(json.dumps(bad_data), encoding="utf-8")
            with self.assertRaises(localization.LocalizationConfigError):
                localization.load_manifest(bad_manifest)

            # Reject coexisting flat catalogs (without --migrate-flat) and undeclared locale dirs.
            stray_flat = root / "game/本地化(ui)/zh_CN.po"
            stray_flat.write_text(ZH_HEADER + '\nmsgid "l10n.ui.old"\nmsgstr "旧"\n', encoding="utf-8")
            with self.assertRaises(localization.LocalizationConfigError):
                localization.format_catalogs(root, manifest, migrate_flat=False)
            stray_flat.unlink()
            extra_dir = root / "game/本地化(ui)/ja"
            extra_dir.mkdir(parents=True)
            (extra_dir / "system.po").write_text(ZH_HEADER.replace("zh_CN", "ja"), encoding="utf-8")
            with self.assertRaises(localization.LocalizationConfigError):
                localization.format_catalogs(root, manifest, migrate_flat=True)

    def test_project_section_scoping_semicolon_comments_linear_scan_and_dotnet_width_gate(self) -> None:
        import time

        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            manifest = _write_manifest(root)
            project = root / "game/project.godot"
            project.parent.mkdir(parents=True)
            # Decoy locale keys in [application] must not satisfy check or be overwritten by format.
            project.write_text(
                '[application]\n'
                'locale/fallback="zh_CN"\n'
                'locale/translations=PackedStringArray("res://localization/en/system.po", "res://localization/zh_CN/system.po")\n\n'
                '[internationalization]\n'
                'locale/fallback="en"\n'
                'locale/translations=PackedStringArray(\n'
                '  "res://localization/zh_CN.po",\n'
                '  "res://localization/en.po",\n'
                '  ; Godot 4.8 VariantParser comment before closing paren\n'
                ')\n',
                encoding="utf-8",
            )
            loc = root / "game/localization"
            loc.mkdir(parents=True)
            (loc / "zh_CN.po").write_text(ZH_HEADER + '\nmsgid "l10n.ui.width"\nmsgstr "宽度 {0,10000000}"\n', encoding="utf-8")
            (loc / "en.po").write_text(EN_HEADER + '\nmsgid "l10n.ui.width"\nmsgstr "Width {0,10000000}"\n', encoding="utf-8")

            localization.format_catalogs(root, manifest, migrate_flat=True)
            updated = project.read_text(encoding="utf-8")
            app_section = updated.split("[internationalization]")[0]
            i18n_section = updated.split("[internationalization]")[1]
            self.assertIn('locale/fallback="zh_CN"', app_section)
            self.assertIn('res://localization/en/system.po', app_section)
            self.assertEqual(i18n_section.count("locale/translations="), 1)
            self.assertNotIn("res://localization/zh_CN.po", i18n_section)
            self.assertIn('locale/fallback="zh_CN"', i18n_section)

            # Both locales using rejected .NET width {0,10000000} must still trigger L10N005.
            diags, _ = localization.check_catalogs(root, manifest)
            self.assertTrue(any(d.code == "L10N005" for d in diags), [d.format_line() for d in diags])

            # Decoy keys in [application] must not mask missing/stale keys in [internationalization].
            project.write_text(
                '[application]\n'
                'locale/fallback="zh_CN"\n'
                'locale/translations=PackedStringArray("res://localization/en/system.po", "res://localization/zh_CN/system.po")\n\n'
                '[internationalization]\n'
                'locale/fallback="en"\n',
                encoding="utf-8",
            )
            diags_scoped, _ = localization.check_catalogs(root, manifest)
            self.assertTrue(any(d.code == "L10N006" and "fallback" in d.message for d in diags_scoped))
            self.assertTrue(any(d.code == "L10N006" and "locale/translations" in d.message for d in diags_scoped))

        # Unclosed PackedStringArray with many entries and comments must scan in linear time.
        unclosed = "locale/translations=PackedStringArray(\n" + "".join(
            f'  "res://localization/en/d{i}.po" ,  \n  ; comment {i}\n' for i in range(40)
        )
        t0 = time.monotonic()
        self.assertIsNone(localization._find_packed_string_array(unclosed))
        self.assertLess(time.monotonic() - t0, 0.2)


if __name__ == "__main__":
    unittest.main()
