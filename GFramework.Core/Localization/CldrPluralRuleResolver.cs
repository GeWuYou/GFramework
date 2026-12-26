// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Globalization;
using GFramework.Core.Abstractions.Localization;

namespace GFramework.Core.Localization;

/// <summary>
///     基于 Unicode CLDR 基数复数规则的默认 <see cref="IPluralRuleResolver" /> 实现。
/// </summary>
/// <remarks>
///     无状态、线程安全且不依赖反射，可直接用于 NativeAOT 与高并发本地化读取路径。
///     覆盖东亚无复数变化语系（中/日/韩/越/泰等）、日耳曼/罗曼语系（英/德/西/意/法等）、
///     斯拉夫语系（俄/乌/波/捷/斯洛伐克等）、阿拉伯语及威尔士语的常用 CLDR 基数分类规则。
/// </remarks>
public sealed class CldrPluralRuleResolver : IPluralRuleResolver
{
    /// <summary>
    ///     获取全局共享的默认无状态 CLDR 复数规则解析器实例。
    /// </summary>
    public static CldrPluralRuleResolver Default { get; } = new();

    /// <inheritdoc />
    public LocalizationPluralCategory Resolve(CultureInfo culture, long count)
    {
        ArgumentNullException.ThrowIfNull(culture);

        var language = NormalizeLanguageCode(culture);
        var abs = count == long.MinValue ? decimal.MaxValue : Math.Abs(count);
        return ResolveCore(language, abs, hasFraction: false);
    }

    /// <inheritdoc />
    public LocalizationPluralCategory Resolve(CultureInfo culture, decimal count)
    {
        ArgumentNullException.ThrowIfNull(culture);

        var language = NormalizeLanguageCode(culture);
        var abs = Math.Abs(count);
        var hasFraction = decimal.Truncate(abs) != abs;
        return ResolveCore(language, abs, hasFraction);
    }

    private static string NormalizeLanguageCode(CultureInfo culture)
    {
        var twoLetter = culture.TwoLetterISOLanguageName;
        if (string.IsNullOrEmpty(twoLetter)
            || string.Equals(twoLetter, "iv", StringComparison.OrdinalIgnoreCase))
        {
            return "en";
        }

        return twoLetter;
    }

    private static LocalizationPluralCategory ResolveCore(string language, decimal absValue, bool hasFraction)
    {
        if (IsInvariantOtherLanguage(language))
        {
            return LocalizationPluralCategory.Other;
        }

        if (string.Equals(language, "ar", StringComparison.OrdinalIgnoreCase))
        {
            return ResolveArabic(absValue, hasFraction);
        }

        if (IsEastSlavicLanguage(language))
        {
            return ResolveEastSlavic(absValue, hasFraction);
        }

        if (string.Equals(language, "pl", StringComparison.OrdinalIgnoreCase))
        {
            return ResolvePolish(absValue, hasFraction);
        }

        if (string.Equals(language, "cs", StringComparison.OrdinalIgnoreCase)
            || string.Equals(language, "sk", StringComparison.OrdinalIgnoreCase))
        {
            return ResolveCzechSlovak(absValue, hasFraction);
        }

        if (string.Equals(language, "cy", StringComparison.OrdinalIgnoreCase))
        {
            return ResolveWelsh(absValue, hasFraction);
        }

        if (IsZeroOrOneSingularLanguage(language))
        {
            var integerPart = decimal.Truncate(absValue);
            return integerPart is 0m or 1m
                ? LocalizationPluralCategory.One
                : LocalizationPluralCategory.Other;
        }

        return !hasFraction && absValue == 1m
            ? LocalizationPluralCategory.One
            : LocalizationPluralCategory.Other;
    }

    private static bool IsInvariantOtherLanguage(string language)
    {
        return language.ToLowerInvariant() switch
        {
            "zh" or "ja" or "ko" or "vi" or "th" or "id" or "ms" or "tr" or "km" or "lo" or "my" or "bo" or "dz" => true,
            _ => false,
        };
    }

    private static bool IsEastSlavicLanguage(string language)
    {
        return language.ToLowerInvariant() switch
        {
            "ru" or "uk" or "be" or "sr" or "hr" or "bs" => true,
            _ => false,
        };
    }

    private static bool IsZeroOrOneSingularLanguage(string language)
    {
        return language.ToLowerInvariant() switch
        {
            "fr" or "hi" or "fa" or "hy" => true,
            _ => false,
        };
    }

    private static LocalizationPluralCategory ResolveArabic(decimal absValue, bool hasFraction)
    {
        if (hasFraction)
        {
            return LocalizationPluralCategory.Other;
        }

        if (absValue == 0m)
        {
            return LocalizationPluralCategory.Zero;
        }

        if (absValue == 1m)
        {
            return LocalizationPluralCategory.One;
        }

        if (absValue == 2m)
        {
            return LocalizationPluralCategory.Two;
        }

        var mod100 = absValue % 100m;
        if (mod100 is >= 3m and <= 10m)
        {
            return LocalizationPluralCategory.Few;
        }

        if (mod100 is >= 11m and <= 99m)
        {
            return LocalizationPluralCategory.Many;
        }

        return LocalizationPluralCategory.Other;
    }

    private static LocalizationPluralCategory ResolveEastSlavic(decimal absValue, bool hasFraction)
    {
        if (hasFraction)
        {
            return LocalizationPluralCategory.Other;
        }

        var mod10 = absValue % 10m;
        var mod100 = absValue % 100m;

        if (mod10 == 1m && mod100 != 11m)
        {
            return LocalizationPluralCategory.One;
        }

        if (mod10 is >= 2m and <= 4m && (mod100 < 12m || mod100 > 14m))
        {
            return LocalizationPluralCategory.Few;
        }

        return LocalizationPluralCategory.Many;
    }

    private static LocalizationPluralCategory ResolvePolish(decimal absValue, bool hasFraction)
    {
        if (hasFraction)
        {
            return LocalizationPluralCategory.Other;
        }

        if (absValue == 1m)
        {
            return LocalizationPluralCategory.One;
        }

        var mod10 = absValue % 10m;
        var mod100 = absValue % 100m;

        if (mod10 is >= 2m and <= 4m && (mod100 < 12m || mod100 > 14m))
        {
            return LocalizationPluralCategory.Few;
        }

        return LocalizationPluralCategory.Many;
    }

    private static LocalizationPluralCategory ResolveCzechSlovak(decimal absValue, bool hasFraction)
    {
        if (hasFraction)
        {
            return LocalizationPluralCategory.Many;
        }

        if (absValue == 1m)
        {
            return LocalizationPluralCategory.One;
        }

        if (absValue is >= 2m and <= 4m)
        {
            return LocalizationPluralCategory.Few;
        }

        return LocalizationPluralCategory.Other;
    }

    private static LocalizationPluralCategory ResolveWelsh(decimal absValue, bool hasFraction)
    {
        if (hasFraction)
        {
            return LocalizationPluralCategory.Other;
        }

        return absValue switch
        {
            0m => LocalizationPluralCategory.Zero,
            1m => LocalizationPluralCategory.One,
            2m => LocalizationPluralCategory.Two,
            3m => LocalizationPluralCategory.Few,
            6m => LocalizationPluralCategory.Many,
            _ => LocalizationPluralCategory.Other,
        };
    }
}
