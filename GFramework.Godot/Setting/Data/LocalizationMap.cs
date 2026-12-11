// Copyright (c) 2026 GeWuYou
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// 
//     http://www.apache.org/licenses/LICENSE-2.0
// 
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System;
using System.Collections.Generic;

namespace GFramework.Godot.Setting.Data;

/// <summary>
///     本地化映射设置
/// </summary>
public class LocalizationMap
{
    private const string DefaultFrameworkLanguage = "eng";
    private const string DefaultGodotLocale = "en";
    private readonly Dictionary<string, string> _frameworkLanguageMap;
    private readonly Dictionary<string, string> _languageMap;

    /// <summary>
    ///     使用默认的 Godot locale 与框架语言码映射初始化本地化设置。
    /// </summary>
    public LocalizationMap()
        : this(CreateDefaultLanguageMap(), CreateDefaultFrameworkLanguageMap())
    {
    }

    /// <summary>
    ///     使用外部提供的映射初始化本地化设置。
    ///     构造函数会复制输入字典，避免调用方在实例创建后继续修改内部状态。
    /// </summary>
    /// <param name="languageMap">用户语言到 Godot locale 的映射。</param>
    /// <param name="frameworkLanguageMap">用户语言到 GFramework 本地化语言码的映射。</param>
    /// <exception cref="ArgumentNullException">
    ///     当 <paramref name="languageMap" /> 或 <paramref name="frameworkLanguageMap" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    public LocalizationMap(
        IReadOnlyDictionary<string, string> languageMap,
        IReadOnlyDictionary<string, string> frameworkLanguageMap)
    {
        ArgumentNullException.ThrowIfNull(languageMap);
        ArgumentNullException.ThrowIfNull(frameworkLanguageMap);

        // 复制外部输入，避免公共属性把可变集合直接暴露给调用方。
        _languageMap = new Dictionary<string, string>(languageMap, StringComparer.Ordinal);
        _frameworkLanguageMap = new Dictionary<string, string>(frameworkLanguageMap, StringComparer.Ordinal);
    }

    /// <summary>
    ///     获取用户语言到 Godot locale 的只读映射表。
    /// </summary>
    public IReadOnlyDictionary<string, string> LanguageMap => _languageMap;

    /// <summary>
    ///     获取用户语言到 GFramework 本地化语言码的只读映射表。
    /// </summary>
    public IReadOnlyDictionary<string, string> FrameworkLanguageMap => _frameworkLanguageMap;

    /// <summary>
    ///     解析用户保存的语言值对应的 Godot locale。
    /// </summary>
    /// <remarks>
    ///     优先匹配当前映射表的键与值；未命中时先检查对侧映射共享键，再在当前映射表内按常见标准 locale 别名解析，
    ///     最后回退为对侧映射的共享键别名，既支持双表不同键配置，也保持自定义框架语言码与 Godot locale 一致。
    /// </remarks>
    /// <param name="storedLanguage">设置系统中保存的语言值。</param>
    /// <returns>对应的 Godot locale；未知值时回退为英文。</returns>
    public string ResolveGodotLocale(string? storedLanguage)
    {
        return ResolveGodotLocale(storedLanguage, fallbackLocale: null);
    }

    /// <summary>
    ///     解析用户保存的语言值对应的 Godot locale，并在输入为空或未知时使用调用方指定的默认 locale 回退。
    /// </summary>
    /// <param name="storedLanguage">设置系统中保存的语言值。</param>
    /// <param name="fallbackLocale">未知或空语言时的回退语言显示名或 locale 代码；为空时回退至默认英文。</param>
    /// <returns>对应的 Godot locale。</returns>
    public string ResolveGodotLocale(string? storedLanguage, string? fallbackLocale)
    {
        var effectiveFallback = string.IsNullOrWhiteSpace(fallbackLocale)
            ? DefaultGodotLocale
            : ResolveFromMaps(_languageMap, _frameworkLanguageMap, fallbackLocale, fallbackLocale.Trim());
        return ResolveFromMaps(_languageMap, _frameworkLanguageMap, storedLanguage, effectiveFallback);
    }

    /// <summary>
    ///     解析用户保存的语言值对应的框架语言码。
    /// </summary>
    /// <remarks>
    ///     优先匹配当前映射表的键与值；未命中时先检查对侧映射共享键，再在当前映射表内按常见标准 locale 别名解析，
    ///     最后回退为对侧映射的共享键别名，既支持双表不同键配置，也保持自定义框架语言码与 Godot locale 一致。
    /// </remarks>
    /// <param name="storedLanguage">设置系统中保存的语言值。</param>
    /// <returns>对应的框架语言码；未知值时回退为英文。</returns>
    public string ResolveFrameworkLanguage(string? storedLanguage)
    {
        return ResolveFrameworkLanguage(storedLanguage, fallbackLanguage: null);
    }

    /// <summary>
    ///     解析用户保存的语言值对应的框架语言码，并在输入为空或未知时使用调用方指定的默认语言回退。
    /// </summary>
    /// <param name="storedLanguage">设置系统中保存的语言值。</param>
    /// <param name="fallbackLanguage">未知或空语言时的回退语言显示名、locale 或框架语言码；为空时回退至默认英文。</param>
    /// <returns>对应的框架语言码。</returns>
    public string ResolveFrameworkLanguage(string? storedLanguage, string? fallbackLanguage)
    {
        var effectiveFallback = string.IsNullOrWhiteSpace(fallbackLanguage)
            ? DefaultFrameworkLanguage
            : ResolveFromMaps(_frameworkLanguageMap, _languageMap, fallbackLanguage, fallbackLanguage.Trim());
        return ResolveFromMaps(_frameworkLanguageMap, _languageMap, storedLanguage, effectiveFallback);
    }

    private static string ResolveFromMaps(
        Dictionary<string, string> targetMap,
        Dictionary<string, string> peerMap,
        string? storedLanguage,
        string defaultValue)
    {
        if (string.IsNullOrWhiteSpace(storedLanguage))
        {
            return defaultValue;
        }

        var trimmed = storedLanguage.Trim();
        if (TryResolveFromMap(targetMap, trimmed, out var mapped))
        {
            return mapped;
        }

        if (TryFindValueByValue(targetMap, trimmed, out var exactValue))
        {
            return exactValue;
        }

        if (TryResolveSharedPeerKey(targetMap, peerMap, trimmed, out var peerMapped))
        {
            return peerMapped;
        }

        Func<string, bool>? groupMatcher = IsEnglishLocale(trimmed)
            ? IsEnglishLocale
            : IsSimplifiedChineseLocale(trimmed)
                ? IsSimplifiedChineseLocale
                : null;

        if (groupMatcher is not null)
        {
            // 当两张映射表存在共享候选键时，按 Ordinal 字典序确定性选出同一个共享键，
            // 避免因两表枚举顺序相反导致 Godot 侧与框架侧解析到不同语言条目。
            if (TryResolveDeterministicSharedKey(targetMap, peerMap, groupMatcher, out var sharedCanonicalValue))
            {
                return sharedCanonicalValue;
            }

            // 若两表使用不同键（无共享候选键），则保留当前映射表自身的标准 locale 匹配。
            if (TryFindValueByPredicate(targetMap, groupMatcher, out var canonicalValue))
            {
                return canonicalValue;
            }
        }

        return defaultValue;
    }

    private static bool TryResolveFromMap(
        Dictionary<string, string> map,
        string key,
        out string value)
    {
        if (map.TryGetValue(key, out value!))
        {
            return true;
        }

        foreach (var pair in map)
        {
            if (string.Equals(pair.Key, key, StringComparison.OrdinalIgnoreCase))
            {
                value = pair.Value;
                return true;
            }
        }

        value = string.Empty;
        return false;
    }

    private static bool TryFindValueByValue(
        Dictionary<string, string> map,
        string input,
        out string value)
    {
        foreach (var pair in map)
        {
            if (string.Equals(pair.Value, input, StringComparison.OrdinalIgnoreCase))
            {
                value = pair.Value;
                return true;
            }
        }

        value = string.Empty;
        return false;
    }

    private static bool TryResolveSharedPeerKey(
        Dictionary<string, string> targetMap,
        Dictionary<string, string> peerMap,
        string input,
        out string value)
    {
        foreach (var pair in peerMap)
        {
            if ((string.Equals(pair.Key, input, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(pair.Value, input, StringComparison.OrdinalIgnoreCase)) &&
                targetMap.TryGetValue(pair.Key, out var targetValue))
            {
                value = targetValue;
                return true;
            }
        }

        value = string.Empty;
        return false;
    }

    private static bool TryResolveDeterministicSharedKey(
        Dictionary<string, string> targetMap,
        Dictionary<string, string> peerMap,
        Func<string, bool> predicate,
        out string value)
    {
        string? selectedKey = null;
        string? selectedValue = null;

        foreach (var pair in targetMap)
        {
            if (!peerMap.TryGetValue(pair.Key, out var peerValue))
            {
                continue;
            }

            if (!predicate(pair.Key) && !predicate(pair.Value) && !predicate(peerValue))
            {
                continue;
            }

            if (selectedKey is null || StringComparer.Ordinal.Compare(pair.Key, selectedKey) < 0)
            {
                selectedKey = pair.Key;
                selectedValue = pair.Value;
            }
        }

        if (selectedValue is not null)
        {
            value = selectedValue;
            return true;
        }

        value = string.Empty;
        return false;
    }

    private static bool TryFindValueByPredicate(
        Dictionary<string, string> map,
        Func<string, bool> predicate,
        out string value)
    {
        string? selectedKey = null;
        string? selectedValue = null;

        foreach (var pair in map)
        {
            if (!predicate(pair.Key) && !predicate(pair.Value))
            {
                continue;
            }

            if (selectedKey is null || StringComparer.Ordinal.Compare(pair.Key, selectedKey) < 0)
            {
                selectedKey = pair.Key;
                selectedValue = pair.Value;
            }
        }

        if (selectedValue is not null)
        {
            value = selectedValue;
            return true;
        }

        value = string.Empty;
        return false;
    }

    private static bool IsEnglishLocale(string input)
    {
        return string.Equals(input, "en", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(input, "eng", StringComparison.OrdinalIgnoreCase) ||
               input.StartsWith("en_", StringComparison.OrdinalIgnoreCase) ||
               input.StartsWith("en-", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsSimplifiedChineseLocale(string input)
    {
        return string.Equals(input, "zh", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(input, "zhs", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(input, "zh_CN", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(input, "zh-CN", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(input, "zh_Hans", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(input, "zh-Hans", StringComparison.OrdinalIgnoreCase);
    }

    private static Dictionary<string, string> CreateDefaultLanguageMap()
    {
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "简体中文", "zh_CN" },
            { "English", "en" },
        };
    }

    private static Dictionary<string, string> CreateDefaultFrameworkLanguageMap()
    {
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "简体中文", "zhs" },
            { "English", "eng" },
        };
    }
}
