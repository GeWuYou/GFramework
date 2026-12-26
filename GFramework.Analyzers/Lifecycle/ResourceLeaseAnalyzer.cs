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
///     Detects uncaptured or inline-dereferenced resource leases returned by <c>IResourceManager.Acquire</c>,
///     <c>IResourceManager.AcquireAsync</c>, and <c>IResourceHandle&lt;T&gt;.Retain</c> (<c>GF_Life_001</c>).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ResourceLeaseAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } =
        [AnalyzerDiagnostics.UncapturedResourceLease];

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
        var resourceManagerType = startContext.Compilation.GetTypeByMetadataName(
            "GFramework.Core.Abstractions.Resource.IResourceManager");
        var resourceHandleType = startContext.Compilation.GetTypeByMetadataName(
            "GFramework.Core.Abstractions.Resource.IResourceHandle`1");

        if (resourceManagerType is null && resourceHandleType is null)
        {
            return;
        }

        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();

        startContext.RegisterOperationAction(
            ctx => AnalyzeExpressionStatement(ctx, resourceManagerType, resourceHandleType, generatedTreeCache),
            OperationKind.ExpressionStatement);

        startContext.RegisterOperationAction(
            ctx => AnalyzePropertyReference(ctx, resourceManagerType, resourceHandleType, generatedTreeCache),
            OperationKind.PropertyReference);
    }

    private static void AnalyzeExpressionStatement(
        OperationAnalysisContext context,
        INamedTypeSymbol? resourceManagerType,
        INamedTypeSymbol? resourceHandleType,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (context.Operation is not IExpressionStatementOperation expressionStatement)
        {
            return;
        }

        var targetOperation = expressionStatement.Operation;
        if (targetOperation is ISimpleAssignmentOperation { Target: IDiscardOperation } discardAssignment)
        {
            targetOperation = discardAssignment.Value;
        }

        var invocation = SymbolAnalysisHelper.UnwrapToInvocation(targetOperation);
        if (invocation is null || !IsLeaseAcquisitionMethod(invocation.TargetMethod, resourceManagerType, resourceHandleType))
        {
            return;
        }

        if (GeneratedCodeHelper.IsGeneratedCode(
                expressionStatement.Syntax.SyntaxTree,
                context.Options.AnalyzerConfigOptionsProvider,
                generatedTreeCache,
                context.CancellationToken))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.UncapturedResourceLease,
            expressionStatement.Syntax.GetLocation(),
            FormatMethodName(invocation.TargetMethod)));
    }

    private static void AnalyzePropertyReference(
        OperationAnalysisContext context,
        INamedTypeSymbol? resourceManagerType,
        INamedTypeSymbol? resourceHandleType,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (context.Operation is not IPropertyReferenceOperation propertyRef || propertyRef.IsImplicit)
        {
            return;
        }

        if (!SymbolAnalysisHelper.ImplementsInterfaceProperty(propertyRef.Property, resourceHandleType, "Resource"))
        {
            return;
        }

        var producer = SymbolAnalysisHelper.UnwrapToInvocation(propertyRef.Instance);
        if (producer is null || !IsLeaseAcquisitionMethod(producer.TargetMethod, resourceManagerType, resourceHandleType))
        {
            return;
        }

        if (GeneratedCodeHelper.IsGeneratedCode(
                propertyRef.Syntax.SyntaxTree,
                context.Options.AnalyzerConfigOptionsProvider,
                generatedTreeCache,
                context.CancellationToken))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.UncapturedResourceLease,
            propertyRef.Syntax.GetLocation(),
            FormatMethodName(producer.TargetMethod)));
    }

    private static bool IsLeaseAcquisitionMethod(
        IMethodSymbol method,
        INamedTypeSymbol? resourceManagerType,
        INamedTypeSymbol? resourceHandleType)
    {
        return SymbolAnalysisHelper.ImplementsInterfaceMethod(method, resourceManagerType, "Acquire")
               || SymbolAnalysisHelper.ImplementsInterfaceMethod(method, resourceManagerType, "AcquireAsync")
               || SymbolAnalysisHelper.ImplementsInterfaceMethod(method, resourceHandleType, "Retain");
    }

    private static string FormatMethodName(IMethodSymbol method)
    {
        return method.ContainingType is null
            ? method.Name
            : string.Concat(method.ContainingType.Name, ".", method.Name);
    }
}
