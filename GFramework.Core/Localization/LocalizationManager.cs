// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Abstractions.Localization;
using GFramework.Core.Localization.Formatters;

namespace GFramework.Core.Localization;

/// <summary>
///     本地化服务核心实现，同时提供统一的 <see cref="ILocalizationService" /> 与按表分区的
///     <see cref="ITableLocalizationService" /> 能力。
/// </summary>
/// <remarks>
///     支持可插拔的 <see cref="ILocalizationTableSource" /> 数据源（文件系统、内存、JSON 或自定义实现）、
///     BCP-47 语言标签回退链（如 <c>zh-Hans-CN → zh-Hans → zh → FallbackLanguage</c>）、
///     Unicode CLDR 基数复数规则解析，以及基于不可变快照原子替换的无锁并发读取：
///     读取方通过 <c>Volatile.Read</c> 读取完整快照，语言切换与热重载绝不会暴露半加载状态。
/// </remarks>
public class LocalizationManager : ITableLocalizationService, ILifecycle
{
    private readonly LocalizationConfig _config;
    private readonly ConcurrentDictionary<string, ILocalizationFormatter> _formatters;
    private readonly IPluralRuleResolver _pluralRuleResolver;
    private readonly ILocalizationTableSource _tableSource;
#if NET9_0_OR_GREATER
    private readonly System.Threading.Lock _writeLock = new();
#else
    private readonly object _writeLock = new();
#endif
    private LocalizationSnapshot _snapshot;

    /// <summary>
    ///     使用基于文件系统目录的默认表数据源初始化本地化管理器。
    /// </summary>
    /// <param name="config">可选配置对象；为空时使用默认配置。</param>
    public LocalizationManager(LocalizationConfig? config = null)
        : this(
            config,
            new FileLocalizationTableSource((config ?? new LocalizationConfig()).LocalizationPath),
            pluralRuleResolver: null)
    {
    }

    /// <summary>
    ///     使用指定配置、表数据源与 CLDR 复数解析器初始化本地化管理器。
    /// </summary>
    /// <param name="config">可选配置对象；为空时使用默认配置。</param>
    /// <param name="tableSource">提供语言枚举与表数据的 <see cref="ILocalizationTableSource" /> 实现。</param>
    /// <param name="pluralRuleResolver">可选的 CLDR 复数规则解析器；为空时使用 <see cref="CldrPluralRuleResolver.Default" />。</param>
    /// <exception cref="ArgumentNullException">当 <paramref name="tableSource" /> 为 <see langword="null" /> 时抛出。</exception>
    public LocalizationManager(
        LocalizationConfig? config,
        ILocalizationTableSource tableSource,
        IPluralRuleResolver? pluralRuleResolver = null)
    {
        _config = config ?? new LocalizationConfig();
        _tableSource = tableSource ?? throw new ArgumentNullException(nameof(tableSource));
        _pluralRuleResolver = pluralRuleResolver ?? CldrPluralRuleResolver.Default;
        _formatters = new ConcurrentDictionary<string, ILocalizationFormatter>(StringComparer.Ordinal);

        var defaultLocale = _config.DefaultLanguage;
        _snapshot = LocalizationSnapshot.CreateEmpty(defaultLocale, GetCultureInfo(defaultLocale));
        RegisterBuiltInFormatters();
    }

    /// <summary>
    ///     使用自定义 <see cref="ILocalizationTableSource" /> 创建本地化管理器实例。
    /// </summary>
    /// <param name="tableSource">提供语言枚举与表数据的表数据源。</param>
    /// <param name="config">可选配置对象；为空时使用默认配置。</param>
    /// <param name="pluralRuleResolver">可选的 CLDR 复数规则解析器；为空时使用 <see cref="CldrPluralRuleResolver.Default" />。</param>
    /// <returns>新的 <see cref="LocalizationManager" /> 实例。</returns>
    public static LocalizationManager FromSource(
        ILocalizationTableSource tableSource,
        LocalizationConfig? config = null,
        IPluralRuleResolver? pluralRuleResolver = null)
    {
        return new LocalizationManager(config, tableSource, pluralRuleResolver);
    }

    /// <inheritdoc />
    public string CurrentLocale => Volatile.Read(ref _snapshot).CurrentLocale;

    /// <inheritdoc />
    public CultureInfo CurrentCulture => Volatile.Read(ref _snapshot).CurrentCulture;

    /// <inheritdoc />
    public IReadOnlyList<string> AvailableLocales => Volatile.Read(ref _snapshot).AvailableLocales;

    /// <summary>
    ///     获取当前生效的 CLDR 复数规则解析器。
    /// </summary>
    public IPluralRuleResolver PluralRuleResolver => _pluralRuleResolver;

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
        FileLocalizationTableSource.ValidateLocaleCode(normalized, nameof(locale));

        string previous;
        CultureInfo nextCulture;

        lock (_writeLock)
        {
            var current = _snapshot;
            if (string.Equals(current.CurrentLocale, normalized, StringComparison.Ordinal))
            {
                return false;
            }

            var rawCopy =
                new Dictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>>(
                    current.RawLocales,
                    StringComparer.Ordinal);
            var loadedCopy = new Dictionary<string, IReadOnlyDictionary<string, ILocalizationTable>>(
                current.LoadedLocales,
                StringComparer.Ordinal);
            var activeTables = LoadLocaleChainIntoCache(normalized, rawCopy, loadedCopy);
            nextCulture = GetCultureInfo(normalized);
            previous = current.CurrentLocale;

            var nextSnapshot = new LocalizationSnapshot(
                normalized,
                nextCulture,
                current.AvailableLocales,
                activeTables,
                rawCopy,
                loadedCopy);

            // 原子发布新快照，确保并发读取方始终看到完整一致的语言与表集合。
            Volatile.Write(ref _snapshot, nextSnapshot);
        }

        RaiseLocaleChanged(previous, normalized, nextCulture);
        return true;
    }

    /// <summary>
    ///     从底层 <see cref="ILocalizationTableSource" /> 重新扫描可用语言并重载当前 locale 的完整回退链，
    ///     通过原子不可变快照替换发布更新，保证并发读取方不会观测到中间状态。
    /// </summary>
    public void Reload()
    {
        lock (_writeLock)
        {
            var current = _snapshot;
            var availableLocales = ScanAvailableLocales();
            var freshRawCache =
                new Dictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>>(
                    StringComparer.Ordinal);
            var freshCache = new Dictionary<string, IReadOnlyDictionary<string, ILocalizationTable>>(StringComparer.Ordinal);
            var activeTables = LoadLocaleChainIntoCache(current.CurrentLocale, freshRawCache, freshCache);

            var nextSnapshot = new LocalizationSnapshot(
                current.CurrentLocale,
                current.CurrentCulture,
                availableLocales,
                activeTables,
                freshRawCache,
                freshCache);

            Volatile.Write(ref _snapshot, nextSnapshot);
        }
    }

    /// <inheritdoc />
    public string Get(string? key, params object?[] arguments)
    {
        var snapshot = Volatile.Read(ref _snapshot);
        return GetFromSnapshot(snapshot, key, arguments);
    }

    /// <inheritdoc />
    public string Get(LocalizedMessage? message)
    {
        var snapshot = Volatile.Read(ref _snapshot);
        return GetMessageFromSnapshot(snapshot, message);
    }

    /// <inheritdoc />
    public string GetPlural(string singularKey, string pluralKey, long count, params object?[] arguments)
    {
        var snapshot = Volatile.Read(ref _snapshot);
        var selectedKey = SelectPluralKey(singularKey, pluralKey, count, snapshot.CurrentCulture, _pluralRuleResolver);
        if (!TryGetFromSnapshot(snapshot, selectedKey, out _))
        {
            var alternate = string.Equals(selectedKey, singularKey, StringComparison.Ordinal) ? pluralKey : singularKey;
            if (TryGetFromSnapshot(snapshot, alternate, out _))
            {
                selectedKey = alternate;
            }
        }

        return GetFromSnapshot(snapshot, selectedKey, arguments);
    }

    /// <summary>
    ///     按当前区域文化的 CLDR 复数规则解析分类，并依次查找 <c>{keyBase}.{category}</c>、
    ///     <c>{keyBase}.other</c> 与 <c>{keyBase}</c>。
    /// </summary>
    /// <param name="keyBase">不带 CLDR 分类后缀的基础本地化键（例如 <c>common.items</c>）。</param>
    /// <param name="count">用于选择复数形态的数量。</param>
    /// <param name="arguments">可选复合格式化参数。</param>
    /// <returns>翻译并格式化后的展示文本。</returns>
    public string GetPlural(string keyBase, long count, params object?[] arguments)
    {
        if (string.IsNullOrEmpty(keyBase))
        {
            return string.Empty;
        }

        var snapshot = Volatile.Read(ref _snapshot);
        var category = _pluralRuleResolver.Resolve(snapshot.CurrentCulture, count);
        var categoryKey = $"{keyBase}.{GetCategorySuffix(category)}";
        if (TryGetFromSnapshot(snapshot, categoryKey, out _))
        {
            return GetFromSnapshot(snapshot, categoryKey, arguments);
        }

        if (category != LocalizationPluralCategory.Other)
        {
            var otherKey = $"{keyBase}.other";
            if (TryGetFromSnapshot(snapshot, otherKey, out _))
            {
                return GetFromSnapshot(snapshot, otherKey, arguments);
            }
        }

        return GetFromSnapshot(snapshot, keyBase, arguments);
    }

    /// <summary>
    ///     按显式 CLDR 复数分类映射表选择本地化键并格式化文本；未命中精确分类时自动回退至 <see cref="LocalizationPluralCategory.Other" />。
    /// </summary>
    /// <param name="categoryKeys">CLDR 复数分类到本地化键的映射字典。</param>
    /// <param name="count">用于选择复数形态的数量。</param>
    /// <param name="arguments">可选复合格式化参数。</param>
    /// <returns>翻译并格式化后的展示文本；映射为空且无法回退时返回空字符串。</returns>
    /// <exception cref="ArgumentNullException">当 <paramref name="categoryKeys" /> 为 <see langword="null" /> 时抛出。</exception>
    public string GetPlural(
        IReadOnlyDictionary<LocalizationPluralCategory, string> categoryKeys,
        long count,
        params object?[] arguments)
    {
        ArgumentNullException.ThrowIfNull(categoryKeys);

        var snapshot = Volatile.Read(ref _snapshot);
        var category = _pluralRuleResolver.Resolve(snapshot.CurrentCulture, count);
        if (categoryKeys.TryGetValue(category, out var exactKey) && TryGetFromSnapshot(snapshot, exactKey, out _))
        {
            return GetFromSnapshot(snapshot, exactKey, arguments);
        }

        if (categoryKeys.TryGetValue(LocalizationPluralCategory.Other, out var otherKey))
        {
            return GetFromSnapshot(snapshot, otherKey, arguments);
        }

        if (categoryKeys.TryGetValue(category, out var fallbackExact))
        {
            return GetFromSnapshot(snapshot, fallbackExact, arguments);
        }

        return string.Empty;
    }

    /// <summary>
    ///     依据当前生效的区域文化解析指定整数数量的 CLDR 基数复数分类。
    /// </summary>
    /// <param name="count">待分类的整数数量。</param>
    /// <returns>解析得到的 <see cref="LocalizationPluralCategory" />。</returns>
    public LocalizationPluralCategory ResolvePluralCategory(long count)
    {
        var snapshot = Volatile.Read(ref _snapshot);
        return _pluralRuleResolver.Resolve(snapshot.CurrentCulture, count);
    }

    /// <summary>
    ///     依据当前生效的区域文化解析指定十进制数量的 CLDR 基数复数分类。
    /// </summary>
    /// <param name="count">待分类的十进制数量。</param>
    /// <returns>解析得到的 <see cref="LocalizationPluralCategory" />。</returns>
    public LocalizationPluralCategory ResolvePluralCategory(decimal count)
    {
        var snapshot = Volatile.Read(ref _snapshot);
        return _pluralRuleResolver.Resolve(snapshot.CurrentCulture, count);
    }

    /// <inheritdoc />
    public bool TryGet(string key, out string text)
    {
        var snapshot = Volatile.Read(ref _snapshot);
        return TryGetFromSnapshot(snapshot, key, out text);
    }

    /// <inheritdoc />
    public ILocalizationTable GetTable(string tableName)
    {
        if (string.IsNullOrEmpty(tableName))
        {
            throw new ArgumentNullException(nameof(tableName));
        }

        var snapshot = Volatile.Read(ref _snapshot);
        if (!snapshot.ActiveTables.TryGetValue(tableName, out var table))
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
        var snapshot = Volatile.Read(ref _snapshot);
        return TryGetTableEntry(snapshot, table, key, out text);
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
        lock (_writeLock)
        {
            var availableLocales = ScanAvailableLocales();
            var freshRawCache =
                new Dictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>>(
                    StringComparer.Ordinal);
            var freshCache = new Dictionary<string, IReadOnlyDictionary<string, ILocalizationTable>>(StringComparer.Ordinal);
            var defaultLocale = _config.DefaultLanguage;
            var activeTables = LoadLocaleChainIntoCache(defaultLocale, freshRawCache, freshCache);

            var nextSnapshot = new LocalizationSnapshot(
                defaultLocale,
                GetCultureInfo(defaultLocale),
                availableLocales,
                activeTables,
                freshRawCache,
                freshCache);

            Volatile.Write(ref _snapshot, nextSnapshot);
        }
    }

    /// <inheritdoc />
    public void Destroy()
    {
        lock (_writeLock)
        {
            var defaultLocale = _config.DefaultLanguage;
            Volatile.Write(
                ref _snapshot,
                LocalizationSnapshot.CreateEmpty(defaultLocale, GetCultureInfo(defaultLocale)));
            _formatters.Clear();
            LocaleChanged = null;
        }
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
        return SelectPluralKey(singularKey, pluralKey, count, culture, CldrPluralRuleResolver.Default);
    }

    private static string SelectPluralKey(
        string singularKey,
        string pluralKey,
        long count,
        CultureInfo culture,
        IPluralRuleResolver resolver)
    {
        var category = resolver.Resolve(culture, count);
        return category == LocalizationPluralCategory.One ? singularKey : pluralKey;
    }

    private static string GetCategorySuffix(LocalizationPluralCategory category)
    {
        return category switch
        {
            LocalizationPluralCategory.Zero => "zero",
            LocalizationPluralCategory.One => "one",
            LocalizationPluralCategory.Two => "two",
            LocalizationPluralCategory.Few => "few",
            LocalizationPluralCategory.Many => "many",
            _ => "other",
        };
    }

    private string GetFromSnapshot(LocalizationSnapshot snapshot, string? key, object?[]? arguments)
    {
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }

        var template = TryGetFromSnapshot(snapshot, key, out var resolved) ? resolved : key;
        var safeArguments = arguments ?? [];
        if (safeArguments.Length == 0)
        {
            return template;
        }

        var resolvedArguments = ResolveArguments(snapshot, safeArguments);
        try
        {
            return string.Format(snapshot.CurrentCulture, template, resolvedArguments);
        }
        catch (FormatException)
        {
            return template;
        }
    }

    private string GetMessageFromSnapshot(LocalizationSnapshot snapshot, LocalizedMessage? message)
    {
        if (message is null || message.IsEmpty)
        {
            return string.Empty;
        }

        if (message.Arguments.Count == 0)
        {
            return GetFromSnapshot(snapshot, message.Key, arguments: null);
        }

        var args = new object?[message.Arguments.Count];
        for (var i = 0; i < args.Length; i++)
        {
            args[i] = message.Arguments[i].ToFormatValue(nested => GetMessageFromSnapshot(snapshot, nested));
        }

        return GetFromSnapshot(snapshot, message.Key, args);
    }

    private static bool TryGetFromSnapshot(LocalizationSnapshot snapshot, string key, out string text)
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
            if (TryGetTableEntry(snapshot, tableName, entryKey, out text))
            {
                return true;
            }
        }

        foreach (var table in snapshot.ActiveTables.Values)
        {
            if (table.ContainsKey(key))
            {
                text = table.GetRawText(key);
                return true;
            }
        }

        text = string.Empty;
        return false;
    }

    private static bool TryGetTableEntry(LocalizationSnapshot snapshot, string tableName, string key, out string text)
    {
        if (string.IsNullOrEmpty(tableName) || key is null)
        {
            text = string.Empty;
            return false;
        }

        if (snapshot.ActiveTables.TryGetValue(tableName, out var localizationTable)
            && localizationTable.ContainsKey(key))
        {
            text = localizationTable.GetRawText(key);
            return true;
        }

        text = string.Empty;
        return false;
    }

    private object?[] ResolveArguments(LocalizationSnapshot snapshot, object?[] arguments)
    {
        if (arguments.Length == 0 || !Array.Exists(arguments, static arg => arg is LocalizedMessage))
        {
            return arguments;
        }

        var resolved = new object?[arguments.Length];
        for (var i = 0; i < arguments.Length; i++)
        {
            resolved[i] = arguments[i] is LocalizedMessage nested
                ? GetMessageFromSnapshot(snapshot, nested)
                : arguments[i];
        }

        return resolved;
    }

    private void RegisterBuiltInFormatters()
    {
        RegisterFormatter("if", new ConditionalFormatter());
        RegisterFormatter("plural", new PluralFormatter(_pluralRuleResolver));
        RegisterFormatter("compact", new CompactNumberLocalizationFormatter());
    }

    private System.Collections.ObjectModel.ReadOnlyCollection<string> ScanAvailableLocales()
    {
        var discovered = _tableSource.GetAvailableLocales();
        var list = new List<string>(Math.Max(1, discovered.Count));
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var locale in discovered)
        {
            if (!string.IsNullOrWhiteSpace(locale) && seen.Add(locale))
            {
                list.Add(locale);
            }
        }

        if (list.Count == 0)
        {
            list.Add(_config.DefaultLanguage);
        }

        return Array.AsReadOnly(list.ToArray());
    }

    /// <summary>
    ///     按 BCP-47 回退链从最宽泛的默认回退语言向上加载到目标语言，并逐级链接 <see cref="LocalizationTable.Fallback" />。
    /// </summary>
    private IReadOnlyDictionary<string, ILocalizationTable> LoadLocaleChainIntoCache(
        string languageCode,
        Dictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>> rawCache,
        Dictionary<string, IReadOnlyDictionary<string, ILocalizationTable>> resolvedCache)
    {
        FileLocalizationTableSource.ValidateLocaleCode(languageCode, nameof(languageCode));

        if (resolvedCache.TryGetValue(languageCode, out var cached))
        {
            return cached;
        }

        var chain = Bcp47LocaleFallbackChain.Build(languageCode, _config.FallbackLanguage);
        IReadOnlyDictionary<string, ILocalizationTable>? parentTables = null;

        // 仅缓存原始 locale 表与请求 locale 的完整回退链，避免不同链中的同名节点复用缺失父级的表链。
        for (var i = chain.Count - 1; i >= 0; i--)
        {
            var currentLocale = chain[i];
            var rawTables = GetOrLoadRawLocaleTables(currentLocale, rawCache);
            parentTables = BuildTablesForLocale(currentLocale, rawTables, parentTables);
        }

        var resolved = parentTables ?? new Dictionary<string, ILocalizationTable>(StringComparer.Ordinal);
        resolvedCache[languageCode] = resolved;
        return resolved;
    }

    private IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> GetOrLoadRawLocaleTables(
        string locale,
        Dictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>> rawCache)
    {
        if (rawCache.TryGetValue(locale, out var cachedRaw))
        {
            return cachedRaw;
        }

        var loadedRaw = _tableSource.LoadLocaleTables(locale);
        rawCache[locale] = loadedRaw;
        return loadedRaw;
    }

    private static Dictionary<string, ILocalizationTable> BuildTablesForLocale(
        string locale,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> rawTables,
        IReadOnlyDictionary<string, ILocalizationTable>? fallbackTables)
    {
        var languageTables = new Dictionary<string, ILocalizationTable>(StringComparer.Ordinal);

        foreach (var (tableName, data) in rawTables)
        {
            ILocalizationTable? fallback = null;
            fallbackTables?.TryGetValue(tableName, out fallback);
            languageTables[tableName] = new LocalizationTable(tableName, locale, data, fallback);
        }

        if (fallbackTables is not null)
        {
            foreach (var (tableName, fallbackTable) in fallbackTables)
            {
                if (!languageTables.ContainsKey(tableName))
                {
                    languageTables[tableName] = new LocalizationTable(
                        tableName,
                        locale,
                        new Dictionary<string, string>(StringComparer.Ordinal),
                        fallbackTable);
                }
            }
        }

        return languageTables;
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

    /// <summary>
    ///     本地化管理器的不可变运行时快照，确保并发读取方与重载/切换操作完全隔离。
    /// </summary>
    private sealed class LocalizationSnapshot(
        string currentLocale,
        CultureInfo currentCulture,
        IReadOnlyList<string> availableLocales,
        IReadOnlyDictionary<string, ILocalizationTable> activeTables,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>> rawLocales,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, ILocalizationTable>> loadedLocales)
    {
        /// <summary>
        ///     获取当前生效的规范化 locale 代码。
        /// </summary>
        public string CurrentLocale { get; } = currentLocale;

        /// <summary>
        ///     获取当前生效的区域文化对象。
        /// </summary>
        public CultureInfo CurrentCulture { get; } = currentCulture;

        /// <summary>
        ///     获取已扫描的可用 locale 只读列表。
        /// </summary>
        public IReadOnlyList<string> AvailableLocales { get; } = availableLocales;

        /// <summary>
        ///     获取当前 locale 对应的只读表映射。
        /// </summary>
        public IReadOnlyDictionary<string, ILocalizationTable> ActiveTables { get; } = activeTables;

        /// <summary>
        ///     获取已按 locale 缓存的原始表数据映射。
        /// </summary>
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>> RawLocales
        {
            get;
        } =
            rawLocales;

        /// <summary>
        ///     获取已缓存的各请求 locale 完整回退链表集合映射。
        /// </summary>
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, ILocalizationTable>> LoadedLocales
        {
            get;
        } =
            loadedLocales;

        /// <summary>
        ///     构造不包含任何已加载表的空快照。
        /// </summary>
        /// <param name="locale">初始 locale 代码。</param>
        /// <param name="culture">初始区域文化。</param>
        /// <returns>空的不可变快照实例。</returns>
        public static LocalizationSnapshot CreateEmpty(string locale, CultureInfo culture)
        {
            var emptyTables = new Dictionary<string, ILocalizationTable>(StringComparer.Ordinal);
            var emptyRaw =
                new Dictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>>(
                    StringComparer.Ordinal);
            var emptyLoaded = new Dictionary<string, IReadOnlyDictionary<string, ILocalizationTable>>(
                StringComparer.Ordinal);
            return new LocalizationSnapshot(locale, culture, [], emptyTables, emptyRaw, emptyLoaded);
        }
    }
}
