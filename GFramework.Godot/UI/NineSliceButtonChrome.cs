// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     九宫格按钮样式安全构建与校验工具：强制 5 态（<c>normal</c> / <c>hover</c> / <c>pressed</c> / <c>hover_pressed</c> / <c>disabled</c>）
///     共享唯一一组纹理边距与内容内边距（<c>UIB002</c>）、禁止按钮使用凹槽底板（<c>panel_recessed</c>）、
///     强制空心聚焦框（<c>UIB006</c>）并自动钳制最小控件尺寸（<c>UIB005</c>）。
/// </summary>
public static class NineSliceButtonChrome
{
    /// <summary>对九宫格按钮尺寸、边距、语义表面与聚焦样式进行纯托管规则校验。</summary>
    /// <param name="textureSize">九宫格源纹理尺寸（像素）。</param>
    /// <param name="textureMargins">五态共享的纹理切片边距。</param>
    /// <param name="contentMargins">五态共享的内容内边距。</param>
    /// <param name="isRecessedSurface">源纹理是否为凹槽型底板（<c>panel_recessed</c>），按钮严禁复用凹槽底板。</param>
    /// <param name="focusDrawCenter">聚焦样式是否绘制实心中心（必须为 <see langword="false" /> 以保持空心聚焦框）。</param>
    /// <returns>校验结果及建议最小控件尺寸。</returns>
    public static NineSliceValidationResult Validate(
        Vector2 textureSize,
        NineSliceMargins textureMargins,
        NineSliceMargins contentMargins,
        bool isRecessedSurface = false,
        bool focusDrawCenter = false)
    {
        if (!textureMargins.IsValid || !contentMargins.IsValid)
        {
            return new NineSliceValidationResult(
                IsValid: false,
                MinControlSize: Vector2.Zero,
                FailureReason: "Texture and content margins must be non-negative finite values.");
        }

        if (isRecessedSurface)
        {
            return new NineSliceValidationResult(
                IsValid: false,
                MinControlSize: Vector2.Zero,
                FailureReason: "Interactive buttons must not reuse recessed panel chrome.");
        }

        if (focusDrawCenter)
        {
            return new NineSliceValidationResult(
                IsValid: false,
                MinControlSize: Vector2.Zero,
                FailureReason: "Focus StyleBox must keep DrawCenter=false (hollow focus ring).");
        }

        var minSize = new Vector2(textureMargins.HorizontalSum, textureMargins.VerticalSum);
        if (!float.IsFinite(textureSize.X) || !float.IsFinite(textureSize.Y) ||
            textureSize.X <= textureMargins.HorizontalSum ||
            textureSize.Y <= textureMargins.VerticalSum)
        {
            return new NineSliceValidationResult(
                IsValid: false,
                MinControlSize: minSize,
                FailureReason: "Texture dimensions must strictly exceed the sum of opposite 9-slice margins.");
        }

        return new NineSliceValidationResult(IsValid: true, MinControlSize: minSize, FailureReason: null);
    }

    /// <summary>创建符合 <c>UIB002</c> / <c>UIB006</c> 规范的空心聚焦框（<c>DrawCenter = false</c>）。</summary>
    /// <param name="borderColor">聚焦边框颜色。</param>
    /// <param name="contentMargins">与按钮常规态完全一致的内容内边距。</param>
    /// <param name="borderWidth">边框像素宽度（最小为 <c>2</c> 以防止缩放丢边）。</param>
    /// <param name="cornerRadius">圆角半径（像素）。</param>
    /// <returns>空心 <see cref="StyleBoxFlat" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot StyleBoxFlat native resource.")]
    public static StyleBoxFlat CreateHollowFocusBox(
        Color borderColor,
        NineSliceMargins contentMargins,
        int borderWidth = 2,
        int cornerRadius = 4)
    {
        var safeBorder = Math.Max(2, borderWidth);
        var style = new StyleBoxFlat
        {
            DrawCenter = false,
            BorderColor = borderColor,
            BorderWidthLeft = safeBorder,
            BorderWidthTop = safeBorder,
            BorderWidthRight = safeBorder,
            BorderWidthBottom = safeBorder,
            ContentMarginLeft = MathF.Max(0f, contentMargins.Left),
            ContentMarginTop = MathF.Max(0f, contentMargins.Top),
            ContentMarginRight = MathF.Max(0f, contentMargins.Right),
            ContentMarginBottom = MathF.Max(0f, contentMargins.Bottom),
        };
        style.SetCornerRadiusAll(Math.Max(0, cornerRadius));
        return style;
    }

    /// <summary>按共享边距构造单个状态的九宫格 <see cref="StyleBoxTexture" />。</summary>
    /// <param name="texture">状态纹理。</param>
    /// <param name="textureMargins">共享切片边距。</param>
    /// <param name="contentMargins">共享内容内边距。</param>
    /// <returns>配置完成的 <see cref="StyleBoxTexture" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot StyleBoxTexture native resource.")]
    public static StyleBoxTexture CreateStateStyleBox(
        Texture2D texture,
        NineSliceMargins textureMargins,
        NineSliceMargins contentMargins)
    {
        ArgumentNullException.ThrowIfNull(texture);
        return new StyleBoxTexture
        {
            Texture = texture,
            TextureMarginLeft = textureMargins.Left,
            TextureMarginTop = textureMargins.Top,
            TextureMarginRight = textureMargins.Right,
            TextureMarginBottom = textureMargins.Bottom,
            ContentMarginLeft = contentMargins.Left,
            ContentMarginTop = contentMargins.Top,
            ContentMarginRight = contentMargins.Right,
            ContentMarginBottom = contentMargins.Bottom,
        };
    }

    /// <summary>确保控件的最小尺寸严格不小于九宫格切片边距之和（<c>UIB005</c>）。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="textureMargins">九宫格纹理切片边距。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control layout properties.")]
    public static void EnforceMinimumSize(Control control, NineSliceMargins textureMargins)
    {
        ArgumentNullException.ThrowIfNull(control);
        var current = control.CustomMinimumSize;
        control.CustomMinimumSize = new Vector2(
            MathF.Max(current.X, textureMargins.HorizontalSum),
            MathF.Max(current.Y, textureMargins.VerticalSum));
    }
}
