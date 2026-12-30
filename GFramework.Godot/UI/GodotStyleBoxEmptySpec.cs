// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.UI;

/// <summary>
///     描述仅配置内容内边距的无绘制空白样式盒（<see cref="StyleBoxEmpty" />）规格。
/// </summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct GodotStyleBoxEmptySpec
{
    /// <summary>获取或初始化左侧内容内边距（像素）。</summary>
    public float PadLeft
    {
        get;
        init;
    }

    /// <summary>获取或初始化顶部内容内边距（像素）。</summary>
    public float PadTop
    {
        get;
        init;
    }

    /// <summary>获取或初始化右侧内容内边距（像素）。</summary>
    public float PadRight
    {
        get;
        init;
    }

    /// <summary>获取或初始化底部内容内边距（像素）。</summary>
    public float PadBottom
    {
        get;
        init;
    }

    /// <summary>使用对称水平与垂直内边距快速构造空白样式盒规格。</summary>
    /// <param name="padX">左右内容内边距（像素）。</param>
    /// <param name="padY">上下内容内边距（像素）。</param>
    /// <returns>构造好的 <see cref="GodotStyleBoxEmptySpec" />。</returns>
    public static GodotStyleBoxEmptySpec Uniform(float padX = 0f, float padY = 0f) => new()
    {
        PadLeft = padX,
        PadTop = padY,
        PadRight = padX,
        PadBottom = padY,
    };

    /// <summary>返回将各边内边距规范化为非负有限数值后的副本。</summary>
    /// <returns>规范化后的空白样式盒规格。</returns>
    public GodotStyleBoxEmptySpec Normalize() => this with
    {
        PadLeft = SanitizeNonNegative(PadLeft),
        PadTop = SanitizeNonNegative(PadTop),
        PadRight = SanitizeNonNegative(PadRight),
        PadBottom = SanitizeNonNegative(PadBottom),
    };

    private static float SanitizeNonNegative(float value) =>
        float.IsFinite(value) ? MathF.Max(0f, value) : 0f;
}
