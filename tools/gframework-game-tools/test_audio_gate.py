# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for audio_gate.py AudioCueCatalog manifest schema alignment (v2.3.2)."""
from __future__ import annotations

import json
import math
from pathlib import Path
import struct
import sys
import tempfile
import unittest
import wave

TOOLS_DIR = Path(__file__).resolve().parent
if str(TOOLS_DIR) not in sys.path:
    sys.path.insert(0, str(TOOLS_DIR))

from gframework_game_tools import __version__, audio_gate


def _write_pcm16_wav(path: Path, sample_rate: int = 44100, duration_s: float = 0.1) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    frames = max(1, int(sample_rate * duration_s))
    buf = bytearray()
    for i in range(frames):
        sample = int(round(12000 * math.sin(2.0 * math.pi * 440.0 * (i / sample_rate))))
        buf.extend(struct.pack("<h", sample))
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sample_rate)
        wf.writeframes(bytes(buf))


def _write_valid_ogg(path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(b"OggS" + b"\x00" * 32)


def _write_valid_mp3(path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(b"ID3" + b"\x00" * 32)


class AudioGateSchemaAlignmentTests(unittest.TestCase):
    def test_version_is_2_5_0(self) -> None:
        self.assertEqual(__version__, "2.5.0")

    def test_canonical_audiocuecatalog_schema_with_cueid_bgm_and_ambient_passes_orphan_check(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write_pcm16_wav(root / "game/assets/audio/sfx/hit_01.wav")
            _write_pcm16_wav(root / "game/assets/audio/sfx/hit_02.wav")
            _write_pcm16_wav(root / "game/assets/audio/sfx/legacy_click.wav")
            _write_valid_ogg(root / "game/assets/audio/bgm/main_theme.ogg")
            _write_valid_mp3(root / "game/assets/audio/bgm/victory.mp3")
            _write_valid_ogg(root / "game/assets/audio/ambient/rain_loop.ogg")

            manifest = root / "game/assets/audio/manifest.json"
            manifest.write_text(
                json.dumps({
                    "schemaVersion": 1,
                    "sampleRate": 48000,
                    "cues": [
                        {
                            "cueId": "combat.hit",
                            "variants": [
                                "res://assets/audio/sfx/hit_01.wav",
                                "res://assets/audio/sfx/hit_02.wav",
                            ],
                        },
                        {
                            "id": "ui.legacy_click",
                            "path": "res://assets/audio/sfx/legacy_click.wav",
                        },
                    ],
                    "bgm": [
                        {
                            "trackId": "bgm.main",
                            "paths": ["res://assets/audio/bgm/main_theme.ogg"],
                            "gainDb": -3.0,
                        },
                        {
                            "id": "bgm.victory",
                            "path": "res://assets/audio/bgm/victory.mp3",
                            "loop": False,
                        },
                    ],
                    "ambient": [
                        {
                            "trackId": "ambient.rain",
                            "variants": ["res://assets/audio/ambient/rain_loop.ogg"],
                            "gainDb": -8.0,
                        },
                    ],
                }),
                encoding="utf-8",
            )

            cfg = audio_gate.AudioGateConfig(
                audio_dirs=("game/assets/audio",),
                manifest_path="game/assets/audio/manifest.json",
                flag_orphan_files=True,
            )
            diags, stats = audio_gate.check_audio_gate(root, cfg)
            self.assertEqual(diags, [])
            self.assertEqual(stats["audioFilesScanned"], 6)
            self.assertEqual(stats["manifestCuesChecked"], 2)
            self.assertEqual(stats["manifestTracksChecked"], 3)

    def test_bgm_only_manifest_without_cues_section_is_accepted(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write_valid_ogg(root / "game/assets/audio/boss.ogg")
            manifest = root / "game/assets/audio/bgm.json"
            manifest.write_text(
                json.dumps({
                    "schemaVersion": 1,
                    "bgm": [{"trackId": "boss_theme", "path": "res://assets/audio/boss.ogg"}],
                }),
                encoding="utf-8",
            )

            cfg = audio_gate.AudioGateConfig(
                audio_dirs=("game/assets/audio",),
                manifest_path="game/assets/audio/bgm.json",
                flag_orphan_files=True,
            )
            diags, stats = audio_gate.check_audio_gate(root, cfg)
            self.assertEqual(diags, [])
            self.assertEqual(stats["manifestCuesChecked"], 0)
            self.assertEqual(stats["manifestTracksChecked"], 1)

    def test_reports_missing_files_duplicates_and_invalid_sections_in_bgm_and_ambient(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write_valid_ogg(root / "game/assets/audio/ok.ogg")
            _write_valid_ogg(root / "game/assets/audio/unreferenced.ogg")
            manifest = root / "game/assets/audio/manifest.json"
            manifest.write_text(
                json.dumps({
                    "cues": [
                        {"cueId": "dup.cue", "paths": ["res://assets/audio/ok.ogg"]},
                        {"cueId": "dup.cue", "variants": ["res://assets/audio/missing_cue.wav"]},
                    ],
                    "bgm": [
                        {"trackId": "bgm.dup", "path": "res://assets/audio/ok.ogg"},
                        {"trackId": "bgm.dup", "paths": ["res://assets/audio/missing_bgm.ogg"]},
                        {"trackId": "bgm.nopath"},
                    ],
                    "ambient": [
                        {"path": "res://assets/audio/ok.ogg"},
                    ],
                }),
                encoding="utf-8",
            )

            cfg = audio_gate.AudioGateConfig(
                audio_dirs=("game/assets/audio",),
                manifest_path="game/assets/audio/manifest.json",
                flag_orphan_files=True,
            )
            diags, stats = audio_gate.check_audio_gate(root, cfg)
            messages = [d.message for d in diags]
            self.assertEqual(stats["manifestCuesChecked"], 2)
            self.assertEqual(stats["manifestTracksChecked"], 4)
            self.assertTrue(all(d.code == "AUD006" for d in diags), diags)
            self.assertTrue(any("Duplicate audio cue id 'dup.cue'" in m for m in messages), messages)
            self.assertTrue(any("missing_cue.wav" in m for m in messages), messages)
            self.assertTrue(any("Duplicate audio track id 'bgm.dup'" in m for m in messages), messages)
            self.assertTrue(any("missing_bgm.ogg" in m for m in messages), messages)
            self.assertTrue(any("bgm.nopath" in m for m in messages), messages)
            self.assertTrue(any("missing a non-empty 'trackId' or 'id' or 'cueId'" in m for m in messages), messages)
            self.assertTrue(any("unreferenced.ogg" in m for m in messages), messages)

    def test_rejects_empty_manifest_object_and_non_list_sections(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            empty_manifest = root / "game/assets/audio/empty.json"
            empty_manifest.parent.mkdir(parents=True, exist_ok=True)
            empty_manifest.write_text(json.dumps({"schemaVersion": 1}), encoding="utf-8")

            diags_empty, _ = audio_gate.check_audio_gate(
                root,
                audio_gate.AudioGateConfig(manifest_path="game/assets/audio/empty.json"),
            )
            self.assertEqual([d.code for d in diags_empty], ["AUD006"])

            bad_sections = root / "game/assets/audio/bad_sections.json"
            bad_sections.write_text(json.dumps({"bgm": {}, "ambient": "nope"}), encoding="utf-8")
            diags_bad, _ = audio_gate.check_audio_gate(
                root,
                audio_gate.AudioGateConfig(manifest_path="game/assets/audio/bad_sections.json"),
            )
            self.assertEqual(len(diags_bad), 2)
            self.assertTrue(all(d.code == "AUD006" for d in diags_bad), diags_bad)

    def test_uses_first_nonempty_path_source_matching_audiocuecatalog_precedence(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            _write_pcm16_wav(root / "game/assets/audio/active_cue.wav")
            _write_valid_ogg(root / "game/assets/audio/active_bgm.ogg")
            _write_valid_ogg(root / "game/assets/audio/unused_fallback.ogg")

            # bgm prefers paths -> variants -> path; cues prefer variants -> paths -> path.
            # Missing or existing unused fallback fields must be ignored (neither failing missing-file
            # checks nor hiding real orphan files).
            manifest = root / "game/assets/audio/manifest.json"
            manifest.write_text(
                json.dumps({
                    "cues": [
                        {
                            "cueId": "ui.confirm",
                            "variants": ["res://assets/audio/active_cue.wav"],
                            "path": "res://assets/audio/missing_ignored_cue.wav",
                        },
                    ],
                    "bgm": [
                        {
                            "trackId": "bgm.main",
                            "paths": ["res://assets/audio/active_bgm.ogg"],
                            "path": "res://assets/audio/missing_ignored_bgm.ogg",
                            "variants": ["res://assets/audio/unused_fallback.ogg"],
                        },
                    ],
                }),
                encoding="utf-8",
            )

            cfg = audio_gate.AudioGateConfig(
                audio_dirs=("game/assets/audio",),
                manifest_path="game/assets/audio/manifest.json",
                flag_orphan_files=True,
            )
            diags, stats = audio_gate.check_audio_gate(root, cfg)
            self.assertEqual(stats["manifestCuesChecked"], 1)
            self.assertEqual(stats["manifestTracksChecked"], 1)
            # Only unused_fallback.ogg should be flagged as an orphan; missing ignored fallbacks must NOT error.
            self.assertEqual([(d.path, d.code) for d in diags], [("game/assets/audio/unused_fallback.ogg", "AUD006")])


if __name__ == "__main__":
    unittest.main()
