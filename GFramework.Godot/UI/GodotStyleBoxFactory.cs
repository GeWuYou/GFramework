// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     基于 <see cref="GodotThemeTokens" /> 构造一致的 <see cref="StyleBoxFlat" /> 与运行期 <see cref="Theme" /> 的样式工厂。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Allocates live Godot StyleBoxFlat and Theme native resources.")]
public static class GodotStyleBoxFactory
{
    /// <summary>
    ///     对单边内容内边距施加边框安全下限（<c>padding &gt;= borderWidth + minClearance</c>），
    ///     防止粗描边在运行时挤占或裁切容器内部文本与图标（纯托管数学函数）。
    /// </summary>
    /// <param name="padding">期望内容内边距（像素）。</param>
    /// <param name="borderWidth">对应边的边框宽度（像素）。</param>
    /// <param name="minClearance">边框内侧额外保留的最小间隙（像素，默认 <c>2f</c>）。</param>
    /// <returns>满足边框安全下限后的最终内边距。</returns>
    public static float ApplyPaddingFloor(float padding, int borderWidth, float minClearance = 2f)
    {
        var safePadding = float.IsFinite(padding) ? MathF.Max(0f, padding) : 0f;
        var safeBorder = Math.Max(0, borderWidth);
        if (safeBorder == 0)
        {
            return safePadding;
        }

        var safeClearance = float.IsFinite(minClearance) ? MathF.Max(0f, minClearance) : 0f;
        return MathF.Max(safePadding, safeBorder + safeClearance);
    }

    /// <summary>
    ///     根据结构化 <see cref="GodotStyleBoxSpec" /> 构造支持逐边描边、阴影与内边距安全下限（<c>padding &gt;= border + 2</c>）的 <see cref="StyleBoxFlat" />。
    /// </summary>
    /// <param name="spec">样式盒规格描述。</param>
    /// <returns>配置完成的 <see cref="StyleBoxFlat" /> 实例。</returns>
    public static StyleBoxFlat CreateFlat(in GodotStyleBoxSpec spec)
    {
        var normalized = spec.Normalize();
        var style = new StyleBoxFlat
        {
            BgColor = normalized.Background,
            BorderColor = normalized.Border,
            BorderWidthLeft = normalized.BorderLeft,
            BorderWidthTop = normalized.BorderTop,
            BorderWidthRight = normalized.BorderRight,
            BorderWidthBottom = normalized.BorderBottom,
            CornerDetail = normalized.CornerDetail,
            DrawCenter = normalized.DrawCenter,
            ContentMarginLeft = normalized.PadLeft,
            ContentMarginTop = normalized.PadTop,
            ContentMarginRight = normalized.PadRight,
            ContentMarginBottom = normalized.PadBottom,
            ExpandMarginLeft = normalized.ExpandMarginLeft,
            ExpandMarginTop = normalized.ExpandMarginTop,
            ExpandMarginRight = normalized.ExpandMarginRight,
            ExpandMarginBottom = normalized.ExpandMarginBottom,
            ShadowColor = normalized.ShadowColor,
            ShadowSize = normalized.ShadowSize,
            ShadowOffset = normalized.ShadowOffset,
        };
        style.SetCornerRadiusAll(normalized.CornerRadius);
        return style;
    }

    /// <summary>
    ///     根据结构化 <see cref="GodotStyleBoxTextureSpec" /> 构造支持九宫格切片、区域裁切、轴向拉伸与外扩边距的 <see cref="StyleBoxTexture" />。
    /// </summary>
    /// <param name="spec">纹理样式盒规格描述。</param>
    /// <returns>配置完成的 <see cref="StyleBoxTexture" /> 实例。</returns>
    public static StyleBoxTexture CreateTexture(in GodotStyleBoxTextureSpec spec)
    {
        var normalized = spec.Normalize();
        return new StyleBoxTexture
        {
            Texture = normalized.Texture,
            TextureMarginLeft = normalized.TextureMarginLeft,
            TextureMarginTop = normalized.TextureMarginTop,
            TextureMarginRight = normalized.TextureMarginRight,
            TextureMarginBottom = normalized.TextureMarginBottom,
            RegionRect = normalized.RegionRect,
            AxisStretchHorizontal = normalized.AxisStretchHorizontal,
            AxisStretchVertical = normalized.AxisStretchVertical,
            ModulateColor = normalized.ModulateColor,
            DrawCenter = normalized.DrawCenter,
            ContentMarginLeft = normalized.PadLeft,
            ContentMarginTop = normalized.PadTop,
            ContentMarginRight = normalized.PadRight,
            ContentMarginBottom = normalized.PadBottom,
            ExpandMarginLeft = normalized.ExpandMarginLeft,
            ExpandMarginTop = normalized.ExpandMarginTop,
            ExpandMarginRight = normalized.ExpandMarginRight,
            ExpandMarginBottom = normalized.ExpandMarginBottom,
        };
    }

    /// <summary>根据结构化 <see cref="GodotStyleBoxEmptySpec" /> 构造空白样式盒。</summary>
    /// <param name="spec">空白样式盒规格描述。</param>
    /// <returns>配置完成的 <see cref="StyleBoxEmpty" /> 实例。</returns>
    public static StyleBoxEmpty CreateEmpty(in GodotStyleBoxEmptySpec spec)
    {
        var normalized = spec.Normalize();
        return new StyleBoxEmpty
        {
            ContentMarginLeft = normalized.PadLeft,
            ContentMarginTop = normalized.PadTop,
            ContentMarginRight = normalized.PadRight,
            ContentMarginBottom = normalized.PadBottom,
        };
    }

    /// <summary>使用对称水平与垂直内边距创建无绘制空白样式盒。</summary>
    /// <param name="padX">左右内容内边距（像素）。</param>
    /// <param name="padY">上下内容内边距（像素）。</param>
    /// <returns>配置完成的 <see cref="StyleBoxEmpty" /> 实例。</returns>
    public static StyleBoxEmpty CreateEmpty(float padX = 0f, float padY = 0f) =>
        CreateEmpty(GodotStyleBoxEmptySpec.Uniform(padX, padY));

    /// <summary>创建带边框、圆角与内容内边距的扁平样式盒。</summary>
    /// <param name="background">填充背景色。</param>
    /// <param name="border">边框色。</param>
    /// <param name="borderWidth">四边边框宽度（像素）。</param>
    /// <param name="cornerRadius">四角圆角半径（像素）。</param>
    /// <param name="padX">左右内容内边距（像素）。</param>
    /// <param name="padY">上下内容内边距（像素）。</param>
    /// <returns>配置完成的 <see cref="StyleBoxFlat" /> 实例。</returns>
    public static StyleBoxFlat CreateFlat(
        Color background,
        Color border,
        int borderWidth = 1,
        int cornerRadius = 6,
        float padX = 12f,
        float padY = 8f)
    {
        var style = new StyleBoxFlat
        {
            BgColor = background,
            BorderColor = border,
            ContentMarginLeft = MathF.Max(0f, padX),
            ContentMarginRight = MathF.Max(0f, padX),
            ContentMarginTop = MathF.Max(0f, padY),
            ContentMarginBottom = MathF.Max(0f, padY),
        };
        style.SetBorderWidthAll(Math.Max(0, borderWidth));
        style.SetCornerRadiusAll(Math.Max(0, cornerRadius));
        return style;
    }

    /// <summary>根据主题令牌创建标准面板样式。</summary>
    /// <param name="tokens">主题令牌。</param>
    /// <returns>面板 <see cref="StyleBoxFlat" />。</returns>
    public static StyleBoxFlat CreatePanel(GodotThemeTokens tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        return CreateFlat(tokens.Surface, tokens.Border, tokens.BorderWidth, tokens.RadiusMd, tokens.PaddingMd, tokens.PaddingMd);
    }

    /// <summary>根据主题令牌创建浮层卡片/弹窗样式。</summary>
    /// <param name="tokens">主题令牌。</param>
    /// <returns>浮层卡片 <see cref="StyleBoxFlat" />。</returns>
    public static StyleBoxFlat CreateCard(GodotThemeTokens tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        return CreateFlat(tokens.SurfaceElevated, tokens.Border, tokens.BorderWidth, tokens.RadiusLg, tokens.PaddingLg, tokens.PaddingMd);
    }

    /// <summary>根据主题令牌创建聚焦外环样式（透明填充 + 高亮描边）。</summary>
    /// <param name="tokens">主题令牌。</param>
    /// <returns>聚焦环 <see cref="StyleBoxFlat" />。</returns>
    public static StyleBoxFlat CreateFocusRing(GodotThemeTokens tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        return CreateFlat(new Color(0f, 0f, 0f, 0f), tokens.BorderFocused, tokens.FocusBorderWidth, tokens.RadiusMd, 0f, 0f);
    }

    /// <summary>根据主题令牌创建默认按钮样式。</summary>
    /// <param name="tokens">主题令牌。</param>
    /// <param name="accent">是否使用主强调色填充。</param>
    /// <returns>按钮常规态 <see cref="StyleBoxFlat" />。</returns>
    public static StyleBoxFlat CreateButtonNormal(GodotThemeTokens tokens, bool accent = false)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        var bg = accent ? tokens.Accent : tokens.SurfaceElevated;
        var border = accent ? tokens.AccentHover : tokens.Border;
        return CreateFlat(bg, border, tokens.BorderWidth, tokens.RadiusSm, tokens.PaddingMd, tokens.PaddingSm);
    }

    /// <summary>根据主题令牌创建按钮悬停态样式。</summary>
    /// <param name="tokens">主题令牌。</param>
    /// <param name="accent">是否使用主强调色。</param>
    /// <returns>按钮悬停态 <see cref="StyleBoxFlat" />。</returns>
    public static StyleBoxFlat CreateButtonHover(GodotThemeTokens tokens, bool accent = false)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        var bg = accent ? tokens.AccentHover : tokens.SurfaceElevated.Lightened(0.08f);
        return CreateFlat(bg, tokens.BorderFocused, tokens.BorderWidth, tokens.RadiusSm, tokens.PaddingMd, tokens.PaddingSm);
    }

    /// <summary>根据主题令牌创建按钮按下态样式。</summary>
    /// <param name="tokens">主题令牌。</param>
    /// <param name="accent">是否使用主强调色。</param>
    /// <returns>按钮按下态 <see cref="StyleBoxFlat" />。</returns>
    public static StyleBoxFlat CreateButtonPressed(GodotThemeTokens tokens, bool accent = false)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        var bg = accent ? tokens.AccentPressed : tokens.SurfaceSunken;
        return CreateFlat(bg, tokens.BorderFocused, tokens.BorderWidth, tokens.RadiusSm, tokens.PaddingMd, tokens.PaddingSm);
    }

    /// <summary>根据主题令牌创建按钮禁用态样式。</summary>
    /// <param name="tokens">主题令牌。</param>
    /// <returns>按钮禁用态 <see cref="StyleBoxFlat" />。</returns>
    public static StyleBoxFlat CreateButtonDisabled(GodotThemeTokens tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        return CreateFlat(tokens.SurfaceSunken, tokens.Border * new Color(1f, 1f, 1f, 0.45f), tokens.BorderWidth, tokens.RadiusSm, tokens.PaddingMd, tokens.PaddingSm);
    }

    /// <summary>根据主题令牌创建文本输入框样式。</summary>
    /// <param name="tokens">主题令牌。</param>
    /// <returns>输入框常规态 <see cref="StyleBoxFlat" />。</returns>
    public static StyleBoxFlat CreateInputField(GodotThemeTokens tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        return CreateFlat(tokens.SurfaceSunken, tokens.Border, tokens.BorderWidth, tokens.RadiusSm, tokens.PaddingSm, tokens.PaddingSm);
    }

    /// <summary>根据主题令牌与可选默认字体生成可直接挂载到根控件的 <see cref="Theme" />。</summary>
    /// <param name="tokens">主题令牌。</param>
    /// <param name="defaultFont">可选默认字体。</param>
    /// <returns>配置好面板、按钮、标签与输入框样式的 <see cref="Theme" />。</returns>
    public static Theme BuildTheme(GodotThemeTokens tokens, Font? defaultFont = null)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        var theme = new Theme
        {
            DefaultFontSize = tokens.FontSizeBody,
        };
        if (defaultFont is not null)
        {
            theme.DefaultFont = defaultFont;
        }

        var focus = CreateFocusRing(tokens);
        theme.SetStylebox("panel", "PanelContainer", CreatePanel(tokens));
        theme.SetStylebox("panel", "Panel", CreatePanel(tokens));
        theme.SetStylebox("normal", "Button", CreateButtonNormal(tokens));
        theme.SetStylebox("hover", "Button", CreateButtonHover(tokens));
        theme.SetStylebox("pressed", "Button", CreateButtonPressed(tokens));
        theme.SetStylebox("disabled", "Button", CreateButtonDisabled(tokens));
        theme.SetStylebox("focus", "Button", focus);
        theme.SetColor("font_color", "Button", tokens.TextPrimary);
        theme.SetColor("font_hover_color", "Button", tokens.TextPrimary);
        theme.SetColor("font_pressed_color", "Button", tokens.TextPrimary);
        theme.SetColor("font_disabled_color", "Button", tokens.TextDisabled);
        theme.SetColor("font_color", "Label", tokens.TextPrimary);
        theme.SetColor("default_color", "RichTextLabel", tokens.TextPrimary);
        theme.SetStylebox("normal", "LineEdit", CreateInputField(tokens));
        theme.SetStylebox("focus", "LineEdit", focus);
        theme.SetColor("font_color", "LineEdit", tokens.TextPrimary);
        theme.SetColor("font_placeholder_color", "LineEdit", tokens.TextMuted);
        return theme;
    }
}
