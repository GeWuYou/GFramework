// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     配置 2D 空间声像与距离衰减计算参数。
/// </summary>
public sealed class AudioSpatialOptions
{
    /// <summary>获取或设置不产生距离衰减的参考半径（世界单位），默认 <c>240f</c>。</summary>
    public float ReferenceDistance { get; init; } = 240f;

    /// <summary>获取或设置达到最大衰减的距离上限（世界单位），默认 <c>1600f</c>。</summary>
    public float MaxDistance { get; init; } = 1600f;

    /// <summary>获取或设置在 <see cref="MaxDistance" /> 处的最大分贝衰减幅度（正值 dB），默认 <c>14f</c>。</summary>
    public float MaxAttenuationDb { get; init; } = 14f;

    /// <summary>获取或设置对应满左/满右声像的水平半宽距离（世界单位），默认 <c>800f</c>。</summary>
    public float PanHalfWidth { get; init; } = 800f;

    /// <summary>获取或设置超过 <see cref="MaxDistance" /> 后是否标记为不可听见以跳过播放。</summary>
    public bool CullBeyondMaxDistance
    {
        get; init;
    }
}
