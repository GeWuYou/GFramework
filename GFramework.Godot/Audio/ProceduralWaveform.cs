// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     程序化分层合成器支持的振荡或物理发声类型。
/// </summary>
public enum ProceduralWaveform
{
    /// <summary>正弦波。</summary>
    Sine,

    /// <summary>带 PolyBLEP 抗混叠的方波。</summary>
    Square,

    /// <summary>带 PolyBLEP 抗混叠的锯齿波。</summary>
    Saw,

    /// <summary>三角波。</summary>
    Triangle,

    /// <summary>确定性白噪声。</summary>
    Noise,

    /// <summary>双算子频率调制（FM）合成。</summary>
    Fm,

    /// <summary>模态敲击共振体（多谐波指数衰减，适合金属、石材与木质打击）。</summary>
    Modal,

    /// <summary>Karplus-Strong 拨弦波导合成。</summary>
    Pluck,
}
