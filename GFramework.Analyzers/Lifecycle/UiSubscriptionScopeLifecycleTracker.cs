// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Threading;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Lifecycle;

/// <summary>
///     Tracks <c>GFramework.Godot.UI.UiSubscriptionScope</c> instantiations so discarded, unbound, or undisposed
///     scopes are reported under <c>GF_Life_002</c> without flagging properly attached, lifecycle-bound, disposed,
///     or ownership-transferred instances.
/// </summary>
internal static class UiSubscriptionScopeLifecycleTracker
{
    private const string ScopeDisplayName = "UiSubscriptionScope (call Attach, BindToTreeLifecycle, or Dispose)";

    /// <summary>
    ///     Determines whether an expression statement creates and discards a <c>UiSubscriptionScope</c> without
    ///     calling <c>Attach</c>, <c>BindToTreeLifecycle</c>, or <c>Dispose</c> along the fluent chain.
    /// </summary>
    /// <param name="operation">The expression-statement operation.</param>
    /// <param name="scopeType">The resolved <c>UiSubscriptionScope</c> type symbol.</param>
    /// <returns><see langword="true" /> when an unbound scope is discarded.</returns>
    public static bool IsDiscardedUnboundScopeStatement(IOperation operation, INamedTypeSymbol? scopeType)
    {
        if (scopeType is null)
        {
            return false;
        }

        if (!TryAnalyzeFluentChain(operation, scopeType, out var root, out var hasLifecycleCall))
        {
            return false;
        }

        return root is IObjectCreationOperation && !hasLifecycleCall;
    }

    /// <summary>
    ///     Registers per-type and per-block tracking for unbound or undisposed <c>UiSubscriptionScope</c> locals
    ///     and private fields.
    /// </summary>
    /// <param name="startContext">The compilation start analysis context.</param>
    /// <param name="scopeType">The resolved <c>UiSubscriptionScope</c> type symbol.</param>
    /// <param name="generatedTreeCache">Per-compilation generated-code cache.</param>
    public static void Register(
        CompilationStartAnalysisContext startContext,
        INamedTypeSymbol? scopeType,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (scopeType is null)
        {
            return;
        }

        startContext.RegisterSymbolStartAction(
            ctx => OnNamedTypeStart(ctx, scopeType, generatedTreeCache),
            SymbolKind.NamedType);
    }

    private static void OnNamedTypeStart(
        SymbolStartAnalysisContext typeContext,
        INamedTypeSymbol scopeType,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (typeContext.Symbol is not INamedTypeSymbol namedType
            || SymbolEqualityComparer.Default.Equals(namedType.OriginalDefinition, scopeType))
        {
            return;
        }

        var typeState = new ScopeTypeState(namedType);

        typeContext.RegisterOperationBlockStartAction(blockContext =>
            OnOperationBlockStart(blockContext, typeState, scopeType, generatedTreeCache));

        typeContext.RegisterSymbolEndAction(endContext =>
            ReportUnboundFields(endContext, typeState, generatedTreeCache));
    }

    private static void OnOperationBlockStart(
        OperationBlockStartAnalysisContext blockContext,
        ScopeTypeState typeState,
        INamedTypeSymbol scopeType,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        var blockState = new ScopeBlockState();

        blockContext.RegisterOperationAction(
            ctx => TrackFieldInitializer(ctx, typeState, scopeType),
            OperationKind.FieldInitializer);

        blockContext.RegisterOperationAction(
            ctx => TrackLocalDeclarator(ctx, blockState, scopeType),
            OperationKind.VariableDeclarator);

        blockContext.RegisterOperationAction(
            ctx => TrackSimpleAssignment(ctx, typeState, blockState, scopeType),
            OperationKind.SimpleAssignment);

        blockContext.RegisterOperationAction(
            ctx => TrackInvocation(ctx, typeState, blockState, scopeType),
            OperationKind.Invocation);

        blockContext.RegisterOperationAction(
            ctx => TrackEscape(ctx, typeState, blockState, scopeType),
            OperationKind.Return,
            OperationKind.Argument,
            OperationKind.CoalesceAssignment,
            OperationKind.Using);

        blockContext.RegisterOperationBlockEndAction(endContext =>
            ReportUnboundLocals(endContext, blockState, generatedTreeCache));
    }

    private static void TrackFieldInitializer(
        OperationAnalysisContext context,
        ScopeTypeState typeState,
        INamedTypeSymbol scopeType)
    {
        if (context.Operation is not IFieldInitializerOperation initializer)
        {
            return;
        }

        if (!TryAnalyzeFluentChain(initializer.Value, scopeType, out var root, out var hasLifecycleCall)
            || root is not IObjectCreationOperation)
        {
            return;
        }

        foreach (var field in initializer.InitializedFields)
        {
            if (!IsTrackedPrivateScopeField(field, typeState.OwnerType, scopeType))
            {
                continue;
            }

            typeState.InstantiatedFields.TryAdd(field, 0);
            if (hasLifecycleCall)
            {
                typeState.SafeFields.TryAdd(field, 0);
            }
        }
    }

    private static void TrackLocalDeclarator(
        OperationAnalysisContext context,
        ScopeBlockState blockState,
        INamedTypeSymbol scopeType)
    {
        if (context.Operation is not IVariableDeclaratorOperation { Initializer.Value: { } initValue } declarator)
        {
            return;
        }

        var local = declarator.Symbol;
        if (!SymbolEqualityComparer.Default.Equals(local.Type, scopeType))
        {
            return;
        }

        if (IsDeclaredInUsing(declarator))
        {
            blockState.SafeLocals.TryAdd(local, 0);
            return;
        }

        if (TryAnalyzeFluentChain(initValue, scopeType, out var root, out var hasLifecycleCall))
        {
            if (root is IObjectCreationOperation)
            {
                blockState.InstantiatedLocals.TryAdd(local, declarator.Syntax.GetLocation());
                if (hasLifecycleCall)
                {
                    blockState.SafeLocals.TryAdd(local, 0);
                }
            }
            else if (root is ILocalReferenceOperation sourceLocal)
            {
                blockState.SafeLocals.TryAdd(sourceLocal.Local, 0);
            }
        }
    }

    private static void TrackSimpleAssignment(
        OperationAnalysisContext context,
        ScopeTypeState typeState,
        ScopeBlockState blockState,
        INamedTypeSymbol scopeType)
    {
        if (context.Operation is not ISimpleAssignmentOperation assignment)
        {
            return;
        }

        MarkReferencedScopeEscaped(assignment.Value, typeState, blockState, scopeType);

        if (assignment.Target is IFieldReferenceOperation fieldRef
            && IsTrackedPrivateScopeField(fieldRef.Field, typeState.OwnerType, scopeType)
            && TryAnalyzeFluentChain(assignment.Value, scopeType, out var fieldRoot, out var fieldHasLifecycle)
            && fieldRoot is IObjectCreationOperation)
        {
            typeState.InstantiatedFields.TryAdd(fieldRef.Field, 0);
            if (fieldHasLifecycle)
            {
                typeState.SafeFields.TryAdd(fieldRef.Field, 0);
            }
        }
        else if (assignment.Target is ILocalReferenceOperation localRef
                 && SymbolEqualityComparer.Default.Equals(localRef.Local.Type, scopeType)
                 && TryAnalyzeFluentChain(assignment.Value, scopeType, out var localRoot, out var localHasLifecycle)
                 && localRoot is IObjectCreationOperation)
        {
            blockState.InstantiatedLocals.TryAdd(localRef.Local, assignment.Syntax.GetLocation());
            if (localHasLifecycle)
            {
                blockState.SafeLocals.TryAdd(localRef.Local, 0);
            }
        }
    }

    private static void TrackInvocation(
        OperationAnalysisContext context,
        ScopeTypeState typeState,
        ScopeBlockState blockState,
        INamedTypeSymbol scopeType)
    {
        if (context.Operation is not IInvocationOperation invocation
            || !IsLifecycleBindingOrDisposeCall(invocation.TargetMethod, scopeType))
        {
            return;
        }

        if (!TryAnalyzeFluentChain(invocation, scopeType, out var root, out _))
        {
            return;
        }

        if (root is IFieldReferenceOperation fieldRef
            && SymbolEqualityComparer.Default.Equals(fieldRef.Field.ContainingType, typeState.OwnerType))
        {
            typeState.SafeFields.TryAdd(fieldRef.Field, 0);
        }
        else if (root is ILocalReferenceOperation localRef)
        {
            blockState.SafeLocals.TryAdd(localRef.Local, 0);
        }
    }

    private static void TrackEscape(
        OperationAnalysisContext context,
        ScopeTypeState typeState,
        ScopeBlockState blockState,
        INamedTypeSymbol scopeType)
    {
        IOperation? escapedValue = context.Operation switch
        {
            IReturnOperation returnOp => returnOp.ReturnedValue,
            IArgumentOperation argumentOp => argumentOp.Value,
            ICoalesceAssignmentOperation coalesceOp => coalesceOp.Value,
            IUsingOperation usingOp => usingOp.Resources,
            _ => null,
        };

        if (escapedValue is not null)
        {
            MarkReferencedScopeEscaped(escapedValue, typeState, blockState, scopeType);
        }
    }

    private static void MarkReferencedScopeEscaped(
        IOperation value,
        ScopeTypeState typeState,
        ScopeBlockState blockState,
        INamedTypeSymbol scopeType)
    {
        if (!TryAnalyzeFluentChain(value, scopeType, out var root, out _))
        {
            return;
        }

        if (root is IFieldReferenceOperation fieldRef
            && SymbolEqualityComparer.Default.Equals(fieldRef.Field.ContainingType, typeState.OwnerType))
        {
            typeState.SafeFields.TryAdd(fieldRef.Field, 0);
        }
        else if (root is ILocalReferenceOperation localRef)
        {
            blockState.SafeLocals.TryAdd(localRef.Local, 0);
        }
    }

    private static void ReportUnboundLocals(
        OperationBlockAnalysisContext endContext,
        ScopeBlockState blockState,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        foreach (var entry in blockState.InstantiatedLocals)
        {
            if (blockState.SafeLocals.ContainsKey(entry.Key))
            {
                continue;
            }

            var location = entry.Value;
            if (IsGeneratedLocation(location, endContext.Options.AnalyzerConfigOptionsProvider, generatedTreeCache, endContext.CancellationToken))
            {
                continue;
            }

            endContext.ReportDiagnostic(Diagnostic.Create(
                AnalyzerDiagnostics.DiscardedLifecycleHandle,
                location,
                ScopeDisplayName));
        }
    }

    private static void ReportUnboundFields(
        SymbolAnalysisContext endContext,
        ScopeTypeState typeState,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        foreach (var entry in typeState.InstantiatedFields)
        {
            if (typeState.SafeFields.ContainsKey(entry.Key))
            {
                continue;
            }

            if (entry.Key.Locations.Length == 0)
            {
                continue;
            }

            var location = entry.Key.Locations[0];
            if (IsGeneratedLocation(location, endContext.Options.AnalyzerConfigOptionsProvider, generatedTreeCache, endContext.CancellationToken))
            {
                continue;
            }

            endContext.ReportDiagnostic(Diagnostic.Create(
                AnalyzerDiagnostics.DiscardedLifecycleHandle,
                location,
                ScopeDisplayName));
        }
    }

    private static bool IsGeneratedLocation(
        Location location,
        AnalyzerConfigOptionsProvider optionsProvider,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache,
        CancellationToken cancellationToken)
    {
        var tree = location.SourceTree;
        return tree is null || GeneratedCodeHelper.IsGeneratedCode(tree, optionsProvider, generatedTreeCache, cancellationToken);
    }

    private static bool IsTrackedPrivateScopeField(
        IFieldSymbol field,
        INamedTypeSymbol ownerType,
        INamedTypeSymbol scopeType)
    {
        return field.DeclaredAccessibility == Accessibility.Private
               && !field.IsStatic
               && SymbolEqualityComparer.Default.Equals(field.ContainingType, ownerType)
               && SymbolEqualityComparer.Default.Equals(field.Type, scopeType);
    }

    private static bool IsDeclaredInUsing(IVariableDeclaratorOperation declarator)
    {
        for (var current = declarator.Parent; current is not null; current = current.Parent)
        {
            if (current is IUsingDeclarationOperation or IUsingOperation)
            {
                return true;
            }

            if (current is IBlockOperation)
            {
                return false;
            }
        }

        return false;
    }

    private static bool TryAnalyzeFluentChain(
        IOperation operation,
        INamedTypeSymbol scopeType,
        out IOperation root,
        out bool hasLifecycleCall)
    {
        hasLifecycleCall = false;
        var current = operation;

        while (true)
        {
            if (current is IConversionOperation conversion)
            {
                current = conversion.Operand;
                continue;
            }

            if (current is IConditionalAccessOperation conditionalAccess)
            {
                current = conditionalAccess.WhenNotNull;
                continue;
            }

            if (current is IConditionalAccessInstanceOperation conditionalInstance)
            {
                var receiver = TryGetConditionalAccessReceiver(conditionalInstance);
                if (receiver is null)
                {
                    root = current;
                    return false;
                }

                current = receiver;
                continue;
            }

            if (current is IInvocationOperation invocation
                && IsScopeMemberMethod(invocation.TargetMethod, scopeType))
            {
                if (IsLifecycleBindingOrDisposeCall(invocation.TargetMethod, scopeType))
                {
                    hasLifecycleCall = true;
                }

                if (invocation.Instance is null)
                {
                    root = invocation;
                    return false;
                }

                current = invocation.Instance;
                continue;
            }

            root = current;
            return current.Type is not null
                   && SymbolEqualityComparer.Default.Equals(current.Type, scopeType);
        }
    }

    private static bool IsScopeMemberMethod(IMethodSymbol method, INamedTypeSymbol scopeType)
    {
        var containingType = method.OriginalDefinition.ContainingType;
        return SymbolEqualityComparer.Default.Equals(containingType, scopeType)
               || (string.Equals(method.Name, "Dispose", StringComparison.Ordinal)
                   && string.Equals(containingType?.Name, "IDisposable", StringComparison.Ordinal));
    }

    private static bool IsLifecycleBindingOrDisposeCall(IMethodSymbol method, INamedTypeSymbol scopeType)
    {
        if (!IsScopeMemberMethod(method, scopeType))
        {
            return false;
        }

        return string.Equals(method.Name, "Attach", StringComparison.Ordinal)
               || string.Equals(method.Name, "BindToTreeLifecycle", StringComparison.Ordinal)
               || string.Equals(method.Name, "Dispose", StringComparison.Ordinal);
    }

    private static IOperation? TryGetConditionalAccessReceiver(IConditionalAccessInstanceOperation instance)
    {
        IOperation child = instance;
        for (var parent = instance.Parent; parent is not null; child = parent, parent = parent.Parent)
        {
            if (parent is IConditionalAccessOperation conditionalAccess
                && !ReferenceEquals(child, conditionalAccess.Operation))
            {
                return conditionalAccess.Operation;
            }
        }

        return null;
    }

    private sealed class ScopeTypeState(INamedTypeSymbol ownerType)
    {
        public INamedTypeSymbol OwnerType { get; } = ownerType;

        public ConcurrentDictionary<IFieldSymbol, byte> InstantiatedFields
        {
            get;
        } = new(SymbolEqualityComparer.Default);

        public ConcurrentDictionary<IFieldSymbol, byte> SafeFields
        {
            get;
        } = new(SymbolEqualityComparer.Default);
    }

    private sealed class ScopeBlockState
    {
        public ConcurrentDictionary<ILocalSymbol, Location> InstantiatedLocals
        {
            get;
        } = new(SymbolEqualityComparer.Default);

        public ConcurrentDictionary<ILocalSymbol, byte> SafeLocals
        {
            get;
        } = new(SymbolEqualityComparer.Default);
    }
}
