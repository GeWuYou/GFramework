# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Regression tests for gframework-game-tools 2.2.1 P0 fixes across audio/chrome gates, edition strip, export, and AI discovery."""
from __future__ import annotations

from contextlib import redirect_stderr, redirect_stdout
import io
import json
import math
import os
from pathlib import Path
import re
import struct
import tempfile
import unittest
import wave

from gframework_game_tools import (
    __version__,
    ai_discovery,
    ai_sync,
    audio_gate,
    bake_ui_chrome,
    cli,
    config,
    dev_cli,
    edition_strip,
    export,
    gate_cli,
    toolchain,
    ui_chrome_gate,
)


def _write_wav_raw(path: Path, fmt_chunk: bytes, data_chunk: bytes) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    body = bytearray()
    body.extend(b"WAVE")
    body.extend(b"fmt ")
    body.extend(struct.pack("<I", len(fmt_chunk)))
    body.extend(fmt_chunk)
    if len(fmt_chunk) & 1:
        body.append(0)
    body.extend(b"data")
    body.extend(struct.pack("<I", len(data_chunk)))
    body.extend(data_chunk)
    if len(data_chunk) & 1:
        body.append(0)
    riff = b"RIFF" + struct.pack("<I", len(body)) + bytes(body)
    path.write_bytes(riff)


def _write_pcm16_peak(path: Path, peak_int16: int, *, sample_rate: int = 44100, duration_s: float = 0.1) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    frame_count = max(1, int(sample_rate * duration_s))
    buf = bytearray()
    for i in range(frame_count):
        val = int(round(peak_int16 * math.sin(2.0 * math.pi * 440.0 * (i / sample_rate))))
        buf.extend(struct.pack("<h", val))
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sample_rate)
        wf.writeframes(bytes(buf))


class AudioGateV221Tests(unittest.TestCase):
    def test_res_paths_resolve_against_godot_project_dir(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            wav_path = root / "client/assets/audio/click.wav"
            _write_pcm16_peak(wav_path, 16000)
            manifest = root / "client/assets/audio/cues.json"
            manifest.write_text(
                json.dumps({"cues": [{"id": "ui.click", "path": "res://assets/audio/click.wav"}]}),
                encoding="utf-8",
            )
            cfg = audio_gate.AudioGateConfig(
                audio_dirs=("client/assets/audio",),
                godot_project_dir="client",
                manifest_path="client/assets/audio/cues.json",
                flag_orphan_files=True,
            )
            diags, stats = audio_gate.check_audio_gate(root, cfg)
            self.assertEqual(diags, [])
            self.assertEqual(stats["wavFilesAnalyzed"], 1)
            self.assertEqual(stats["manifestCuesChecked"], 1)

    def test_res_paths_never_fall_back_to_repo_root_outside_godot_project_dir(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            # File exists at repo root but NOT under game/ (godot_project_dir).
            _write_pcm16_peak(root / "root_only.wav", 16000)
            _write_pcm16_peak(root / "game/assets/audio/click.wav", 16000)
            manifest = root / "game/assets/audio/cues.json"
            manifest.write_text(
                json.dumps({
                    "cues": [
                        {"id": "ui.root_leak", "path": "res://root_only.wav"},
                        {"id": "ui.double_prefixed", "path": "res://game/assets/audio/click.wav"},
                    ]
                }),
                encoding="utf-8",
            )
            cfg = audio_gate.AudioGateConfig(
                audio_dirs=("game/assets/audio",),
                manifest_path="game/assets/audio/cues.json",
            )
            diags, _ = audio_gate.check_audio_gate(root, cfg)
            missing_msgs = [d.message for d in diags if d.code == "AUD006"]
            self.assertTrue(any("game/root_only.wav" in m for m in missing_msgs), diags)
            self.assertTrue(any("game/game/assets/audio/click.wav" in m for m in missing_msgs), diags)

    def test_audio_and_ui_chrome_config_preserve_positional_field_order(self) -> None:
        aud = audio_gate.AudioGateConfig(("game/assets/audio",), "game/assets/audio/cues.json")
        self.assertEqual(aud.audio_dirs, ("game/assets/audio",))
        self.assertEqual(aud.manifest_path, "game/assets/audio/cues.json")
        self.assertEqual(aud.godot_project_dir, "game")

        chrome = config.UiChromeConfig(
            True,
            ("game",),
            "chrome.json",
            ("req.png",),
            8,
            "spec.json",
            "out",
            "manifest.json",
        )
        self.assertTrue(chrome.enabled)
        self.assertEqual(chrome.resource_dirs, ("game",))
        self.assertEqual(chrome.config_path, "chrome.json")
        self.assertEqual(chrome.required_assets, ("req.png",))
        self.assertEqual(chrome.alpha_bleed_threshold, 8)
        self.assertEqual(chrome.spec_path, "spec.json")
        self.assertEqual(chrome.out_dir, "out")
        self.assertEqual(chrome.manifest_path, "manifest.json")
        self.assertEqual(chrome.nine_slice_assets, ())

    def test_valid_zero_dbfs_pcm16_32767_passes_peak_check(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            wav_path = root / "game/assets/audio/normalized.wav"
            _write_pcm16_peak(wav_path, 32767)
            diags, stats = audio_gate.check_audio_gate(root)
            self.assertEqual(diags, [])
            self.assertEqual(stats["wavFilesAnalyzed"], 1)

    def test_supports_32bit_ieee_float_and_wave_format_extensible(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            sample_rate = 48000
            frames = int(sample_rate * 0.1)

            # 1. 32-bit IEEE float WAV (format tag 0x0003)
            float_samples = b"".join(
                struct.pack("<f", 0.5 * math.sin(2.0 * math.pi * 440.0 * (i / sample_rate)))
                for i in range(frames)
            )
            fmt_float = struct.pack("<HHIIHH", 0x0003, 1, sample_rate, sample_rate * 4, 4, 32)
            _write_wav_raw(root / "game/assets/audio/float32.wav", fmt_float, float_samples)

            # 2. WAVE_FORMAT_EXTENSIBLE (0xFFFE) wrapping 16-bit PCM
            pcm_samples = b"".join(
                struct.pack("<h", int(round(12000 * math.sin(2.0 * math.pi * 440.0 * (i / sample_rate)))))
                for i in range(frames)
            )
            subformat_pcm = b"\x01\x00\x00\x00\x00\x00\x10\x00\x80\x00\x00\xaa\x00\x38\x9b\x71"
            fmt_ext_pcm = struct.pack("<HHIIHHHHI", 0xFFFE, 1, sample_rate, sample_rate * 2, 2, 16, 22, 16, 0x4) + subformat_pcm
            _write_wav_raw(root / "game/assets/audio/ext_pcm16.wav", fmt_ext_pcm, pcm_samples)

            # 3. WAVE_FORMAT_EXTENSIBLE (0xFFFE) wrapping 32-bit IEEE float
            subformat_float = b"\x03\x00\x00\x00\x00\x00\x10\x00\x80\x00\x00\xaa\x00\x38\x9b\x71"
            fmt_ext_float = struct.pack("<HHIIHHHHI", 0xFFFE, 1, sample_rate, sample_rate * 4, 4, 32, 22, 32, 0x4) + subformat_float
            _write_wav_raw(root / "game/assets/audio/ext_float32.wav", fmt_ext_float, float_samples)

            diags, stats = audio_gate.check_audio_gate(root)
            self.assertEqual(diags, [])
            self.assertEqual(stats["wavFilesAnalyzed"], 3)


class UiChromeV221Tests(unittest.TestCase):
    def test_baked_manifest_directly_loads_in_ui_chrome_gate_and_legacy_assets_file_compat(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            out_dir = root / "game/assets/ui"
            manifest = out_dir / "chrome_manifest.json"
            spec = bake_ui_chrome.NineSliceBakeSpec(name="panel", width=48, height=48, supersample=2)
            bake_ui_chrome.bake_chrome_batch([spec], out_dir, manifest_path=manifest, root=root)

            written = json.loads(manifest.read_text(encoding="utf-8"))
            self.assertIn("nine_slice_assets", written)
            self.assertEqual(written["nine_slice_assets"][0]["rel_path"], "game/assets/ui/panel.png")

            buf = io.StringIO()
            with redirect_stdout(buf):
                rc = ui_chrome_gate.cli_main(["--root", str(root), "--config", str(manifest), "--json"])
            self.assertEqual(rc, 0, buf.getvalue())
            payload = json.loads(buf.getvalue())
            self.assertEqual(payload["verdict"], "pass")
            self.assertEqual(payload["stats"]["nineSliceAssetsChecked"], 1)

            # Legacy manifest using "assets" + "file" still loads cleanly.
            legacy = out_dir / "legacy_manifest.json"
            legacy.write_text(
                json.dumps({
                    "schemaVersion": 1,
                    "assets": [{
                        "file": "panel.png",
                        "margin_left": 10,
                        "margin_top": 10,
                        "margin_right": 10,
                        "margin_bottom": 10,
                        "require_transparent_outer_border": True,
                    }],
                }),
                encoding="utf-8",
            )
            buf2 = io.StringIO()
            with redirect_stdout(buf2):
                rc2 = ui_chrome_gate.cli_main(["--root", str(root), "--config", str(legacy), "--json"])
            self.assertEqual(rc2, 0, buf2.getvalue())
            self.assertEqual(json.loads(buf2.getvalue())["stats"]["nineSliceAssetsChecked"], 1)

    def test_toml_nine_slice_assets_and_fields_are_preserved_when_config_path_is_set(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            out_dir = root / "game/assets/ui"
            manifest = out_dir / "chrome_manifest.json"
            bake_ui_chrome.bake_chrome_batch(
                [
                    bake_ui_chrome.NineSliceBakeSpec(name="panel_a", width=48, height=48, supersample=2),
                    bake_ui_chrome.NineSliceBakeSpec(name="panel_b", width=48, height=48, supersample=2),
                ],
                out_dir,
                manifest_path=manifest,
                root=root,
            )

            # Only panel_a in JSON manifest; panel_b + missing required_asset in TOML.
            manifest_data = json.loads(manifest.read_text(encoding="utf-8"))
            manifest_data["nine_slice_assets"] = [manifest_data["nine_slice_assets"][0]]
            manifest.write_text(json.dumps(manifest_data), encoding="utf-8")

            toml_path = root / "game_tools.toml"
            toml_path.write_text(
                '[project]\nname = "Sample"\n\n'
                '[gates.ui_chrome]\n'
                'enabled = true\n'
                'config_path = "game/assets/ui/chrome_manifest.json"\n'
                'required_assets = ["game/assets/ui/missing_required.png"]\n'
                'resource_dirs = ["game"]\n\n'
                '[[gates.ui_chrome.nine_slice_assets]]\n'
                'rel_path = "game/assets/ui/panel_b.png"\n'
                'margin_left = 10\n'
                'margin_top = 10\n'
                'margin_right = 10\n'
                'margin_bottom = 10\n'
                'require_transparent_outer_border = true\n',
                encoding="utf-8",
            )
            loaded = config.load_config(toml_path)
            self.assertEqual(len(loaded.gates.ui_chrome.nine_slice_assets), 1)

            out = io.StringIO()
            with redirect_stdout(out):
                rc = gate_cli.run_check_ui_chrome(loaded, as_json=True)
            self.assertEqual(rc, 1)
            payload = json.loads(out.getvalue())
            # Both JSON panel_a AND TOML panel_b were checked, AND TOML required_assets was not dropped!
            self.assertEqual(payload["stats"]["nineSliceAssetsChecked"], 2)
            self.assertTrue(
                any(d["code"] == "UIB005" and "missing_required.png" in d["path"] for d in payload["diagnostics"]),
                payload,
            )


class EditionStripV221Tests(unittest.TestCase):
    def test_load_config_rejects_unknown_root_and_rule_keys(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cases = [
                ({"json_rule": []}, "json_rule"),
                ({"json_rules": [{"rel_path": "a.json", "denied_key": ["secret"]}]}, "denied_key"),
                ({"po_rules": [{"rel_path": "a.po", "allowed_prefix": ["ui."]}]}, "allowed_prefix"),
                ({"pck_rules": [{"rel_path": "a.pck", "deny_patterns": ["dlc/*"]}]}, "deny_patterns"),
            ]
            for idx, (payload, bad_key) in enumerate(cases):
                cfg_path = root / f"policy_{idx}.json"
                cfg_path.write_text(json.dumps(payload), encoding="utf-8")
                with self.assertRaisesRegex(ValueError, bad_key):
                    edition_strip._load_config(cfg_path)


class ExportV221Tests(unittest.TestCase):
    def test_empty_export_smoke_marker_fails_explicitly(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            exe = root / ("game.exe" if os.name == "nt" else "game.x86_64")
            exe.write_bytes(b"bin")
            exe.with_suffix(".pck").write_bytes(b"pck")

            called = False

            def should_not_run(*_args, **_kwargs) -> str:
                nonlocal called
                called = True
                return "\n\n"

            for bad_marker in ("", "   "):
                with self.assertRaisesRegex(toolchain.ToolError, "non-empty marker"):
                    export.run_export_smoke_impl(
                        root,
                        exe,
                        30,
                        execute_fn=should_not_run,
                        error_line_re=re.compile("ERROR:"),
                        marker=bad_marker,
                    )
            self.assertFalse(called)

            cfg = config.parse_config_dict(
                {"project": {"name": "Sample", "smoke_marker": "", "export_smoke_marker": ""}},
                root=root,
            )
            with self.assertRaisesRegex(toolchain.ToolError, "non-empty marker"):
                dev_cli.run_export_smoke(cfg, exe, 30)

    def test_stamped_preset_restores_exact_bytes_and_leaves_no_temp_files(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            work = Path(tmp)
            presets = work / "export_presets.cfg"
            original = b'[preset.0]\nname="Windows Desktop"\n[preset.0.options]\n'
            presets.write_bytes(original)
            orig_mtime = presets.stat().st_mtime_ns

            with self.assertRaisesRegex(RuntimeError, "boom"):
                with export.temporary_export_preset_version(presets, "Windows Desktop", "1.2.3.4"):
                    self.assertIn("1.2.3.4", presets.read_text(encoding="utf-8"))
                    raise RuntimeError("boom")

            self.assertEqual(presets.read_bytes(), original)
            self.assertEqual(presets.stat().st_mtime_ns, orig_mtime)
            leftovers = [p.name for p in work.iterdir() if p.name.endswith(".tmp")]
            self.assertEqual(leftovers, [])

    @unittest.skipIf(os.name == "nt", "POSIX symlink test")
    def test_stamped_preset_preserves_symlink_target(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            work = Path(tmp)
            real_presets = work / "real_export_presets.cfg"
            original = b'[preset.0]\nname="Windows Desktop"\n[preset.0.options]\n'
            real_presets.write_bytes(original)
            link_presets = work / "export_presets.cfg"
            link_presets.symlink_to(real_presets)

            with export.temporary_export_preset_version(link_presets, "Windows Desktop", "2.3.4.5"):
                self.assertTrue(link_presets.is_symlink())
                self.assertEqual(link_presets.resolve(), real_presets.resolve())
                self.assertIn("2.3.4.5", real_presets.read_text(encoding="utf-8"))

            self.assertTrue(link_presets.is_symlink())
            self.assertEqual(link_presets.resolve(), real_presets.resolve())
            self.assertEqual(real_presets.read_bytes(), original)


class AiDiscoveryAndSyncV221Tests(unittest.TestCase):
    def test_tfm_sorting_prefers_numeric_version_net11_over_net9(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            pkg_dir = Path(tmp) / "pkg"
            for tfm in ("netstandard2.0", "net8.0", "net9.0", "net10.0", "net11.0"):
                (pkg_dir / "lib" / tfm).mkdir(parents=True)
            selected = ai_discovery._select_package_lib_dir(pkg_dir)
            self.assertIsNotNone(selected)
            self.assertEqual(selected.name, "net11.0")  # type: ignore[union-attr]

            # Without net10/net11, net9.0 beats netstandard2.1
            pkg_dir2 = Path(tmp) / "pkg2"
            for tfm in ("netstandard2.1", "net9.0", "net8.0"):
                (pkg_dir2 / "lib" / tfm).mkdir(parents=True)
            selected2 = ai_discovery._select_package_lib_dir(pkg_dir2)
            self.assertEqual(selected2.name, "net9.0")  # type: ignore[union-attr]

    def test_installed_optional_package_stays_in_main_table_not_when_not_to_use(self) -> None:
        vfx_pkg = ai_discovery.ResolvedPackage(
            package_id="GeWuYou.GFramework.Godot.Vfx",
            version="5.2.1",
            projects=("MyGame",),
            package_dir=None,
            sources=("obj/project.assets.json",),
        )
        graph = ai_discovery.PackageGraph(
            root=Path("/tmp/fake"),
            nuget_packages_dir=Path("/tmp/nuget"),
            packages={"gewuyou.gframework.godot.vfx": vfx_pkg},
            package_instances=(vfx_pkg,),
            version_conflicts={},
            discovered_files=(),
            primary_version="5.2.1",
            capability_map_path=None,
            skills_source_dir=None,
        )
        caps = [
            ai_discovery.CapabilityEntry(
                id="godot-vfx",
                domain="Godot VFX",
                intent="Pooled VFX budgets and hitstop",
                package_id="GeWuYou.GFramework.Godot.Vfx",
                entry_types=("GFramework.Godot.Vfx.Choreography.CombatFeelCoordinator",),
                headless_escape_hatch="",
                never_hand_roll=("Unbounded particle bursts",),
                optional=True,
                when_not_to_use="Skip for UI-only tools.",
            ),
            ai_discovery.CapabilityEntry(
                id="ecs-arch",
                domain="ECS",
                intent="Arch ECS runtime",
                package_id="GeWuYou.GFramework.Ecs.Arch",
                entry_types=("GFramework.Ecs.Arch.ArchRuntime",),
                headless_escape_hatch="",
                never_hand_roll=("Custom ECS loops",),
                optional=True,
                when_not_to_use="Skip when entity counts are small.",
            ),
        ]

        block = ai_sync.render_ai_index_block(graph, caps, [])
        self.assertIn("CombatFeelCoordinator", block)
        self.assertIn("GFramework.Godot.Vfx", block)
        self.assertIn("### Optional / When NOT to Use", block)
        when_not_section = block.split("### Optional / When NOT to Use", 1)[1]
        self.assertNotIn("GeWuYou.GFramework.Godot.Vfx", when_not_section)
        self.assertIn("GeWuYou.GFramework.Ecs.Arch", when_not_section)

    def test_package_version_is_2_2_1(self) -> None:
        self.assertEqual(__version__, "2.2.1")


if __name__ == "__main__":
    unittest.main()
