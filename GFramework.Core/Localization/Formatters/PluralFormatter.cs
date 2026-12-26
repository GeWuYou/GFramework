// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using GFramework.Core.Abstractions.Localization;

namespace GFramework.Core.Localization.Formatters;

/// <summary>
///     复数格式化器，兼容双段式语法与 Unicode CLDR 分类语法。
/// </summary>
/// <remarks>
///     支持两种模板格式：
///     <list type="bullet">
///         <item><description>双段式：<c>{count:plural:singular|plural}</c>（例如 <c>{count:plural:item|items}</c>）。</description></item>
///         <item><description>CLDR 分类式：<c>{count:plural:zero=none|one=1 item|few=a few|many=many|other=items}</c>。</description></item>
///     </list>
/// </remarks>
/// <remarks>
///     初始化复数格式化器。
/// </remarks>
/// <param name="pluralRuleResolver">可选的 CLDR 复数规则解析器；为空时使用 <see cref="CldrPluralRuleResolver.Default" />。</param>
public class PluralFormatter(IPluralRuleResolver? pluralRuleResolver = null) : ILocalizationFormatter
{
    private readonly IPluralRuleResolver _pluralRuleResolver = pluralRuleResolver ?? CldrPluralRuleResolver.Default;

    /// <inheritdoc />
    public string Name => "plural";

    /// <inheritdoc />
    public bool TryFormat(string format, object value, IFormatProvider? provider, out string result)
    {
        result = string.Empty;

        if (string.IsNullOrEmpty(format) || value is not IConvertible convertible)
        {
            return false;
        }

        try
        {
            var number = convertible.ToDecimal(provider);
            var parts = format.Split('|');
            if (Array.Exists(parts, static part => part.Contains('=', StringComparison.Ordinal)))
            {
                return TryFormatCldr(parts, number, provider, out result);
            }

            if (parts.Length != 2)
            {
                return false;
            }

            result = Math.Abs(number) == 1m ? parts[0] : parts[1];
            return true;
        }
        catch
        {
            return false;
        }
    }

    private bool TryFormatCldr(
        string[] parts,
        decimal number,
        IFormatProvider? provider,
        out string result)
    {
        result = string.Empty;
        var map = new Dictionary<LocalizationPluralCategory, string>(parts.Length);

        foreach (var part in parts)
        {
            var eqIndex = part.IndexOf('=', StringComparison.Ordinal);
            if (eqIndex <= 0)
            {
                return false;
            }

            var categoryToken = part[..eqIndex].Trim();
            if (!TryParseCategory(categoryToken, out var category))
            {
                return false;
            }

            map[category] = part[(eqIndex + 1)..];
        }

        var culture = provider as CultureInfo ?? CultureInfo.InvariantCulture;
        var resolvedCategory = _pluralRuleResolver.Resolve(culture, number);
        if (map.TryGetValue(resolvedCategory, out var exact))
        {
            result = exact;
            return true;
        }

        if (map.TryGetValue(LocalizationPluralCategory.Other, out var fallback))
        {
            result = fallback;
            return true;
        }

        return false;
    }

    private static bool TryParseCategory(string token, out LocalizationPluralCategory category)
    {
        if (string.Equals(token, "zero", StringComparison.OrdinalIgnoreCase))
        {
            category = LocalizationPluralCategory.Zero;
            return true;
        }

        if (string.Equals(token, "one", StringComparison.OrdinalIgnoreCase))
        {
            category = LocalizationPluralCategory.One;
            return true;
        }

        if (string.Equals(token, "two", StringComparison.OrdinalIgnoreCase))
        {
            category = LocalizationPluralCategory.Two;
            return true;
        }

        if (string.Equals(token, "few", StringComparison.OrdinalIgnoreCase))
        {
            category = LocalizationPluralCategory.Few;
            return true;
        }

        if (string.Equals(token, "many", StringComparison.OrdinalIgnoreCase))
        {
            category = LocalizationPluralCategory.Many;
            return true;
        }

        if (string.Equals(token, "other", StringComparison.OrdinalIgnoreCase))
        {
            category = LocalizationPluralCategory.Other;
            return true;
        }

        category = LocalizationPluralCategory.Other;
        return false;
    }
}
