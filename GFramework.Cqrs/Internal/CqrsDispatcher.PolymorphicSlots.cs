// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Cqrs.Abstractions.Cqrs;

namespace GFramework.Cqrs.Internal;

/// <summary>
///     Provides polymorphic request and stream slot resolution and dynamic pre-wiring for
///     <see cref="CqrsDispatcher" /> when dynamic code generation is supported.
/// </summary>
internal sealed partial class CqrsDispatcher
{
    private static readonly MethodInfo PrewiredRequestFactoryMethodDefinition = typeof(CqrsDispatcher)
        .GetMethod(nameof(CreatePolymorphicRequestSlotCore), BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static readonly MethodInfo PrewiredStreamFactoryMethodDefinition = typeof(CqrsDispatcher)
        .GetMethod(nameof(CreatePolymorphicStreamSlotCore), BindingFlags.NonPublic | BindingFlags.Instance)!;

    private ResolvedRequestSlot<TResponse>? ResolvePolymorphicRequestSlot<TResponse>(Type requestType)
    {
        var key = new MessageTypePair(requestType, typeof(TResponse));
        if (_polymorphicRequestSlots.TryGetValue(key, out var rawSlot) &&
            rawSlot is ResolvedRequestSlot<TResponse> existing)
        {
            return existing;
        }

        var binding = GetRequestDispatchBinding<TResponse>(requestType);
        var hasBehaviorRegistration = HasRequestBehaviorRegistration(binding.BehaviorType);

        if (IsCollectibleType(requestType) || IsCollectibleType(typeof(TResponse)))
            return new ResolvedRequestSlot<TResponse>(binding, hasBehaviorRegistration, cachedInvoker: null);

        Func<object, CancellationToken, ValueTask<TResponse>>? cachedInvoker = null;
        var registry = _lifetimeRegistry;
        if (registry is not null && RuntimeFeature.IsDynamicCodeSupported)
        {
            var dispatcherLifetime = registry.DispatcherLifetime;
            if (registry.CanCacheSingleService(binding.HandlerType, typeof(IRequestHandler<,>), dispatcherLifetime) &&
                registry.CanCacheEnumerableService(binding.BehaviorType, typeof(IPipelineBehavior<,>), dispatcherLifetime))
            {
                cachedInvoker = TryCreatePolymorphicRequestInvoker<TResponse>(requestType, binding, hasBehaviorRegistration);
            }
        }

        var slot = new ResolvedRequestSlot<TResponse>(binding, hasBehaviorRegistration, cachedInvoker);
        StorePolymorphicSlot(_polymorphicRequestSlots, key, slot);
        return slot;
    }

    [UnconditionalSuppressMessage(
        "AOT",
        "IL3050:RequiresDynamicCode",
        Justification = "Guarded by RuntimeFeature.IsDynamicCodeSupported; polymorphic slot prewiring is skipped under NativeAOT while typed ICqrsTypedRuntime paths remain prewired without reflection.")]
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2060:MakeGenericMethod",
        Justification = "Guarded by RuntimeFeature.IsDynamicCodeSupported; polymorphic slot prewiring invokes the static closed-signature CreatePolymorphicRequestSlotCore helper without dynamic member lookup.")]
    private Func<object, CancellationToken, ValueTask<TResponse>>? TryCreatePolymorphicRequestInvoker<TResponse>(
        Type requestType,
        RequestDispatchBinding<TResponse> binding,
        bool hasBehaviorRegistration)
    {
        var factory = PrewiredRequestFactoryMethodDefinition.MakeGenericMethod(requestType, typeof(TResponse));
        try
        {
            return (Func<object, CancellationToken, ValueTask<TResponse>>?)factory.Invoke(
                this,
                [binding, hasBehaviorRegistration]);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            return null;
        }
    }

    private Func<object, CancellationToken, ValueTask<TResponse>>? CreatePolymorphicRequestSlotCore<TRequest, TResponse>(
        RequestDispatchBinding<TResponse> binding,
        bool hasBehaviorRegistration)
        where TRequest : IRequest<TResponse>
    {
        var useGeneratedInvoker = binding.HasGeneratedInvoker ||
                                  binding.HandlerType != typeof(IRequestHandler<TRequest, TResponse>);
        var handlerObj = useGeneratedInvoker
            ? ResolveGeneratedRequestHandler<TRequest, TResponse>(binding)
            : provider.GetService<IRequestHandler<TRequest, TResponse>>();
        if (handlerObj is null || IsCollectibleType(handlerObj.GetType()))
            return null;

        IPipelineBehavior<TRequest, TResponse>[] behaviors;
        if (!hasBehaviorRegistration)
        {
            behaviors = [];
        }
        else
        {
            behaviors = ResolveTypedServices<IPipelineBehavior<TRequest, TResponse>>(provider);
            if (HasCollectibleItem(behaviors))
                return null;
        }

        var typedInvoker = useGeneratedInvoker
            ? BuildGeneratedTypedRequestDelegate<TRequest, TResponse>(handlerObj, binding.RequestInvoker, behaviors)
            : BuildDirectTypedRequestDelegate((IRequestHandler<TRequest, TResponse>)handlerObj, behaviors);

        // Populate the typed dense slot too so subsequent typed calls hit immediately.
        var slotId = TypedRequestSlot<TRequest, TResponse>.SlotId;
        if (slotId >= 0)
            StoreSlot(ref _requestSlots, slotId, typedInvoker);

        return new PrewiredRequestEntry<TRequest, TResponse>(typedInvoker).InvokeObject;
    }

    private ResolvedStreamSlot<TResponse>? ResolvePolymorphicStreamSlot<TResponse>(Type requestType)
    {
        var key = new MessageTypePair(requestType, typeof(TResponse));
        if (_polymorphicStreamSlots.TryGetValue(key, out var rawSlot) &&
            rawSlot is ResolvedStreamSlot<TResponse> existing)
        {
            return existing;
        }

        var binding = GetStreamDispatchBinding<TResponse>(requestType);
        var hasBehaviorRegistration = HasStreamBehaviorRegistration(binding.BehaviorType);

        if (IsCollectibleType(requestType) || IsCollectibleType(typeof(TResponse)))
            return new ResolvedStreamSlot<TResponse>(binding, hasBehaviorRegistration, cachedInvoker: null);

        Func<object, CancellationToken, IAsyncEnumerable<TResponse>>? cachedInvoker = null;
        var registry = _lifetimeRegistry;
        if (registry is not null && RuntimeFeature.IsDynamicCodeSupported)
        {
            var dispatcherLifetime = registry.DispatcherLifetime;
            if (registry.CanCacheSingleService(binding.HandlerType, typeof(IStreamRequestHandler<,>), dispatcherLifetime) &&
                registry.CanCacheEnumerableService(binding.BehaviorType, typeof(IStreamPipelineBehavior<,>), dispatcherLifetime))
            {
                cachedInvoker = TryCreatePolymorphicStreamInvoker<TResponse>(requestType, binding, hasBehaviorRegistration);
            }
        }

        var slot = new ResolvedStreamSlot<TResponse>(binding, hasBehaviorRegistration, cachedInvoker);
        StorePolymorphicSlot(_polymorphicStreamSlots, key, slot);
        return slot;
    }

    [UnconditionalSuppressMessage(
        "AOT",
        "IL3050:RequiresDynamicCode",
        Justification = "Guarded by RuntimeFeature.IsDynamicCodeSupported; polymorphic slot prewiring is skipped under NativeAOT while typed ICqrsTypedRuntime paths remain prewired without reflection.")]
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2060:MakeGenericMethod",
        Justification = "Guarded by RuntimeFeature.IsDynamicCodeSupported; polymorphic slot prewiring invokes the static closed-signature CreatePolymorphicStreamSlotCore helper without dynamic member lookup.")]
    private Func<object, CancellationToken, IAsyncEnumerable<TResponse>>? TryCreatePolymorphicStreamInvoker<TResponse>(
        Type requestType,
        StreamDispatchBinding<TResponse> binding,
        bool hasBehaviorRegistration)
    {
        var factory = PrewiredStreamFactoryMethodDefinition.MakeGenericMethod(requestType, typeof(TResponse));
        try
        {
            return (Func<object, CancellationToken, IAsyncEnumerable<TResponse>>?)factory.Invoke(
                this,
                [binding, hasBehaviorRegistration]);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            return null;
        }
    }

    private Func<object, CancellationToken, IAsyncEnumerable<TResponse>>? CreatePolymorphicStreamSlotCore<TRequest, TResponse>(
        StreamDispatchBinding<TResponse> binding,
        bool hasBehaviorRegistration)
        where TRequest : IStreamRequest<TResponse>
    {
        var useGeneratedInvoker = binding.HasGeneratedInvoker ||
                                  binding.HandlerType != typeof(IStreamRequestHandler<TRequest, TResponse>);
        var handlerObj = useGeneratedInvoker
            ? ResolveGeneratedStreamHandler<TRequest, TResponse>(binding)
            : provider.GetService<IStreamRequestHandler<TRequest, TResponse>>();
        if (handlerObj is null || IsCollectibleType(handlerObj.GetType()))
            return null;

        IStreamPipelineBehavior<TRequest, TResponse>[] behaviors;
        if (!hasBehaviorRegistration)
        {
            behaviors = [];
        }
        else
        {
            behaviors = ResolveTypedServices<IStreamPipelineBehavior<TRequest, TResponse>>(provider);
            if (HasCollectibleItem(behaviors))
                return null;
        }

        var typedInvoker = useGeneratedInvoker
            ? BuildGeneratedTypedStreamDelegate<TRequest, TResponse>(handlerObj, binding.StreamInvoker, behaviors)
            : BuildDirectTypedStreamDelegate((IStreamRequestHandler<TRequest, TResponse>)handlerObj, behaviors);

        var slotId = TypedStreamSlot<TRequest, TResponse>.SlotId;
        if (slotId >= 0)
            StoreSlot(ref _streamSlots, slotId, typedInvoker);

        return new PrewiredStreamEntry<TRequest, TResponse>(typedInvoker).InvokeObject;
    }
}
