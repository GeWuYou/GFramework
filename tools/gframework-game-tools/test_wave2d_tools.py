# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for v1.6.0 game-tools modules and enhancements."""
from __future__ import annotations

import json
from pathlib import Path
import struct
import tempfile
from types import SimpleNamespace
import unittest
from unittest.mock import patch
import zlib

from gframework_game_tools import (
    development as dev,
    export,
    localization,
    localization_hygiene,
    localization_ref_check,
    png_io,
    quality,
    toolchain,
    ui_chrome_gate,
    ui_theme_gate,
    __version__,
)


def _make_rgba_image(width: int, height: int, fill: tuple[int, int, int, int]) -> png_io.PngImage:
    return png_io.PngImage(width=width, height=height, pixels=bytes(fill) * (width * height))


def _make_indexed_png(width: int, height: int) -> bytes:
    ihdr = struct.pack(">IIBBBBB", width, height, 8, 3, 0, 0, 0)
    plte = bytes((255, 0, 0, 0, 255, 0))
    trns = bytes((128, 255))
    raw = bytearray()
    for y in range(height):
        raw.append(0)
        for x in range(width):
            raw.append((x + y) % 2)
    return (
        png_io.PNG_SIGNATURE
        + png_io._pack_chunk(b"IHDR", ihdr)
        + png_io._pack_chunk(b"PLTE", plte)
        + png_io._pack_chunk(b"tRNS", trns)
        + png_io._pack_chunk(b"IDAT", zlib.compress(bytes(raw)))
        + png_io._pack_chunk(b"IEND", b"")
    )


class Wave2DGameToolsTests(unittest.TestCase):
    def test_version_is_1_6_0(self):
        self.assertEqual(__version__, "1.6.0")

    def test_png_io_roundtrip_rgba_rgb_and_indexed(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            img = png_io.PngImage(
                width=2,
                height=2,
                pixels=bytes([
                    255, 0, 0, 255, 0, 255, 0, 128,
                    0, 0, 255, 64, 255, 255, 255, 0,
                ]),
            )
            rgba_path = root / "rgba.png"
            png_io.write_png(rgba_path, img, include_alpha=True)
            decoded = png_io.read_png(rgba_path)
            self.assertEqual(decoded, img)
            self.assertEqual(decoded.pixel_at(1, 0), (0, 255, 0, 128))

            rgb_bytes = png_io.write_png(None, img, include_alpha=False)
            rgb_decoded = png_io.read_png(rgb_bytes)
            self.assertEqual(rgb_decoded.pixel_at(1, 0), (0, 255, 0, 255))

            indexed_decoded = png_io.read_png(_make_indexed_png(2, 2))
            self.assertEqual(indexed_decoded.pixel_at(0, 0), (255, 0, 0, 128))
            self.assertEqual(indexed_decoded.pixel_at(1, 0), (0, 255, 0, 255))

            with self.assertRaises(ValueError):
                png_io.read_png(b"not-a-png")

    def test_png_io_bounds_and_corrupt_zlib_errors(self):
        # 1. Oversized declared dimensions rejected before decompression.
        oversized_ihdr = struct.pack(">IIBBBBB", png_io.MAX_PNG_DIMENSION + 1, 1, 8, 6, 0, 0, 0)
        oversized_png = (
            png_io.PNG_SIGNATURE
            + png_io._pack_chunk(b"IHDR", oversized_ihdr)
            + png_io._pack_chunk(b"IDAT", zlib.compress(b"\x00"))
            + png_io._pack_chunk(b"IEND", b"")
        )
        with self.assertRaises(ValueError):
            png_io.read_png(oversized_png)

        # 2. Decompression bomb (1x1 image expanding far past expected 5 bytes) rejected safely.
        tiny_ihdr = struct.pack(">IIBBBBB", 1, 1, 8, 6, 0, 0, 0)
        bomb_png = (
            png_io.PNG_SIGNATURE
            + png_io._pack_chunk(b"IHDR", tiny_ihdr)
            + png_io._pack_chunk(b"IDAT", zlib.compress(b"\x00" * 65536))
            + png_io._pack_chunk(b"IEND", b"")
        )
        with self.assertRaises(ValueError):
            png_io.read_png(bomb_png)

        # 3. Corrupt zlib stream with valid PNG chunk CRC raises ValueError and becomes UIB001 in ui_chrome_gate.
        corrupt_zlib_png = (
            png_io.PNG_SIGNATURE
            + png_io._pack_chunk(b"IHDR", tiny_ihdr)
            + png_io._pack_chunk(b"IDAT", b"not-zlib")
            + png_io._pack_chunk(b"IEND", b"")
        )
        with self.assertRaises(ValueError):
            png_io.read_png(corrupt_zlib_png)

        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            bad_png = root / "game/ui/corrupt.png"
            bad_png.parent.mkdir(parents=True)
            bad_png.write_bytes(corrupt_zlib_png)
            diags, _ = ui_chrome_gate.check_ui_chrome_gate(
                root,
                ui_chrome_gate.UiChromeGateConfig(
                    resource_dirs=("game",),
                    nine_slice_assets=(
                        ui_chrome_gate.NineSliceAssetSpec(
                            rel_path="game/ui/corrupt.png",
                            margin_left=0,
                            margin_top=0,
                            margin_right=0,
                            margin_bottom=0,
                        ),
                    ),
                ),
            )
            self.assertEqual([d.code for d in diags], ["UIB001"])

    def test_export_verify_layout(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            exe = root / "Game.x86_64"
            pck = root / "Game.pck"
            sib = root / "data.dll"
            exe.write_bytes(b"bin")
            pck.write_bytes(b"pack")
            sib.write_bytes(b"lib")
            export.verify_export_layout(exe, required_siblings=("data.dll",))

            with self.assertRaises(toolchain.ToolError):
                export.verify_export_layout(exe, required_siblings=("missing.dll",))
            with self.assertRaises(toolchain.ToolError):
                export.verify_export_layout(exe, required_siblings=("../escape.dll",))

            empty_sib = root / "empty.dll"
            empty_sib.write_bytes(b"")
            with self.assertRaises(toolchain.ToolError):
                export.verify_export_layout(exe, required_siblings=("empty.dll",))

            dir_sib = root / "dir.dll"
            dir_sib.mkdir()
            with self.assertRaises(toolchain.ToolError):
                export.verify_export_layout(exe, required_siblings=("dir.dll",))

    def test_run_export_command_branches(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            game_dir = root / "game"
            game_dir.mkdir()
            (game_dir / "export_presets.cfg").write_text(
                '[preset.0]\nname="Linux"\n[preset.0.options]\n',
                encoding="utf-8",
            )
            out_file = root / "dist" / "Game.x86_64"

            def make_args(**overrides):
                defaults = dict(
                    preset="Linux",
                    output=out_file,
                    version_prefix="1.2.3",
                    version_suffix=None,
                    pe_version=None,
                    informational_version=None,
                    release_build=False,
                )
                defaults.update(overrides)
                return SimpleNamespace(**defaults)

            calls: list[tuple[str, list[str], dict[str, str]]] = []

            def fake_execute(cmd, env, label, timeout, **kwargs):
                calls.append((label, list(cmd), dict(env)))
                if label == "godot-export":
                    out_file.parent.mkdir(parents=True, exist_ok=True)
                    out_file.write_bytes(b"elf")
                return ""

            with patch.object(export, "require_export_templates"):
                # Default: runs godot-import then godot-export with base env + RestoreLockedMode + version_prefix.
                export.run_export_command(
                    game_dir,
                    make_args(),
                    "dotnet",
                    {"BASE": "1", "OVERRIDE": "base", "GameVersionPrefix": "base-ver"},
                    60,
                    native_preflight_fn=lambda *_a, **_kw: Path("/fake/godot"),
                    native_args_fn=lambda binary, _headless: [str(binary), "--headless"],
                    restore_profile_fn=lambda *_a, **_kw: None,
                    execute_fn=fake_execute,
                )
                self.assertEqual([c[0] for c in calls], ["godot-import", "godot-export"])
                self.assertEqual(calls[1][2]["RestoreLockedMode"], "true")
                self.assertEqual(calls[1][2]["GameVersionPrefix"], "1.2.3")

                # skip_import=True + extra_env precedence + extra_export_args
                calls.clear()
                export.run_export_command(
                    game_dir,
                    make_args(version_prefix="2.0.0"),
                    "dotnet",
                    {"BASE": "1", "OVERRIDE": "base"},
                    60,
                    native_preflight_fn=lambda *_a, **_kw: Path("/fake/godot"),
                    native_args_fn=lambda binary, _headless: [str(binary), "--headless"],
                    restore_profile_fn=lambda *_a, **_kw: None,
                    execute_fn=fake_execute,
                    extra_env={"OVERRIDE": "extra", "GameVersionPrefix": "extra-ver", "CUSTOM": "yes"},
                    extra_export_args=("--verbose", "--rendering-driver", "dummy"),
                    skip_import=True,
                )
                self.assertEqual([c[0] for c in calls], ["godot-export"])
                export_cmd = calls[0][1]
                export_env = calls[0][2]
                self.assertIn("--verbose", export_cmd)
                self.assertLess(export_cmd.index("--verbose"), export_cmd.index("--export-release"))
                self.assertEqual(export_env["OVERRIDE"], "extra")
                self.assertEqual(export_env["CUSTOM"], "yes")
                # Explicit CLI version_prefix takes precedence over extra_env.
                self.assertEqual(export_env["GameVersionPrefix"], "2.0.0")

    def test_quality_no_baseline_flag(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            script = root / "scripts" / "small.py"
            script.parent.mkdir(parents=True)
            script.write_text("print('ok')\n", encoding="utf-8")
            self.assertEqual(quality.main([str(root), "--no-baseline"]), 0)

            big = root / "scripts" / "big.py"
            big.write_text("x = 1\n" * (quality.DEFAULT_LIMITS["script_py"] + 5), encoding="utf-8")
            self.assertEqual(quality.main([str(root), "--no-baseline"]), 1)

            with self.assertRaises(SystemExit):
                quality.main([str(root), "--no-baseline", "--tighten"])

    def test_development_parallel_tasks_and_steps(self):
        res = dev.execute_check_steps(
            [("a", lambda: 1), ("b", lambda: 2), ("c", lambda: 3)],
            parallel=True,
            max_workers=2,
        )
        self.assertEqual(list(res.items()), [("a", 1), ("b", 2), ("c", 3)])

        with self.assertRaises(toolchain.ToolError) as ctx:
            dev.run_parallel_tasks([
                ("ok", lambda: 1),
                ("bad", lambda: (_ for _ in ()).throw(RuntimeError("boom"))),
            ])
        self.assertIn("bad: boom", str(ctx.exception))

        with self.assertRaises(ValueError):
            dev.run_parallel_tasks([("dup", lambda: 1), ("dup", lambda: 2)])

    def test_localization_ref_check_unused_keys_and_cli(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            manifest_path = root / "scripts/localization/domains.json"
            manifest_path.parent.mkdir(parents=True)
            manifest_path.write_text(json.dumps({
                "schemaVersion": 1,
                "localizationDir": "game/localization",
                "projectGodot": "game/project.godot",
                "defaultLocale": "en",
                "locales": [{"code": "en", "pluralForms": "nplurals=2; plural=(n != 1);"}],
                "domains": [{"name": "ui", "prefixes": ["ui"]}],
            }), encoding="utf-8")
            po_path = root / "game/localization/en/ui.po"
            po_path.parent.mkdir(parents=True)
            po_path.write_text(
                'msgid ""\nmsgstr "Language: en\\n"\n\n'
                'msgid "ui.play"\nmsgstr "Play"\n\n'
                'msgid "ui.unused"\nmsgstr "Unused"\n',
                encoding="utf-8",
            )
            cs_path = root / "game/Main.cs"
            cs_path.write_text('var s = Tr("ui.play");\n', encoding="utf-8")

            diags_default, _ = localization_ref_check.check_localization_references(root, manifest_path)
            self.assertEqual(diags_default, [])

            rc = localization_ref_check.cli_main([
                "--root", str(root),
                "--manifest", str(manifest_path),
                "--check-unused-keys",
            ])
            self.assertEqual(rc, 1)

    def test_localization_ref_check_positional_compat_and_nested_config(self):
        family = localization_ref_check.EnumKeyFamily(prefix="unit.", suffix="", enum_name="UnitKind")
        # Positional argument #8 must still bind to enum_key_families for backward compatibility.
        positional_cfg = localization_ref_check.LocalizationRefCheckConfig(
            ("game",),
            localization_ref_check.DEFAULT_SKIP_DIR_SEGMENTS,
            localization_ref_check.DEFAULT_CALL_HEADS,
            (),
            "",
            localization_ref_check.DEFAULT_ENUM_HOLE_SUFFIXES,
            (),
            (family,),
        )
        self.assertEqual(positional_cfg.enum_key_families, (family,))
        self.assertEqual(positional_cfg.json_key_suffixes, ("key",))

        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            manifest_path = root / "scripts/localization/domains.json"
            manifest_path.parent.mkdir(parents=True)
            manifest_path.write_text(json.dumps({
                "schemaVersion": 1,
                "localizationDir": "game/localization",
                "projectGodot": "game/project.godot",
                "defaultLocale": "en",
                "locales": [{"code": "en", "pluralForms": "nplurals=2; plural=(n != 1);"}],
                "domains": [{"name": "unit", "prefixes": ["unit", "tag"]}],
            }), encoding="utf-8")
            po_path = root / "game/localization/en/unit.po"
            po_path.parent.mkdir(parents=True)
            po_path.write_text(
                'msgid ""\nmsgstr "Language: en\\n"\n\n'
                'msgid "unit.Scout"\nmsgstr "Scout"\n\n'
                'msgid "tag.Alpha"\nmsgstr "Alpha"\n',
                encoding="utf-8",
            )
            cs_path = root / "game/Units.cs"
            cs_path.parent.mkdir(parents=True, exist_ok=True)
            cs_path.write_text(
                'public enum UnitKind { Scout }\n'
                'const string TagToken = "TAG:Alpha";\n',
                encoding="utf-8",
            )
            cfg_path = root / "l10n.config.json"
            cfg_path.write_text(json.dumps({
                "source_dirs": ["game"],
                "enum_key_families": [
                    {"prefix": "unit.", "suffix": "", "enum_name": "UnitKind", "skip_members": []},
                ],
                "extra_regex_key_checks": [
                    {"rel_file": "game/Units.cs", "pattern": r"TAG:(\w+)", "key_prefix": "tag."},
                ],
            }), encoding="utf-8")

            # Both keys are referenced via enum_key_families & extra_regex_key_checks, so --check-unused-keys passes!
            rc_ok = localization_ref_check.cli_main([
                "--root", str(root),
                "--manifest", str(manifest_path),
                "--config", str(cfg_path),
                "--check-unused-keys",
            ])
            self.assertEqual(rc_ok, 0)

            # Unknown config keys must be rejected.
            bad_cfg = root / "bad.config.json"
            bad_cfg.write_text(json.dumps({"unknown_option": True}), encoding="utf-8")
            rc_bad = localization_ref_check.cli_main([
                "--root", str(root),
                "--manifest", str(manifest_path),
                "--config", str(bad_cfg),
            ])
            self.assertEqual(rc_bad, 1)

    def test_localization_hygiene_detects_hardcoded_text_and_po_whitespace(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            cs = root / "game/Menu.cs"
            cs.parent.mkdir(parents=True)
            cs.write_text(
                'var quote = \'"\';\n'
                '// label.Text = "Commented Out";\n'
                'const string rawExample = """new Label { Text = "Play Game" }""";\n'
                'const string strExample = "label.Text = \\"Sample\\";";\n'
                'label.Text = "Play Game";\n'
                'var init = new Label { Text = "Start Run", TooltipText = @"Hover Tip" };\n'
                'score.Text = $"Score: {points}";\n'
                'dynamicOnly.Text = $"{localizedText}";\n'
                'btn.Text = "ui.start";\n'
                'badge.Text = "99+";\n'
                'dbg.Text = "Debug Text"; // l10n-hygiene:ignore\n',
                encoding="utf-8",
            )
            manifest = root / "scripts/localization/domains.json"
            manifest.parent.mkdir(parents=True)
            manifest.write_text(json.dumps({
                "schemaVersion": 1,
                "localizationDir": "game/localization",
                "projectGodot": "game/project.godot",
                "defaultLocale": "en",
                "locales": [
                    {"code": "en", "pluralForms": "nplurals=2; plural=(n != 1);"},
                    {"code": "zh_CN", "pluralForms": "nplurals=1; plural=0;"},
                ],
                "domains": [{"name": "ui", "prefixes": ["ui"]}],
            }), encoding="utf-8")
            for loc, val in (("en", "Hello"), ("zh_CN", "你好 ")):
                p = root / f"game/localization/{loc}/ui.po"
                p.parent.mkdir(parents=True)
                p.write_text(f'msgid ""\nmsgstr "Language: {loc}\\n"\n\nmsgid "ui.hi"\nmsgstr "{val}"\n', encoding="utf-8")

            diags, _ = localization_hygiene.check_localization_hygiene(root, manifest)
            l10n201 = [d for d in diags if d.code == "L10N201"]
            l10n202 = [d for d in diags if d.code == "L10N202"]
            # Expect 4 hardcoded UI literals: Play Game, Start Run, Hover Tip, Score: {points}
            self.assertEqual(len(l10n201), 4)
            self.assertEqual(len(l10n202), 1)

            # Explicit missing manifest must fail instead of silently skipping L10N202.
            with self.assertRaises(localization.LocalizationConfigError):
                localization_hygiene.check_localization_hygiene(root, root / "missing/domains.json")
            rc_missing = localization_hygiene.cli_main([
                "--root", str(root),
                "--manifest", "missing/domains.json",
            ])
            self.assertEqual(rc_missing, 1)

    def test_ui_theme_gate_checks_overrides_variations_and_font_size(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            theme = root / "game/theme.tres"
            theme.parent.mkdir(parents=True)
            theme.write_text(
                '[resource]\n'
                'default_font_size = 14\n'
                'PrimaryButton/base_type = &"Button"\n',
                encoding="utf-8",
            )
            scene = root / "game/Hud.tscn"
            scene.write_text(
                '[node name="Btn" type="Button"]\n'
                'theme_type_variation = "PrimaryButton"\n'
                'theme_type_variation = &"MissingVar"\n'
                'theme_override_font_sizes/font_size = 10\n',
                encoding="utf-8",
            )
            diags, _ = ui_theme_gate.check_ui_theme_gate(
                root,
                ui_theme_gate.UiThemeGateConfig(
                    scene_dirs=("game",),
                    theme_files=("game/theme.tres",),
                    max_inline_overrides_per_scene=0,
                    min_font_size_px=12,
                ),
            )
            codes = sorted(d.code for d in diags)
            self.assertEqual(codes, ["THEME001", "THEME002", "THEME003"])
            self.assertTrue(any("MissingVar" in d.message for d in diags if d.code == "THEME002"))

            # Verify constants, fonts, and icons override categories all trigger THEME001 at limit 0.
            for category, line in (
                ("constants", "theme_override_constants/separation = 8"),
                ("fonts", 'theme_override_fonts/font = ExtResource("1")'),
                ("icons", 'theme_override_icons/icon = ExtResource("2")'),
            ):
                cat_root = root / f"cat_{category}"
                cat_scene = cat_root / "game/Scene.tscn"
                cat_scene.parent.mkdir(parents=True)
                cat_scene.write_text(f'[node name="N" type="Control"]\n{line}\n', encoding="utf-8")
                cat_diags, _ = ui_theme_gate.check_ui_theme_gate(
                    cat_root,
                    ui_theme_gate.UiThemeGateConfig(scene_dirs=("game",), max_inline_overrides_per_scene=0),
                )
                self.assertEqual([d.code for d in cat_diags], ["THEME001"], f"Expected THEME001 for {category}")

            # Explicit missing --theme file must fail instead of silently disabling THEME002.
            with self.assertRaises(FileNotFoundError):
                ui_theme_gate.check_ui_theme_gate(
                    root,
                    ui_theme_gate.UiThemeGateConfig(scene_dirs=("game",), theme_files=("game/missing.tres",)),
                )
            rc_missing_theme = ui_theme_gate.cli_main([
                "--root", str(root),
                "--theme", "game/missing.tres",
            ])
            self.assertEqual(rc_missing_theme, 1)

    def test_ui_chrome_gate_checks_uib001_through_uib005(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            panel_png = root / "game/ui/panel.png"
            png_io.write_png(panel_png, _make_rgba_image(16, 16, (255, 255, 255, 255)))

            scene = root / "game/ui/Modal.tscn"
            scene.write_text(
                '[sub_resource type="StyleBoxFlat" id="1"]\n'
                'border_width_left = 4\n'
                'content_margin_left = 2.0\n\n'
                '[node name="Scroll" type="ScrollContainer"]\n'
                'clip_contents = false\n',
                encoding="utf-8",
            )
            standalone_flat = root / "game/ui/flat_card.tres"
            standalone_flat.write_text(
                '[gd_resource type="StyleBoxFlat" format=3]\n\n'
                '[resource]\n'
                'border_width_top = 4\n'
                'content_margin_top = 1.0\n',
                encoding="utf-8",
            )
            standalone_tex = root / "game/ui/tex_card.tres"
            standalone_tex.write_text(
                '[gd_resource type="StyleBoxTexture" format=3]\n\n'
                '[resource]\n'
                'texture_margin_right = 6.0\n'
                'content_margin_right = 2.0\n',
                encoding="utf-8",
            )

            diags, _ = ui_chrome_gate.check_ui_chrome_gate(
                root,
                ui_chrome_gate.UiChromeGateConfig(
                    resource_dirs=("game",),
                    nine_slice_assets=(
                        ui_chrome_gate.NineSliceAssetSpec(
                            rel_path="game/ui/panel.png",
                            margin_left=10,
                            margin_top=4,
                            margin_right=10,
                            margin_bottom=4,
                            require_transparent_outer_border=True,
                        ),
                    ),
                    required_assets=("game/ui/missing.png",),
                ),
            )
            codes = sorted(d.code for d in diags)
            self.assertEqual(codes, ["UIB001", "UIB002", "UIB003", "UIB003", "UIB003", "UIB004", "UIB005"])


if __name__ == "__main__":
    unittest.main()
