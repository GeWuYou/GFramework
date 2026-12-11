// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using GFramework.Core.Abstractions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Godot.Localization;

/// <summary>
///     统一的 Godot 运行期本地化服务：负责 locale 规范化、同步 <see cref="TranslationServer" />、
///     维护格式化 <see cref="CultureInfo" />、广播 <see cref="LocaleChanged" /> 事件并递归解析
///     <see cref="LocalizedMessage" /> 与复合格式化参数。
/// </summary>
public sealed class GodotLocalizationService
{
    private static readonly CultureInfo ZhCnCulture = CultureInfo.GetCultureInfo("zh-CN");
    private static readonly CultureInfo EnUsCulture = CultureInfo.GetCultureInfo("en-US");
    private readonly GodotLocalizationOptions _options;
    private readonly IGodotTranslationBackend _backend;
    private readonly ILogger<GodotLocalizationService> _logger;

    /// <summary>
    ///     初始化 Godot 运行期本地化服务。
    /// </summary>
    /// <param name="options">可选的默认语言、映射表、区域文化与缺失键策略配置。</param>
    /// <param name="backend">可选翻译后端；默认使用 <see cref="GodotTranslationServerBackend.Instance" />。</param>
    /// <param name="logger">可选标准日志记录器。</param>
    public GodotLocalizationService(
        GodotLocalizationOptions? options = null,
        IGodotTranslationBackend? backend = null,
        ILogger<GodotLocalizationService>? logger = null)
    {
        _options = options ?? new GodotLocalizationOptions();
        _backend = backend ?? GodotTranslationServerBackend.Instance;
        _logger = logger ?? NullLogger<GodotLocalizationService>.Instance;
        CurrentLocale = NormalizeLocale(_options.DefaultLocale);
        CurrentCulture = ResolveCultureCore(CurrentLocale);
    }

    /// <summary>
    ///     获取当前生效的 Godot locale 标识。
    /// </summary>
    public string CurrentLocale
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取与 <see cref="CurrentLocale" /> 对应的 .NET 区域文化（用于数值与模板格式化）。
    /// </summary>
    public CultureInfo CurrentCulture
    {
        get;
        private set;
    }

    /// <summary>
    ///     当 <see cref="CurrentLocale" /> 发生实际变化时触发。
    /// </summary>
    public event EventHandler<GodotLocaleChangedEventArgs>? LocaleChanged;

    /// <summary>
    ///     将输入语言显示名或 locale 别名规范化为目标 Godot locale。
    /// </summary>
    /// <param name="locale">输入语言名称或 locale 代码。</param>
    /// <returns>规范化后的非空 Godot locale。</returns>
    public string NormalizeLocale(string? locale)
    {
        var fallback = string.IsNullOrWhiteSpace(_options.DefaultLocale) ? "en" : _options.DefaultLocale.Trim();
        if (_options.LocalizationMap is { } map)
        {
            return string.IsNullOrWhiteSpace(locale)
                ? map.ResolveGodotLocale(fallback)
                : map.ResolveGodotLocale(locale);
        }

        return string.IsNullOrWhiteSpace(locale) ? fallback : locale.Trim();
    }

    /// <summary>
    ///     切换当前运行期语言、同步底层翻译服务器并在语言实际变更时广播 <see cref="LocaleChanged" />。
    /// </summary>
    /// <param name="locale">目标语言显示名或 locale 代码。</param>
    /// <returns>本次调用导致 <see cref="CurrentLocale" /> 发生变化时返回 <see langword="true" />。</returns>
    public bool SetLocale(string? locale)
    {
        var normalized = NormalizeLocale(locale);
        var previous = CurrentLocale;
        var changed = !string.Equals(previous, normalized, StringComparison.Ordinal);

        CurrentLocale = normalized;
        CurrentCulture = ResolveCultureCore(normalized);

        if (!string.Equals(_backend.GetLocale(), normalized, StringComparison.Ordinal))
        {
            _backend.SetLocale(normalized);
        }

        if (changed)
        {
            LocaleChanged?.Invoke(this, new GodotLocaleChangedEventArgs(previous, normalized, CurrentCulture));
        }

        return changed;
    }

    /// <summary>
    ///     查询并按当前区域文化格式化指定本地化键的文本；参数中的嵌套 <see cref="LocalizedMessage" /> 会递归翻译。
    /// </summary>
    /// <param name="key">本地化键。</param>
    /// <param name="arguments">可选复合格式化参数。</param>
    /// <returns>翻译并格式化后的最终展示文本。</returns>
    public string Get(string? key, params object?[] arguments)
    {
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }

        var template = _backend.Translate(key) ?? key;
        var authored = !string.IsNullOrEmpty(_options.AuthoredKeyPrefix) &&
                       key.StartsWith(_options.AuthoredKeyPrefix, StringComparison.Ordinal);
        if (authored && string.Equals(template, key, StringComparison.Ordinal))
        {
            return HandleMissingOrInvalid(key, template);
        }

        var safeArguments = arguments ?? [];
        if (safeArguments.Length == 0 && (!authored || !template.Contains('{', StringComparison.Ordinal)))
        {
            return template;
        }

        var resolvedArguments = ResolveArguments(safeArguments);
        try
        {
            return string.Format(CurrentCulture, template, resolvedArguments);
        }
        catch (FormatException)
        {
            return HandleMissingOrInvalid(key, template);
        }
    }

    /// <summary>
    ///     递归翻译并格式化领域层结构化 <see cref="LocalizedMessage" />。
    /// </summary>
    /// <param name="message">结构化本地化消息。</param>
    /// <returns>翻译并格式化后的展示文本；空消息返回空字符串。</returns>
    public string Get(LocalizedMessage? message)
    {
        if (message is null || message.IsEmpty)
        {
            return string.Empty;
        }

        if (message.Arguments.Count == 0)
        {
            return Get(message.Key);
        }

        var args = new object?[message.Arguments.Count];
        for (var i = 0; i < args.Length; i++)
        {
            args[i] = message.Arguments[i].ToFormatValue(Get);
        }

        return Get(message.Key, args);
    }

    private object?[] ResolveArguments(object?[] arguments)
    {
        if (arguments.Length == 0 || !Array.Exists(arguments, static arg => arg is LocalizedMessage))
        {
            return arguments;
        }

        var resolved = new object?[arguments.Length];
        for (var i = 0; i < arguments.Length; i++)
        {
            resolved[i] = arguments[i] is LocalizedMessage nested ? Get(nested) : arguments[i];
        }

        return resolved;
    }

    private string HandleMissingOrInvalid(string key, string fallbackTemplate)
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning("Missing or invalid localization entry: {LocalizationKey}", key);
        }

        _options.OnMissingOrInvalidKey?.Invoke(key);
        if (!string.IsNullOrEmpty(_options.MissingKeyFallbackKey))
        {
            return _backend.Translate(_options.MissingKeyFallbackKey) ?? _options.MissingKeyFallbackKey;
        }

        return fallbackTemplate;
    }

    private CultureInfo ResolveCultureCore(string locale)
    {
        if (_options.ResolveCulture is { } resolver)
        {
            return resolver(locale) ?? CultureInfo.InvariantCulture;
        }

        if (string.Equals(locale, "zh_CN", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(locale, "zh-CN", StringComparison.OrdinalIgnoreCase))
        {
            return ZhCnCulture;
        }

        if (string.Equals(locale, "en", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(locale, "en_US", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(locale, "en-US", StringComparison.OrdinalIgnoreCase))
        {
            return EnUsCulture;
        }

        try
        {
            return CultureInfo.GetCultureInfo(locale.Replace('_', '-'));
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }
}
