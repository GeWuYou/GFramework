// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Lifecycle;

/// <summary>
///     Receiver, handler, and subscription-key matching helpers for
///     <see cref="GodotExternalEventSubscriptionLeakAnalyzer" />.
/// </summary>
public sealed partial class GodotExternalEventSubscriptionLeakAnalyzer
{
    private static bool TryCreateLocalReceiverBinding(
        IOperation value,
        ExternalEventSymbols symbols,
        out ReceiverBinding? binding)
    {
        var unwrapped = UnwrapInstanceOperation(value);
        if (unwrapped is not null && TryGetViewportOrTreeKind(unwrapped, symbols, out var kind))
        {
            binding = new ReceiverBinding(kind, receiverSymbol: null);
            return true;
        }

        if (unwrapped is IFieldReferenceOperation fieldRef)
        {
            binding = new ReceiverBinding(ReceiverKind.MemberSymbol, fieldRef.Field.OriginalDefinition);
            return true;
        }

        if (unwrapped is IPropertyReferenceOperation propRef)
        {
            binding = new ReceiverBinding(ReceiverKind.MemberSymbol, propRef.Property.OriginalDefinition);
            return true;
        }

        binding = null;
        return false;
    }

    private static ImmutableArray<ParameterReceiverBinding> BuildCallParameterBindings(
        IInvocationOperation invocation,
        ConcurrentDictionary<ILocalSymbol, ReceiverBinding> localReceivers,
        ExternalEventSymbols symbols)
    {
        ImmutableArray<ParameterReceiverBinding>.Builder? builder = null;
        foreach (var argument in invocation.Arguments)
        {
            if (argument.IsImplicit || argument.Parameter is null)
            {
                continue;
            }

            if (TryResolveArgumentReceiverBinding(argument.Value, localReceivers, symbols, out var binding)
                && binding is not null)
            {
                builder ??= ImmutableArray.CreateBuilder<ParameterReceiverBinding>();
                builder.Add(new ParameterReceiverBinding(argument.Parameter.OriginalDefinition, binding));
            }
        }

        return builder is null ? [] : builder.ToImmutable();
    }

    private static bool TryResolveArgumentReceiverBinding(
        IOperation value,
        ConcurrentDictionary<ILocalSymbol, ReceiverBinding> localReceivers,
        ExternalEventSymbols symbols,
        out ReceiverBinding? binding)
    {
        var unwrapped = UnwrapInstanceOperation(value);
        if (unwrapped is null)
        {
            binding = null;
            return false;
        }

        if (TryResolveViewportOrTreeReceiver(unwrapped, localReceivers, symbols, allowViewportTypeFallback: true, out var vtKind))
        {
            binding = new ReceiverBinding(vtKind, receiverSymbol: null);
            return true;
        }

        binding = unwrapped switch
        {
            IFieldReferenceOperation fieldRef => new ReceiverBinding(ReceiverKind.MemberSymbol, fieldRef.Field.OriginalDefinition),
            IPropertyReferenceOperation propRef => new ReceiverBinding(ReceiverKind.MemberSymbol, propRef.Property.OriginalDefinition),
            IParameterReferenceOperation paramRef => new ReceiverBinding(ReceiverKind.Parameter, paramRef.Parameter.OriginalDefinition),
            ILocalReferenceOperation localRef when localReceivers.TryGetValue(localRef.Local, out var aliased) => aliased,
            _ => null,
        };
        return binding is not null;
    }

    private static EventSubscriptionKey BuildUnsubscriptionKey(
        PendingUnsubscription unsub,
        ConcurrentDictionary<ILocalSymbol, ReceiverBinding> localReceivers,
        ExternalEventSymbols symbols)
    {
        var (receiverKind, receiverSymbol) = ResolveUnsubscriptionReceiver(unsub.EventReference, localReceivers, symbols);
        var (handlerKind, handlerSymbol) = ResolveHandler(unsub.EventAssignment.HandlerValue);
        return new EventSubscriptionKey(unsub.OriginalEvent, receiverKind, receiverSymbol, handlerKind, handlerSymbol);
    }

    private static (ReceiverKind Kind, ISymbol? Symbol) ResolveUnsubscriptionReceiver(
        IEventReferenceOperation eventRef,
        ConcurrentDictionary<ILocalSymbol, ReceiverBinding> localReceivers,
        ExternalEventSymbols symbols)
    {
        if (eventRef.Event.IsStatic)
        {
            return (ReceiverKind.Static, null);
        }

        var instance = UnwrapInstanceOperation(eventRef.Instance);
        if (instance is null)
        {
            return (ReceiverKind.Unknown, null);
        }

        if (TryResolveViewportOrTreeReceiver(instance, localReceivers, symbols, allowViewportTypeFallback: true, out var vtKind))
        {
            return (vtKind, null);
        }

        return instance switch
        {
            IFieldReferenceOperation fieldRef => (ReceiverKind.MemberSymbol, fieldRef.Field.OriginalDefinition),
            IPropertyReferenceOperation propRef => (ReceiverKind.MemberSymbol, propRef.Property.OriginalDefinition),
            ILocalReferenceOperation localRef => localReceivers.TryGetValue(localRef.Local, out var binding)
                ? (binding.Kind, binding.ReceiverSymbol)
                : (ReceiverKind.Local, localRef.Local),
            IParameterReferenceOperation paramRef => (ReceiverKind.Parameter, paramRef.Parameter.OriginalDefinition),
            _ => (ReceiverKind.Unknown, null),
        };
    }

    private static bool TryClassifyExternalSubscription(
        IEventReferenceOperation eventRef,
        ConcurrentDictionary<ILocalSymbol, ReceiverBinding> localReceivers,
        ExternalEventSymbols symbols,
        out ReceiverKind receiverKind,
        out ISymbol? receiverSymbol,
        out IFieldSymbol? concreteFieldSymbol)
    {
        receiverKind = ReceiverKind.Unknown;
        receiverSymbol = null;
        concreteFieldSymbol = null;
        if (eventRef.Event.IsStatic)
        {
            receiverKind = ReceiverKind.Static;
            return true;
        }

        var instance = UnwrapInstanceOperation(eventRef.Instance);
        if (instance is null || instance is IInstanceReferenceOperation)
        {
            return false;
        }

        if (TryResolveViewportOrTreeReceiver(instance, localReceivers, symbols, allowViewportTypeFallback: false, out receiverKind))
        {
            return true;
        }

        return IsInjectedExternalServiceReceiver(
            instance,
            localReceivers,
            symbols,
            out receiverKind,
            out receiverSymbol,
            out concreteFieldSymbol);
    }

    private static bool TryResolveViewportOrTreeReceiver(
        IOperation instance,
        ConcurrentDictionary<ILocalSymbol, ReceiverBinding> localReceivers,
        ExternalEventSymbols symbols,
        bool allowViewportTypeFallback,
        out ReceiverKind kind)
    {
        if (TryGetViewportOrTreeKind(instance, symbols, out kind))
        {
            return true;
        }

        if (instance is ILocalReferenceOperation localRef
            && localReceivers.TryGetValue(localRef.Local, out var binding)
            && binding.Kind is ReceiverKind.Viewport or ReceiverKind.SceneTree)
        {
            kind = binding.Kind;
            return true;
        }

        if (symbols.GodotSceneTreeType is not null
            && SymbolAnalysisHelper.DerivesFromOrImplements(instance.Type, symbols.GodotSceneTreeType))
        {
            kind = ReceiverKind.SceneTree;
            return true;
        }

        if (allowViewportTypeFallback
            && symbols.GodotViewportType is not null
            && SymbolEqualityComparer.Default.Equals(instance.Type, symbols.GodotViewportType))
        {
            kind = ReceiverKind.Viewport;
            return true;
        }

        kind = ReceiverKind.Unknown;
        return false;
    }

    private static bool TryGetViewportOrTreeKind(
        IOperation operation,
        ExternalEventSymbols symbols,
        out ReceiverKind kind)
    {
        var current = UnwrapInstanceOperation(operation);
        if (current is IInvocationOperation invocation
            && SymbolAnalysisHelper.DerivesFromOrImplements(
                invocation.TargetMethod.OriginalDefinition.ContainingType,
                symbols.GodotNodeType))
        {
            if (string.Equals(invocation.TargetMethod.Name, "GetViewport", StringComparison.Ordinal))
            {
                kind = ReceiverKind.Viewport;
                return true;
            }

            if (string.Equals(invocation.TargetMethod.Name, "GetTree", StringComparison.Ordinal))
            {
                kind = ReceiverKind.SceneTree;
                return true;
            }
        }

        kind = ReceiverKind.Unknown;
        return false;
    }

    private static bool IsInjectedExternalServiceReceiver(
        IOperation instance,
        ConcurrentDictionary<ILocalSymbol, ReceiverBinding> localReceivers,
        ExternalEventSymbols symbols,
        out ReceiverKind receiverKind,
        out ISymbol? receiverSymbol,
        out IFieldSymbol? concreteFieldSymbol)
    {
        receiverKind = ReceiverKind.Unknown;
        receiverSymbol = null;
        concreteFieldSymbol = null;
        var receiverType = instance.Type;
        if (receiverType is null
            || SymbolAnalysisHelper.DerivesFromOrImplements(receiverType, symbols.GodotObjectType)
            || SymbolAnalysisHelper.DerivesFromOrImplements(receiverType, symbols.GodotNodeType))
        {
            return false;
        }

        if (instance is IParameterReferenceOperation paramRef)
        {
            if (paramRef.Parameter.ContainingSymbol is IMethodSymbol
                {
                    MethodKind: MethodKind.AnonymousFunction or MethodKind.LocalFunction,
                })
            {
                return false;
            }

            receiverKind = ReceiverKind.Parameter;
            receiverSymbol = paramRef.Parameter.OriginalDefinition;
            return true;
        }

        return TryClassifyMemberOrLocalExternalReceiver(
            instance,
            receiverType,
            localReceivers,
            out receiverKind,
            out receiverSymbol,
            out concreteFieldSymbol);
    }

    private static bool TryClassifyMemberOrLocalExternalReceiver(
        IOperation instance,
        ITypeSymbol receiverType,
        ConcurrentDictionary<ILocalSymbol, ReceiverBinding> localReceivers,
        out ReceiverKind receiverKind,
        out ISymbol? receiverSymbol,
        out IFieldSymbol? concreteFieldSymbol)
    {
        receiverKind = ReceiverKind.Unknown;
        receiverSymbol = null;
        concreteFieldSymbol = null;

        if (instance is IPropertyReferenceOperation propertyRef)
        {
            if (receiverType.TypeKind != TypeKind.Interface && !propertyRef.Property.IsStatic)
            {
                return false;
            }

            receiverKind = ReceiverKind.MemberSymbol;
            receiverSymbol = propertyRef.Property.OriginalDefinition;
            return true;
        }

        if (instance is IFieldReferenceOperation fieldRef)
        {
            receiverKind = ReceiverKind.MemberSymbol;
            receiverSymbol = fieldRef.Field.OriginalDefinition;
            if (receiverType.TypeKind != TypeKind.Interface)
            {
                concreteFieldSymbol = fieldRef.Field;
            }

            return true;
        }

        if (instance is ILocalReferenceOperation localRef
            && localReceivers.TryGetValue(localRef.Local, out var binding)
            && binding.Kind == ReceiverKind.MemberSymbol)
        {
            receiverKind = ReceiverKind.MemberSymbol;
            receiverSymbol = binding.ReceiverSymbol;
            if (receiverType.TypeKind != TypeKind.Interface && binding.ReceiverSymbol is IFieldSymbol aliasedField)
            {
                concreteFieldSymbol = aliasedField;
            }

            return true;
        }

        return false;
    }

    private static (HandlerKind Kind, ISymbol? Symbol) ResolveHandler(IOperation valueOperation)
    {
        var current = UnwrapConversions(valueOperation);
        if (current is IDelegateCreationOperation delegateCreation)
        {
            current = UnwrapConversions(delegateCreation.Target);
        }

        return current switch
        {
            IMethodReferenceOperation methodRef => (HandlerKind.Method, methodRef.Method.OriginalDefinition),
            IAnonymousFunctionOperation => (HandlerKind.Anonymous, null),
            IFieldReferenceOperation fieldRef => (HandlerKind.Symbol, fieldRef.Field.OriginalDefinition),
            IPropertyReferenceOperation propRef => (HandlerKind.Symbol, propRef.Property.OriginalDefinition),
            ILocalReferenceOperation localRef => (HandlerKind.Symbol, localRef.Local),
            IParameterReferenceOperation paramRef => (HandlerKind.Symbol, paramRef.Parameter.OriginalDefinition),
            _ => (HandlerKind.Unknown, null),
        };
    }

    private static Dictionary<IMethodSymbol, List<EventSubscriptionKey>> GroupUnsubscriptionsByMethod(
        NodeTypeSubscriptionState state)
    {
        var grouped = new Dictionary<IMethodSymbol, List<EventSubscriptionKey>>(SymbolEqualityComparer.Default);
        foreach (var (method, key) in state.MethodUnsubscriptions)
        {
            if (!grouped.TryGetValue(method, out var list))
            {
                list = [];
                grouped.Add(method, list);
            }

            list.Add(key);
        }

        return grouped;
    }

    private static Dictionary<IMethodSymbol, List<SameTypeCallEdge>> GroupCallEdgesByCaller(
        NodeTypeSubscriptionState state)
    {
        var grouped = new Dictionary<IMethodSymbol, List<SameTypeCallEdge>>(SymbolEqualityComparer.Default);
        foreach (var edge in state.SameTypeCalls)
        {
            if (!grouped.TryGetValue(edge.Caller, out var list))
            {
                list = [];
                grouped.Add(edge.Caller, list);
            }

            list.Add(edge);
        }

        return grouped;
    }

    private static ImmutableArray<ParameterReceiverBinding> ResolveCalleeParamBindings(
        ImmutableArray<ParameterReceiverBinding> edgeBindings,
        ImmutableArray<ParameterReceiverBinding> callerBindings,
        NodeTypeSubscriptionState state)
    {
        if (edgeBindings.IsEmpty)
        {
            return [];
        }

        var builder = ImmutableArray.CreateBuilder<ParameterReceiverBinding>(edgeBindings.Length);
        foreach (var binding in edgeBindings)
        {
            var resolved = ResolveBindingInCallerEnv(binding.Receiver, callerBindings, state);
            builder.Add(new ParameterReceiverBinding(binding.Parameter, resolved));
        }

        return builder.ToImmutable();
    }

    private static ReceiverBinding ResolveBindingInCallerEnv(
        ReceiverBinding binding,
        ImmutableArray<ParameterReceiverBinding> callerBindings,
        NodeTypeSubscriptionState state)
    {
        if (binding.Kind != ReceiverKind.Parameter || binding.ReceiverSymbol is not IParameterSymbol paramSymbol)
        {
            return binding;
        }

        foreach (var callerBinding in callerBindings)
        {
            if (SymbolEqualityComparer.Default.Equals(callerBinding.Parameter, paramSymbol))
            {
                return callerBinding.Receiver;
            }
        }

        if (state.ParameterFieldAliases.TryGetValue(paramSymbol, out var aliasedField))
        {
            return new ReceiverBinding(ReceiverKind.MemberSymbol, aliasedField);
        }

        return binding;
    }

    private static EventSubscriptionKey SubstituteReceiver(
        EventSubscriptionKey key,
        ImmutableArray<ParameterReceiverBinding> paramBindings)
    {
        if (key.ReceiverKind != ReceiverKind.Parameter
            || key.ReceiverSymbol is not IParameterSymbol paramSymbol
            || paramBindings.IsEmpty)
        {
            return key;
        }

        foreach (var binding in paramBindings)
        {
            if (SymbolEqualityComparer.Default.Equals(binding.Parameter, paramSymbol))
            {
                return new EventSubscriptionKey(
                    key.EventOriginal,
                    binding.Receiver.Kind,
                    binding.Receiver.ReceiverSymbol,
                    key.HandlerKind,
                    key.HandlerSymbol);
            }
        }

        return key;
    }

    private static EventSubscriptionKey CanonicalizeSubscriptionKey(
        EventSubscriptionKey key,
        NodeTypeSubscriptionState state)
    {
        if (key.ReceiverKind == ReceiverKind.Parameter
            && key.ReceiverSymbol is IParameterSymbol paramSymbol
            && state.ParameterFieldAliases.TryGetValue(paramSymbol, out var aliasedField))
        {
            return new EventSubscriptionKey(
                key.EventOriginal,
                ReceiverKind.MemberSymbol,
                aliasedField,
                key.HandlerKind,
                key.HandlerSymbol);
        }

        return key;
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

    private enum ReceiverKind
    {
        Unknown = 0,
        Static = 1,
        Viewport = 2,
        SceneTree = 3,
        MemberSymbol = 4,
        Parameter = 5,
        Local = 6,
    }

    private enum HandlerKind
    {
        Unknown = 0,
        Method = 1,
        Symbol = 2,
        Anonymous = 3,
    }

    private sealed class ReceiverBinding(ReceiverKind kind, ISymbol? receiverSymbol) : IEquatable<ReceiverBinding>
    {
        public ReceiverKind Kind { get; } = kind;

        public ISymbol? ReceiverSymbol { get; } = receiverSymbol;

        public bool Equals(ReceiverBinding? other)
        {
            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return other is not null
                   && Kind == other.Kind
                   && SymbolEqualityComparer.Default.Equals(ReceiverSymbol, other.ReceiverSymbol);
        }

        public override bool Equals(object? obj) => obj is ReceiverBinding other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = 17;
                hash = (hash * 31) + (int)Kind;
                hash = (hash * 31) + (ReceiverSymbol is null ? 0 : SymbolEqualityComparer.Default.GetHashCode(ReceiverSymbol));
                return hash;
            }
        }
    }

    private sealed class ParameterReceiverBinding(IParameterSymbol parameter, ReceiverBinding receiver)
        : IEquatable<ParameterReceiverBinding>
    {
        public IParameterSymbol Parameter { get; } = parameter;

        public ReceiverBinding Receiver { get; } = receiver;

        public bool Equals(ParameterReceiverBinding? other)
        {
            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return other is not null
                   && SymbolEqualityComparer.Default.Equals(Parameter, other.Parameter)
                   && Receiver.Equals(other.Receiver);
        }

        public override bool Equals(object? obj) => obj is ParameterReceiverBinding other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = 17;
                hash = (hash * 31) + SymbolEqualityComparer.Default.GetHashCode(Parameter);
                hash = (hash * 31) + Receiver.GetHashCode();
                return hash;
            }
        }
    }

    private sealed class SameTypeCallEdge(
        IMethodSymbol caller,
        IMethodSymbol callee,
        ImmutableArray<ParameterReceiverBinding> parameterBindings)
    {
        public IMethodSymbol Caller { get; } = caller;

        public IMethodSymbol Callee { get; } = callee;

        public ImmutableArray<ParameterReceiverBinding> ParameterBindings { get; } = parameterBindings;
    }

    private sealed class MethodCallContext(
        IMethodSymbol method,
        ImmutableArray<ParameterReceiverBinding> paramBindings) : IEquatable<MethodCallContext>
    {
        public IMethodSymbol Method { get; } = method;

        public ImmutableArray<ParameterReceiverBinding> ParamBindings { get; } = paramBindings;

        public bool Equals(MethodCallContext? other)
        {
            if (ReferenceEquals(this, other))
            {
                return true;
            }

            if (other is null
                || !SymbolEqualityComparer.Default.Equals(Method, other.Method)
                || ParamBindings.Length != other.ParamBindings.Length)
            {
                return false;
            }

            for (var i = 0; i < ParamBindings.Length; i++)
            {
                if (!ParamBindings[i].Equals(other.ParamBindings[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object? obj) => obj is MethodCallContext other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = 17;
                hash = (hash * 31) + SymbolEqualityComparer.Default.GetHashCode(Method);
                for (var i = 0; i < ParamBindings.Length; i++)
                {
                    hash = (hash * 31) + ParamBindings[i].GetHashCode();
                }

                return hash;
            }
        }
    }

    private sealed class EventSubscriptionKey(
        IEventSymbol eventOriginal,
        ReceiverKind receiverKind,
        ISymbol? receiverSymbol,
        HandlerKind handlerKind,
        ISymbol? handlerSymbol) : IEquatable<EventSubscriptionKey>
    {
        public IEventSymbol EventOriginal { get; } = eventOriginal;

        public ReceiverKind ReceiverKind { get; } = receiverKind;

        public ISymbol? ReceiverSymbol { get; } = receiverSymbol;

        public HandlerKind HandlerKind { get; } = handlerKind;

        public ISymbol? HandlerSymbol { get; } = handlerSymbol;

        public bool IsMatchable => HandlerKind is not (HandlerKind.Anonymous or HandlerKind.Unknown);

        public bool Equals(EventSubscriptionKey? other)
        {
            if (ReferenceEquals(this, other))
            {
                return true;
            }

            if (other is null)
            {
                return false;
            }

            return ReceiverKind == other.ReceiverKind
                   && HandlerKind == other.HandlerKind
                   && SymbolEqualityComparer.Default.Equals(EventOriginal, other.EventOriginal)
                   && SymbolEqualityComparer.Default.Equals(ReceiverSymbol, other.ReceiverSymbol)
                   && SymbolEqualityComparer.Default.Equals(HandlerSymbol, other.HandlerSymbol);
        }

        public override bool Equals(object? obj) => obj is EventSubscriptionKey other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = 17;
                hash = (hash * 31) + SymbolEqualityComparer.Default.GetHashCode(EventOriginal);
                hash = (hash * 31) + (int)ReceiverKind;
                hash = (hash * 31) + (ReceiverSymbol is null ? 0 : SymbolEqualityComparer.Default.GetHashCode(ReceiverSymbol));
                hash = (hash * 31) + (int)HandlerKind;
                hash = (hash * 31) + (HandlerSymbol is null ? 0 : SymbolEqualityComparer.Default.GetHashCode(HandlerSymbol));
                return hash;
            }
        }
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

    private readonly struct PendingUnsubscription(
        IEventAssignmentOperation eventAssignment,
        IEventReferenceOperation eventReference,
        IEventSymbol originalEvent,
        IMethodSymbol? owningMethod,
        bool inScopeCallback)
    {
        public IEventAssignmentOperation EventAssignment { get; } = eventAssignment;

        public IEventReferenceOperation EventReference { get; } = eventReference;

        public IEventSymbol OriginalEvent { get; } = originalEvent;

        public IMethodSymbol? OwningMethod { get; } = owningMethod;

        public bool InScopeCallback { get; } = inScopeCallback;
    }

    private readonly struct TrackedSubscription(
        Location location,
        EventSubscriptionKey key,
        string eventDisplayName,
        IFieldSymbol? concreteFieldSymbol)
    {
        public Location Location { get; } = location;

        public EventSubscriptionKey Key { get; } = key;

        public string EventDisplayName { get; } = eventDisplayName;

        public IFieldSymbol? ConcreteFieldSymbol { get; } = concreteFieldSymbol;
    }

    private sealed class NodeTypeSubscriptionState(INamedTypeSymbol nodeType)
    {
        public INamedTypeSymbol NodeType { get; } = nodeType;

        public ConcurrentBag<TrackedSubscription> CandidateSubscriptions { get; } = [];

        public ConcurrentBag<(IMethodSymbol Method, EventSubscriptionKey Key)> MethodUnsubscriptions { get; } = [];

        public ConcurrentDictionary<EventSubscriptionKey, byte> ScopeUnsubscribedKeys { get; } = new();

        public ConcurrentBag<SameTypeCallEdge> SameTypeCalls { get; } = [];

        public ConcurrentDictionary<IFieldSymbol, byte> SelfInstantiatedFields
        {
            get;
        } = new(SymbolEqualityComparer.Default);

        public ConcurrentDictionary<IParameterSymbol, IFieldSymbol> ParameterFieldAliases
        {
            get;
        } = new(SymbolEqualityComparer.Default);
    }

    private readonly struct ExternalEventSymbols(
        INamedTypeSymbol? godotNodeType,
        INamedTypeSymbol? godotObjectType,
        INamedTypeSymbol? godotViewportType,
        INamedTypeSymbol? godotSceneTreeType,
        INamedTypeSymbol? uiSubscriptionScopeType)
    {
        public INamedTypeSymbol? GodotNodeType { get; } = godotNodeType;

        public INamedTypeSymbol? GodotObjectType { get; } = godotObjectType;

        public INamedTypeSymbol? GodotViewportType { get; } = godotViewportType;

        public INamedTypeSymbol? GodotSceneTreeType { get; } = godotSceneTreeType;

        public INamedTypeSymbol? UiSubscriptionScopeType { get; } = uiSubscriptionScopeType;

        public static ExternalEventSymbols Create(Compilation compilation) => new(
            compilation.GetTypeByMetadataName("Godot.Node"),
            compilation.GetTypeByMetadataName("Godot.GodotObject"),
            compilation.GetTypeByMetadataName("Godot.Viewport"),
            compilation.GetTypeByMetadataName("Godot.SceneTree"),
            compilation.GetTypeByMetadataName("GFramework.Godot.UI.UiSubscriptionScope"));
    }
}
