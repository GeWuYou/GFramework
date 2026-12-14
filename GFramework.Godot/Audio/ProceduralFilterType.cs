// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     二阶 Biquad 滤波器类型。
/// </summary>
public enum ProceduralFilterType
{
    /// <summary>禁用滤波。</summary>
    None,

    /// <summary>低通滤波。</summary>
    LowPass,

    /// <summary>高通滤波。</summary>
    HighPass,

    /// <summary>带通滤波。</summary>
    BandPass,
}
