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
    private static readonly ImmutableHashSet<string> AlwaysAllocatingEnumerableMethods = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "Aggregate",
        "AggregateBy",
        "All",
        "Append",
        "Average",
        "Cast",
        "Chunk",
        "Concat",
        "CountBy",
        "DefaultIfEmpty",
        "Distinct",
        "DistinctBy",
        "Except",
        "ExceptBy",
        "GroupBy",
        "GroupJoin",
        "Index",
        "Intersect",
        "IntersectBy",
        "Join",
        "LeftJoin",
        "Max",
        "MaxBy",
        "Min",
        "MinBy",
        "OfType",
        "Order",
        "OrderBy",
        "OrderByDescending",
        "OrderDescending",
        "Prepend",
        "Range",
        "Repeat",
        "Reverse",
        "RightJoin",
        "Select",
        "SelectMany",
        "SequenceEqual",
        "Shuffle",
        "Skip",
        "SkipLast",
        "SkipWhile",
        "Sum",
        "Take",
        "TakeLast",
        "TakeWhile",
        "ThenBy",
        "ThenByDescending",
        "ToArray",
        "ToDictionary",
        "ToHashSet",
        "ToList",
        "ToLookup",
        "Union",
        "UnionBy",
        "Where",
        "Zip");

    private static readonly ImmutableHashSet<string> PredicateAllocatingEnumerableMethods = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "Any",
        "Count",
        "First",
        "FirstOrDefault",
        "Last",
        "LastOrDefault",
        "LongCount",
        "Single",
        "SingleOrDefault");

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
        var spanSymbol = compilation.GetTypeByMetadataName("System.Span`1");
        var readOnlySpanSymbol = compilation.GetTypeByMetadataName("System.ReadOnlySpan`1");
        var genericEnumerableSymbol = compilation.GetTypeByMetadataName("System.Collections.Generic.IEnumerable`1");
        var readOnlyCollectionSymbol = compilation.GetTypeByMetadataName("System.Collections.Generic.IReadOnlyCollection`1");
        var readOnlyListSymbol = compilation.GetTypeByMetadataName("System.Collections.Generic.IReadOnlyList`1");

        startContext.RegisterOperationBlockStartAction(blockContext =>
        {
            if (blockContext.OwningSymbol is not IMethodSymbol method
                || !OverridesGodotProcessCallback(method, nodeSymbol))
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
            blockContext.RegisterOperationAction(
                ctx => AnalyzeCollectionExpression(
                    ctx,
                    methodName,
                    spanSymbol,
                    readOnlySpanSymbol,
                    genericEnumerableSymbol,
                    readOnlyCollectionSymbol,
                    readOnlyListSymbol),
                OperationKind.CollectionExpression);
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
        if (context.Operation is not IObjectCreationOperation creation
            || creation.IsImplicit
            || IsInsideNestedFunction(creation))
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
        if (context.Operation is not IArrayCreationOperation arrayCreation
            || IsInsideNestedFunction(arrayCreation))
        {
            return;
        }

        if (arrayCreation.IsImplicit)
        {
            if (arrayCreation.Initializer is null
                || arrayCreation.Initializer.IsImplicit
                || arrayCreation.Initializer.ElementValues.Length == 0)
            {
                return;
            }
        }

        var typeName = arrayCreation.Type?.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat) ?? "array";
        ReportIfNotGenerated(context, arrayCreation.Syntax, typeName, methodName);
    }

    private static void AnalyzeCollectionExpression(
        OperationAnalysisContext context,
        string methodName,
        INamedTypeSymbol? spanSymbol,
        INamedTypeSymbol? readOnlySpanSymbol,
        INamedTypeSymbol? genericEnumerableSymbol,
        INamedTypeSymbol? readOnlyCollectionSymbol,
        INamedTypeSymbol? readOnlyListSymbol)
    {
        if (context.Operation is not ICollectionExpressionOperation collectionExpr
            || collectionExpr.IsImplicit
            || IsInsideNestedFunction(collectionExpr))
        {
            return;
        }

        var targetType = collectionExpr.Type;
        if (targetType is null)
        {
            return;
        }

        if (targetType is INamedTypeSymbol namedTarget)
        {
            var original = namedTarget.OriginalDefinition;
            if (SymbolEqualityComparer.Default.Equals(original, spanSymbol)
                || SymbolEqualityComparer.Default.Equals(original, readOnlySpanSymbol))
            {
                return;
            }

            if (collectionExpr.Elements.Length == 0
                && (SymbolEqualityComparer.Default.Equals(original, genericEnumerableSymbol)
                    || SymbolEqualityComparer.Default.Equals(original, readOnlyCollectionSymbol)
                    || SymbolEqualityComparer.Default.Equals(original, readOnlyListSymbol)))
            {
                return;
            }
        }
        else if (collectionExpr.Elements.Length == 0 && targetType is IArrayTypeSymbol)
        {
            return;
        }

        var typeName = targetType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        ReportIfNotGenerated(context, collectionExpr.Syntax, typeName, methodName);
    }

    private static void AnalyzeLinqInvocation(
        OperationAnalysisContext context,
        string methodName,
        INamedTypeSymbol enumerableSymbol)
    {
        if (context.Operation is not IInvocationOperation invocation
            || IsInsideNestedFunction(invocation))
        {
            return;
        }

        var target = invocation.TargetMethod;
        if (!SymbolEqualityComparer.Default.Equals(target.ContainingType, enumerableSymbol))
        {
            return;
        }

        if (!IsAllocatingEnumerableMethod(target))
        {
            return;
        }

        ReportIfNotGenerated(context, invocation.Syntax, "Enumerable." + target.Name, methodName);
    }

    private static bool IsAllocatingEnumerableMethod(IMethodSymbol target)
    {
        if (AlwaysAllocatingEnumerableMethods.Contains(target.Name))
        {
            return true;
        }

        return PredicateAllocatingEnumerableMethods.Contains(target.Name) && target.Parameters.Length > 1;
    }

    private static bool OverridesGodotProcessCallback(IMethodSymbol method, INamedTypeSymbol nodeSymbol)
    {
        if (!method.IsOverride)
        {
            return false;
        }

        for (var current = method.OverriddenMethod; current is not null; current = current.OverriddenMethod)
        {
            if (SymbolEqualityComparer.Default.Equals(current.ContainingType, nodeSymbol)
                && current.Parameters.Length == 1
                && current.Parameters[0].Type.SpecialType == SpecialType.System_Double
                && (string.Equals(current.Name, "_Process", StringComparison.Ordinal)
                    || string.Equals(current.Name, "_PhysicsProcess", StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsInsideNestedFunction(IOperation operation)
    {
        for (var current = operation.Parent; current is not null; current = current.Parent)
        {
            if (current is IAnonymousFunctionOperation or ILocalFunctionOperation)
            {
                return true;
            }
        }

        return false;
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
}
