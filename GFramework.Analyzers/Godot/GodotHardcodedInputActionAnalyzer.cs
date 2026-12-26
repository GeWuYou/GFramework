// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using GFramework.Analyzers.Configuration;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Godot;

/// <summary>
///     Flags hardcoded input action string literals in Godot input API calls (and optional configured wrapper methods)
///     when <c>GFramework.Godot.Generated.InputActions</c> is present in the compilation (<c>GF_Godot_002</c>).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GodotHardcodedInputActionAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    ///     Diagnostic property key storing the matching <c>InputActions</c> constant field name for code fixes.
    /// </summary>
    internal const string ActionFieldNamePropertyKey = "ActionFieldName";

    private static readonly ImmutableHashSet<string> BuiltInInputMethodNames = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "IsActionPressed",
        "IsActionJustPressed",
        "IsActionJustReleased",
        "IsActionReleased",
        "IsAction",
        "GetActionStrength",
        "GetActionRawStrength",
        "GetAxis",
        "GetVector",
        "ActionPress",
        "ActionRelease",
        "HasAction",
        "ActionGetEvents",
        "ActionEraseEvents",
        "ActionAddEvent",
        "ActionEraseEvent");

    private static readonly char[] OptionSeparators = [',', ';'];

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } = [AnalyzerDiagnostics.HardcodedInputAction];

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
        var inputActionsType = startContext.Compilation.GetTypeByMetadataName("GFramework.Godot.Generated.InputActions");
        if (inputActionsType is null)
        {
            return;
        }

        var actionMap = CollectGeneratedActionConstants(inputActionsType);
        if (actionMap.Count == 0)
        {
            return;
        }

        var godotInputTypes = new GodotInputTypeSymbols(
            startContext.Compilation.GetTypeByMetadataName("Godot.Input"),
            startContext.Compilation.GetTypeByMetadataName("Godot.InputEvent"),
            startContext.Compilation.GetTypeByMetadataName("Godot.InputMap"));
        // Scoped to a single compilation (released when compilation analysis ends). Per-SyntaxTree .editorconfig
        // options are immutable within a compilation, and concurrent first-read parsing races are benign/idempotent.
        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();
        var customMethodsCache = new ConcurrentDictionary<SyntaxTree, ImmutableHashSet<string>>();

        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, actionMap, godotInputTypes, generatedTreeCache, customMethodsCache),
            OperationKind.Invocation);
    }

    private static ImmutableDictionary<string, string> CollectGeneratedActionConstants(INamedTypeSymbol inputActionsType)
    {
        var builder = ImmutableDictionary.CreateBuilder<string, string>(StringComparer.Ordinal);
        foreach (var member in inputActionsType.GetMembers())
        {
            if (member is IFieldSymbol { IsConst: true, ConstantValue: string literal } field &&
                !builder.ContainsKey(literal))
            {
                builder.Add(literal, field.Name);
            }
        }

        return builder.ToImmutable();
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        ImmutableDictionary<string, string> actionMap,
        GodotInputTypeSymbols godotInputTypes,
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

        if (!IsTrackedInputMethod(invocation.TargetMethod, godotInputTypes, tree, optionsProvider, customMethodsCache))
        {
            return;
        }

        foreach (var argument in invocation.Arguments)
        {
            if (!TryExtractStringLiteral(argument.Value, out var literal, out var location))
            {
                continue;
            }

            if (actionMap.TryGetValue(literal, out var fieldName))
            {
                var properties = ImmutableDictionary<string, string?>.Empty.Add(ActionFieldNamePropertyKey, fieldName);
                context.ReportDiagnostic(Diagnostic.Create(
                    AnalyzerDiagnostics.HardcodedInputAction,
                    location,
                    properties,
                    literal,
                    fieldName));
            }
        }
    }

    private static bool IsTrackedInputMethod(
        IMethodSymbol method,
        GodotInputTypeSymbols godotInputTypes,
        SyntaxTree tree,
        AnalyzerConfigOptionsProvider optionsProvider,
        ConcurrentDictionary<SyntaxTree, ImmutableHashSet<string>> customMethodsCache)
    {
        if (BuiltInInputMethodNames.Contains(method.Name) &&
            IsGodotInputOwner(method.OriginalDefinition.ContainingType, godotInputTypes))
        {
            return true;
        }

        var customMethods = GetCustomInputMethods(tree, optionsProvider, customMethodsCache);
        return customMethods.Contains(method.Name);
    }

    private static ImmutableHashSet<string> GetCustomInputMethods(
        SyntaxTree tree,
        AnalyzerConfigOptionsProvider optionsProvider,
        ConcurrentDictionary<SyntaxTree, ImmutableHashSet<string>> customMethodsCache)
    {
        if (customMethodsCache.TryGetValue(tree, out var cached))
        {
            return cached;
        }

        var options = optionsProvider.GetOptions(tree);
        ImmutableHashSet<string> resolved;
        if (!options.TryGetValue(AnalyzerOptionKeys.InputActionMethods, out var rawMethods) ||
            string.IsNullOrWhiteSpace(rawMethods))
        {
            resolved = [];
        }
        else
        {
            var builder = ImmutableHashSet.CreateBuilder<string>(StringComparer.Ordinal);
            foreach (var token in rawMethods.Split(OptionSeparators, StringSplitOptions.RemoveEmptyEntries))
            {
                var trimmed = token.Trim();
                if (trimmed.Length > 0)
                {
                    builder.Add(trimmed);
                }
            }

            resolved = builder.ToImmutable();
        }

        customMethodsCache.TryAdd(tree, resolved);
        return resolved;
    }

    private static bool IsGodotInputOwner(INamedTypeSymbol? containingType, GodotInputTypeSymbols symbols) =>
        containingType is not null &&
        (SymbolEqualityComparer.Default.Equals(containingType, symbols.InputType)
            || SymbolEqualityComparer.Default.Equals(containingType, symbols.InputEventType)
            || SymbolEqualityComparer.Default.Equals(containingType, symbols.InputMapType));

    private static bool TryExtractStringLiteral(IOperation operation, out string literal, out Location location)
    {
        var current = operation;
        while (current is IConversionOperation conversion)
        {
            current = conversion.Operand;
        }

        if (current is IObjectCreationOperation { Arguments.Length: 1 } creation &&
            string.Equals(creation.Type?.Name, "StringName", StringComparison.Ordinal))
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

    private readonly struct GodotInputTypeSymbols(
        INamedTypeSymbol? inputType,
        INamedTypeSymbol? inputEventType,
        INamedTypeSymbol? inputMapType)
    {
        public INamedTypeSymbol? InputType { get; } = inputType;
        public INamedTypeSymbol? InputEventType { get; } = inputEventType;
        public INamedTypeSymbol? InputMapType { get; } = inputMapType;
    }
}
