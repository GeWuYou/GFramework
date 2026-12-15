// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using GFramework.Godot.Setting.Data;

namespace GFramework.Godot.Localization;

/// <summary>
///     配置 <see cref="GodotLocalizationService" /> 的默认语言、可用语言、映射表、区域文化解析与缺失键回退策略。
/// </summary>
public sealed class GodotLocalizationOptions
{
    /// <summary>
    ///     获取或设置默认 Godot locale 标识，默认 <c>"en"</c>。
    /// </summary>
    public string DefaultLocale { get; init; } = "en";

    /// <summary>
    ///     获取或设置显式声明的可用 Godot locale 列表；为空时优先从 <see cref="LocalizationMap" /> 推导，否则包含默认 locale。
    /// </summary>
    public IReadOnlyList<string>? AvailableLocales
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的 <see cref="LocalizationMap" />；配置后用于将显示名与别名规范化为标准 Godot locale。
    /// </summary>
    public LocalizationMap? LocalizationMap
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的区域文化解析器；未配置时自动将 <c>zh_CN</c>/<c>en</c> 及下划线 locale 映射为对应 <see cref="CultureInfo" />。
    /// </summary>
    public Func<string, CultureInfo>? ResolveCulture
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的受控本地化键前缀（例如 <c>"l10n."</c>）；
    ///     当翻译结果与带该前缀的原键完全相同时视为缺失键并触发回退与告警。
    /// </summary>
    public string? AuthoredKeyPrefix
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置缺失或格式化失败时查询的回退文案键（例如 <c>"l10n.ui.common.unavailable_text"</c>）。
    /// </summary>
    public string? MissingKeyFallbackKey
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置缺失或格式非法键被触发时的可选通知回调。
    /// </summary>
    public Action<string>? OnMissingOrInvalidKey
    {
        get;
        init;
    }
}
