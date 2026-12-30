// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Godot.Audio;

/// <summary>
///     描述清单中 <c>bgm</c> 或 <c>ambient</c> 分区的单条背景音轨定义（候选资源路径、循环策略、默认增益与总线覆写）。
/// </summary>
public sealed class AudioTrackDefinition
{
    /// <summary>获取或设置音轨唯一标识键。</summary>
    public string TrackId { get; init; } = string.Empty;

    /// <summary>获取或设置按优先级排列的候选资源路径列表（如 <c>res://...</c>）。</summary>
    public IReadOnlyList<string> Paths { get; init; } = [];

    /// <summary>获取或设置是否启用循环播放（BGM 与环境音默认 <see langword="true" />）。</summary>
    public bool Loop { get; init; } = true;

    /// <summary>获取或设置默认稳态分贝增益偏移（dB）。</summary>
    public float GainDb
    {
        get; init;
    }

    /// <summary>获取或设置可选默认音频总线覆写。</summary>
    public string? BusOverride
    {
        get; init;
    }
}
