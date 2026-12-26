// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Abstractions.Localization;
using GFramework.Core.Localization.Formatters;

namespace GFramework.Core.Localization;

/// <summary>
///     基于 JSON 表目录的本地化服务实现，同时提供统一的 <see cref="ILocalizationService" /> 与按表分区的
///     <see cref="ITableLocalizationService" /> 能力。
/// </summary>
public class LocalizationManager : ITableLocalizationService, ILifecycle
{
    private readonly List<string> _availableLanguages;
    private readonly LocalizationConfig _config;
    private readonly Dictionary<string, ILocalizationFormatter> _formatters;
    private readonly Dictionary<string, Dictionary<string, ILocalizationTable>> _tables;
    private CultureInfo _currentCulture;
    private string _currentLocale;

    /// <summary>
    ///     初始化本地化管理器。
    /// </summary>
    /// <param name="config">可选配置对象；为空时使用默认配置。</param>
    public LocalizationManager(LocalizationConfig? config = null)
    {
        _config = config ?? new LocalizationConfig();
        _tables = new Dictionary<string, Dictionary<string, ILocalizationTable>>(StringComparer.Ordinal);
        _formatters = new Dictionary<string, ILocalizationFormatter>(StringComparer.Ordinal);
        _currentLocale = _config.DefaultLanguage;
        _currentCulture = GetCultureInfo(_currentLocale);
        _availableLanguages = [];
        RegisterBuiltInFormatters();
    }

    /// <inheritdoc />
    public string CurrentLocale => _currentLocale;

    /// <inheritdoc />
    public CultureInfo CurrentCulture => _currentCulture;

    /// <inheritdoc />
    public IReadOnlyList<string> AvailableLocales => _availableLanguages;

    /// <inheritdoc />
    public event EventHandler<LocaleChangedEventArgs>? LocaleChanged;

    /// <inheritdoc />
    public string NormalizeLocale(string? locale)
    {
        return string.IsNullOrWhiteSpace(locale) ? _config.DefaultLanguage : locale.Trim();
    }

    /// <inheritdoc />
    public bool SetLocale(string? locale)
    {
        var normalized = NormalizeLocale(locale);
        ValidateLanguageCode(normalized, nameof(locale));

        if (string.Equals(_currentLocale, normalized, StringComparison.Ordinal))
        {
            return false;
        }

        LoadLanguage(normalized);
        var previous = _currentLocale;
        _currentLocale = normalized;
        _currentCulture = GetCultureInfo(normalized);

        RaiseLocaleChanged(previous, normalized, _currentCulture);
        return true;
    }

    /// <inheritdoc />
    public string Get(string? key, params object?[] arguments)
    {
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }

        var template = TryGet(key, out var resolved) ? resolved : key;
        var safeArguments = arguments ?? [];
        if (safeArguments.Length == 0)
        {
            return template;
        }

        var resolvedArguments = ResolveArguments(safeArguments);
        try
        {
            return string.Format(_currentCulture, template, resolvedArguments);
        }
        catch (FormatException)
        {
            return template;
        }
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
        var selectedKey = SelectPluralKey(singularKey, pluralKey, count, _currentCulture);
        if (!TryGet(selectedKey, out _))
        {
            var alternate = string.Equals(selectedKey, singularKey, StringComparison.Ordinal) ? pluralKey : singularKey;
            if (TryGet(alternate, out _))
            {
                selectedKey = alternate;
            }
        }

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

        var dotIndex = key.IndexOf('.', StringComparison.Ordinal);
        if (dotIndex > 0 && dotIndex + 1 < key.Length)
        {
            var tableName = key[..dotIndex];
            var entryKey = key[(dotIndex + 1)..];
            if (TryGetText(tableName, entryKey, out text))
            {
                return true;
            }
        }

        if (_tables.TryGetValue(_currentLocale, out var languageTables))
        {
            foreach (var table in languageTables.Values)
            {
                if (table.ContainsKey(key))
                {
                    text = table.GetRawText(key);
                    return true;
                }
            }
        }

        text = string.Empty;
        return false;
    }

    /// <inheritdoc />
    public ILocalizationTable GetTable(string tableName)
    {
        if (string.IsNullOrEmpty(tableName))
        {
            throw new ArgumentNullException(nameof(tableName));
        }

        if (!_tables.TryGetValue(_currentLocale, out var languageTables))
        {
            throw new LocalizationTableNotFoundException(tableName);
        }

        if (!languageTables.TryGetValue(tableName, out var table))
        {
            throw new LocalizationTableNotFoundException(tableName);
        }

        return table;
    }

    /// <inheritdoc />
    public string GetText(string table, string key)
    {
        return GetTable(table).GetRawText(key);
    }

    /// <inheritdoc />
    public ILocalizationString GetString(string table, string key)
    {
        return new LocalizationString(this, table, key);
    }

    /// <inheritdoc />
    public bool TryGetText(string table, string key, out string text)
    {
        if (TryGetTableEntry(table, key, out text))
        {
            return true;
        }

        text = string.Empty;
        return false;
    }

    private bool TryGetTableEntry(string tableName, string key, out string text)
    {
        if (string.IsNullOrEmpty(tableName) || string.IsNullOrEmpty(key))
        {
            text = string.Empty;
            return false;
        }

        if (_tables.TryGetValue(_currentLocale, out var languageTables)
            && languageTables.TryGetValue(tableName, out var localizationTable)
            && localizationTable.ContainsKey(key))
        {
            text = localizationTable.GetRawText(key);
            return true;
        }

        text = string.Empty;
        return false;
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

    /// <inheritdoc />
    public void Initialize()
    {
        ScanAvailableLanguages();
        LoadLanguage(_config.DefaultLanguage);
    }

    /// <inheritdoc />
    public void Destroy()
    {
        _tables.Clear();
        _formatters.Clear();
        LocaleChanged = null;
    }

    /// <summary>
    ///     依据文化与数量选择单数或复数本地化键。
    /// </summary>
    /// <param name="singularKey">单数键。</param>
    /// <param name="pluralKey">复数键。</param>
    /// <param name="count">数量值。</param>
    /// <param name="culture">当前区域文化。</param>
    /// <returns>应查询的目标键。</returns>
    public static string SelectPluralKey(string singularKey, string pluralKey, long count, CultureInfo culture)
    {
        var lang = culture.TwoLetterISOLanguageName;
        var invariantPlural = string.Equals(lang, "zh", StringComparison.OrdinalIgnoreCase)
            || string.Equals(lang, "ja", StringComparison.OrdinalIgnoreCase)
            || string.Equals(lang, "ko", StringComparison.OrdinalIgnoreCase);
        if (invariantPlural)
        {
            return pluralKey;
        }

        var isSingular = count is 1L or -1L;
        return isSingular ? singularKey : pluralKey;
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

    private void RegisterBuiltInFormatters()
    {
        RegisterFormatter("if", new ConditionalFormatter());
        RegisterFormatter("plural", new PluralFormatter());
        RegisterFormatter("compact", new CompactNumberLocalizationFormatter());
    }

    private void ScanAvailableLanguages()
    {
        _availableLanguages.Clear();

        var localizationPath = _config.LocalizationPath;
        if (!Directory.Exists(localizationPath))
        {
            _availableLanguages.Add(_config.DefaultLanguage);
            return;
        }

        var directories = Directory.GetDirectories(localizationPath);
        foreach (var dir in directories)
        {
            var languageCode = Path.GetFileName(dir);
            if (!string.IsNullOrEmpty(languageCode))
            {
                _availableLanguages.Add(languageCode);
            }
        }

        if (_availableLanguages.Count == 0)
        {
            _availableLanguages.Add(_config.DefaultLanguage);
        }
    }

    private void LoadLanguage(string languageCode)
    {
        ValidateLanguageCode(languageCode, nameof(languageCode));

        if (_tables.ContainsKey(languageCode))
        {
            return;
        }

        var languageTables = new Dictionary<string, ILocalizationTable>(StringComparer.Ordinal);

        Dictionary<string, ILocalizationTable>? fallbackTables = null;
        if (!string.Equals(languageCode, _config.FallbackLanguage, StringComparison.Ordinal))
        {
            LoadLanguage(_config.FallbackLanguage);
            _tables.TryGetValue(_config.FallbackLanguage, out fallbackTables);
        }

        var languagePath = ResolveLanguagePath(languageCode);
        if (Directory.Exists(languagePath))
        {
            var jsonFiles = Directory.GetFiles(languagePath, "*.json");
            foreach (var file in jsonFiles)
            {
                var tableName = Path.GetFileNameWithoutExtension(file);
                var data = LoadJsonFile(file);

                ILocalizationTable? fallback = null;
                fallbackTables?.TryGetValue(tableName, out fallback);

                languageTables[tableName] = new LocalizationTable(tableName, languageCode, data, fallback);
            }
        }

        if (fallbackTables is not null)
        {
            foreach (var (tableName, fallbackTable) in fallbackTables)
            {
                if (!languageTables.ContainsKey(tableName))
                {
                    languageTables[tableName] = new LocalizationTable(
                        tableName,
                        languageCode,
                        new Dictionary<string, string>(StringComparer.Ordinal),
                        fallbackTable);
                }
            }
        }

        _tables[languageCode] = languageTables;
    }

    private static void ValidateLanguageCode(string languageCode, string paramName)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            throw new ArgumentException("Language code cannot be null or whitespace.", paramName);
        }

        if (Path.IsPathRooted(languageCode)
            || languageCode.Contains("..", StringComparison.Ordinal)
            || languageCode.IndexOfAny(['/', '\\']) >= 0
            || languageCode.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new ArgumentException($"Invalid language code '{languageCode}'.", paramName);
        }
    }

    private string ResolveLanguagePath(string languageCode)
    {
        var rootFullPath = Path.GetFullPath(_config.LocalizationPath);
        var rootPrefix = rootFullPath.EndsWith(Path.DirectorySeparatorChar)
                         || rootFullPath.EndsWith(Path.AltDirectorySeparatorChar)
            ? rootFullPath
            : rootFullPath + Path.DirectorySeparatorChar;
        var candidatePath = Path.GetFullPath(Path.Combine(rootFullPath, languageCode));
        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        if (!candidatePath.StartsWith(rootPrefix, comparison))
        {
            throw new ArgumentException(
                $"Language code '{languageCode}' resolves outside the localization root.",
                nameof(languageCode));
        }

        return candidatePath;
    }

    private static Dictionary<string, string> LoadJsonFile(string filePath)
    {
        var json = File.ReadAllText(filePath);
        var data = JsonSerializer.Deserialize(json, LocalizationJsonContext.Default.DictionaryStringString);
        return data is null
            ? new Dictionary<string, string>(StringComparer.Ordinal)
            : new Dictionary<string, string>(data, StringComparer.Ordinal);
    }

    private static CultureInfo GetCultureInfo(string languageCode)
    {
        try
        {
            var cultureCode = languageCode switch
            {
                "eng" => "en-US",
                "zhs" => "zh-CN",
                "zht" => "zh-TW",
                "jpn" => "ja-JP",
                "kor" => "ko-KR",
                "fra" => "fr-FR",
                "deu" => "de-DE",
                "spa" => "es-ES",
                "rus" => "ru-RU",
                _ => languageCode.Replace('_', '-'),
            };

            return CultureInfo.GetCultureInfo(cultureCode);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    private void RaiseLocaleChanged(string previousLocale, string currentLocale, CultureInfo currentCulture)
    {
        var handler = LocaleChanged;
        if (handler is null)
        {
            return;
        }

        var args = new LocaleChangedEventArgs(previousLocale, currentLocale, currentCulture);
        foreach (var single in handler.GetInvocationList())
        {
            try
            {
                ((EventHandler<LocaleChangedEventArgs>)single).Invoke(this, args);
            }
            catch
            {
                // 隔离单个订阅方异常，确保其他监听方仍可收到语言变更通知。
            }
        }
    }
}
