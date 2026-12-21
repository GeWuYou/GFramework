// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Notification;

namespace GFramework.Cqrs.Internal;

/// <summary>
///     Provides collectible-safe dense generic slots, lifetime-aware pre-wired delegates, and
///     <see cref="ICqrsTypedRuntime" /> fast paths for <see cref="CqrsDispatcher" />.
/// </summary>
internal sealed partial class CqrsDispatcher
{
    private static readonly MethodInfo PrewiredRequestFactoryMethodDefinition = typeof(CqrsDispatcher)
        .GetMethod(nameof(CreatePolymorphicRequestSlotCore), BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static readonly MethodInfo PrewiredStreamFactoryMethodDefinition = typeof(CqrsDispatcher)
        .GetMethod(nameof(CreatePolymorphicStreamSlotCore), BindingFlags.NonPublic | BindingFlags.Instance)!;

    /// <summary>
    ///     Determines whether a type or any of its recursive generic/element types originates from a collectible assembly.
    ///     Collectible types must never be retained inside dense static-slot arrays.
    /// </summary>
    private static bool IsCollectibleType(Type type)
    {
        if (type.Assembly.IsCollectible)
            return true;

        if (type.IsGenericType)
        {
            var arguments = type.GetGenericArguments();
            for (var i = 0; i < arguments.Length; i++)
            {
                if (IsCollectibleType(arguments[i]))
                    return true;
            }
        }

        if (type.HasElementType)
        {
            var elementType = type.GetElementType();
            if (elementType is not null && IsCollectibleType(elementType))
                return true;
        }

        return false;
    }

    private static class RequestSlotAllocator
    {
        private static int _nextId = -1;

        public static int Allocate() => Interlocked.Increment(ref _nextId);
    }

    private static class NotificationSlotAllocator
    {
        private static int _nextId = -1;

        public static int Allocate() => Interlocked.Increment(ref _nextId);
    }

    private static class StreamSlotAllocator
    {
        private static int _nextId = -1;

        public static int Allocate() => Interlocked.Increment(ref _nextId);
    }

    private static class TypedRequestSlot<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        public static readonly int SlotId =
            IsCollectibleType(typeof(TRequest)) || IsCollectibleType(typeof(TResponse))
                ? -1
                : RequestSlotAllocator.Allocate();
    }

    private static class TypedNotificationSlot<TNotification>
        where TNotification : INotification
    {
        public static readonly int SlotId =
            IsCollectibleType(typeof(TNotification))
                ? -1
                : NotificationSlotAllocator.Allocate();
    }

    private static class TypedStreamSlot<TRequest, TResponse>
        where TRequest : IStreamRequest<TResponse>
    {
        public static readonly int SlotId =
            IsCollectibleType(typeof(TRequest)) || IsCollectibleType(typeof(TResponse))
                ? -1
                : StreamSlotAllocator.Allocate();
    }

    private sealed class NotificationSlotEntry<TNotification>(
        bool isSequential,
        INotificationHandler<TNotification>[] handlers,
        INotificationPublisher? publisher)
        where TNotification : INotification
    {
        public bool IsSequential { get; } = isSequential;

        public INotificationHandler<TNotification>[] Handlers { get; } = handlers;

        public INotificationPublisher? Publisher { get; } = publisher;
    }

    private sealed class ResolvedRequestSlot<TResponse>(
        RequestDispatchBinding<TResponse> binding,
        bool hasBehaviorRegistration,
        Func<object, CancellationToken, ValueTask<TResponse>>? cachedInvoker)
    {
        public RequestDispatchBinding<TResponse> Binding { get; } = binding;

        public bool HasBehaviorRegistration { get; } = hasBehaviorRegistration;

        public Func<object, CancellationToken, ValueTask<TResponse>>? CachedInvoker { get; } = cachedInvoker;
    }

    private sealed class ResolvedStreamSlot<TResponse>(
        StreamDispatchBinding<TResponse> binding,
        bool hasBehaviorRegistration,
        Func<object, CancellationToken, IAsyncEnumerable<TResponse>>? cachedInvoker)
    {
        public StreamDispatchBinding<TResponse> Binding { get; } = binding;

        public bool HasBehaviorRegistration { get; } = hasBehaviorRegistration;

        public Func<object, CancellationToken, IAsyncEnumerable<TResponse>>? CachedInvoker { get; } = cachedInvoker;
    }

    private sealed class PrewiredRequestEntry<TRequest, TResponse>(
        Func<TRequest, CancellationToken, ValueTask<TResponse>> typedInvoker)
        where TRequest : IRequest<TResponse>
    {
        public ValueTask<TResponse> InvokeObject(object request, CancellationToken cancellationToken) =>
            typedInvoker((TRequest)request, cancellationToken);
    }

    private sealed class PrewiredStreamEntry<TRequest, TResponse>(
        Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>> typedInvoker)
        where TRequest : IStreamRequest<TResponse>
    {
        public IAsyncEnumerable<TResponse> InvokeObject(object request, CancellationToken cancellationToken) =>
            typedInvoker((TRequest)request, cancellationToken);
    }

    private sealed class CachedTerminalRequestStep<TRequest, TResponse>(
        IRequestHandler<TRequest, TResponse> handler)
        where TRequest : IRequest<TResponse>
    {
        public ValueTask<TResponse> InvokeAsync(TRequest request, CancellationToken cancellationToken) =>
            handler.Handle(request, cancellationToken);
    }

    private sealed class CachedTerminalStreamStep<TRequest, TResponse>(
        IStreamRequestHandler<TRequest, TResponse> handler)
        where TRequest : IStreamRequest<TResponse>
    {
        public IAsyncEnumerable<TResponse> Invoke(TRequest request, CancellationToken cancellationToken) =>
            handler.Handle(request, cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        lock (_slotSync)
        {
            _requestSlots = [];
            _notificationSlots = [];
            _streamSlots = [];
        }

        _polymorphicRequestSlots.Clear();
        _polymorphicStreamSlots.Clear();
    }

    private static CancellationToken ResolveCanceledToken(
        OperationCanceledException exception,
        CancellationToken cancellationToken)
    {
        return exception.CancellationToken.IsCancellationRequested
            ? exception.CancellationToken
            : cancellationToken.IsCancellationRequested
                ? cancellationToken
                : new CancellationToken(canceled: true);
    }

    /// <inheritdoc />
    public ValueTask<TResponse> SendAsync<TRequest, TResponse>(
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : IRequest<TResponse>
    {
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(request);

            // The JIT eliminates this branch completely for sealed request types.
            if (!typeof(TRequest).IsSealed && request.GetType() != typeof(TRequest))
                return SendAsync<TResponse>(request, cancellationToken);

            var slotId = TypedRequestSlot<TRequest, TResponse>.SlotId;
            if (slotId >= 0)
            {
                var slots = Volatile.Read(ref _requestSlots);
                if ((uint)slotId < (uint)slots.Length &&
                    slots[slotId] is Func<TRequest, CancellationToken, ValueTask<TResponse>> fastDelegate)
                {
                    return fastDelegate(request, cancellationToken);
                }

                if (_lifetimeRegistry is not null &&
                    TryPopulateTypedRequestSlot<TRequest, TResponse>(slotId, out var createdDelegate))
                {
                    return createdDelegate(request, cancellationToken);
                }
            }

            return SendAsync<TResponse>(request, cancellationToken);
        }
        catch (OperationCanceledException exception)
        {
            // Keep canceled-ValueTask semantics consistent with PublishAsync when a handler throws synchronously.
            return ValueTask.FromCanceled<TResponse>(ResolveCanceledToken(exception, cancellationToken));
        }
        catch (Exception exception)
        {
            return ValueTask.FromException<TResponse>(exception);
        }
    }

    /// <inheritdoc />
    public IAsyncEnumerable<TResponse> CreateStream<TRequest, TResponse>(
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : IStreamRequest<TResponse>
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(request);

        // The JIT eliminates this branch completely for sealed stream request types.
        if (!typeof(TRequest).IsSealed && request.GetType() != typeof(TRequest))
            return CreateStream<TResponse>(request, cancellationToken);

        var slotId = TypedStreamSlot<TRequest, TResponse>.SlotId;
        if (slotId >= 0)
        {
            var slots = Volatile.Read(ref _streamSlots);
            if ((uint)slotId < (uint)slots.Length &&
                slots[slotId] is Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>> fastDelegate)
            {
                return fastDelegate(request, cancellationToken);
            }

            if (_lifetimeRegistry is not null &&
                TryPopulateTypedStreamSlot<TRequest, TResponse>(slotId, out var createdDelegate))
            {
                return createdDelegate(request, cancellationToken);
            }
        }

        return CreateStream<TResponse>(request, cancellationToken);
    }

    private bool TryPopulateTypedRequestSlot<TRequest, TResponse>(
        int slotId,
        [NotNullWhen(true)] out Func<TRequest, CancellationToken, ValueTask<TResponse>>? fastDelegate)
        where TRequest : IRequest<TResponse>
    {
        var registry = _lifetimeRegistry;
        if (registry is null)
        {
            fastDelegate = null;
            return false;
        }

        var dispatcherLifetime = registry.DispatcherLifetime;
        var handlerType = typeof(IRequestHandler<TRequest, TResponse>);
        var behaviorType = typeof(IPipelineBehavior<TRequest, TResponse>);

        if (!registry.CanCacheSingleService(handlerType, typeof(IRequestHandler<,>), dispatcherLifetime) ||
            !registry.CanCacheEnumerableService(behaviorType, typeof(IPipelineBehavior<,>), dispatcherLifetime))
        {
            fastDelegate = null;
            return false;
        }

        var handler = provider.GetService<IRequestHandler<TRequest, TResponse>>();
        if (handler is null || IsCollectibleType(handler.GetType()))
        {
            fastDelegate = null;
            return false;
        }

        // Also keep the binding/presence caches populated for existing introspection contracts.
        _ = GetRequestDispatchBinding<TResponse>(typeof(TRequest));
        _ = HasRequestBehaviorRegistration(behaviorType);

        if (!registry.HasAnyRegistration(behaviorType, typeof(IPipelineBehavior<,>)))
        {
            fastDelegate = handler.Handle;
            StoreSlot(ref _requestSlots, slotId, fastDelegate);
            return true;
        }

        var behaviors = ResolveTypedNonNullArray(
            provider.GetService<IEnumerable<IPipelineBehavior<TRequest, TResponse>>>());
        if (HasCollectibleItem(behaviors))
        {
            fastDelegate = null;
            return false;
        }

        fastDelegate = BuildTypedRequestDelegate(handler, behaviors);
        StoreSlot(ref _requestSlots, slotId, fastDelegate);
        return true;
    }

    private bool TryPopulateTypedStreamSlot<TRequest, TResponse>(
        int slotId,
        [NotNullWhen(true)] out Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>>? fastDelegate)
        where TRequest : IStreamRequest<TResponse>
    {
        var registry = _lifetimeRegistry;
        if (registry is null)
        {
            fastDelegate = null;
            return false;
        }

        var dispatcherLifetime = registry.DispatcherLifetime;
        var handlerType = typeof(IStreamRequestHandler<TRequest, TResponse>);
        var behaviorType = typeof(IStreamPipelineBehavior<TRequest, TResponse>);

        if (!registry.CanCacheSingleService(handlerType, typeof(IStreamRequestHandler<,>), dispatcherLifetime) ||
            !registry.CanCacheEnumerableService(behaviorType, typeof(IStreamPipelineBehavior<,>), dispatcherLifetime))
        {
            fastDelegate = null;
            return false;
        }

        var handler = provider.GetService<IStreamRequestHandler<TRequest, TResponse>>();
        if (handler is null || IsCollectibleType(handler.GetType()))
        {
            fastDelegate = null;
            return false;
        }

        _ = GetStreamDispatchBinding<TResponse>(typeof(TRequest));
        _ = HasStreamBehaviorRegistration(behaviorType);

        if (!registry.HasAnyRegistration(behaviorType, typeof(IStreamPipelineBehavior<,>)))
        {
            fastDelegate = handler.Handle;
            StoreSlot(ref _streamSlots, slotId, fastDelegate);
            return true;
        }

        var behaviors = ResolveTypedNonNullArray(
            provider.GetService<IEnumerable<IStreamPipelineBehavior<TRequest, TResponse>>>());
        if (HasCollectibleItem(behaviors))
        {
            fastDelegate = null;
            return false;
        }

        fastDelegate = BuildTypedStreamDelegate(handler, behaviors);
        StoreSlot(ref _streamSlots, slotId, fastDelegate);
        return true;
    }

    private bool TryPopulateNotificationSlot<TNotification>(
        int slotId,
        [NotNullWhen(true)] out NotificationSlotEntry<TNotification>? entry)
        where TNotification : INotification
    {
        var registry = _lifetimeRegistry;
        if (registry is null)
        {
            entry = null;
            return false;
        }

        var handlerType = typeof(INotificationHandler<TNotification>);
        if (!registry.CanCacheEnumerableService(handlerType, typeof(INotificationHandler<>), registry.DispatcherLifetime))
        {
            entry = null;
            return false;
        }

        var publisher = ResolveNotificationPublisher();
        var isSequential = publisher is SequentialNotificationPublisher;
        // Never pin a custom notification publisher loaded from a collectible assembly in a slot array.
        if (!isSequential && IsCollectibleType(publisher.GetType()))
        {
            entry = null;
            return false;
        }

        if (!registry.HasAnyRegistration(handlerType, typeof(INotificationHandler<>)))
        {
            entry = new NotificationSlotEntry<TNotification>(
                isSequential,
                [],
                isSequential ? null : publisher);
            StoreSlot(ref _notificationSlots, slotId, entry);
            return true;
        }

        var handlers = ResolveTypedNonNullArray(
            provider.GetService<IEnumerable<INotificationHandler<TNotification>>>());
        if (HasCollectibleItem(handlers))
        {
            entry = null;
            return false;
        }

        entry = new NotificationSlotEntry<TNotification>(
            isSequential,
            handlers,
            isSequential ? null : publisher);
        StoreSlot(ref _notificationSlots, slotId, entry);
        return true;
    }

    private ValueTask PublishFromNotificationSlot<TNotification>(
        NotificationSlotEntry<TNotification> entry,
        TNotification notification,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        var handlers = entry.Handlers;
        if (handlers.Length == 0)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
            {
                logger.LogDebug("No CQRS notification handler registered for {NotificationType}.", typeof(TNotification).FullName);
            }

            return ValueTask.CompletedTask;
        }

        if (entry.IsSequential)
        {
            return PublishTypedSequentialAsync(notification, handlers, cancellationToken);
        }

        var publishContext = CreateTypedNotificationPublishContext(notification, handlers);
        return entry.Publisher!.PublishAsync(publishContext, cancellationToken);
    }

    private static ValueTask PublishTypedSequentialAsync<TNotification>(
        TNotification notification,
        INotificationHandler<TNotification>[] handlers,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        for (var i = 0; i < handlers.Length; i++)
        {
            var task = handlers[i].Handle(notification, cancellationToken);
            if (!task.IsCompletedSuccessfully)
            {
                return ContinuePublishTypedSequentialAsync(task, notification, handlers, i + 1, cancellationToken);
            }

#pragma warning disable MA0042 // Verified IsCompletedSuccessfully above; consumes synchronous IValueTaskSource without async state machine.
            task.GetAwaiter().GetResult();
#pragma warning restore MA0042
        }

        return ValueTask.CompletedTask;
    }

    private static async ValueTask ContinuePublishTypedSequentialAsync<TNotification>(
        ValueTask pendingTask,
        TNotification notification,
        INotificationHandler<TNotification>[] handlers,
        int nextIndex,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        await pendingTask.ConfigureAwait(false);

        for (var i = nextIndex; i < handlers.Length; i++)
        {
            await handlers[i].Handle(notification, cancellationToken).ConfigureAwait(false);
        }
    }

    private static NotificationPublishContext<TNotification> CreateTypedNotificationPublishContext<TNotification>(
        TNotification notification,
        INotificationHandler<TNotification>[] handlers)
        where TNotification : INotification
    {
        return new DelegatingNotificationPublishContext<TNotification, object?>(
            notification,
            handlers,
            state: null,
            static (handler, currentNotification, _, currentCancellationToken) =>
                ((INotificationHandler<TNotification>)handler).Handle(currentNotification, currentCancellationToken));
    }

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
        if (registry is not null)
        {
            var dispatcherLifetime = registry.DispatcherLifetime;
            if (registry.CanCacheSingleService(binding.HandlerType, typeof(IRequestHandler<,>), dispatcherLifetime) &&
                registry.CanCacheEnumerableService(binding.BehaviorType, typeof(IPipelineBehavior<,>), dispatcherLifetime))
            {
                var factory = PrewiredRequestFactoryMethodDefinition.MakeGenericMethod(requestType, typeof(TResponse));
                try
                {
                    cachedInvoker = (Func<object, CancellationToken, ValueTask<TResponse>>?)factory.Invoke(
                        this,
                        [binding, hasBehaviorRegistration]);
                }
                catch (TargetInvocationException exception) when (exception.InnerException is not null)
                {
                    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
                }
            }
        }

        var slot = new ResolvedRequestSlot<TResponse>(binding, hasBehaviorRegistration, cachedInvoker);
        _polymorphicRequestSlots.TryAdd(key, slot);
        return slot;
    }

    private Func<object, CancellationToken, ValueTask<TResponse>>? CreatePolymorphicRequestSlotCore<TRequest, TResponse>(
        RequestDispatchBinding<TResponse> binding,
        bool hasBehaviorRegistration)
        where TRequest : IRequest<TResponse>
    {
        _ = binding;
        var handler = provider.GetService<IRequestHandler<TRequest, TResponse>>();
        if (handler is null || IsCollectibleType(handler.GetType()))
            return null;

        Func<TRequest, CancellationToken, ValueTask<TResponse>> typedInvoker;
        if (!hasBehaviorRegistration)
        {
            typedInvoker = handler.Handle;
        }
        else
        {
            var behaviors = ResolveTypedNonNullArray(
                provider.GetService<IEnumerable<IPipelineBehavior<TRequest, TResponse>>>());
            if (HasCollectibleItem(behaviors))
                return null;

            typedInvoker = BuildTypedRequestDelegate(handler, behaviors);
        }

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
        if (registry is not null)
        {
            var dispatcherLifetime = registry.DispatcherLifetime;
            if (registry.CanCacheSingleService(binding.HandlerType, typeof(IStreamRequestHandler<,>), dispatcherLifetime) &&
                registry.CanCacheEnumerableService(binding.BehaviorType, typeof(IStreamPipelineBehavior<,>), dispatcherLifetime))
            {
                var factory = PrewiredStreamFactoryMethodDefinition.MakeGenericMethod(requestType, typeof(TResponse));
                try
                {
                    cachedInvoker = (Func<object, CancellationToken, IAsyncEnumerable<TResponse>>?)factory.Invoke(
                        this,
                        [binding, hasBehaviorRegistration]);
                }
                catch (TargetInvocationException exception) when (exception.InnerException is not null)
                {
                    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
                }
            }
        }

        var slot = new ResolvedStreamSlot<TResponse>(binding, hasBehaviorRegistration, cachedInvoker);
        _polymorphicStreamSlots.TryAdd(key, slot);
        return slot;
    }

    private Func<object, CancellationToken, IAsyncEnumerable<TResponse>>? CreatePolymorphicStreamSlotCore<TRequest, TResponse>(
        StreamDispatchBinding<TResponse> binding,
        bool hasBehaviorRegistration)
        where TRequest : IStreamRequest<TResponse>
    {
        _ = binding;
        var handler = provider.GetService<IStreamRequestHandler<TRequest, TResponse>>();
        if (handler is null || IsCollectibleType(handler.GetType()))
            return null;

        Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>> typedInvoker;
        if (!hasBehaviorRegistration)
        {
            typedInvoker = handler.Handle;
        }
        else
        {
            var behaviors = ResolveTypedNonNullArray(
                provider.GetService<IEnumerable<IStreamPipelineBehavior<TRequest, TResponse>>>());
            if (HasCollectibleItem(behaviors))
                return null;

            typedInvoker = BuildTypedStreamDelegate(handler, behaviors);
        }

        var slotId = TypedStreamSlot<TRequest, TResponse>.SlotId;
        if (slotId >= 0)
            StoreSlot(ref _streamSlots, slotId, typedInvoker);

        return new PrewiredStreamEntry<TRequest, TResponse>(typedInvoker).InvokeObject;
    }

    private static Func<TRequest, CancellationToken, ValueTask<TResponse>> BuildTypedRequestDelegate<TRequest, TResponse>(
        IRequestHandler<TRequest, TResponse> handler,
        IPipelineBehavior<TRequest, TResponse>[] behaviors)
        where TRequest : IRequest<TResponse>
    {
        if (behaviors.Length == 0)
            return handler.Handle;

        var terminal = new CachedTerminalRequestStep<TRequest, TResponse>(handler);
        MessageHandlerDelegate<TRequest, TResponse> next = terminal.InvokeAsync;
        for (var i = behaviors.Length - 1; i >= 1; i--)
        {
            next = new RequestPipelineStep<TRequest, TResponse>(behaviors[i], next).InvokeAsync;
        }

        var head = new RequestPipelineStep<TRequest, TResponse>(behaviors[0], next);
        return head.InvokeAsync;
    }

    private static Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>> BuildTypedStreamDelegate<TRequest, TResponse>(
        IStreamRequestHandler<TRequest, TResponse> handler,
        IStreamPipelineBehavior<TRequest, TResponse>[] behaviors)
        where TRequest : IStreamRequest<TResponse>
    {
        if (behaviors.Length == 0)
            return handler.Handle;

        var terminal = new CachedTerminalStreamStep<TRequest, TResponse>(handler);
        StreamMessageHandlerDelegate<TRequest, TResponse> next = terminal.Invoke;
        for (var i = behaviors.Length - 1; i >= 1; i--)
        {
            next = new StreamPipelineStep<TRequest, TResponse>(behaviors[i], next).Invoke;
        }

        var head = new StreamPipelineStep<TRequest, TResponse>(behaviors[0], next);
        return head.Invoke;
    }

    private static T[] ResolveTypedNonNullArray<T>(IEnumerable<T>? resolved)
        where T : class
    {
        if (resolved is null)
            return [];

        if (resolved is T[] array)
        {
            if (array.Length == 0)
                return [];

            for (var i = 0; i < array.Length; i++)
            {
                if (array[i] is not null)
                    continue;

                var filtered = new List<T>(array.Length - 1);
                for (var j = 0; j < i; j++)
                    filtered.Add(array[j]);
                for (var j = i + 1; j < array.Length; j++)
                {
                    if (array[j] is not null)
                        filtered.Add(array[j]);
                }

                return filtered.Count == 0 ? [] : [.. filtered];
            }

            return array;
        }

        var list = new List<T>();
        foreach (var item in resolved)
        {
            if (item is not null)
                list.Add(item);
        }

        return list.Count == 0 ? [] : [.. list];
    }

    private static bool HasCollectibleItem<T>(T[] items)
        where T : class
    {
        for (var i = 0; i < items.Length; i++)
        {
            if (IsCollectibleType(items[i].GetType()))
                return true;
        }

        return false;
    }

    private void StoreSlot(ref object?[] slots, int slotId, object value)
    {
        if (_disposed)
            return;

        lock (_slotSync)
        {
            if (_disposed)
                return;

            var current = slots;
            if ((uint)slotId >= (uint)current.Length)
            {
                var newLength = Math.Max(slotId + 1, current.Length == 0 ? 8 : current.Length * 2);
                var grown = new object?[newLength];
                Array.Copy(current, grown, current.Length);
                current = grown;
                Volatile.Write(ref slots, current);
            }

            Volatile.Write(ref current[slotId], value);
        }
    }
}
