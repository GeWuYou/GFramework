// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Godot.Audio;

/// <summary>
///     描述一条完整的可复现分层程序化音效配方，供 <see cref="ProceduralPcmSynth" /> 在纯托管环境中确定性渲染。
/// </summary>
public sealed class ProceduralSfxRecipe
{
    /// <summary>获取或设置总时长（秒），必须为有限正数。</summary>
    public float DurationSeconds { get; init; } = 0.18f;

    /// <summary>获取或设置确定性伪随机种子，默认 <c>0x517CC1B7u</c>。</summary>
    public uint Seed { get; init; } = 0x517CC1B7u;

    /// <summary>获取或设置目标输出峰值上限（线性 <c>(0, 0.98]</c>），默认 <c>0.85f</c>。</summary>
    public float PeakCeiling { get; init; } = 0.85f;

    /// <summary>获取或设置可选的目标归一化 RMS（线性；非正数时不按 RMS 拉伸仅限幅）。</summary>
    public float TargetRms
    {
        get; init;
    }

    /// <summary>获取或设置全局高通滤波截止频率（Hz，默认 <c>35f</c> 用于去除次声直流偏移）。</summary>
    public float GlobalHighPassHz { get; init; } = 35f;

    /// <summary>获取或设置组成该音效的声学层集合。</summary>
    public IReadOnlyList<ProceduralSfxLayer> Layers { get; init; } = [];
}
