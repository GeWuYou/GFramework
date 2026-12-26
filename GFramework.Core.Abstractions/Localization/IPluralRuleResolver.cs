// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;

namespace GFramework.Core.Abstractions.Localization;

/// <summary>
///     基于区域文化与数值解析 Unicode CLDR 复数分类的策略契约。
/// </summary>
/// <remarks>
///     实现应保持无状态与线程安全，以便在并发本地化查询中直接共享同一解析器实例。
/// </remarks>
public interface IPluralRuleResolver
{
    /// <summary>
    ///     为给定区域文化与整数数量解析 CLDR 基数复数分类。
    /// </summary>
    /// <param name="culture">目标区域文化；当无法识别具体规则时应回退到默认规则。</param>
    /// <param name="count">待分类的整数数量。</param>
    /// <returns>对应的 <see cref="LocalizationPluralCategory" /> 分类。</returns>
    LocalizationPluralCategory Resolve(CultureInfo culture, long count);

    /// <summary>
    ///     为给定区域文化与十进制数量解析 CLDR 基数复数分类。
    /// </summary>
    /// <param name="culture">目标区域文化；当无法识别具体规则时应回退到默认规则。</param>
    /// <param name="count">待分类的十进制数量（可包含小数部分）。</param>
    /// <returns>对应的 <see cref="LocalizationPluralCategory" /> 分类。</returns>
    LocalizationPluralCategory Resolve(CultureInfo culture, decimal count);
}
