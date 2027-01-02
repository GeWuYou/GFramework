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

namespace GFramework.Analyzers.Lifecycle;

/// <summary>
///     Detects silently discarded handles returned by <c>IEventBus.Subscribe</c>,
///     <c>IEventBus.SubscribeWithContext</c>, <c>IEvent.Register</c>,
///     <c>IReadonlyBindableProperty&lt;T&gt;.Register*</c>, <c>IReadonlyStore&lt;T&gt;.Subscribe*</c>,
///     <c>IPauseStackManager.PauseScope</c>, <c>IPauseStackManager.Push</c>,
///     <c>GodotPauseHandler.BindGroup</c>, <c>SignalBuilder.ToDisposable</c>, as well as unbound/undisposed
///     <c>UiSubscriptionScope</c> instances (<c>GF_Life_002</c>).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SubscriptionAndPauseAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } =
        [AnalyzerDiagnostics.DiscardedLifecycleHandle];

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
        var symbols = KnownLifecycleSymbols.Create(startContext.Compilation);
        if (!symbols.HasAny)
        {
            return;
        }

        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();
        startContext.RegisterOperationAction(
            ctx => AnalyzeExpressionStatement(ctx, symbols, generatedTreeCache),
            OperationKind.ExpressionStatement);

        UiSubscriptionScopeLifecycleTracker.Register(
            startContext,
            symbols.UiSubscriptionScopeType,
            generatedTreeCache);
    }

    private static void AnalyzeExpressionStatement(
        OperationAnalysisContext context,
        KnownLifecycleSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (context.Operation is not IExpressionStatementOperation expressionStatement)
        {
            return;
        }

        // Explicit discard assignments (`_ = bus.Subscribe(...)` or `_ = bus?.Subscribe(...)`) are
        // ISimpleAssignmentOperation and intentionally allowed.
        var formattedName = TryResolveDiscardedHandleName(expressionStatement.Operation, symbols);
        if (formattedName is null)
        {
            return;
        }

        var tree = expressionStatement.Syntax.SyntaxTree;
        if (GeneratedCodeHelper.IsGeneratedCode(
                tree,
                context.Options.AnalyzerConfigOptionsProvider,
                generatedTreeCache,
                context.CancellationToken))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.DiscardedLifecycleHandle,
            expressionStatement.Syntax.GetLocation(),
            formattedName));
    }

    private static string? TryResolveDiscardedHandleName(IOperation operation, KnownLifecycleSymbols symbols)
    {
        if (UiSubscriptionScopeLifecycleTracker.IsDiscardedUnboundScopeStatement(
                operation,
                symbols.UiSubscriptionScopeType))
        {
            return "UiSubscriptionScope";
        }

        var inner = UnwrapInvocationTarget(operation);
        if (inner is not IInvocationOperation invocation)
        {
            return null;
        }

        var method = invocation.TargetMethod;
        if (!MatchesTrackedHandleMethod(method, symbols))
        {
            return null;
        }

        return method.ContainingType is null
            ? method.Name
            : string.Concat(method.ContainingType.Name, ".", method.Name);
    }

    private static IOperation UnwrapInvocationTarget(IOperation operation)
    {
        var inner = operation;
        while (true)
        {
            if (inner is IConversionOperation conversion)
            {
                inner = conversion.Operand;
                continue;
            }

            if (inner is IConditionalAccessOperation conditionalAccess)
            {
                inner = conditionalAccess.WhenNotNull;
                continue;
            }

            return inner;
        }
    }

    private static bool MatchesTrackedHandleMethod(IMethodSymbol method, KnownLifecycleSymbols symbols)
    {
        if (SymbolAnalysisHelper.ImplementsInterfaceMethod(method, symbols.EventBusType, "Subscribe")
            || SymbolAnalysisHelper.ImplementsInterfaceMethod(method, symbols.EventBusType, "SubscribeWithContext")
            || SymbolAnalysisHelper.ImplementsInterfaceMethod(method, symbols.EventType, "Register")
            || SymbolAnalysisHelper.ImplementsInterfaceMethod(method, symbols.PauseManagerType, "PauseScope")
            || SymbolAnalysisHelper.ImplementsInterfaceMethod(method, symbols.PauseManagerType, "Push")
            || SymbolAnalysisHelper.ImplementsInterfaceMethod(method, symbols.ReadonlyStoreType, "Subscribe")
            || SymbolAnalysisHelper.ImplementsInterfaceMethod(method, symbols.ReadonlyStoreType, "SubscribeWithInitValue"))
        {
            return true;
        }

        if (symbols.GodotPauseHandlerType is not null
            && string.Equals(method.Name, "BindGroup", StringComparison.Ordinal)
            && SymbolAnalysisHelper.DerivesFromOrImplements(
                method.OriginalDefinition.ContainingType,
                symbols.GodotPauseHandlerType))
        {
            return true;
        }

        if (symbols.SignalBuilderType is not null
            && string.Equals(method.Name, "ToDisposable", StringComparison.Ordinal)
            && SymbolEqualityComparer.Default.Equals(
                method.OriginalDefinition.ContainingType,
                symbols.SignalBuilderType))
        {
            return true;
        }

        return IsBindablePropertyRegisterMethod(method, symbols);
    }

    private static bool IsBindablePropertyRegisterMethod(IMethodSymbol method, KnownLifecycleSymbols symbols)
    {
        if (symbols.ReadonlyBindablePropertyType is null
            || !method.Name.StartsWith("Register", StringComparison.Ordinal))
        {
            return false;
        }

        if (SymbolAnalysisHelper.ImplementsInterfaceMethod(method, symbols.ReadonlyBindablePropertyType, method.Name))
        {
            return true;
        }

        return method.IsExtensionMethod
               && method.Parameters.Length > 0
               && SymbolAnalysisHelper.DerivesFromOrImplements(method.Parameters[0].Type, symbols.ReadonlyBindablePropertyType)
               && SymbolAnalysisHelper.DerivesFromOrImplements(method.ReturnType, symbols.DisposableType);
    }

    private readonly struct KnownLifecycleSymbols(
        INamedTypeSymbol? eventBusType,
        INamedTypeSymbol? eventType,
        INamedTypeSymbol? readonlyBindablePropertyType,
        INamedTypeSymbol? pauseManagerType,
        INamedTypeSymbol? readonlyStoreType,
        INamedTypeSymbol? godotPauseHandlerType,
        INamedTypeSymbol? signalBuilderType,
        INamedTypeSymbol? uiSubscriptionScopeType,
        INamedTypeSymbol? disposableType)
    {
        /// <summary>Gets the <c>IEventBus</c> interface symbol.</summary>
        public INamedTypeSymbol? EventBusType { get; } = eventBusType;

        /// <summary>Gets the <c>IEvent</c> interface symbol.</summary>
        public INamedTypeSymbol? EventType { get; } = eventType;

        /// <summary>Gets the open generic <c>IReadonlyBindableProperty&lt;T&gt;</c> interface symbol.</summary>
        public INamedTypeSymbol? ReadonlyBindablePropertyType { get; } = readonlyBindablePropertyType;

        /// <summary>Gets the <c>IPauseStackManager</c> interface symbol.</summary>
        public INamedTypeSymbol? PauseManagerType { get; } = pauseManagerType;

        /// <summary>Gets the open generic <c>IReadonlyStore&lt;TState&gt;</c> interface symbol.</summary>
        public INamedTypeSymbol? ReadonlyStoreType { get; } = readonlyStoreType;

        /// <summary>Gets the <c>GFramework.Godot.Pause.GodotPauseHandler</c> class symbol.</summary>
        public INamedTypeSymbol? GodotPauseHandlerType { get; } = godotPauseHandlerType;

        /// <summary>Gets the <c>GFramework.Godot.Extensions.Signal.SignalBuilder</c> class symbol.</summary>
        public INamedTypeSymbol? SignalBuilderType { get; } = signalBuilderType;

        /// <summary>Gets the <c>GFramework.Godot.UI.UiSubscriptionScope</c> class symbol.</summary>
        public INamedTypeSymbol? UiSubscriptionScopeType { get; } = uiSubscriptionScopeType;

        /// <summary>Gets the <c>System.IDisposable</c> interface symbol.</summary>
        public INamedTypeSymbol? DisposableType { get; } = disposableType;

        /// <summary>Gets a value indicating whether at least one tracked GFramework lifecycle type exists.</summary>
        public bool HasAny =>
            EventBusType is not null
            || EventType is not null
            || ReadonlyBindablePropertyType is not null
            || PauseManagerType is not null
            || ReadonlyStoreType is not null
            || GodotPauseHandlerType is not null
            || SignalBuilderType is not null
            || UiSubscriptionScopeType is not null;

        /// <summary>Resolves tracked lifecycle symbols once per compilation.</summary>
        /// <param name="compilation">The active compilation.</param>
        /// <returns>A resolved symbol bundle.</returns>
        public static KnownLifecycleSymbols Create(Compilation compilation) => new(
            compilation.GetTypeByMetadataName("GFramework.Core.Abstractions.Events.IEventBus"),
            compilation.GetTypeByMetadataName("GFramework.Core.Abstractions.Events.IEvent"),
            compilation.GetTypeByMetadataName("GFramework.Core.Abstractions.Property.IReadonlyBindableProperty`1"),
            compilation.GetTypeByMetadataName("GFramework.Core.Abstractions.Pause.IPauseStackManager"),
            compilation.GetTypeByMetadataName("GFramework.Core.Abstractions.StateManagement.IReadonlyStore`1"),
            compilation.GetTypeByMetadataName("GFramework.Godot.Pause.GodotPauseHandler"),
            compilation.GetTypeByMetadataName("GFramework.Godot.Extensions.Signal.SignalBuilder"),
            compilation.GetTypeByMetadataName("GFramework.Godot.UI.UiSubscriptionScope"),
            compilation.GetTypeByMetadataName("System.IDisposable"));
    }
}
