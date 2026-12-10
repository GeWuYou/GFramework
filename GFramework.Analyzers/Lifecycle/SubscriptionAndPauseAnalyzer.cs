// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Immutable;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Lifecycle;

/// <summary>
///     Detects silently discarded handles returned by <c>IEventBus.Subscribe</c>,
///     <c>IEventBus.SubscribeWithContext</c>, <c>IPauseStackManager.PauseScope</c>, and
///     <c>IPauseStackManager.Push</c> (<c>GF_Life_002</c>).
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
        var eventBusType = startContext.Compilation.GetTypeByMetadataName(
            "GFramework.Core.Abstractions.Events.IEventBus");
        var pauseManagerType = startContext.Compilation.GetTypeByMetadataName(
            "GFramework.Core.Abstractions.Pause.IPauseStackManager");

        if (eventBusType is null && pauseManagerType is null)
        {
            return;
        }

        startContext.RegisterOperationAction(
            ctx => AnalyzeExpressionStatement(ctx, eventBusType, pauseManagerType),
            OperationKind.ExpressionStatement);
    }

    private static void AnalyzeExpressionStatement(
        OperationAnalysisContext context,
        INamedTypeSymbol? eventBusType,
        INamedTypeSymbol? pauseManagerType)
    {
        if (context.Operation is not IExpressionStatementOperation expressionStatement)
        {
            return;
        }

        // Explicit discard assignments (`_ = bus.Subscribe(...)` or `_ = bus?.Subscribe(...)`) are
        // ISimpleAssignmentOperation and intentionally allowed.
        var inner = expressionStatement.Operation;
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

            break;
        }

        if (inner is not IInvocationOperation invocation)
        {
            return;
        }

        var method = invocation.TargetMethod;
        var matches = SymbolAnalysisHelper.ImplementsInterfaceMethod(method, eventBusType, "Subscribe")
                      || SymbolAnalysisHelper.ImplementsInterfaceMethod(method, eventBusType, "SubscribeWithContext")
                      || SymbolAnalysisHelper.ImplementsInterfaceMethod(method, pauseManagerType, "PauseScope")
                      || SymbolAnalysisHelper.ImplementsInterfaceMethod(method, pauseManagerType, "Push");

        if (!matches)
        {
            return;
        }

        var formattedName = method.ContainingType is null
            ? method.Name
            : string.Concat(method.ContainingType.Name, ".", method.Name);

        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.DiscardedLifecycleHandle,
            expressionStatement.Syntax.GetLocation(),
            formattedName));
    }
}
