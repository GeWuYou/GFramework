// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     音频播放遥测不可变快照：汇总累计准入次数、被限流/拒绝次数、峰值并发声道数与按组统计。
/// </summary>
/// <param name="TotalAdmitted">累计准入播放总次数。</param>
/// <param name="TotalRejected">累计因限流、并发上限或槽满被拒绝的次数。</param>
/// <param name="PeakConcurrentVoices">观测到的同时活跃声道峰值。</param>
/// <param name="AdmittedByGroup">按声道组名称汇总的累计准入次数。</param>
public sealed record AudioPlaybackTelemetrySnapshot(
    long TotalAdmitted,
    long TotalRejected,
    int PeakConcurrentVoices,
    IReadOnlyDictionary<string, long> AdmittedByGroup);
