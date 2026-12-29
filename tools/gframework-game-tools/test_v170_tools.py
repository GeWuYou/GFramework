# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for v1.7.0 gframework_game_tools plug-in rules, chrome baker, layout guards, audio gate, and edition strip."""
from __future__ import annotations

import contextlib
import io
import json
import math
import os
from pathlib import Path
import shutil
import struct
import subprocess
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
    def test_version_is_2_1_0(self) -> None:
        self.assertEqual(__version__, "2.1.1")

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

    def test_bake_chrome_batch_rejects_traversal_and_absolute_names(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            out_dir = root / "out"
            sentinel = root / "existing.png"
            sentinel.write_bytes(b"KEEP_ME")

            for bad_name in ("../existing", "../existing.png", str(sentinel), "sub/../../existing"):
                with self.assertRaises(ValueError):
                    bake_ui_chrome.bake_chrome_batch(
                        [bake_ui_chrome.NineSliceBakeSpec(name=bad_name, width=16, height=16, supersample=1)],
                        out_dir,
                    )
            self.assertEqual(sentinel.read_bytes(), b"KEEP_ME")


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

    def test_oversized_audio_skips_decoding_and_compressed_header_reads_bounded(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            # 构造非合法 WAV 但超出预算大小的文件：跳过完整解码后仅报告 AUD005，不产生 AUD001/AUD004。
            oversized_wav = root / "game/assets/audio/huge.wav"
            oversized_wav.parent.mkdir(parents=True, exist_ok=True)
            oversized_wav.write_bytes(b"NOT_A_WAV_" * 20)

            valid_ogg = root / "game/assets/audio/ok.ogg"
            valid_ogg.write_bytes(b"OggS" + b"\x00" * 32)

            cfg = audio_gate.AudioGateConfig(
                audio_dirs=("game/assets/audio",),
                max_file_size_bytes=64,
            )
            diags, stats = audio_gate.check_audio_gate(root, cfg)
            self.assertEqual(stats["audioFilesScanned"], 2)
            self.assertEqual(stats["wavFilesAnalyzed"], 0)
            self.assertEqual([(d.path, d.code) for d in diags], [("game/assets/audio/huge.wav", "AUD005")])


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

    def test_strip_po_rejects_msgctxt_and_plurals_without_writing_output(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            ctx_po = root / "ctx.po"
            ctx_po.write_text(
                'msgid ""\n'
                'msgstr "Language: en\\n"\n\n'
                'msgctxt "menu"\n'
                'msgid "ui.play"\n'
                'msgstr "Play"\n',
                encoding="utf-8",
            )
            dst_ctx = root / "out/ctx.po"
            with self.assertRaises(ValueError):
                edition_strip.strip_po_file(ctx_po, dst_ctx, allowed_prefixes=("ui.",))
            self.assertFalse(dst_ctx.exists())

            plural_po = root / "plural.po"
            plural_po.write_text(
                'msgid ""\n'
                'msgstr "Language: en\\n"\n\n'
                'msgid "item.one"\n'
                'msgid_plural "item.many"\n'
                'msgstr[0] "1 item"\n'
                'msgstr[1] "{0} items"\n',
                encoding="utf-8",
            )
            dst_plural = root / "out/plural.po"
            with self.assertRaises(ValueError):
                edition_strip.strip_po_file(plural_po, dst_plural, allowed_prefixes=("item.",))
            self.assertFalse(dst_plural.exists())

    def test_strip_po_allows_blank_translations_inside_and_outside_allowlist(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            src = root / "wip.po"
            src.write_text(
                'msgid ""\n'
                'msgstr "Language: en\\n"\n\n'
                'msgid "ui.start"\n'
                'msgstr "Start"\n\n'
                'msgid "ui.todo"\n'
                'msgstr ""\n\n'
                'msgid "dlc.untranslated"\n'
                'msgstr ""\n',
                encoding="utf-8",
            )
            dst = root / "out/wip.po"
            stats = edition_strip.strip_po_file(src, dst, allowed_prefixes=("ui.",))
            self.assertEqual(stats, {"kept": 2, "removed": 1})

            parsed = parse_po_file(dst, "wip.po", "en")
            self.assertEqual([(e.key, e.value) for e in parsed.entries], [("ui.start", "Start"), ("ui.todo", "")])

    def test_strip_po_rejects_kept_fuzzy_entry_and_drops_excluded_fuzzy_entry(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            src = root / "fuzzy.po"
            src.write_text(
                'msgid ""\n'
                'msgstr "Language: en\\n"\n\n'
                'msgid "ui.start"\n'
                'msgstr "Start"\n\n'
                '#, fuzzy\n'
                'msgid "dlc.draft"\n'
                'msgstr "Rough draft"\n',
                encoding="utf-8",
            )

            # 白名单排除 fuzzy 条目时可安全裁剪，不写入未审译文。
            dst_ok = root / "out/ok.po"
            stats = edition_strip.strip_po_file(src, dst_ok, allowed_prefixes=("ui.",))
            self.assertEqual(stats, {"kept": 1, "removed": 1})
            parsed_ok = parse_po_file(dst_ok, "ok.po", "en")
            self.assertEqual([(e.key, e.value) for e in parsed_ok.entries], [("ui.start", "Start")])

            # 白名单保留 fuzzy 条目时拒绝剥离 #, fuzzy 标记并抛出 ValueError（不写盘）。
            dst_fail = root / "out/fail.po"
            with self.assertRaises(ValueError):
                edition_strip.strip_po_file(src, dst_fail, allowed_prefixes=("ui.", "dlc."))
            self.assertFalse(dst_fail.exists())

    def test_apply_edition_strip_rejects_traversal_absolute_and_in_place_overwrite(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp) / "src"
            out = Path(tmp) / "out"
            src_json = root / "data/catalog.json"
            src_json.parent.mkdir(parents=True, exist_ok=True)
            original_content = '{"keep": 1, "secret": 2}\n'
            src_json.write_text(original_content, encoding="utf-8")

            # 拒绝绝对路径
            with self.assertRaises(ValueError):
                edition_strip.apply_edition_strip(
                    root,
                    out,
                    edition_strip.EditionStripConfig(
                        json_rules=(edition_strip.JsonStripRule(rel_path=str(src_json), denied_keys=("secret",)),),
                    ),
                )

            # 拒绝 .. 越界路径
            with self.assertRaises(ValueError):
                edition_strip.apply_edition_strip(
                    root,
                    out,
                    edition_strip.EditionStripConfig(
                        json_rules=(edition_strip.JsonStripRule(rel_path="../src/data/catalog.json"),),
                    ),
                )

            # 拒绝输出覆盖源文件（root == output_dir）
            with self.assertRaises(ValueError):
                edition_strip.apply_edition_strip(
                    root,
                    root,
                    edition_strip.EditionStripConfig(
                        json_rules=(edition_strip.JsonStripRule(rel_path="data/catalog.json", denied_keys=("secret",)),),
                    ),
                )
            self.assertEqual(src_json.read_text(encoding="utf-8"), original_content)

    def test_strip_pck_verifies_independent_godot_v2_and_v3_binary_layouts(self) -> None:
        import hashlib

        def align(value: int, step: int) -> int:
            rem = value % step
            return value if rem == 0 else value + (step - rem)

        def build_independent_pck(version: int, files: list[tuple[str, bytes]]) -> bytes:
            encoded = []
            for vpath, data in files:
                raw = vpath.encode("utf-8")
                padded = raw + b"\x00" * (align(len(raw), 4) - len(raw))
                encoded.append((padded, data))

            # 构建文件载荷区（按 32 字节对齐）
            payload = bytearray()
            rel_offsets: list[int] = []
            for _, data in encoded:
                pad = align(len(payload), 32) - len(payload)
                if pad:
                    payload.extend(b"\x00" * pad)
                rel_offsets.append(len(payload))
                payload.extend(data)

            # 构建目录区
            directory = bytearray(struct.pack("<I", len(encoded)))
            for (padded_name, data), rel_off in zip(encoded, rel_offsets):
                directory.extend(struct.pack("<I", len(padded_name)))
                directory.extend(padded_name)
                directory.extend(struct.pack("<QQ", rel_off, len(data)))
                directory.extend(hashlib.md5(data).digest())
                directory.extend(struct.pack("<I", 0))

            minor_by_ver = {2: 4, 3: 5, 4: 8}
            blob = bytearray()
            blob.extend(b"GDPC")
            blob.extend(struct.pack("<4I", version, 4, minor_by_ver[version], 0))
            if version == 2:
                header_size = 4 + 16 + 12 + 64
                file_base = align(header_size + len(directory), 32)
                blob.extend(struct.pack("<IQ", 0, file_base))
                blob.extend(b"\x00" * 64)
                blob.extend(directory)
                blob.extend(b"\x00" * (file_base - len(blob)))
                blob.extend(payload)
            else:
                # Godot 4.5+ PCK v3/v4: header (with PACK_REL_FILEBASE & dir_offset) -> aligned payload -> directory
                header_size = 4 + 16 + 12 + 8 + 64
                file_base = align(header_size, 32)
                dir_offset = align(file_base + len(payload), 32)
                blob.extend(struct.pack("<IQQ", 2, file_base, dir_offset))
                blob.extend(b"\x00" * 64)
                blob.extend(b"\x00" * (file_base - len(blob)))
                blob.extend(payload)
                blob.extend(b"\x00" * (dir_offset - len(blob)))
                blob.extend(directory)
            return bytes(blob)

        def parse_independent_pck_v2(raw: bytes) -> tuple[tuple[int, int, int, int], dict[str, bytes]]:
            self.assertEqual(raw[:4], b"GDPC")
            pack_ver, maj, minor, patch = struct.unpack_from("<4I", raw, 4)
            self.assertEqual(pack_ver, 2)
            flags, file_base = struct.unpack_from("<IQ", raw, 20)
            self.assertEqual(flags, 0)
            self.assertEqual(file_base % 32, 0)
            pos = 20 + 12 + 64
            count = struct.unpack_from("<I", raw, pos)[0]
            pos += 4
            extracted: dict[str, bytes] = {}
            for _ in range(count):
                plen = struct.unpack_from("<I", raw, pos)[0]
                self.assertEqual(plen % 4, 0)
                pos += 4
                vpath = raw[pos:pos + plen].rstrip(b"\x00").decode("utf-8")
                pos += plen
                rel_off, size = struct.unpack_from("<QQ", raw, pos)
                pos += 16
                md5_digest = raw[pos:pos + 16]
                pos += 16
                entry_flags = struct.unpack_from("<I", raw, pos)[0]
                pos += 4
                self.assertEqual(entry_flags, 0)
                abs_off = file_base + rel_off
                self.assertEqual(abs_off % 32, 0)
                content = raw[abs_off:abs_off + size]
                self.assertEqual(hashlib.md5(content).digest(), md5_digest)
                extracted[vpath] = content
            self.assertLessEqual(pos, file_base)
            return (pack_ver, maj, minor, patch), extracted

        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            sample_files = [
                ("base/core.json", b'{"edition":"core","items":[1,2,3]}'),
                ("dlc/boss.bin", b"\xDE\xAD\xBE\xEF" * 17),
            ]
            for version, expected_minor in ((2, 4), (3, 5), (4, 8)):
                src_pck = root / f"in_v{version}.pck"
                dst_pck = root / f"out_v{version}.pck"
                src_pck.write_bytes(build_independent_pck(version, sample_files))

                stats = edition_strip.strip_pck_archive(
                    src_pck,
                    dst_pck,
                    allowed_patterns=("base/*",),
                )
                self.assertEqual(stats, {"kept": 1, "removed": 1})

                header_ver, extracted = parse_independent_pck_v2(dst_pck.read_bytes())
                self.assertEqual(header_ver, (2, 4, expected_minor, 0))
                self.assertEqual(extracted, {"base/core.json": b'{"edition":"core","items":[1,2,3]}'})

    def test_strip_pck_roundtrip_with_live_godot_engine_when_available(self) -> None:
        godot_bin = os.environ.get("GODOT_BIN") or shutil.which("godot") or shutil.which("godot4")
        if not godot_bin or not Path(godot_bin).is_file():
            self.skipTest("Set GODOT_BIN or install godot on PATH to run live Godot PCK verification.")

        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            proj = root / "proj"
            proj.mkdir()
            (proj / "project.godot").write_text(
                'config_version=5\n\n[application]\nconfig/name="pck_verify"\n',
                encoding="utf-8",
            )
            (proj / "a.json").write_text('{"keep":1}', encoding="utf-8")
            (proj / "b.json").write_text('{"drop":2}', encoding="utf-8")
            (proj / "pack.gd").write_text(
                "extends SceneTree\n"
                "func _init():\n"
                "    var args = OS.get_cmdline_user_args()\n"
                "    var packer = PCKPacker.new()\n"
                "    if packer.pck_start(args[0]) != OK:\n"
                "        quit(1)\n"
                '    packer.add_file("res://base/a.json", "res://a.json")\n'
                '    packer.add_file("res://dlc/b.json", "res://b.json")\n'
                "    packer.flush(true)\n"
                "    quit(0)\n",
                encoding="utf-8",
            )
            (proj / "verify.gd").write_text(
                "extends SceneTree\n"
                "func _init():\n"
                "    var args = OS.get_cmdline_user_args()\n"
                "    var ok = ProjectSettings.load_resource_pack(args[0], true)\n"
                '    var has_a = FileAccess.file_exists("res://base/a.json")\n'
                '    var has_b = FileAccess.file_exists("res://dlc/b.json")\n'
                '    var content = FileAccess.get_file_as_string("res://base/a.json")\n'
                '    quit(0 if (ok and has_a and not has_b and content == \'{"keep":1}\') else 3)\n',
                encoding="utf-8",
            )

            real_pck = root / "real_godot.pck"
            stripped_pck = root / "stripped_godot.pck"
            pack_proc = subprocess.run(
                [godot_bin, "--headless", "--path", str(proj), "--script", "res://pack.gd", "--", str(real_pck)],
                capture_output=True,
                text=True,
                timeout=30,
                check=False,
            )
            self.assertEqual(pack_proc.returncode, 0, pack_proc.stdout + pack_proc.stderr)

            stats = edition_strip.strip_pck_archive(real_pck, stripped_pck, allowed_patterns=("base/*",))
            self.assertEqual(stats, {"kept": 1, "removed": 1})

            verify_proc = subprocess.run(
                [godot_bin, "--headless", "--path", str(proj), "--script", "res://verify.gd", "--", str(stripped_pck)],
                capture_output=True,
                text=True,
                timeout=30,
                check=False,
            )
            self.assertEqual(verify_proc.returncode, 0, verify_proc.stdout + verify_proc.stderr)


if __name__ == "__main__":
    unittest.main()
