// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Godot;

/// <summary>
///     Opt-in analyzer (<c>GF_Godot_003</c>, disabled by default) flagging inline <c>Godot.Control.AddTheme*Override</c>
///     calls so teams can enforce centralized theme tokens and <c>theme_type_variation</c> usage.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GodotInlineThemeOverrideAnalyzer : DiagnosticAnalyzer
{
    private static readonly ImmutableHashSet<string> OverrideMethods = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "AddThemeColorOverride",
        "AddThemeConstantOverride",
        "AddThemeFontOverride",
        "AddThemeFontSizeOverride",
        "AddThemeIconOverride",
        "AddThemeStyleboxOverride");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } = [AnalyzerDiagnostics.InlineThemeOverride];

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
        var controlSymbol = startContext.Compilation.GetTypeByMetadataName("Godot.Control");
        if (controlSymbol is null)
        {
            return;
        }

        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();
        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, controlSymbol, generatedTreeCache),
            OperationKind.Invocation);
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        INamedTypeSymbol controlSymbol,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (context.Operation is not IInvocationOperation invocation || invocation.IsImplicit)
        {
            return;
        }

        var method = invocation.TargetMethod;
        if (!OverrideMethods.Contains(method.Name))
        {
            return;
        }

        if (!SymbolEqualityComparer.Default.Equals(method.OriginalDefinition.ContainingType, controlSymbol))
        {
            return;
        }

        var tree = invocation.Syntax.SyntaxTree;
        if (GeneratedCodeHelper.IsGeneratedCode(
                tree,
                context.Options.AnalyzerConfigOptionsProvider,
                generatedTreeCache,
                context.CancellationToken))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.InlineThemeOverride,
            invocation.Syntax.GetLocation(),
            method.Name));
    }
}
