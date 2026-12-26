# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for v1.6.0 game-tools modules and enhancements."""
from __future__ import annotations

import json
from pathlib import Path
import struct
import tempfile
import unittest
import zlib

from gframework_game_tools import (
    development as dev,
    export,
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

    def test_localization_hygiene_detects_hardcoded_text_and_po_whitespace(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            cs = root / "game/Menu.cs"
            cs.parent.mkdir(parents=True)
            cs.write_text(
                'label.Text = "Play Game";\n'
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
            codes = [d.code for d in diags]
            self.assertEqual(codes, ["L10N201", "L10N202"])

    def test_ui_theme_gate_checks_overrides_variations_and_font_size(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            theme = root / "game/theme.tres"
            theme.parent.mkdir(parents=True)
            theme.write_text(
                '[resource]\n'
                'default_font_size = 14\n'
                'PrimaryButton/base_type = "Button"\n',
                encoding="utf-8",
            )
            scene = root / "game/Hud.tscn"
            scene.write_text(
                '[node name="Btn" type="Button"]\n'
                'theme_type_variation = "MissingVar"\n'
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
            self.assertEqual(codes, ["UIB001", "UIB002", "UIB003", "UIB004", "UIB005"])


if __name__ == "__main__":
    unittest.main()
