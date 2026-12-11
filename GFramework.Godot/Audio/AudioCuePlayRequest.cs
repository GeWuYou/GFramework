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
    string? BusOverride = null);
