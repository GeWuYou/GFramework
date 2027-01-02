// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using GFramework.Analyzers.Configuration;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Godot;

/// <summary>
///     Flags hardcoded localization key string literals in <c>ILocalizationService</c>,
///     <c>Godot.TranslationServer</c>, <c>Godot.GodotObject</c>, and configured wrapper method calls
///     when a generated <c>LocalizationKeys</c> type is present in the compilation (<c>GF_Godot_005</c>).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GodotHardcodedLocalizationKeyAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    ///     Diagnostic property key storing the resolved namespace of the generated <c>LocalizationKeys</c> type
    ///     for code fixes.
    /// </summary>
    internal const string LocalizationNamespacePropertyKey = "LocalizationNamespace";

    /// <summary>
    ///     Diagnostic property key storing the member access path under <c>LocalizationKeys</c> (for example
    ///     <c>L10n.MenuPlay</c> or <c>MenuPlay</c>) for code fixes.
    /// </summary>
    internal const string LocalizationMemberAccessPropertyKey = "LocalizationMemberAccess";

    private const string DefaultLocalizationNamespace = "GFramework.Godot.Generated";
    private const string LocalizationNamespaceBuildProperty = "build_property.GFrameworkLocalizationNamespace";
    private const string LocalizationKeysTypeName = "LocalizationKeys";
    private const string RawKeyPatternFieldName = "RawKeyPattern";

    private static readonly ImmutableHashSet<string> LocalizationServiceMethodNames = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "Get",
        "GetPlural",
        "TryGet",
        "HasKey");

    private static readonly ImmutableHashSet<string> TranslationServerMethodNames = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "Translate",
        "TranslatePlural");

    private static readonly ImmutableHashSet<string> GodotObjectMethodNames = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "Tr",
        "TrN");

    private static readonly char[] OptionSeparators = [',', ';'];

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } = [AnalyzerDiagnostics.HardcodedLocalizationKey];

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
        var localizationNamespace = ResolveLocalizationNamespace(startContext.Options.AnalyzerConfigOptionsProvider);
        var localizationKeysType = startContext.Compilation.GetTypeByMetadataName(
            string.Concat(localizationNamespace, ".", LocalizationKeysTypeName));
        if (localizationKeysType is null)
        {
            return;
        }

        var keyMap = CollectGeneratedLocalizationConstants(localizationKeysType);
        if (keyMap.Count == 0)
        {
            return;
        }

        var localizationTypes = new LocalizationTypeSymbols(
            startContext.Compilation.GetTypeByMetadataName(
                "GFramework.Core.Abstractions.Localization.ILocalizationService"),
            startContext.Compilation.GetTypeByMetadataName("Godot.TranslationServer"),
            startContext.Compilation.GetTypeByMetadataName("Godot.GodotObject"));

        // Scoped to a single compilation (released when compilation analysis ends). Per-SyntaxTree .editorconfig
        // options are immutable within a compilation, and concurrent first-read parsing races are benign/idempotent.
        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();
        var customMethodsCache = new ConcurrentDictionary<SyntaxTree, ImmutableHashSet<string>>();

        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(
                ctx,
                localizationNamespace,
                keyMap,
                localizationTypes,
                generatedTreeCache,
                customMethodsCache),
            OperationKind.Invocation);
    }

    private static string ResolveLocalizationNamespace(AnalyzerConfigOptionsProvider optionsProvider)
    {
        if (optionsProvider.GlobalOptions.TryGetValue(LocalizationNamespaceBuildProperty, out var configured)
            && !string.IsNullOrWhiteSpace(configured))
        {
            return configured.Trim();
        }

        return DefaultLocalizationNamespace;
    }

    private static ImmutableDictionary<string, string> CollectGeneratedLocalizationConstants(
        INamedTypeSymbol localizationKeysType)
    {
        var builder = ImmutableDictionary.CreateBuilder<string, string>(StringComparer.Ordinal);
        CollectConstantsFromType(localizationKeysType, memberPrefix: string.Empty, builder);
        return builder.ToImmutable();
    }

    private static void CollectConstantsFromType(
        INamedTypeSymbol type,
        string memberPrefix,
        ImmutableDictionary<string, string>.Builder builder)
    {
        foreach (var member in type.GetMembers())
        {
            if (member is not IFieldSymbol { IsConst: true, ConstantValue: string literal } field
                || field.DeclaredAccessibility == Accessibility.Private
                || string.IsNullOrEmpty(literal))
            {
                continue;
            }

            if (memberPrefix.Length == 0
                && string.Equals(field.Name, RawKeyPatternFieldName, StringComparison.Ordinal))
            {
                continue;
            }

            if (!builder.ContainsKey(literal))
            {
                var accessPath = memberPrefix.Length == 0
                    ? field.Name
                    : string.Concat(memberPrefix, ".", field.Name);
                builder.Add(literal, accessPath);
            }
        }

        foreach (var nestedType in type.GetTypeMembers())
        {
            if (nestedType.DeclaredAccessibility == Accessibility.Private)
            {
                continue;
            }

            var nestedPrefix = memberPrefix.Length == 0
                ? nestedType.Name
                : string.Concat(memberPrefix, ".", nestedType.Name);
            CollectConstantsFromType(nestedType, nestedPrefix, builder);
        }
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        string localizationNamespace,
        ImmutableDictionary<string, string> keyMap,
        LocalizationTypeSymbols localizationTypes,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache,
        ConcurrentDictionary<SyntaxTree, ImmutableHashSet<string>> customMethodsCache)
    {
        if (context.Operation is not IInvocationOperation invocation || invocation.IsImplicit)
        {
            return;
        }

        var tree = invocation.Syntax.SyntaxTree;
        var optionsProvider = context.Options.AnalyzerConfigOptionsProvider;
        if (GeneratedCodeHelper.IsGeneratedCode(tree, optionsProvider, generatedTreeCache, context.CancellationToken))
        {
            return;
        }

        var builtInKind = ClassifyBuiltInLocalizationMethod(
            invocation.TargetMethod.Name,
            invocation.TargetMethod.OriginalDefinition.ContainingType,
            localizationTypes);
        if (builtInKind == BuiltInMethodKind.None
            && !GetCustomLocalizationMethods(tree, optionsProvider, customMethodsCache)
                .Contains(invocation.TargetMethod.Name))
        {
            return;
        }

        foreach (var argument in invocation.Arguments)
        {
            if (builtInKind != BuiltInMethodKind.None && !IsBuiltInKeyArgument(builtInKind, argument))
            {
                continue;
            }

            if (!TryExtractStringLiteral(argument.Value, out var literal, out var location))
            {
                continue;
            }

            if (keyMap.TryGetValue(literal, out var memberAccess))
            {
                var properties = ImmutableDictionary<string, string?>.Empty
                    .Add(LocalizationNamespacePropertyKey, localizationNamespace)
                    .Add(LocalizationMemberAccessPropertyKey, memberAccess);
                context.ReportDiagnostic(Diagnostic.Create(
                    AnalyzerDiagnostics.HardcodedLocalizationKey,
                    location,
                    properties,
                    literal,
                    memberAccess));
            }
        }
    }

    private static BuiltInMethodKind ClassifyBuiltInLocalizationMethod(
        string methodName,
        INamedTypeSymbol? containingType,
        LocalizationTypeSymbols symbols)
    {
        if (containingType is null)
        {
            return BuiltInMethodKind.None;
        }

        if (LocalizationServiceMethodNames.Contains(methodName)
            && SymbolAnalysisHelper.DerivesFromOrImplements(containingType, symbols.LocalizationServiceType))
        {
            return string.Equals(methodName, "GetPlural", StringComparison.Ordinal)
                ? BuiltInMethodKind.DualKey
                : BuiltInMethodKind.SingleKey;
        }

        if (TranslationServerMethodNames.Contains(methodName)
            && SymbolEqualityComparer.Default.Equals(containingType, symbols.TranslationServerType))
        {
            return string.Equals(methodName, "TranslatePlural", StringComparison.Ordinal)
                ? BuiltInMethodKind.DualKey
                : BuiltInMethodKind.SingleKey;
        }

        if (GodotObjectMethodNames.Contains(methodName)
            && SymbolAnalysisHelper.DerivesFromOrImplements(containingType, symbols.GodotObjectType))
        {
            return string.Equals(methodName, "TrN", StringComparison.Ordinal)
                ? BuiltInMethodKind.DualKey
                : BuiltInMethodKind.SingleKey;
        }

        return BuiltInMethodKind.None;
    }

    private static bool IsBuiltInKeyArgument(BuiltInMethodKind kind, IArgumentOperation argument)
    {
        var ordinal = argument.Parameter?.Ordinal ?? -1;
        return kind switch
        {
            BuiltInMethodKind.SingleKey => ordinal == 0,
            BuiltInMethodKind.DualKey => ordinal is 0 or 1,
            _ => false,
        };
    }

    private enum BuiltInMethodKind
    {
        None = 0,
        SingleKey = 1,
        DualKey = 2,
    }

    private static ImmutableHashSet<string> GetCustomLocalizationMethods(
        SyntaxTree tree,
        AnalyzerConfigOptionsProvider optionsProvider,
        ConcurrentDictionary<SyntaxTree, ImmutableHashSet<string>> customMethodsCache)
    {
        if (customMethodsCache.TryGetValue(tree, out var cached))
        {
            return cached;
        }

        var options = optionsProvider.GetOptions(tree);
        var builder = ImmutableHashSet.CreateBuilder<string>(StringComparer.Ordinal);
        AddConfiguredMethods(options, AnalyzerOptionKeys.LocalizationMethods, builder);
        AddConfiguredMethods(options, AnalyzerOptionKeys.LocalizationPluralMethods, builder);
        var resolved = builder.Count == 0 ? [] : builder.ToImmutable();

        customMethodsCache.TryAdd(tree, resolved);
        return resolved;
    }

    private static void AddConfiguredMethods(
        AnalyzerConfigOptions options,
        string optionKey,
        ImmutableHashSet<string>.Builder builder)
    {
        if (!options.TryGetValue(optionKey, out var rawMethods) || string.IsNullOrWhiteSpace(rawMethods))
        {
            return;
        }

        foreach (var token in rawMethods.Split(OptionSeparators, StringSplitOptions.RemoveEmptyEntries))
        {
            var trimmed = token.Trim();
            if (trimmed.Length > 0)
            {
                builder.Add(trimmed);
            }
        }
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

        if (current is ILiteralOperation { ConstantValue: { HasValue: true, Value: string value } })
        {
            literal = value;
            location = current.Syntax.GetLocation();
            return true;
        }

        literal = string.Empty;
        location = Location.None;
        return false;
    }

    private readonly struct LocalizationTypeSymbols(
        INamedTypeSymbol? localizationServiceType,
        INamedTypeSymbol? translationServerType,
        INamedTypeSymbol? godotObjectType)
    {
        public INamedTypeSymbol? LocalizationServiceType { get; } = localizationServiceType;

        public INamedTypeSymbol? TranslationServerType { get; } = translationServerType;

        public INamedTypeSymbol? GodotObjectType { get; } = godotObjectType;
    }
}
