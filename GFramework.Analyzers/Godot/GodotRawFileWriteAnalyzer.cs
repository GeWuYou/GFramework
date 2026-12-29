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

namespace GFramework.Analyzers.Godot;

/// <summary>
///     Opt-in analyzer (<c>GF_Godot_006</c>, disabled by default) flagging direct <c>System.IO.File</c> write and
///     mutation calls in game code so teams standardize persistence on <c>IStorage</c>, <c>GodotFileStorage</c>,
///     or <c>VersionedDocumentStore&lt;T&gt;</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GodotRawFileWriteAnalyzer : DiagnosticAnalyzer
{
    private static readonly ImmutableHashSet<string> WriteAndMutationMethods = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "WriteAllText",
        "WriteAllTextAsync",
        "WriteAllBytes",
        "WriteAllBytesAsync",
        "WriteAllLines",
        "WriteAllLinesAsync",
        "AppendAllText",
        "AppendAllTextAsync",
        "AppendAllLines",
        "AppendAllLinesAsync",
        "AppendText",
        "Create",
        "CreateText",
        "OpenWrite",
        "Move",
        "Replace");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } = [AnalyzerDiagnostics.RawFileWriteInGameCode];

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
        var fileSymbol = startContext.Compilation.GetTypeByMetadataName("System.IO.File");
        if (fileSymbol is null)
        {
            return;
        }

        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();
        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, fileSymbol, generatedTreeCache),
            OperationKind.Invocation);
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        INamedTypeSymbol fileSymbol,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (context.Operation is not IInvocationOperation invocation || invocation.IsImplicit)
        {
            return;
        }

        var method = invocation.TargetMethod;
        if (!WriteAndMutationMethods.Contains(method.Name))
        {
            return;
        }

        if (!SymbolEqualityComparer.Default.Equals(method.OriginalDefinition.ContainingType, fileSymbol))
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
            AnalyzerDiagnostics.RawFileWriteInGameCode,
            invocation.Syntax.GetLocation(),
            method.Name));
    }
}
