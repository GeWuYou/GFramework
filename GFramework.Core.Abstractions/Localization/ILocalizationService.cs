// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;

namespace GFramework.Core.Abstractions.Localization;

/// <summary>
///     引擎无关的统一本地化服务契约：负责 locale 状态管理、语言切换通知、
///     键查询与复合格式化、结构化 <see cref="LocalizedMessage" /> 递归解析、单复数查询与自定义格式化器注册。
/// </summary>
public interface ILocalizationService
{
    /// <summary>
    ///     获取当前生效的规范化 locale 标识。
    /// </summary>
    string CurrentLocale
    {
        get;
    }

    /// <summary>
    ///     获取与 <see cref="CurrentLocale" /> 对应的 .NET 区域文化。
    /// </summary>
    CultureInfo CurrentCulture
    {
        get;
    }

    /// <summary>
    ///     获取当前服务声明或扫描到的可用 locale 列表。
    /// </summary>
    IReadOnlyList<string> AvailableLocales
    {
        get;
    }

    /// <summary>
    ///     当 <see cref="CurrentLocale" /> 发生实际变化时触发。
    /// </summary>
    event EventHandler<LocaleChangedEventArgs>? LocaleChanged;

    /// <summary>
    ///     将输入语言显示名或 locale 别名规范化为当前后端使用的标准 locale 标识。
    /// </summary>
    /// <param name="locale">待规范化的语言标识或显示名。</param>
    /// <returns>规范化后的非空 locale 标识。</returns>
    string NormalizeLocale(string? locale);

    /// <summary>
    ///     切换当前运行期语言并在实际变更时触发 <see cref="LocaleChanged" />。
    /// </summary>
    /// <param name="locale">目标语言显示名或 locale 代码。</param>
    /// <returns>本次调用导致 <see cref="CurrentLocale" /> 发生变化时返回 <see langword="true" />。</returns>
    bool SetLocale(string? locale);

    /// <summary>
    ///     查询并按当前区域文化格式化指定本地化键的文本；参数中的嵌套 <see cref="LocalizedMessage" /> 会递归翻译。
    /// </summary>
    /// <param name="key">本地化键。</param>
    /// <param name="arguments">可选复合格式化参数。</param>
    /// <returns>翻译并格式化后的最终展示文本。</returns>
    string Get(string? key, params object?[] arguments);

    /// <summary>
    ///     递归翻译并格式化领域层结构化 <see cref="LocalizedMessage" />。
    /// </summary>
    /// <param name="message">结构化本地化消息。</param>
    /// <returns>翻译并格式化后的展示文本；空消息返回空字符串。</returns>
    string Get(LocalizedMessage? message);

    /// <summary>
    ///     按数量解析单复数本地化文本并按当前区域文化格式化。
    /// </summary>
    /// <param name="singularKey">单数形式本地化键。</param>
    /// <param name="pluralKey">复数形式本地化键。</param>
    /// <param name="count">用于选择单复数形态的数量值。</param>
    /// <param name="arguments">可选复合格式化参数。</param>
    /// <returns>翻译并格式化后的展示文本。</returns>
    string GetPlural(string singularKey, string pluralKey, long count, params object?[] arguments);

    /// <summary>
    ///     尝试获取指定本地化键对应的原始翻译文本模板，不抛出异常。
    /// </summary>
    /// <param name="key">本地化键。</param>
    /// <param name="text">命中时输出对应文本，未命中时输出空字符串。</param>
    /// <returns>存在有效翻译条目时返回 <see langword="true" />。</returns>
    bool TryGet(string key, out string text);

    /// <summary>
    ///     注册命名自定义格式化器。
    /// </summary>
    /// <param name="name">格式化器名称。</param>
    /// <param name="formatter">格式化器实例。</param>
    void RegisterFormatter(string name, ILocalizationFormatter formatter);

    /// <summary>
    ///     获取已注册的命名自定义格式化器。
    /// </summary>
    /// <param name="name">格式化器名称。</param>
    /// <returns>已注册的格式化器实例；不存在时返回 <see langword="null" />。</returns>
    ILocalizationFormatter? GetFormatter(string name);
}
