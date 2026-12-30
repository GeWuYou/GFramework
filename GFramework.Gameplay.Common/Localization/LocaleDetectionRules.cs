// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;

namespace GFramework.Gameplay.Common.Localization;

/// <summary>
///     纯 C# 区域语言检测与规范化规则：
///     支持 Steam 客户端语言名、OS 区域标识与常见显示别名规范化，以及基于最长前缀与书写体系亲和度的最佳语言匹配。
/// </summary>
public static class LocaleDetectionRules
{
    private static readonly Dictionary<string, string> KnownAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        // Steam API language names
        ["schinese"] = "zh-Hans",
        ["tchinese"] = "zh-Hant",
        ["english"] = "en",
        ["japanese"] = "ja",
        ["koreana"] = "ko",
        ["korean"] = "ko",
        ["french"] = "fr",
        ["german"] = "de",
        ["spanish"] = "es",
        ["latam"] = "es-419",
        ["brazilian"] = "pt-BR",
        ["portuguese"] = "pt",
        ["russian"] = "ru",
        ["italian"] = "it",
        ["polish"] = "pl",
        ["turkish"] = "tr",
        ["dutch"] = "nl",
        ["thai"] = "th",
        ["vietnamese"] = "vi",
        ["ukrainian"] = "uk",

        // Common display names & ISO-639-2/legacy codes
        ["简体中文"] = "zh-Hans",
        ["中文(简体)"] = "zh-Hans",
        ["zhs"] = "zh-Hans",
        ["zh-cn"] = "zh-Hans-CN",
        ["zh-sg"] = "zh-Hans-SG",
        ["繁體中文"] = "zh-Hant",
        ["繁体中文"] = "zh-Hant",
        ["正體中文"] = "zh-Hant",
        ["zht"] = "zh-Hant",
        ["zh-tw"] = "zh-Hant-TW",
        ["zh-hk"] = "zh-Hant-HK",
        ["zh-mo"] = "zh-Hant-MO",
        ["eng"] = "en",
        ["jpn"] = "ja",
        ["jp"] = "ja",
        ["日本語"] = "ja",
        ["kor"] = "ko",
        ["kr"] = "ko",
        ["한국어"] = "ko",
        ["fra"] = "fr",
        ["fre"] = "fr",
        ["français"] = "fr",
        ["francais"] = "fr",
        ["deu"] = "de",
        ["ger"] = "de",
        ["deutsch"] = "de",
        ["spa"] = "es",
        ["español"] = "es",
        ["espanol"] = "es",
        ["por"] = "pt",
        ["português"] = "pt",
        ["portugues"] = "pt",
        ["rus"] = "ru",
        ["русский"] = "ru",
        ["ita"] = "it",
        ["italiano"] = "it",
        ["pol"] = "pl",
        ["polski"] = "pl",
        ["tur"] = "tr",
        ["türkçe"] = "tr",
        ["turkce"] = "tr",
    };

    /// <summary>
    ///     将任意原始语言字符串（Steam 语言名、Godot locale、OS 区域字符串或本地化名称）规范化为连字符分隔的 BCP-47 风格标签。
    /// </summary>
    /// <param name="rawLocale">原始语言或区域字符串（允许附带编码后缀如 <c>zh_CN.UTF-8</c>）。</param>
    /// <returns>规范化后的语言标签；输入为空白时返回空字符串。</returns>
    public static string NormalizeLocaleTag(string? rawLocale)
    {
        if (string.IsNullOrWhiteSpace(rawLocale))
        {
            return string.Empty;
        }

        var trimmed = rawLocale.Trim();

        // 剥离 POSIX 编码与修饰后缀（例如 zh_CN.UTF-8@euro）。
        var dotIndex = trimmed.IndexOf('.', StringComparison.Ordinal);
        if (dotIndex > 0)
        {
            trimmed = trimmed[..dotIndex];
        }

        var atIndex = trimmed.IndexOf('@', StringComparison.Ordinal);
        if (atIndex > 0)
        {
            trimmed = trimmed[..atIndex];
        }

        var hyphenated = trimmed.Replace('_', '-');
        if (KnownAliases.TryGetValue(hyphenated, out var aliased))
        {
            return aliased;
        }

        var parts = hyphenated.Split('-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return string.Empty;
        }

        var formatted = new string[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            formatted[i] = FormatSubtag(parts[i], i);
        }

        var canonical = string.Join('-', formatted);
        return KnownAliases.TryGetValue(canonical, out var canonicalAlias)
            ? canonicalAlias
            : canonical;
    }

    /// <summary>
    ///     按“Steam 客户端语言优先、其次操作系统语言、最后回退语言”的顺序，使用最长前缀匹配从受支持语言列表中选择最佳语言。
    /// </summary>
    /// <param name="steamLanguage">可选 Steam 语言字符串（例如 <c>"schinese"</c>、<c>"tchinese"</c>、<c>"japanese"</c>）。</param>
    /// <param name="osLocale">可选操作系统区域字符串（例如 <c>"zh_CN"</c>、<c>"en-US"</c>、<c>"pt_BR"</c>）。</param>
    /// <param name="supportedLocales">游戏受支持的语言标识列表（返回值将保持列表中原有写法）。</param>
    /// <param name="fallbackLocale">所有候选均未命中时的默认回退语言。</param>
    /// <returns>受支持列表中最匹配的语言条目；无匹配时返回 <paramref name="fallbackLocale" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="supportedLocales" /> 为 <see langword="null" /> 时抛出。</exception>
    public static string DetectBestLocale(
        string? steamLanguage,
        string? osLocale,
        IReadOnlyList<string> supportedLocales,
        string fallbackLocale)
    {
        ArgumentNullException.ThrowIfNull(supportedLocales);
        return DetectBestLocale([steamLanguage, osLocale], supportedLocales, fallbackLocale);
    }

    /// <summary>
    ///     按给定优先级依次评估多个候选语言，使用最长前缀与中文简繁书写体系亲和度从受支持列表中选出最佳匹配。
    /// </summary>
    /// <param name="candidates">按优先级从高到低排列的候选语言序列。</param>
    /// <param name="supportedLocales">游戏受支持的语言标识列表（返回值保留列表中的原始格式）。</param>
    /// <param name="fallbackLocale">所有候选均未命中时的默认回退语言。</param>
    /// <returns>受支持列表中最匹配的语言条目；无匹配时返回 <paramref name="fallbackLocale" />。</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="candidates" /> 或 <paramref name="supportedLocales" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    public static string DetectBestLocale(
        IEnumerable<string?> candidates,
        IReadOnlyList<string> supportedLocales,
        string fallbackLocale)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(supportedLocales);

        if (supportedLocales.Count == 0)
        {
            return fallbackLocale;
        }

        var normalizedSupported = new List<(string Original, string Normalized, string[] Subtags)>(supportedLocales.Count);
        for (var i = 0; i < supportedLocales.Count; i++)
        {
            var original = supportedLocales[i];
            if (string.IsNullOrWhiteSpace(original))
            {
                continue;
            }

            var norm = NormalizeLocaleTag(original);
            if (norm.Length == 0)
            {
                continue;
            }

            normalizedSupported.Add((original, norm, norm.Split('-')));
        }

        if (normalizedSupported.Count == 0)
        {
            return fallbackLocale;
        }

        foreach (var candidate in candidates)
        {
            if (TryMatchLongestPrefix(candidate, normalizedSupported, out var matched))
            {
                return matched;
            }
        }

        return fallbackLocale;
    }

    /// <summary>提取规范化语言标签的主语言子标签（小写）。</summary>
    /// <param name="normalizedTag">已规范化的语言标签。</param>
    /// <returns>主语言子标签，空串时返回空串。</returns>
    internal static string ExtractPrimaryLanguage(string normalizedTag)
    {
        if (string.IsNullOrEmpty(normalizedTag))
        {
            return string.Empty;
        }

        var dash = normalizedTag.IndexOf('-', StringComparison.Ordinal);
        return (dash >= 0 ? normalizedTag[..dash] : normalizedTag).ToLowerInvariant();
    }

    /// <summary>判断规范化标签是否属于繁体中文书写体系。</summary>
    /// <param name="normalizedTag">已规范化的语言标签。</param>
    /// <returns>属于繁体中文返回 <see langword="true" />。</returns>
    internal static bool IsTraditionalChineseTag(string normalizedTag)
    {
        return normalizedTag.StartsWith("zh-Hant", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(normalizedTag, "zh-TW", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(normalizedTag, "zh-HK", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(normalizedTag, "zh-MO", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>判断规范化标签是否属于简体中文书写体系（含未显式指定地区的通用 <c>zh</c>）。</summary>
    /// <param name="normalizedTag">已规范化的语言标签。</param>
    /// <returns>属于简体中文返回 <see langword="true" />。</returns>
    internal static bool IsSimplifiedChineseTag(string normalizedTag)
    {
        return string.Equals(normalizedTag, "zh", StringComparison.OrdinalIgnoreCase) ||
               normalizedTag.StartsWith("zh-Hans", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(normalizedTag, "zh-CN", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(normalizedTag, "zh-SG", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryMatchLongestPrefix(
        string? rawCandidate,
        List<(string Original, string Normalized, string[] Subtags)> supported,
        out string matchedOriginal)
    {
        var normalizedCandidate = NormalizeLocaleTag(rawCandidate);
        if (normalizedCandidate.Length == 0)
        {
            matchedOriginal = string.Empty;
            return false;
        }

        var candidateSubtags = normalizedCandidate.Split('-');
        var bestScore = -1;
        string? bestMatch = null;

        for (var i = 0; i < supported.Count; i++)
        {
            var (original, norm, subtags) = supported[i];
            var score = ScoreLocaleMatch(normalizedCandidate, candidateSubtags, norm, subtags);
            if (score > bestScore)
            {
                bestScore = score;
                bestMatch = original;
            }
        }

        if (bestScore > 0 && bestMatch is not null)
        {
            matchedOriginal = bestMatch;
            return true;
        }

        matchedOriginal = string.Empty;
        return false;
    }

    private static int ScoreLocaleMatch(
        string candidateNormalized,
        string[] candidateSubtags,
        string supportedNormalized,
        string[] supportedSubtags)
    {
        if (string.Equals(candidateNormalized, supportedNormalized, StringComparison.OrdinalIgnoreCase))
        {
            return 1000 + (supportedSubtags.Length * 10);
        }

        // 主语言必须一致才具备前缀匹配资格。
        if (!string.Equals(candidateSubtags[0], supportedSubtags[0], StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        var commonPrefix = 0;
        var minLen = Math.Min(candidateSubtags.Length, supportedSubtags.Length);
        for (var i = 0; i < minLen; i++)
        {
            if (string.Equals(candidateSubtags[i], supportedSubtags[i], StringComparison.OrdinalIgnoreCase))
            {
                commonPrefix++;
            }
            else
            {
                break;
            }
        }

        // 支持项比候选更具体但后段冲突（例如候选 en-US vs 支持项 en-GB）应低于通用支持项 en。
        var isSupportedPrefixOfCandidate = commonPrefix == supportedSubtags.Length;
        if (isSupportedPrefixOfCandidate)
        {
            return 500 + (commonPrefix * 50);
        }

        var isCandidatePrefixOfSupported = commonPrefix == candidateSubtags.Length;
        if (isCandidatePrefixOfSupported)
        {
            // 中文简繁优先同书写体系（例如候选 zh-Hans 优先匹配 zh-Hans-CN 而非 zh-Hant-TW）。
            return 400 + (commonPrefix * 40) - (supportedSubtags.Length - candidateSubtags.Length);
        }

        // 中文主语言相同但脚本冲突（例如 zh-Hant-TW vs zh-Hans-CN）：降权为最低主语言回退，确保同脚本或通用 zh 优先。
        if (string.Equals(candidateSubtags[0], "zh", StringComparison.OrdinalIgnoreCase) &&
            IsTraditionalChineseTag(candidateNormalized) != IsTraditionalChineseTag(supportedNormalized))
        {
            return 50;
        }

        return 100 + (commonPrefix * 25);
    }

    private static string FormatSubtag(string subtag, int index)
    {
        if (index == 0)
        {
            return subtag.ToLowerInvariant();
        }

        if (subtag.Length == 4 && IsAllAsciiLetters(subtag))
        {
            // ISO 15924 script subtag (e.g. Hans, Hant)
            return char.ToUpperInvariant(subtag[0]) + subtag[1..].ToLowerInvariant();
        }

        if (subtag.Length == 2 && IsAllAsciiLetters(subtag))
        {
            // ISO 3166-1 region subtag (e.g. CN, TW, US, BR)
            return subtag.ToUpperInvariant();
        }

        if (subtag.Length == 3 && IsAllAsciiDigits(subtag))
        {
            // UN M.49 numeric region subtag (e.g. 419)
            return subtag;
        }

        return subtag.ToLower(CultureInfo.InvariantCulture);
    }

    private static bool IsAllAsciiLetters(string value)
    {
        for (var i = 0; i < value.Length; i++)
        {
            if (!char.IsAsciiLetter(value[i]))
            {
                return false;
            }
        }

        return value.Length > 0;
    }

    private static bool IsAllAsciiDigits(string value)
    {
        for (var i = 0; i < value.Length; i++)
        {
            if (!char.IsAsciiDigit(value[i]))
            {
                return false;
            }
        }

        return value.Length > 0;
    }
}
