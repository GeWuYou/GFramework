// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Localization;

/// <summary>
///     Unicode CLDR 基数复数分类枚举，用于按语言文化与数量选择本地化复数形态。
/// </summary>
public enum LocalizationPluralCategory
{
    /// <summary>
    ///     零数形态（例如阿拉伯语、威尔士语中的 0）。
    /// </summary>
    Zero = 0,

    /// <summary>
    ///     单数形态（例如英语中的 1、俄语中以 1 结尾但非 11 的整数）。
    /// </summary>
    One = 1,

    /// <summary>
    ///     双数形态（例如阿拉伯语、威尔士语中的 2）。
    /// </summary>
    Two = 2,

    /// <summary>
    ///     少数形态（例如俄语、波兰语、阿拉伯语中的特定小数值区间）。
    /// </summary>
    Few = 3,

    /// <summary>
    ///     多数形态（例如俄语、波兰语、阿拉伯语中的特定大数值区间或捷克语小数）。
    /// </summary>
    Many = 4,

    /// <summary>
    ///     通用复数或回退形态（所有语言均需提供该形态作为默认回退）。
    /// </summary>
    Other = 5,
}
