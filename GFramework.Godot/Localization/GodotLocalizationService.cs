// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using GFramework.Core.Abstractions.Localization;
using GFramework.Core.Localization;
using GFramework.Core.Localization.Formatters;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Godot.Localization;

/// <summary>
///     统一的 Godot 运行期本地化服务：实现 <see cref="ILocalizationService" />，负责 locale 规范化、
///     同步 <see cref="TranslationServer" />、维护格式化 <see cref="CultureInfo" />、广播
///     <see cref="LocaleChanged" /> 事件并递归解析 <see cref="LocalizedMessage" />、单复数键与复合格式化参数。
/// </summary>
/// <remarks>
///     同一进程内若使用默认的全局 <see cref="GodotTranslationServerBackend.Instance" />，应仅由单一应用级服务实例控制语言同步；
///     需要多套独立语言上下文时请注入隔离的 <see cref="IGodotTranslationBackend" /> 实现。
/// </remarks>
public sealed class GodotLocalizationService : ILocalizationService
{
    private static readonly CultureInfo ZhCnCulture = CultureInfo.GetCultureInfo("zh-CN");
    private static readonly CultureInfo EnUsCulture = CultureInfo.GetCultureInfo("en-US");
    private readonly GodotLocalizationOptions _options;
    private readonly IGodotTranslationBackend _backend;
    private readonly ILogger<GodotLocalizationService> _logger;
    private readonly Dictionary<string, ILocalizationFormatter> _formatters = new(StringComparer.Ordinal);
    private readonly IReadOnlyList<string> _availableLocales;
    private bool _backendSynced;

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
        _availableLocales = ResolveAvailableLocales(_options, CurrentLocale);
        RegisterBuiltInFormatters();
    }

    /// <inheritdoc />
    public string CurrentLocale
    {
        get;
        private set;
    }

    /// <inheritdoc />
    public CultureInfo CurrentCulture
    {
        get;
        private set;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> AvailableLocales => _availableLocales;

    /// <inheritdoc />
    public event EventHandler<LocaleChangedEventArgs>? LocaleChanged;

    /// <inheritdoc />
    public string NormalizeLocale(string? locale)
    {
        var fallback = string.IsNullOrWhiteSpace(_options.DefaultLocale) ? "en" : _options.DefaultLocale.Trim();
        if (_options.LocalizationMap is { } map)
        {
            return map.ResolveGodotLocale(locale, fallback);
        }

        return string.IsNullOrWhiteSpace(locale) ? fallback : locale.Trim();
    }

    /// <inheritdoc />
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

        _backendSynced = true;

        if (changed)
        {
            RaiseLocaleChanged(previous, normalized, CurrentCulture);
        }

        return changed;
    }

    private void RaiseLocaleChanged(string previousLocale, string currentLocale, CultureInfo culture)
    {
        var handler = LocaleChanged;
        if (handler is null)
        {
            return;
        }

        var args = new LocaleChangedEventArgs(previousLocale, currentLocale, culture);
        foreach (var single in handler.GetInvocationList())
        {
            try
            {
                ((EventHandler<LocaleChangedEventArgs>)single).Invoke(this, args);
            }
            catch (Exception ex)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(ex, "LocaleChanged subscriber threw an exception during locale transition to {Locale}.", currentLocale);
                }
            }
        }
    }

    /// <inheritdoc />
    public string Get(string? key, params object?[] arguments)
    {
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }

        EnsureBackendLocaleSynced();
        var template = _backend.Translate(key) ?? key;
        var authored = IsAuthoredKey(key);
        if (authored && string.Equals(template, key, StringComparison.Ordinal))
        {
            return HandleMissingOrInvalid(key, template);
        }

        return FormatTemplate(key, template, authored, arguments);
    }

    /// <inheritdoc />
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

    /// <inheritdoc />
    public string GetPlural(string singularKey, string pluralKey, long count, params object?[] arguments)
    {
        if (!string.IsNullOrEmpty(singularKey) && !string.IsNullOrEmpty(pluralKey))
        {
            EnsureBackendLocaleSynced();
            var clampedCount = (int)Math.Clamp(count, int.MinValue, int.MaxValue);
            var nativePlural = _backend.TranslatePlural(singularKey, pluralKey, clampedCount);
            if (!string.IsNullOrEmpty(nativePlural)
                && !string.Equals(nativePlural, singularKey, StringComparison.Ordinal)
                && !string.Equals(nativePlural, pluralKey, StringComparison.Ordinal))
            {
                var nativeAuthored = IsAuthoredKey(singularKey) || IsAuthoredKey(pluralKey);
                return FormatTemplate(singularKey, nativePlural, nativeAuthored, arguments);
            }
        }

        return GetPluralFromKeys(singularKey, pluralKey, count, arguments);
    }

    /// <summary>
    ///     从两个独立的翻译键中选取单数或复数形式，再按当前区域文化解析并格式化文本。
    /// </summary>
    /// <param name="singularKey">单数形式的翻译键。</param>
    /// <param name="pluralKey">复数形式的翻译键。</param>
    /// <param name="count">用于选择形式的数量。需要显示数量时，应将它同时传入格式化参数。</param>
    /// <param name="arguments">传给所选翻译模板的复合格式化参数。</param>
    /// <returns>所选键的翻译结果。只有一个非空键时使用该键，两个键均为空时返回空字符串。</returns>
    /// <remarks>
    ///     用于单数和复数各有一个独立词条的目录。调用使用普通键查询，支持同一服务继续通过
    ///     <see cref="GetPlural" /> 解析由原生复数后端处理的词条。
    /// </remarks>
    public string GetPluralFromKeys(string singularKey, string pluralKey, long count, params object?[] arguments)
    {
        var selectedKey = string.IsNullOrEmpty(singularKey)
            ? pluralKey
            : string.IsNullOrEmpty(pluralKey)
                ? singularKey
                : LocalizationManager.SelectPluralKey(singularKey, pluralKey, count, CurrentCulture);
        return Get(selectedKey, arguments);
    }

    /// <inheritdoc />
    public bool TryGet(string key, out string text)
    {
        if (string.IsNullOrEmpty(key))
        {
            text = string.Empty;
            return false;
        }

        string? translated;
        try
        {
            EnsureBackendLocaleSynced();
            translated = _backend.Translate(key);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Localization backend failed during TryGet for key {LocalizationKey}.", key);
            }

            text = string.Empty;
            return false;
        }

        if (string.IsNullOrEmpty(translated) || string.Equals(translated, key, StringComparison.Ordinal))
        {
            text = string.Empty;
            return false;
        }

        text = translated;
        return true;
    }

    /// <inheritdoc />
    public void RegisterFormatter(string name, ILocalizationFormatter formatter)
    {
        if (string.IsNullOrEmpty(name))
        {
            throw new ArgumentNullException(nameof(name));
        }

        _formatters[name] = formatter ?? throw new ArgumentNullException(nameof(formatter));
    }

    /// <inheritdoc />
    public ILocalizationFormatter? GetFormatter(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        return _formatters.TryGetValue(name, out var formatter) ? formatter : null;
    }

    private void EnsureBackendLocaleSynced()
    {
        if (_backendSynced)
        {
            return;
        }

        if (!string.Equals(_backend.GetLocale(), CurrentLocale, StringComparison.Ordinal))
        {
            _backend.SetLocale(CurrentLocale);
        }

        _backendSynced = true;
    }

    private void RegisterBuiltInFormatters()
    {
        RegisterFormatter("if", new ConditionalFormatter());
        RegisterFormatter("plural", new PluralFormatter());
        RegisterFormatter("compact", new CompactNumberLocalizationFormatter());
    }

    private bool IsAuthoredKey(string key) =>
        !string.IsNullOrEmpty(_options.AuthoredKeyPrefix) &&
        key.StartsWith(_options.AuthoredKeyPrefix, StringComparison.Ordinal);

    private string FormatTemplate(string key, string template, bool authored, object?[]? arguments)
    {
        var safeArguments = arguments ?? [];
        if (safeArguments.Length == 0 && (!authored || !template.Contains('{', StringComparison.Ordinal)))
        {
            return template;
        }

        var resolvedArguments = ResolveArguments(safeArguments);
        try
        {
            var provider = new LocalizationFormatProvider(CurrentCulture, _formatters);
            return string.Format(provider, template, resolvedArguments);
        }
        catch (FormatException)
        {
            return HandleMissingOrInvalid(key, template);
        }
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

    private static IReadOnlyList<string> ResolveAvailableLocales(GodotLocalizationOptions options, string currentLocale)
    {
        if (options.AvailableLocales is { Count: > 0 } explicitLocales)
        {
            return [.. explicitLocales.Where(static item => !string.IsNullOrWhiteSpace(item)).Distinct(StringComparer.Ordinal)];
        }

        if (options.LocalizationMap is { LanguageMap.Count: > 0 } map)
        {
            return [.. map.LanguageMap.Values.Distinct(StringComparer.Ordinal)];
        }

        return [currentLocale];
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

    /// <summary>
    ///     将 <see cref="ILocalizationFormatter" /> 集合桥接到 <see cref="string.Format(IFormatProvider?, string, object?[])" />
    ///     的自定义格式提供器，使 <c>{0:compact}</c>、<c>{0:if:...}</c> 与 <c>{0:plural:...}</c> 在保持标准数字/日期格式符兼容的同时生效。
    /// </summary>
    private sealed class LocalizationFormatProvider(
        CultureInfo culture,
        Dictionary<string, ILocalizationFormatter> formatters) : IFormatProvider, ICustomFormatter
    {
        /// <inheritdoc />
        public object? GetFormat(Type? formatType)
        {
            if (formatType == typeof(ICustomFormatter))
            {
                return this;
            }

            return culture.GetFormat(formatType);
        }

        /// <inheritdoc />
        public string Format(string? format, object? arg, IFormatProvider? formatProvider)
        {
            if (!string.IsNullOrEmpty(format) && arg is not null && formatters.Count > 0)
            {
                var separator = format.IndexOf(':', StringComparison.Ordinal);
                var formatterName = separator >= 0 ? format[..separator] : format;
                var formatterArgs = separator >= 0 ? format[(separator + 1)..] : string.Empty;
                if (formatters.TryGetValue(formatterName, out var formatter) &&
                    formatter.TryFormat(formatterArgs, arg, culture, out var formatted))
                {
                    return formatted;
                }
            }

            return arg switch
            {
                IFormattable formattable => formattable.ToString(format, culture),
                null => string.Empty,
                _ => arg.ToString() ?? string.Empty,
            };
        }
    }
}
