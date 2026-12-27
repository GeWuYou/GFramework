// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Text.Json;
using GFramework.Core.Abstractions.Localization;

namespace GFramework.Core.Localization;

/// <summary>
///     基于原始 JSON 字符串内容的本地化表数据源，适用于嵌入资源、远端下发文本或自定义虚拟文件系统。
/// </summary>
/// <remarks>
///     所有 JSON 负载均通过源生成上下文 <see cref="LocalizationJsonContext" /> 解析，确保完全兼容 IL 裁剪与 NativeAOT。
/// </remarks>
public sealed class JsonLocalizationTableSource : ILocalizationTableSource
{
    private readonly InMemoryLocalizationTableSource _inner = new();

    /// <summary>
    ///     解析并注册指定 locale 与表名对应的扁平 JSON 键值对文档。
    /// </summary>
    /// <param name="locale">目标 locale 代码。</param>
    /// <param name="tableName">本地化表名。</param>
    /// <param name="json">扁平 JSON 对象文本（键与值均为字符串）。</param>
    /// <returns>当前数据源实例，便于链式调用。</returns>
    /// <exception cref="ArgumentException">当 <paramref name="locale" /> 或 <paramref name="tableName" /> 为空白时抛出。</exception>
    /// <exception cref="ArgumentNullException">当 <paramref name="json" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="JsonException">当 <paramref name="json" /> 格式非法时抛出。</exception>
    public JsonLocalizationTableSource AddTableJson(string locale, string tableName, string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        var parsed = JsonSerializer.Deserialize(json, LocalizationJsonContext.Default.DictionaryStringString)
            ?? new Dictionary<string, string>(StringComparer.Ordinal);
        _inner.AddTable(locale, tableName, parsed);
        return this;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> GetAvailableLocales()
    {
        return _inner.GetAvailableLocales();
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LoadLocaleTables(string locale)
    {
        return _inner.LoadLocaleTables(locale);
    }
}
