// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Core.Localization;

/// <summary>
///     BCP-47 语言标签回退链构造工具，用于将具体区域标签逐级截断为父级语言标签并衔接默认回退语言。
/// </summary>
/// <remarks>
///     例如输入 <c>zh-Hans-CN</c> 且默认回退为 <c>en</c> 时，生成的回退链为
///     <c>["zh-Hans-CN", "zh-Hans", "zh", "en"]</c>。
///     下划线分隔符（例如 <c>zh_Hans_CN</c>）会先保留原始输入，再展开标准连字符形式的 BCP-47 父级链，
///     以兼容历史目录命名与标准 BCP-47 标签。
/// </remarks>
public static class Bcp47LocaleFallbackChain
{
    /// <summary>
    ///     构造指定 locale 的有序回退链（从最具体到最通用，按不区分大小写去重）。
    /// </summary>
    /// <param name="locale">目标 locale 代码。</param>
    /// <param name="fallbackLocale">可选的最终默认回退 locale 代码；为空或已在链中时省略。</param>
    /// <returns>从最具体到最通用的不可变回退链列表。</returns>
    /// <exception cref="ArgumentException">当 <paramref name="locale" /> 为空白时抛出。</exception>
    public static IReadOnlyList<string> Build(string locale, string? fallbackLocale = null)
    {
        if (string.IsNullOrWhiteSpace(locale))
        {
            throw new ArgumentException("Locale cannot be null or whitespace.", nameof(locale));
        }

        var trimmed = locale.Trim();
        var chain = new List<string>(4);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        AddUnique(chain, seen, trimmed);

        var canonical = trimmed.Replace('_', '-');
        AddUnique(chain, seen, canonical);

        var current = canonical;
        while (true)
        {
            var lastSeparator = current.LastIndexOf('-');
            if (lastSeparator <= 0)
            {
                break;
            }

            current = current[..lastSeparator];
            // 跳过 BCP-47 扩展单字符子标签（例如 -u-、-t-、-x-），避免将孤立扩展标识当作独立语言目录。
            if (IsSingleSubtagExtensionSuffix(current))
            {
                continue;
            }

            AddUnique(chain, seen, current);
        }

        if (!string.IsNullOrWhiteSpace(fallbackLocale))
        {
            var trimmedFallback = fallbackLocale.Trim();
            AddUnique(chain, seen, trimmedFallback);
        }

        return chain.AsReadOnly();
    }

    private static bool IsSingleSubtagExtensionSuffix(string tag)
    {
        var lastDash = tag.LastIndexOf('-');
        return lastDash >= 0 && tag.Length - lastDash - 1 == 1;
    }

    private static void AddUnique(List<string> chain, HashSet<string> seen, string value)
    {
        if (!string.IsNullOrWhiteSpace(value) && seen.Add(value))
        {
            chain.Add(value);
        }
    }
}
