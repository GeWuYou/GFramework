// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     描述一次音效播放请求及其声道组归属、优先级、限流间隔、增益偏移与音高抖动参数。
/// </summary>
/// <param name="CueId">音效资源标识键。</param>
/// <param name="VoiceGroup">目标声道组名称，默认 <see cref="AudioVoiceGroups.Interface" />。</param>
/// <param name="Priority">同组全忙时的抢占优先级；值越大越不易被抢占。</param>
/// <param name="MinIntervalMsec">同一 <paramref name="CueId" /> 两次播放之间的最小限流间隔（毫秒）。</param>
/// <param name="GainDb">附加分贝增益偏移（dB）。</param>
/// <param name="PitchJitter">音高对称抖动幅度（例如 <c>0.07f</c> 表示 <c>[0.93, 1.07]</c>）。</param>
/// <param name="BusOverride">可选的单次播放音频总线覆写；为空时使用声道组默认总线。</param>
public readonly record struct AudioCuePlayRequest(
    string CueId,
    string VoiceGroup = AudioVoiceGroups.Interface,
    int Priority = 0,
    ulong MinIntervalMsec = 0,
    float GainDb = 0f,
    float PitchJitter = 0f,
    string? BusOverride = null)
{
    /// <summary>
    ///     可选的分贝增益对称随机抖动幅度（例如 <c>1.2f</c> 表示 <c>[-1.2, +1.2]</c> dB）；默认 <c>0f</c> 不抖动。
    /// </summary>
    public float VolumeJitterDb
    {
        get; init;
    }

    /// <summary>
    ///     可选的同声道组内相同 <see cref="CueId" /> 并发播放上限；小于等于 <c>0</c> 表示不限制。
    /// </summary>
    public int MaxConcurrentSameCue
    {
        get; init;
    }

    /// <summary>
    ///     可选的归一化立体声声像偏移（<c>-1</c> 最左，<c>0</c> 居中，<c>+1</c> 最右）；默认 <c>0f</c>。
    /// </summary>
    public float Pan
    {
        get; init;
    }

    /// <summary>
    ///     可选的加性音高倍率偏移（默认 <c>0f</c> 表示基准音高 <c>1.0f</c>；例如 <c>+0.15f</c> 表示中心音高 <c>1.15f</c>，
    ///     在叠加 <see cref="PitchJitter" /> 后钳制不低于 <c>0.05f</c>）。
    /// </summary>
    public float PitchScaleBias
    {
        get; init;
    }

    /// <summary>
    ///     可选的调用方诊断或分类标签（例如 <c>"preview"</c>），将随请求保留至帧批派发并写入播放历史记录。
    /// </summary>
    public string? Tag
    {
        get; init;
    }
}
