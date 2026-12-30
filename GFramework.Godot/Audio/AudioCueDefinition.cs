// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Godot.Audio;

/// <summary>
///     描述清单中单条音效的变体资源路径、默认播放策略与可选程序化回退配方。
/// </summary>
public sealed class AudioCueDefinition
{
    /// <summary>获取或设置音效唯一标识键。</summary>
    public string CueId { get; init; } = string.Empty;

    /// <summary>获取或设置可选语义分类标签（如 <c>explosion</c>、<c>impact</c>、<c>ui</c>）。</summary>
    public string Category { get; init; } = "impact";

    /// <summary>获取或设置是否为循环音轨。</summary>
    public bool Loop
    {
        get; init;
    }

    /// <summary>获取或设置候选音频变体资源路径列表（如 <c>res://...</c>）。</summary>
    public IReadOnlyList<string> VariantPaths { get; init; } = [];

    /// <summary>获取或设置默认目标声道组名称，默认 <see cref="AudioVoiceGroups.Combat" />。</summary>
    public string VoiceGroup { get; init; } = AudioVoiceGroups.Combat;

    /// <summary>获取或设置默认抢占优先级。</summary>
    public int Priority
    {
        get; init;
    }

    /// <summary>获取或设置默认最小限流间隔（毫秒）。</summary>
    public ulong MinIntervalMsec
    {
        get; init;
    }

    /// <summary>获取或设置默认同音效并发播放上限（小于等于 0 表示不限制）。</summary>
    public int MaxConcurrentSameCue
    {
        get; init;
    }

    /// <summary>获取或设置默认分贝增益偏移（dB）。</summary>
    public float GainDb
    {
        get; init;
    }

    /// <summary>获取或设置默认音高对称抖动幅度。</summary>
    public float PitchJitter
    {
        get; init;
    }

    /// <summary>获取或设置默认加性音高倍率偏移（默认 <c>0f</c> 表示基准 <c>1.0f</c>，例如 <c>+0.15f</c> 表示中心音高 <c>1.15f</c>）。</summary>
    public float PitchScaleBias
    {
        get; init;
    }

    /// <summary>获取或设置默认分贝增益对称抖动幅度（dB）。</summary>
    public float VolumeJitterDb
    {
        get; init;
    }

    /// <summary>获取或设置可选默认音频总线覆写。</summary>
    public string? BusOverride
    {
        get; init;
    }

    /// <summary>获取或设置当所有外部变体文件缺失时的可选程序化合成回退配方。</summary>
    public ProceduralSfxRecipe? FallbackRecipe
    {
        get; init;
    }
}
