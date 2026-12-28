# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Pure-stdlib WAV/OGG/MP3 acoustic & cue-manifest quality gate (AUD001..AUD006)."""
from __future__ import annotations

import argparse
from collections.abc import Callable, Iterable, Mapping, Sequence
from dataclasses import dataclass
import json
import math
from pathlib import Path
import struct
import sys
import wave

AUDIO_SUFFIXES = (".wav", ".ogg", ".mp3")


@dataclass(frozen=True)
class AudioDiagnostic:
    """Single audio asset or manifest validation diagnostic."""

    path: str
    code: str
    message: str


@dataclass(frozen=True)
class AudioGateConfig:
    """Configuration for pure-stdlib audio quality and cue manifest checks."""

    audio_dirs: tuple[str, ...] = ("game/assets/audio",)
    manifest_path: str | None = None
    allowed_sample_rates: tuple[int, ...] = (22050, 44100, 48000)
    allowed_channels: tuple[int, ...] = (1, 2)
    min_duration_seconds: float = 0.01
    max_wav_duration_seconds: float = 60.0
    max_file_size_bytes: int = 16 * 1024 * 1024
    max_peak_linear: float = 0.999
    min_rms_dbfs: float = -60.0
    max_dc_offset: float = 0.05
    flag_orphan_files: bool = False
    skip_dir_segments: tuple[str, ...] = ("/.godot/", "/addons/", "/bin/", "/obj/")


AudioRuleFn = Callable[[Path, AudioGateConfig], Iterable[AudioDiagnostic]]
_REGISTERED_RULES: dict[str, AudioRuleFn] = {}


def register_rule(rule_id: str, fn: AudioRuleFn) -> AudioRuleFn:
    """Register a custom audio gate rule callback under ``rule_id``."""
    if not isinstance(rule_id, str) or not rule_id.strip():
        raise ValueError("rule_id must be a non-empty string.")
    if not callable(fn):
        raise TypeError("Rule callback must be callable.")
    _REGISTERED_RULES[rule_id.strip()] = fn
    return fn


def unregister_rule(rule_id: str) -> bool:
    """Remove a previously registered audio gate rule callback."""
    return _REGISTERED_RULES.pop(rule_id.strip(), None) is not None


def get_registered_rules() -> dict[str, AudioRuleFn]:
    """Return a copy of all globally registered audio gate rules."""
    return dict(_REGISTERED_RULES)


def _iter_custom_rules(
    extra_rules: Mapping[str, AudioRuleFn] | Sequence[AudioRuleFn] | None,
) -> list[AudioRuleFn]:
    rules: list[AudioRuleFn] = [fn for _, fn in sorted(_REGISTERED_RULES.items())]
    if extra_rules is None:
        return rules
    if isinstance(extra_rules, Mapping):
        for _, fn in sorted(extra_rules.items()):
            rules.append(fn)
    else:
        rules.extend(extra_rules)
    return rules


def _decode_pcm_samples(frames: bytes, sample_width: int) -> list[float]:
    if sample_width == 1:
        return [(b - 128) / 128.0 for b in frames]
    if sample_width == 2:
        count = len(frames) // 2
        if count == 0:
            return []
        values = struct.unpack(f"<{count}h", frames[:count * 2])
        return [v / 32768.0 for v in values]
    if sample_width == 3:
        samples: list[float] = []
        limit = (len(frames) // 3) * 3
        for idx in range(0, limit, 3):
            raw = frames[idx] | (frames[idx + 1] << 8) | (frames[idx + 2] << 16)
            if raw & 0x800000:
                raw -= 0x1000000
            samples.append(raw / 8388608.0)
        return samples
    if sample_width == 4:
        count = len(frames) // 4
        if count == 0:
            return []
        values = struct.unpack(f"<{count}i", frames[:count * 4])
        return [v / 2147483648.0 for v in values]
    raise ValueError(f"Unsupported PCM sample width: {sample_width} bytes.")


def _inspect_wav(rel: str, path: Path, cfg: AudioGateConfig, diags: list[AudioDiagnostic]) -> None:
    try:
        with wave.open(str(path), "rb") as wf:
            channels = wf.getnchannels()
            sample_width = wf.getsampwidth()
            sample_rate = wf.getframerate()
            frame_count = wf.getnframes()
            frames = wf.readframes(frame_count)
    except (wave.Error, EOFError, OSError) as exc:
        diags.append(AudioDiagnostic(rel, "AUD001", f"Invalid or unreadable WAV file: {exc}"))
        return

    if cfg.allowed_sample_rates and sample_rate not in cfg.allowed_sample_rates:
        diags.append(AudioDiagnostic(
            rel,
            "AUD002",
            f"WAV sample rate {sample_rate}Hz is not in allowed set {cfg.allowed_sample_rates}.",
        ))
    if cfg.allowed_channels and channels not in cfg.allowed_channels:
        diags.append(AudioDiagnostic(
            rel,
            "AUD002",
            f"WAV channel count {channels} is not in allowed set {cfg.allowed_channels}.",
        ))

    duration = frame_count / float(sample_rate) if sample_rate > 0 else 0.0
    if duration < cfg.min_duration_seconds or duration > cfg.max_wav_duration_seconds:
        diags.append(AudioDiagnostic(
            rel,
            "AUD003",
            f"WAV duration {duration:.3f}s is outside allowed range [{cfg.min_duration_seconds:g}s, {cfg.max_wav_duration_seconds:g}s].",
        ))

    try:
        samples = _decode_pcm_samples(frames, sample_width)
    except ValueError as exc:
        diags.append(AudioDiagnostic(rel, "AUD001", str(exc)))
        return

    if not samples:
        diags.append(AudioDiagnostic(rel, "AUD004", "WAV contains zero audio samples."))
        return

    peak = max(abs(s) for s in samples)
    mean = sum(samples) / len(samples)
    rms = math.sqrt(sum(s * s for s in samples) / len(samples))
    rms_dbfs = 20.0 * math.log10(rms) if rms > 1e-12 else -120.0

    if peak >= cfg.max_peak_linear:
        diags.append(AudioDiagnostic(
            rel,
            "AUD004",
            f"WAV peak amplitude {peak:.4f} reaches/exceeds clipping threshold {cfg.max_peak_linear:.4f}.",
        ))
    if rms_dbfs < cfg.min_rms_dbfs:
        diags.append(AudioDiagnostic(
            rel,
            "AUD004",
            f"WAV RMS level {rms_dbfs:.1f} dBFS is below minimum audible floor {cfg.min_rms_dbfs:.1f} dBFS (near-silent asset).",
        ))
    if abs(mean) > cfg.max_dc_offset:
        diags.append(AudioDiagnostic(
            rel,
            "AUD004",
            f"WAV DC offset {mean:+.4f} exceeds allowed tolerance +/-{cfg.max_dc_offset:.4f}.",
        ))


def _inspect_compressed_header(rel: str, path: Path, diags: list[AudioDiagnostic]) -> None:
    with path.open("rb") as fh:
        head = fh.read(4)
    suffix = path.suffix.lower()
    if suffix == ".ogg" and head != b"OggS":
        diags.append(AudioDiagnostic(rel, "AUD001", "OGG file does not start with 'OggS' magic header."))
    elif suffix == ".mp3" and not (head[:3] == b"ID3" or (len(head) >= 2 and head[0] == 0xFF and (head[1] & 0xE0) == 0xE0)):
        diags.append(AudioDiagnostic(rel, "AUD001", "MP3 file does not start with an ID3 tag or MPEG frame sync header."))


def _normalize_manifest_asset_path(raw_path: str) -> str:
    cleaned = raw_path.strip().replace("\\", "/")
    if cleaned.startswith("res://"):
        cleaned = cleaned[len("res://"):]
    return cleaned.lstrip("/")


def _check_manifest(
    root: Path,
    cfg: AudioGateConfig,
    discovered_files: set[str],
    diags: list[AudioDiagnostic],
) -> int:
    if not cfg.manifest_path:
        return 0
    manifest_file = root / cfg.manifest_path
    if not manifest_file.is_file():
        diags.append(AudioDiagnostic(cfg.manifest_path, "AUD006", f"Configured audio manifest not found: '{cfg.manifest_path}'."))
        return 0

    try:
        raw = json.loads(manifest_file.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        diags.append(AudioDiagnostic(cfg.manifest_path, "AUD006", f"Invalid audio manifest JSON: {exc}"))
        return 0

    cues = raw.get("cues") if isinstance(raw, dict) else raw
    if not isinstance(cues, list):
        diags.append(AudioDiagnostic(cfg.manifest_path, "AUD006", "Audio manifest must contain a 'cues' list."))
        return 0

    seen_ids: set[str] = set()
    referenced_paths: set[str] = set()
    for idx, cue in enumerate(cues):
        if not isinstance(cue, dict):
            diags.append(AudioDiagnostic(cfg.manifest_path, "AUD006", f"Cue entry #{idx} must be an object."))
            continue
        cue_id = str(cue.get("id", "")).strip()
        if not cue_id:
            diags.append(AudioDiagnostic(cfg.manifest_path, "AUD006", f"Cue entry #{idx} is missing a non-empty 'id'."))
        elif cue_id in seen_ids:
            diags.append(AudioDiagnostic(cfg.manifest_path, "AUD006", f"Duplicate audio cue id '{cue_id}'."))
        else:
            seen_ids.add(cue_id)

        raw_paths: list[str] = []
        if isinstance(cue.get("path"), str):
            raw_paths.append(cue["path"])
        if isinstance(cue.get("variants"), list):
            raw_paths.extend(str(v) for v in cue["variants"] if isinstance(v, str))
        if not raw_paths:
            diags.append(AudioDiagnostic(cfg.manifest_path, "AUD006", f"Cue '{cue_id or idx}' declares no 'path' or 'variants'."))
            continue

        for raw_p in raw_paths:
            rel_asset = _normalize_manifest_asset_path(raw_p)
            referenced_paths.add(rel_asset)
            if not (root / rel_asset).is_file():
                diags.append(AudioDiagnostic(
                    cfg.manifest_path,
                    "AUD006",
                    f"Cue '{cue_id or idx}' references missing audio file '{rel_asset}'.",
                ))

    if cfg.flag_orphan_files:
        for orphan in sorted(discovered_files - referenced_paths):
            diags.append(AudioDiagnostic(orphan, "AUD006", f"Audio asset '{orphan}' is not referenced by manifest '{cfg.manifest_path}'."))

    return len(cues)


def check_audio_gate(
    root: Path,
    config: AudioGateConfig | None = None,
    *,
    extra_rules: Mapping[str, AudioRuleFn] | Sequence[AudioRuleFn] | None = None,
) -> tuple[list[AudioDiagnostic], dict[str, int]]:
    """Run AUD001..AUD006 acoustic, header, file-size, and cue-manifest checks plus custom rules."""
    cfg = config or AudioGateConfig()
    diags: list[AudioDiagnostic] = []
    discovered: set[str] = set()
    wav_checked = 0

    for base in cfg.audio_dirs:
        base_dir = root / base
        if not base_dir.is_dir():
            continue
        for path in sorted(base_dir.rglob("*")):
            if not path.is_file() or path.suffix.lower() not in AUDIO_SUFFIXES:
                continue
            rel = path.relative_to(root).as_posix()
            rel_slash = "/" + rel
            if any(seg in rel_slash for seg in cfg.skip_dir_segments):
                continue
            discovered.add(rel)
            size = path.stat().st_size
            if size == 0:
                diags.append(AudioDiagnostic(rel, "AUD001", "Audio asset file is empty (0 bytes)."))
                continue
            if size > cfg.max_file_size_bytes:
                diags.append(AudioDiagnostic(
                    rel,
                    "AUD005",
                    f"Audio asset size {size} bytes exceeds budget {cfg.max_file_size_bytes} bytes.",
                ))
                continue
            if path.suffix.lower() == ".wav":
                wav_checked += 1
                _inspect_wav(rel, path, cfg, diags)
            else:
                _inspect_compressed_header(rel, path, diags)

    cues_checked = _check_manifest(root, cfg, discovered, diags)
    custom_rules = _iter_custom_rules(extra_rules)
    for rule_fn in custom_rules:
        diags.extend(rule_fn(root, cfg))

    diags = sorted(set(diags), key=lambda d: (d.path, d.code, d.message))
    stats = {
        "audioFilesScanned": len(discovered),
        "wavFilesAnalyzed": wav_checked,
        "manifestCuesChecked": cues_checked,
        "customRulesExecuted": len(custom_rules),
    }
    return diags, stats


def cli_main(argv: list[str] | None = None) -> int:
    """CLI entrypoint for pure-stdlib audio quality and manifest validation."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path.cwd(), help="Repository root directory.")
    parser.add_argument("--audio-dir", action="append", dest="audio_dirs", default=None, help="Audio directory to scan.")
    parser.add_argument("--manifest", type=str, default=None, help="Optional relative path to audio cue manifest JSON.")
    parser.add_argument("--flag-orphans", action="store_true", help="Flag discovered audio files absent from manifest.")
    parser.add_argument("--json", action="store_true", help="Emit structured JSON output.")
    args = parser.parse_args(argv)

    cfg = AudioGateConfig(
        audio_dirs=tuple(args.audio_dirs) if args.audio_dirs else ("game/assets/audio",),
        manifest_path=args.manifest,
        flag_orphan_files=args.flag_orphans,
    )
    diags, stats = check_audio_gate(args.root.resolve(), cfg)
    if args.json:
        payload = {
            "verdict": "pass" if not diags else "fail",
            "stats": stats,
            "diagnostics": [{"path": d.path, "code": d.code, "message": d.message} for d in diags],
        }
        print(json.dumps(payload, indent=2, ensure_ascii=False))
    else:
        for d in diags:
            print(f"{d.path}:1:1: {d.code} {d.message}", file=sys.stderr)
        print(f"AudioGate: {stats['audioFilesScanned']} file(s), {stats['wavFilesAnalyzed']} WAV analyzed, {len(diags)} violation(s).")
    return 0 if not diags else 1
