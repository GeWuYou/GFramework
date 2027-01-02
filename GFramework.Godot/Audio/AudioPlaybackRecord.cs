// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Audio;

/// <summary>
///     单条有界音频播放历史记录，用于回放诊断、限流审计与自动化集成测试断言。
/// </summary>
/// <param name="Sequence">单调递增记录序列号（从 1 开始）。</param>
/// <param name="TimestampMsec">记录时刻的单调毫秒时间戳。</param>
/// <param name="CueId">音效标识键。</param>
/// <param name="VoiceGroup">命中的声道组名称。</param>
/// <param name="ChannelIndex">分配到的声道槽索引；未准入时为 <c>-1</c>。</param>
/// <param name="EffectiveGainDb">实际生效分贝增益（dB）。</param>
/// <param name="PitchScale">实际生效音高倍率。</param>
/// <param name="Pan">归一化立体声声像偏移（<c>-1..+1</c>）。</param>
/// <param name="IsSpatial2D">是否使用 2D 空间声道派发。</param>
/// <param name="PlaybackSuppressed">是否因无头/静音抑制了硬件输出。</param>
/// <param name="Admitted">是否通过限流与声道准入。</param>
/// <param name="OutcomeReason">可选结果说明标签（如 <c>"admitted"</c>、<c>"rejected"</c>、<c>"spatial_culled"</c>、<c>"frame_deduplicated"</c>）。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct AudioPlaybackRecord(
    long Sequence,
    ulong TimestampMsec,
    string CueId,
    string VoiceGroup,
    int ChannelIndex,
    float EffectiveGainDb,
    float PitchScale,
    float Pan,
    bool IsSpatial2D,
    bool PlaybackSuppressed,
    bool Admitted,
    string? OutcomeReason = null)
{
    /// <summary>获取可选目标音频总线名称（如 <c>"SFX"</c>、<c>"UI"</c>）。</summary>
    public string? Bus
    {
        get;
        init;
    }

    /// <summary>获取可选请求优先级（数值越高抢占优先级越高）。</summary>
    public int Priority
    {
        get;
        init;
    }

    /// <summary>获取可选调用方诊断或分类标签（如 <c>"preview"</c>、<c>"spatial2d"</c>）。</summary>
    public string? Tag
    {
        get;
        init;
    }
}
