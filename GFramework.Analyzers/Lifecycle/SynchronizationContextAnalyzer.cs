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
///     Flags <c>ConfigureAwait(false)</c> inside <c>Godot.Node</c> subclasses,
///     <c>GFramework.Godot.Scene.SceneBehaviorBase&lt;T&gt;</c> subclasses,
///     <c>GFramework.Godot.UI.IGodotUiLifecycle</c> implementations, <c>GFramework.Godot.UI.GodotUiView</c>,
///     <c>IAsyncArchitectureHost</c> implementations, and files marked
///     <c>gframework_arch.require_synchronization_context = true</c> (<c>GF_Life_003</c>).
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
        var hostSymbols = new HostContextSymbols(
            startContext.Compilation.GetTypeByMetadataName("Godot.Node"),
            startContext.Compilation.GetTypeByMetadataName(
                "GFramework.Core.Abstractions.Architectures.IAsyncArchitectureHost"),
            startContext.Compilation.GetTypeByMetadataName("GFramework.Godot.Scene.SceneBehaviorBase`1"),
            startContext.Compilation.GetTypeByMetadataName("GFramework.Godot.UI.GodotUiView"),
            startContext.Compilation.GetTypeByMetadataName("GFramework.Godot.UI.IGodotUiLifecycle"));

        startContext.RegisterSyntaxTreeAction(ValidateSyntaxTreeOptions);
        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, hostSymbols),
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
        HostContextSymbols hostSymbols)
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
        else if (!IsHostBoundContext(context.ContainingSymbol, hostSymbols))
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
        HostContextSymbols hostSymbols)
    {
        var containingType = containingSymbol as INamedTypeSymbol ?? containingSymbol?.ContainingType;
        return SymbolAnalysisHelper.DerivesFromOrImplements(containingType, hostSymbols.GodotNodeType)
               || SymbolAnalysisHelper.DerivesFromOrImplements(containingType, hostSymbols.AsyncHostType)
               || SymbolAnalysisHelper.DerivesFromOrImplements(containingType, hostSymbols.SceneBehaviorBaseType)
               || SymbolAnalysisHelper.DerivesFromOrImplements(containingType, hostSymbols.GodotUiViewType)
               || SymbolAnalysisHelper.DerivesFromOrImplements(containingType, hostSymbols.GodotUiLifecycleType);
    }

    /// <summary>
    ///     Caches well-known host-bound Roslyn type symbols resolved once per compilation.
    /// </summary>
    private readonly struct HostContextSymbols(
        INamedTypeSymbol? godotNodeType,
        INamedTypeSymbol? asyncHostType,
        INamedTypeSymbol? sceneBehaviorBaseType,
        INamedTypeSymbol? godotUiViewType,
        INamedTypeSymbol? godotUiLifecycleType)
    {
        /// <summary>
        ///     Gets the <c>Godot.Node</c> symbol, or <see langword="null" /> when Godot is not referenced.
        /// </summary>
        public INamedTypeSymbol? GodotNodeType { get; } = godotNodeType;

        /// <summary>
        ///     Gets the <c>IAsyncArchitectureHost</c> symbol, or <see langword="null" /> when core abstractions are not referenced.
        /// </summary>
        public INamedTypeSymbol? AsyncHostType { get; } = asyncHostType;

        /// <summary>
        ///     Gets the open generic <c>SceneBehaviorBase&lt;T&gt;</c> symbol, or <see langword="null" /> when Godot scene helpers are not referenced.
        /// </summary>
        public INamedTypeSymbol? SceneBehaviorBaseType { get; } = sceneBehaviorBaseType;

        /// <summary>
        ///     Gets the <c>GodotUiView</c> symbol, or <see langword="null" /> when Godot UI helpers are not referenced.
        /// </summary>
        public INamedTypeSymbol? GodotUiViewType { get; } = godotUiViewType;

        /// <summary>
        ///     Gets the <c>IGodotUiLifecycle</c> symbol, or <see langword="null" /> when Godot UI lifecycle contracts are not referenced.
        /// </summary>
        public INamedTypeSymbol? GodotUiLifecycleType { get; } = godotUiLifecycleType;
    }
}
