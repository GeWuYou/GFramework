# Copyright (c) 2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Pure-stdlib WAV onset latency and multi-variant spectral consistency analysis helpers."""
from __future__ import annotations

from collections.abc import Mapping, Sequence
from dataclasses import dataclass
from pathlib import PurePosixPath
import re
import statistics

_VARIANT_STEM_RE = re.compile(r"^(?P<base>.+?)[_-](?:v|var)?(?P<idx>\d{1,3})$", re.IGNORECASE)


@dataclass(frozen=True)
class WavAcousticProfile:
    """Summary acoustic fingerprint for a single analyzed WAV asset."""

    path: str
    sample_rate: int
    rms_dbfs: float
    spectral_centroid_hz: float
    band_low_ratio: float
    band_mid_ratio: float
    band_high_ratio: float
    onset_ms: float


def compute_onset_ms(
    samples: Sequence[float],
    sample_rate: int,
    *,
    channels: int = 1,
    threshold_ratio: float = 0.05,
    threshold_dbfs: float | None = None,
) -> float:
    """Return attack onset latency (leading silence before signal onset) in milliseconds.

    For multi-channel interleaved PCM (``channels > 1``), computes the per-frame peak amplitude
    across channels (``max(abs(ch))``) rather than a signed mono average so anti-phase stereo
    signals (e.g. ``L = -R``) never cancel out to false silence.

    When ``threshold_dbfs`` is provided, onset triggers at the first frame with amplitude
    ``>= 10 ** (threshold_dbfs / 20)``. Otherwise it triggers relative to the file's peak
    amplitude at ``peak * threshold_ratio`` (default 5% / -26 dB below peak).
    """
    n_samples = len(samples)
    if n_samples == 0 or sample_rate <= 0:
        return 0.0

    ch = max(1, int(channels))
    if ch == 1:
        frame_amps: Sequence[float] = [abs(s) for s in samples]
    else:
        frame_count = n_samples // ch
        if frame_count == 0:
            return 0.0
        if ch == 2:
            frame_amps = [
                a if (a := abs(samples[i])) >= (b := abs(samples[i + 1])) else b
                for i in range(0, frame_count * 2, 2)
            ]
        else:
            frame_amps = [
                max(abs(samples[base + c]) for c in range(ch))
                for base in range(0, frame_count * ch, ch)
            ]

    n_frames = len(frame_amps)
    if threshold_dbfs is not None:
        threshold = 10.0 ** (threshold_dbfs / 20.0)
    else:
        peak = max(frame_amps)
        if peak <= 1e-12:
            return (n_frames / float(sample_rate)) * 1000.0
        clamped_ratio = max(0.0, min(1.0, threshold_ratio))
        threshold = peak * clamped_ratio

    for idx, amp in enumerate(frame_amps):
        if amp >= threshold:
            return (idx / float(sample_rate)) * 1000.0
    return (n_frames / float(sample_rate)) * 1000.0


def compute_three_band_ratios(
    powers: Sequence[float],
    bin_hz: float,
    *,
    low_cutoff_hz: float = 500.0,
    high_cutoff_hz: float = 2500.0,
) -> tuple[float, float, float]:
    """Compute normalized ``(low, mid, high)`` spectral energy ratios from FFT bin powers (bins 1..N/2)."""
    if not powers or bin_hz <= 0.0:
        return 0.0, 0.0, 0.0
    low_p = 0.0
    mid_p = 0.0
    high_p = 0.0
    for idx, p in enumerate(powers):
        freq = (idx + 1) * bin_hz
        if freq < low_cutoff_hz:
            low_p += p
        elif freq < high_cutoff_hz:
            mid_p += p
        else:
            high_p += p
    total = low_p + mid_p + high_p
    if total <= 1e-18:
        return 0.0, 0.0, 0.0
    return low_p / total, mid_p / total, high_p / total


def extract_variant_group_key(rel_path: str) -> str | None:
    """Derive a directory-scoped variant group key for numbered stems (e.g. ``hit_01.wav``, ``hit_v2.wav``)."""
    posix = PurePosixPath(rel_path.replace("\\", "/"))
    match = _VARIANT_STEM_RE.match(posix.stem)
    if not match:
        return None
    base = match.group("base").strip("_-").lower()
    if not base:
        return None
    parent = posix.parent.as_posix()
    return f"{parent}/{base}" if parent and parent != "." else base


def collect_variant_groups(
    profiles: Mapping[str, WavAcousticProfile],
    manifest_groups: Sequence[tuple[str, Sequence[str]]] = (),
) -> list[tuple[str, list[WavAcousticProfile]]]:
    """Group analyzed WAV profiles by manifest cue variants first, then by numbered filename stems."""
    groups: list[tuple[str, list[WavAcousticProfile]]] = []
    manifest_grouped: set[str] = set()

    for group_id, rel_paths in manifest_groups:
        seen_in_group: set[str] = set()
        members: list[WavAcousticProfile] = []
        for rel in rel_paths:
            if rel in seen_in_group:
                continue
            prof = profiles.get(rel)
            if prof is not None:
                seen_in_group.add(rel)
                members.append(prof)
        if len(members) >= 2:
            members.sort(key=lambda p: p.path)
            groups.append((f"manifest:{group_id}", members))
            manifest_grouped.update(m.path for m in members)

    stem_buckets: dict[str, list[WavAcousticProfile]] = {}
    for rel, prof in sorted(profiles.items()):
        if rel in manifest_grouped:
            continue
        key = extract_variant_group_key(rel)
        if key is not None:
            stem_buckets.setdefault(key, []).append(prof)

    for key in sorted(stem_buckets):
        members = stem_buckets[key]
        if len(members) >= 2:
            groups.append((f"stem:{key}", members))

    return groups


def _band_l1(a: tuple[float, float, float], b: tuple[float, float, float]) -> float:
    return abs(a[0] - b[0]) + abs(a[1] - b[1]) + abs(a[2] - b[2])


def evaluate_variant_consistency(
    groups: Sequence[tuple[str, Sequence[WavAcousticProfile]]],
    *,
    max_centroid_ratio: float | None = 2.0,
    max_band_l1: float | None = 0.6,
    max_rms_spread_db: float | None = 6.0,
) -> list[tuple[str, str]]:
    """Compare sibling variants within each group and return ``(path, message)`` outlier diagnostics."""
    findings: list[tuple[str, str]] = []
    for group_label, raw_members in groups:
        members = sorted(raw_members, key=lambda m: m.path)
        if len(members) < 2:
            continue

        # 1. Spectral centroid ratio consistency
        if max_centroid_ratio is not None and max_centroid_ratio > 0.0:
            valid = [m for m in members if m.spectral_centroid_hz > 1e-6]
            if len(valid) == 2:
                a, b = valid
                lo = min(a.spectral_centroid_hz, b.spectral_centroid_hz)
                hi = max(a.spectral_centroid_hz, b.spectral_centroid_hz)
                ratio = hi / lo
                if ratio > max_centroid_ratio:
                    findings.append((
                        b.path,
                        f"Variant group '{group_label}' spectral centroid mismatch: '{a.path}' "
                        f"({a.spectral_centroid_hz:.1f}Hz) vs '{b.path}' ({b.spectral_centroid_hz:.1f}Hz), "
                        f"ratio {ratio:.2f}x exceeds maximum {max_centroid_ratio:.2f}x.",
                    ))
            elif len(valid) >= 3:
                med = statistics.median(m.spectral_centroid_hz for m in valid)
                for m in valid:
                    ratio = max(m.spectral_centroid_hz, med) / min(m.spectral_centroid_hz, med)
                    if ratio > max_centroid_ratio:
                        findings.append((
                            m.path,
                            f"Variant group '{group_label}' spectral centroid outlier: {m.spectral_centroid_hz:.1f}Hz "
                            f"vs group median {med:.1f}Hz (ratio {ratio:.2f}x exceeds maximum {max_centroid_ratio:.2f}x).",
                        ))

        # 2. 3-band spectral energy distribution consistency (L1 distance in [0, 2])
        if max_band_l1 is not None and max_band_l1 > 0.0:
            valid_b = [m for m in members if (m.band_low_ratio + m.band_mid_ratio + m.band_high_ratio) > 0.5]
            if len(valid_b) == 2:
                a, b = valid_b
                dist = _band_l1(
                    (a.band_low_ratio, a.band_mid_ratio, a.band_high_ratio),
                    (b.band_low_ratio, b.band_mid_ratio, b.band_high_ratio),
                )
                if dist > max_band_l1:
                    findings.append((
                        b.path,
                        f"Variant group '{group_label}' spectral band balance mismatch: '{a.path}' vs '{b.path}', "
                        f"3-band L1 distance {dist:.3f} exceeds maximum {max_band_l1:.3f}.",
                    ))
            elif len(valid_b) >= 3:
                raw_med = (
                    statistics.median(m.band_low_ratio for m in valid_b),
                    statistics.median(m.band_mid_ratio for m in valid_b),
                    statistics.median(m.band_high_ratio for m in valid_b),
                )
                med_sum = sum(raw_med)
                ref = (raw_med[0] / med_sum, raw_med[1] / med_sum, raw_med[2] / med_sum) if med_sum > 1e-12 else raw_med
                for m in valid_b:
                    dist = _band_l1((m.band_low_ratio, m.band_mid_ratio, m.band_high_ratio), ref)
                    if dist > max_band_l1:
                        findings.append((
                            m.path,
                            f"Variant group '{group_label}' spectral band balance outlier: 3-band L1 distance "
                            f"{dist:.3f} from group median exceeds maximum {max_band_l1:.3f}.",
                        ))

        # 3. RMS loudness consistency (dBFS)
        if max_rms_spread_db is not None and max_rms_spread_db > 0.0:
            if len(members) == 2:
                a, b = members
                diff = abs(a.rms_dbfs - b.rms_dbfs)
                if diff > max_rms_spread_db:
                    findings.append((
                        b.path,
                        f"Variant group '{group_label}' RMS loudness mismatch: '{a.path}' ({a.rms_dbfs:.1f} dBFS) "
                        f"vs '{b.path}' ({b.rms_dbfs:.1f} dBFS), diff {diff:.1f} dB exceeds maximum {max_rms_spread_db:.1f} dB.",
                    ))
            else:
                med_rms = statistics.median(m.rms_dbfs for m in members)
                for m in members:
                    diff = abs(m.rms_dbfs - med_rms)
                    if diff > max_rms_spread_db:
                        findings.append((
                            m.path,
                            f"Variant group '{group_label}' RMS loudness outlier: {m.rms_dbfs:.1f} dBFS "
                            f"vs group median {med_rms:.1f} dBFS (diff {diff:.1f} dB exceeds maximum {max_rms_spread_db:.1f} dB).",
                        ))

    return findings
