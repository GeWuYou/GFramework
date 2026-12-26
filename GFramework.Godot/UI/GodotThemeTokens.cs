// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     通用 Godot UI 主题设计令牌集合：统一描述语义配色、间距、圆角、描边与字号阶梯，
///     供 <see cref="GodotStyleBoxFactory" /> 与业务控件共享，避免硬编码散落的颜色与边距常量。
/// </summary>
public sealed record GodotThemeTokens
{
    /// <summary>获取或设置主面板背景色。</summary>
    public Color Surface { get; init; } = new(0.09f, 0.11f, 0.15f, 0.96f);

    /// <summary>获取或设置次级浮层/卡片背景色。</summary>
    public Color SurfaceElevated { get; init; } = new(0.13f, 0.16f, 0.22f, 0.98f);

    /// <summary>获取或设置输入框或凹陷区域背景色。</summary>
    public Color SurfaceSunken { get; init; } = new(0.06f, 0.08f, 0.11f, 0.96f);

    /// <summary>获取或设置模态遮罩背景色。</summary>
    public Color OverlayScrim { get; init; } = new(0.02f, 0.03f, 0.05f, 0.72f);

    /// <summary>获取或设置常规边框色。</summary>
    public Color Border { get; init; } = new(0.32f, 0.38f, 0.48f, 0.85f);

    /// <summary>获取或设置聚焦高亮边框色。</summary>
    public Color BorderFocused { get; init; } = new(0.42f, 0.78f, 0.96f, 1.0f);

    /// <summary>获取或设置主强调色。</summary>
    public Color Accent { get; init; } = new(0.24f, 0.56f, 0.82f, 1.0f);

    /// <summary>获取或设置主强调色悬停态。</summary>
    public Color AccentHover { get; init; } = new(0.32f, 0.66f, 0.92f, 1.0f);

    /// <summary>获取或设置主强调色按下态。</summary>
    public Color AccentPressed { get; init; } = new(0.18f, 0.45f, 0.68f, 1.0f);

    /// <summary>获取或设置主正文文本色。</summary>
    public Color TextPrimary { get; init; } = new(0.94f, 0.96f, 0.98f, 1.0f);

    /// <summary>获取或设置次级辅助文本色。</summary>
    public Color TextMuted { get; init; } = new(0.68f, 0.74f, 0.82f, 1.0f);

    /// <summary>获取或设置禁用态文本色。</summary>
    public Color TextDisabled { get; init; } = new(0.45f, 0.50f, 0.58f, 0.85f);

    /// <summary>获取或设置危险/错误语义色。</summary>
    public Color Danger { get; init; } = new(0.86f, 0.30f, 0.28f, 1.0f);

    /// <summary>获取或设置警告语义色。</summary>
    public Color Warning { get; init; } = new(0.92f, 0.70f, 0.24f, 1.0f);

    /// <summary>获取或设置成功语义色。</summary>
    public Color Success { get; init; } = new(0.26f, 0.76f, 0.52f, 1.0f);

    /// <summary>获取或设置紧凑内边距（像素）。</summary>
    public int PaddingSm { get; init; } = 8;

    /// <summary>获取或设置标准内边距（像素）。</summary>
    public int PaddingMd { get; init; } = 14;

    /// <summary>获取或设置宽松内边距（像素）。</summary>
    public int PaddingLg { get; init; } = 20;

    /// <summary>获取或设置小圆角半径（像素）。</summary>
    public int RadiusSm { get; init; } = 4;

    /// <summary>获取或设置标准圆角半径（像素）。</summary>
    public int RadiusMd { get; init; } = 6;

    /// <summary>获取或设置大圆角半径（像素）。</summary>
    public int RadiusLg { get; init; } = 10;

    /// <summary>获取或设置常规边框宽度（像素）。</summary>
    public int BorderWidth { get; init; } = 1;

    /// <summary>获取或设置聚焦态边框宽度（像素）。</summary>
    public int FocusBorderWidth { get; init; } = 2;

    /// <summary>获取或设置说明小字号（像素）。</summary>
    public int FontSizeCaption { get; init; } = 13;

    /// <summary>获取或设置正文字号（像素）。</summary>
    public int FontSizeBody { get; init; } = 16;

    /// <summary>获取或设置副标题字号（像素）。</summary>
    public int FontSizeSubtitle { get; init; } = 20;

    /// <summary>获取或设置主标题字号（像素）。</summary>
    public int FontSizeTitle { get; init; } = 26;

    /// <summary>创建内置深色主题默认令牌。</summary>
    /// <returns>默认深色主题令牌实例。</returns>
    public static GodotThemeTokens CreateDefaultDark() => new();

    /// <summary>创建内置高对比度无障碍主题令牌（强化边框与文字对比度）。</summary>
    /// <returns>高对比度主题令牌实例。</returns>
    public static GodotThemeTokens CreateHighContrast() => new()
    {
        Surface = new Color(0.03f, 0.04f, 0.06f, 0.98f),
        SurfaceElevated = new Color(0.07f, 0.09f, 0.13f, 0.99f),
        SurfaceSunken = new Color(0.01f, 0.02f, 0.03f, 0.98f),
        Border = new Color(0.78f, 0.84f, 0.94f, 1.0f),
        BorderFocused = new Color(1.0f, 0.90f, 0.20f, 1.0f),
        Accent = new Color(0.28f, 0.72f, 1.0f, 1.0f),
        AccentHover = new Color(0.46f, 0.82f, 1.0f, 1.0f),
        AccentPressed = new Color(0.20f, 0.56f, 0.86f, 1.0f),
        TextPrimary = new Color(1.0f, 1.0f, 1.0f, 1.0f),
        TextMuted = new Color(0.84f, 0.88f, 0.94f, 1.0f),
        BorderWidth = 2,
        FocusBorderWidth = 3,
    };

    /// <summary>返回按指定字号缩放倍率派生的令牌副本。</summary>
    /// <param name="textScale">文字缩放倍率（夹取至 <c>[0.75, 1.75]</c>）。</param>
    /// <returns>缩放后的令牌副本。</returns>
    public GodotThemeTokens WithTextScale(float textScale)
    {
        var scale = float.IsFinite(textScale) ? Math.Clamp(textScale, 0.75f, 1.75f) : 1.0f;
        return this with
        {
            FontSizeCaption = ScaleFont(FontSizeCaption, scale),
            FontSizeBody = ScaleFont(FontSizeBody, scale),
            FontSizeSubtitle = ScaleFont(FontSizeSubtitle, scale),
            FontSizeTitle = ScaleFont(FontSizeTitle, scale),
        };
    }

    private static int ScaleFont(int baseSize, float scale) =>
        Math.Clamp((int)MathF.Round(Math.Max(8, baseSize) * scale, MidpointRounding.AwayFromZero), 10, 96);
}
