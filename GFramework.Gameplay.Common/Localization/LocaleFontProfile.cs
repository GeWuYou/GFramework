// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Gameplay.Common.Localization;

/// <summary>
///     描述特定区域语言对应的字体优先级与排版参数配置，使纯 C# 规则层无需依赖引擎字体资源即可统一字体回退与行距策略。
/// </summary>
/// <param name="ScriptFamily">语言对应的书写体系分类。</param>
/// <param name="PrimaryFontTag">主字体槽位逻辑标签（例如 <c>"cjk-sc"</c>、<c>"latin"</c>）。</param>
/// <param name="FallbackFontTags">按优先级排列的逻辑回退字体标签列表。</param>
/// <param name="LineHeightMultiplier">建议行高倍率（CJK 通常略高于拉丁字母以提升可读性）。</param>
/// <param name="BaseSizeScale">基础字号微调系数。</param>
/// <param name="AllowWordBreakAnywhere">是否允许在无空格字符边界处换行（中日文为 <see langword="true" />，拉丁/西里尔/韩文按词折行）。</param>
public sealed record LocaleFontProfile(
    LocaleScriptFamily ScriptFamily,
    string PrimaryFontTag,
    IReadOnlyList<string> FallbackFontTags,
    float LineHeightMultiplier,
    float BaseSizeScale,
    bool AllowWordBreakAnywhere)
{
    private static readonly LocaleFontProfile LatinProfile = new(
        LocaleScriptFamily.Latin,
        "latin",
        ["latin", "cjk-sc", "cjk-jp", "cjk-kr"],
        LineHeightMultiplier: 1.20f,
        BaseSizeScale: 1.00f,
        AllowWordBreakAnywhere: false);

    private static readonly LocaleFontProfile SimplifiedChineseProfile = new(
        LocaleScriptFamily.SimplifiedChinese,
        "cjk-sc",
        ["cjk-sc", "cjk-tc", "cjk-jp", "latin"],
        LineHeightMultiplier: 1.35f,
        BaseSizeScale: 1.00f,
        AllowWordBreakAnywhere: true);

    private static readonly LocaleFontProfile TraditionalChineseProfile = new(
        LocaleScriptFamily.TraditionalChinese,
        "cjk-tc",
        ["cjk-tc", "cjk-sc", "cjk-jp", "latin"],
        LineHeightMultiplier: 1.35f,
        BaseSizeScale: 1.00f,
        AllowWordBreakAnywhere: true);

    private static readonly LocaleFontProfile JapaneseProfile = new(
        LocaleScriptFamily.Japanese,
        "cjk-jp",
        ["cjk-jp", "cjk-sc", "cjk-tc", "latin"],
        LineHeightMultiplier: 1.35f,
        BaseSizeScale: 0.98f,
        AllowWordBreakAnywhere: true);

    private static readonly LocaleFontProfile KoreanProfile = new(
        LocaleScriptFamily.Korean,
        "cjk-kr",
        ["cjk-kr", "latin", "cjk-sc"],
        LineHeightMultiplier: 1.30f,
        BaseSizeScale: 1.00f,
        AllowWordBreakAnywhere: false);

    private static readonly LocaleFontProfile CyrillicProfile = new(
        LocaleScriptFamily.Cyrillic,
        "cyrillic",
        ["cyrillic", "latin", "cjk-sc"],
        LineHeightMultiplier: 1.22f,
        BaseSizeScale: 1.00f,
        AllowWordBreakAnywhere: false);

    /// <summary>
    ///     根据语言标识（BCP-47、Godot locale、Steam 语言码或显示别名）解析对应的字体与排版配置文件。
    /// </summary>
    /// <param name="locale">语言标识字符串。</param>
    /// <returns>匹配的 <see cref="LocaleFontProfile" />；空值或未知语言回退至拉丁默认配置。</returns>
    public static LocaleFontProfile ResolveForLocale(string? locale)
    {
        var normalized = LocaleDetectionRules.NormalizeLocaleTag(locale);
        if (normalized.Length == 0)
        {
            return LatinProfile;
        }

        if (LocaleDetectionRules.IsTraditionalChineseTag(normalized))
        {
            return TraditionalChineseProfile;
        }

        if (LocaleDetectionRules.IsSimplifiedChineseTag(normalized))
        {
            return SimplifiedChineseProfile;
        }

        var primary = LocaleDetectionRules.ExtractPrimaryLanguage(normalized);
        return primary switch
        {
            "ja" => JapaneseProfile,
            "ko" => KoreanProfile,
            "ru" or "uk" or "be" or "bg" or "sr" or "mk" => CyrillicProfile,
            _ => LatinProfile,
        };
    }
}
