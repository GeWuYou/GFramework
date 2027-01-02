# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Pure-stdlib WAV/OGG/MP3 acoustic, spectral FFT, onset, variant consistency, ledger, opt-in LUFS & manifest gate (AUD001..AUD011)."""
from __future__ import annotations

import argparse
import cmath
from collections.abc import Callable, Iterable, Mapping, Sequence
from dataclasses import dataclass
import fnmatch
import hashlib
import json
import math
from pathlib import Path
import re
import shutil
import struct
import subprocess
import sys

from . import audio_analysis

AUDIO_SUFFIXES = (".wav", ".ogg", ".mp3")
_WAVE_FORMAT_PCM = 0x0001
_WAVE_FORMAT_IEEE_FLOAT = 0x0003
_WAVE_FORMAT_EXTENSIBLE = 0xFFFE
_KSDATAFORMAT_SUBTYPE_PCM = b"\x01\x00\x00\x00\x00\x00\x10\x00\x80\x00\x00\xaa\x00\x38\x9b\x71"
_KSDATAFORMAT_SUBTYPE_IEEE_FLOAT = b"\x03\x00\x00\x00\x00\x00\x10\x00\x80\x00\x00\xaa\x00\x38\x9b\x71"
_EBUR128_INTEGRATED_RE = re.compile(r"\bI:\s*(-?\d+(?:\.\d+)?)\s*LUFS\b")
_EBUR128_PEAK_RE = re.compile(r"\bPeak:\s*(-?\d+(?:\.\d+)?)\s*dBFS\b")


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
    max_peak_linear: float = 1.0
    min_rms_dbfs: float = -60.0
    max_dc_offset: float = 0.05
    flag_orphan_files: bool = False
    skip_dir_segments: tuple[str, ...] = ("/.godot/", "/addons/", "/bin/", "/obj/")
    godot_project_dir: str = "game"
    # Optional AUD007 pure-Python FFT / acoustic craft checks (all disabled by default)
    check_spectral_quality: bool = False
    min_spectral_centroid_hz: float | None = None
    max_spectral_centroid_hz: float | None = None
    max_narrowband_ratio: float | None = None
    max_tail_click_delta: float | None = None
    max_loop_seam_rms_diff: float | None = None
    loop_path_patterns: tuple[str, ...] = ()
    # Optional AUD008 SHA-256 provenance ledger parity
    sha256_ledger_path: str | None = None
    require_all_in_ledger: bool = False
    # Optional AUD009 strictly opt-in ffmpeg EBU R128 LUFS / True Peak check
    check_ffmpeg_lufs: bool = False
    ffmpeg_bin: str = "ffmpeg"
    lufs_target_extensions: tuple[str, ...] = (".ogg", ".wav", ".mp3")
    min_integrated_lufs: float | None = None
    max_integrated_lufs: float | None = None
    max_true_peak_dbtp: float | None = None
    ffmpeg_missing_behavior: str = "skip"
    # Optional AUD010 leading-silence / attack onset latency check (disabled when max_onset_ms is None)
    max_onset_ms: float | None = None
    onset_threshold_ratio: float = 0.05
    onset_threshold_dbfs: float | None = None
    onset_skip_patterns: tuple[str, ...] = ()
    # Optional AUD011 multi-variant spectral & loudness consistency check
    check_variant_consistency: bool = False
    max_variant_centroid_ratio: float | None = 2.0
    max_variant_band_l1: float | None = 0.6
    max_variant_rms_spread_db: float | None = 6.0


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


def _decode_float_samples(frames: bytes, sample_width: int) -> list[float]:
    if sample_width == 4:
        count = len(frames) // 4
        if count == 0:
            return []
        values = struct.unpack(f"<{count}f", frames[:count * 4])
    elif sample_width == 8:
        count = len(frames) // 8
        if count == 0:
            return []
        values = struct.unpack(f"<{count}d", frames[:count * 8])
    else:
        raise ValueError(f"Unsupported IEEE float sample width: {sample_width} bytes.")

    samples = list(values)
    if any(not math.isfinite(s) for s in samples):
        raise ValueError("WAV IEEE float stream contains NaN or infinite sample values.")
    return samples


def _read_wav_stream(path: Path) -> tuple[int, int, int, int, int, bytes]:
    """Parse PCM, 32/64-bit IEEE float, and WAVE_FORMAT_EXTENSIBLE RIFF/WAVE streams."""
    blob = path.read_bytes()
    if len(blob) < 12 or blob[:4] != b"RIFF" or blob[8:12] != b"WAVE":
        raise ValueError("Missing RIFF/WAVE header.")

    fmt_chunk: bytes | None = None
    data_chunk: bytes | None = None
    pos = 12
    total = len(blob)
    while pos + 8 <= total:
        chunk_id = blob[pos:pos + 4]
        chunk_size = struct.unpack_from("<I", blob, pos + 4)[0]
        pos += 8
        if pos + chunk_size > total:
            raise ValueError(f"Truncated WAV chunk '{chunk_id.decode('ascii', errors='replace')}'.")
        payload = blob[pos:pos + chunk_size]
        pos += chunk_size + (chunk_size & 1)
        if chunk_id == b"fmt " and fmt_chunk is None:
            fmt_chunk = payload
        elif chunk_id == b"data" and data_chunk is None:
            data_chunk = payload

    if fmt_chunk is None or len(fmt_chunk) < 16:
        raise ValueError("Missing or truncated WAV 'fmt ' chunk.")
    if data_chunk is None:
        raise ValueError("Missing WAV 'data' chunk.")

    audio_format, channels, sample_rate, _byte_rate, _block_align, bits_per_sample = struct.unpack_from(
        "<HHIIHH", fmt_chunk, 0
    )
    if channels <= 0 or sample_rate <= 0:
        raise ValueError(f"Invalid WAV stream parameters: channels={channels}, sample_rate={sample_rate}.")
    if bits_per_sample <= 0 or (bits_per_sample % 8) != 0:
        raise ValueError(f"Unsupported WAV bits per sample: {bits_per_sample}.")

    effective_format = audio_format
    if audio_format == _WAVE_FORMAT_EXTENSIBLE:
        if len(fmt_chunk) < 40:
            raise ValueError("Truncated WAVE_FORMAT_EXTENSIBLE 'fmt ' chunk (expected >= 40 bytes).")
        subformat = fmt_chunk[24:40]
        if subformat == _KSDATAFORMAT_SUBTYPE_PCM:
            effective_format = _WAVE_FORMAT_PCM
        elif subformat == _KSDATAFORMAT_SUBTYPE_IEEE_FLOAT:
            effective_format = _WAVE_FORMAT_IEEE_FLOAT
        else:
            raise ValueError(f"Unsupported WAVE_FORMAT_EXTENSIBLE subformat GUID: {subformat.hex()}.")
    elif audio_format not in (_WAVE_FORMAT_PCM, _WAVE_FORMAT_IEEE_FLOAT):
        raise ValueError(f"Unsupported WAV format tag: 0x{audio_format:04x}.")

    sample_width = bits_per_sample // 8
    frame_size = channels * sample_width
    frame_count = len(data_chunk) // frame_size
    return effective_format, channels, sample_width, sample_rate, frame_count, data_chunk[:frame_count * frame_size]


def _downmix_mono(samples: list[float], channels: int) -> list[float]:
    if channels <= 1:
        return samples
    frame_count = len(samples) // channels
    inv = 1.0 / float(channels)
    return [
        sum(samples[idx * channels : (idx + 1) * channels]) * inv
        for idx in range(frame_count)
    ]


def _radix2_fft(signal: Sequence[float]) -> list[complex]:
    """Pure-Python iterative Cooley-Tukey Radix-2 FFT (power-of-two input length)."""
    n = len(signal)
    if n == 0 or (n & (n - 1)) != 0:
        raise ValueError(f"Radix-2 FFT length must be a positive power of two (got {n}).")
    bits = n.bit_length() - 1
    out: list[complex] = [0j] * n
    for idx in range(n):
        rev = 0
        x = idx
        for _ in range(bits):
            rev = (rev << 1) | (x & 1)
            x >>= 1
        out[rev] = complex(signal[idx], 0.0)
    step = 2
    while step <= n:
        half = step // 2
        w_step = cmath.exp(-2j * math.pi / step)
        for start in range(0, n, step):
            w = 1.0 + 0j
            for k in range(half):
                even = out[start + k]
                odd = w * out[start + k + half]
                out[start + k] = even + odd
                out[start + k + half] = even - odd
                w *= w_step
        step <<= 1
    return out


def compute_wav_spectral_metrics(
    mono: Sequence[float],
    sample_rate: int,
    *,
    onset_threshold_ratio: float = 0.05,
    onset_threshold_dbfs: float | None = None,
) -> dict[str, float]:
    """Compute spectral centroid (Hz), 3-band ratios, narrowband ratio, onset latency, tail click, and loop seam metrics."""
    n_samples = len(mono)
    metrics: dict[str, float] = {
        "spectral_centroid_hz": 0.0,
        "narrowband_ratio": 0.0,
        "tail_click_delta": 0.0,
        "loop_seam_rms_diff": 0.0,
        "loop_seam_jump": 0.0,
        "onset_ms": 0.0,
        "rms_dbfs": -120.0,
        "band_low_ratio": 0.0,
        "band_mid_ratio": 0.0,
        "band_high_ratio": 0.0,
    }
    if n_samples == 0 or sample_rate <= 0:
        return metrics

    rms = math.sqrt(sum(s * s for s in mono) / n_samples)
    metrics["rms_dbfs"] = 20.0 * math.log10(rms) if rms > 1e-12 else -120.0
    metrics["onset_ms"] = audio_analysis.compute_onset_ms(
        mono,
        sample_rate,
        threshold_ratio=onset_threshold_ratio,
        threshold_dbfs=onset_threshold_dbfs,
    )

    # Pick largest power-of-two window <= min(4096, n_samples), centered on peak energy
    fft_n = 1
    cap = min(4096, n_samples)
    while (fft_n << 1) <= cap:
        fft_n <<= 1
    if fft_n >= 16:
        peak_idx = max(range(n_samples), key=lambda i: abs(mono[i]))
        start = max(0, min(n_samples - fft_n, peak_idx - fft_n // 2))
        denom = float(fft_n - 1)
        windowed = [
            mono[start + i] * (0.5 - 0.5 * math.cos(2.0 * math.pi * i / denom))
            for i in range(fft_n)
        ]
        spectrum = _radix2_fft(windowed)
        half = fft_n // 2
        powers = [(spectrum[k].real * spectrum[k].real + spectrum[k].imag * spectrum[k].imag) for k in range(1, half + 1)]
        total_power = sum(powers)
        if total_power > 1e-18:
            bin_hz = sample_rate / float(fft_n)
            centroid = sum(((idx + 1) * bin_hz) * p for idx, p in enumerate(powers)) / total_power
            max_idx = max(range(len(powers)), key=lambda i: powers[i])
            band_lo = max(0, max_idx - 1)
            band_hi = min(len(powers), max_idx + 2)
            narrow_power = sum(powers[band_lo:band_hi])
            low_r, mid_r, high_r = audio_analysis.compute_three_band_ratios(powers, bin_hz)
            metrics["spectral_centroid_hz"] = centroid
            metrics["narrowband_ratio"] = narrow_power / total_power
            metrics["band_low_ratio"] = low_r
            metrics["band_mid_ratio"] = mid_r
            metrics["band_high_ratio"] = high_r

    # Tail click: peak amplitude in the final ~1ms window before EOF (detects abrupt un-faded cutoffs
    # without false-positiving on normal high-frequency carrier slope during a smooth fade-out).
    tail_win = max(2, min(n_samples, max(4, int(sample_rate * 0.001))))
    tail_slice = mono[n_samples - tail_win :]
    metrics["tail_click_delta"] = max(abs(s) for s in tail_slice)

    # Loop seam: compare head vs tail window RMS and boundary sample jump
    seam_win = max(8, min(n_samples // 4, int(sample_rate * 0.05)))
    if seam_win >= 2 and n_samples >= seam_win * 2:
        head_rms = math.sqrt(sum(s * s for s in mono[:seam_win]) / seam_win)
        tail_rms = math.sqrt(sum(s * s for s in mono[-seam_win:]) / seam_win)
        metrics["loop_seam_rms_diff"] = abs(head_rms - tail_rms)
        metrics["loop_seam_jump"] = abs(mono[0] - mono[-1])

    return metrics


def _matches_any_pattern(rel: str, patterns: tuple[str, ...]) -> bool:
    name = Path(rel).name
    return any(fnmatch.fnmatchcase(rel, pat) or fnmatch.fnmatchcase(name, pat) for pat in patterns)


def _inspect_wav_spectral(
    rel: str,
    samples: list[float],
    channels: int,
    sample_rate: int,
    rms_dbfs: float,
    cfg: AudioGateConfig,
    diags: list[AudioDiagnostic],
) -> audio_analysis.WavAcousticProfile | None:
    need_spectral = cfg.check_spectral_quality or cfg.check_variant_consistency
    need_onset = cfg.max_onset_ms is not None
    if not need_spectral and not need_onset:
        return None
    # Always compute onset latency on raw interleaved multi-channel samples so
    # anti-phase stereo effects (L = -R) never cancel out during mono downmix.
    onset_ms = audio_analysis.compute_onset_ms(
        samples,
        sample_rate,
        channels=channels,
        threshold_ratio=cfg.onset_threshold_ratio,
        threshold_dbfs=cfg.onset_threshold_dbfs,
    )
    if need_spectral:
        mono = _downmix_mono(samples, channels)
        metrics = compute_wav_spectral_metrics(
            mono,
            sample_rate,
            onset_threshold_ratio=cfg.onset_threshold_ratio,
            onset_threshold_dbfs=cfg.onset_threshold_dbfs,
        )
    else:
        metrics = {}

    if cfg.max_onset_ms is not None and not _matches_any_pattern(rel, cfg.onset_skip_patterns):
        if onset_ms > cfg.max_onset_ms:
            diags.append(AudioDiagnostic(
                rel,
                "AUD010",
                f"WAV attack onset latency {onset_ms:.1f}ms exceeds maximum {cfg.max_onset_ms:.1f}ms (leading silence).",
            ))

    if cfg.check_spectral_quality:
        centroid = metrics["spectral_centroid_hz"]
        narrow = metrics["narrowband_ratio"]
        tail_click = metrics["tail_click_delta"]
        seam_rms = metrics["loop_seam_rms_diff"]

        if cfg.min_spectral_centroid_hz is not None and centroid < cfg.min_spectral_centroid_hz:
            diags.append(AudioDiagnostic(
                rel,
                "AUD007",
                f"WAV spectral centroid {centroid:.1f}Hz is below minimum {cfg.min_spectral_centroid_hz:.1f}Hz.",
            ))
        if cfg.max_spectral_centroid_hz is not None and centroid > cfg.max_spectral_centroid_hz:
            diags.append(AudioDiagnostic(
                rel,
                "AUD007",
                f"WAV spectral centroid {centroid:.1f}Hz exceeds maximum {cfg.max_spectral_centroid_hz:.1f}Hz.",
            ))
        if cfg.max_narrowband_ratio is not None and narrow > cfg.max_narrowband_ratio:
            diags.append(AudioDiagnostic(
                rel,
                "AUD007",
                f"WAV narrowband energy ratio {narrow:.3f} exceeds maximum {cfg.max_narrowband_ratio:.3f} (piercing tonal spike).",
            ))
        if cfg.max_tail_click_delta is not None and tail_click > cfg.max_tail_click_delta:
            diags.append(AudioDiagnostic(
                rel,
                "AUD007",
                f"WAV tail click/discontinuity delta {tail_click:.4f} exceeds maximum {cfg.max_tail_click_delta:.4f}.",
            ))
        if cfg.max_loop_seam_rms_diff is not None:
            is_loop = (not cfg.loop_path_patterns) or any(
                fnmatch.fnmatchcase(rel, pat) for pat in cfg.loop_path_patterns
            )
            if is_loop and seam_rms > cfg.max_loop_seam_rms_diff:
                diags.append(AudioDiagnostic(
                    rel,
                    "AUD007",
                    f"WAV loop seam head/tail RMS diff {seam_rms:.4f} exceeds maximum {cfg.max_loop_seam_rms_diff:.4f}.",
                ))

    if not cfg.check_variant_consistency:
        return None
    return audio_analysis.WavAcousticProfile(
        path=rel,
        sample_rate=sample_rate,
        rms_dbfs=rms_dbfs,
        spectral_centroid_hz=metrics["spectral_centroid_hz"],
        band_low_ratio=metrics["band_low_ratio"],
        band_mid_ratio=metrics["band_mid_ratio"],
        band_high_ratio=metrics["band_high_ratio"],
        onset_ms=onset_ms,
    )


def _hash_file_chunked(path: Path) -> str:
    with path.open("rb") as fh:
        return hashlib.file_digest(fh, "sha256").hexdigest().lower()


def _check_sha256_ledger(
    root: Path,
    cfg: AudioGateConfig,
    discovered: set[str],
    oversized: set[str],
    diags: list[AudioDiagnostic],
) -> int:
    if not cfg.sha256_ledger_path:
        return 0
    ledger_file = root / cfg.sha256_ledger_path
    if not ledger_file.is_file():
        diags.append(AudioDiagnostic(
            cfg.sha256_ledger_path,
            "AUD008",
            f"Configured SHA-256 audio ledger not found: '{cfg.sha256_ledger_path}'.",
        ))
        return 0
    try:
        raw = json.loads(ledger_file.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        diags.append(AudioDiagnostic(cfg.sha256_ledger_path, "AUD008", f"Invalid SHA-256 ledger JSON: {exc}"))
        return 0

    expected_map: dict[str, str] = {}
    if isinstance(raw, dict):
        if isinstance(raw.get("files"), list):
            for idx, item in enumerate(raw["files"]):
                if not isinstance(item, dict) or not isinstance(item.get("path"), str) or not isinstance(item.get("sha256"), str):
                    diags.append(AudioDiagnostic(cfg.sha256_ledger_path, "AUD008", f"Ledger files[{idx}] requires string 'path' and 'sha256'."))
                    continue
                expected_map[item["path"].strip().replace("\\", "/").lstrip("/")] = item["sha256"].strip().lower()
        elif isinstance(raw.get("assets"), dict):
            for k, v in raw["assets"].items():
                if not isinstance(k, str) or not isinstance(v, str) or not v.strip():
                    diags.append(AudioDiagnostic(cfg.sha256_ledger_path, "AUD008", f"Ledger assets[{k!r}] requires a non-empty string sha256 digest."))
                    continue
                expected_map[k.strip().replace("\\", "/").lstrip("/")] = v.strip().lower()
        else:
            for k, v in raw.items():
                if not isinstance(k, str) or not isinstance(v, str) or not v.strip():
                    diags.append(AudioDiagnostic(cfg.sha256_ledger_path, "AUD008", f"Ledger entry {k!r} requires a non-empty string sha256 digest."))
                    continue
                expected_map[k.strip().replace("\\", "/").lstrip("/")] = v.strip().lower()
    else:
        diags.append(AudioDiagnostic(cfg.sha256_ledger_path, "AUD008", "SHA-256 ledger root must be a JSON object."))
        return 0

    resolved_root = root.resolve()
    for rel_path, expected_hex in sorted(expected_map.items()):
        target = (resolved_root / rel_path).resolve()
        if not target.is_relative_to(resolved_root) or not target.is_file():
            diags.append(AudioDiagnostic(rel_path, "AUD008", f"Ledger audio asset '{rel_path}' is missing on disk."))
            continue
        if rel_path in oversized:
            continue
        if target.stat().st_size > cfg.max_file_size_bytes:
            diags.append(AudioDiagnostic(
                rel_path,
                "AUD005",
                f"Audio asset size {target.stat().st_size} bytes exceeds budget {cfg.max_file_size_bytes} bytes.",
            ))
            continue
        actual_hex = _hash_file_chunked(target)
        if actual_hex != expected_hex:
            diags.append(AudioDiagnostic(
                rel_path,
                "AUD008",
                f"SHA-256 mismatch for '{rel_path}': expected {expected_hex[:12]}..., actual {actual_hex[:12]}....",
            ))

    if cfg.require_all_in_ledger:
        for unledgered in sorted(discovered - set(expected_map)):
            diags.append(AudioDiagnostic(
                unledgered,
                "AUD008",
                f"Audio asset '{unledgered}' is missing from SHA-256 ledger '{cfg.sha256_ledger_path}'.",
            ))
    return len(expected_map)


def _check_ffmpeg_lufs(
    root: Path,
    cfg: AudioGateConfig,
    discovered: set[str],
    oversized: set[str],
    diags: list[AudioDiagnostic],
    ffmpeg_runner: Callable[[list[str]], tuple[int, str]] | None = None,
) -> tuple[int, int]:
    if not cfg.check_ffmpeg_lufs:
        return 0, 0
    if ffmpeg_runner is None and shutil.which(cfg.ffmpeg_bin) is None:
        if cfg.ffmpeg_missing_behavior == "error":
            diags.append(AudioDiagnostic(
                cfg.audio_dirs[0] if cfg.audio_dirs else ".",
                "AUD009",
                f"Configured ffmpeg executable '{cfg.ffmpeg_bin}' not found on PATH for EBU R128 LUFS check.",
            ))
        return 0, 1

    exts = tuple(e.lower() if e.startswith(".") else f".{e.lower()}" for e in cfg.lufs_target_extensions)
    analyzed = 0
    for rel in sorted(discovered):
        if rel in oversized:
            continue
        path = root / rel
        if path.suffix.lower() not in exts:
            continue
        cmd = [cfg.ffmpeg_bin, "-nostats", "-i", str(path), "-af", "ebur128=peak=true", "-f", "null", "-"]
        if ffmpeg_runner is not None:
            rc, stderr_text = ffmpeg_runner(cmd)
        else:
            try:
                proc = subprocess.run(
                    cmd,
                    stdout=subprocess.PIPE,
                    stderr=subprocess.PIPE,
                    text=True,
                    encoding="utf-8",
                    errors="replace",
                    timeout=30,
                    check=False,
                )
                rc, stderr_text = proc.returncode, proc.stderr or ""
            except (OSError, subprocess.SubprocessError) as exc:
                diags.append(AudioDiagnostic(rel, "AUD009", f"ffmpeg EBU R128 invocation failed: {exc}"))
                continue
        if rc != 0:
            diags.append(AudioDiagnostic(rel, "AUD009", f"ffmpeg EBU R128 analysis failed with exit {rc}."))
            continue
        analyzed += 1
        i_matches = _EBUR128_INTEGRATED_RE.findall(stderr_text)
        p_matches = _EBUR128_PEAK_RE.findall(stderr_text)
        if not i_matches:
            diags.append(AudioDiagnostic(rel, "AUD009", "ffmpeg EBU R128 output did not include integrated loudness (I: ... LUFS)."))
            continue
        integrated = float(i_matches[-1])
        if cfg.min_integrated_lufs is not None and integrated < cfg.min_integrated_lufs:
            diags.append(AudioDiagnostic(
                rel,
                "AUD009",
                f"Integrated loudness {integrated:.1f} LUFS is below minimum {cfg.min_integrated_lufs:.1f} LUFS.",
            ))
        if cfg.max_integrated_lufs is not None and integrated > cfg.max_integrated_lufs:
            diags.append(AudioDiagnostic(
                rel,
                "AUD009",
                f"Integrated loudness {integrated:.1f} LUFS exceeds maximum {cfg.max_integrated_lufs:.1f} LUFS.",
            ))
        if cfg.max_true_peak_dbtp is not None:
            if not p_matches:
                diags.append(AudioDiagnostic(rel, "AUD009", "ffmpeg EBU R128 output did not include true peak (Peak: ... dBFS) required by max_true_peak_dbtp."))
            else:
                true_peak = float(p_matches[-1])
                if true_peak > cfg.max_true_peak_dbtp:
                    diags.append(AudioDiagnostic(
                        rel,
                        "AUD009",
                        f"True peak {true_peak:.1f} dBTP exceeds maximum {cfg.max_true_peak_dbtp:.1f} dBTP.",
                    ))
    return analyzed, 0


def _inspect_wav(
    rel: str,
    path: Path,
    cfg: AudioGateConfig,
    diags: list[AudioDiagnostic],
) -> audio_analysis.WavAcousticProfile | None:
    try:
        audio_format, channels, sample_width, sample_rate, frame_count, frames = _read_wav_stream(path)
    except (ValueError, EOFError, OSError, struct.error) as exc:
        diags.append(AudioDiagnostic(rel, "AUD001", f"Invalid or unreadable WAV file: {exc}"))
        return None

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
        if audio_format == _WAVE_FORMAT_IEEE_FLOAT:
            samples = _decode_float_samples(frames, sample_width)
        else:
            samples = _decode_pcm_samples(frames, sample_width)
    except ValueError as exc:
        diags.append(AudioDiagnostic(rel, "AUD001", str(exc)))
        return None

    if not samples:
        diags.append(AudioDiagnostic(rel, "AUD004", "WAV contains zero audio samples."))
        return None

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
    return _inspect_wav_spectral(rel, samples, channels, sample_rate, rms_dbfs, cfg, diags)


def _inspect_compressed_header(rel: str, path: Path, diags: list[AudioDiagnostic]) -> None:
    with path.open("rb") as fh:
        head = fh.read(4)
    suffix = path.suffix.lower()
    if suffix == ".ogg" and head != b"OggS":
        diags.append(AudioDiagnostic(rel, "AUD001", "OGG file does not start with 'OggS' magic header."))
    elif suffix == ".mp3" and not (head[:3] == b"ID3" or (len(head) >= 2 and head[0] == 0xFF and (head[1] & 0xE0) == 0xE0)):
        diags.append(AudioDiagnostic(rel, "AUD001", "MP3 file does not start with an ID3 tag or MPEG frame sync header."))


def _resolve_manifest_asset_path(root: Path, cfg: AudioGateConfig, raw_path: str) -> tuple[str, Path]:
    cleaned = raw_path.strip().replace("\\", "/")
    if cleaned.startswith("res://"):
        rel_asset = cleaned[len("res://"):].lstrip("/")
        godot_dir = cfg.godot_project_dir.strip().replace("\\", "/").strip("/")
        if godot_dir and godot_dir != ".":
            candidate_rel = f"{godot_dir}/{rel_asset}" if rel_asset else godot_dir
            return candidate_rel, root / candidate_rel
        return rel_asset, root / rel_asset
    rel_asset = cleaned.lstrip("/")
    return rel_asset, root / rel_asset


def _extract_entry_id(entry: dict[str, object], keys: tuple[str, ...]) -> str:
    for key in keys:
        value = entry.get(key)
        if isinstance(value, str) and value.strip():
            return value.strip()
    return ""


def _extract_entry_paths(entry: dict[str, object], field_order: tuple[str, ...]) -> list[str]:
    """Select the first non-empty path source in exact AudioCueCatalog precedence order."""
    for key in field_order:
        value = entry.get(key)
        if key == "path":
            if isinstance(value, str) and value.strip():
                return [value.strip()]
        elif isinstance(value, list):
            selected = [item.strip() for item in value if isinstance(item, str) and item.strip()]
            if selected:
                return selected
    return []


def _validate_manifest_section(
    root: Path,
    cfg: AudioGateConfig,
    section_name: str,
    entries: list[object],
    id_keys: tuple[str, ...],
    path_field_order: tuple[str, ...],
    entry_label: str,
    referenced_paths: set[str],
    diags: list[AudioDiagnostic],
    variant_groups: list[tuple[str, list[str]]] | None = None,
) -> int:
    seen_ids: set[str] = set()
    for idx, entry in enumerate(entries):
        if not isinstance(entry, dict):
            diags.append(AudioDiagnostic(
                cfg.manifest_path or "",
                "AUD006",
                f"{entry_label} entry #{idx} in '{section_name}' must be an object.",
            ))
            continue

        entry_id = _extract_entry_id(entry, id_keys)
        if not entry_id:
            expected = "' or '".join(id_keys)
            diags.append(AudioDiagnostic(
                cfg.manifest_path or "",
                "AUD006",
                f"{entry_label} entry #{idx} in '{section_name}' is missing a non-empty '{expected}'.",
            ))
        elif entry_id in seen_ids:
            diags.append(AudioDiagnostic(
                cfg.manifest_path or "",
                "AUD006",
                f"Duplicate audio {entry_label.lower()} id '{entry_id}' in '{section_name}'.",
            ))
        else:
            seen_ids.add(entry_id)

        raw_paths = _extract_entry_paths(entry, path_field_order)
        if not raw_paths:
            diags.append(AudioDiagnostic(
                cfg.manifest_path or "",
                "AUD006",
                f"{entry_label} '{entry_id or idx}' in '{section_name}' declares no 'path', 'paths', or 'variants'.",
            ))
            continue

        resolved_group_paths: list[str] = []
        for raw_p in raw_paths:
            rel_asset, resolved_asset = _resolve_manifest_asset_path(root, cfg, raw_p)
            referenced_paths.add(rel_asset)
            resolved_group_paths.append(rel_asset)
            if not resolved_asset.is_file():
                diags.append(AudioDiagnostic(
                    cfg.manifest_path or "",
                    "AUD006",
                    f"{entry_label} '{entry_id or idx}' references missing audio file '{rel_asset}'.",
                ))
        if variant_groups is not None and len(resolved_group_paths) >= 2:
            group_name = f"{section_name}.{entry_id or idx}"
            variant_groups.append((group_name, resolved_group_paths))

    return len(entries)


def _check_manifest(
    root: Path,
    cfg: AudioGateConfig,
    discovered_files: set[str],
    diags: list[AudioDiagnostic],
    variant_groups: list[tuple[str, list[str]]] | None = None,
) -> tuple[int, int]:
    if not cfg.manifest_path:
        return 0, 0
    manifest_file = root / cfg.manifest_path
    if not manifest_file.is_file():
        diags.append(AudioDiagnostic(cfg.manifest_path, "AUD006", f"Configured audio manifest not found: '{cfg.manifest_path}'."))
        return 0, 0

    try:
        raw = json.loads(manifest_file.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        diags.append(AudioDiagnostic(cfg.manifest_path, "AUD006", f"Invalid audio manifest JSON: {exc}"))
        return 0, 0

    cues_entries: list[object] = []
    bgm_entries: list[object] = []
    ambient_entries: list[object] = []

    if isinstance(raw, list):
        cues_entries = raw
    elif isinstance(raw, dict):
        has_any_section = any(section in raw for section in ("cues", "bgm", "ambient"))
        if not has_any_section:
            diags.append(AudioDiagnostic(
                cfg.manifest_path,
                "AUD006",
                "Audio manifest must contain a 'cues', 'bgm', or 'ambient' list.",
            ))
            return 0, 0

        if "cues" in raw:
            if isinstance(raw["cues"], list):
                cues_entries = raw["cues"]
            else:
                diags.append(AudioDiagnostic(cfg.manifest_path, "AUD006", "Audio manifest 'cues' must be a list."))
        if "bgm" in raw:
            if isinstance(raw["bgm"], list):
                bgm_entries = raw["bgm"]
            else:
                diags.append(AudioDiagnostic(cfg.manifest_path, "AUD006", "Audio manifest 'bgm' must be a list."))
        if "ambient" in raw:
            if isinstance(raw["ambient"], list):
                ambient_entries = raw["ambient"]
            else:
                diags.append(AudioDiagnostic(cfg.manifest_path, "AUD006", "Audio manifest 'ambient' must be a list."))
    else:
        diags.append(AudioDiagnostic(
            cfg.manifest_path,
            "AUD006",
            "Audio manifest must contain a 'cues', 'bgm', or 'ambient' list.",
        ))
        return 0, 0

    referenced_paths: set[str] = set()
    cues_checked = _validate_manifest_section(
        root,
        cfg,
        "cues",
        cues_entries,
        ("cueId", "id"),
        ("variants", "paths", "path"),
        "Cue",
        referenced_paths,
        diags,
        variant_groups=variant_groups,
    )
    bgm_checked = _validate_manifest_section(
        root,
        cfg,
        "bgm",
        bgm_entries,
        ("trackId", "id", "cueId"),
        ("paths", "variants", "path"),
        "Track",
        referenced_paths,
        diags,
        variant_groups=variant_groups,
    )
    ambient_checked = _validate_manifest_section(
        root,
        cfg,
        "ambient",
        ambient_entries,
        ("trackId", "id", "cueId"),
        ("paths", "variants", "path"),
        "Track",
        referenced_paths,
        diags,
        variant_groups=variant_groups,
    )

    if cfg.flag_orphan_files:
        for orphan in sorted(discovered_files - referenced_paths):
            diags.append(AudioDiagnostic(orphan, "AUD006", f"Audio asset '{orphan}' is not referenced by manifest '{cfg.manifest_path}'."))

    return cues_checked, bgm_checked + ambient_checked


def check_audio_gate(
    root: Path,
    config: AudioGateConfig | None = None,
    *,
    extra_rules: Mapping[str, AudioRuleFn] | Sequence[AudioRuleFn] | None = None,
    ffmpeg_runner: Callable[[list[str]], tuple[int, str]] | None = None,
) -> tuple[list[AudioDiagnostic], dict[str, int]]:
    """Run AUD001..AUD011 acoustic, spectral FFT, onset, variant consistency, ledger, opt-in LUFS, and manifest checks plus custom rules."""
    cfg = config or AudioGateConfig()
    diags: list[AudioDiagnostic] = []
    discovered: set[str] = set()
    oversized: set[str] = set()
    wav_profiles: dict[str, audio_analysis.WavAcousticProfile] = {}
    manifest_variant_groups: list[tuple[str, list[str]]] = []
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
                oversized.add(rel)
                diags.append(AudioDiagnostic(
                    rel,
                    "AUD005",
                    f"Audio asset size {size} bytes exceeds budget {cfg.max_file_size_bytes} bytes.",
                ))
                continue
            if path.suffix.lower() == ".wav":
                wav_checked += 1
                profile = _inspect_wav(rel, path, cfg, diags)
                if profile is not None:
                    wav_profiles[rel] = profile
            else:
                _inspect_compressed_header(rel, path, diags)

    cues_checked, tracks_checked = _check_manifest(
        root,
        cfg,
        discovered,
        diags,
        variant_groups=manifest_variant_groups,
    )
    variant_groups_checked = 0
    if cfg.check_variant_consistency and wav_profiles:
        groups = audio_analysis.collect_variant_groups(wav_profiles, manifest_variant_groups)
        variant_groups_checked = len(groups)
        for v_path, v_msg in audio_analysis.evaluate_variant_consistency(
            groups,
            max_centroid_ratio=cfg.max_variant_centroid_ratio,
            max_band_l1=cfg.max_variant_band_l1,
            max_rms_spread_db=cfg.max_variant_rms_spread_db,
        ):
            diags.append(AudioDiagnostic(v_path, "AUD011", v_msg))

    ledger_checked = _check_sha256_ledger(root, cfg, discovered, oversized, diags)
    lufs_analyzed, ffmpeg_skipped = _check_ffmpeg_lufs(root, cfg, discovered, oversized, diags, ffmpeg_runner=ffmpeg_runner)
    custom_rules = _iter_custom_rules(extra_rules)
    for rule_fn in custom_rules:
        diags.extend(rule_fn(root, cfg))

    diags = sorted(set(diags), key=lambda d: (d.path, d.code, d.message))
    stats = {
        "audioFilesScanned": len(discovered),
        "wavFilesAnalyzed": wav_checked,
        "manifestCuesChecked": cues_checked,
        "manifestTracksChecked": tracks_checked,
        "ledgerEntriesChecked": ledger_checked,
        "lufsFilesAnalyzed": lufs_analyzed,
        "ffmpegSkipped": ffmpeg_skipped,
        "customRulesExecuted": len(custom_rules),
        "variantGroupsChecked": variant_groups_checked,
    }
    return diags, stats


def cli_main(argv: list[str] | None = None) -> int:
    """CLI entrypoint for pure-stdlib audio quality and manifest validation."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path.cwd(), help="Repository root directory.")
    parser.add_argument("--audio-dir", action="append", dest="audio_dirs", default=None, help="Audio directory to scan.")
    parser.add_argument("--godot-project-dir", type=str, default="game", help="Godot project directory for res:// resolution.")
    parser.add_argument("--manifest", type=str, default=None, help="Optional relative path to audio cue manifest JSON.")
    parser.add_argument("--flag-orphans", action="store_true", help="Flag discovered audio files absent from manifest.")
    parser.add_argument("--max-onset-ms", type=float, default=None, help="Maximum allowed WAV attack onset latency in milliseconds (AUD010).")
    parser.add_argument("--onset-threshold-ratio", type=float, default=0.05, help="Peak amplitude ratio for onset detection (default: 0.05).")
    parser.add_argument("--onset-threshold-dbfs", type=float, default=None, help="Absolute dBFS threshold for onset detection (overrides ratio).")
    parser.add_argument("--onset-skip-pattern", action="append", dest="onset_skip_patterns", default=None, help="Glob pattern(s) skipped from AUD010 onset checks.")
    parser.add_argument("--check-variant-consistency", action="store_true", help="Enable AUD011 multi-variant spectral and loudness consistency checks.")
    parser.add_argument("--max-variant-centroid-ratio", type=float, default=2.0, help="Max allowed spectral centroid ratio across sibling variants (default: 2.0).")
    parser.add_argument("--max-variant-band-l1", type=float, default=0.6, help="Max allowed 3-band spectral L1 distance across sibling variants (default: 0.6).")
    parser.add_argument("--max-variant-rms-spread-db", type=float, default=6.0, help="Max allowed RMS dBFS deviation across sibling variants (default: 6.0).")
    parser.add_argument("--json", action="store_true", help="Emit structured JSON output.")
    args = parser.parse_args(argv)

    cfg = AudioGateConfig(
        audio_dirs=tuple(args.audio_dirs) if args.audio_dirs else ("game/assets/audio",),
        godot_project_dir=args.godot_project_dir,
        manifest_path=args.manifest,
        flag_orphan_files=args.flag_orphans,
        max_onset_ms=args.max_onset_ms,
        onset_threshold_ratio=args.onset_threshold_ratio,
        onset_threshold_dbfs=args.onset_threshold_dbfs,
        onset_skip_patterns=tuple(args.onset_skip_patterns or ()),
        check_variant_consistency=args.check_variant_consistency,
        max_variant_centroid_ratio=args.max_variant_centroid_ratio,
        max_variant_band_l1=args.max_variant_band_l1,
        max_variant_rms_spread_db=args.max_variant_rms_spread_db,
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
