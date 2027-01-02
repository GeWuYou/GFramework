// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Lifecycle;

/// <summary>
///     Forbids <c>async void</c> methods, local functions, and anonymous lambdas in non-test production compilations
///     referencing Godot (<c>GF_Life_004</c>). Test assemblies, test-attributed methods/fixtures, and generated code
///     are exempted automatically.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GodotAsyncVoidAnalyzer : DiagnosticAnalyzer
{
    private const string IsTestProjectBuildProperty = "build_property.IsTestProject";

    private static readonly string[] TestAssemblySuffixes =
    [
        ".Tests",
        ".Test",
        ".UnitTests",
        ".IntegrationTests",
        ".AcceptanceTests",
        ".Specs",
    ];

    private static readonly ImmutableHashSet<string> TestAttributeNames = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "TestAttribute",
        "TestCaseAttribute",
        "TestCaseSourceAttribute",
        "FactAttribute",
        "TheoryAttribute",
        "TestMethodAttribute",
        "DataTestMethodAttribute",
        "TestFixtureAttribute",
        "TestClassAttribute");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } = [AnalyzerDiagnostics.AsyncVoidInGodotCode];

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
        if (startContext.Compilation.GetTypeByMetadataName("Godot.Node") is null)
        {
            return;
        }

        if (IsTestAssembly(startContext.Compilation, startContext.Options.AnalyzerConfigOptionsProvider))
        {
            return;
        }

        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();

        startContext.RegisterSymbolAction(
            ctx => AnalyzeMethodSymbol(ctx, generatedTreeCache),
            SymbolKind.Method);

        startContext.RegisterOperationAction(
            ctx => AnalyzeLocalFunction(ctx, generatedTreeCache),
            OperationKind.LocalFunction);

        startContext.RegisterOperationAction(
            ctx => AnalyzeAnonymousFunction(ctx, generatedTreeCache),
            OperationKind.AnonymousFunction);
    }

    private static void AnalyzeMethodSymbol(
        SymbolAnalysisContext context,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (context.Symbol is not IMethodSymbol method
            || !method.IsAsync
            || !method.ReturnsVoid
            || (method.MethodKind != MethodKind.Ordinary
                && method.MethodKind != MethodKind.ExplicitInterfaceImplementation))
        {
            return;
        }

        if (IsTestAttributed(method) || IsTestAttributed(method.ContainingType))
        {
            return;
        }

        foreach (var location in method.Locations)
        {
            var tree = location.SourceTree;
            if (tree is null
                || GeneratedCodeHelper.IsGeneratedCode(
                    tree,
                    context.Options.AnalyzerConfigOptionsProvider,
                    generatedTreeCache,
                    context.CancellationToken))
            {
                continue;
            }

            var displayName = method.ContainingType is null
                ? method.Name
                : string.Concat(method.ContainingType.Name, ".", method.Name);
            context.ReportDiagnostic(Diagnostic.Create(
                AnalyzerDiagnostics.AsyncVoidInGodotCode,
                location,
                displayName));
        }
    }

    private static void AnalyzeLocalFunction(
        OperationAnalysisContext context,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (context.Operation is not ILocalFunctionOperation localFunction
            || !localFunction.Symbol.IsAsync
            || !localFunction.Symbol.ReturnsVoid)
        {
            return;
        }

        if (IsEnclosingSymbolTestAttributed(context.ContainingSymbol))
        {
            return;
        }

        var tree = localFunction.Syntax.SyntaxTree;
        if (GeneratedCodeHelper.IsGeneratedCode(
                tree,
                context.Options.AnalyzerConfigOptionsProvider,
                generatedTreeCache,
                context.CancellationToken))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.AsyncVoidInGodotCode,
            localFunction.Syntax.GetLocation(),
            localFunction.Symbol.Name));
    }

    private static void AnalyzeAnonymousFunction(
        OperationAnalysisContext context,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (context.Operation is not IAnonymousFunctionOperation anonymousFunction
            || !anonymousFunction.Symbol.IsAsync
            || !anonymousFunction.Symbol.ReturnsVoid)
        {
            return;
        }

        if (IsEnclosingSymbolTestAttributed(context.ContainingSymbol))
        {
            return;
        }

        var tree = anonymousFunction.Syntax.SyntaxTree;
        if (GeneratedCodeHelper.IsGeneratedCode(
                tree,
                context.Options.AnalyzerConfigOptionsProvider,
                generatedTreeCache,
                context.CancellationToken))
        {
            return;
        }

        var containerName = context.ContainingSymbol?.Name ?? "anonymous delegate";
        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.AsyncVoidInGodotCode,
            anonymousFunction.Syntax.GetLocation(),
            containerName));
    }

    private static bool IsTestAssembly(Compilation compilation, AnalyzerConfigOptionsProvider optionsProvider)
    {
        if (optionsProvider.GlobalOptions.TryGetValue(IsTestProjectBuildProperty, out var isTestProject)
            && bool.TryParse(isTestProject.Trim(), out var parsed)
            && parsed)
        {
            return true;
        }

        var assemblyName = compilation.AssemblyName;
        if (string.IsNullOrEmpty(assemblyName))
        {
            return false;
        }

        foreach (var suffix in TestAssemblySuffixes)
        {
            if (assemblyName!.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsEnclosingSymbolTestAttributed(ISymbol? symbol)
    {
        for (var current = symbol; current is not null; current = current.ContainingSymbol)
        {
            if (IsTestAttributed(current))
            {
                return true;
            }

            if (current is INamespaceSymbol)
            {
                break;
            }
        }

        return false;
    }

    private static bool IsTestAttributed(ISymbol? symbol)
    {
        if (symbol is null)
        {
            return false;
        }

        foreach (var attribute in symbol.GetAttributes())
        {
            var attrName = attribute.AttributeClass?.Name;
            if (attrName is not null && TestAttributeNames.Contains(attrName))
            {
                return true;
            }
        }

        return false;
    }
}
