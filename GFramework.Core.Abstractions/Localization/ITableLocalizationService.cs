// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Localization;

/// <summary>
///     支持按表分区的本地化服务扩展契约，在统一的 <see cref="ILocalizationService" /> 之上提供表级查询与延迟变量字符串构造。
/// </summary>
public interface ITableLocalizationService : ILocalizationService
{
    /// <summary>
    ///     获取指定名称的本地化表。
    /// </summary>
    /// <param name="tableName">本地化表名。</param>
    /// <returns>对应的本地化表实例。</returns>
    ILocalizationTable GetTable(string tableName);

    /// <summary>
    ///     从指定表中获取本地化原始文本。
    /// </summary>
    /// <param name="table">表名。</param>
    /// <param name="key">键名。</param>
    /// <returns>对应的本地化文本。</returns>
    string GetText(string table, string key);

    /// <summary>
    ///     获取支持命名变量与格式化器的本地化字符串对象。
    /// </summary>
    /// <param name="table">表名。</param>
    /// <param name="key">键名。</param>
    /// <returns>本地化字符串对象。</returns>
    ILocalizationString GetString(string table, string key);

    /// <summary>
    ///     尝试从指定表中获取本地化原始文本。
    /// </summary>
    /// <param name="table">表名。</param>
    /// <param name="key">键名。</param>
    /// <param name="text">命中时输出对应文本，未命中时输出空字符串。</param>
    /// <returns>存在该键时返回 <see langword="true" />。</returns>
    bool TryGetText(string table, string key, out string text);
}
