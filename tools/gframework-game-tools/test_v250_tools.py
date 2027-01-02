# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for gframework-game-tools v2.5.0 audio onset/variant consistency, net-smoke --steam-mock, run --coop, and windows_pe_icon."""
from __future__ import annotations

from contextlib import redirect_stderr, redirect_stdout
import io
import json
import math
import os
from pathlib import Path
import random
import struct
import sys
import tempfile
import threading
import time
import unittest
from unittest import mock
import wave

TOOLS_DIR = Path(__file__).resolve().parent
if str(TOOLS_DIR) not in sys.path:
    sys.path.insert(0, str(TOOLS_DIR))

from gframework_game_tools import (
    __version__,
    audio_analysis,
    audio_gate,
    cli,
    config,
    config_models,
    dev_cli,
    png_io,
    runtime,
    test_runners,
    windows_pe_icon,
)
from gframework_game_tools.toolchain import ToolError


def _run_cli(argv: list[str]) -> tuple[int, str, str]:
    stdout_buf = io.StringIO()
    stderr_buf = io.StringIO()
    with redirect_stdout(stdout_buf), redirect_stderr(stderr_buf):
        rc = cli.main(argv)
    return rc, stdout_buf.getvalue(), stderr_buf.getvalue()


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


def _make_onset_wav(
    path: Path,
    *,
    leading_silence_ms: float,
    freq_hz: float = 880.0,
    amp: float = 0.4,
    sample_rate: int = 22050,
    tone_ms: float = 120.0,
) -> None:
    silence_n = int(round(sample_rate * (leading_silence_ms / 1000.0)))
    tone_n = int(round(sample_rate * (tone_ms / 1000.0)))
    samples = [0.0] * silence_n
    for i in range(tone_n):
        # Start on cosine so the very first tone sample reaches peak amplitude immediately.
        samples.append(amp * math.cos(2.0 * math.pi * freq_hz * (i / sample_rate)))
    _write_wav_samples(path, samples, sample_rate=sample_rate)


def _make_filtered_noise_wav(
    path: Path,
    *,
    alpha: float = 0.5,
    amp: float = 0.4,
    seed: int = 1,
    sample_rate: int = 22050,
    duration_s: float = 0.2,
) -> None:
    rng = random.Random(seed)
    n = int(sample_rate * duration_s)
    prev = 0.0
    raw: list[float] = []
    for _ in range(n):
        prev = alpha * prev + (1.0 - alpha) * rng.uniform(-1.0, 1.0)
        raw.append(prev)
    peak = max(abs(x) for x in raw) or 1.0
    scaled = [(x / peak) * amp for x in raw]
    _write_wav_samples(path, scaled, sample_rate=sample_rate)


def _make_minimal_pe_exe(path: Path, *, machine: int = 0x8664, opt_magic: int = 0x20B) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    pe_offset = 0x80
    blob = bytearray(pe_offset + 64)
    blob[0:2] = b"MZ"
    struct.pack_into("<I", blob, 0x3C, pe_offset)
    blob[pe_offset : pe_offset + 4] = b"PE\x00\x00"
    struct.pack_into("<H", blob, pe_offset + 4, machine)
    struct.pack_into("<H", blob, pe_offset + 20, 24)  # SizeOfOptionalHeader
    struct.pack_into("<H", blob, pe_offset + 24, opt_magic)
    path.write_bytes(bytes(blob))


def _build_valid_ico(path: Path, sizes: list[tuple[int, int]] | None = None) -> None:
    target_sizes = sizes if sizes is not None else [(16, 16), (32, 32), (48, 48), (256, 256)]
    count = len(target_sizes)
    header = struct.pack("<HHH", 0, 1, count)
    dir_size = 6 + count * 16
    entries = bytearray()
    payloads = bytearray()
    cur_offset = dir_size
    for w, h in target_sizes:
        if w >= 256 or h >= 256:
            payload = png_io.write_png(None, png_io.PngImage(width=w, height=h, pixels=bytes(w * h * 4)))
        else:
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
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(header + bytes(entries) + bytes(payloads))


def _make_minimal_config(root: Path, extra_toml: str = "") -> config_models.GameToolsConfig:
    toml_text = '[project]\nname = "SampleGame"\n' + extra_toml
    cfg_path = root / "game_tools.toml"
    cfg_path.write_text(toml_text, encoding="utf-8")
    return config.load_config(cfg_path)


class VersionAndCompatibilityV250Tests(unittest.TestCase):
    def test_version_is_2_5_0_and_cli_reports_it(self) -> None:
        self.assertEqual(__version__, "2.5.0")
        rc, out, err = _run_cli(["version", "--json"])
        self.assertEqual(rc, 0, err)
        payload = json.loads(out)
        self.assertEqual(payload["version"], "2.5.0")

    def test_positional_dataclass_compatibility_preserved(self) -> None:
        ag = audio_gate.AudioGateConfig(("game/assets/audio",), "game/assets/audio/cues.json")
        self.assertIsNone(ag.max_onset_ms)
        self.assertFalse(ag.check_variant_consistency)
        ec = config_models.ExportConfig({"win-x64": "Windows Desktop"}, "artifacts/exports")
        self.assertIsNone(ec.windows_pe_icon)
        self.assertEqual(ec.windows_pe_icon_on_missing, "warn")


class AudioOnsetAndVariantConsistencyTests(unittest.TestCase):
    def test_compute_onset_ms_relative_and_dbfs(self) -> None:
        sr = 20000
        # 50ms silence (1000 samples) + 0.5 peak burst
        mono = [0.0] * 1000 + [0.5] * 500
        self.assertAlmostEqual(audio_analysis.compute_onset_ms(mono, sr), 50.0, delta=0.2)
        # Absolute -20 dBFS = 0.1 threshold -> same onset
        self.assertAlmostEqual(
            audio_analysis.compute_onset_ms(mono, sr, threshold_dbfs=-20.0), 50.0, delta=0.2
        )
        # Immediate transient -> 0ms
        self.assertAlmostEqual(audio_analysis.compute_onset_ms([0.4, 0.3, 0.1], sr), 0.0, delta=0.05)

    def test_aud010_onset_latency_pass_fail_and_skip_patterns(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _make_onset_wav(root / "game/assets/audio/sfx/click.wav", leading_silence_ms=2.0)
            _make_onset_wav(root / "game/assets/audio/sfx/sluggish_hit.wav", leading_silence_ms=65.0)
            _make_onset_wav(root / "game/assets/audio/ambient/forest_wind.wav", leading_silence_ms=80.0)

            # Default config (max_onset_ms=None) must emit zero AUD010 diagnostics
            diags_off, _ = audio_gate.check_audio_gate(root, audio_gate.AudioGateConfig())
            self.assertEqual([d for d in diags_off if d.code == "AUD010"], [])

            cfg = audio_gate.AudioGateConfig(
                audio_dirs=("game/assets/audio",),
                max_onset_ms=25.0,
                onset_skip_patterns=("*ambient*",),
            )
            diags, _ = audio_gate.check_audio_gate(root, cfg)
            aud010 = [d for d in diags if d.code == "AUD010"]
            self.assertEqual(len(aud010), 1)
            self.assertEqual(aud010[0].path, "game/assets/audio/sfx/sluggish_hit.wav")
            self.assertIn("65.", aud010[0].message)

    def test_aud011_variant_spectral_and_loudness_consistency_stem_groups(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            # Group 1: consistent 3-variant broadband hits -> must pass
            for idx in (1, 2, 3):
                _make_filtered_noise_wav(
                    root / f"game/assets/audio/sfx/hit_0{idx}.wav",
                    alpha=0.5,
                    amp=0.4,
                    seed=10 + idx,
                )
            # Group 2: 3-variant footsteps where _03 has an extreme spectral outlier (bright high-freq sine)
            _make_filtered_noise_wav(root / "game/assets/audio/sfx/step_01.wav", alpha=0.85, amp=0.35, seed=21)
            _make_filtered_noise_wav(root / "game/assets/audio/sfx/step_02.wav", alpha=0.85, amp=0.35, seed=22)
            _make_onset_wav(root / "game/assets/audio/sfx/step_03.wav", leading_silence_ms=0.0, freq_hz=7200.0, amp=0.35)
            # Group 3: 3-variant clicks where _03 is ~12 dB quieter (RMS loudness outlier)
            _make_filtered_noise_wav(root / "game/assets/audio/sfx/click_01.wav", alpha=0.5, amp=0.5, seed=31)
            _make_filtered_noise_wav(root / "game/assets/audio/sfx/click_02.wav", alpha=0.5, amp=0.5, seed=32)
            _make_filtered_noise_wav(root / "game/assets/audio/sfx/click_03.wav", alpha=0.5, amp=0.10, seed=33)

            cfg = audio_gate.AudioGateConfig(
                audio_dirs=("game/assets/audio",),
                check_variant_consistency=True,
                max_variant_centroid_ratio=2.0,
                max_variant_band_l1=0.6,
                max_variant_rms_spread_db=6.0,
            )
            diags, stats = audio_gate.check_audio_gate(root, cfg)
            self.assertEqual(stats["variantGroupsChecked"], 3)
            aud011 = [d for d in diags if d.code == "AUD011"]
            flagged_paths = {d.path for d in aud011}
            self.assertNotIn("game/assets/audio/sfx/hit_01.wav", flagged_paths)
            self.assertNotIn("game/assets/audio/sfx/hit_02.wav", flagged_paths)
            self.assertNotIn("game/assets/audio/sfx/hit_03.wav", flagged_paths)
            self.assertIn("game/assets/audio/sfx/step_03.wav", flagged_paths)
            self.assertIn("game/assets/audio/sfx/click_03.wav", flagged_paths)
            self.assertTrue(any("RMS loudness" in d.message for d in aud011 if d.path.endswith("click_03.wav")))
            self.assertTrue(any("spectral centroid" in d.message for d in aud011 if d.path.endswith("step_03.wav")))

    def test_aud011_manifest_variant_group_two_file_pair_mismatch(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            # Non-numeric filenames grouped explicitly via manifest cue variants
            _make_onset_wav(root / "game/assets/audio/sfx/impact_alpha.wav", leading_silence_ms=0.0, freq_hz=250.0, amp=0.4)
            _make_onset_wav(root / "game/assets/audio/sfx/impact_beta.wav", leading_silence_ms=0.0, freq_hz=5500.0, amp=0.4)
            manifest = root / "game/assets/audio/cues.json"
            manifest.write_text(
                json.dumps({
                    "cues": [{
                        "cueId": "sfx.impact",
                        "variants": [
                            "res://assets/audio/sfx/impact_alpha.wav",
                            "res://assets/audio/sfx/impact_beta.wav",
                        ],
                    }]
                }),
                encoding="utf-8",
            )
            cfg = audio_gate.AudioGateConfig(
                audio_dirs=("game/assets/audio",),
                manifest_path="game/assets/audio/cues.json",
                check_variant_consistency=True,
                max_variant_centroid_ratio=2.0,
                max_variant_band_l1=0.6,
            )
            diags, stats = audio_gate.check_audio_gate(root, cfg)
            self.assertEqual(stats["variantGroupsChecked"], 1)
            aud011 = [d for d in diags if d.code == "AUD011"]
            self.assertGreaterEqual(len(aud011), 1)
            self.assertTrue(all("manifest:cues.sfx.impact" in d.message for d in aud011))

    def test_toml_and_gft_check_audio_wire_onset_and_variant_consistency(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _make_onset_wav(root / "game/assets/audio/sfx/boom_01.wav", leading_silence_ms=55.0, freq_hz=300.0, amp=0.4)
            _make_onset_wav(root / "game/assets/audio/sfx/boom_02.wav", leading_silence_ms=1.0, freq_hz=4500.0, amp=0.4)
            _make_minimal_config(
                root,
                """
[gates.audio]
enabled = true
audio_dirs = ["game/assets/audio"]
max_onset_ms = 20.0
onset_threshold_ratio = 0.05
onset_skip_patterns = ["*bgm*"]
check_variant_consistency = true
max_variant_centroid_ratio = 2.0
max_variant_band_l1 = 0.5
max_variant_rms_spread_db = 6.0
""",
            )
            rc, out, err = _run_cli(["--root", str(root), "check-audio", "--json"])
            self.assertEqual(rc, 1, err)
            payload = json.loads(out)
            self.assertEqual(payload["verdict"], "fail")
            self.assertEqual(payload["stats"]["variantGroupsChecked"], 1)
            codes = {d["code"] for d in payload["diagnostics"]}
            self.assertIn("AUD010", codes)
            self.assertIn("AUD011", codes)

    def test_aud010_anti_phase_and_hard_panned_stereo_do_not_false_positive(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            sr = 22050
            tone_frames = int(sr * 0.12)

            # Anti-phase stereo (L = -R): signed mono average is 0.0 everywhere, yet audio starts immediately at 0ms.
            anti_phase_immediate: list[float] = []
            for i in range(tone_frames):
                v = 0.45 * math.cos(2.0 * math.pi * 660.0 * (i / sr))
                anti_phase_immediate.extend((v, -v))
            _write_wav_samples(
                root / "game/assets/audio/sfx/stereo_antiphase_ok.wav",
                anti_phase_immediate,
                sample_rate=sr,
                channels=2,
            )

            # Anti-phase stereo with 55ms real leading silence must still trigger AUD010.
            silence_frames = int(round(sr * 0.055))
            anti_phase_delayed: list[float] = [0.0, 0.0] * silence_frames + anti_phase_immediate
            _write_wav_samples(
                root / "game/assets/audio/sfx/stereo_antiphase_slow.wav",
                anti_phase_delayed,
                sample_rate=sr,
                channels=2,
            )

            # Hard-panned stereo (left silent, right immediate -12 dBFS ~= 0.25) must report ~0ms onset.
            hard_panned: list[float] = []
            for i in range(tone_frames):
                v = 0.25 * math.cos(2.0 * math.pi * 440.0 * (i / sr))
                hard_panned.extend((0.0, v))
            self.assertAlmostEqual(
                audio_analysis.compute_onset_ms(hard_panned, sr, channels=2, threshold_dbfs=-15.0),
                0.0,
                delta=0.1,
            )
            self.assertAlmostEqual(
                audio_analysis.compute_onset_ms(anti_phase_immediate, sr, channels=2),
                0.0,
                delta=0.1,
            )
            self.assertAlmostEqual(
                audio_analysis.compute_onset_ms(anti_phase_delayed, sr, channels=2),
                55.0,
                delta=0.5,
            )

            for spectral_flag in (False, True):
                cfg = audio_gate.AudioGateConfig(
                    audio_dirs=("game/assets/audio",),
                    check_spectral_quality=spectral_flag,
                    max_onset_ms=25.0,
                )
                diags, _ = audio_gate.check_audio_gate(root, cfg)
                aud010 = [d for d in diags if d.code == "AUD010"]
                self.assertEqual([d.path for d in aud010], ["game/assets/audio/sfx/stereo_antiphase_slow.wav"])


class NetSmokeSteamMockAndCoopTests(unittest.TestCase):
    def test_build_steam_mock_args_is_idempotent(self) -> None:
        mock_dir = Path("/tmp/steam-mock-shared")
        args = test_runners.build_steam_mock_args(
            ["--net-smoke-host", "--steam-mock-user", "CustomHost"],
            mock_dir=mock_dir,
            user="MockHost",
            steam_id=76561198000000001,
        )
        self.assertIn("--steam-mock", args)
        self.assertIn("--steam-mock-dir", args)
        self.assertEqual(args.count("--steam-mock-user"), 1)
        self.assertEqual(args[args.index("--steam-mock-user") + 1], "CustomHost")
        self.assertIn("76561198000000001", args)

    def test_compute_coop_window_positions_default_and_override(self) -> None:
        self.assertEqual(test_runners.compute_coop_window_positions("960x540"), ("40,60", "1020,60"))
        self.assertEqual(
            test_runners.compute_coop_window_positions("1280x720", host_position="10,20", client_position="800,20"),
            ("10,20", "800,20"),
        )
        with self.assertRaises(ToolError):
            test_runners.compute_coop_window_positions("1280x720", host_position="invalid")

    def test_net_smoke_steam_mock_forwards_shared_dir_ids_and_env(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = _make_minimal_config(root)
            captured: dict[str, object] = {}

            def _fake_dual_smoke(**kwargs):
                captured.update(kwargs)
                return ("PASS\n", "PASS\n")

            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {"PATH": "/usr/bin"})),
                mock.patch.object(dev_cli, "_native_preflight", return_value=Path("/opt/godot")),
                mock.patch.object(test_runners, "run_dual_process_smoke", side_effect=_fake_dual_smoke),
            ):
                rc, _out, err = _run_cli([
                    "--config", str(cfg.config_path),
                    "net-smoke",
                    "--steam-mock",
                    "--port", "41234",
                    "--host-user", "AlphaHost",
                    "--client-user", "BetaClient",
                    "--host-steam-id", "76561198000001001",
                    "--client-steam-id", "76561198000001002",
                ])
            self.assertEqual(rc, 0, err)
            host_cmd = captured["host_cmd"]
            client_cmd = captured["client_cmd"]
            assert isinstance(host_cmd, list) and isinstance(client_cmd, list)
            self.assertIn("--steam-mock", host_cmd)
            self.assertIn("--steam-mock", client_cmd)
            host_dir = host_cmd[host_cmd.index("--steam-mock-dir") + 1]
            client_dir = client_cmd[client_cmd.index("--steam-mock-dir") + 1]
            self.assertEqual(host_dir, client_dir)
            # Auto-created temp dir must be cleaned up after run_net_smoke exits
            self.assertFalse(Path(host_dir).exists())
            self.assertEqual(host_cmd[host_cmd.index("--steam-mock-user") + 1], "AlphaHost")
            self.assertEqual(client_cmd[client_cmd.index("--steam-mock-user") + 1], "BetaClient")
            self.assertEqual(host_cmd[host_cmd.index("--steam-mock-steam-id") + 1], "76561198000001001")
            self.assertEqual(client_cmd[client_cmd.index("--steam-mock-steam-id") + 1], "76561198000001002")
            extra_host_env = captured["extra_host_env"]
            extra_client_env = captured["extra_client_env"]
            assert isinstance(extra_host_env, dict) and isinstance(extra_client_env, dict)
            self.assertEqual(extra_host_env["GFRAMEWORK_STEAM_MOCK"], "1")
            self.assertEqual(extra_host_env["GFRAMEWORK_STEAM_MOCK_DIR"], host_dir)
            self.assertEqual(extra_client_env["GFRAMEWORK_STEAM_MOCK_STEAM_ID"], "76561198000001002")

    def test_net_smoke_steam_mock_rejects_duplicate_steam_ids(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = _make_minimal_config(root)
            with mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})):
                with self.assertRaises(ToolError):
                    dev_cli.run_net_smoke(
                        cfg,
                        steam_mock=True,
                        host_steam_id=76561198000000001,
                        client_steam_id=76561198000000001,
                    )

    def test_run_coop_launches_side_by_side_windows_with_steam_mock(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = _make_minimal_config(root)
            shared_dir = root / "artifacts" / "steam-mock"
            captured: dict[str, object] = {}

            def _fake_session(**kwargs):
                captured.update(kwargs)
                return ("host-ready\n", "client-ready\n")

            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {"PATH": "/usr/bin"})),
                mock.patch.object(dev_cli, "_native_preflight", return_value=Path("/opt/godot")),
                mock.patch.object(test_runners, "run_dual_process_session", side_effect=_fake_session),
            ):
                rc, _out, err = _run_cli([
                    "--config", str(cfg.config_path),
                    "run",
                    "--coop",
                    "--resolution", "960x540",
                    "--port", "42000",
                    "--steam-mock",
                    "--steam-mock-dir", str(shared_dir),
                    "--client-delay", "0",
                ])
            self.assertEqual(rc, 0, err)
            self.assertTrue(shared_dir.is_dir())
            host_cmd = captured["host_cmd"]
            client_cmd = captured["client_cmd"]
            assert isinstance(host_cmd, list) and isinstance(client_cmd, list)
            self.assertEqual(host_cmd[host_cmd.index("--position") + 1], "40,60")
            self.assertEqual(client_cmd[client_cmd.index("--position") + 1], "1020,60")
            self.assertIn("--coop-host", host_cmd)
            self.assertIn("--coop-client", client_cmd)
            self.assertIn("42000", host_cmd)
            self.assertIn("42000", client_cmd)
            self.assertIn("--steam-mock", host_cmd)
            self.assertIn("--steam-mock", client_cmd)
            self.assertEqual(captured["host_data_dir"], root.resolve() / ".local" / "user-data-coop" / "host")
            self.assertEqual(captured["client_data_dir"], root.resolve() / ".local" / "user-data-coop" / "client")
            self.assertEqual(captured["track_runtime"], runtime.supports_owned_receipts())
            self.assertEqual(captured["runtime_kind"], "run")
            self.assertEqual(captured["extra_receipt_fields"], {"mode": "coop"})

    def test_run_coop_preserves_launch_path_on_macos_darwin(self) -> None:
        # 1. Pure platform-detection check in isolation (never mutate global os.name around subprocesses)
        with mock.patch.object(runtime.sys, "platform", "darwin"), mock.patch.object(runtime.os, "name", "posix"):
            self.assertFalse(runtime.supports_owned_receipts())
        with mock.patch.object(runtime.sys, "platform", "linux"), mock.patch.object(runtime.os, "name", "posix"):
            self.assertTrue(runtime.supports_owned_receipts())
        with mock.patch.object(runtime.sys, "platform", "win32"), mock.patch.object(runtime.os, "name", "nt"):
            self.assertTrue(runtime.supports_owned_receipts())

        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            cfg = _make_minimal_config(root)
            captured: dict[str, object] = {}

            def _fake_session(**kwargs):
                captured.update(kwargs)
                return ("host-darwin\n", "client-darwin\n")

            # 2. Portable CLI dispatch check when owned receipts are unavailable (e.g. macOS)
            with (
                mock.patch.object(runtime, "supports_owned_receipts", return_value=False),
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {"PATH": "/usr/bin"})),
                mock.patch.object(dev_cli, "_native_preflight", return_value=Path("/opt/godot")),
                mock.patch.object(test_runners, "run_dual_process_session", side_effect=_fake_session),
            ):
                rc, _out, err = _run_cli([
                    "--config", str(cfg.config_path),
                    "run",
                    "--coop",
                    "--resolution", "960x540",
                    "--port", "42001",
                    "--client-delay", "0",
                ])
            self.assertEqual(rc, 0, err)
            self.assertFalse(captured["track_runtime"])

            # 3. Portable end-to-end dual-process execution using native host cleanup without runtime receipts
            with (
                mock.patch.object(runtime, "supports_owned_receipts", return_value=False),
                mock.patch.object(runtime, "started") as started_mock,
            ):
                host_out, client_out = test_runners.run_dual_process_session(
                    root=root,
                    environment={},
                    timeout=15,
                    label="coop-no-receipt-e2e",
                    host_cmd=[sys.executable, "-c", "import time; print('DARWIN_HOST', flush=True); time.sleep(0.2)"],
                    client_cmd=[sys.executable, "-c", "import time; print('DARWIN_CLIENT', flush=True); time.sleep(30)"],
                    host_log=root / "logs" / "darwin-host.log",
                    client_log=root / "logs" / "darwin-client.log",
                    client_delay=0.0,
                    track_runtime=runtime.supports_owned_receipts(),
                )
            started_mock.assert_not_called()
            self.assertIn("DARWIN_HOST", host_out)
            self.assertIn("DARWIN_CLIENT", client_out)

            # 4. Explicit track_runtime=True on an unsupported platform fails fast before spawning any process
            spawn_mock = mock.Mock()
            with (
                mock.patch.object(runtime, "supports_owned_receipts", return_value=False),
                self.assertRaises(runtime.OwnershipError),
            ):
                test_runners.run_dual_process_session(
                    root=root,
                    environment={},
                    timeout=5,
                    label="coop-forced-runtime-unsupported",
                    host_cmd=[sys.executable, "-c", "pass"],
                    client_cmd=[sys.executable, "-c", "pass"],
                    host_log=root / "logs" / "h.log",
                    client_log=root / "logs" / "c.log",
                    track_runtime=True,
                    popen_fn=spawn_mock,
                )
            spawn_mock.assert_not_called()

    def test_run_dual_process_session_stops_sibling_on_clean_exit_and_fails_on_crash_or_timeout(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            logs = root / "logs"
            # 1. Host exits cleanly with code 0 while client sleeps -> client gets terminated cleanly, no error
            host_out, _client_out = test_runners.run_dual_process_session(
                root=root,
                environment={},
                timeout=15,
                label="coop-clean",
                host_cmd=[sys.executable, "-c", "import time; print('HOST_UP', flush=True); time.sleep(0.2)"],
                client_cmd=[sys.executable, "-c", "import time; print('CLIENT_UP', flush=True); time.sleep(30)"],
                host_log=logs / "clean-host.log",
                client_log=logs / "clean-client.log",
                client_delay=0.0,
                error_line_re=dev_cli.ERROR_LINE,
            )
            self.assertIn("HOST_UP", host_out)

            # 2. Client crashes with exit code 2 -> host gets stopped and ToolError is raised
            with self.assertRaises(ToolError) as crash_ctx:
                test_runners.run_dual_process_session(
                    root=root,
                    environment={},
                    timeout=15,
                    label="coop-crash",
                    host_cmd=[sys.executable, "-c", "import time; time.sleep(30)"],
                    client_cmd=[sys.executable, "-c", "import sys; sys.exit(2)"],
                    host_log=logs / "crash-host.log",
                    client_log=logs / "crash-client.log",
                    client_delay=0.0,
                )
            self.assertIn("client failed with exit 2", str(crash_ctx.exception))

            # 3. Timeout stops both running processes cleanly and raises ToolError
            with self.assertRaises(ToolError) as timeout_ctx:
                test_runners.run_dual_process_session(
                    root=root,
                    environment={},
                    timeout=1,
                    label="coop-timeout",
                    host_cmd=[sys.executable, "-c", "import time; time.sleep(30)"],
                    client_cmd=[sys.executable, "-c", "import time; time.sleep(30)"],
                    host_log=logs / "to-host.log",
                    client_log=logs / "to-client.log",
                    client_delay=0.0,
                )
            self.assertIn("timed out after 1s", str(timeout_ctx.exception))

    def test_run_dual_process_session_bounds_memory_tail_and_detects_evicted_errors(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            logs = root / "logs"

            # 1. Verbose output stays strictly bounded in memory while full log streams to disk
            host_log = logs / "bounded-host.log"
            client_log = logs / "bounded-client.log"
            host_tail, _client_tail = test_runners.run_dual_process_session(
                root=root,
                environment={},
                timeout=15,
                label="coop-bounded",
                host_cmd=[
                    sys.executable,
                    "-c",
                    "for i in range(200): print(f'LINE_{i:04d}_PAYLOAD', flush=True)",
                ],
                client_cmd=[sys.executable, "-c", "import time; time.sleep(30)"],
                host_log=host_log,
                client_log=client_log,
                client_delay=0.0,
                error_line_re=dev_cli.ERROR_LINE,
                max_buffer_chars=128,
            )
            self.assertLessEqual(len(host_tail), 128)
            self.assertIn("LINE_0199_PAYLOAD", host_tail)
            self.assertNotIn("LINE_0000_PAYLOAD", host_tail)
            disk_text = host_log.read_text(encoding="utf-8")
            self.assertIn("LINE_0000_PAYLOAD", disk_text)
            self.assertIn("LINE_0199_PAYLOAD", disk_text)

            # 2. Early native error evicted from bounded tail is still caught incrementally
            err_log = logs / "evicted-err-host.log"
            with self.assertRaises(ToolError) as err_ctx:
                test_runners.run_dual_process_session(
                    root=root,
                    environment={},
                    timeout=15,
                    label="coop-evicted-err",
                    host_cmd=[
                        sys.executable,
                        "-c",
                        "print('ERROR: early native failure', flush=True)\n"
                        "for i in range(200): print(f'FILLER_{i:04d}_LINE', flush=True)\n",
                    ],
                    client_cmd=[sys.executable, "-c", "import time; time.sleep(30)"],
                    host_log=err_log,
                    client_log=logs / "evicted-err-client.log",
                    client_delay=0.0,
                    error_line_re=dev_cli.ERROR_LINE,
                    max_buffer_chars=128,
                )
            self.assertIn("host logged native errors", str(err_ctx.exception))
            self.assertIn("ERROR: early native failure", err_log.read_text(encoding="utf-8"))

    @unittest.skipUnless(sys.platform.startswith("linux") or os.name == "nt", "runtime ownership requires Linux or Windows")
    def test_run_dual_process_session_tracks_runtime_ownership_and_supports_stop_and_destroy(self) -> None:
        for action in ("stop", "destroy"):
            with self.subTest(action=action), tempfile.TemporaryDirectory() as tmp:
                root = Path(tmp)
                logs = root / "logs"
                errors: list[BaseException] = []

                def _run_session() -> None:
                    try:
                        test_runners.run_dual_process_session(
                            root=root,
                            environment={},
                            timeout=30,
                            label=f"coop-runtime-{action}",
                            host_cmd=[sys.executable, "-c", "import time; time.sleep(30)"],
                            client_cmd=[sys.executable, "-c", "import time; time.sleep(30)"],
                            host_log=logs / "rt-host.log",
                            client_log=logs / "rt-client.log",
                            client_delay=0.0,
                            track_runtime=True,
                            runtime_kind="run",
                            extra_receipt_fields={"mode": "coop"},
                        )
                    except BaseException as exc:  # pragma: no cover - asserted empty below
                        errors.append(exc)

                with mock.patch.dict(os.environ, {}, clear=False):
                    os.environ.pop("PREVIEW_TASK_ID", None)
                    worker = threading.Thread(target=_run_session, daemon=True)
                    worker.start()
                    try:
                        deadline = time.monotonic() + 10.0
                        active_status: dict[str, object] = {}
                        while time.monotonic() < deadline and not errors:
                            st = runtime.status(root)
                            if st.get("status") == "running" and st.get("children"):
                                active_status = st
                                break
                            time.sleep(0.05)

                        self.assertEqual(errors, [])
                        self.assertEqual(active_status.get("status"), "running")
                        self.assertEqual(active_status.get("mode"), "coop")
                        host_pid = active_status["pid"]
                        children = active_status["children"]
                        assert isinstance(host_pid, int) and isinstance(children, list) and len(children) >= 1
                        client_pid = children[0]["pid"]
                        assert isinstance(client_pid, int)
                        instance_id = str(active_status["instance"])

                        if action == "stop":
                            result = runtime.stop(root, instance_id)
                            self.assertEqual(result["status"], "stopped")
                        else:
                            result = runtime.destroy(root, instance_id, False)
                            self.assertEqual(result["status"], "destroyed")
                            self.assertFalse(result["resources_created"])

                        worker.join(timeout=10.0)
                        self.assertFalse(worker.is_alive(), "Co-op session thread did not exit after runtime cleanup")
                        self.assertEqual(errors, [])
                        self.assertIsNone(runtime.process_identity(host_pid))
                        self.assertIsNone(runtime.process_identity(client_pid))
                        final_status = runtime.status(root)
                        self.assertEqual(final_status["status"], "destroyed" if action == "destroy" else "stopped")
                    finally:
                        if worker.is_alive():
                            st = runtime.status(root)
                            if st.get("status") == "running":
                                runtime.stop(root, str(st["instance"]))
                            worker.join(timeout=5.0)


class WindowsPeIconTests(unittest.TestCase):
    def test_validate_pe_and_ico_reject_invalid_binaries(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            exe = root / "game.exe"
            ico = root / "brand.ico"
            _make_minimal_pe_exe(exe)
            _build_valid_ico(ico)

            pe_info = windows_pe_icon.validate_windows_pe_executable(exe)
            self.assertEqual(pe_info["arch"], "x64")
            self.assertEqual(pe_info["pe_format"], "PE32+")

            bad_exe = root / "not_pe.exe"
            bad_exe.write_bytes(b"\x7fELF" + b"\x00" * 128)
            with self.assertRaises(ToolError):
                windows_pe_icon.validate_windows_pe_executable(bad_exe)

            incomplete_ico = root / "small.ico"
            _build_valid_ico(incomplete_ico, sizes=[(16, 16), (32, 32)])
            with self.assertRaises(ToolError):
                windows_pe_icon.validate_windows_ico(incomplete_ico, required_sizes=(16, 32, 48, 256))
            # Passing empty required_sizes validates container without enforcing specific frame sizes
            frames = windows_pe_icon.validate_windows_ico(incomplete_ico, required_sizes=())
            self.assertEqual(frames, ((16, 16), (32, 32)))

    def test_stamp_dry_run_missing_rcedit_policies_and_mocked_success(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            exe = root / "SampleGame.exe"
            ico = root / "game/assets/brand/icon.ico"
            _make_minimal_pe_exe(exe)
            _build_valid_ico(ico)

            # 1. Dry-run succeeds even when rcedit is absent and invokes no subprocess
            with mock.patch("shutil.which", return_value=None):
                res_dry = windows_pe_icon.stamp_windows_pe_icon(exe, ico, dry_run=True)
            self.assertEqual(res_dry.status, "dry_run")
            self.assertEqual(res_dry.pe_arch, "x64")
            self.assertIn("--set-icon", res_dry.command)
            self.assertIsNotNone(res_dry.warning)

            # 2. Missing rcedit behaviors: skip / warn / error
            with mock.patch("shutil.which", return_value=None):
                res_skip = windows_pe_icon.stamp_windows_pe_icon(exe, ico, on_missing_rcedit="skip")
                self.assertEqual(res_skip.status, "skipped_missing_tool")

                stderr_buf = io.StringIO()
                with redirect_stderr(stderr_buf):
                    res_warn = windows_pe_icon.stamp_windows_pe_icon(exe, ico, on_missing_rcedit="warn")
                self.assertEqual(res_warn.status, "skipped_missing_tool")
                self.assertIn("WARNING:", stderr_buf.getvalue())

                with self.assertRaises(ToolError):
                    windows_pe_icon.stamp_windows_pe_icon(exe, ico, on_missing_rcedit="error")

            # 3. Successful stamping via injected runner
            seen_cmds: list[list[str]] = []

            def _fake_runner(cmd: list[str], _timeout: int) -> tuple[int, str]:
                seen_cmds.append(cmd)
                return 0, "ok"

            res_ok = windows_pe_icon.stamp_windows_pe_icon(exe, ico, runner=_fake_runner)
            self.assertEqual(res_ok.status, "stamped")
            self.assertEqual(len(seen_cmds), 1)
            self.assertEqual(seen_cmds[0][-3:], [str(exe.resolve()), "--set-icon", str(ico.resolve())])

    def test_posix_rcedit_exe_resolution_wraps_with_wine_or_reports_hint(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            fake_rcedit = Path(tmp) / "rcedit-x64.exe"
            fake_rcedit.write_bytes(b"MZ")

            with mock.patch("shutil.which", side_effect=lambda name: "/usr/bin/wine" if name == "wine" else None):
                prefix, resolved, err = windows_pe_icon.resolve_rcedit_command(
                    str(fake_rcedit), platform_name="posix"
                )
            self.assertIsNone(err)
            self.assertEqual(prefix, ["/usr/bin/wine", str(fake_rcedit.resolve())])
            self.assertEqual(resolved, str(fake_rcedit.resolve()))

            with mock.patch("shutil.which", return_value=None):
                prefix_missing, _resolved, err_missing = windows_pe_icon.resolve_rcedit_command(
                    str(fake_rcedit), platform_name="posix"
                )
            self.assertIsNone(prefix_missing)
            self.assertIsNotNone(err_missing)
            self.assertIn("wine", err_missing or "")

    def test_cli_stamp_pe_icon_and_export_hook_integration(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            exe = root / "artifacts/exports/win-x64/SampleGame.exe"
            ico = root / "game/assets/brand/app.ico"
            _make_minimal_pe_exe(exe)
            _build_valid_ico(ico)
            cfg = _make_minimal_config(
                root,
                """
[export]
windows_pe_icon = "res://assets/brand/app.ico"
windows_pe_icon_rcedit = "rcedit"
windows_pe_icon_on_missing = "skip"
windows_pe_icon_required_sizes = [16, 32, 48, 256]
""",
            )
            self.assertEqual(cfg.export.windows_pe_icon, "res://assets/brand/app.ico")
            self.assertEqual(cfg.export.windows_pe_icon_on_missing, "skip")

            # Standalone gft stamp-pe-icon --dry-run --json uses [export].windows_pe_icon when --ico omitted
            rc, out, err = _run_cli([
                "--config", str(cfg.config_path),
                "stamp-pe-icon",
                "--exe", "artifacts/exports/win-x64/SampleGame.exe",
                "--dry-run",
                "--json",
            ])
            self.assertEqual(rc, 0, err)
            payload = json.loads(out)
            self.assertEqual(payload["status"], "dry_run")
            self.assertEqual(payload["ico"], str(ico.resolve()))

            # dev_cli.run_export runs hook for win-x64 and skips for linux-x64 or --skip-pe-icon
            stamp_calls: list[tuple[Path, Path]] = []

            def _fake_stamp(e_path: Path, i_path: Path, **_kw):
                stamp_calls.append((e_path, i_path))
                return windows_pe_icon.PeIconStampResult(
                    status="stamped",
                    exe_path=str(e_path),
                    ico_path=str(i_path),
                    ico_frames=((16, 16),),
                    pe_arch="x64",
                    pe_format="PE32+",
                    rcedit_bin="rcedit",
                    command=("rcedit", str(e_path), "--set-icon", str(i_path)),
                )

            class _WinArgs:
                preset = "win-x64"
                output = exe
                version_prefix = None
                version_suffix = None
                pe_version = None
                informational_version = None
                release_build = False
                timeout = 60
                pe_icon = None
                pe_icon_dry_run = False
                skip_pe_icon = False

            with (
                mock.patch.object(dev_cli, "_dotnet_env", return_value=("dotnet", {})),
                mock.patch.object(dev_cli.export_mod, "run_export_command"),
                mock.patch.object(dev_cli, "verify_clean_export_output"),
                mock.patch.object(windows_pe_icon, "stamp_windows_pe_icon", side_effect=_fake_stamp),
            ):
                self.assertEqual(dev_cli.run_export(cfg, _WinArgs()), 0)
                self.assertEqual(len(stamp_calls), 1)
                self.assertEqual(stamp_calls[0], (exe, ico.resolve()))

                # --skip-pe-icon suppresses hook
                _WinArgs.skip_pe_icon = True
                self.assertEqual(dev_cli.run_export(cfg, _WinArgs()), 0)
                self.assertEqual(len(stamp_calls), 1)

                # Linux export does not invoke Windows PE icon hook
                _WinArgs.skip_pe_icon = False
                _WinArgs.preset = "linux-x64"
                _WinArgs.output = root / "artifacts/exports/linux-x64/SampleGame.x86_64"
                self.assertEqual(dev_cli.run_export(cfg, _WinArgs()), 0)
                self.assertEqual(len(stamp_calls), 1)

    def test_invalid_export_on_missing_policy_rejected_by_config(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            with self.assertRaises(config.ConfigError):
                _make_minimal_config(
                    root,
                    """
[export]
windows_pe_icon_on_missing = "explode"
""",
                )


if __name__ == "__main__":
    unittest.main()
