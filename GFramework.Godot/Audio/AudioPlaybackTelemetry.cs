// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管音频播放遥测计数器：记录音效准入/拒绝、按声道组计数与并发声道峰值，用于性能监控与诊断包导出。
/// </summary>
/// <remarks>
///     <b>线程安全约定</b>：本类型非线程安全，所有记录（<see cref="RecordAdmitted" /> / <see cref="RecordRejected" />）、
///     快照捕获（<see cref="CaptureSnapshot" />）与重置（<see cref="Reset" />）操作须在 Godot 主线程或由调用方通过外部同步串行调用。
/// </remarks>
public sealed class AudioPlaybackTelemetry
{
    private readonly Dictionary<string, long> _admittedByGroup = new(StringComparer.Ordinal);

    /// <summary>获取累计准入播放总次数。</summary>
    public long TotalAdmitted
    {
        get; private set;
    }

    /// <summary>获取累计被限流、并发上限或抢占失败拒绝的次数。</summary>
    public long TotalRejected
    {
        get; private set;
    }

    /// <summary>获取观测到的峰值同时活跃声道数。</summary>
    public int PeakConcurrentVoices
    {
        get; private set;
    }

    /// <summary>记录一次准入播放与当前估算活跃声道数。</summary>
    /// <param name="voiceGroup">声道组名称。</param>
    /// <param name="activeVoices">当前活跃声道数。</param>
    public void RecordAdmitted(string voiceGroup, int activeVoices = 0)
    {
        TotalAdmitted++;
        if (activeVoices > PeakConcurrentVoices)
        {
            PeakConcurrentVoices = activeVoices;
        }

        if (!string.IsNullOrWhiteSpace(voiceGroup))
        {
            _admittedByGroup.TryGetValue(voiceGroup, out var current);
            _admittedByGroup[voiceGroup] = current + 1;
        }
    }

    /// <summary>记录一次播放请求被拒绝（限流、缺失、并发上限或空间剔除）。</summary>
    public void RecordRejected() => TotalRejected++;

    /// <summary>捕获当前遥测计数器的不可变快照。</summary>
    /// <returns>遥测快照。</returns>
    public AudioPlaybackTelemetrySnapshot CaptureSnapshot() => new(
        TotalAdmitted,
        TotalRejected,
        PeakConcurrentVoices,
        new Dictionary<string, long>(_admittedByGroup, StringComparer.Ordinal));

    /// <summary>重置所有遥测计数。</summary>
    public void Reset()
    {
        TotalAdmitted = 0;
        TotalRejected = 0;
        PeakConcurrentVoices = 0;
        _admittedByGroup.Clear();
    }
}
