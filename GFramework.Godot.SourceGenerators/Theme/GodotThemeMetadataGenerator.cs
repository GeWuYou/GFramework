// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using GFramework.Godot.SourceGenerators.Diagnostics;
using GFramework.SourceGenerators.Common.Constants;
using GFramework.SourceGenerators.Common.Incremental;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Godot.SourceGenerators.Theme;

/// <summary>
///     读取消费项目 <c>AdditionalFiles</c> 中的 Godot <c>Theme</c> <c>.tres</c> 资源，
///     在编译期生成强类型 <c>ThemeVariations</c>、<c>ThemeColors</c>、<c>ThemeConstants</c>、
///     <c>ThemeFontSizes</c> 与 <c>ThemeFonts</c> 访问常量，消除 UI 代码中的魔法字符串。
/// </summary>
[Generator]
public sealed partial class GodotThemeMetadataGenerator : IIncrementalGenerator
{
    private const string ProjectFileName = "project.godot";
    private const string GeneratedNamespace = $"{PathContests.GodotNamespace}.Generated";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var capabilities = context.CompilationProvider
            .Select(static (compilation, _) => DetectCapabilities(compilation));

        var configuredTheme = context.AdditionalTextsProvider
            .Where(static file =>
                string.Equals(Path.GetFileName(file.Path), ProjectFileName, StringComparison.OrdinalIgnoreCase))
            .Select(static (file, cancellationToken) => ParseConfiguredCustomThemePath(file, cancellationToken))
            .Collect()
            .Select(static (items, _) => SelectFirstConfiguredTheme(items));

        var buildOptions = context.AnalyzerConfigOptionsProvider
            .Select(static (provider, _) =>
            {
                provider.GlobalOptions.TryGetValue("build_property.GFrameworkPrimaryThemeFile", out var primaryThemeFile);
                provider.GlobalOptions.TryGetValue("build_property.projectdir", out var projectDir);
                return new ThemeBuildOptions(
                    string.IsNullOrWhiteSpace(primaryThemeFile) ? null : primaryThemeFile!.Trim(),
                    NormalizeDirectoryPath(projectDir));
            });

        var themeResources = context.AdditionalTextsProvider
            .Where(static file =>
                string.Equals(Path.GetExtension(file.Path), ".tres", StringComparison.OrdinalIgnoreCase))
            .Select(static (file, cancellationToken) => ParseThemeResourceFile(file, cancellationToken))
            .Where(static result => result.HasValue)
            .Select(static (result, _) => result!.Value)
            .Collect()
            .Select(static (items, _) => new EquatableArray<ThemeResourceParseResult>(items));

        context.RegisterSourceOutput(
            capabilities.Combine(themeResources).Combine(configuredTheme).Combine(buildOptions),
            static (productionContext, input) => EmitThemeMetadata(
                productionContext,
                input.Left.Left.Left,
                input.Left.Left.Right,
                input.Left.Right,
                input.Right));
    }

    private static GodotThemeCapabilities DetectCapabilities(Compilation compilation)
    {
        var hasNode = compilation.GetTypeByMetadataName("Godot.Node") is not null;
        if (!hasNode)
        {
            return default;
        }

        var hasStringName = compilation.GetTypeByMetadataName("Godot.StringName") is not null;
        return new GodotThemeCapabilities(HasGodotNode: true, HasStringName: hasStringName);
    }

    private static ThemeConfigSelection? SelectFirstConfiguredTheme(ImmutableArray<ThemeConfigSelection?> items)
    {
        ThemeConfigSelection? fallbackDirectoryOnly = null;
        foreach (var item in items)
        {
            if (!item.HasValue)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(item.Value.ConfiguredPath))
            {
                return item;
            }

            fallbackDirectoryOnly ??= item;
        }

        return fallbackDirectoryOnly;
    }

    private static ThemeConfigSelection? ResolveEffectiveThemeSelection(
        ThemeConfigSelection? projectConfig,
        ThemeBuildOptions buildOptions)
    {
        var effectiveDir = projectConfig is { } pc && !string.IsNullOrEmpty(pc.ProjectDirectory)
            ? pc.ProjectDirectory
            : buildOptions.ProjectDirectory;

        if (!string.IsNullOrWhiteSpace(buildOptions.PrimaryThemeFile))
        {
            return new ThemeConfigSelection(effectiveDir, buildOptions.PrimaryThemeFile);
        }

        if (projectConfig is { } configured && !string.IsNullOrWhiteSpace(configured.ConfiguredPath))
        {
            return configured;
        }

        return null;
    }

    private static void EmitThemeMetadata(
        SourceProductionContext context,
        GodotThemeCapabilities capabilities,
        EquatableArray<ThemeResourceParseResult> themeResults,
        ThemeConfigSelection? projectConfiguredTheme,
        ThemeBuildOptions buildOptions)
    {
        if (!capabilities.HasGodotNode)
        {
            return;
        }

        var effectiveSelection = ResolveEffectiveThemeSelection(projectConfiguredTheme, buildOptions);
        var configuredPath = effectiveSelection?.ConfiguredPath;
        var hasConfiguredTheme = !string.IsNullOrWhiteSpace(configuredPath);
        if (themeResults.IsDefaultOrEmpty)
        {
            if (hasConfiguredTheme)
            {
                ReportConfiguredThemeNotFound(context, configuredPath);
            }

            return;
        }

        var ordered = OrderThemeResults(themeResults);
        var selectedResult = SelectPrimaryTheme(ordered, effectiveSelection);
        if (!selectedResult.HasValue)
        {
            ReportConfiguredThemeNotFound(context, configuredPath);
            return;
        }

        var selected = selectedResult.Value;
        if (!hasConfiguredTheme && ordered.Length > 1)
        {
            ReportMultipleThemesAmbiguity(context, ordered, selected.FilePath);
        }

        if (!HasAnyMetadata(selected))
        {
            return;
        }

        var source = BuildThemeMetadataSource(context, selected, capabilities.HasStringName);
        context.AddSource(
            "GFramework_Godot_Generated_ThemeMetadata.g.cs",
            SourceText.From(source, Encoding.UTF8));
    }

    private static ThemeResourceParseResult[] OrderThemeResults(EquatableArray<ThemeResourceParseResult> themeResults)
    {
        return
        [
            .. themeResults
                .OrderBy(static r => r.FilePath, StringComparer.OrdinalIgnoreCase)
                .ThenBy(static r => r.FilePath, StringComparer.Ordinal),
        ];
    }

    private static void ReportConfiguredThemeNotFound(SourceProductionContext context, string? configuredPath)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            GodotThemeDiagnostics.ConfiguredThemeNotFound,
            Location.None,
            configuredPath ?? string.Empty));
    }

    private static void ReportMultipleThemesAmbiguity(
        SourceProductionContext context,
        ThemeResourceParseResult[] ordered,
        string selectedPath)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            GodotThemeDiagnostics.MultipleThemesWithoutConfiguration,
            Location.None,
            ordered.Length.ToString(CultureInfo.InvariantCulture),
            selectedPath,
            string.Join(", ", ordered.Select(static r => r.FilePath))));
    }

    private static bool HasAnyMetadata(ThemeResourceParseResult selected) =>
        !selected.Variations.IsDefaultOrEmpty ||
        !selected.Colors.IsDefaultOrEmpty ||
        !selected.Constants.IsDefaultOrEmpty ||
        !selected.FontSizes.IsDefaultOrEmpty ||
        !selected.Fonts.IsDefaultOrEmpty;

    private static string BuildThemeMetadataSource(
        SourceProductionContext context,
        ThemeResourceParseResult selected,
        bool hasStringName)
    {
        var variationMembers = BuildMembers(
            context,
            selected.FilePath,
            "ThemeVariations",
            selected.Variations.Select(static v => (v.Name, (string?)v.BaseType)),
            "Variation",
            GodotThemeDiagnostics.ThemeVariationIdentifierCollision);
        var colorMembers = BuildMembers(
            context,
            selected.FilePath,
            "ThemeColors",
            selected.Colors.Select(static c => (c, (string?)null)),
            "Color",
            GodotThemeDiagnostics.ThemeTokenIdentifierCollision);
        var constantMembers = BuildMembers(
            context,
            selected.FilePath,
            "ThemeConstants",
            selected.Constants.Select(static c => (c, (string?)null)),
            "Constant",
            GodotThemeDiagnostics.ThemeTokenIdentifierCollision);
        var fontSizeMembers = BuildMembers(
            context,
            selected.FilePath,
            "ThemeFontSizes",
            selected.FontSizes.Select(static f => (f, (string?)null)),
            "FontSize",
            GodotThemeDiagnostics.ThemeTokenIdentifierCollision);
        var fontMembers = BuildMembers(
            context,
            selected.FilePath,
            "ThemeFonts",
            selected.Fonts.Select(static f => (f, (string?)null)),
            "Font",
            GodotThemeDiagnostics.ThemeTokenIdentifierCollision);

        return GenerateThemeMetadataSource(
            variationMembers,
            colorMembers,
            constantMembers,
            fontSizeMembers,
            fontMembers,
            hasStringName);
    }

    private static ThemeResourceParseResult? SelectPrimaryTheme(
        ThemeResourceParseResult[] ordered,
        ThemeConfigSelection? configuredTheme)
    {
        if (configuredTheme is { } selection && !string.IsNullOrWhiteSpace(selection.ConfiguredPath))
        {
            return MatchConfiguredTheme(ordered, selection);
        }

        return ordered[0];
    }

    private static ThemeResourceParseResult? MatchConfiguredTheme(
        ThemeResourceParseResult[] ordered,
        ThemeConfigSelection selection)
    {
        if (string.IsNullOrWhiteSpace(selection.ConfiguredPath))
        {
            return null;
        }

        var rawNormalized = selection.ConfiguredPath!.Trim().Replace('\\', '/');
        foreach (var item in ordered)
        {
            var normalized = item.FilePath.Replace('\\', '/');
            if (string.Equals(normalized, rawNormalized, StringComparison.OrdinalIgnoreCase))
            {
                return item;
            }
        }

        var suffix = NormalizeResourceSuffix(selection.ConfiguredPath!);
        if (string.IsNullOrEmpty(suffix))
        {
            return null;
        }

        var expectedExact = string.IsNullOrEmpty(selection.ProjectDirectory)
            ? suffix
            : $"{selection.ProjectDirectory}/{suffix}";

        foreach (var item in ordered)
        {
            var normalized = item.FilePath.Replace('\\', '/');
            if (string.Equals(normalized, expectedExact, StringComparison.OrdinalIgnoreCase))
            {
                return item;
            }
        }

        // 仅当无父目录前缀（如测试内存路径）时允许唯一相对路径后缀兜底；否则严格按项目目录精确匹配。
        if (string.IsNullOrEmpty(selection.ProjectDirectory))
        {
            var suffixWithSlash = "/" + suffix;
            foreach (var item in ordered)
            {
                var normalized = item.FilePath.Replace('\\', '/');
                if (normalized.EndsWith(suffixWithSlash, StringComparison.OrdinalIgnoreCase))
                {
                    return item;
                }
            }
        }

        return null;
    }

    private static IReadOnlyList<GeneratedThemeMember> BuildMembers(
        SourceProductionContext context,
        string filePath,
        string className,
        IEnumerable<(string RawName, string? Metadata)> entries,
        string fallbackPrefix,
        DiagnosticDescriptor collisionDiagnostic)
    {
        var reserved = new HashSet<string>(StringComparer.Ordinal)
        {
            className,
            "All",
            "Equals",
            "GetHashCode",
            "GetType",
            "ToString",
            "ReferenceEquals",
        };
        var members = new List<GeneratedThemeMember>();

        foreach (var (rawName, metadata) in entries)
        {
            var baseId = SanitizeIdentifier(rawName, fallbackPrefix);
            if (string.Equals(baseId, className, StringComparison.Ordinal) ||
                string.Equals(baseId, "All", StringComparison.Ordinal))
            {
                baseId += fallbackPrefix;
            }

            var identifier = ResolveUniqueIdentifier(
                context,
                reserved,
                filePath,
                rawName,
                baseId,
                collisionDiagnostic);
            members.Add(new GeneratedThemeMember(rawName, identifier, metadata));
        }

        return members;
    }

    private static string ResolveUniqueIdentifier(
        SourceProductionContext context,
        HashSet<string> reserved,
        string filePath,
        string rawName,
        string baseIdentifier,
        DiagnosticDescriptor collisionDiagnostic)
    {
        if (TryReserveNamePair(reserved, baseIdentifier))
        {
            return baseIdentifier;
        }

        var suffix = 2;
        string candidate;
        do
        {
            candidate = $"{baseIdentifier}_{suffix.ToString(CultureInfo.InvariantCulture)}";
            suffix++;
        }
        while (!TryReserveNamePair(reserved, candidate));

        context.ReportDiagnostic(Diagnostic.Create(
            collisionDiagnostic,
            Location.Create(filePath, default, default),
            rawName,
            baseIdentifier));

        return candidate;
    }

    private static bool TryReserveNamePair(HashSet<string> reserved, string candidate)
    {
        var nameConst = candidate + "Name";
        if (reserved.Contains(candidate) || reserved.Contains(nameConst))
        {
            return false;
        }

        reserved.Add(candidate);
        reserved.Add(nameConst);
        return true;
    }
}
