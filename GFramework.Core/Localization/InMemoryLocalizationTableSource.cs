// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Core.Abstractions.Localization;

namespace GFramework.Core.Localization;

/// <summary>
///     线程安全的内存本地化表数据源，适用于单元测试、内嵌默认文本或运行期动态覆写场景。
/// </summary>
public sealed class InMemoryLocalizationTableSource : ILocalizationTableSource
{
#if NET9_0_OR_GREATER
    private readonly System.Threading.Lock _syncRoot = new();
#else
    private readonly object _syncRoot = new();
#endif
    private readonly Dictionary<string, Dictionary<string, Dictionary<string, string>>> _locales = new(StringComparer.Ordinal);

    /// <summary>
    ///     为指定 locale 注册或替换整张本地化表。
    /// </summary>
    /// <param name="locale">目标 locale 代码。</param>
    /// <param name="tableName">本地化表名。</param>
    /// <param name="entries">表内键值条目映射。</param>
    /// <returns>当前数据源实例，便于链式配置。</returns>
    /// <exception cref="ArgumentException">当 <paramref name="locale" /> 或 <paramref name="tableName" /> 为空白时抛出。</exception>
    /// <exception cref="ArgumentNullException">当 <paramref name="entries" /> 为 <see langword="null" /> 时抛出。</exception>
    public InMemoryLocalizationTableSource AddTable(
        string locale,
        string tableName,
        IReadOnlyDictionary<string, string> entries)
    {
        FileLocalizationTableSource.ValidateLocaleCode(locale, nameof(locale));
        if (string.IsNullOrWhiteSpace(tableName))
        {
            throw new ArgumentException("Table name cannot be null or whitespace.", nameof(tableName));
        }

        ArgumentNullException.ThrowIfNull(entries);

        var copy = new Dictionary<string, string>(entries, StringComparer.Ordinal);
        lock (_syncRoot)
        {
            if (!_locales.TryGetValue(locale, out var tables))
            {
                tables = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
                _locales[locale] = tables;
            }

            tables[tableName] = copy;
        }

        return this;
    }

    /// <summary>
    ///     为指定 locale 与表设置单个本地化键值条目。
    /// </summary>
    /// <param name="locale">目标 locale 代码。</param>
    /// <param name="tableName">本地化表名。</param>
    /// <param name="key">条目键名。</param>
    /// <param name="value">本地化文本值。</param>
    /// <returns>当前数据源实例，便于链式配置。</returns>
    /// <exception cref="ArgumentException">当 <paramref name="locale" /> 或 <paramref name="tableName" /> 为空白时抛出。</exception>
    /// <exception cref="ArgumentNullException">当 <paramref name="key" /> 或 <paramref name="value" /> 为 <see langword="null" /> 时抛出。</exception>
    public InMemoryLocalizationTableSource SetEntry(string locale, string tableName, string key, string value)
    {
        FileLocalizationTableSource.ValidateLocaleCode(locale, nameof(locale));
        if (string.IsNullOrWhiteSpace(tableName))
        {
            throw new ArgumentException("Table name cannot be null or whitespace.", nameof(tableName));
        }

        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(value);

        lock (_syncRoot)
        {
            if (!_locales.TryGetValue(locale, out var tables))
            {
                tables = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
                _locales[locale] = tables;
            }

            if (!tables.TryGetValue(tableName, out var entries))
            {
                entries = new Dictionary<string, string>(StringComparer.Ordinal);
                tables[tableName] = entries;
            }

            entries[key] = value;
        }

        return this;
    }

    /// <summary>
    ///     移除指定 locale 下的所有内存表。
    /// </summary>
    /// <param name="locale">要移除的 locale 代码。</param>
    /// <returns>如果该 locale 原本存在并被移除则返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    public bool RemoveLocale(string locale)
    {
        if (string.IsNullOrWhiteSpace(locale))
        {
            return false;
        }

        lock (_syncRoot)
        {
            return _locales.Remove(locale);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> GetAvailableLocales()
    {
        lock (_syncRoot)
        {
            var result = new string[_locales.Count];
            _locales.Keys.CopyTo(result, 0);
            return Array.AsReadOnly(result);
        }
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LoadLocaleTables(string locale)
    {
        FileLocalizationTableSource.ValidateLocaleCode(locale, nameof(locale));

        lock (_syncRoot)
        {
            var result = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
            if (!_locales.TryGetValue(locale, out var tables))
            {
                return result;
            }

            foreach (var (tableName, entries) in tables)
            {
                result[tableName] = new Dictionary<string, string>(entries, StringComparer.Ordinal);
            }

            return result;
        }
    }
}
