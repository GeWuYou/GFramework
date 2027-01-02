# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for gframework-game-tools v2.4.0 unified QA gates and declarative run-suite orchestration."""
from __future__ import annotations

from contextlib import redirect_stderr, redirect_stdout
import hashlib
import io
import json
import math
from pathlib import Path
import random
import struct
import sys
import tempfile
import unittest
from unittest import mock
import wave

TOOLS_DIR = Path(__file__).resolve().parent
if str(TOOLS_DIR) not in sys.path:
    sys.path.insert(0, str(TOOLS_DIR))

from gframework_game_tools import (
    __version__,
    audio_gate,
    cli,
    config,
    dev_cli,
    export_hygiene_gate,
    localization,
    localization_hygiene,
    png_io,
    ui_chrome_gate,
    ui_layout_guards,
    ui_theme_gate,
)
from gframework_game_tools.toolchain import ToolError


def _write_wav_samples(path: Path, samples: list[float], sample_rate: int = 22050, channels: int = 1) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    buf = bytearray()
    for s in samples:
        clamped = max(-0.999, min(0.999, s))
        buf.extend(struct.pack("<h", int(round(clamped * 32767))))
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(channels)
        wf.setsampwidth(2)
        wf.setframerate(sample_rate)
        wf.writeframes(bytes(buf))


def _make_broadband_wav(path: Path, *, sample_rate: int = 22050, duration_s: float = 0.2, seed: int = 42, fade_out: bool = True) -> None:
    rng = random.Random(seed)
    n = int(sample_rate * duration_s)
    # 1-pole lowpass filtered noise for mid-band centroid (~2-4 kHz)
    prev = 0.0
    raw: list[float] = []
    for _ in range(n):
        prev = 0.55 * prev + 0.45 * rng.uniform(-0.5, 0.5)
        raw.append(prev)
    if fade_out:
        fade_len = max(16, int(sample_rate * 0.03))
        for i in range(fade_len):
            raw[n - fade_len + i] *= 1.0 - (i + 1) / float(fade_len)
    _write_wav_samples(path, raw, sample_rate=sample_rate)


def _make_sine_wav(
    path: Path,
    freq_hz: float,
    *,
    sample_rate: int = 22050,
    duration_s: float = 0.2,
    amp: float = 0.35,
    fade_out: bool = True,
) -> None:
    n = int(sample_rate * duration_s)
    samples = [amp * math.sin(2.0 * math.pi * freq_hz * (i / sample_rate)) for i in range(n)]
    if fade_out:
        fade_len = max(16, int(sample_rate * 0.03))
        for i in range(fade_len):
            samples[n - fade_len + i] *= 1.0 - (i + 1) / float(fade_len)
    _write_wav_samples(path, samples, sample_rate=sample_rate)


def _build_ico_bytes(sizes: list[tuple[int, int]], *, png_sizes: set[int] = frozenset({256})) -> bytes:
    """Build a valid Windows .ico binary containing spec-compliant BMP DIB and optional PNG-in-ICO frames."""
    count = len(sizes)
    header = struct.pack("<HHH", 0, 1, count)
    dir_size = 6 + count * 16
    entries = bytearray()
    payloads = bytearray()
    cur_offset = dir_size
    for w, h in sizes:
        if w in png_sizes or w >= 256 or h >= 256:
            payload = png_io.write_png(None, png_io.PngImage(width=w, height=h, pixels=bytes(w * h * 4)))
        else:
            # Spec-compliant 32bpp BITMAPINFOHEADER (40 bytes) + XOR RGBA pixel bitmap + AND mask
            xor_bytes = bytes(w * h * 4)
            and_stride = ((w + 31) // 32) * 4
            and_bytes = bytes(and_stride * h)
            dib_hdr = struct.pack("<IiiHHIIiiII", 40, w, h * 2, 1, 32, 0, len(xor_bytes) + len(and_bytes), 0, 0, 0, 0)
            payload = dib_hdr + xor_bytes + and_bytes
        wb = 0 if w >= 256 else w
        hb = 0 if h >= 256 else h
        entries.extend(struct.pack("<BBBBHHII", wb, hb, 0, 0, 1, 32, len(payload), cur_offset))
        payloads.extend(payload)
        cur_offset += len(payload)
    return header + bytes(entries) + bytes(payloads)


def _write_nine_slice_png(
    path: Path,
    *,
    width: int = 24,
    height: int = 24,
    margin: int = 6,
    bg_rgba: tuple[int, int, int, int] = (30, 30, 40, 255),
    border_rgba: tuple[int, int, int, int] = (220, 200, 150, 255),
    transparent_outer: bool = True,
    right_border_rgba: tuple[int, int, int, int] | None = None,
    bleed_interior_px: bool = False,
) -> None:
    pixels = bytearray(width * height * 4)

    def set_px(x: int, y: int, rgba: tuple[int, int, int, int]) -> None:
        off = (y * width + x) * 4
        pixels[off : off + 4] = bytes(rgba)

    for y in range(height):
        for x in range(width):
            if transparent_outer and (x == 0 or y == 0 or x == width - 1 or y == height - 1):
                set_px(x, y, (0, 0, 0, 0))
            elif x < margin:
                set_px(x, y, border_rgba)
            elif x >= width - margin:
                set_px(x, y, right_border_rgba or border_rgba)
            elif y < margin or y >= height - margin:
                set_px(x, y, border_rgba)
            else:
                set_px(x, y, bg_rgba)
    if bleed_interior_px:
        # Place bright ornament pixels right inside the interior stretchable ring
        set_px(margin, margin, (255, 255, 255, 255))
        set_px(margin + 1, margin, (255, 255, 255, 255))
    png_io.write_png(path, png_io.PngImage(width=width, height=height, pixels=bytes(pixels)))


def _write_minimal_po_manifest(root: Path, *, en_body: str, zh_body: str, domain: str = "ui") -> Path:
    manifest_dir = root / "scripts/localization"
    manifest_dir.mkdir(parents=True, exist_ok=True)
    manifest_path = manifest_dir / "domains.json"
    manifest_path.write_text(
        json.dumps(
            {
                "schemaVersion": 1,
                "localizationDir": "game/localization",
                "defaultLocale": "en",
                "locales": [
                    {"code": "en", "name": "English"},
                    {"code": "zh_CN", "name": "Chinese"},
                ],
                "domains": [{"name": domain, "prefixes": ["ui"]}],
            }
        ),
        encoding="utf-8",
    )
    en_po = root / "game/localization/en" / f"{domain}.po"
    zh_po = root / "game/localization/zh_CN" / f"{domain}.po"
    en_po.parent.mkdir(parents=True, exist_ok=True)
    zh_po.parent.mkdir(parents=True, exist_ok=True)
    en_po.write_text('msgid ""\nmsgstr "Language: en\\n"\n\n' + en_body, encoding="utf-8")
    zh_po.write_text('msgid ""\nmsgstr "Language: zh_CN\\n"\n\n' + zh_body, encoding="utf-8")
    return manifest_path


class AudioGateV240Tests(unittest.TestCase):
    def test_version_is_2_5_0(self) -> None:
        self.assertEqual(__version__, "2.5.0")

    def test_aud007_spectral_centroid_narrowband_tail_click_and_loop_seam(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _make_broadband_wav(root / "game/assets/audio/sfx/impact.wav", fade_out=True)
            _make_sine_wav(root / "game/assets/audio/sfx/piercing_sine.wav", 6000.0, fade_out=True)
            _make_sine_wav(root / "game/assets/audio/sfx/sub_hum.wav", 120.0, fade_out=False)
            # Loop seam mismatch: loud first half, quiet second half
            sr = 22050
            n = int(sr * 0.4)
            rng = random.Random(7)
            loop_samples = [
                (0.5 if i < n // 2 else 0.05) * rng.uniform(-1.0, 1.0)
                for i in range(n)
            ]
            # Smooth final 10ms to avoid tail-click noise while keeping head/tail RMS diff high
            for i in range(220):
                loop_samples[n - 220 + i] *= 1.0 - (i + 1) / 220.0
            _write_wav_samples(root / "game/assets/audio/ambient/wind_loop.wav", loop_samples, sample_rate=sr)

            cfg = audio_gate.AudioGateConfig(
                audio_dirs=("game/assets/audio",),
                check_spectral_quality=True,
                min_spectral_centroid_hz=300.0,
                max_spectral_centroid_hz=5000.0,
                max_narrowband_ratio=0.55,
                max_tail_click_delta=0.05,
                max_loop_seam_rms_diff=0.08,
                loop_path_patterns=("*loop*.wav",),
            )
            diags, _stats = audio_gate.check_audio_gate(root, cfg)
            by_file: dict[str, list[str]] = {}
            for d in diags:
                self.assertEqual(d.code, "AUD007")
                by_file.setdefault(d.path, []).append(d.message)

            self.assertNotIn("game/assets/audio/sfx/impact.wav", by_file)
            piercing_msgs = " | ".join(by_file.get("game/assets/audio/sfx/piercing_sine.wav", []))
            self.assertIn("exceeds maximum", piercing_msgs)
            self.assertIn("narrowband", piercing_msgs)

            sub_msgs = " | ".join(by_file.get("game/assets/audio/sfx/sub_hum.wav", []))
            self.assertIn("below minimum", sub_msgs)
            self.assertIn("tail click", sub_msgs)

            loop_msgs = " | ".join(by_file.get("game/assets/audio/ambient/wind_loop.wav", []))
            self.assertIn("loop seam", loop_msgs)

    def test_aud008_sha256_ledger_parity_all_shapes(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            a_path = root / "game/assets/audio/sfx/click.wav"
            b_path = root / "game/assets/audio/sfx/extra.wav"
            _make_broadband_wav(a_path)
            _make_broadband_wav(b_path, seed=99)
            a_hash = hashlib.sha256(a_path.read_bytes()).hexdigest()
            b_hash = hashlib.sha256(b_path.read_bytes()).hexdigest()
            ledger = root / "game/assets/audio/sha256_ledger.json"

            # 1. Shape {"files": [{"path", "sha256"}]} passes cleanly
            ledger.write_text(
                json.dumps(
                    {
                        "files": [
                            {"path": "game/assets/audio/sfx/click.wav", "sha256": a_hash},
                            {"path": "game/assets/audio/sfx/extra.wav", "sha256": b_hash},
                        ]
                    }
                ),
                encoding="utf-8",
            )
            cfg = audio_gate.AudioGateConfig(
                audio_dirs=("game/assets/audio",),
                sha256_ledger_path="game/assets/audio/sha256_ledger.json",
                require_all_in_ledger=True,
            )
            diags, stats = audio_gate.check_audio_gate(root, cfg)
            self.assertEqual(diags, [])
            self.assertEqual(stats["ledgerEntriesChecked"], 2)

            # 2. Shape {"assets": {...}} with mismatch + missing + unledgered asset
            ledger.write_text(
                json.dumps(
                    {
                        "assets": {
                            "game/assets/audio/sfx/click.wav": "0" * 64,
                            "game/assets/audio/sfx/ghost.wav": a_hash,
                        }
                    }
                ),
                encoding="utf-8",
            )
            diags, _ = audio_gate.check_audio_gate(root, cfg)
            codes = [d.code for d in diags]
            msgs = "\n".join(d.message for d in diags)
            self.assertEqual(codes, ["AUD008", "AUD008", "AUD008"])
            self.assertIn("SHA-256 mismatch", msgs)
            self.assertIn("missing on disk", msgs)
            self.assertIn("missing from SHA-256 ledger", msgs)

            # 3. Shape plain {path: hex} passes cleanly
            ledger.write_text(
                json.dumps(
                    {
                        "game/assets/audio/sfx/click.wav": a_hash,
                        "game/assets/audio/sfx/extra.wav": b_hash,
                    }
                ),
                encoding="utf-8",
            )
            diags, _ = audio_gate.check_audio_gate(root, cfg)
            self.assertEqual(diags, [])

    def test_aud009_opt_in_ffmpeg_lufs_disabled_skip_error_and_mocked(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _make_broadband_wav(root / "game/assets/audio/bgm/theme.wav")

            # Disabled by default -> runner never invoked
            called: list[list[str]] = []

            def fake_runner(cmd: list[str]) -> tuple[int, str]:
                called.append(cmd)
                return 0, "Summary:\n  I: -16.0 LUFS\n  Peak: -1.5 dBFS\n"

            diags, stats = audio_gate.check_audio_gate(
                root,
                audio_gate.AudioGateConfig(audio_dirs=("game/assets/audio",)),
                ffmpeg_runner=fake_runner,
            )
            self.assertEqual(diags, [])
            self.assertEqual(called, [])
            self.assertEqual(stats["lufsFilesAnalyzed"], 0)

            # Missing ffmpeg behavior: skip vs error
            with mock.patch("gframework_game_tools.audio_gate.shutil.which", return_value=None):
                skip_diags, skip_stats = audio_gate.check_audio_gate(
                    root,
                    audio_gate.AudioGateConfig(
                        audio_dirs=("game/assets/audio",),
                        check_ffmpeg_lufs=True,
                        ffmpeg_bin="nonexistent-ffmpeg-bin",
                        ffmpeg_missing_behavior="skip",
                    ),
                )
                self.assertEqual(skip_diags, [])
                self.assertEqual(skip_stats["ffmpegSkipped"], 1)

                err_diags, _ = audio_gate.check_audio_gate(
                    root,
                    audio_gate.AudioGateConfig(
                        audio_dirs=("game/assets/audio",),
                        check_ffmpeg_lufs=True,
                        ffmpeg_bin="nonexistent-ffmpeg-bin",
                        ffmpeg_missing_behavior="error",
                    ),
                )
                self.assertEqual([d.code for d in err_diags], ["AUD009"])

            # Mocked runner pass
            pass_cfg = audio_gate.AudioGateConfig(
                audio_dirs=("game/assets/audio",),
                check_ffmpeg_lufs=True,
                min_integrated_lufs=-20.0,
                max_integrated_lufs=-12.0,
                max_true_peak_dbtp=-1.0,
            )
            pass_diags, pass_stats = audio_gate.check_audio_gate(root, pass_cfg, ffmpeg_runner=fake_runner)
            self.assertEqual(pass_diags, [])
            self.assertEqual(pass_stats["lufsFilesAnalyzed"], 1)
            self.assertEqual(len(called), 1)

            # Mocked runner failing integrated LUFS + true peak
            def loud_runner(_cmd: list[str]) -> tuple[int, str]:
                return 0, "Summary:\n  I: -8.5 LUFS\n  Peak: -0.2 dBFS\n"

            fail_diags, _ = audio_gate.check_audio_gate(root, pass_cfg, ffmpeg_runner=loud_runner)
            self.assertEqual([d.code for d in fail_diags], ["AUD009", "AUD009"])

            # Missing Peak in ffmpeg output must fail when max_true_peak_dbtp is configured
            no_peak_diags, _ = audio_gate.check_audio_gate(
                root, pass_cfg, ffmpeg_runner=lambda _cmd: (0, "Summary:\n  I: -16.0 LUFS\n")
            )
            self.assertEqual([d.code for d in no_peak_diags], ["AUD009"])

            # Oversized asset must be skipped by SHA-256 ledger hashing and ffmpeg LUFS pass
            called_oversized: list[list[str]] = []
            ledger = root / "game/assets/audio/ledger.json"
            ledger.write_text(json.dumps({"game/assets/audio/bgm/theme.wav": "0" * 64}), encoding="utf-8")
            oversized_cfg = audio_gate.AudioGateConfig(
                audio_dirs=("game/assets/audio",),
                max_file_size_bytes=64,
                sha256_ledger_path="game/assets/audio/ledger.json",
                check_ffmpeg_lufs=True,
                min_integrated_lufs=-20.0,
            )
            ov_diags, ov_stats = audio_gate.check_audio_gate(
                root,
                oversized_cfg,
                ffmpeg_runner=lambda cmd: (called_oversized.append(cmd) or (0, "I: -16.0 LUFS")),
            )
            self.assertEqual([d.code for d in ov_diags], ["AUD005"])
            self.assertEqual(called_oversized, [])
            self.assertEqual(ov_stats["lufsFilesAnalyzed"], 0)


class UiThemeGateV240Tests(unittest.TestCase):
    def test_uit001_multi_tokens_uit002_multiline_and_uit004_target_typed_prefix_denylist(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            theme = root / "game/ui/theme.tres"
            theme.parent.mkdir(parents=True, exist_ok=True)
            theme.write_text(
                '[gd_resource type="Theme" format=3]\n\n[resource]\n'
                'default_font_size = 16\n'
                'Palette/colors/ink_primary = Color(1, 1, 1, 1)\n'
                'Palette/font_sizes/body = 16\n',
                encoding="utf-8",
            )
            (root / "game/ui/TokensA.cs").write_text(
                'public static class TokensA {\n'
                '    public static readonly UiColorToken Ink = new("ink_primary");\n'
                '}\n',
                encoding="utf-8",
            )
            (root / "game/ui/TokensB.cs").write_text(
                'public static class TokensB {\n'
                '    public static readonly UiColorToken Missing = new("ghost_color");\n'
                '}\n',
                encoding="utf-8",
            )
            (root / "game/ui/ThemeFacade.cs").write_text(
                'public static class ThemeFacade {\n'
                '    public static void Apply(Control c) => c.AddThemeConstantOverride("separation", 8);\n'
                '}\n',
                encoding="utf-8",
            )
            # Allowed prefix except explicitly denylisted file
            (root / "game/vfx/ParticleColor.cs").parent.mkdir(parents=True, exist_ok=True)
            (root / "game/vfx/ParticleColor.cs").write_text(
                'public class ParticleColor { Color c = new(1f, 0f, 0f, 1f); }\n',
                encoding="utf-8",
            )
            (root / "game/vfx/HudOverlay.cs").write_text(
                'public class HudOverlay {\n'
                '    Color bad = new(0.2f, 0.3f, 0.4f, 1f);\n'
                '    void Foo(Control c) {\n'
                '        c.AddThemeConstantOverride(\n'
                '            "separation",\n'
                '            12\n'
                '        );\n'
                '    }\n'
                '}\n',
                encoding="utf-8",
            )

            cfg = ui_theme_gate.UiThemeGateConfig(
                scene_dirs=("game",),
                source_dirs=("game",),
                theme_files=("game/ui/theme.tres",),
                tokens_files=("game/ui/TokensA.cs", "game/ui/TokensB.cs"),
                theme_facade_files=("game/ui/ThemeFacade.cs",),
                forbid_inline_colors=True,
                color_allowlist_prefixes=("game/vfx/",),
                color_denylist=("game/vfx/HudOverlay.cs",),
            )
            diags, _ = ui_theme_gate.check_ui_theme_gate(root, cfg)
            pairs = [(d.path, d.code) for d in diags]
            self.assertIn(("game/ui/TokensB.cs", "UIT001"), pairs)
            self.assertIn(("game/vfx/HudOverlay.cs", "UIT002"), pairs)
            self.assertIn(("game/vfx/HudOverlay.cs", "UIT004"), pairs)
            self.assertNotIn(("game/vfx/ParticleColor.cs", "UIT004"), pairs)

    def test_uit007_to_uit012_rules(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            # Theme with wrong EmptyPanel style, SystemFont, and nested FontVariation (forward ref)
            theme = root / "game/ui/main.tres"
            theme.parent.mkdir(parents=True, exist_ok=True)
            theme.write_text(
                '[gd_resource type="Theme" format=3]\n\n'
                '[sub_resource type="StyleBoxFlat" id="sb_flat"]\n'
                '[sub_resource type="SystemFont" id="sys_f"]\n'
                '[sub_resource id="fv_outer" type="FontVariation"]\n'
                'base_font = SubResource("fv_inner")\n'
                '[sub_resource type="FontVariation" id="fv_inner"]\n\n'
                '[resource]\n'
                'default_font_size = 16\n'
                'EmptyPanel/base_type = &"PanelContainer"\n'
                'EmptyPanel/styles/panel = SubResource("sb_flat")\n',
                encoding="utf-8",
            )
            # Scene with SystemFont + small BBCode font_size
            scene = root / "game/ui/hud.tscn"
            scene.write_text(
                '[gd_scene format=3]\n'
                '[sub_resource type="SystemFont" id="sf1"]\n'
                '[node name="Root" type="RichTextLabel"]\n'
                'text = "[font_size=10]Tiny[/font_size]"\n',
                encoding="utf-8",
            )
            # C# file with SystemFont, nested FontVariation, small BBCode, positional & named DrawString
            cs = root / "game/ui/Widget.cs"
            cs.write_text(
                'public class Widget {\n'
                '    void Build(Font f) {\n'
                '        var sys = new SystemFont();\n'
                '        var inner = new FontVariation();\n'
                '        var outer = new FontVariation { BaseFont = inner };\n'
                '        var bb = "[font_size=11]Small[/font_size]";\n'
                '        var okBb = "[font_size=16]Good[/font_size]";\n'
                '        DrawString(f, Vector2.Zero, "A", HorizontalAlignment.Left, -1, 10);\n'
                '        DrawMultilineString(f, Vector2.Zero, "B", fontSize: 12);\n'
                '        DrawString(f, Vector2.Zero, "C", HorizontalAlignment.Left, -1, 16);\n'
                '        DrawString(f, Vector2.Zero, "D", fontSize: 10); // ui-theme:ignore\n'
                '    }\n'
                '}\n',
                encoding="utf-8",
            )
            # Font import missing determinism
            imp = root / "game/assets/fonts/Body.ttf.import"
            imp.parent.mkdir(parents=True, exist_ok=True)
            imp.write_text(
                '[remap]\nimporter="font_data_dynamic"\n\n'
                '[params]\nallow_system_fallback=true\n',
                encoding="utf-8",
            )

            cfg = ui_theme_gate.UiThemeGateConfig(
                scene_dirs=("game/ui",),
                source_dirs=("game/ui",),
                theme_files=("game/ui/main.tres",),
                require_empty_panel_variation=True,
                required_variations=("CardPanel",),
                forbid_system_font=True,
                forbid_nested_font_variation=True,
                check_cjk_ttf_import_determinism=True,
                font_import_dirs=("game/assets/fonts",),
                min_bbcode_font_size_px=14,
                min_canvas_draw_string_font_size_px=14,
            )
            diags, _ = ui_theme_gate.check_ui_theme_gate(root, cfg)
            codes_by_path: dict[str, list[str]] = {}
            for d in diags:
                codes_by_path.setdefault(d.path, []).append(d.code)

            self.assertEqual(codes_by_path["game/ui/main.tres"].count("UIT007"), 2)  # wrong StyleBoxEmpty + missing CardPanel
            self.assertIn("UIT008", codes_by_path["game/ui/main.tres"])
            self.assertIn("UIT009", codes_by_path["game/ui/main.tres"])
            self.assertIn("UIT008", codes_by_path["game/ui/hud.tscn"])
            self.assertIn("UIT011", codes_by_path["game/ui/hud.tscn"])
            self.assertIn("UIT008", codes_by_path["game/ui/Widget.cs"])
            self.assertIn("UIT009", codes_by_path["game/ui/Widget.cs"])
            self.assertIn("UIT011", codes_by_path["game/ui/Widget.cs"])
            self.assertEqual(codes_by_path["game/ui/Widget.cs"].count("UIT012"), 2)
            self.assertEqual(codes_by_path["game/assets/fonts/Body.ttf.import"].count("UIT010"), 2)

            # Passing clean theme + font import
            theme.write_text(
                '[gd_resource type="Theme" format=3]\n\n'
                '[sub_resource type="StyleBoxEmpty" id="sb_empty"]\n'
                '[sub_resource type="FontVariation" id="fv_clean"]\n'
                'base_font = ExtResource("1")\n\n'
                '[resource]\n'
                'default_font_size = 16\n'
                'EmptyPanel/base_type = &"PanelContainer"\n'
                'EmptyPanel/styles/panel = SubResource("sb_empty")\n'
                'CardPanel/base_type = &"PanelContainer"\n',
                encoding="utf-8",
            )
            scene.write_text('[gd_scene format=3]\n[node name="Root" type="RichTextLabel"]\ntext = "[font_size=16]Ok[/font_size]"\n', encoding="utf-8")
            cs.write_text('public class Widget { void B(Font f) => DrawString(f, Vector2.Zero, "OK", fontSize: 16); }\n', encoding="utf-8")
            imp.write_text(
                '[params]\nallow_system_fallback=false\nmultichannel_signed_distance_field=false\n',
                encoding="utf-8",
            )
            clean_diags, _ = ui_theme_gate.check_ui_theme_gate(root, cfg)
            self.assertEqual(clean_diags, [])

            # EmptyPanel declared without EmptyPanel/styles/panel still triggers UIT007
            theme.write_text(
                '[gd_resource type="Theme" format=3]\n\n[resource]\n'
                'default_font_size = 16\n'
                'EmptyPanel/base_type = &"PanelContainer"\n'
                'CardPanel/base_type = &"PanelContainer"\n',
                encoding="utf-8",
            )
            missing_style_diags, _ = ui_theme_gate.check_ui_theme_gate(root, cfg)
            self.assertEqual([d.code for d in missing_style_diags], ["UIT007"])


class UiChromeAndLayoutV240Tests(unittest.TestCase):
    def test_uib009_pixel_craft_uib010_border_floor_and_uib011_mipmaps(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            good_png = root / "game/assets/ui/panel_good.png"
            flat_png = root / "game/assets/ui/panel_flat.png"
            asym_png = root / "game/assets/ui/panel_asym.png"
            bleed_png = root / "game/assets/ui/panel_bleed.png"
            _write_nine_slice_png(good_png)
            _write_nine_slice_png(flat_png, border_rgba=(32, 32, 42, 255))
            _write_nine_slice_png(asym_png, right_border_rgba=(60, 60, 70, 255))
            _write_nine_slice_png(bleed_png, bleed_interior_px=True)

            # StyleBoxFlat 1px border in .tres and C#
            (root / "game/ui/style.tres").parent.mkdir(parents=True, exist_ok=True)
            (root / "game/ui/style.tres").write_text(
                '[gd_resource type="StyleBoxFlat" format=3]\n\n[resource]\n'
                'border_width_left = 1\ncontent_margin_left = 4.0\n'
                'border_width_right = 2\ncontent_margin_right = 4.0\n',
                encoding="utf-8",
            )
            (root / "game/ui/ChromeHelper.cs").write_text(
                'public class ChromeHelper {\n'
                '    void Make() {\n'
                '        var s = new StyleBoxFlat { BorderWidthTop = 1 };\n'
                '        s.SetBorderWidthAll(1);\n'
                '        s.SetBorderWidthAll(2);\n'
                '        s.BorderWidthBottom = 0;\n'
                '        s.BorderWidthLeft = 1 << 2;\n'
                '        s.BorderWidthRight = 1_0;\n'
                '    }\n'
                '}\n',
                encoding="utf-8",
            )
            # PNG import files
            (root / "game/assets/ui/panel_good.png.import").write_text(
                '[params]\nmipmaps/generate=false\n',
                encoding="utf-8",
            )
            (root / "game/assets/ui/panel_flat.png.import").write_text(
                '[params]\nmipmaps/generate=true\n',
                encoding="utf-8",
            )

            specs = tuple(
                ui_chrome_gate.NineSliceAssetSpec(
                    rel_path=f"game/assets/ui/{name}",
                    margin_left=6,
                    margin_top=6,
                    margin_right=6,
                    margin_bottom=6,
                    require_transparent_outer_border=True,
                )
                for name in ("panel_good.png", "panel_flat.png", "panel_asym.png", "panel_bleed.png")
            )
            cfg = ui_chrome_gate.UiChromeGateConfig(
                resource_dirs=("game/ui",),
                source_dirs=("game/ui",),
                nine_slice_assets=specs,
                min_edge_visibility_delta=20.0,
                max_symmetry_diff=8.0,
                min_ornament_clearance_px=2,
                min_stylebox_border_width=2.0,
                check_png_import_no_mipmaps=True,
                png_import_dirs=("game/assets/ui",),
            )
            diags, _ = ui_chrome_gate.check_ui_chrome_gate(root, cfg)
            by_file: dict[str, list[tuple[str, str]]] = {}
            for d in diags:
                by_file.setdefault(d.path, []).append((d.code, d.message))

            self.assertNotIn("game/assets/ui/panel_good.png", by_file)
            self.assertTrue(any(c == "UIB009" and "visibility delta" in m for c, m in by_file["game/assets/ui/panel_flat.png"]))
            self.assertTrue(any(c == "UIB009" and "symmetry diff" in m for c, m in by_file["game/assets/ui/panel_asym.png"]))
            self.assertTrue(any(c == "UIB009" and "clearance band" in m for c, m in by_file["game/assets/ui/panel_bleed.png"]))
            self.assertEqual([c for c, _ in by_file["game/ui/style.tres"]], ["UIB010"])
            self.assertEqual([c for c, _ in by_file["game/ui/ChromeHelper.cs"]], ["UIB010", "UIB010"])
            self.assertEqual([c for c, _ in by_file["game/assets/ui/panel_flat.png.import"]], ["UIB011"])
            self.assertNotIn("game/assets/ui/panel_good.png.import", by_file)

            # Negative 9-slice margins must emit UIB001 cleanly without crashing pixel craft checks
            neg_cfg = ui_chrome_gate.UiChromeGateConfig(
                resource_dirs=("game/ui",),
                nine_slice_assets=(
                    ui_chrome_gate.NineSliceAssetSpec(
                        rel_path="game/assets/ui/panel_good.png",
                        margin_left=-10,
                        margin_top=4,
                        margin_right=4,
                        margin_bottom=4,
                    ),
                ),
                min_edge_visibility_delta=20.0,
                max_symmetry_diff=8.0,
                min_ornament_clearance_px=2,
            )
            neg_diags, _ = ui_chrome_gate.check_ui_chrome_gate(root, neg_cfg)
            self.assertEqual([d.code for d in neg_diags], ["UIB001"])

    def test_uil005_scroll_margin_right_and_uil006_raw_create_tween(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            ui_dir = root / "game/ui"
            ui_dir.mkdir(parents=True, exist_ok=True)
            (ui_dir / "BadScrollPanel.cs").write_text(
                'public class BadScrollPanel {\n'
                '    private MarginContainer _fieldInner;\n'
                '    void Build() {\n'
                '        var sc = new ScrollContainer();\n'
                '        var mc = new MarginContainer();\n'
                '        sc.AddChild(mc);\n'
                '        sc.AddChild(this._fieldInner);\n'
                '        mc.AddThemeConstantOverride("margin_right", 8);\n'
                '        mc.AddThemeConstantOverride(\n'
                '            "margin_right",\n'
                '            10\n'
                '        );\n'
                '        this._fieldInner.AddThemeConstantOverride("margin_right", 6);\n'
                '        mc.AddThemeConstantOverride("margin_right", 16);\n'
                '        mc.AddThemeConstantOverride("margin_right", 4); // ui-layout:ignore\n'
                '        var footer = new MarginContainer();\n'
                '        footer.AddThemeConstantOverride("margin_right", 4);\n'
                '        var hint = "CreateTween() in a string literal is fine";\n'
                '        var tw = CreateTween();\n'
                '    }\n'
                '}\n',
                encoding="utf-8",
            )
            (ui_dir / "UiMotionFacade.cs").write_text(
                'public static class UiMotionFacade {\n'
                '    public static Tween Make(Node n) => n.CreateTween();\n'
                '}\n',
                encoding="utf-8",
            )
            (ui_dir / "PlainMargin.cs").write_text(
                'public class PlainMargin {\n'
                '    void Build() {\n'
                '        var mc = new MarginContainer();\n'
                '        mc.AddThemeConstantOverride("margin_right", 4);\n'
                '    }\n'
                '}\n',
                encoding="utf-8",
            )

            cfg = ui_layout_guards.UiLayoutGuardConfig(
                scene_dirs=("game/ui",),
                source_dirs=("game/ui",),
                min_cs_scroll_inner_right_padding=16,
                forbid_raw_create_tween=True,
                tween_facade_files=("game/ui/UiMotionFacade.cs",),
            )
            diags, _ = ui_layout_guards.check_ui_layout_guards(root, cfg)
            pairs = [(d.path, d.code) for d in diags]
            self.assertEqual(pairs.count(("game/ui/BadScrollPanel.cs", "UIL005")), 3)
            self.assertEqual(pairs.count(("game/ui/BadScrollPanel.cs", "UIL006")), 1)
            self.assertNotIn(("game/ui/UiMotionFacade.cs", "UIL006"), pairs)
            self.assertNotIn(("game/ui/PlainMargin.cs", "UIL005"), pairs)


class L10nBannedPatternsAndExportIconsTests(unittest.TestCase):
    def test_l10n204_banned_po_patterns_and_ignore_comments(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            manifest = _write_minimal_po_manifest(
                root,
                en_body=(
                    'msgid "ui.title"\n'
                    'msgstr "Placeholder TODO Title"\n\n'
                    '# l10n-hygiene:ignore\n'
                    '#: game/ui/Title.cs:10\n'
                    'msgid "ui.exempt"\n'
                    'msgstr "Allowed TODO Note"\n'
                ),
                zh_body=(
                    'msgid "ui.title"\n'
                    'msgstr "旧术语标题"\n\n'
                    'msgid "ui.exempt"\n'
                    'msgstr "正常标题"\n'
                ),
            )
            cfg = localization_hygiene.LocalizationHygieneConfig(
                source_dirs=("game",),
                banned_patterns=(
                    localization_hygiene.BannedPatternRule(
                        name="no_todo",
                        pattern=r"\btodo\b",
                        locales=("en",),
                        domains=("ui",),
                        ignore_case=True,
                        message="Remove draft TODO marker",
                    ),
                    localization_hygiene.BannedPatternRule(
                        name="legacy_term",
                        pattern=r"旧术语",
                        locales=("zh_CN",),
                    ),
                ),
            )
            diags, stats = localization_hygiene.check_localization_hygiene(root, manifest, cfg)
            self.assertEqual(stats["bannedPatternViolations"], 2)
            self.assertEqual([(d.file, d.code) for d in diags], [
                ("game/localization/en/ui.po", "L10N204"),
                ("game/localization/zh_CN/ui.po", "L10N204"),
            ])
            self.assertIn("Remove draft TODO marker", diags[0].message)

            # Configured banned_patterns without a manifest must raise instead of silently passing
            with self.assertRaises(localization.LocalizationConfigError):
                localization_hygiene.check_localization_hygiene(root, None, cfg)

    def test_exp004_ico_parser_and_project_godot_brand_icons(self) -> None:
        valid_ico = _build_ico_bytes([(16, 16), (32, 32), (48, 48), (256, 256)])
        self.assertEqual(export_hygiene_gate.parse_ico_resolutions(valid_ico), [(16, 16), (32, 32), (48, 48), (256, 256)])
        self.assertIsNone(export_hygiene_gate.parse_ico_resolutions(b"BAD"))
        self.assertIsNone(export_hygiene_gate.parse_ico_resolutions(valid_ico[:12]))
        # Reject broken 1-byte garbage frame payloads and header-only BMP stubs
        garbage_ico = struct.pack("<HHH", 0, 1, 1) + struct.pack("<BBBBHHII", 16, 16, 0, 0, 1, 32, 1, 22) + b"\x00"
        self.assertIsNone(export_hygiene_gate.parse_ico_resolutions(garbage_ico))
        stub_hdr = struct.pack("<IiiHHIIiiII", 40, 16, 32, 1, 32, 0, 0, 0, 0, 0, 0)
        stub_ico = struct.pack("<HHH", 0, 1, 1) + struct.pack("<BBBBHHII", 16, 16, 0, 0, 1, 32, len(stub_hdr), 22) + stub_hdr
        self.assertIsNone(export_hygiene_gate.parse_ico_resolutions(stub_ico))

        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            game_dir = root / "game"
            game_dir.mkdir(parents=True, exist_ok=True)
            (game_dir / "export_presets.cfg").write_text(
                '[preset.0]\nname="Windows Desktop"\nplatform="Windows Desktop"\n\n'
                '[preset.0.options]\napplication/icon="res://assets/brand/app.ico"\n',
                encoding="utf-8",
            )
            # Case 1: Placeholder icon.svg + incomplete .ico (missing 256)
            (game_dir / "icon.svg").write_text("<svg/>", encoding="utf-8")
            (game_dir / "assets/brand").mkdir(parents=True, exist_ok=True)
            (game_dir / "assets/brand/app.ico").write_bytes(_build_ico_bytes([(16, 16), (32, 32), (48, 48)]))
            (game_dir / "project.godot").write_text(
                '[application]\n'
                'config/icon="res://icon.svg"\n'
                'config/windows_native_icon="res://assets/brand/app.ico"\n',
                encoding="utf-8",
            )
            cfg = export_hygiene_gate.ExportHygieneConfig(
                godot_project_dir="game",
                check_brand_icons=True,
                require_project_godot_icons=True,
            )
            diags, stats = export_hygiene_gate.check_export_hygiene(root, cfg)
            self.assertEqual([d.code for d in diags], ["EXP004", "EXP004"])
            msgs = "\n".join(d.message for d in diags)
            self.assertIn("[256]", msgs)
            self.assertIn("res://icon.svg", msgs)
            self.assertEqual(stats["icoFilesChecked"], 1)

            # Case 2: Valid custom icon + full 4-size .ico passes cleanly
            (game_dir / "assets/brand/icon.png").write_bytes(b"\x89PNG\r\n\x1a\n")
            (game_dir / "assets/brand/app.ico").write_bytes(valid_ico)
            (game_dir / "project.godot").write_text(
                '[application]\n'
                'config/icon="res://assets/brand/icon.png"\n'
                'config/windows_native_icon="res://assets/brand/app.ico"\n',
                encoding="utf-8",
            )
            clean_diags, clean_stats = export_hygiene_gate.check_export_hygiene(root, cfg)
            self.assertEqual(clean_diags, [])
            self.assertEqual(clean_stats["icoFilesChecked"], 1)


class DeclarativeRunSuiteAndTomlIntegrationTests(unittest.TestCase):
    def _write_base_toml(self, root: Path, extra_toml: str) -> Path:
        cfg_path = root / "game_tools.toml"
        cfg_path.write_text(
            '[project]\n'
            'name = "SampleProject"\n'
            'godot_project_dir = "game"\n'
            'tests_csproj = "tests/Sample.Tests.csproj"\n\n'
            + extra_toml,
            encoding="utf-8",
        )
        return cfg_path

    def test_suites_validation_rejects_invalid_combinations(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            self._write_base_toml(root, '[suites.empty]\ndescription = "Missing target"\n')
            with self.assertRaisesRegex(config.ConfigError, "requires at least one of"):
                config.load_config(root)

            self._write_base_toml(
                root,
                '[suites.mixed]\ncategory = "Soak"\ncommand = ["{python}", "-c", "pass"]\n',
            )
            with self.assertRaisesRegex(config.ConfigError, "cannot combine"):
                config.load_config(root)

            self._write_base_toml(
                root,
                '[gates.audio]\nenabled = true\nffmpeg_missing_behavior = "bogus"\n',
            )
            with self.assertRaisesRegex(config.ConfigError, "ffmpeg_missing_behavior"):
                config.load_config(root)

            # Reject path-escaping or absolute expected_files in [suites.<name>]
            self._write_base_toml(
                root,
                '[suites.escape]\ncommand = ["{python}", "-c", "pass"]\nout_dir = "artifacts/run"\nexpected_files = ["../../README.md"]\n',
            )
            with self.assertRaisesRegex(config.ConfigError, "contained relative path"):
                config.load_config(root)

            self._write_base_toml(
                root,
                '[suites.abs]\ncommand = ["{python}", "-c", "pass"]\nout_dir = "artifacts/run"\nexpected_files = ["/tmp/evil.txt"]\n',
            )
            with self.assertRaisesRegex(config.ConfigError, "contained relative path"):
                config.load_config(root)

    def test_cli_run_suite_list_and_custom_command_suite_with_expected_files(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            script = root / "scripts/emit_report.py"
            script.parent.mkdir(parents=True, exist_ok=True)
            script.write_text(
                "import json, os, pathlib, sys\n"
                "out = pathlib.Path(os.environ['REPORT_DIR'])\n"
                "out.mkdir(parents=True, exist_ok=True)\n"
                "(out / 'summary.json').write_text(json.dumps({'seed': os.environ.get('SIM_SEED')}), encoding='utf-8')\n",
                encoding="utf-8",
            )
            self._write_base_toml(
                root,
                '[suites.sim_soak]\n'
                'description = "Headless balance soak"\n'
                'command = ["{python}", "{root}/scripts/emit_report.py"]\n'
                'out_dir = "artifacts/soak"\n'
                'report_dir_env = "REPORT_DIR"\n'
                'expected_files = ["summary.json"]\n'
                '[suites.sim_soak.env]\n'
                'SIM_SEED = "default"\n',
            )

            # 1. --list --json
            buf = io.StringIO()
            with redirect_stdout(buf):
                rc = cli.main(["--root", str(root), "run-suite", "--list", "--json"])
            self.assertEqual(rc, 0)
            listed = json.loads(buf.getvalue())
            self.assertEqual([s["name"] for s in listed["suites"]], ["sim_soak"])

            # 2. Run custom command suite with --env override
            rc = cli.main(["--root", str(root), "run-suite", "sim_soak", "--env", "SIM_SEED=42"])
            self.assertEqual(rc, 0)
            summary = json.loads((root / "artifacts/soak/summary.json").read_text(encoding="utf-8"))
            self.assertEqual(summary, {"seed": "42"})

            # 3. Missing expected_files raises failure exit
            script.write_text("import sys; sys.exit(0)\n", encoding="utf-8")
            err_buf = io.StringIO()
            with redirect_stderr(err_buf):
                rc_fail = cli.main(["--root", str(root), "run-suite", "sim_soak"])
            self.assertNotEqual(rc_fail, 0)
            self.assertIn("summary.json", err_buf.getvalue())

            # 4. expected_files without out_dir (neither TOML nor --out-dir) fails instead of silently skipping
            self._write_base_toml(
                root,
                '[suites.no_out]\n'
                'command = ["{python}", "-c", "pass"]\n'
                'expected_files = ["summary.json"]\n',
            )
            err_buf2 = io.StringIO()
            with redirect_stderr(err_buf2):
                rc_no_out = cli.main(["--root", str(root), "run-suite", "no_out"])
            self.assertNotEqual(rc_no_out, 0)
            self.assertIn("out_dir", err_buf2.getvalue())

    def test_cli_run_suite_symlink_cleanup_preserves_target(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            script = root / "scripts/emit_report.py"
            script.parent.mkdir(parents=True, exist_ok=True)
            script.write_text(
                "import json, os, pathlib\n"
                "out = pathlib.Path(os.environ['REPORT_DIR'])\n"
                "out.mkdir(parents=True, exist_ok=True)\n"
                "(out / 'summary.json').write_text(json.dumps({'fresh': True}), encoding='utf-8')\n",
                encoding="utf-8",
            )
            self._write_base_toml(
                root,
                '[suites.sim_soak]\n'
                'command = ["{python}", "{root}/scripts/emit_report.py"]\n'
                'out_dir = "artifacts/soak"\n'
                'report_dir_env = "REPORT_DIR"\n'
                'expected_files = ["summary.json"]\n',
            )
            soak_out = root / "artifacts/soak"
            soak_out.mkdir(parents=True, exist_ok=True)
            history_file = soak_out / "history.json"
            history_file.write_text('{"keep": true}', encoding="utf-8")
            try:
                (soak_out / "summary.json").symlink_to(history_file)
            except (OSError, NotImplementedError) as exc:
                self.skipTest(f"Symlink creation unavailable on this platform/account: {exc}")

            rc = cli.main(["--root", str(root), "run-suite", "sim_soak"])
            self.assertEqual(rc, 0)
            self.assertTrue(history_file.is_file())
            self.assertEqual(json.loads(history_file.read_text(encoding="utf-8")), {"keep": True})
            self.assertEqual(json.loads((soak_out / "summary.json").read_text(encoding="utf-8")), {"fresh": True})

    def test_cli_run_suite_nunit_category_and_filter_dispatch(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            csproj = root / "tests/Sample.Tests.csproj"
            csproj.parent.mkdir(parents=True, exist_ok=True)
            csproj.write_text("<Project />", encoding="utf-8")
            self._write_base_toml(
                root,
                '[suites.balance]\n'
                'category = "BalanceSoak"\n'
                'configuration = "Release"\n'
                'out_dir = "artifacts/balance"\n'
                'report_dir_env = "BALANCE_OUT"\n'
                'expected_files = ["report.md"]\n\n'
                '[suites.targeted]\n'
                'filter = "FullyQualifiedName~CombatMath"\n'
                'no_build = true\n',
            )

            recorded: list[tuple[list[str], dict[str, str], str]] = []

            def fake_execute(_cfg, cmd, env, label, _timeout, **_kw):
                recorded.append((list(cmd), dict(env), label))
                # Write a valid TRX file where dotnet --results-directory expects it
                res_dir = Path(cmd[cmd.index("--results-directory") + 1])
                (res_dir / "results.trx").write_text(
                    '<TestRun><ResultSummary outcome="Completed"><Counters total="3" executed="3" passed="3" /></ResultSummary></TestRun>',
                    encoding="utf-8",
                )
                if "BALANCE_OUT" in env:
                    (Path(env["BALANCE_OUT"]) / "report.md").write_text("# OK\n", encoding="utf-8")
                return ""

            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {"DOTNET_CLI_HOME": tmp})),
                mock.patch.object(dev_cli, "execute", side_effect=fake_execute),
            ):
                rc1 = cli.main(["--root", str(root), "run-suite", "balance", "--env", "EXTRA_FLAG=1"])
                rc2 = cli.main(["--root", str(root), "run-suite", "targeted"])
                rc3 = cli.main(["--root", str(root), "run-suite", "targeted", "--build"])

            self.assertEqual(rc1, 0)
            self.assertEqual(rc2, 0)
            self.assertEqual(rc3, 0)
            self.assertEqual(len(recorded), 3)
            cmd1, env1, _ = recorded[0]
            self.assertIn("Category=BalanceSoak", cmd1)
            self.assertEqual(env1.get("EXTRA_FLAG"), "1")
            self.assertTrue((root / "artifacts/balance/report.md").is_file())
            cmd2, _, _ = recorded[1]
            self.assertIn("FullyQualifiedName~CombatMath", cmd2)
            self.assertIn("--no-build", cmd2)
            cmd3, _, _ = recorded[2]
            self.assertIn("FullyQualifiedName~CombatMath", cmd3)
            self.assertNotIn("--no-build", cmd3)

    def test_toml_full_v240_gate_config_roundtrip(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write_minimal_po_manifest(
                root,
                en_body='msgid "ui.ok"\nmsgstr "ForbiddenCopy"\n',
                zh_body='msgid "ui.ok"\nmsgstr "确认"\n',
            )
            self._write_base_toml(
                root,
                '[gates.l10n_hygiene]\n'
                'enabled = true\n'
                'manifest = "scripts/localization/domains.json"\n'
                '[gates.l10n_hygiene.banned_patterns]\n'
                'bad_copy = "ForbiddenCopy"\n\n'
                '[gates.ui_theme]\n'
                'enabled = true\n'
                'tokens_files = ["game/ui/Tokens.cs"]\n'
                'color_allowlist_prefixes = ["game/vfx/"]\n'
                'color_denylist = ["game/vfx/Hud.cs"]\n'
                'require_empty_panel_variation = true\n'
                'required_variations = ["CardPanel"]\n'
                'forbid_system_font = true\n'
                'forbid_nested_font_variation = true\n'
                'check_cjk_ttf_import_determinism = true\n'
                'min_bbcode_font_size_px = 14\n'
                'min_canvas_draw_string_font_size_px = 14\n\n'
                '[gates.ui_chrome]\n'
                'enabled = true\n'
                'min_edge_visibility_delta = 18.0\n'
                'max_symmetry_diff = 10.0\n'
                'min_ornament_clearance_px = 2\n'
                'min_stylebox_border_width = 2.0\n'
                'check_png_import_no_mipmaps = true\n\n'
                '[gates.ui_layout]\n'
                'enabled = true\n'
                'min_cs_scroll_inner_right_padding = 16\n'
                'forbid_raw_create_tween = true\n'
                'tween_facade_files = ["game/ui/Motion.cs"]\n\n'
                '[gates.audio]\n'
                'enabled = true\n'
                'check_spectral_quality = true\n'
                'min_spectral_centroid_hz = 200.0\n'
                'max_spectral_centroid_hz = 6000.0\n'
                'max_narrowband_ratio = 0.6\n'
                'max_tail_click_delta = 0.05\n'
                'max_loop_seam_rms_diff = 0.08\n'
                'loop_path_patterns = ["*loop*.wav"]\n'
                'check_ffmpeg_lufs = false\n'
                'ffmpeg_missing_behavior = "skip"\n\n'
                '[gates.export_hygiene]\n'
                'enabled = true\n'
                'check_brand_icons = true\n'
                'required_ico_sizes = [16, 32, 48, 256]\n'
                'require_project_godot_icons = true\n'
                'forbid_default_icon_svg = true\n',
            )
            loaded = config.load_config(root)
            self.assertEqual(len(loaded.gates.l10n_hygiene.banned_patterns), 1)
            self.assertEqual(loaded.gates.l10n_hygiene.banned_patterns[0].name, "bad_copy")
            self.assertEqual(loaded.gates.ui_theme.min_bbcode_font_size_px, 14)
            self.assertEqual(loaded.gates.ui_chrome.min_stylebox_border_width, 2.0)
            self.assertEqual(loaded.gates.ui_layout.min_cs_scroll_inner_right_padding, 16)
            self.assertTrue(loaded.gates.audio.check_spectral_quality)
            self.assertEqual(loaded.gates.export_hygiene.required_ico_sizes, (16, 32, 48, 256))

            # Run CLI check-l10n-hygiene --json end-to-end against TOML dict-form banned_patterns
            out = io.StringIO()
            with redirect_stdout(out):
                rc = cli.main(["--root", str(root), "check-l10n-hygiene", "--json"])
            self.assertEqual(rc, 1)
            payload = json.loads(out.getvalue())
            self.assertEqual([d["code"] for d in payload["diagnostics"]], ["L10N204"])

            # Verify array-of-tables [[gates.l10n_hygiene.banned_patterns]] TOML form too
            self._write_base_toml(
                root,
                '[gates.l10n_hygiene]\n'
                'enabled = true\n'
                'manifest = "scripts/localization/domains.json"\n'
                '[[gates.l10n_hygiene.banned_patterns]]\n'
                'name = "no_forbidden"\n'
                'pattern = "forbiddencopy"\n'
                'locales = ["en"]\n'
                'domains = ["ui"]\n'
                'ignore_case = true\n'
                'message = "Use final copy"\n',
            )
            loaded_arr = config.load_config(root)
            self.assertEqual(len(loaded_arr.gates.l10n_hygiene.banned_patterns), 1)
            rule = loaded_arr.gates.l10n_hygiene.banned_patterns[0]
            self.assertEqual(rule.name, "no_forbidden")
            self.assertEqual(rule.locales, ("en",))
            self.assertEqual(rule.domains, ("ui",))
            self.assertTrue(rule.ignore_case)
            out2 = io.StringIO()
            with redirect_stdout(out2):
                rc2 = cli.main(["--root", str(root), "check-l10n-hygiene", "--json"])
            self.assertEqual(rc2, 1)
            payload2 = json.loads(out2.getvalue())
            self.assertEqual([d["code"] for d in payload2["diagnostics"]], ["L10N204"])
            self.assertIn("Use final copy", payload2["diagnostics"][0]["message"])

            # Preserve significant leading/trailing whitespace in env values and banned_patterns regexes
            self._write_base_toml(
                root,
                '[gates.l10n_hygiene]\n'
                'enabled = true\n'
                'manifest = "scripts/localization/domains.json"\n'
                '[gates.l10n_hygiene.banned_patterns]\n'
                'trailing_space = " $"\n\n'
                '[suites.ws_env]\n'
                'command = ["{python}", "-c", "pass"]\n'
                '[suites.ws_env.env]\n'
                'PADDED = " world "\n',
            )
            ws_cfg = config.load_config(root)
            self.assertEqual(ws_cfg.gates.l10n_hygiene.banned_patterns[0].pattern, " $")
            self.assertEqual(ws_cfg.suites["ws_env"].env["PADDED"], " world ")


if __name__ == "__main__":
    unittest.main()
