// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Immutable;
using GFramework.Analyzers.Configuration;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Lifecycle;

/// <summary>
///     Flags <c>ConfigureAwait(false)</c> inside <c>Godot.Node</c> subclasses, <c>IAsyncArchitectureHost</c>
///     implementations, and files marked <c>gframework_arch.require_synchronization_context = true</c>
///     (<c>GF_Life_003</c>).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SynchronizationContextAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } =
        [AnalyzerDiagnostics.ConfigureAwaitFalseInHostContext, AnalyzerDiagnostics.InvalidConfigurationOption];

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
        var godotNodeType = startContext.Compilation.GetTypeByMetadataName("Godot.Node");
        var asyncHostType = startContext.Compilation.GetTypeByMetadataName(
            "GFramework.Core.Abstractions.Architectures.IAsyncArchitectureHost");

        startContext.RegisterSyntaxTreeAction(ValidateSyntaxTreeOptions);
        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, godotNodeType, asyncHostType),
            OperationKind.Invocation);
    }

    private static void ValidateSyntaxTreeOptions(SyntaxTreeAnalysisContext context)
    {
        var tree = context.Tree;
        var options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(tree);
        if (GeneratedCodeHelper.IsGeneratedCode(tree, options, context.CancellationToken))
        {
            return;
        }

        _ = AnalyzerOptionsReader.ReadNullableBoolean(
            options,
            AnalyzerOptionKeys.RequireSynchronizationContext,
            tree,
            context.ReportDiagnostic);
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        INamedTypeSymbol? godotNodeType,
        INamedTypeSymbol? asyncHostType)
    {
        if (context.Operation is not IInvocationOperation invocation || invocation.IsImplicit)
        {
            return;
        }

        if (!IsConfigureAwaitFalseCall(invocation))
        {
            return;
        }

        var tree = invocation.Syntax.SyntaxTree;
        var options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(tree);
        if (GeneratedCodeHelper.IsGeneratedCode(tree, options, context.CancellationToken))
        {
            return;
        }

        var explicitSetting = AnalyzerOptionsReader.ReadNullableBoolean(
            options,
            AnalyzerOptionKeys.RequireSynchronizationContext,
            tree,
            reportDiagnostic: null);

        if (explicitSetting.HasValue)
        {
            if (!explicitSetting.Value)
            {
                return;
            }
        }
        else if (!IsHostBoundContext(context.ContainingSymbol, godotNodeType, asyncHostType))
        {
            return;
        }

        var displayTarget = context.ContainingSymbol?.ContainingType?.Name
                            ?? context.ContainingSymbol?.Name
                            ?? GeneratedCodeHelper.GetFileName(tree.FilePath);

        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.ConfigureAwaitFalseInHostContext,
            invocation.Syntax.GetLocation(),
            displayTarget));
    }

    private static bool IsConfigureAwaitFalseCall(IInvocationOperation invocation)
    {
        if (!string.Equals(invocation.TargetMethod.Name, "ConfigureAwait", StringComparison.Ordinal)
            || invocation.Arguments.Length != 1)
        {
            return false;
        }

        var argument = invocation.Arguments[0];
        if (argument.Parameter?.Type.SpecialType != SpecialType.System_Boolean)
        {
            return false;
        }

        var constant = argument.Value.ConstantValue;
        return constant.HasValue && constant.Value is false;
    }

    private static bool IsHostBoundContext(
        ISymbol? containingSymbol,
        INamedTypeSymbol? godotNodeType,
        INamedTypeSymbol? asyncHostType)
    {
        var containingType = containingSymbol as INamedTypeSymbol ?? containingSymbol?.ContainingType;
        return SymbolAnalysisHelper.DerivesFromOrImplements(containingType, godotNodeType)
               || SymbolAnalysisHelper.DerivesFromOrImplements(containingType, asyncHostType);
    }
}
