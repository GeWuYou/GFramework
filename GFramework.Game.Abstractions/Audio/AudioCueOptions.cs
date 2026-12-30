// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Audio;

/// <summary>
///     引擎无关的音效播放覆写选项，用于在不依赖具体引擎类型的前提下从领域或玩法层传递声道组、限流、增益与声像参数。
/// </summary>
public sealed class AudioCueOptions
{
    /// <summary>
    ///     获取或设置目标声道组名称；为空时使用服务端或音效清单的默认声道组。
    /// </summary>
    public string? VoiceGroup
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置抢占优先级覆写；为空时使用音效清单或默认优先级。
    /// </summary>
    public int? Priority
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置同一音效的最小限流间隔覆写（毫秒）；为空时使用清单默认值。
    /// </summary>
    public ulong? MinIntervalMsec
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置同一音效在同声道组内的最大并发上限覆写；为空时使用清单默认值。
    /// </summary>
    public int? MaxConcurrentSameCue
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置附加分贝增益偏移（dB），默认 <c>0f</c>。
    /// </summary>
    public float GainDb
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置音高对称抖动幅度覆写；为空时使用清单默认值。
    /// </summary>
    public float? PitchJitter
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置分贝增益对称抖动幅度覆写；为空时使用清单默认值。
    /// </summary>
    public float? VolumeJitterDb
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置音频总线覆写；为空时使用清单或声道组默认总线。
    /// </summary>
    public string? BusOverride
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置可选立体声声像位置（<c>-1</c> 最左，<c>0</c> 居中，<c>+1</c> 最右），默认 <c>0f</c>。
    /// </summary>
    public float Pan
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置附加加性音高倍率偏移（例如 <c>+0.15f</c> 表示在基准 <c>1.0</c> 音高上额外提升 15%），默认 <c>0f</c>。
    /// </summary>
    public float PitchScaleBias
    {
        get; set;
    }
}
