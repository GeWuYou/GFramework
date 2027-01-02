// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Lifecycle;

/// <summary>
///     Opt-in analyzer (<c>GF_Life_005</c>, disabled by default) detecting unsubscribed long-lived external event
///     subscriptions inside <c>Godot.Node</c> subclasses. Strictly checks only three high-signal categories whose
///     lifetime outlives the node: (1) static events, (2) signals on <c>GetViewport()</c> or <c>GetTree()</c> return
///     objects, and (3) events on injected non-<c>GodotObject</c> external service interfaces or fields. Owned child
///     control signals (such as <c>_button.Pressed +=</c>) are never flagged.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class GodotExternalEventSubscriptionLeakAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } = [AnalyzerDiagnostics.ExternalEventSubscriptionLeak];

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
        var symbols = ExternalEventSymbols.Create(startContext.Compilation);
        if (symbols.GodotNodeType is null)
        {
            return;
        }

        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();
        startContext.RegisterSymbolStartAction(
            ctx => OnNamedTypeStart(ctx, symbols, generatedTreeCache),
            SymbolKind.NamedType);
    }

    private static void OnNamedTypeStart(
        SymbolStartAnalysisContext typeContext,
        ExternalEventSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (typeContext.Symbol is not INamedTypeSymbol namedType
            || !SymbolAnalysisHelper.DerivesFromOrImplements(namedType, symbols.GodotNodeType))
        {
            return;
        }

        var state = new NodeTypeSubscriptionState(namedType);

        typeContext.RegisterOperationBlockStartAction(blockContext =>
            OnOperationBlockStart(blockContext, state, symbols, generatedTreeCache));

        typeContext.RegisterSymbolEndAction(endContext =>
            ReportLeakedSubscriptions(endContext, state));
    }

    private static void OnOperationBlockStart(
        OperationBlockStartAnalysisContext blockContext,
        NodeTypeSubscriptionState state,
        ExternalEventSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        var owningMethod = blockContext.OwningSymbol as IMethodSymbol;
        var blockSubscriptions = new ConcurrentBag<PendingSubscription>();
        var blockUnsubscriptions = new ConcurrentBag<PendingUnsubscription>();
        var blockCalls = new ConcurrentBag<IInvocationOperation>();
        var localReceivers = new ConcurrentDictionary<ILocalSymbol, ReceiverBinding>(SymbolEqualityComparer.Default);

        blockContext.RegisterOperationAction(
            ctx => TrackFieldInitializer(ctx, state),
            OperationKind.FieldInitializer);

        blockContext.RegisterOperationAction(
            ctx => TrackLocalReceiverInit(ctx, symbols, localReceivers),
            OperationKind.VariableDeclarator);

        blockContext.RegisterOperationAction(
            ctx => TrackPatternReceiverInit(ctx, symbols, localReceivers),
            OperationKind.DeclarationPattern);

        blockContext.RegisterOperationAction(
            ctx => TrackAssignment(ctx, state, symbols, localReceivers),
            OperationKind.SimpleAssignment);

        blockContext.RegisterOperationAction(
            ctx => TrackEventAssignment(ctx, owningMethod, symbols, generatedTreeCache, blockSubscriptions, blockUnsubscriptions),
            OperationKind.EventAssignment);

        if (owningMethod is not null)
        {
            blockContext.RegisterOperationAction(
                ctx => TrackSameTypeInvocation(ctx, state, blockCalls),
                OperationKind.Invocation);
        }

        blockContext.RegisterOperationBlockEndAction(_ =>
            FinalizeBlockEvents(owningMethod, state, blockSubscriptions, blockUnsubscriptions, blockCalls, localReceivers, symbols));
    }

    private static void TrackFieldInitializer(
        OperationAnalysisContext context,
        NodeTypeSubscriptionState state)
    {
        if (context.Operation is IFieldInitializerOperation initializer
            && UnwrapConversions(initializer.Value) is IObjectCreationOperation)
        {
            foreach (var field in initializer.InitializedFields)
            {
                if (SymbolEqualityComparer.Default.Equals(field.ContainingType, state.NodeType))
                {
                    state.SelfInstantiatedFields.TryAdd(field, 0);
                }
            }
        }
    }

    private static void TrackLocalReceiverInit(
        OperationAnalysisContext context,
        ExternalEventSymbols symbols,
        ConcurrentDictionary<ILocalSymbol, ReceiverBinding> localReceivers)
    {
        if (context.Operation is IVariableDeclaratorOperation { Initializer.Value: { } value } declarator
            && TryCreateLocalReceiverBinding(value, symbols, out var binding)
            && binding is not null)
        {
            localReceivers.TryAdd(declarator.Symbol, binding);
        }
    }

    private static void TrackPatternReceiverInit(
        OperationAnalysisContext context,
        ExternalEventSymbols symbols,
        ConcurrentDictionary<ILocalSymbol, ReceiverBinding> localReceivers)
    {
        if (context.Operation is IDeclarationPatternOperation { DeclaredSymbol: ILocalSymbol local } pattern
            && pattern.Parent is IIsPatternOperation isPattern
            && TryCreateLocalReceiverBinding(isPattern.Value, symbols, out var binding)
            && binding is not null)
        {
            localReceivers.TryAdd(local, binding);
        }
    }

    private static void TrackAssignment(
        OperationAnalysisContext context,
        NodeTypeSubscriptionState state,
        ExternalEventSymbols symbols,
        ConcurrentDictionary<ILocalSymbol, ReceiverBinding> localReceivers)
    {
        if (context.Operation is not ISimpleAssignmentOperation assignment)
        {
            return;
        }

        if (assignment.Target is ILocalReferenceOperation localRef
            && TryCreateLocalReceiverBinding(assignment.Value, symbols, out var binding)
            && binding is not null)
        {
            localReceivers.TryAdd(localRef.Local, binding);
            return;
        }

        if (assignment.Target is IFieldReferenceOperation fieldRef
            && SymbolEqualityComparer.Default.Equals(fieldRef.Field.ContainingType, state.NodeType))
        {
            var value = UnwrapConversions(assignment.Value);
            if (value is IObjectCreationOperation)
            {
                state.SelfInstantiatedFields.TryAdd(fieldRef.Field, 0);
            }
            else if (value is IParameterReferenceOperation paramRef)
            {
                state.ParameterFieldAliases.TryAdd(
                    paramRef.Parameter.OriginalDefinition,
                    fieldRef.Field.OriginalDefinition);
            }
        }
    }

    private static void TrackSameTypeInvocation(
        OperationAnalysisContext context,
        NodeTypeSubscriptionState state,
        ConcurrentBag<IInvocationOperation> blockCalls)
    {
        if (context.Operation is not IInvocationOperation invocation)
        {
            return;
        }

        var callee = invocation.TargetMethod.OriginalDefinition;
        if (SymbolEqualityComparer.Default.Equals(callee.ContainingType, state.NodeType))
        {
            blockCalls.Add(invocation);
        }
    }

    private static void TrackEventAssignment(
        OperationAnalysisContext context,
        IMethodSymbol? owningMethod,
        ExternalEventSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache,
        ConcurrentBag<PendingSubscription> blockSubscriptions,
        ConcurrentBag<PendingUnsubscription> blockUnsubscriptions)
    {
        if (context.Operation is not IEventAssignmentOperation eventAssignment
            || eventAssignment.EventReference is not IEventReferenceOperation eventRef)
        {
            return;
        }

        var originalEvent = eventRef.Event.OriginalDefinition;
        if (!eventAssignment.Adds)
        {
            var inScopeCallback = IsInsideScopeCallback(eventAssignment, symbols, allowAddAction: true);
            blockUnsubscriptions.Add(new PendingUnsubscription(
                eventAssignment,
                eventRef,
                originalEvent,
                owningMethod?.OriginalDefinition,
                inScopeCallback));
            return;
        }

        var tree = eventAssignment.Syntax.SyntaxTree;
        if (GeneratedCodeHelper.IsGeneratedCode(
                tree,
                context.Options.AnalyzerConfigOptionsProvider,
                generatedTreeCache,
                context.CancellationToken))
        {
            return;
        }

        if (IsInsideScopeCallback(eventAssignment, symbols, allowAddAction: false))
        {
            return;
        }

        blockSubscriptions.Add(new PendingSubscription(eventAssignment, eventRef, originalEvent));
    }

    private static void FinalizeBlockEvents(
        IMethodSymbol? owningMethod,
        NodeTypeSubscriptionState state,
        ConcurrentBag<PendingSubscription> blockSubscriptions,
        ConcurrentBag<PendingUnsubscription> blockUnsubscriptions,
        ConcurrentBag<IInvocationOperation> blockCalls,
        ConcurrentDictionary<ILocalSymbol, ReceiverBinding> localReceivers,
        ExternalEventSymbols symbols)
    {
        foreach (var pending in blockSubscriptions)
        {
            if (TryClassifyExternalSubscription(
                    pending.EventReference,
                    localReceivers,
                    symbols,
                    out var receiverKind,
                    out var receiverSymbol,
                    out var fieldSymbol))
            {
                var (handlerKind, handlerSymbol) = ResolveHandler(pending.EventAssignment.HandlerValue);
                var key = new EventSubscriptionKey(
                    pending.OriginalEvent,
                    receiverKind,
                    receiverSymbol,
                    handlerKind,
                    handlerSymbol);
                state.CandidateSubscriptions.Add(new TrackedSubscription(
                    pending.EventAssignment.Syntax.GetLocation(),
                    key,
                    FormatEventName(pending.EventReference.Event),
                    fieldSymbol));
            }
        }

        foreach (var unsub in blockUnsubscriptions)
        {
            var key = BuildUnsubscriptionKey(unsub, localReceivers, symbols);
            if (!key.IsMatchable)
            {
                continue;
            }

            if (unsub.InScopeCallback)
            {
                state.ScopeUnsubscribedKeys.TryAdd(key, 0);
            }
            else if (unsub.OwningMethod is not null)
            {
                state.MethodUnsubscriptions.Add((unsub.OwningMethod, key));
            }
        }

        if (owningMethod is not null)
        {
            RecordSameTypeCallEdges(owningMethod.OriginalDefinition, blockCalls, localReceivers, symbols, state);
        }
    }

    private static void RecordSameTypeCallEdges(
        IMethodSymbol caller,
        ConcurrentBag<IInvocationOperation> blockCalls,
        ConcurrentDictionary<ILocalSymbol, ReceiverBinding> localReceivers,
        ExternalEventSymbols symbols,
        NodeTypeSubscriptionState state)
    {
        foreach (var invocation in blockCalls)
        {
            var bindings = BuildCallParameterBindings(invocation, localReceivers, symbols);
            state.SameTypeCalls.Add(new SameTypeCallEdge(
                caller,
                invocation.TargetMethod.OriginalDefinition,
                bindings));
        }
    }

    private static void ReportLeakedSubscriptions(
        SymbolAnalysisContext endContext,
        NodeTypeSubscriptionState state)
    {
        if (state.CandidateSubscriptions.IsEmpty)
        {
            return;
        }

        var unsubscribedKeys = BuildSafeUnsubscribedKeys(state);
        foreach (var candidate in state.CandidateSubscriptions)
        {
            if (candidate.ConcreteFieldSymbol is not null
                && state.SelfInstantiatedFields.ContainsKey(candidate.ConcreteFieldSymbol))
            {
                continue;
            }

            var canonicalKey = CanonicalizeSubscriptionKey(candidate.Key, state);
            if (canonicalKey.IsMatchable && unsubscribedKeys.Contains(canonicalKey))
            {
                continue;
            }

            endContext.ReportDiagnostic(Diagnostic.Create(
                AnalyzerDiagnostics.ExternalEventSubscriptionLeak,
                candidate.Location,
                candidate.EventDisplayName,
                state.NodeType.Name));
        }
    }

    private static HashSet<EventSubscriptionKey> BuildSafeUnsubscribedKeys(NodeTypeSubscriptionState state)
    {
        var result = new HashSet<EventSubscriptionKey>();
        foreach (var entry in state.ScopeUnsubscribedKeys)
        {
            result.Add(CanonicalizeSubscriptionKey(entry.Key, state));
        }

        var unsubsByMethod = GroupUnsubscriptionsByMethod(state);
        var adjacency = GroupCallEdgesByCaller(state);
        CollectTeardownUnsubscriptions(state, unsubsByMethod, adjacency, result);
        return result;
    }

    private static void CollectTeardownUnsubscriptions(
        NodeTypeSubscriptionState state,
        Dictionary<IMethodSymbol, List<EventSubscriptionKey>> unsubsByMethod,
        Dictionary<IMethodSymbol, List<SameTypeCallEdge>> adjacency,
        HashSet<EventSubscriptionKey> result)
    {
        const int maxContextsPerMethod = 32;
        var visited = new HashSet<MethodCallContext>();
        var visitCounts = new Dictionary<IMethodSymbol, int>(SymbolEqualityComparer.Default);
        var queue = new Queue<MethodCallContext>();

        EnqueueTeardownRoots(state.NodeType, visited, visitCounts, queue);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (unsubsByMethod.TryGetValue(current.Method, out var methodUnsubs))
            {
                foreach (var rawKey in methodUnsubs)
                {
                    var substituted = SubstituteReceiver(rawKey, current.ParamBindings);
                    result.Add(CanonicalizeSubscriptionKey(substituted, state));
                }
            }

            if (!adjacency.TryGetValue(current.Method, out var edges))
            {
                continue;
            }

            foreach (var edge in edges)
            {
                var nextEnv = ResolveCalleeParamBindings(edge.ParameterBindings, current.ParamBindings, state);
                var nextContext = new MethodCallContext(edge.Callee, nextEnv);
                var count = visitCounts.TryGetValue(edge.Callee, out var existing) ? existing : 0;
                if (count < maxContextsPerMethod && visited.Add(nextContext))
                {
                    visitCounts[edge.Callee] = count + 1;
                    queue.Enqueue(nextContext);
                }
            }
        }
    }

    private static void EnqueueTeardownRoots(
        INamedTypeSymbol nodeType,
        HashSet<MethodCallContext> visited,
        Dictionary<IMethodSymbol, int> visitCounts,
        Queue<MethodCallContext> queue)
    {
        foreach (var member in nodeType.GetMembers())
        {
            if (member is IMethodSymbol method
                && (string.Equals(method.Name, "_ExitTree", StringComparison.Ordinal)
                    || string.Equals(method.Name, "Dispose", StringComparison.Ordinal)))
            {
                var original = method.OriginalDefinition;
                var rootContext = new MethodCallContext(original, []);
                if (visited.Add(rootContext))
                {
                    visitCounts[original] = 1;
                    queue.Enqueue(rootContext);
                }
            }
        }
    }
}
