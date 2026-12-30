// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Game.Abstractions.Setting.Data;

/// <summary>
///     配置 <see cref="LocalizationSettings" /> 与本地化设置分组的默认语言及可选受支持语言列表。
/// </summary>
public sealed record LocalizationSettingsOptions
{
    /// <summary>
    ///     未显式配置时的历史兼容默认语言值（<c>"简体中文"</c>）。
    /// </summary>
    public const string LegacyDefaultLanguage = "简体中文";

    /// <summary>
    ///     获取或设置默认语言标识（默认保持历史兼容值 <c>"简体中文"</c>；设置后新建与重置将采用该语言）。
    /// </summary>
    public string DefaultLanguage { get; init; } = LegacyDefaultLanguage;

    /// <summary>
    ///     获取或设置允许选择的语言标识白名单；为 <see langword="null" /> 或空集合时不限制语言集合。
    /// </summary>
    public IReadOnlyList<string>? SupportedLanguages
    {
        get;
        init;
    }

    /// <summary>
    ///     解析规范化后的有效默认语言（空白时回退为 <see cref="LegacyDefaultLanguage" />）。
    /// </summary>
    /// <returns>非空默认语言标识。</returns>
    public string ResolveDefaultLanguage() =>
        string.IsNullOrWhiteSpace(DefaultLanguage) ? LegacyDefaultLanguage : DefaultLanguage.Trim();
}
