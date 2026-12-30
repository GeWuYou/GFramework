// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Camera;

/// <summary>
///     用于配置 <see cref="GodotTopDownCamera2D" /> 输入抑制规则的键盘修饰键位标志集合。
/// </summary>
[Flags]
public enum CameraInputModifiers
{
    /// <summary>不抑制任何修饰键组合（默认）。</summary>
    None = 0,

    /// <summary>按下 <see cref="Key.Ctrl" /> 时抑制对应相机操作。</summary>
    Ctrl = 1 << 0,

    /// <summary>按下 <see cref="Key.Alt" /> 时抑制对应相机操作。</summary>
    Alt = 1 << 1,

    /// <summary>按下 <see cref="Key.Shift" /> 时抑制对应相机操作。</summary>
    Shift = 1 << 2,

    /// <summary>按下 <see cref="Key.Meta" />（Command / Super）时抑制对应相机操作。</summary>
    Meta = 1 << 3,
}
