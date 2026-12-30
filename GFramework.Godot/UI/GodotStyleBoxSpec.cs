// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.UI;

/// <summary>
///     描述支持逐边边框、圆角、内边距（带可选 <c>padding &gt;= border + 2</c> 下限保护）与投影的扁平样式盒规格。
/// </summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct GodotStyleBoxSpec
{
    /// <summary>获取或初始化填充背景色。</summary>
    public Color Background
    {
        get;
        init;
    }

    /// <summary>获取或初始化边框色。</summary>
    public Color Border
    {
        get;
        init;
    }

    /// <summary>获取或初始化左边框宽度（像素）。</summary>
    public int BorderLeft
    {
        get;
        init;
    }

    /// <summary>获取或初始化上边框宽度（像素）。</summary>
    public int BorderTop
    {
        get;
        init;
    }

    /// <summary>获取或初始化右边框宽度（像素）。</summary>
    public int BorderRight
    {
        get;
        init;
    }

    /// <summary>获取或初始化下边框宽度（像素）。</summary>
    public int BorderBottom
    {
        get;
        init;
    }

    /// <summary>获取或初始化四角圆角半径（像素）。</summary>
    public int CornerRadius
    {
        get;
        init;
    }

    /// <summary>获取或初始化圆角细分段数（默认 <c>8</c>，最小 <c>1</c>）。</summary>
    public int CornerDetail { get; init; } = 8;

    /// <summary>获取或初始化是否绘制背景填充中心区域（默认 <see langword="true" />；设为 <see langword="false" /> 可构建纯描边框）。</summary>
    public bool DrawCenter { get; init; } = true;

    /// <summary>获取或初始化左侧外扩边距（像素，默认 <c>0f</c>）。</summary>
    public float ExpandMarginLeft
    {
        get;
        init;
    }

    /// <summary>获取或初始化顶部外扩边距（像素，默认 <c>0f</c>）。</summary>
    public float ExpandMarginTop
    {
        get;
        init;
    }

    /// <summary>获取或初始化右侧外扩边距（像素，默认 <c>0f</c>）。</summary>
    public float ExpandMarginRight
    {
        get;
        init;
    }

    /// <summary>获取或初始化底部外扩边距（像素，默认 <c>0f</c>）。</summary>
    public float ExpandMarginBottom
    {
        get;
        init;
    }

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

    /// <summary>获取或初始化阴影颜色（默认透明）。</summary>
    public Color ShadowColor
    {
        get;
        init;
    }

    /// <summary>获取或初始化阴影模糊半径（像素，默认 <c>0</c>）。</summary>
    public int ShadowSize
    {
        get;
        init;
    }

    /// <summary>获取或初始化阴影偏移量（像素）。</summary>
    public Vector2 ShadowOffset
    {
        get;
        init;
    }

    /// <summary>获取或初始化是否对存在边框的各边强制应用 <c>padding &gt;= border + 2</c> 安全下限（默认 <see langword="true" />）。</summary>
    public bool EnforcePaddingFloor { get; init; } = true;

    /// <summary>初始化默认规格（启用 <see cref="EnforcePaddingFloor" />）。</summary>
    public GodotStyleBoxSpec()
    {
    }

    /// <summary>使用四边统一边框与对称内边距快速构造样式规格。</summary>
    /// <param name="background">填充背景色。</param>
    /// <param name="border">边框色。</param>
    /// <param name="borderWidth">四边统一边框宽度。</param>
    /// <param name="cornerRadius">圆角半径。</param>
    /// <param name="padX">左右内边距。</param>
    /// <param name="padY">上下内边距。</param>
    /// <param name="enforcePaddingFloor">是否强制执行 <c>padding &gt;= border + 2</c> 下限。</param>
    /// <returns>构造好的 <see cref="GodotStyleBoxSpec" />。</returns>
    public static GodotStyleBoxSpec Uniform(
        Color background,
        Color border,
        int borderWidth = 1,
        int cornerRadius = 6,
        float padX = 12f,
        float padY = 8f,
        bool enforcePaddingFloor = true)
    {
        var safeBorder = Math.Max(0, borderWidth);
        return new GodotStyleBoxSpec
        {
            Background = background,
            Border = border,
            BorderLeft = safeBorder,
            BorderTop = safeBorder,
            BorderRight = safeBorder,
            BorderBottom = safeBorder,
            CornerRadius = Math.Max(0, cornerRadius),
            PadLeft = padX,
            PadTop = padY,
            PadRight = padX,
            PadBottom = padY,
            EnforcePaddingFloor = enforcePaddingFloor,
        };
    }

    /// <summary>返回已对四边应用 <c>padding &gt;= border + 2</c> 下限规范化后的副本。</summary>
    /// <returns>规范化后的样式规格。</returns>
    public GodotStyleBoxSpec Normalize()
    {
        var bl = Math.Max(0, BorderLeft);
        var bt = Math.Max(0, BorderTop);
        var br = Math.Max(0, BorderRight);
        var bb = Math.Max(0, BorderBottom);
        return this with
        {
            BorderLeft = bl,
            BorderTop = bt,
            BorderRight = br,
            BorderBottom = bb,
            CornerRadius = Math.Max(0, CornerRadius),
            CornerDetail = Math.Max(1, CornerDetail),
            PadLeft = EnforcePaddingFloor ? GodotStyleBoxFactory.ApplyPaddingFloor(PadLeft, bl) : MathF.Max(0f, PadLeft),
            PadTop = EnforcePaddingFloor ? GodotStyleBoxFactory.ApplyPaddingFloor(PadTop, bt) : MathF.Max(0f, PadTop),
            PadRight = EnforcePaddingFloor ? GodotStyleBoxFactory.ApplyPaddingFloor(PadRight, br) : MathF.Max(0f, PadRight),
            PadBottom = EnforcePaddingFloor ? GodotStyleBoxFactory.ApplyPaddingFloor(PadBottom, bb) : MathF.Max(0f, PadBottom),
            ExpandMarginLeft = float.IsFinite(ExpandMarginLeft) ? ExpandMarginLeft : 0f,
            ExpandMarginTop = float.IsFinite(ExpandMarginTop) ? ExpandMarginTop : 0f,
            ExpandMarginRight = float.IsFinite(ExpandMarginRight) ? ExpandMarginRight : 0f,
            ExpandMarginBottom = float.IsFinite(ExpandMarginBottom) ? ExpandMarginBottom : 0f,
            ShadowSize = Math.Max(0, ShadowSize),
        };
    }
}
