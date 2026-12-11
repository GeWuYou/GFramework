// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;

namespace GFramework.Godot.Localization;

/// <summary>
///     包含 <see cref="GodotLocalizationService" /> 语言环境切换信息的事件参数。
/// </summary>
/// <param name="previousLocale">切换前的 locale 标识。</param>
/// <param name="currentLocale">切换后的 locale 标识。</param>
/// <param name="currentCulture">切换后用于数值与模板格式化的区域文化。</param>
/// <exception cref="ArgumentNullException">任一参数为 <see langword="null" /> 时抛出。</exception>
public sealed class GodotLocaleChangedEventArgs(string previousLocale, string currentLocale, CultureInfo currentCulture)
    : EventArgs
{
    /// <summary>
    ///     获取切换前的 locale 标识。
    /// </summary>
    public string PreviousLocale { get; } = previousLocale ?? throw new ArgumentNullException(nameof(previousLocale));

    /// <summary>
    ///     获取切换后的 locale 标识。
    /// </summary>
    public string CurrentLocale { get; } = currentLocale ?? throw new ArgumentNullException(nameof(currentLocale));

    /// <summary>
    ///     获取切换后的格式化区域文化。
    /// </summary>
    public CultureInfo CurrentCulture { get; } = currentCulture ?? throw new ArgumentNullException(nameof(currentCulture));
}
