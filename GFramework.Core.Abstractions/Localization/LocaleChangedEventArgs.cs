// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Globalization;

namespace GFramework.Core.Abstractions.Localization;

/// <summary>
///     表示运行期本地化语言切换事件的上下文参数。
/// </summary>
/// <param name="previousLocale">切换前的规范化 locale 标识。</param>
/// <param name="currentLocale">切换后的规范化 locale 标识。</param>
/// <param name="currentCulture">与新 locale 对应的 .NET 区域文化。</param>
public sealed class LocaleChangedEventArgs(string previousLocale, string currentLocale, CultureInfo currentCulture) : EventArgs
{
    /// <summary>
    ///     获取切换前的 locale 标识。
    /// </summary>
    public string PreviousLocale { get; } = previousLocale ?? string.Empty;

    /// <summary>
    ///     获取切换后的 locale 标识。
    /// </summary>
    public string CurrentLocale { get; } = currentLocale ?? string.Empty;

    /// <summary>
    ///     获取切换后的 .NET 区域文化。
    /// </summary>
    public CultureInfo CurrentCulture { get; } = currentCulture ?? CultureInfo.InvariantCulture;
}
