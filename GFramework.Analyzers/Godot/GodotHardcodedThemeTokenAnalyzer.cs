// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Godot;

/// <summary>
///     Flags hardcoded theme token string literals on <c>ThemeTypeVariation</c> assignments and
///     <c>GetTheme*</c> lookups when matching generated <c>ThemeVariations</c>, <c>ThemeColors</c>,
///     <c>ThemeConstants</c>, <c>ThemeFontSizes</c>, or <c>ThemeFonts</c> constants exist in the compilation
///     (<c>GF_Godot_007</c>). Unknown strings outside the generated tables are never flagged.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GodotHardcodedThemeTokenAnalyzer : DiagnosticAnalyzer
{
    private const string GeneratedNamespace = "GFramework.Godot.Generated";
    private const string NameSuffix = "Name";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } = [AnalyzerDiagnostics.HardcodedThemeToken];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(OnCompilationStart);
    }

    private static void OnCompilationStart(CompilationStartAnalysisContext startContext)
    {
        var compilation = startContext.Compilation;
        var controlSymbol = compilation.GetTypeByMetadataName("Godot.Control");
        var windowSymbol = compilation.GetTypeByMetadataName("Godot.Window");
        if (controlSymbol is null && windowSymbol is null)
        {
            return;
        }

        var tables = GeneratedThemeTables.Create(compilation);
        if (!tables.HasAny)
        {
            return;
        }

        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();
        var ownerSymbols = new ThemeOwnerSymbols(controlSymbol, windowSymbol);

        if (tables.Variations.Count > 0)
        {
            startContext.RegisterOperationAction(
                ctx => AnalyzeSimpleAssignment(ctx, ownerSymbols, tables, generatedTreeCache),
                OperationKind.SimpleAssignment);
        }

        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, ownerSymbols, tables, generatedTreeCache),
            OperationKind.Invocation);
    }

    private static void AnalyzeSimpleAssignment(
        OperationAnalysisContext context,
        ThemeOwnerSymbols ownerSymbols,
        GeneratedThemeTables tables,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (context.Operation is not ISimpleAssignmentOperation assignment
            || assignment.IsImplicit
            || assignment.Target is not IPropertyReferenceOperation propertyRef)
        {
            return;
        }

        if (!string.Equals(propertyRef.Property.Name, "ThemeTypeVariation", StringComparison.Ordinal)
            || !ownerSymbols.IsThemeOwner(propertyRef.Property.OriginalDefinition.ContainingType))
        {
            return;
        }

        if (!TryExtractStringLiteral(assignment.Value, out var literal, out var location)
            || !tables.Variations.TryGetValue(literal, out var memberName))
        {
            return;
        }

        ReportIfNotGenerated(context, location, literal, "ThemeVariations", memberName, generatedTreeCache);
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        ThemeOwnerSymbols ownerSymbols,
        GeneratedThemeTables tables,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (context.Operation is not IInvocationOperation invocation || invocation.IsImplicit)
        {
            return;
        }

        var method = invocation.TargetMethod;
        if (!ownerSymbols.IsThemeOwner(method.OriginalDefinition.ContainingType))
        {
            return;
        }

        if (!TryResolveMethodTokenTable(method.Name, tables, out var tokenTypeName, out var tokenMap))
        {
            return;
        }

        foreach (var argument in invocation.Arguments)
        {
            if (argument.IsImplicit || argument.Parameter is null)
            {
                continue;
            }

            if (argument.Parameter.Ordinal == 0)
            {
                CheckArgumentAgainstTable(context, argument.Value, tokenTypeName, tokenMap, generatedTreeCache);
            }
            else if (argument.Parameter.Ordinal == 1 && tables.Variations.Count > 0)
            {
                CheckArgumentAgainstTable(context, argument.Value, "ThemeVariations", tables.Variations, generatedTreeCache);
            }
        }
    }

    private static void CheckArgumentAgainstTable(
        OperationAnalysisContext context,
        IOperation valueOperation,
        string tableTypeName,
        ImmutableDictionary<string, string> tokenMap,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (tokenMap.Count == 0
            || !TryExtractStringLiteral(valueOperation, out var literal, out var location)
            || !tokenMap.TryGetValue(literal, out var memberName))
        {
            return;
        }

        ReportIfNotGenerated(context, location, literal, tableTypeName, memberName, generatedTreeCache);
    }

    private static bool TryResolveMethodTokenTable(
        string methodName,
        GeneratedThemeTables tables,
        out string tableTypeName,
        out ImmutableDictionary<string, string> tokenMap)
    {
        switch (methodName)
        {
            case "GetThemeColor":
                tableTypeName = "ThemeColors";
                tokenMap = tables.Colors;
                return true;
            case "GetThemeConstant":
                tableTypeName = "ThemeConstants";
                tokenMap = tables.Constants;
                return true;
            case "GetThemeFont":
                tableTypeName = "ThemeFonts";
                tokenMap = tables.Fonts;
                return true;
            case "GetThemeFontSize":
                tableTypeName = "ThemeFontSizes";
                tokenMap = tables.FontSizes;
                return true;
            case "GetThemeStylebox":
                tableTypeName = "ThemeStyleboxes";
                tokenMap = tables.Styleboxes;
                return true;
            case "GetThemeIcon":
                tableTypeName = "ThemeIcons";
                tokenMap = tables.Icons;
                return true;
            default:
                tableTypeName = string.Empty;
                tokenMap = ImmutableDictionary<string, string>.Empty;
                return false;
        }
    }

    private static void ReportIfNotGenerated(
        OperationAnalysisContext context,
        Location location,
        string literal,
        string tableTypeName,
        string memberName,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        var tree = location.SourceTree;
        if (tree is null
            || GeneratedCodeHelper.IsGeneratedCode(
                tree,
                context.Options.AnalyzerConfigOptionsProvider,
                generatedTreeCache,
                context.CancellationToken))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.HardcodedThemeToken,
            location,
            literal,
            tableTypeName,
            memberName));
    }

    private static bool TryExtractStringLiteral(IOperation operation, out string literal, out Location location)
    {
        var current = operation;
        while (current is IConversionOperation conversion)
        {
            current = conversion.Operand;
        }

        if (current is IObjectCreationOperation { Arguments.Length: 1 } creation
            && string.Equals(creation.Type?.Name, "StringName", StringComparison.Ordinal))
        {
            current = creation.Arguments[0].Value;
            while (current is IConversionOperation innerConversion)
            {
                current = innerConversion.Operand;
            }
        }

        if (current is ILiteralOperation { ConstantValue: { HasValue: true, Value: string value } }
            && value.Length > 0)
        {
            literal = value;
            location = current.Syntax.GetLocation();
            return true;
        }

        literal = string.Empty;
        location = Location.None;
        return false;
    }

    private static ImmutableDictionary<string, string> CollectTokenMap(INamedTypeSymbol? type)
    {
        if (type is null)
        {
            return ImmutableDictionary<string, string>.Empty;
        }

        var accessibleFields = new HashSet<string>(StringComparer.Ordinal);
        foreach (var member in type.GetMembers())
        {
            if (member is IFieldSymbol field && field.DeclaredAccessibility != Accessibility.Private)
            {
                accessibleFields.Add(field.Name);
            }
        }

        var builder = ImmutableDictionary.CreateBuilder<string, string>(StringComparer.Ordinal);
        foreach (var member in type.GetMembers())
        {
            if (member is not IFieldSymbol { IsConst: true, ConstantValue: string literal } field
                || field.DeclaredAccessibility == Accessibility.Private
                || string.IsNullOrEmpty(literal))
            {
                continue;
            }

            var recommendedName = ResolveRecommendedMemberName(field.Name, accessibleFields);
            if (!builder.TryGetValue(literal, out var existing)
                || (existing.EndsWith(NameSuffix, StringComparison.Ordinal)
                    && !recommendedName.EndsWith(NameSuffix, StringComparison.Ordinal)))
            {
                builder[literal] = recommendedName;
            }
        }

        return builder.ToImmutable();
    }

    private static string ResolveRecommendedMemberName(string constFieldName, HashSet<string> accessibleFields)
    {
        if (constFieldName.EndsWith(NameSuffix, StringComparison.Ordinal)
            && constFieldName.Length > NameSuffix.Length)
        {
            var baseName = constFieldName.Substring(0, constFieldName.Length - NameSuffix.Length);
            if (accessibleFields.Contains(baseName))
            {
                return baseName;
            }
        }

        return constFieldName;
    }

    private readonly struct ThemeOwnerSymbols(INamedTypeSymbol? controlSymbol, INamedTypeSymbol? windowSymbol)
    {
        public INamedTypeSymbol? ControlSymbol { get; } = controlSymbol;

        public INamedTypeSymbol? WindowSymbol { get; } = windowSymbol;

        public bool IsThemeOwner(INamedTypeSymbol? containingType) =>
            containingType is not null
            && ((ControlSymbol is not null && SymbolEqualityComparer.Default.Equals(containingType, ControlSymbol))
                || (WindowSymbol is not null && SymbolEqualityComparer.Default.Equals(containingType, WindowSymbol)));
    }

    private sealed class GeneratedThemeTables
    {
        private GeneratedThemeTables(Compilation compilation)
        {
            Variations = CollectTokenMap(compilation.GetTypeByMetadataName(GeneratedNamespace + ".ThemeVariations"));
            Colors = CollectTokenMap(compilation.GetTypeByMetadataName(GeneratedNamespace + ".ThemeColors"));
            Constants = CollectTokenMap(compilation.GetTypeByMetadataName(GeneratedNamespace + ".ThemeConstants"));
            FontSizes = CollectTokenMap(compilation.GetTypeByMetadataName(GeneratedNamespace + ".ThemeFontSizes"));
            Fonts = CollectTokenMap(compilation.GetTypeByMetadataName(GeneratedNamespace + ".ThemeFonts"));
            Styleboxes = CollectTokenMap(compilation.GetTypeByMetadataName(GeneratedNamespace + ".ThemeStyleboxes"));
            Icons = CollectTokenMap(compilation.GetTypeByMetadataName(GeneratedNamespace + ".ThemeIcons"));
        }

        public ImmutableDictionary<string, string> Variations
        {
            get;
        }

        public ImmutableDictionary<string, string> Colors
        {
            get;
        }

        public ImmutableDictionary<string, string> Constants
        {
            get;
        }

        public ImmutableDictionary<string, string> FontSizes
        {
            get;
        }

        public ImmutableDictionary<string, string> Fonts
        {
            get;
        }

        public ImmutableDictionary<string, string> Styleboxes
        {
            get;
        }

        public ImmutableDictionary<string, string> Icons
        {
            get;
        }

        public bool HasAny =>
            Variations.Count > 0
            || Colors.Count > 0
            || Constants.Count > 0
            || FontSizes.Count > 0
            || Fonts.Count > 0
            || Styleboxes.Count > 0
            || Icons.Count > 0;

        public static GeneratedThemeTables Create(Compilation compilation) => new(compilation);
    }
}
