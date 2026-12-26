// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Threading;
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
    private const int ContinueOnCapturedContextFlag = 1;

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
        var compilation = startContext.Compilation;
        var hostSymbols = new HostContextSymbols(
            compilation.GetTypeByMetadataName("Godot.Node"),
            compilation.GetTypeByMetadataName("GFramework.Core.Abstractions.Architectures.IAsyncArchitectureHost"),
            compilation.GetTypeByMetadataName("GFramework.Godot.Scene.SceneBehaviorBase`1"),
            compilation.GetTypeByMetadataName("GFramework.Godot.UI.GodotUiView"),
            compilation.GetTypeByMetadataName("GFramework.Godot.UI.IGodotUiLifecycle"),
            compilation.GetTypeByMetadataName("System.Threading.Tasks.ConfigureAwaitOptions"),
            compilation.GetTypeByMetadataName("System.Threading.Tasks.Task"),
            compilation.GetTypeByMetadataName("System.Threading.Tasks.TaskFactory"),
            compilation.GetTypeByMetadataName("System.Threading.Tasks.TaskFactory`1"),
            compilation.GetTypeByMetadataName("System.Threading.Tasks.TaskScheduler"));
        // Scoped to a single compilation (released when compilation analysis ends). Per-SyntaxTree .editorconfig
        // options are immutable within a compilation, and concurrent first-read parsing races are benign/idempotent.
        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();
        var explicitSettingCache = new ConcurrentDictionary<SyntaxTree, bool?>();

        startContext.RegisterSyntaxTreeAction(ctx => ValidateSyntaxTreeOptions(ctx, generatedTreeCache));
        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, hostSymbols, generatedTreeCache, explicitSettingCache),
            OperationKind.Invocation);
    }

    private static void ValidateSyntaxTreeOptions(
        SyntaxTreeAnalysisContext context,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        var tree = context.Tree;
        var optionsProvider = context.Options.AnalyzerConfigOptionsProvider;
        if (GeneratedCodeHelper.IsGeneratedCode(tree, optionsProvider, generatedTreeCache, context.CancellationToken))
        {
            return;
        }

        _ = AnalyzerOptionsReader.ReadNullableBoolean(
            optionsProvider.GetOptions(tree),
            AnalyzerOptionKeys.RequireSynchronizationContext,
            tree,
            context.ReportDiagnostic);
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        HostContextSymbols hostSymbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache,
        ConcurrentDictionary<SyntaxTree, bool?> explicitSettingCache)
    {
        if (context.Operation is not IInvocationOperation invocation || invocation.IsImplicit)
        {
            return;
        }

        if (!IsContextDroppingConfigureAwaitCall(invocation, hostSymbols.ConfigureAwaitOptionsType))
        {
            return;
        }

        if (IsInsideBackgroundTaskDelegate(invocation, hostSymbols))
        {
            return;
        }

        var tree = invocation.Syntax.SyntaxTree;
        var optionsProvider = context.Options.AnalyzerConfigOptionsProvider;
        if (GeneratedCodeHelper.IsGeneratedCode(tree, optionsProvider, generatedTreeCache, context.CancellationToken))
        {
            return;
        }

        var explicitSetting = GetExplicitSetting(tree, optionsProvider, explicitSettingCache);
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

    private static bool? GetExplicitSetting(
        SyntaxTree tree,
        AnalyzerConfigOptionsProvider optionsProvider,
        ConcurrentDictionary<SyntaxTree, bool?> explicitSettingCache)
    {
        if (explicitSettingCache.TryGetValue(tree, out var cached))
        {
            return cached;
        }

        var resolved = AnalyzerOptionsReader.ReadNullableBoolean(
            optionsProvider.GetOptions(tree),
            AnalyzerOptionKeys.RequireSynchronizationContext,
            tree,
            reportDiagnostic: null);
        explicitSettingCache.TryAdd(tree, resolved);
        return resolved;
    }

    private static bool IsContextDroppingConfigureAwaitCall(
        IInvocationOperation invocation,
        INamedTypeSymbol? configureAwaitOptionsType)
    {
        if (!string.Equals(invocation.TargetMethod.Name, "ConfigureAwait", StringComparison.Ordinal)
            || invocation.Arguments.Length != 1)
        {
            return false;
        }

        var argument = invocation.Arguments[0];
        if (argument.Parameter?.Type.SpecialType == SpecialType.System_Boolean)
        {
            var constant = argument.Value.ConstantValue;
            return constant.HasValue && constant.Value is false;
        }

        if (configureAwaitOptionsType is not null
            && SymbolEqualityComparer.Default.Equals(argument.Parameter?.Type, configureAwaitOptionsType))
        {
            var constant = argument.Value.ConstantValue;
            return constant.HasValue && constant.Value is int optionBits && (optionBits & ContinueOnCapturedContextFlag) == 0;
        }

        return false;
    }

    private static bool IsInsideBackgroundTaskDelegate(IOperation operation, HostContextSymbols hostSymbols)
    {
        for (var current = operation.Parent; current is not null; current = current.Parent)
        {
            if (current is not IAnonymousFunctionOperation)
            {
                continue;
            }

            var outer = current.Parent;
            while (outer is IDelegateCreationOperation or IConversionOperation or IArgumentOperation)
            {
                outer = outer.Parent;
            }

            if (outer is IInvocationOperation enclosingInvocation &&
                IsBackgroundTaskDispatch(enclosingInvocation, hostSymbols))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsBackgroundTaskDispatch(IInvocationOperation invocation, HostContextSymbols hostSymbols)
    {
        var method = invocation.TargetMethod;
        var containingType = method.ContainingType?.OriginalDefinition ?? method.ContainingType;
        if (containingType is null)
        {
            return false;
        }

        if (string.Equals(method.Name, "Run", StringComparison.Ordinal)
            && hostSymbols.TaskType is not null
            && SymbolEqualityComparer.Default.Equals(containingType, hostSymbols.TaskType))
        {
            return true;
        }

        if (!string.Equals(method.Name, "StartNew", StringComparison.Ordinal)
            || !((hostSymbols.TaskFactoryType is not null
                  && SymbolEqualityComparer.Default.Equals(containingType, hostSymbols.TaskFactoryType))
                 || (hostSymbols.GenericTaskFactoryType is not null
                     && SymbolEqualityComparer.Default.Equals(containingType, hostSymbols.GenericTaskFactoryType))))
        {
            return false;
        }

        // Only exempt StartNew when an explicit TaskScheduler.Default argument guarantees ThreadPool execution;
        // default/implicit schedulers or FromCurrentSynchronizationContext() can still run on the host context.
        return HasExplicitDefaultTaskSchedulerArgument(invocation, hostSymbols.TaskSchedulerType);
    }

    private static bool HasExplicitDefaultTaskSchedulerArgument(
        IInvocationOperation invocation,
        INamedTypeSymbol? taskSchedulerType)
    {
        if (taskSchedulerType is null)
        {
            return false;
        }

        foreach (var argument in invocation.Arguments)
        {
            if (argument.IsImplicit ||
                !SymbolEqualityComparer.Default.Equals(argument.Parameter?.Type, taskSchedulerType))
            {
                continue;
            }

            var value = argument.Value;
            while (value is IConversionOperation conversion)
            {
                value = conversion.Operand;
            }

            return value is IPropertyReferenceOperation propertyReference
                   && string.Equals(propertyReference.Property.Name, "Default", StringComparison.Ordinal)
                   && SymbolEqualityComparer.Default.Equals(propertyReference.Property.ContainingType, taskSchedulerType);
        }

        return false;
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
        INamedTypeSymbol? godotUiLifecycleType,
        INamedTypeSymbol? configureAwaitOptionsType,
        INamedTypeSymbol? taskType,
        INamedTypeSymbol? taskFactoryType,
        INamedTypeSymbol? genericTaskFactoryType,
        INamedTypeSymbol? taskSchedulerType)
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

        /// <summary>
        ///     Gets the <c>System.Threading.Tasks.ConfigureAwaitOptions</c> enum symbol when targeting .NET 8+.
        /// </summary>
        public INamedTypeSymbol? ConfigureAwaitOptionsType { get; } = configureAwaitOptionsType;

        /// <summary>
        ///     Gets the <c>System.Threading.Tasks.Task</c> symbol.
        /// </summary>
        public INamedTypeSymbol? TaskType { get; } = taskType;

        /// <summary>
        ///     Gets the <c>System.Threading.Tasks.TaskFactory</c> symbol.
        /// </summary>
        public INamedTypeSymbol? TaskFactoryType { get; } = taskFactoryType;

        /// <summary>
        ///     Gets the open generic <c>System.Threading.Tasks.TaskFactory&lt;TResult&gt;</c> symbol.
        /// </summary>
        public INamedTypeSymbol? GenericTaskFactoryType { get; } = genericTaskFactoryType;

        /// <summary>
        ///     Gets the <c>System.Threading.Tasks.TaskScheduler</c> symbol.
        /// </summary>
        public INamedTypeSymbol? TaskSchedulerType { get; } = taskSchedulerType;
    }
}
