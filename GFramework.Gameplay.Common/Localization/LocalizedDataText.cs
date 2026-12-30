// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;

namespace GFramework.Gameplay.Common.Localization;

/// <summary>
///     纯 C# 内联多语言数据文本容器，适用于配置表或内容包中直接携带多语言译文字典的条目，
///     按最长前缀匹配、默认语言回退、默认文本与首个有效译文的确定性链条解析文本。
/// </summary>
public sealed class LocalizedDataText
{
    private readonly Dictionary<string, string> _translations;
    private readonly string[] _orderedKeys;
    private readonly string[] _nonEmptyKeys;

    /// <summary>
    ///     使用多语言映射与可选默认回退文本初始化内联多语言数据文本。
    /// </summary>
    /// <param name="translations">语言标识到译文的映射（会复制并忽略空键）。</param>
    /// <param name="defaultText">当目标语言与默认回退语言均未命中时的保底文本。</param>
    public LocalizedDataText(
        IReadOnlyDictionary<string, string>? translations = null,
        string? defaultText = null)
    {
        _translations = new Dictionary<string, string>(StringComparer.Ordinal);
        if (translations is not null)
        {
            foreach (var pair in translations)
            {
                if (!string.IsNullOrWhiteSpace(pair.Key) && pair.Value is not null)
                {
                    _translations[pair.Key.Trim()] = pair.Value;
                }
            }
        }

        _orderedKeys = [.. _translations.Keys.Order(StringComparer.Ordinal)];
        _nonEmptyKeys =
        [
            .. _orderedKeys.Where(key => !string.IsNullOrWhiteSpace(_translations[key])),
        ];
        DefaultText = defaultText ?? string.Empty;
    }

    /// <summary>获取所有已录入的语言键到译文的只读字典。</summary>
    public IReadOnlyDictionary<string, string> Translations => _translations;

    /// <summary>获取显式配置的保底默认文本。</summary>
    public string DefaultText
    {
        get;
    }

    /// <summary>获取当前是否未包含任何非空译文与默认文本。</summary>
    public bool IsEmpty => _nonEmptyKeys.Length == 0 && string.IsNullOrWhiteSpace(DefaultText);

    /// <summary>从单一固定文本创建不依赖语言键的 <see cref="LocalizedDataText" />。</summary>
    /// <param name="text">默认文本。</param>
    /// <returns>新的 <see cref="LocalizedDataText" /> 实例。</returns>
    public static LocalizedDataText FromText(string? text) => new(translations: null, defaultText: text);

    /// <summary>从多语言字典与可选保底文本创建 <see cref="LocalizedDataText" />。</summary>
    /// <param name="translations">语言键到译文的映射。</param>
    /// <param name="defaultText">可选保底文本。</param>
    /// <returns>新的 <see cref="LocalizedDataText" /> 实例。</returns>
    public static LocalizedDataText FromDictionary(
        IReadOnlyDictionary<string, string> translations,
        string? defaultText = null)
    {
        ArgumentNullException.ThrowIfNull(translations);
        return new LocalizedDataText(translations, defaultText);
    }

    /// <summary>
    ///     解析指定语言对应的最佳文本；若未命中则依次回退至 <paramref name="fallbackLocale" />、
    ///     <see cref="DefaultText" /> 与按字典序确定的首个非空译文。
    /// </summary>
    /// <param name="locale">目标语言标识（支持 BCP-47、Godot locale 与 Steam 语言名）。</param>
    /// <param name="fallbackLocale">目标语言未命中时的二级回退语言（默认 <c>"en"</c>）。</param>
    /// <returns>解析得到的本地化文本；无任何可用文本时返回空字符串。</returns>
    public string Resolve(string? locale, string? fallbackLocale = "en")
    {
        if (TryResolve(locale, fallbackLocale, out var resolved))
        {
            return resolved;
        }

        return string.Empty;
    }

    /// <summary>
    ///     尝试解析指定语言或回退链路对应的有效文本。
    /// </summary>
    /// <param name="locale">目标语言标识。</param>
    /// <param name="fallbackLocale">二级回退语言标识。</param>
    /// <param name="text">解析成功时输出文本；失败时输出空字符串。</param>
    /// <returns>成功解析到非空文本返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    public bool TryResolve(string? locale, string? fallbackLocale, out string text)
    {
        if (_nonEmptyKeys.Length > 0)
        {
            var matchedKey = LocaleDetectionRules.DetectBestLocale(
                [locale, fallbackLocale],
                _nonEmptyKeys,
                fallbackLocale: string.Empty);

            if (matchedKey.Length > 0 &&
                _translations.TryGetValue(matchedKey, out var matchedText) &&
                !string.IsNullOrWhiteSpace(matchedText))
            {
                text = matchedText;
                return true;
            }
        }

        if (!string.IsNullOrWhiteSpace(DefaultText))
        {
            text = DefaultText;
            return true;
        }

        if (_nonEmptyKeys.Length > 0)
        {
            text = _translations[_nonEmptyKeys[0]];
            return true;
        }

        text = string.Empty;
        return false;
    }
}
