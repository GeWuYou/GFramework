// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Immutable;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Godot;

/// <summary>
///     Opt-in analyzer (<c>GF_Godot_004</c>, disabled by default) flagging obvious collection, array, and LINQ
///     heap allocations directly inside <c>Godot.Node._Process</c> and <c>_PhysicsProcess</c> overrides.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GodotProcessAllocationAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } = [AnalyzerDiagnostics.ProcessHotPathAllocation];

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
        var nodeSymbol = compilation.GetTypeByMetadataName("Godot.Node");
        if (nodeSymbol is null)
        {
            return;
        }

        var listSymbol = compilation.GetTypeByMetadataName("System.Collections.Generic.List`1");
        var dictSymbol = compilation.GetTypeByMetadataName("System.Collections.Generic.Dictionary`2");
        var setSymbol = compilation.GetTypeByMetadataName("System.Collections.Generic.HashSet`1");
        var enumerableSymbol = compilation.GetTypeByMetadataName("System.Linq.Enumerable");

        startContext.RegisterOperationBlockStartAction(blockContext =>
        {
            if (blockContext.OwningSymbol is not IMethodSymbol method
                || !method.IsOverride
                || (!string.Equals(method.Name, "_Process", StringComparison.Ordinal)
                    && !string.Equals(method.Name, "_PhysicsProcess", StringComparison.Ordinal))
                || !DerivesFrom(method.ContainingType, nodeSymbol))
            {
                return;
            }

            var methodName = method.Name;
            blockContext.RegisterOperationAction(
                ctx => AnalyzeObjectCreation(ctx, methodName, listSymbol, dictSymbol, setSymbol),
                OperationKind.ObjectCreation);
            blockContext.RegisterOperationAction(
                ctx => AnalyzeArrayCreation(ctx, methodName),
                OperationKind.ArrayCreation);
            if (enumerableSymbol is not null)
            {
                blockContext.RegisterOperationAction(
                    ctx => AnalyzeLinqInvocation(ctx, methodName, enumerableSymbol),
                    OperationKind.Invocation);
            }
        });
    }

    private static void AnalyzeObjectCreation(
        OperationAnalysisContext context,
        string methodName,
        INamedTypeSymbol? listSymbol,
        INamedTypeSymbol? dictSymbol,
        INamedTypeSymbol? setSymbol)
    {
        if (context.Operation is not IObjectCreationOperation creation || creation.IsImplicit)
        {
            return;
        }

        if (creation.Type is not INamedTypeSymbol createdType)
        {
            return;
        }

        var original = createdType.OriginalDefinition;
        if (!SymbolEqualityComparer.Default.Equals(original, listSymbol)
            && !SymbolEqualityComparer.Default.Equals(original, dictSymbol)
            && !SymbolEqualityComparer.Default.Equals(original, setSymbol))
        {
            return;
        }

        ReportIfNotGenerated(context, creation.Syntax, createdType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat), methodName);
    }

    private static void AnalyzeArrayCreation(OperationAnalysisContext context, string methodName)
    {
        if (context.Operation is not IArrayCreationOperation arrayCreation || arrayCreation.IsImplicit)
        {
            return;
        }

        var typeName = arrayCreation.Type?.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat) ?? "array";
        ReportIfNotGenerated(context, arrayCreation.Syntax, typeName, methodName);
    }

    private static void AnalyzeLinqInvocation(
        OperationAnalysisContext context,
        string methodName,
        INamedTypeSymbol enumerableSymbol)
    {
        if (context.Operation is not IInvocationOperation invocation || invocation.IsImplicit)
        {
            return;
        }

        if (!SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, enumerableSymbol))
        {
            return;
        }

        ReportIfNotGenerated(context, invocation.Syntax, "Enumerable." + invocation.TargetMethod.Name, methodName);
    }

    private static void ReportIfNotGenerated(OperationAnalysisContext context, SyntaxNode syntax, string allocationName, string methodName)
    {
        var tree = syntax.SyntaxTree;
        var options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(tree);
        if (GeneratedCodeHelper.IsGeneratedCode(tree, options, context.CancellationToken))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.ProcessHotPathAllocation,
            syntax.GetLocation(),
            allocationName,
            methodName));
    }

    private static bool DerivesFrom(INamedTypeSymbol? type, INamedTypeSymbol baseType)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, baseType))
            {
                return true;
            }
        }

        return false;
    }
}
