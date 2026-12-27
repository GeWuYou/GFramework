// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Core.Abstractions.Localization;

/// <summary>
///     本地化文本表数据源契约，用于将表加载机制与文件目录、JSON 文本、内存集合或自定义存储解耦。
/// </summary>
/// <remarks>
///     实现应保证 <see cref="GetAvailableLocales" /> 与 <see cref="LoadLocaleTables" /> 返回独立且可安全遍历的快照，
///     使 <c>LocalizationManager</c> 能够在热重载或切换语言时原子构建并替换不可变快照。
/// </remarks>
public interface ILocalizationTableSource
{
    /// <summary>
    ///     枚举数据源中当前可用的 locale 标识列表。
    /// </summary>
    /// <returns>可用 locale 代码只读列表；当数据源不支持预先枚举时可返回空列表。</returns>
    IReadOnlyList<string> GetAvailableLocales();

    /// <summary>
    ///     加载指定 locale 下的全部本地化表数据。
    /// </summary>
    /// <param name="locale">要加载的 locale 标识（例如 <c>zh-Hans-CN</c>、<c>zh-Hans</c> 或 <c>eng</c>）。</param>
    /// <returns>
    ///     按表名索引的键值映射字典；当该 locale 在当前数据源中不存在任何表时返回空字典，而不返回 <see langword="null" />。
    /// </returns>
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LoadLocaleTables(string locale);
}
