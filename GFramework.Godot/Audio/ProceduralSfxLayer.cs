// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Godot.Audio;

/// <summary>
///     描述程序化音效中的一个独立声学层（起音、主体、低频配重或尾音）。
/// </summary>
public sealed class ProceduralSfxLayer
{
    /// <summary>获取或设置该层的波形或发声模式。</summary>
    public ProceduralWaveform Waveform { get; init; } = ProceduralWaveform.Sine;

    /// <summary>获取或设置层起始延迟（秒），默认 <c>0f</c>。</summary>
    public float DelaySeconds
    {
        get; init;
    }

    /// <summary>获取或设置层持续时长（秒）；非正数时自动填充至配方剩余时长。</summary>
    public float DurationSeconds
    {
        get; init;
    }

    /// <summary>获取或设置层线性增益权重，默认 <c>0.5f</c>。</summary>
    public float Gain { get; init; } = 0.5f;

    /// <summary>获取或设置层立体声声像位置（<c>-1f</c> 全左，<c>0f</c> 居中，<c>+1f</c> 全右，默认 <c>0f</c>）。</summary>
    public float Pan
    {
        get; init;
    }

    /// <summary>获取或设置起始频率（Hz），默认 <c>440f</c>。</summary>
    public float StartFrequencyHz { get; init; } = 440f;

    /// <summary>获取或设置结束频率（Hz）；非正数时保持 <see cref="StartFrequencyHz" />。</summary>
    public float EndFrequencyHz
    {
        get; init;
    }

    /// <summary>获取或设置 FM 调制器频率（Hz）；非正数时取载波频率的 1.5 倍。</summary>
    public float ModulatorFrequencyHz
    {
        get; init;
    }

    /// <summary>获取或设置 FM 调制深度指数，默认 <c>2.5f</c>。</summary>
    public float ModulationIndex { get; init; } = 2.5f;

    /// <summary>获取或设置起音包络时长（秒），默认 <c>0.004f</c>。</summary>
    public float AttackSeconds { get; init; } = 0.004f;

    /// <summary>获取或设置指数衰减时长（秒），默认 <c>0.09f</c>。</summary>
    public float DecaySeconds { get; init; } = 0.09f;

    /// <summary>获取或设置持续电平比例（<c>0..1</c>），默认 <c>0f</c>（纯冲击衰减）。</summary>
    public float SustainLevel
    {
        get; init;
    }

    /// <summary>获取或设置释音包络时长（秒），默认 <c>0.02f</c>。</summary>
    public float ReleaseSeconds { get; init; } = 0.02f;

    /// <summary>获取或设置可选二阶 Biquad 滤波器类型。</summary>
    public ProceduralFilterType FilterType { get; init; } = ProceduralFilterType.None;

    /// <summary>获取或设置滤波器截止或中心频率（Hz），默认 <c>2000f</c>。</summary>
    public float FilterFrequencyHz { get; init; } = 2000f;

    /// <summary>获取或设置滤波器品质因数 Q，默认 <c>0.707f</c>。</summary>
    public float FilterQ { get; init; } = 0.707f;

    /// <summary>获取或设置拨弦阻尼系数（<c>0.85..0.999</c>），默认 <c>0.985f</c>。</summary>
    public float PluckDamping { get; init; } = 0.985f;

    /// <summary>获取或设置模态敲击分音列表（当 <see cref="Waveform" /> 为 <see cref="ProceduralWaveform.Modal" /> 时使用）。</summary>
    public IReadOnlyList<ModalPartial> ModalPartials { get; init; } = [];
}
