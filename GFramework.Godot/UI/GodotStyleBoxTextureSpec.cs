// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.UI;

/// <summary>
///     描述支持九宫格切片边距、区域裁切、轴向拉伸模式、外扩边距与内容内边距的纹理样式盒（<see cref="StyleBoxTexture" />）规格。
/// </summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct GodotStyleBoxTextureSpec
{
    /// <summary>获取或初始化源纹理资源。</summary>
    public Texture2D? Texture
    {
        get;
        init;
    }

    /// <summary>获取或初始化九宫格左侧纹理切片边距（像素）。</summary>
    public float TextureMarginLeft
    {
        get;
        init;
    }

    /// <summary>获取或初始化九宫格顶部纹理切片边距（像素）。</summary>
    public float TextureMarginTop
    {
        get;
        init;
    }

    /// <summary>获取或初始化九宫格右侧纹理切片边距（像素）。</summary>
    public float TextureMarginRight
    {
        get;
        init;
    }

    /// <summary>获取或初始化九宫格底部纹理切片边距（像素）。</summary>
    public float TextureMarginBottom
    {
        get;
        init;
    }

    /// <summary>获取或初始化源纹理子区域矩形（默认空矩形表示使用整张纹理）。</summary>
    public Rect2 RegionRect
    {
        get;
        init;
    }

    /// <summary>获取或初始化水平轴拉伸模式（默认 <see cref="StyleBoxTexture.AxisStretchMode.Stretch" />）。</summary>
    public StyleBoxTexture.AxisStretchMode AxisStretchHorizontal { get; init; } = StyleBoxTexture.AxisStretchMode.Stretch;

    /// <summary>获取或初始化垂直轴拉伸模式（默认 <see cref="StyleBoxTexture.AxisStretchMode.Stretch" />）。</summary>
    public StyleBoxTexture.AxisStretchMode AxisStretchVertical { get; init; } = StyleBoxTexture.AxisStretchMode.Stretch;

    /// <summary>获取或初始化纹理颜色调制（默认不透明白 <see cref="Colors.White" />）。</summary>
    public Color ModulateColor { get; init; } = Colors.White;

    /// <summary>获取或初始化是否绘制九宫格中心区域（默认 <see langword="true" />）。</summary>
    public bool DrawCenter { get; init; } = true;

    /// <summary>获取或初始化左侧内容内边距（像素；负值表示沿用 <see cref="TextureMarginLeft" />，默认 <c>-1f</c>）。</summary>
    public float PadLeft { get; init; } = -1f;

    /// <summary>获取或初始化顶部内容内边距（像素；负值表示沿用 <see cref="TextureMarginTop" />，默认 <c>-1f</c>）。</summary>
    public float PadTop { get; init; } = -1f;

    /// <summary>获取或初始化右侧内容内边距（像素；负值表示沿用 <see cref="TextureMarginRight" />，默认 <c>-1f</c>）。</summary>
    public float PadRight { get; init; } = -1f;

    /// <summary>获取或初始化底部内容内边距（像素；负值表示沿用 <see cref="TextureMarginBottom" />，默认 <c>-1f</c>）。</summary>
    public float PadBottom { get; init; } = -1f;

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

    /// <summary>初始化默认九宫格纹理样式盒规格。</summary>
    public GodotStyleBoxTextureSpec()
    {
    }

    /// <summary>使用四边统一九宫格切片边距快速构造纹理样式盒规格。</summary>
    /// <param name="texture">源纹理资源。</param>
    /// <param name="patchMargin">四边统一九宫格切片边距（像素）。</param>
    /// <param name="padX">左右内容内边距（负值表示沿用切片边距）。</param>
    /// <param name="padY">上下内容内边距（负值表示沿用切片边距）。</param>
    /// <param name="regionRect">可选源纹理子区域矩形。</param>
    /// <param name="axisStretchHorizontal">水平轴拉伸模式。</param>
    /// <param name="axisStretchVertical">垂直轴拉伸模式。</param>
    /// <returns>构造好的 <see cref="GodotStyleBoxTextureSpec" />。</returns>
    public static GodotStyleBoxTextureSpec UniformNineSlice(
        Texture2D? texture,
        float patchMargin,
        float padX = -1f,
        float padY = -1f,
        Rect2 regionRect = default,
        StyleBoxTexture.AxisStretchMode axisStretchHorizontal = StyleBoxTexture.AxisStretchMode.Stretch,
        StyleBoxTexture.AxisStretchMode axisStretchVertical = StyleBoxTexture.AxisStretchMode.Stretch)
    {
        var safeMargin = float.IsFinite(patchMargin) ? MathF.Max(0f, patchMargin) : 0f;
        return new GodotStyleBoxTextureSpec
        {
            Texture = texture,
            TextureMarginLeft = safeMargin,
            TextureMarginTop = safeMargin,
            TextureMarginRight = safeMargin,
            TextureMarginBottom = safeMargin,
            RegionRect = regionRect,
            AxisStretchHorizontal = axisStretchHorizontal,
            AxisStretchVertical = axisStretchVertical,
            PadLeft = padX,
            PadTop = padY,
            PadRight = padX,
            PadBottom = padY,
        };
    }

    /// <summary>返回将非有限数值与负值切片边距规范化后的副本。</summary>
    /// <returns>规范化后的纹理样式盒规格。</returns>
    public GodotStyleBoxTextureSpec Normalize() => this with
    {
        TextureMarginLeft = SanitizeNonNegative(TextureMarginLeft),
        TextureMarginTop = SanitizeNonNegative(TextureMarginTop),
        TextureMarginRight = SanitizeNonNegative(TextureMarginRight),
        TextureMarginBottom = SanitizeNonNegative(TextureMarginBottom),
        RegionRect = SanitizeRect(RegionRect),
        PadLeft = SanitizeContentMargin(PadLeft),
        PadTop = SanitizeContentMargin(PadTop),
        PadRight = SanitizeContentMargin(PadRight),
        PadBottom = SanitizeContentMargin(PadBottom),
        ExpandMarginLeft = SanitizeFinite(ExpandMarginLeft),
        ExpandMarginTop = SanitizeFinite(ExpandMarginTop),
        ExpandMarginRight = SanitizeFinite(ExpandMarginRight),
        ExpandMarginBottom = SanitizeFinite(ExpandMarginBottom),
    };

    private static float SanitizeNonNegative(float value) =>
        float.IsFinite(value) ? MathF.Max(0f, value) : 0f;

    private static float SanitizeContentMargin(float value) =>
        float.IsFinite(value) && value >= 0f ? value : -1f;

    private static float SanitizeFinite(float value) =>
        float.IsFinite(value) ? value : 0f;

    private static Rect2 SanitizeRect(Rect2 rect)
    {
        var x = SanitizeFinite(rect.Position.X);
        var y = SanitizeFinite(rect.Position.Y);
        var w = SanitizeNonNegative(rect.Size.X);
        var h = SanitizeNonNegative(rect.Size.Y);
        return new Rect2(x, y, w, h);
    }
}
