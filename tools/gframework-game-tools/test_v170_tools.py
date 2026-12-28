# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for v1.7.0 gframework_game_tools plug-in rules, chrome baker, layout guards, audio gate, and edition strip."""
from __future__ import annotations

import contextlib
import io
import json
import math
from pathlib import Path
import struct
import tempfile
import unittest
import wave

from gframework_game_tools import (
    __version__,
    audio_gate,
    bake_ui_chrome,
    edition_strip,
    localization_hygiene,
    png_io,
    ui_chrome_gate,
    ui_layout_guards,
    ui_theme_gate,
)
from gframework_game_tools.po_codec import LocalizationDiagnostic, parse_po_file


def _write_pcm16_wav(
    path: Path,
    *,
    sample_rate: int = 44100,
    channels: int = 1,
    duration_s: float = 0.25,
    amplitude: float = 0.5,
    dc_offset: float = 0.0,
) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    frame_count = max(1, int(sample_rate * duration_s))
    buf = bytearray()
    for i in range(frame_count):
        val = dc_offset + amplitude * math.sin(2.0 * math.pi * 440.0 * (i / sample_rate))
        clamped = max(-1.0, min(1.0, val))
        sample = int(round(clamped * 32767.0))
        packed = struct.pack("<h", sample)
        for _ in range(channels):
            buf.extend(packed)
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(channels)
        wf.setsampwidth(2)
        wf.setframerate(sample_rate)
        wf.writeframes(bytes(buf))


class VersionAndPluginRuleTests(unittest.TestCase):
    def test_version_is_1_7_0(self) -> None:
        self.assertEqual(__version__, "1.7.0")

    def test_ui_chrome_gate_register_and_extra_rules(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            rule_id = "test_chrome_custom"
            try:
                ui_chrome_gate.register_rule(
                    rule_id,
                    lambda r, c: [ui_chrome_gate.UiChromeDiagnostic("game/a.tres", 1, "UIB901", "global custom")],
                )
                self.assertIn(rule_id, ui_chrome_gate.get_registered_rules())
                diags, stats = ui_chrome_gate.check_ui_chrome_gate(
                    root,
                    ui_chrome_gate.UiChromeGateConfig(resource_dirs=("game",)),
                    extra_rules=[
                        lambda r, c: [ui_chrome_gate.UiChromeDiagnostic("game/b.tres", 2, "UIB902", "per-call custom")],
                    ],
                )
                self.assertEqual(stats["customRulesExecuted"], 2)
                self.assertEqual({d.code for d in diags}, {"UIB901", "UIB902"})
            finally:
                self.assertTrue(ui_chrome_gate.unregister_rule(rule_id))

    def test_ui_theme_gate_register_and_extra_rules(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            rule_id = "test_theme_custom"
            try:
                ui_theme_gate.register_rule(
                    rule_id,
                    lambda r, c: [ui_theme_gate.UiThemeDiagnostic("game/s.tscn", 3, "THEME901", "global theme rule")],
                )
                diags, stats = ui_theme_gate.check_ui_theme_gate(
                    root,
                    ui_theme_gate.UiThemeGateConfig(scene_dirs=("game",)),
                    extra_rules={"extra": lambda r, c: [ui_theme_gate.UiThemeDiagnostic("game/s.tscn", 4, "THEME902", "extra rule")]},
                )
                self.assertEqual(stats["customRulesExecuted"], 2)
                self.assertEqual({d.code for d in diags}, {"THEME901", "THEME902"})
            finally:
                self.assertTrue(ui_theme_gate.unregister_rule(rule_id))

    def test_localization_hygiene_register_and_extra_rules(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            rule_id = "test_l10n_custom"
            try:
                localization_hygiene.register_rule(
                    rule_id,
                    lambda r, m, c: [LocalizationDiagnostic("game/ui.cs", 5, 1, "L10N901", "global l10n rule")],
                )
                diags, stats = localization_hygiene.check_localization_hygiene(
                    root,
                    None,
                    localization_hygiene.LocalizationHygieneConfig(source_dirs=("game",)),
                    extra_rules=[
                        lambda r, m, c: [LocalizationDiagnostic("game/ui.cs", 6, 1, "L10N902", "extra l10n rule")],
                    ],
                )
                self.assertEqual(stats["customRulesExecuted"], 2)
                self.assertEqual({d.code for d in diags}, {"L10N901", "L10N902"})
            finally:
                self.assertTrue(localization_hygiene.unregister_rule(rule_id))


class BakeUiChromeTests(unittest.TestCase):
    def test_baked_9slice_is_deterministic_and_passes_chrome_gate(self) -> None:
        spec = bake_ui_chrome.NineSliceBakeSpec(
            name="panel_card",
            width=48,
            height=48,
            corner_radius=6.0,
            border_width=2.0,
            outer_padding=1,
            supersample=4,
        )
        img1 = bake_ui_chrome.bake_nine_slice(spec)
        img2 = bake_ui_chrome.bake_nine_slice(spec)
        self.assertEqual(img1.pixels, img2.pixels)
        self.assertEqual(img1.pixel_at(0, 0)[3], 0)
        self.assertGreater(img1.pixel_at(24, 24)[3], 200)

        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            out_dir = root / "game/assets/ui"
            manifest = root / "game/assets/ui/chrome_manifest.json"
            records = bake_ui_chrome.bake_chrome_batch([spec], out_dir, manifest_path=manifest)
            self.assertEqual(len(records), 1)
            self.assertTrue((out_dir / "panel_card.png").is_file())
            decoded = png_io.read_png(out_dir / "panel_card.png")
            self.assertEqual((decoded.width, decoded.height), (48, 48))

            rec = records[0]
            chrome_cfg = ui_chrome_gate.UiChromeGateConfig(
                resource_dirs=(),
                nine_slice_assets=(
                    ui_chrome_gate.NineSliceAssetSpec(
                        rel_path="game/assets/ui/panel_card.png",
                        margin_left=int(rec["margin_left"]),
                        margin_top=int(rec["margin_top"]),
                        margin_right=int(rec["margin_right"]),
                        margin_bottom=int(rec["margin_bottom"]),
                        require_transparent_outer_border=True,
                    ),
                ),
            )
            diags, stats = ui_chrome_gate.check_ui_chrome_gate(root, chrome_cfg)
            self.assertEqual(diags, [])
            self.assertEqual(stats["nineSliceAssetsChecked"], 1)

    def test_bake_cli_json_roundtrip(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            spec_path = root / "spec.json"
            spec_path.write_text(
                json.dumps({"assets": [{"name": "btn_normal", "width": 32, "height": 24, "supersample": 2}]}),
                encoding="utf-8",
            )
            out_dir = root / "out"
            buf = io.StringIO()
            with contextlib.redirect_stdout(buf):
                rc = bake_ui_chrome.cli_main(["--spec", str(spec_path), "--out-dir", str(out_dir), "--json"])
            self.assertEqual(rc, 0)
            payload = json.loads(buf.getvalue())
            self.assertEqual(payload["verdict"], "pass")
            self.assertTrue((out_dir / "btn_normal.png").is_file())


class UiLayoutGuardsTests(unittest.TestCase):
    def test_detects_uil001_uil002_uil003_uil004_and_respects_ignore(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            scene = root / "game/ui/BadPanel.tscn"
            scene.parent.mkdir(parents=True, exist_ok=True)
            scene.write_text(
                '[gd_scene format=3]\n'
                '[node name="Root" type="Control"]\n'
                '[node name="Huge" type="Panel" parent="."]\n'
                'custom_minimum_size = Vector2(2000, 100)\n'
                '[node name="LongLbl" type="Label" parent="."]\n'
                'text = "This is a deliberately long unwrapped label exceeding forty eight characters"\n'
                '[node name="OuterScroll" type="ScrollContainer" parent="."]\n'
                '[node name="InnerScroll" type="ScrollContainer" parent="OuterScroll"]\n',
                encoding="utf-8",
            )
            cs = root / "game/ui/LayoutHelper.cs"
            cs.write_text(
                "public class LayoutHelper {\n"
                "  void Bad() { label.Size = new Vector2(300f, 0f); }\n"
                "  void Ignored() { label.Size = new Vector2(300f, 0); // ui-layout:ignore\n"
                "  }\n"
                "  void Thrash() { label.Text = \"\"; label.Text = value; }\n"
                "}\n",
                encoding="utf-8",
            )
            diags, stats = ui_layout_guards.check_ui_layout_guards(root)
            codes = [d.code for d in diags]
            self.assertIn("UIL001", codes)
            self.assertIn("UIL002", codes)
            self.assertEqual(codes.count("UIL003"), 2)
            self.assertIn("UIL004", codes)
            self.assertEqual(stats["scenesScanned"], 1)
            self.assertEqual(stats["csFilesScanned"], 1)


class AudioGateTests(unittest.TestCase):
    def test_valid_wav_and_manifest_pass(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            wav_path = root / "game/assets/audio/click.wav"
            _write_pcm16_wav(wav_path, sample_rate=44100, channels=1, duration_s=0.2, amplitude=0.4)
            manifest = root / "game/assets/audio/cues.json"
            manifest.write_text(
                json.dumps({"cues": [{"id": "ui.click", "path": "res://game/assets/audio/click.wav"}]}),
                encoding="utf-8",
            )
            cfg = audio_gate.AudioGateConfig(
                audio_dirs=("game/assets/audio",),
                manifest_path="game/assets/audio/cues.json",
                flag_orphan_files=True,
            )
            diags, stats = audio_gate.check_audio_gate(root, cfg)
            self.assertEqual(diags, [])
            self.assertEqual(stats["wavFilesAnalyzed"], 1)
            self.assertEqual(stats["manifestCuesChecked"], 1)

    def test_detects_clipping_silence_rate_and_manifest_defects(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write_pcm16_wav(root / "game/assets/audio/clip.wav", sample_rate=16000, amplitude=1.0, dc_offset=0.2)
            _write_pcm16_wav(root / "game/assets/audio/silent.wav", sample_rate=44100, amplitude=0.0)
            bad_ogg = root / "game/assets/audio/broken.ogg"
            bad_ogg.write_bytes(b"NOT_OGG_DATA")
            manifest = root / "game/assets/audio/cues.json"
            manifest.write_text(
                json.dumps({
                    "cues": [
                        {"id": "dup", "path": "game/assets/audio/missing.wav"},
                        {"id": "dup", "path": "game/assets/audio/clip.wav"},
                    ]
                }),
                encoding="utf-8",
            )
            cfg = audio_gate.AudioGateConfig(
                audio_dirs=("game/assets/audio",),
                manifest_path="game/assets/audio/cues.json",
                flag_orphan_files=True,
            )
            diags, _ = audio_gate.check_audio_gate(root, cfg)
            codes = {d.code for d in diags}
            self.assertTrue({"AUD001", "AUD002", "AUD004", "AUD006"}.issubset(codes))


class EditionStripTests(unittest.TestCase):
    def test_strip_json_po_and_pck_end_to_end(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            out = root / "dist"

            json_src = root / "data/catalog.json"
            json_src.parent.mkdir(parents=True, exist_ok=True)
            json_src.write_text(
                json.dumps({
                    "edition": "sample",
                    "secret_debug": True,
                    "items": [{"id": "base_01"}, {"id": "dlc_02"}, {"id": "base_02"}],
                }),
                encoding="utf-8",
            )

            po_src = root / "l10n/en.po"
            po_src.parent.mkdir(parents=True, exist_ok=True)
            po_src.write_text(
                'msgid ""\n'
                'msgstr "Language: en\\n"\n\n'
                'msgid "ui.start"\n'
                'msgstr "Start"\n\n'
                'msgid "dlc.chapter2"\n'
                'msgstr "Chapter 2"\n',
                encoding="utf-8",
            )

            pck_src = root / "packs/content.pck"
            edition_strip.create_pck_archive(
                pck_src,
                {
                    "res://base/core.json": b'{"ok":true}',
                    "res://dlc/extra.json": b'{"dlc":true}',
                    "res://debug/internal.txt": b"debug",
                },
            )

            cfg = edition_strip.EditionStripConfig(
                json_rules=(
                    edition_strip.JsonStripRule(
                        rel_path="data/catalog.json",
                        denied_keys=("secret_debug",),
                        list_field="items",
                        allowed_ids=("base_01", "base_02"),
                    ),
                ),
                po_rules=(
                    edition_strip.PoStripRule(
                        rel_path="l10n/en.po",
                        allowed_prefixes=("ui.",),
                    ),
                ),
                pck_rules=(
                    edition_strip.PckStripRule(
                        rel_path="packs/content.pck",
                        allowed_patterns=("base/*",),
                    ),
                ),
            )

            summary = edition_strip.apply_edition_strip(root, out, cfg)
            self.assertEqual(summary["filesProcessed"], 3)

            stripped_json = json.loads((out / "data/catalog.json").read_text(encoding="utf-8"))
            self.assertNotIn("secret_debug", stripped_json)
            self.assertEqual([i["id"] for i in stripped_json["items"]], ["base_01", "base_02"])

            stripped_po = parse_po_file(out / "l10n/en.po", "en.po", "en")
            self.assertEqual([e.key for e in stripped_po.entries], ["ui.start"])

            pck_entries = edition_strip.list_pck_entries(out / "packs/content.pck")
            self.assertEqual(pck_entries, ["res://base/core.json"])


if __name__ == "__main__":
    unittest.main()
