// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Notification;

namespace GFramework.Cqrs.Internal;

/// <summary>
///     Provides collectible-safe dense generic slots, slot storage, direct runtime accessors, and
///     disposal for <see cref="CqrsDispatcher" />.
/// </summary>
internal sealed partial class CqrsDispatcher
{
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

    /// <summary>Allocates dense slot indices for non-collectible typed request dispatches.</summary>
    private static class RequestSlotAllocator
    {
        private static int _nextId = -1;

        /// <summary>Allocates the next unique zero-based request slot index.</summary>
        /// <returns>A monotonically increasing slot index.</returns>
        public static int Allocate() => Interlocked.Increment(ref _nextId);
    }

    /// <summary>Allocates dense slot indices for non-collectible typed notification dispatches.</summary>
    private static class NotificationSlotAllocator
    {
        private static int _nextId = -1;

        /// <summary>Allocates the next unique zero-based notification slot index.</summary>
        /// <returns>A monotonically increasing slot index.</returns>
        public static int Allocate() => Interlocked.Increment(ref _nextId);
    }

    /// <summary>Allocates dense slot indices for non-collectible typed stream dispatches.</summary>
    private static class StreamSlotAllocator
    {
        private static int _nextId = -1;

        /// <summary>Allocates the next unique zero-based stream slot index.</summary>
        /// <returns>A monotonically increasing slot index.</returns>
        public static int Allocate() => Interlocked.Increment(ref _nextId);
    }

    /// <summary>Holds the static dense slot identifier for a request/response type pair.</summary>
    private static class TypedRequestSlot<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        /// <summary>The assigned slot index, or <c>-1</c> when either type is collectible.</summary>
        public static readonly int SlotId =
            IsCollectibleType(typeof(TRequest)) || IsCollectibleType(typeof(TResponse))
                ? -1
                : RequestSlotAllocator.Allocate();
    }

    /// <summary>Holds the static dense slot identifier for a notification type.</summary>
    private static class TypedNotificationSlot<TNotification>
        where TNotification : INotification
    {
        /// <summary>The assigned slot index, or <c>-1</c> when the notification type is collectible.</summary>
        public static readonly int SlotId =
            IsCollectibleType(typeof(TNotification))
                ? -1
                : NotificationSlotAllocator.Allocate();
    }

    /// <summary>Holds the static dense slot identifier for a stream request/response type pair.</summary>
    private static class TypedStreamSlot<TRequest, TResponse>
        where TRequest : IStreamRequest<TResponse>
    {
        /// <summary>The assigned slot index, or <c>-1</c> when either type is collectible.</summary>
        public static readonly int SlotId =
            IsCollectibleType(typeof(TRequest)) || IsCollectibleType(typeof(TResponse))
                ? -1
                : StreamSlotAllocator.Allocate();
    }

    /// <summary>Caches resolved notification handlers, publisher metadata, and optional custom invoker for a slot.</summary>
    private sealed class NotificationSlotEntry<TNotification>(
        CqrsDirectNotificationMode mode,
        INotificationHandler<TNotification>[] handlers,
        INotificationPublisher? publisher,
        NotificationInvoker? invoker = null)
        where TNotification : INotification
    {
        /// <summary>Gets the built-in dispatch mode for the configured publisher, or <see cref="CqrsDirectNotificationMode.None" /> for custom strategies.</summary>
        public CqrsDirectNotificationMode Mode { get; } = mode;

        /// <summary>Gets the cached non-null notification handler instances.</summary>
        public INotificationHandler<TNotification>[] Handlers { get; } = handlers;

        /// <summary>Gets the cached publisher instance when required for custom strategies or custom invokers, or <see langword="null" /> for built-in sequential dispatch.</summary>
        public INotificationPublisher? Publisher { get; } = publisher;

        /// <summary>Gets the registered custom notification invoker delegate, or <see langword="null" /> to call handlers directly.</summary>
        public NotificationInvoker? Invoker { get; } = invoker;
    }

    /// <summary>Caches binding metadata, behavior presence, and optional pre-wired delegate for polymorphic requests.</summary>
    private sealed class ResolvedRequestSlot<TResponse>(
        RequestDispatchBinding<TResponse> binding,
        bool hasBehaviorRegistration,
        Func<object, CancellationToken, ValueTask<TResponse>>? cachedInvoker)
    {
        /// <summary>Gets the request dispatch binding associated with the message type pair.</summary>
        public RequestDispatchBinding<TResponse> Binding { get; } = binding;

        /// <summary>Gets whether any pipeline behavior descriptor exists for this request/response pair.</summary>
        public bool HasBehaviorRegistration { get; } = hasBehaviorRegistration;

        /// <summary>Gets the pre-wired execution delegate when handler and behaviors are cacheable.</summary>
        public Func<object, CancellationToken, ValueTask<TResponse>>? CachedInvoker { get; } = cachedInvoker;
    }

    /// <summary>Caches binding metadata, behavior presence, and optional pre-wired delegate for polymorphic streams.</summary>
    private sealed class ResolvedStreamSlot<TResponse>(
        StreamDispatchBinding<TResponse> binding,
        bool hasBehaviorRegistration,
        Func<object, CancellationToken, IAsyncEnumerable<TResponse>>? cachedInvoker)
    {
        /// <summary>Gets the stream dispatch binding associated with the message type pair.</summary>
        public StreamDispatchBinding<TResponse> Binding { get; } = binding;

        /// <summary>Gets whether any stream pipeline behavior descriptor exists for this request/response pair.</summary>
        public bool HasBehaviorRegistration { get; } = hasBehaviorRegistration;

        /// <summary>Gets the pre-wired execution delegate when handler and behaviors are cacheable.</summary>
        public Func<object, CancellationToken, IAsyncEnumerable<TResponse>>? CachedInvoker { get; } = cachedInvoker;
    }

    /// <summary>Adapts a strongly typed pre-wired request delegate for polymorphic <see cref="object" /> dispatch.</summary>
    private sealed class PrewiredRequestEntry<TRequest, TResponse>(
        Func<TRequest, CancellationToken, ValueTask<TResponse>> typedInvoker)
        where TRequest : IRequest<TResponse>
    {
        /// <summary>Casts the incoming request object and invokes the pre-wired delegate.</summary>
        /// <param name="request">The boxed or reference request instance.</param>
        /// <param name="cancellationToken">The operation cancellation token.</param>
        /// <returns>The handler response.</returns>
        public ValueTask<TResponse> InvokeObject(object request, CancellationToken cancellationToken) =>
            typedInvoker((TRequest)request, cancellationToken);
    }

    /// <summary>Adapts a strongly typed pre-wired stream delegate for polymorphic <see cref="object" /> dispatch.</summary>
    private sealed class PrewiredStreamEntry<TRequest, TResponse>(
        Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>> typedInvoker)
        where TRequest : IStreamRequest<TResponse>
    {
        /// <summary>Casts the incoming stream request object and invokes the pre-wired delegate.</summary>
        /// <param name="request">The boxed or reference stream request instance.</param>
        /// <param name="cancellationToken">The enumeration cancellation token.</param>
        /// <returns>The response sequence.</returns>
        public IAsyncEnumerable<TResponse> InvokeObject(object request, CancellationToken cancellationToken) =>
            typedInvoker((TRequest)request, cancellationToken);
    }

    /// <summary>Terminal request pipeline node bound to a cached handler instance.</summary>
    private sealed class CachedTerminalRequestStep<TRequest, TResponse>(
        IRequestHandler<TRequest, TResponse> handler)
        where TRequest : IRequest<TResponse>
    {
        /// <summary>Invokes the cached request handler directly.</summary>
        /// <param name="request">The typed request instance.</param>
        /// <param name="cancellationToken">The operation cancellation token.</param>
        /// <returns>The handler response.</returns>
        public ValueTask<TResponse> InvokeAsync(TRequest request, CancellationToken cancellationToken) =>
            handler.Handle(request, cancellationToken);
    }

    /// <summary>Terminal stream pipeline node bound to a cached handler instance.</summary>
    private sealed class CachedTerminalStreamStep<TRequest, TResponse>(
        IStreamRequestHandler<TRequest, TResponse> handler)
        where TRequest : IStreamRequest<TResponse>
    {
        /// <summary>Invokes the cached stream handler directly.</summary>
        /// <param name="request">The typed stream request instance.</param>
        /// <param name="cancellationToken">The enumeration cancellation token.</param>
        /// <returns>The response sequence.</returns>
        public IAsyncEnumerable<TResponse> Invoke(TRequest request, CancellationToken cancellationToken) =>
            handler.Handle(request, cancellationToken);
    }

    /// <inheritdoc />
    public bool IsDisposed => _disposed;

    /// <inheritdoc />
    public bool TryGetDirectRequestDelegate<TRequest, TResponse>(
        out Func<TRequest, CancellationToken, ValueTask<TResponse>>? invoker)
        where TRequest : IRequest<TResponse>
    {
        if (_disposed || _lifetimeRegistry is null)
        {
            invoker = null;
            return false;
        }

        var slotId = TypedRequestSlot<TRequest, TResponse>.SlotId;
        if (slotId < 0)
        {
            invoker = null;
            return false;
        }

        var slots = Volatile.Read(ref _requestSlots);
        if ((uint)slotId < (uint)slots.Length &&
            slots[slotId] is Func<TRequest, CancellationToken, ValueTask<TResponse>> fastDelegate)
        {
            if (_disposed)
            {
                invoker = null;
                return false;
            }

            invoker = fastDelegate;
            return true;
        }

        if (!TryPopulateTypedRequestSlot<TRequest, TResponse>(slotId, out invoker))
            return false;

        if (_disposed)
        {
            invoker = null;
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    public bool TryGetDirectNotificationHandlers<TNotification>(
        out INotificationHandler<TNotification>[]? handlers,
        out CqrsDirectNotificationMode mode)
        where TNotification : INotification
    {
        if (_disposed || _lifetimeRegistry is null)
        {
            handlers = null;
            mode = CqrsDirectNotificationMode.None;
            return false;
        }

        var slotId = TypedNotificationSlot<TNotification>.SlotId;
        if (slotId < 0)
        {
            handlers = null;
            mode = CqrsDirectNotificationMode.None;
            return false;
        }

        var slots = Volatile.Read(ref _notificationSlots);
        NotificationSlotEntry<TNotification>? entry;
        if ((uint)slotId < (uint)slots.Length &&
            slots[slotId] is NotificationSlotEntry<TNotification> cachedEntry)
        {
            entry = cachedEntry;
        }
        else if (!TryPopulateNotificationSlot<TNotification>(slotId, out entry))
        {
            handlers = null;
            mode = CqrsDirectNotificationMode.None;
            return false;
        }

        // Preserve custom/registered notification invokers, custom publishers, and zero-handler debug logging.
        if (_disposed || entry.Invoker is not null || entry.Handlers.Length == 0 ||
            entry.Mode is not (CqrsDirectNotificationMode.Sequential or CqrsDirectNotificationMode.TaskWhenAll))
        {
            handlers = null;
            mode = CqrsDirectNotificationMode.None;
            return false;
        }

        handlers = entry.Handlers;
        mode = entry.Mode;
        return true;
    }

    /// <inheritdoc />
    public bool TryGetDirectStreamDelegate<TRequest, TResponse>(
        out Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>>? invoker)
        where TRequest : IStreamRequest<TResponse>
    {
        if (_disposed || _lifetimeRegistry is null)
        {
            invoker = null;
            return false;
        }

        var slotId = TypedStreamSlot<TRequest, TResponse>.SlotId;
        if (slotId < 0)
        {
            invoker = null;
            return false;
        }

        var slots = Volatile.Read(ref _streamSlots);
        if ((uint)slotId < (uint)slots.Length &&
            slots[slotId] is Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>> fastDelegate)
        {
            if (_disposed)
            {
                invoker = null;
                return false;
            }

            invoker = fastDelegate;
            return true;
        }

        if (!TryPopulateTypedStreamSlot<TRequest, TResponse>(slotId, out invoker))
            return false;

        if (_disposed)
        {
            invoker = null;
            return false;
        }

        return true;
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
            _polymorphicRequestSlots.Clear();
            _polymorphicStreamSlots.Clear();
            _requestBehaviorPresenceCache.Clear();
            _streamBehaviorPresenceCache.Clear();
            Volatile.Write(ref _resolvedNotificationPublisher, null);
        }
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

    private static T[] ResolveTypedServices<T>(IServiceProvider currentProvider)
        where T : class
    {
        var raw = currentProvider.GetService(typeof(IEnumerable<T>));
        if (raw is null)
            return [];

        if (raw is IEnumerable<T> typed)
            return ResolveTypedNonNullArray(typed);

        if (raw is System.Collections.IEnumerable untyped)
        {
            var list = new List<T>();
            foreach (var item in untyped)
            {
                if (item is T typedItem)
                    list.Add(typedItem);
            }

            return list.Count == 0 ? [] : [.. list];
        }

        return [];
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

    /// <summary>
    ///     在未释放前提下向多态槽位缓存插入条目，确保与 <see cref="Dispose" /> 并发时不会残留已释放实例引用。
    /// </summary>
    /// <param name="target">目标多态槽位字典。</param>
    /// <param name="key">请求与响应类型组合键。</param>
    /// <param name="slot">要缓存的槽位实例。</param>
    private void StorePolymorphicSlot(
        ConcurrentDictionary<MessageTypePair, object> target,
        MessageTypePair key,
        object slot)
    {
        if (_disposed)
            return;

        lock (_slotSync)
        {
            if (_disposed)
                return;

            target.TryAdd(key, slot);
        }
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
