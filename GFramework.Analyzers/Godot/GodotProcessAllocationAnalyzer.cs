// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using GFramework.Analyzers.Configuration;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Godot;

/// <summary>
///     Opt-in analyzer (<c>GF_Godot_004</c>, disabled by default) flagging obvious collection,
///     <c>Godot.Collections.*</c>, <c>StringBuilder</c>, <c>StringName</c>, <c>NodePath</c>, array, LINQ heap
///     allocations, and synchronous <c>GD.Load</c> / <c>ResourceLoader.Load</c> invocations directly inside
///     <c>Godot.Node._Process</c>, <c>_PhysicsProcess</c>, <c>_Input</c>, <c>_UnhandledInput</c>,
///     <c>_UnhandledKeyInput</c>, <c>_ShortcutInput</c>, <c>Godot.Control._GuiInput</c>, and
///     <c>Godot.CanvasItem._Draw</c> overrides.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GodotProcessAllocationAnalyzer : DiagnosticAnalyzer
{
    private const string GodotCollectionsNamespace = "Godot.Collections";
    private const string GdLoadAllocationName =
        "GD.Load (use GodotAssetCache or GodotThreadedResourceLoader)";
    private const string ResourceLoaderLoadAllocationName =
        "ResourceLoader.Load (use GodotAssetCache or GodotThreadedResourceLoader)";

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
    } = [AnalyzerDiagnostics.ProcessHotPathAllocation, AnalyzerDiagnostics.InvalidConfigurationOption];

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
        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();
        var checkInputMethodsCache = new ConcurrentDictionary<SyntaxTree, bool>();

        startContext.RegisterSyntaxTreeAction(
            ctx => ValidateSyntaxTreeOptions(ctx, generatedTreeCache, checkInputMethodsCache));

        var symbols = HotPathSymbols.Create(startContext.Compilation);
        if (symbols.NodeSymbol is null && symbols.CanvasItemSymbol is null && symbols.ControlSymbol is null)
        {
            return;
        }

        startContext.RegisterOperationBlockStartAction(blockContext =>
        {
            if (blockContext.OwningSymbol is not IMethodSymbol method)
            {
                return;
            }

            var callbackKind = ClassifyGodotHotPathCallback(method, symbols);
            if (callbackKind == HotPathCallbackKind.None)
            {
                return;
            }

            if (callbackKind == HotPathCallbackKind.Input
                && blockContext.OperationBlocks.Length > 0
                && !ShouldCheckInputMethods(
                    blockContext.OperationBlocks[0].Syntax.SyntaxTree,
                    blockContext.Options.AnalyzerConfigOptionsProvider,
                    checkInputMethodsCache))
            {
                return;
            }

            var methodName = method.Name;
            blockContext.RegisterOperationAction(
                ctx => AnalyzeObjectCreation(ctx, methodName, symbols, generatedTreeCache),
                OperationKind.ObjectCreation);
            blockContext.RegisterOperationAction(
                ctx => AnalyzeArrayCreation(ctx, methodName, generatedTreeCache),
                OperationKind.ArrayCreation);
            blockContext.RegisterOperationAction(
                ctx => AnalyzeCollectionExpression(ctx, methodName, symbols, generatedTreeCache),
                OperationKind.CollectionExpression);
            if (symbols.EnumerableSymbol is not null
                || symbols.GdSymbol is not null
                || symbols.ResourceLoaderSymbol is not null)
            {
                blockContext.RegisterOperationAction(
                    ctx => AnalyzeInvocation(ctx, methodName, symbols, generatedTreeCache),
                    OperationKind.Invocation);
            }
        });
    }

    private static void ValidateSyntaxTreeOptions(
        SyntaxTreeAnalysisContext context,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache,
        ConcurrentDictionary<SyntaxTree, bool> checkInputMethodsCache)
    {
        var tree = context.Tree;
        var optionsProvider = context.Options.AnalyzerConfigOptionsProvider;
        if (GeneratedCodeHelper.IsGeneratedCode(tree, optionsProvider, generatedTreeCache, context.CancellationToken))
        {
            return;
        }

        var options = optionsProvider.GetOptions(tree);
        var resolved = AnalyzerOptionsReader.ReadBoolean(
            options,
            AnalyzerOptionKeys.HotPathCheckInputMethods,
            defaultValue: true,
            tree,
            context.ReportDiagnostic);
        checkInputMethodsCache.TryAdd(tree, resolved);
    }

    private static bool ShouldCheckInputMethods(
        SyntaxTree tree,
        AnalyzerConfigOptionsProvider optionsProvider,
        ConcurrentDictionary<SyntaxTree, bool> checkInputMethodsCache)
    {
        if (checkInputMethodsCache.TryGetValue(tree, out var cached))
        {
            return cached;
        }

        var options = optionsProvider.GetOptions(tree);
        var resolved = AnalyzerOptionsReader.ReadBoolean(
            options,
            AnalyzerOptionKeys.HotPathCheckInputMethods,
            defaultValue: true,
            tree,
            reportDiagnostic: null);
        checkInputMethodsCache.TryAdd(tree, resolved);
        return resolved;
    }

    private static void AnalyzeObjectCreation(
        OperationAnalysisContext context,
        string methodName,
        HotPathSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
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

        if (!IsTrackedHeapAllocationType(createdType, symbols))
        {
            return;
        }

        ReportIfNotGenerated(
            context,
            creation.Syntax,
            createdType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
            methodName,
            generatedTreeCache);
    }

    private static bool IsTrackedHeapAllocationType(INamedTypeSymbol createdType, HotPathSymbols symbols)
    {
        var original = createdType.OriginalDefinition;
        if (SymbolEqualityComparer.Default.Equals(original, symbols.ListSymbol)
            || SymbolEqualityComparer.Default.Equals(original, symbols.DictionarySymbol)
            || SymbolEqualityComparer.Default.Equals(original, symbols.HashSetSymbol)
            || SymbolEqualityComparer.Default.Equals(original, symbols.StringBuilderSymbol)
            || SymbolEqualityComparer.Default.Equals(original, symbols.StringNameSymbol)
            || SymbolEqualityComparer.Default.Equals(original, symbols.NodePathSymbol))
        {
            return true;
        }

        return createdType.IsReferenceType
               && string.Equals(
                   SymbolAnalysisHelper.GetFullNamespace(createdType.ContainingNamespace),
                   GodotCollectionsNamespace,
                   StringComparison.Ordinal);
    }

    private static void AnalyzeArrayCreation(
        OperationAnalysisContext context,
        string methodName,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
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
        ReportIfNotGenerated(context, arrayCreation.Syntax, typeName, methodName, generatedTreeCache);
    }

    private static void AnalyzeCollectionExpression(
        OperationAnalysisContext context,
        string methodName,
        HotPathSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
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
            if (SymbolEqualityComparer.Default.Equals(original, symbols.SpanSymbol)
                || SymbolEqualityComparer.Default.Equals(original, symbols.ReadOnlySpanSymbol))
            {
                return;
            }

            if (collectionExpr.Elements.Length == 0
                && (SymbolEqualityComparer.Default.Equals(original, symbols.GenericEnumerableSymbol)
                    || SymbolEqualityComparer.Default.Equals(original, symbols.ReadOnlyCollectionSymbol)
                    || SymbolEqualityComparer.Default.Equals(original, symbols.ReadOnlyListSymbol)))
            {
                return;
            }
        }
        else if (collectionExpr.Elements.Length == 0 && targetType is IArrayTypeSymbol)
        {
            return;
        }

        var typeName = targetType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        ReportIfNotGenerated(context, collectionExpr.Syntax, typeName, methodName, generatedTreeCache);
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        string methodName,
        HotPathSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (context.Operation is not IInvocationOperation invocation
            || IsInsideNestedFunction(invocation))
        {
            return;
        }

        if (TryGetHotPathInvocationName(invocation, symbols, out var allocationName))
        {
            ReportIfNotGenerated(context, invocation.Syntax, allocationName, methodName, generatedTreeCache);
        }
    }

    private static bool TryGetHotPathInvocationName(
        IInvocationOperation invocation,
        HotPathSymbols symbols,
        out string allocationName)
    {
        var target = invocation.TargetMethod;
        var containingType = target.OriginalDefinition.ContainingType;

        if (symbols.EnumerableSymbol is not null
            && SymbolEqualityComparer.Default.Equals(containingType, symbols.EnumerableSymbol)
            && IsAllocatingEnumerableMethod(target))
        {
            allocationName = "Enumerable." + target.Name;
            return true;
        }

        if (!invocation.IsImplicit && string.Equals(target.Name, "Load", StringComparison.Ordinal))
        {
            if (symbols.GdSymbol is not null
                && SymbolEqualityComparer.Default.Equals(containingType, symbols.GdSymbol))
            {
                allocationName = GdLoadAllocationName;
                return true;
            }

            if (symbols.ResourceLoaderSymbol is not null
                && SymbolEqualityComparer.Default.Equals(containingType, symbols.ResourceLoaderSymbol))
            {
                allocationName = ResourceLoaderLoadAllocationName;
                return true;
            }
        }

        allocationName = string.Empty;
        return false;
    }

    private static bool IsAllocatingEnumerableMethod(IMethodSymbol target)
    {
        if (AlwaysAllocatingEnumerableMethods.Contains(target.Name))
        {
            return true;
        }

        return PredicateAllocatingEnumerableMethods.Contains(target.Name) && target.Parameters.Length > 1;
    }

    private static HotPathCallbackKind ClassifyGodotHotPathCallback(IMethodSymbol method, HotPathSymbols symbols)
    {
        if (!method.IsOverride)
        {
            return HotPathCallbackKind.None;
        }

        for (var current = method.OverriddenMethod; current is not null; current = current.OverriddenMethod)
        {
            if (IsGodotProcessOverride(current, symbols)
                || IsGodotDrawOverride(current, symbols))
            {
                return HotPathCallbackKind.ProcessOrDraw;
            }

            if (IsGodotInputOverride(current, symbols))
            {
                return HotPathCallbackKind.Input;
            }
        }

        return HotPathCallbackKind.None;
    }

    private enum HotPathCallbackKind
    {
        None = 0,
        ProcessOrDraw = 1,
        Input = 2,
    }

    private static bool IsGodotProcessOverride(IMethodSymbol overriddenMethod, HotPathSymbols symbols)
    {
        return symbols.NodeSymbol is not null
               && SymbolEqualityComparer.Default.Equals(overriddenMethod.ContainingType, symbols.NodeSymbol)
               && overriddenMethod.Parameters.Length == 1
               && overriddenMethod.Parameters[0].Type.SpecialType == SpecialType.System_Double
               && (string.Equals(overriddenMethod.Name, "_Process", StringComparison.Ordinal)
                   || string.Equals(overriddenMethod.Name, "_PhysicsProcess", StringComparison.Ordinal));
    }

    private static bool IsGodotInputOverride(IMethodSymbol overriddenMethod, HotPathSymbols symbols)
    {
        if (symbols.InputEventSymbol is null
            || overriddenMethod.Parameters.Length != 1
            || !SymbolEqualityComparer.Default.Equals(overriddenMethod.Parameters[0].Type, symbols.InputEventSymbol))
        {
            return false;
        }

        if (symbols.NodeSymbol is not null
            && SymbolEqualityComparer.Default.Equals(overriddenMethod.ContainingType, symbols.NodeSymbol))
        {
            return string.Equals(overriddenMethod.Name, "_Input", StringComparison.Ordinal)
                   || string.Equals(overriddenMethod.Name, "_UnhandledInput", StringComparison.Ordinal)
                   || string.Equals(overriddenMethod.Name, "_UnhandledKeyInput", StringComparison.Ordinal)
                   || string.Equals(overriddenMethod.Name, "_ShortcutInput", StringComparison.Ordinal);
        }

        return symbols.ControlSymbol is not null
               && SymbolEqualityComparer.Default.Equals(overriddenMethod.ContainingType, symbols.ControlSymbol)
               && string.Equals(overriddenMethod.Name, "_GuiInput", StringComparison.Ordinal);
    }

    private static bool IsGodotDrawOverride(IMethodSymbol overriddenMethod, HotPathSymbols symbols)
    {
        if (!string.Equals(overriddenMethod.Name, "_Draw", StringComparison.Ordinal)
            || overriddenMethod.Parameters.Length != 0)
        {
            return false;
        }

        return (symbols.CanvasItemSymbol is not null
                && SymbolEqualityComparer.Default.Equals(overriddenMethod.ContainingType, symbols.CanvasItemSymbol))
               || (symbols.NodeSymbol is not null
                   && SymbolEqualityComparer.Default.Equals(overriddenMethod.ContainingType, symbols.NodeSymbol));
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

    private static void ReportIfNotGenerated(
        OperationAnalysisContext context,
        SyntaxNode syntax,
        string allocationName,
        string methodName,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        var tree = syntax.SyntaxTree;
        if (GeneratedCodeHelper.IsGeneratedCode(
                tree,
                context.Options.AnalyzerConfigOptionsProvider,
                generatedTreeCache,
                context.CancellationToken))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.ProcessHotPathAllocation,
            syntax.GetLocation(),
            allocationName,
            methodName));
    }

    private sealed class HotPathSymbols
    {
        private HotPathSymbols(Compilation compilation)
        {
            NodeSymbol = compilation.GetTypeByMetadataName("Godot.Node");
            CanvasItemSymbol = compilation.GetTypeByMetadataName("Godot.CanvasItem");
            ControlSymbol = compilation.GetTypeByMetadataName("Godot.Control");
            InputEventSymbol = compilation.GetTypeByMetadataName("Godot.InputEvent");
            StringNameSymbol = compilation.GetTypeByMetadataName("Godot.StringName");
            NodePathSymbol = compilation.GetTypeByMetadataName("Godot.NodePath");
            GdSymbol = compilation.GetTypeByMetadataName("Godot.GD");
            ResourceLoaderSymbol = compilation.GetTypeByMetadataName("Godot.ResourceLoader");
            ListSymbol = compilation.GetTypeByMetadataName("System.Collections.Generic.List`1");
            DictionarySymbol = compilation.GetTypeByMetadataName("System.Collections.Generic.Dictionary`2");
            HashSetSymbol = compilation.GetTypeByMetadataName("System.Collections.Generic.HashSet`1");
            StringBuilderSymbol = compilation.GetTypeByMetadataName("System.Text.StringBuilder");
            EnumerableSymbol = compilation.GetTypeByMetadataName("System.Linq.Enumerable");
            SpanSymbol = compilation.GetTypeByMetadataName("System.Span`1");
            ReadOnlySpanSymbol = compilation.GetTypeByMetadataName("System.ReadOnlySpan`1");
            GenericEnumerableSymbol = compilation.GetTypeByMetadataName("System.Collections.Generic.IEnumerable`1");
            ReadOnlyCollectionSymbol = compilation.GetTypeByMetadataName("System.Collections.Generic.IReadOnlyCollection`1");
            ReadOnlyListSymbol = compilation.GetTypeByMetadataName("System.Collections.Generic.IReadOnlyList`1");
        }

        /// <summary>Gets <c>Godot.Node</c>.</summary>
        public INamedTypeSymbol? NodeSymbol
        {
            get;
        }

        /// <summary>Gets <c>Godot.CanvasItem</c>.</summary>
        public INamedTypeSymbol? CanvasItemSymbol
        {
            get;
        }

        /// <summary>Gets <c>Godot.Control</c>.</summary>
        public INamedTypeSymbol? ControlSymbol
        {
            get;
        }

        /// <summary>Gets <c>Godot.InputEvent</c>.</summary>
        public INamedTypeSymbol? InputEventSymbol
        {
            get;
        }

        /// <summary>Gets <c>Godot.StringName</c>.</summary>
        public INamedTypeSymbol? StringNameSymbol
        {
            get;
        }

        /// <summary>Gets <c>Godot.NodePath</c>.</summary>
        public INamedTypeSymbol? NodePathSymbol
        {
            get;
        }

        /// <summary>Gets <c>Godot.GD</c>.</summary>
        public INamedTypeSymbol? GdSymbol
        {
            get;
        }

        /// <summary>Gets <c>Godot.ResourceLoader</c>.</summary>
        public INamedTypeSymbol? ResourceLoaderSymbol
        {
            get;
        }

        /// <summary>Gets <c>System.Collections.Generic.List&lt;T&gt;</c>.</summary>
        public INamedTypeSymbol? ListSymbol
        {
            get;
        }

        /// <summary>Gets <c>System.Collections.Generic.Dictionary&lt;TKey, TValue&gt;</c>.</summary>
        public INamedTypeSymbol? DictionarySymbol
        {
            get;
        }

        /// <summary>Gets <c>System.Collections.Generic.HashSet&lt;T&gt;</c>.</summary>
        public INamedTypeSymbol? HashSetSymbol
        {
            get;
        }

        /// <summary>Gets <c>System.Text.StringBuilder</c>.</summary>
        public INamedTypeSymbol? StringBuilderSymbol
        {
            get;
        }

        /// <summary>Gets <c>System.Linq.Enumerable</c>.</summary>
        public INamedTypeSymbol? EnumerableSymbol
        {
            get;
        }

        /// <summary>Gets <c>System.Span&lt;T&gt;</c>.</summary>
        public INamedTypeSymbol? SpanSymbol
        {
            get;
        }

        /// <summary>Gets <c>System.ReadOnlySpan&lt;T&gt;</c>.</summary>
        public INamedTypeSymbol? ReadOnlySpanSymbol
        {
            get;
        }

        /// <summary>Gets <c>System.Collections.Generic.IEnumerable&lt;T&gt;</c>.</summary>
        public INamedTypeSymbol? GenericEnumerableSymbol
        {
            get;
        }

        /// <summary>Gets <c>System.Collections.Generic.IReadOnlyCollection&lt;T&gt;</c>.</summary>
        public INamedTypeSymbol? ReadOnlyCollectionSymbol
        {
            get;
        }

        /// <summary>Gets <c>System.Collections.Generic.IReadOnlyList&lt;T&gt;</c>.</summary>
        public INamedTypeSymbol? ReadOnlyListSymbol
        {
            get;
        }

        /// <summary>Resolves hot-path allocation symbols once per compilation.</summary>
        /// <param name="compilation">The active compilation.</param>
        /// <returns>The resolved symbol bundle.</returns>
        public static HotPathSymbols Create(Compilation compilation) => new(compilation);
    }
}
