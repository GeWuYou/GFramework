// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace GFramework.Godot.UI;

/// <summary>
///     提供基于缓存 <see cref="StringName" /> 的常用 Godot UI 布局与文本样式主题覆写扩展方法，
///     以及纯托管的十六进制颜色编码/解析辅助（零热路径字符串分配）。
/// </summary>
public static class GodotUiThemeExtensions
{
    /// <summary>为 <see cref="BoxContainer" /> 应用缓存键名的子项间距（<c>separation</c>）。</summary>
    /// <param name="container">目标盒式容器。</param>
    /// <param name="separation">子项间距（像素）。</param>
    /// <returns>原容器实例，便于链式配置。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot BoxContainer theme overrides.")]
    public static TContainer ApplySeparation<TContainer>(this TContainer container, int separation)
        where TContainer : BoxContainer
    {
        ArgumentNullException.ThrowIfNull(container);
        container.AddThemeConstantOverride(CachedNames.Separation, separation);
        return container;
    }

    /// <summary>为 <see cref="GridContainer" /> 同时应用缓存键名的水平与垂直间距（<c>h_separation</c> / <c>v_separation</c>）。</summary>
    /// <param name="container">目标网格容器。</param>
    /// <param name="horizontal">水平列间距（像素）。</param>
    /// <param name="vertical">垂直行间距（像素）。</param>
    /// <returns>原网格容器实例。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot GridContainer theme overrides.")]
    public static GridContainer ApplySeparation(this GridContainer container, int horizontal, int vertical)
    {
        ArgumentNullException.ThrowIfNull(container);
        container.AddThemeConstantOverride(CachedNames.HSeparation, horizontal);
        container.AddThemeConstantOverride(CachedNames.VSeparation, vertical);
        return container;
    }

    /// <summary>为 <see cref="GridContainer" /> 应用相等的水平与垂直间距。</summary>
    /// <param name="container">目标网格容器。</param>
    /// <param name="separation">水平与垂直间距（像素）。</param>
    /// <returns>原网格容器实例。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot GridContainer theme overrides.")]
    public static GridContainer ApplySeparation(this GridContainer container, int separation) =>
        container.ApplySeparation(separation, separation);

    /// <summary>为 <see cref="MarginContainer" /> 应用四边独立内边距。</summary>
    /// <param name="container">目标边距容器。</param>
    /// <param name="left">左边距（像素）。</param>
    /// <param name="top">顶边距（像素）。</param>
    /// <param name="right">右边距（像素）。</param>
    /// <param name="bottom">底边距（像素）。</param>
    /// <returns>原边距容器实例。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot MarginContainer theme overrides.")]
    public static MarginContainer ApplyMargins(
        this MarginContainer container,
        int left,
        int top,
        int right,
        int bottom)
    {
        ArgumentNullException.ThrowIfNull(container);
        container.AddThemeConstantOverride(CachedNames.MarginLeft, left);
        container.AddThemeConstantOverride(CachedNames.MarginTop, top);
        container.AddThemeConstantOverride(CachedNames.MarginRight, right);
        container.AddThemeConstantOverride(CachedNames.MarginBottom, bottom);
        return container;
    }

    /// <summary>为 <see cref="MarginContainer" /> 应用对称的水平与垂直内边距。</summary>
    /// <param name="container">目标边距容器。</param>
    /// <param name="horizontal">左右内边距（像素）。</param>
    /// <param name="vertical">上下内边距（像素）。</param>
    /// <returns>原边距容器实例。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot MarginContainer theme overrides.")]
    public static MarginContainer ApplyMargins(this MarginContainer container, int horizontal, int vertical) =>
        container.ApplyMargins(horizontal, vertical, horizontal, vertical);

    /// <summary>为 <see cref="MarginContainer" /> 应用四边等宽内边距。</summary>
    /// <param name="container">目标边距容器。</param>
    /// <param name="all">四边内边距（像素）。</param>
    /// <returns>原边距容器实例。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot MarginContainer theme overrides.")]
    public static MarginContainer ApplyMargins(this MarginContainer container, int all) =>
        container.ApplyMargins(all, all, all, all);

    /// <summary>使用 <see cref="SafeAreaInsets" /> 为 <see cref="MarginContainer" /> 应用四边安全内边距。</summary>
    /// <param name="container">目标边距容器。</param>
    /// <param name="insets">安全区四边留白。</param>
    /// <returns>原边距容器实例。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot MarginContainer theme overrides.")]
    public static MarginContainer ApplyMargins(this MarginContainer container, SafeAreaInsets insets) =>
        container.ApplyMargins(insets.Left, insets.Top, insets.Right, insets.Bottom);

    /// <summary>
    ///     为位于 <see cref="ScrollContainer" /> 内的 <see cref="MarginContainer" /> 应用防滚动条遮挡留白（默认右侧 <c>14px</c>）。
    /// </summary>
    /// <param name="contentHost">滚动区内部边距容器。</param>
    /// <param name="paddingRight">右侧滚动条安全留白（像素，默认 <c>14</c>）。</param>
    /// <param name="paddingLeft">可选左侧留白（像素，默认 <c>0</c>）。</param>
    /// <param name="paddingTop">可选顶部留白（像素，默认 <c>0</c>）。</param>
    /// <param name="paddingBottom">可选底部留白（像素，默认 <c>0</c>）。</param>
    /// <returns>原边距容器实例。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot MarginContainer theme overrides.")]
    public static MarginContainer ApplyScrollPadding(
        this MarginContainer contentHost,
        int paddingRight = 14,
        int paddingLeft = 0,
        int paddingTop = 0,
        int paddingBottom = 0)
    {
        ArgumentNullException.ThrowIfNull(contentHost);
        return contentHost.ApplyMargins(
            Math.Max(0, paddingLeft),
            Math.Max(0, paddingTop),
            Math.Max(0, paddingRight),
            Math.Max(0, paddingBottom));
    }

    /// <summary>
    ///     查找 <see cref="ScrollContainer" /> 的直接 <see cref="MarginContainer" /> 子容器并应用防滚动条遮挡留白。
    /// </summary>
    /// <param name="scrollContainer">目标滚动容器。</param>
    /// <param name="paddingRight">右侧滚动条安全留白（像素，默认 <c>14</c>）。</param>
    /// <param name="paddingLeft">可选左侧留白（像素，默认 <c>0</c>）。</param>
    /// <param name="paddingTop">可选顶部留白（像素，默认 <c>0</c>）。</param>
    /// <param name="paddingBottom">可选底部留白（像素，默认 <c>0</c>）。</param>
    /// <returns>找到直接 <see cref="MarginContainer" /> 子容器并完成设置返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Inspects and mutates live Godot ScrollContainer children.")]
    public static bool ApplyScrollPadding(
        this ScrollContainer scrollContainer,
        int paddingRight = 14,
        int paddingLeft = 0,
        int paddingTop = 0,
        int paddingBottom = 0)
    {
        ArgumentNullException.ThrowIfNull(scrollContainer);
        var childCount = scrollContainer.GetChildCount();
        for (var i = 0; i < childCount; i++)
        {
            if (scrollContainer.GetChild(i) is MarginContainer margin)
            {
                _ = margin.ApplyScrollPadding(paddingRight, paddingLeft, paddingTop, paddingBottom);
                return true;
            }
        }

        return false;
    }

    /// <summary>为文本控件应用缓存键名的文字描边宽度与描边颜色（<c>outline_size</c> / <c>font_outline_color</c>）。</summary>
    /// <typeparam name="TControl">目标控件类型。</typeparam>
    /// <param name="control">目标控件（如 <see cref="Label" />、<see cref="Button" /> 或 <see cref="RichTextLabel" />）。</param>
    /// <param name="outlineSize">描边像素宽度（不小于 <c>0</c>）。</param>
    /// <param name="outlineColor">描边颜色。</param>
    /// <returns>原控件实例。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme overrides.")]
    public static TControl ApplyTextOutline<TControl>(this TControl control, int outlineSize, Color outlineColor)
        where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(control);
        control.AddThemeConstantOverride(CachedNames.OutlineSize, Math.Max(0, outlineSize));
        control.AddThemeColorOverride(CachedNames.FontOutlineColor, outlineColor);
        return control;
    }

    /// <summary>为文本控件应用缓存键名的文字阴影颜色、偏移与阴影描边宽度。</summary>
    /// <typeparam name="TControl">目标控件类型。</typeparam>
    /// <param name="control">目标控件。</param>
    /// <param name="shadowColor">阴影颜色。</param>
    /// <param name="offsetX">水平阴影偏移（像素，默认 <c>1</c>）。</param>
    /// <param name="offsetY">垂直阴影偏移（像素，默认 <c>1</c>）。</param>
    /// <param name="outlineSize">阴影轮廓扩展宽度（像素，默认 <c>0</c>）。</param>
    /// <returns>原控件实例。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme overrides.")]
    public static TControl ApplyTextShadow<TControl>(
        this TControl control,
        Color shadowColor,
        int offsetX = 1,
        int offsetY = 1,
        int outlineSize = 0)
        where TControl : Control
    {
        ArgumentNullException.ThrowIfNull(control);
        control.AddThemeColorOverride(CachedNames.FontShadowColor, shadowColor);
        control.AddThemeConstantOverride(CachedNames.ShadowOffsetX, offsetX);
        control.AddThemeConstantOverride(CachedNames.ShadowOffsetY, offsetY);
        control.AddThemeConstantOverride(CachedNames.ShadowOutlineSize, Math.Max(0, outlineSize));
        return control;
    }

    /// <summary>
    ///     将 <see cref="Color" /> 编码为大写十六进制字符串（<c>#RRGGBB</c> 或 <c>#RRGGBBAA</c>，适用于 BBCode <c>[color=#...]</c>）。
    /// </summary>
    /// <param name="color">待编码的颜色。</param>
    /// <param name="includeAlpha">为 <see langword="true" /> 时附加两位 Alpha 通道；默认仅输出 6 位 RGB。</param>
    /// <returns>带 <c>#</c> 前缀的大写十六进制颜色字符串。</returns>
    public static string ToHex(this Color color, bool includeAlpha = false)
    {
        var r = ToByteChannel(color.R);
        var g = ToByteChannel(color.G);
        var b = ToByteChannel(color.B);
        if (!includeAlpha)
        {
            return string.Create(CultureInfo.InvariantCulture, $"#{r:X2}{g:X2}{b:X2}");
        }

        var a = ToByteChannel(color.A);
        return string.Create(CultureInfo.InvariantCulture, $"#{r:X2}{g:X2}{b:X2}{a:X2}");
    }

    /// <summary>
    ///     无异常、零正则解析十六进制颜色字符串（支持可选 <c>#</c> 前缀的 3/4/6/8 位十六进制格式）。
    /// </summary>
    /// <param name="hex">输入十六进制颜色文本（如 <c>"#E8B96A"</c>、<c>"fff"</c>、<c>"#112233CC"</c>）。</param>
    /// <param name="color">解析成功时输出对应的 <see cref="Color" />；失败时为默认值。</param>
    /// <returns>输入合法并解析成功返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    public static bool TryParseHexColor(string? hex, out Color color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(hex))
        {
            return false;
        }

        var span = hex.AsSpan().Trim();
        if (span.Length > 0 && span[0] == '#')
        {
            span = span[1..];
        }

        switch (span.Length)
        {
            case 3:
                if (TryParseHexNibble(span[0], out var r3) &&
                    TryParseHexNibble(span[1], out var g3) &&
                    TryParseHexNibble(span[2], out var b3))
                {
                    color = new Color((r3 * 17) / 255f, (g3 * 17) / 255f, (b3 * 17) / 255f, 1f);
                    return true;
                }

                return false;
            case 4:
                if (TryParseHexNibble(span[0], out var r4) &&
                    TryParseHexNibble(span[1], out var g4) &&
                    TryParseHexNibble(span[2], out var b4) &&
                    TryParseHexNibble(span[3], out var a4))
                {
                    color = new Color((r4 * 17) / 255f, (g4 * 17) / 255f, (b4 * 17) / 255f, (a4 * 17) / 255f);
                    return true;
                }

                return false;
            case 6:
                if (TryParseHexByte(span[0], span[1], out var r6) &&
                    TryParseHexByte(span[2], span[3], out var g6) &&
                    TryParseHexByte(span[4], span[5], out var b6))
                {
                    color = new Color(r6 / 255f, g6 / 255f, b6 / 255f, 1f);
                    return true;
                }

                return false;
            case 8:
                if (TryParseHexByte(span[0], span[1], out var r8) &&
                    TryParseHexByte(span[2], span[3], out var g8) &&
                    TryParseHexByte(span[4], span[5], out var b8) &&
                    TryParseHexByte(span[6], span[7], out var a8))
                {
                    color = new Color(r8 / 255f, g8 / 255f, b8 / 255f, a8 / 255f);
                    return true;
                }

                return false;
            default:
                return false;
        }
    }

    private static byte ToByteChannel(float channel)
    {
        if (!float.IsFinite(channel))
        {
            return 0;
        }

        return (byte)Math.Clamp((int)MathF.Round(channel * 255f), 0, 255);
    }

    private static bool TryParseHexByte(char high, char low, out byte value)
    {
        if (TryParseHexNibble(high, out var hi) && TryParseHexNibble(low, out var lo))
        {
            value = (byte)((hi << 4) | lo);
            return true;
        }

        value = 0;
        return false;
    }

    private static bool TryParseHexNibble(char ch, out int value)
    {
        if (ch is >= '0' and <= '9')
        {
            value = ch - '0';
            return true;
        }

        if (ch is >= 'a' and <= 'f')
        {
            value = ch - 'a' + 10;
            return true;
        }

        if (ch is >= 'A' and <= 'F')
        {
            value = ch - 'A' + 10;
            return true;
        }

        value = 0;
        return false;
    }

    private static class CachedNames
    {
        public static readonly StringName Separation = new("separation");
        public static readonly StringName HSeparation = new("h_separation");
        public static readonly StringName VSeparation = new("v_separation");
        public static readonly StringName MarginLeft = new("margin_left");
        public static readonly StringName MarginTop = new("margin_top");
        public static readonly StringName MarginRight = new("margin_right");
        public static readonly StringName MarginBottom = new("margin_bottom");
        public static readonly StringName OutlineSize = new("outline_size");
        public static readonly StringName FontOutlineColor = new("font_outline_color");
        public static readonly StringName FontShadowColor = new("font_shadow_color");
        public static readonly StringName ShadowOffsetX = new("shadow_offset_x");
        public static readonly StringName ShadowOffsetY = new("shadow_offset_y");
        public static readonly StringName ShadowOutlineSize = new("shadow_outline_size");
    }
}
