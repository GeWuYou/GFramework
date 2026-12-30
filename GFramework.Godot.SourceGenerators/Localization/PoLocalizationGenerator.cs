// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using GFramework.Godot.SourceGenerators.Diagnostics;
using GFramework.SourceGenerators.Common.Constants;
using GFramework.SourceGenerators.Common.Incremental;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Godot.SourceGenerators.Localization;

/// <summary>
///     读取消费项目通过 <c>AdditionalFiles</c> 提供的 <c>.po</c> 翻译目录，生成按前缀分组的强类型
///     <c>LocalizationKeys</c> 常量与参数个数受编译期约束的 <c>TypedLocalizationAccessor</c> 访问器。
/// </summary>
[Generator]
public sealed partial class PoLocalizationGenerator : IIncrementalGenerator
{
    private const string DefaultGeneratedNamespace = $"{PathContests.GodotNamespace}.Generated";
    private const string LocalizationServiceMetadataName = "GFramework.Core.Abstractions.Localization.ILocalizationService";
    private const string ProjectFileName = "project.godot";
    private const int MaxTypedArity = 8;

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var hasLocalizationService = context.CompilationProvider
            .Select(static (compilation, _) =>
                compilation.GetTypeByMetadataName(LocalizationServiceMetadataName) is not null);

        var poFiles = context.AdditionalTextsProvider
            .Where(static file => string.Equals(Path.GetExtension(file.Path), ".po", StringComparison.OrdinalIgnoreCase))
            .Select(static (file, ct) => ParsePoFile(file, ct))
            .Collect()
            .Select(static (items, _) => new EquatableArray<PoFileParseResult>(items));

        var projectFallbackLocale = context.AdditionalTextsProvider
            .Where(static file => string.Equals(Path.GetFileName(file.Path), ProjectFileName, StringComparison.OrdinalIgnoreCase))
            .Select(static (file, ct) => ParseProjectFallbackLocale(file, ct))
            .Where(static item => !string.IsNullOrWhiteSpace(item))
            .Collect()
            .Select(static (items, _) => items.FirstOrDefault());

        var options = context.AnalyzerConfigOptionsProvider
            .Select(static (provider, _) =>
            {
                provider.GlobalOptions.TryGetValue("build_property.GFrameworkLocalizationNamespace", out var ns);
                provider.GlobalOptions.TryGetValue("build_property.GFrameworkLocalizationDefaultLocale", out var defaultLocale);
                return new PoGeneratorOptions(
                    string.IsNullOrWhiteSpace(ns) ? DefaultGeneratedNamespace : ns!.Trim(),
                    string.IsNullOrWhiteSpace(defaultLocale) ? null : defaultLocale!.Trim());
            });

        var input = hasLocalizationService
            .Combine(poFiles)
            .Combine(projectFallbackLocale)
            .Combine(options);

        context.RegisterSourceOutput(input, static (spc, state) =>
            Execute(spc, state.Left.Left.Left, state.Left.Left.Right, state.Left.Right, state.Right));
    }

    private static void Execute(
        SourceProductionContext context,
        bool hasLocalizationService,
        EquatableArray<PoFileParseResult> poFiles,
        string? projectFallbackLocale,
        PoGeneratorOptions options)
    {
        if (poFiles.IsDefaultOrEmpty)
            return;

        var orderedFiles = poFiles
            .OrderBy(static f => f.FilePath, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var localeCatalogs = MergeLocaleCatalogs(context, orderedFiles, out var localeFilePaths);
        if (localeCatalogs.Count == 0)
            return;

        var primaryLocale = ResolvePrimaryLocale(options.DefaultLocale, projectFallbackLocale, localeCatalogs);
        var resolvedKeys = ReconcileLocales(context, localeCatalogs, localeFilePaths, primaryLocale);
        // ILocalizationService.Get(key, ...) 不携带 gettext msgctxt 上下文参数；
        // 对含 msgctxt 的词条仍执行完整跨语言诊断（001/002/003/005），但不生成会静默丢弃上下文的查询方法与常量。
        var contextlessKeys = resolvedKeys
            .Where(static k => string.IsNullOrEmpty(k.Context))
            .ToList();
        if (contextlessKeys.Count == 0)
            return;

        var primaryFilePath = localeFilePaths.TryGetValue(primaryLocale, out var resolvedPath)
            ? resolvedPath
            : orderedFiles[0].FilePath;
        var groups = BuildGeneratedGroups(context, contextlessKeys, primaryFilePath);
        context.AddSource(
            "GFramework_Godot_Generated_LocalizationKeys.g.cs",
            SourceText.From(EmitLocalizationKeysSource(options.Namespace, groups, contextlessKeys), Encoding.UTF8));

        if (hasLocalizationService)
        {
            context.AddSource(
                "GFramework_Godot_Generated_LocalizationAccessor.g.cs",
                SourceText.From(EmitLocalizationAccessorSource(options.Namespace, groups), Encoding.UTF8));
        }
    }

    private static Dictionary<string, Dictionary<PoEntryKey, PoEntryInfo>> MergeLocaleCatalogs(
        SourceProductionContext context,
        PoFileParseResult[] orderedFiles,
        out Dictionary<string, string> localeFilePaths)
    {
        var catalogs = new Dictionary<string, Dictionary<PoEntryKey, PoEntryInfo>>(StringComparer.OrdinalIgnoreCase);
        localeFilePaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in orderedFiles)
        {
            foreach (var diag in file.Diagnostics)
                context.ReportDiagnostic(diag.ToDiagnostic());

            if (!catalogs.TryGetValue(file.Locale, out var localeMap))
            {
                localeMap = [];
                catalogs.Add(file.Locale, localeMap);
                localeFilePaths[file.Locale] = file.FilePath;
            }

            if (file.Entries.IsDefaultOrEmpty)
                continue;

            foreach (var entry in file.Entries)
            {
                var entryKey = new PoEntryKey(entry.Context, entry.Key);
                if (localeMap.ContainsKey(entryKey))
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        LocalizationDiagnostics.DuplicateKeyInLocale,
                        CreateFileLocationInfo(file.FilePath).ToLocation(),
                        entryKey.DisplayName,
                        file.Locale));
                    continue;
                }

                localeMap.Add(entryKey, entry);
            }
        }

        return catalogs;
    }

    private static string ResolvePrimaryLocale(
        string? explicitDefaultLocale,
        string? projectFallbackLocale,
        Dictionary<string, Dictionary<PoEntryKey, PoEntryInfo>> catalogs)
    {
        if (!string.IsNullOrWhiteSpace(explicitDefaultLocale) && catalogs.ContainsKey(explicitDefaultLocale!))
            return catalogs.Keys.First(k => string.Equals(k, explicitDefaultLocale, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(projectFallbackLocale) && catalogs.ContainsKey(projectFallbackLocale!))
            return catalogs.Keys.First(k => string.Equals(k, projectFallbackLocale, StringComparison.OrdinalIgnoreCase));

        return catalogs.Keys.OrderBy(static k => k, StringComparer.OrdinalIgnoreCase).First();
    }

    private static List<ResolvedLocalizationKey> ReconcileLocales(
        SourceProductionContext context,
        Dictionary<string, Dictionary<PoEntryKey, PoEntryInfo>> catalogs,
        Dictionary<string, string> localeFilePaths,
        string primaryLocale)
    {
        var orderedLocales = catalogs.Keys
            .OrderBy(static k => k, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var allKeys = new SortedSet<PoEntryKey>(PoEntryKeyComparer.Instance);
        foreach (var map in catalogs.Values)
        {
            foreach (var entryKey in map.Keys)
                allKeys.Add(entryKey);
        }

        var primaryCatalog = catalogs[primaryLocale];
        var results = new List<ResolvedLocalizationKey>(allKeys.Count);

        foreach (var entryKey in allKeys)
        {
            var (baselineLocale, baselineArity, hasBaselineTranslation) = ResolveBaselineArity(
                primaryLocale,
                primaryCatalog,
                orderedLocales,
                catalogs,
                entryKey);

            if (orderedLocales.Length > 1)
            {
                ReportCrossLocaleDiagnostics(
                    context,
                    catalogs,
                    localeFilePaths,
                    orderedLocales,
                    entryKey,
                    baselineLocale,
                    baselineArity,
                    hasBaselineTranslation);
            }

            results.Add(new ResolvedLocalizationKey(entryKey.Context, entryKey.Key, baselineArity));
        }

        return results;
    }

    private static (string BaselineLocale, int BaselineArity, bool HasTranslation) ResolveBaselineArity(
        string primaryLocale,
        Dictionary<PoEntryKey, PoEntryInfo> primaryCatalog,
        string[] orderedLocales,
        Dictionary<string, Dictionary<PoEntryKey, PoEntryInfo>> catalogs,
        PoEntryKey entryKey)
    {
        if (primaryCatalog.TryGetValue(entryKey, out var primaryEntry) && primaryEntry.HasTranslation)
        {
            return (primaryLocale, primaryEntry.PlaceholderCount, true);
        }

        foreach (var locale in orderedLocales)
        {
            if (catalogs[locale].TryGetValue(entryKey, out var entry) && entry.HasTranslation)
            {
                return (locale, entry.PlaceholderCount, true);
            }
        }

        var fallbackLocale = primaryCatalog.ContainsKey(entryKey)
            ? primaryLocale
            : orderedLocales.First(l => catalogs[l].ContainsKey(entryKey));
        return (fallbackLocale, 0, false);
    }

    private static void ReportCrossLocaleDiagnostics(
        SourceProductionContext context,
        Dictionary<string, Dictionary<PoEntryKey, PoEntryInfo>> catalogs,
        Dictionary<string, string> localeFilePaths,
        string[] orderedLocales,
        PoEntryKey entryKey,
        string baselineLocale,
        int baselineArity,
        bool hasBaselineTranslation)
    {
        foreach (var locale in orderedLocales)
        {
            var localeLocation = localeFilePaths.TryGetValue(locale, out var filePath)
                ? CreateFileLocationInfo(filePath).ToLocation()
                : Location.None;
            if (!catalogs[locale].TryGetValue(entryKey, out var entry))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    LocalizationDiagnostics.MissingKeyInLocale,
                    localeLocation,
                    entryKey.DisplayName,
                    locale));
                continue;
            }

            // 未翻译的空 msgstr 条目（HasTranslation == false）不触发占位符数量不匹配误报。
            if (hasBaselineTranslation && entry.HasTranslation && entry.PlaceholderCount != baselineArity)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    LocalizationDiagnostics.PlaceholderArityMismatch,
                    localeLocation,
                    entryKey.DisplayName,
                    baselineArity,
                    baselineLocale,
                    entry.PlaceholderCount,
                    locale));
            }
        }
    }

    private static List<GeneratedLocalizationGroup> BuildGeneratedGroups(
        SourceProductionContext context,
        List<ResolvedLocalizationKey> resolvedKeys,
        string primaryFilePath)
    {
        var rawGroups = new SortedDictionary<string, List<(string Key, string MemberRaw, int Arity)>>(StringComparer.Ordinal);
        foreach (var item in resolvedKeys)
        {
            var dotIndex = item.Key.IndexOf('.');
            var rawGroup = dotIndex > 0 ? item.Key.Substring(0, dotIndex) : "General";
            var rawMember = dotIndex > 0 && dotIndex + 1 < item.Key.Length
                ? item.Key.Substring(dotIndex + 1)
                : item.Key;
            var groupId = SanitizeGroupIdentifier(rawGroup);

            if (!rawGroups.TryGetValue(groupId, out var list))
            {
                list = [];
                rawGroups.Add(groupId, list);
            }

            list.Add((item.Key, rawMember, item.PlaceholderCount));
        }

        var groups = new List<GeneratedLocalizationGroup>(rawGroups.Count);
        foreach (var pair in rawGroups)
        {
            var reservedNames = CreateReservedMemberNames(pair.Key);
            var usedNames = new HashSet<string>(reservedNames, StringComparer.Ordinal);
            var members = new List<GeneratedLocalizationMember>(pair.Value.Count);
            foreach (var (key, memberRaw, arity) in pair.Value)
            {
                var baseMemberId = SanitizeIdentifier(memberRaw, "Key", avoidObjectMembers: true);
                if (reservedNames.Contains(baseMemberId))
                    baseMemberId += "Key";

                var memberId = ResolveUniqueIdentifier(context, usedNames, primaryFilePath, key, baseMemberId);
                members.Add(new GeneratedLocalizationMember(key, memberId, arity));
            }

            groups.Add(new GeneratedLocalizationGroup(pair.Key, members));
        }

        return groups;
    }

    private static string SanitizeGroupIdentifier(string rawGroup)
    {
        var id = SanitizeIdentifier(rawGroup, "Group", avoidObjectMembers: true);
        if (id is "LocalizationKeys" or "TypedLocalizationAccessor" or "_service"
                or "AllPrefixes" or "AllKeys" or "RawKeyPattern" ||
            id.EndsWith("GroupAccessor", StringComparison.Ordinal))
        {
            id += "Group";
        }

        return id;
    }

    private static HashSet<string> CreateReservedMemberNames(string groupId) =>
        new(StringComparer.Ordinal)
        {
            groupId,
            groupId + "GroupAccessor",
            "LocalizationKeys",
            "TypedLocalizationAccessor",
            "_service",
            "ToString",
            "Equals",
            "GetHashCode",
            "GetType",
            "ReferenceEquals",
        };

    private static string ResolveUniqueIdentifier(
        SourceProductionContext context,
        HashSet<string> usedNames,
        string filePath,
        string originalKey,
        string baseIdentifier)
    {
        if (usedNames.Add(baseIdentifier))
            return baseIdentifier;

        var suffix = 2;
        string candidate;
        do
        {
            candidate = $"{baseIdentifier}_{suffix.ToString(CultureInfo.InvariantCulture)}";
            suffix++;
        }
        while (!usedNames.Add(candidate));

        context.ReportDiagnostic(Diagnostic.Create(
            LocalizationDiagnostics.IdentifierCollision,
            CreateFileLocationInfo(filePath).ToLocation(),
            originalKey,
            baseIdentifier));

        return candidate;
    }

    private static string SanitizeIdentifier(string rawName, string fallbackPrefix, bool avoidObjectMembers)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();

        foreach (var ch in rawName)
        {
            if (char.IsLetterOrDigit(ch))
            {
                current.Append(ch);
                continue;
            }

            FlushPascalToken(tokens, current);
        }

        FlushPascalToken(tokens, current);

        var identifier = tokens.Count == 0 ? fallbackPrefix : string.Concat(tokens);
        if (!SyntaxFacts.IsIdentifierStartCharacter(identifier[0]))
            identifier = fallbackPrefix + identifier;

        if (SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None)
            identifier += "Value";

        if (avoidObjectMembers && IsReservedObjectMember(identifier))
            identifier += "Text";

        return identifier;
    }

    private static bool IsReservedObjectMember(string name) =>
        name is "ToString" or "Equals" or "GetHashCode" or "GetType" or "ReferenceEquals";

    private static void FlushPascalToken(List<string> tokens, StringBuilder buffer)
    {
        if (buffer.Length == 0)
            return;

        var token = buffer.ToString();
        buffer.Clear();
        tokens.Add(token.Length == 1
            ? token.ToUpperInvariant()
            : char.ToUpperInvariant(token[0]) + token.Substring(1));
    }

    /// <summary>表示本地化源生成器的全局 MSBuild 配置项。</summary>
    private readonly record struct PoGeneratorOptions(string Namespace, string? DefaultLocale);

    /// <summary>表示由可选 <c>msgctxt</c> 上下文与 <c>msgid</c> 组成的唯一翻译条目键。</summary>
    private readonly record struct PoEntryKey(string? Context, string Key)
    {
        /// <summary>获取用于诊断展示的条目键文本。</summary>
        public string DisplayName => string.IsNullOrEmpty(Context) ? Key : $"{Context}|{Key}";
    }

    /// <summary>按 <c>Key</c> 与 <c>Context</c> 的 Ordinal 顺序排序 <see cref="PoEntryKey" /> 的比较器。</summary>
    private sealed class PoEntryKeyComparer : IComparer<PoEntryKey>
    {
        /// <summary>获取共享单例比较器。</summary>
        public static PoEntryKeyComparer Instance { get; } = new();

        /// <inheritdoc />
        public int Compare(PoEntryKey x, PoEntryKey y)
        {
            var keyCmp = StringComparer.Ordinal.Compare(x.Key, y.Key);
            if (keyCmp != 0)
                return keyCmp;

            return StringComparer.Ordinal.Compare(x.Context ?? string.Empty, y.Context ?? string.Empty);
        }
    }

    /// <summary>表示从单个 <c>.po</c> 文件解析出的单条翻译元数据。</summary>
    private readonly record struct PoEntryInfo(
        string? Context,
        string Key,
        int PlaceholderCount,
        bool HasTranslation,
        bool IsPlural);

    /// <summary>表示单个 <c>.po</c> 文件的纯值相等解析结果。</summary>
    private readonly record struct PoFileParseResult(
        string FilePath,
        string Locale,
        EquatableArray<PoEntryInfo> Entries,
        EquatableArray<DiagnosticInfo> Diagnostics);

    /// <summary>表示跨语言对账后的本地化键及其基线占位符参数个数。</summary>
    private readonly record struct ResolvedLocalizationKey(string? Context, string Key, int PlaceholderCount);

    /// <summary>
    ///     表示按一级前缀分组后的本地化代码生成组。
    /// </summary>
    /// <param name="identifier">分组的 C# 标识符。</param>
    /// <param name="members">分组下的所有键成员。</param>
    private sealed class GeneratedLocalizationGroup(string identifier, List<GeneratedLocalizationMember> members)
    {
        /// <summary>获取分组 C# 标识符。</summary>
        public string Identifier { get; } = identifier;

        /// <summary>获取分组下的只读成员集合。</summary>
        public IReadOnlyList<GeneratedLocalizationMember> Members { get; } = members;
    }

    /// <summary>
    ///     表示分组下的单个强类型本地化键成员。
    /// </summary>
    /// <param name="key">原始 <c>msgid</c> 键。</param>
    /// <param name="identifier">归一化后的 C# 成员标识符。</param>
    /// <param name="placeholderCount">所需的复合格式化参数个数。</param>
    private sealed class GeneratedLocalizationMember(string key, string identifier, int placeholderCount)
    {
        /// <summary>获取原始 <c>msgid</c> 本地化键。</summary>
        public string Key { get; } = key;

        /// <summary>获取归一化后的 C# 标识符。</summary>
        public string Identifier { get; } = identifier;

        /// <summary>获取所需的复合格式化参数个数。</summary>
        public int PlaceholderCount { get; } = placeholderCount;
    }
}
