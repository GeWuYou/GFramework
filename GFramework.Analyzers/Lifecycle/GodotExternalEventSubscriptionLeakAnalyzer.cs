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
public sealed class GodotExternalEventSubscriptionLeakAnalyzer : DiagnosticAnalyzer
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
        var viewportOrTreeLocals = new ConcurrentDictionary<ILocalSymbol, byte>(SymbolEqualityComparer.Default);

        blockContext.RegisterOperationAction(
            ctx => TrackFieldInitializer(ctx, state),
            OperationKind.FieldInitializer);

        blockContext.RegisterOperationAction(
            ctx => TrackLocalViewportOrTreeInit(ctx, symbols, viewportOrTreeLocals),
            OperationKind.VariableDeclarator);

        blockContext.RegisterOperationAction(
            ctx => TrackPatternViewportOrTreeInit(ctx, symbols, viewportOrTreeLocals),
            OperationKind.DeclarationPattern);

        blockContext.RegisterOperationAction(
            ctx => TrackAssignment(ctx, state, symbols, viewportOrTreeLocals),
            OperationKind.SimpleAssignment);

        blockContext.RegisterOperationAction(
            ctx => TrackEventAssignment(ctx, owningMethod, state, symbols, generatedTreeCache, blockSubscriptions),
            OperationKind.EventAssignment);

        if (owningMethod is not null)
        {
            blockContext.RegisterOperationAction(
                ctx => TrackSameTypeInvocation(ctx, owningMethod, state),
                OperationKind.Invocation);
        }

        blockContext.RegisterOperationBlockEndAction(_ =>
            FinalizeBlockSubscriptions(state, blockSubscriptions, viewportOrTreeLocals, symbols));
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

    private static void TrackLocalViewportOrTreeInit(
        OperationAnalysisContext context,
        ExternalEventSymbols symbols,
        ConcurrentDictionary<ILocalSymbol, byte> viewportOrTreeLocals)
    {
        if (context.Operation is IVariableDeclaratorOperation { Initializer.Value: { } value } declarator
            && IsViewportOrTreeAcquisition(value, symbols))
        {
            viewportOrTreeLocals.TryAdd(declarator.Symbol, 0);
        }
    }

    private static void TrackPatternViewportOrTreeInit(
        OperationAnalysisContext context,
        ExternalEventSymbols symbols,
        ConcurrentDictionary<ILocalSymbol, byte> viewportOrTreeLocals)
    {
        if (context.Operation is IDeclarationPatternOperation { DeclaredSymbol: ILocalSymbol local } pattern
            && pattern.Parent is IIsPatternOperation isPattern
            && IsViewportOrTreeAcquisition(isPattern.Value, symbols))
        {
            viewportOrTreeLocals.TryAdd(local, 0);
        }
    }

    private static void TrackAssignment(
        OperationAnalysisContext context,
        NodeTypeSubscriptionState state,
        ExternalEventSymbols symbols,
        ConcurrentDictionary<ILocalSymbol, byte> viewportOrTreeLocals)
    {
        if (context.Operation is not ISimpleAssignmentOperation assignment)
        {
            return;
        }

        if (assignment.Target is ILocalReferenceOperation localRef
            && IsViewportOrTreeAcquisition(assignment.Value, symbols))
        {
            viewportOrTreeLocals.TryAdd(localRef.Local, 0);
        }
        else if (assignment.Target is IFieldReferenceOperation fieldRef
                 && SymbolEqualityComparer.Default.Equals(fieldRef.Field.ContainingType, state.NodeType)
                 && UnwrapConversions(assignment.Value) is IObjectCreationOperation)
        {
            state.SelfInstantiatedFields.TryAdd(fieldRef.Field, 0);
        }
    }

    private static void TrackSameTypeInvocation(
        OperationAnalysisContext context,
        IMethodSymbol caller,
        NodeTypeSubscriptionState state)
    {
        if (context.Operation is not IInvocationOperation invocation)
        {
            return;
        }

        var callee = invocation.TargetMethod.OriginalDefinition;
        if (SymbolEqualityComparer.Default.Equals(callee.ContainingType, state.NodeType))
        {
            state.SameTypeCalls.Add((caller.OriginalDefinition, callee));
        }
    }

    private static void TrackEventAssignment(
        OperationAnalysisContext context,
        IMethodSymbol? owningMethod,
        NodeTypeSubscriptionState state,
        ExternalEventSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache,
        ConcurrentBag<PendingSubscription> blockSubscriptions)
    {
        if (context.Operation is not IEventAssignmentOperation eventAssignment
            || eventAssignment.EventReference is not IEventReferenceOperation eventRef)
        {
            return;
        }

        var originalEvent = eventRef.Event.OriginalDefinition;
        if (!eventAssignment.Adds)
        {
            RecordUnsubscription(eventAssignment, owningMethod, originalEvent, state, symbols);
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

    private static void RecordUnsubscription(
        IEventAssignmentOperation eventAssignment,
        IMethodSymbol? owningMethod,
        IEventSymbol originalEvent,
        NodeTypeSubscriptionState state,
        ExternalEventSymbols symbols)
    {
        if (IsInsideScopeCallback(eventAssignment, symbols, allowAddAction: true))
        {
            state.ScopeUnsubscribedEvents.TryAdd(originalEvent, 0);
            return;
        }

        if (owningMethod is not null)
        {
            state.MethodUnsubscriptions.Add((owningMethod.OriginalDefinition, originalEvent));
        }
    }

    private static void FinalizeBlockSubscriptions(
        NodeTypeSubscriptionState state,
        ConcurrentBag<PendingSubscription> blockSubscriptions,
        ConcurrentDictionary<ILocalSymbol, byte> viewportOrTreeLocals,
        ExternalEventSymbols symbols)
    {
        foreach (var pending in blockSubscriptions)
        {
            if (TryClassifyExternalSubscription(pending.EventReference, viewportOrTreeLocals, symbols, out var fieldSymbol))
            {
                var displayName = FormatEventName(pending.EventReference.Event);
                state.CandidateSubscriptions.Add(new TrackedSubscription(
                    pending.EventAssignment.Syntax.GetLocation(),
                    pending.OriginalEvent,
                    displayName,
                    fieldSymbol));
            }
        }
    }

    private static bool TryClassifyExternalSubscription(
        IEventReferenceOperation eventRef,
        ConcurrentDictionary<ILocalSymbol, byte> viewportOrTreeLocals,
        ExternalEventSymbols symbols,
        out IFieldSymbol? concreteFieldSymbol)
    {
        concreteFieldSymbol = null;
        if (eventRef.Event.IsStatic)
        {
            return true;
        }

        var instance = UnwrapInstanceOperation(eventRef.Instance);
        if (instance is null || instance is IInstanceReferenceOperation)
        {
            return false;
        }

        if (IsViewportOrTreeReceiver(instance, viewportOrTreeLocals, symbols))
        {
            return true;
        }

        return IsInjectedExternalServiceReceiver(instance, symbols, out concreteFieldSymbol);
    }

    private static bool IsViewportOrTreeReceiver(
        IOperation instance,
        ConcurrentDictionary<ILocalSymbol, byte> viewportOrTreeLocals,
        ExternalEventSymbols symbols)
    {
        if (IsViewportOrTreeAcquisition(instance, symbols))
        {
            return true;
        }

        if (instance is ILocalReferenceOperation localRef && viewportOrTreeLocals.ContainsKey(localRef.Local))
        {
            return true;
        }

        return symbols.GodotSceneTreeType is not null
               && SymbolAnalysisHelper.DerivesFromOrImplements(instance.Type, symbols.GodotSceneTreeType);
    }

    private static bool IsViewportOrTreeAcquisition(IOperation operation, ExternalEventSymbols symbols)
    {
        var current = UnwrapInstanceOperation(operation);
        if (current is not IInvocationOperation invocation)
        {
            return false;
        }

        var method = invocation.TargetMethod;
        if (!string.Equals(method.Name, "GetViewport", StringComparison.Ordinal)
            && !string.Equals(method.Name, "GetTree", StringComparison.Ordinal))
        {
            return false;
        }

        return SymbolAnalysisHelper.DerivesFromOrImplements(
            method.OriginalDefinition.ContainingType,
            symbols.GodotNodeType);
    }

    private static bool IsInjectedExternalServiceReceiver(
        IOperation instance,
        ExternalEventSymbols symbols,
        out IFieldSymbol? concreteFieldSymbol)
    {
        concreteFieldSymbol = null;
        var receiverType = instance.Type;
        if (receiverType is null)
        {
            return false;
        }

        // Never flag owned GodotObject / Node / Control / Tween / Resource signals.
        if (SymbolAnalysisHelper.DerivesFromOrImplements(receiverType, symbols.GodotObjectType)
            || SymbolAnalysisHelper.DerivesFromOrImplements(receiverType, symbols.GodotNodeType))
        {
            return false;
        }

        if (instance is IParameterReferenceOperation paramRef)
        {
            return paramRef.Parameter.ContainingSymbol is not IMethodSymbol
            {
                MethodKind: MethodKind.AnonymousFunction or MethodKind.LocalFunction,
            };
        }

        if (instance is IPropertyReferenceOperation propertyRef)
        {
            return receiverType.TypeKind == TypeKind.Interface || propertyRef.Property.IsStatic;
        }

        if (instance is IFieldReferenceOperation fieldRef)
        {
            if (receiverType.TypeKind == TypeKind.Interface)
            {
                return true;
            }

            concreteFieldSymbol = fieldRef.Field;
            return true;
        }

        return false;
    }

    private static bool IsInsideScopeCallback(
        IOperation operation,
        ExternalEventSymbols symbols,
        bool allowAddAction)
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

            if (outer is IInvocationOperation invocation && IsUiSubscriptionScopeMethod(invocation.TargetMethod, symbols, allowAddAction))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsUiSubscriptionScopeMethod(
        IMethodSymbol method,
        ExternalEventSymbols symbols,
        bool allowAddAction)
    {
        var containingType = method.OriginalDefinition.ContainingType;
        var isScopeType = (symbols.UiSubscriptionScopeType is not null
                           && SymbolEqualityComparer.Default.Equals(containingType, symbols.UiSubscriptionScopeType))
                          || string.Equals(containingType?.Name, "UiSubscriptionScope", StringComparison.Ordinal);
        if (!isScopeType)
        {
            return false;
        }

        return method.Name.StartsWith("AddRebindable", StringComparison.Ordinal)
               || (allowAddAction && string.Equals(method.Name, "AddAction", StringComparison.Ordinal));
    }

    private static void ReportLeakedSubscriptions(
        SymbolAnalysisContext endContext,
        NodeTypeSubscriptionState state)
    {
        if (state.CandidateSubscriptions.IsEmpty)
        {
            return;
        }

        var unsubscribedEvents = BuildSafeUnsubscribedEvents(state);
        foreach (var candidate in state.CandidateSubscriptions)
        {
            if (candidate.ConcreteFieldSymbol is not null
                && state.SelfInstantiatedFields.ContainsKey(candidate.ConcreteFieldSymbol))
            {
                continue;
            }

            if (unsubscribedEvents.Contains(candidate.OriginalEvent))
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

    private static HashSet<IEventSymbol> BuildSafeUnsubscribedEvents(NodeTypeSubscriptionState state)
    {
        var result = new HashSet<IEventSymbol>(SymbolEqualityComparer.Default);
        foreach (var entry in state.ScopeUnsubscribedEvents)
        {
            result.Add(entry.Key);
        }

        var teardownMethods = CollectReachableTeardownMethods(state);
        foreach (var (method, eventOriginal) in state.MethodUnsubscriptions)
        {
            if (teardownMethods.Contains(method))
            {
                result.Add(eventOriginal);
            }
        }

        return result;
    }

    private static HashSet<IMethodSymbol> CollectReachableTeardownMethods(NodeTypeSubscriptionState state)
    {
        var adjacency = new Dictionary<IMethodSymbol, List<IMethodSymbol>>(SymbolEqualityComparer.Default);
        foreach (var (caller, callee) in state.SameTypeCalls)
        {
            if (!adjacency.TryGetValue(caller, out var callees))
            {
                callees = [];
                adjacency.Add(caller, callees);
            }

            callees.Add(callee);
        }

        var visited = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
        var queue = new Queue<IMethodSymbol>();

        foreach (var member in state.NodeType.GetMembers())
        {
            if (member is IMethodSymbol method
                && (string.Equals(method.Name, "_ExitTree", StringComparison.Ordinal)
                    || string.Equals(method.Name, "Dispose", StringComparison.Ordinal)))
            {
                var original = method.OriginalDefinition;
                if (visited.Add(original))
                {
                    queue.Enqueue(original);
                }
            }
        }

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (!adjacency.TryGetValue(current, out var callees))
            {
                continue;
            }

            foreach (var callee in callees)
            {
                if (visited.Add(callee))
                {
                    queue.Enqueue(callee);
                }
            }
        }

        return visited;
    }

    private static IOperation? UnwrapInstanceOperation(IOperation? operation)
    {
        var current = operation;
        while (current is not null)
        {
            if (current is IConversionOperation conversion)
            {
                current = conversion.Operand;
                continue;
            }

            if (current is IConditionalAccessInstanceOperation conditionalInstance)
            {
                current = TryGetConditionalAccessReceiver(conditionalInstance);
                continue;
            }

            return current;
        }

        return null;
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

    private static IOperation UnwrapConversions(IOperation operation)
    {
        var current = operation;
        while (current is IConversionOperation conversion)
        {
            current = conversion.Operand;
        }

        return current;
    }

    private static string FormatEventName(IEventSymbol eventSymbol)
    {
        return eventSymbol.ContainingType is null
            ? eventSymbol.Name
            : string.Concat(eventSymbol.ContainingType.Name, ".", eventSymbol.Name);
    }

    private readonly struct PendingSubscription(
        IEventAssignmentOperation eventAssignment,
        IEventReferenceOperation eventReference,
        IEventSymbol originalEvent)
    {
        public IEventAssignmentOperation EventAssignment { get; } = eventAssignment;

        public IEventReferenceOperation EventReference { get; } = eventReference;

        public IEventSymbol OriginalEvent { get; } = originalEvent;
    }

    private readonly struct TrackedSubscription(
        Location location,
        IEventSymbol originalEvent,
        string eventDisplayName,
        IFieldSymbol? concreteFieldSymbol)
    {
        public Location Location { get; } = location;

        public IEventSymbol OriginalEvent { get; } = originalEvent;

        public string EventDisplayName { get; } = eventDisplayName;

        public IFieldSymbol? ConcreteFieldSymbol { get; } = concreteFieldSymbol;
    }

    private sealed class NodeTypeSubscriptionState(INamedTypeSymbol nodeType)
    {
        public INamedTypeSymbol NodeType { get; } = nodeType;

        public ConcurrentBag<TrackedSubscription> CandidateSubscriptions { get; } = [];

        public ConcurrentBag<(IMethodSymbol Method, IEventSymbol EventOriginal)> MethodUnsubscriptions { get; } = [];

        public ConcurrentDictionary<IEventSymbol, byte> ScopeUnsubscribedEvents
        {
            get;
        } = new(SymbolEqualityComparer.Default);

        public ConcurrentBag<(IMethodSymbol Caller, IMethodSymbol Callee)> SameTypeCalls { get; } = [];

        public ConcurrentDictionary<IFieldSymbol, byte> SelfInstantiatedFields
        {
            get;
        } = new(SymbolEqualityComparer.Default);
    }

    private readonly struct ExternalEventSymbols(
        INamedTypeSymbol? godotNodeType,
        INamedTypeSymbol? godotObjectType,
        INamedTypeSymbol? godotSceneTreeType,
        INamedTypeSymbol? uiSubscriptionScopeType)
    {
        public INamedTypeSymbol? GodotNodeType { get; } = godotNodeType;

        public INamedTypeSymbol? GodotObjectType { get; } = godotObjectType;

        public INamedTypeSymbol? GodotSceneTreeType { get; } = godotSceneTreeType;

        public INamedTypeSymbol? UiSubscriptionScopeType { get; } = uiSubscriptionScopeType;

        public static ExternalEventSymbols Create(Compilation compilation) => new(
            compilation.GetTypeByMetadataName("Godot.Node"),
            compilation.GetTypeByMetadataName("Godot.GodotObject"),
            compilation.GetTypeByMetadataName("Godot.SceneTree"),
            compilation.GetTypeByMetadataName("GFramework.Godot.UI.UiSubscriptionScope"));
    }
}
