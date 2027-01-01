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
///     在编译期生成强类型 <c>ThemeVariations</c>、<c>ThemeColors</c>、<c>ThemeConstants</c>
///     与 <c>ThemeFontSizes</c> 访问常量，消除 UI 代码中的魔法字符串。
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

        var configuredThemePath = context.AdditionalTextsProvider
            .Where(static file =>
                string.Equals(Path.GetFileName(file.Path), ProjectFileName, StringComparison.OrdinalIgnoreCase))
            .Select(static (file, cancellationToken) => ParseConfiguredCustomThemePath(file, cancellationToken))
            .Collect()
            .Select(static (items, _) => SelectFirstNonEmpty(items));

        var themeResources = context.AdditionalTextsProvider
            .Where(static file =>
                string.Equals(Path.GetExtension(file.Path), ".tres", StringComparison.OrdinalIgnoreCase))
            .Select(static (file, cancellationToken) => ParseThemeResourceFile(file, cancellationToken))
            .Where(static result => result.HasValue)
            .Select(static (result, _) => result!.Value)
            .Collect()
            .Select(static (items, _) => new EquatableArray<ThemeResourceParseResult>(items));

        context.RegisterSourceOutput(
            capabilities.Combine(themeResources).Combine(configuredThemePath),
            static (productionContext, input) => EmitThemeMetadata(
                productionContext,
                input.Left.Left,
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

    private static string? SelectFirstNonEmpty(ImmutableArray<string?> items)
    {
        foreach (var item in items)
        {
            if (!string.IsNullOrWhiteSpace(item))
            {
                return item;
            }
        }

        return null;
    }

    private static void EmitThemeMetadata(
        SourceProductionContext context,
        GodotThemeCapabilities capabilities,
        EquatableArray<ThemeResourceParseResult> themeResults,
        string? configuredThemePath)
    {
        if (!capabilities.HasGodotNode || themeResults.IsDefaultOrEmpty)
        {
            return;
        }

        var selectedResult = SelectPrimaryTheme(themeResults, configuredThemePath);
        if (!selectedResult.HasValue)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                GodotThemeDiagnostics.ConfiguredThemeNotFound,
                Location.None,
                configuredThemePath ?? string.Empty));
            return;
        }

        var selected = selectedResult.Value;
        if (selected.Variations.IsDefaultOrEmpty &&
            selected.Colors.IsDefaultOrEmpty &&
            selected.Constants.IsDefaultOrEmpty &&
            selected.FontSizes.IsDefaultOrEmpty)
        {
            return;
        }

        var source = BuildThemeMetadataSource(context, selected, capabilities.HasStringName);
        context.AddSource(
            "GFramework_Godot_Generated_ThemeMetadata.g.cs",
            SourceText.From(source, Encoding.UTF8));
    }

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

        return GenerateThemeMetadataSource(
            variationMembers,
            colorMembers,
            constantMembers,
            fontSizeMembers,
            hasStringName);
    }

    private static ThemeResourceParseResult? SelectPrimaryTheme(
        EquatableArray<ThemeResourceParseResult> results,
        string? configuredThemePath)
    {
        var ordered = results
            .OrderBy(static r => r.FilePath, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (!string.IsNullOrWhiteSpace(configuredThemePath))
        {
            var suffix = NormalizeResourceSuffix(configuredThemePath!);
            if (!string.IsNullOrEmpty(suffix))
            {
                var suffixWithSlash = "/" + suffix;
                foreach (var item in ordered)
                {
                    var normalized = item.FilePath.Replace('\\', '/');
                    if (string.Equals(normalized, suffix, StringComparison.OrdinalIgnoreCase) ||
                        normalized.EndsWith(suffixWithSlash, StringComparison.OrdinalIgnoreCase))
                    {
                        return item;
                    }
                }
            }

            // 显式配置了 project.godot [gui] theme/custom 但未匹配任何 AdditionalFiles 主题时，不静默回退到无关主题。
            return null;
        }

        return ordered[0];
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
