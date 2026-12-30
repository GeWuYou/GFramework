// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.UI;

namespace GFramework.Godot.Scene;

/// <summary>
///     配置 <see cref="TechStackSplashCanvas" /> 的配色、字距、可选自定义字体与分隔符外观（全纯托管，零二进制资产依赖）。
/// </summary>
public sealed record TechStackSplashOptions
{
    /// <summary>获取或设置主技术栈文字颜色（默认高对比银白）。</summary>
    public Color PrimaryTextColor { get; init; } = new(0.910f, 0.925f, 0.949f, 1f);

    /// <summary>获取或设置上方微标文字颜色（默认低饱和冷灰）。</summary>
    public Color SubtitleTextColor { get; init; } = new(0.545f, 0.596f, 0.671f, 1f);

    /// <summary>获取或设置中间分隔符颜色（默认半透明冷灰）。</summary>
    public Color DividerColor { get; init; } = new(0.420f, 0.490f, 0.580f, 0.65f);

    /// <summary>获取或设置图标调制色（默认 <see cref="Colors.White" />）。</summary>
    public Color IconModulate { get; init; } = Colors.White;

    /// <summary>
    ///     获取或设置引擎与框架名称之间的分隔符文案（默认 <c>"×"</c>）；
    ///     设为 <see langword="null" /> 或空白时改用居中竖线分隔。
    /// </summary>
    public string? SeparatorText { get; init; } = "×";

    /// <summary>获取或设置可选自定义绘制字体；为空时自动回退至控件当前主题默认字体。</summary>
    public Font? FontOverride
    {
        get; init;
    }

    /// <summary>基于指定 <see cref="GodotThemeTokens" /> 创建与当前主题色系一致的技术栈开屏配置。</summary>
    /// <param name="tokens">主题颜色令牌。</param>
    /// <returns>对齐主题配色的配置实例。</returns>
    public static TechStackSplashOptions FromThemeTokens(GodotThemeTokens tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        return new TechStackSplashOptions
        {
            PrimaryTextColor = tokens.TextPrimary,
            SubtitleTextColor = tokens.TextMuted,
            DividerColor = new Color(tokens.Border.R, tokens.Border.G, tokens.Border.B, 0.72f),
        };
    }
}
