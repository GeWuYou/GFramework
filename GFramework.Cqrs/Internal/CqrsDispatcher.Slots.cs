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

            return SendTypedUncached<TRequest, TResponse>(request, cancellationToken);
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

        return CreateStreamTypedUncached<TRequest, TResponse>(request, cancellationToken);
    }

    /// <summary>
    ///     在无法缓存到 dense slot（如 Transient / Collectible 或无生命周期快照）时，仍沿编译期强类型路径执行请求分发，
    ///     全程避免 <see cref="Type.MakeGenericType" />、<see cref="MethodInfo.MakeGenericMethod" /> 与值类型装箱；
    ///     当绑定携带 generated/custom invoker 描述符时优先按 <c>binding.HandlerType</c> 解析处理器并沿用该调用器。
    /// </summary>
    private ValueTask<TResponse> SendTypedUncached<TRequest, TResponse>(
        TRequest request,
        CancellationToken cancellationToken)
        where TRequest : IRequest<TResponse>
    {
        var binding = GetTypedRequestDispatchBinding<TRequest, TResponse>();
        if (binding.HasGeneratedInvoker || binding.HandlerType != typeof(IRequestHandler<TRequest, TResponse>))
        {
            var generatedHandler = ResolveGeneratedRequestHandler<TRequest, TResponse>(binding)
                                   ?? throw new InvalidOperationException(
                                       $"No CQRS request handler registered for {typeof(TRequest).FullName}.");
            if (!HasRequestBehaviorRegistration(typeof(IPipelineBehavior<TRequest, TResponse>)))
                return binding.RequestInvoker(generatedHandler, request, cancellationToken);

            var generatedBehaviors = ResolveTypedServices<IPipelineBehavior<TRequest, TResponse>>(provider);
            if (generatedBehaviors.Length == 0)
                return binding.RequestInvoker(generatedHandler, request, cancellationToken);

            return BuildGeneratedTypedRequestDelegate<TRequest, TResponse>(
                generatedHandler,
                binding.RequestInvoker,
                generatedBehaviors)(request, cancellationToken);
        }

        var handler = provider.GetService<IRequestHandler<TRequest, TResponse>>()
                      ?? throw new InvalidOperationException(
                          $"No CQRS request handler registered for {typeof(TRequest).FullName}.");
        if (!HasRequestBehaviorRegistration(typeof(IPipelineBehavior<TRequest, TResponse>)))
            return handler.Handle(request, cancellationToken);

        var behaviors = ResolveTypedServices<IPipelineBehavior<TRequest, TResponse>>(provider);
        if (behaviors.Length == 0)
            return handler.Handle(request, cancellationToken);

        return BuildDirectTypedRequestDelegate(handler, behaviors)(request, cancellationToken);
    }

    /// <summary>
    ///     在无法缓存到 dense slot 时，沿编译期强类型路径创建流式响应，全程避免反射与值类型装箱；
    ///     当绑定携带 generated/custom invoker 描述符时优先按 <c>binding.HandlerType</c> 解析处理器并沿用该调用器。
    /// </summary>
    private IAsyncEnumerable<TResponse> CreateStreamTypedUncached<TRequest, TResponse>(
        TRequest request,
        CancellationToken cancellationToken)
        where TRequest : IStreamRequest<TResponse>
    {
        var binding = GetTypedStreamDispatchBinding<TRequest, TResponse>();
        if (binding.HasGeneratedInvoker || binding.HandlerType != typeof(IStreamRequestHandler<TRequest, TResponse>))
        {
            var generatedHandler = ResolveGeneratedStreamHandler<TRequest, TResponse>(binding)
                                   ?? throw new InvalidOperationException(
                                       $"No CQRS stream handler registered for {typeof(TRequest).FullName}.");
            if (!HasStreamBehaviorRegistration(typeof(IStreamPipelineBehavior<TRequest, TResponse>)))
                return binding.StreamInvoker(generatedHandler, request, cancellationToken);

            var generatedBehaviors = ResolveTypedServices<IStreamPipelineBehavior<TRequest, TResponse>>(provider);
            if (generatedBehaviors.Length == 0)
                return binding.StreamInvoker(generatedHandler, request, cancellationToken);

            return BuildGeneratedTypedStreamDelegate<TRequest, TResponse>(
                generatedHandler,
                binding.StreamInvoker,
                generatedBehaviors)(request, cancellationToken);
        }

        var handler = provider.GetService<IStreamRequestHandler<TRequest, TResponse>>()
                      ?? throw new InvalidOperationException(
                          $"No CQRS stream handler registered for {typeof(TRequest).FullName}.");
        if (!HasStreamBehaviorRegistration(typeof(IStreamPipelineBehavior<TRequest, TResponse>)))
            return handler.Handle(request, cancellationToken);

        var behaviors = ResolveTypedServices<IStreamPipelineBehavior<TRequest, TResponse>>(provider);
        if (behaviors.Length == 0)
            return handler.Handle(request, cancellationToken);

        return BuildDirectTypedStreamDelegate(handler, behaviors)(request, cancellationToken);
    }

    /// <summary>
    ///     在通知类型无法缓存到 dense slot 时，沿编译期强类型路径解析并发布通知，避免反射构造泛型。
    /// </summary>
    private ValueTask PublishTypedUncachedAsync<TNotification>(
        TNotification notification,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        _ = GetTypedNotificationDispatchBinding<TNotification>();
        var handlers = ResolveTypedServices<INotificationHandler<TNotification>>(provider);
        if (handlers.Length == 0)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
            {
                logger.LogDebug("No CQRS notification handler registered for {NotificationType}.", typeof(TNotification).FullName);
            }

            return ValueTask.CompletedTask;
        }

        var publisher = ResolveNotificationPublisher();
        var customInvoker = ResolveCustomNotificationInvoker(typeof(TNotification));
        if (customInvoker is not null)
        {
            return publisher is SequentialNotificationPublisher
                ? PublishSequentialAsync(notification, handlers, customInvoker, cancellationToken)
                : publisher.PublishAsync(CreateNotificationPublishContext(notification, handlers, customInvoker), cancellationToken);
        }

        return publisher switch
        {
            SequentialNotificationPublisher => PublishTypedSequentialAsync(notification, handlers, cancellationToken),
            TaskWhenAllNotificationPublisher => PublishTypedTaskWhenAllAsync(notification, handlers, cancellationToken),
            _ => publisher.PublishAsync(CreateTypedNotificationPublishContext(notification, handlers), cancellationToken),
        };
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

        // Resolve the binding before checking lifetimes so generated invokers targeting concrete handler services
        // are validated and resolved against binding.HandlerType rather than assuming IRequestHandler<,>.
        var binding = GetTypedRequestDispatchBinding<TRequest, TResponse>();
        var dispatcherLifetime = registry.DispatcherLifetime;
        var interfaceHandlerType = typeof(IRequestHandler<TRequest, TResponse>);
        var behaviorType = typeof(IPipelineBehavior<TRequest, TResponse>);

        if (!CanCacheTypedHandler(registry, binding.HandlerType, interfaceHandlerType, typeof(IRequestHandler<,>), dispatcherLifetime) ||
            !registry.CanCacheEnumerableService(behaviorType, typeof(IPipelineBehavior<,>), dispatcherLifetime))
        {
            fastDelegate = null;
            return false;
        }

        var useGeneratedInvoker = binding.HasGeneratedInvoker || binding.HandlerType != interfaceHandlerType;
        var handlerObj = useGeneratedInvoker
            ? ResolveGeneratedRequestHandler<TRequest, TResponse>(binding)
            : provider.GetService<IRequestHandler<TRequest, TResponse>>();
        if (handlerObj is null || IsCollectibleType(handlerObj.GetType()))
        {
            fastDelegate = null;
            return false;
        }

        _ = HasRequestBehaviorRegistration(behaviorType);

        var behaviors = registry.HasAnyRegistration(behaviorType, typeof(IPipelineBehavior<,>))
            ? ResolveTypedServices<IPipelineBehavior<TRequest, TResponse>>(provider)
            : [];
        if (behaviors.Length > 0 && HasCollectibleItem(behaviors))
        {
            fastDelegate = null;
            return false;
        }

        fastDelegate = useGeneratedInvoker
            ? BuildGeneratedTypedRequestDelegate<TRequest, TResponse>(handlerObj, binding.RequestInvoker, behaviors)
            : BuildDirectTypedRequestDelegate((IRequestHandler<TRequest, TResponse>)handlerObj, behaviors);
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

        // Resolve the binding before checking lifetimes so generated invokers targeting concrete handler services
        // are validated and resolved against binding.HandlerType rather than assuming IStreamRequestHandler<,>.
        var binding = GetTypedStreamDispatchBinding<TRequest, TResponse>();
        var dispatcherLifetime = registry.DispatcherLifetime;
        var interfaceHandlerType = typeof(IStreamRequestHandler<TRequest, TResponse>);
        var behaviorType = typeof(IStreamPipelineBehavior<TRequest, TResponse>);

        if (!CanCacheTypedHandler(registry, binding.HandlerType, interfaceHandlerType, typeof(IStreamRequestHandler<,>), dispatcherLifetime) ||
            !registry.CanCacheEnumerableService(behaviorType, typeof(IStreamPipelineBehavior<,>), dispatcherLifetime))
        {
            fastDelegate = null;
            return false;
        }

        var useGeneratedInvoker = binding.HasGeneratedInvoker || binding.HandlerType != interfaceHandlerType;
        var handlerObj = useGeneratedInvoker
            ? ResolveGeneratedStreamHandler<TRequest, TResponse>(binding)
            : provider.GetService<IStreamRequestHandler<TRequest, TResponse>>();
        if (handlerObj is null || IsCollectibleType(handlerObj.GetType()))
        {
            fastDelegate = null;
            return false;
        }

        _ = HasStreamBehaviorRegistration(behaviorType);

        var behaviors = registry.HasAnyRegistration(behaviorType, typeof(IStreamPipelineBehavior<,>))
            ? ResolveTypedServices<IStreamPipelineBehavior<TRequest, TResponse>>(provider)
            : [];
        if (behaviors.Length > 0 && HasCollectibleItem(behaviors))
        {
            fastDelegate = null;
            return false;
        }

        fastDelegate = useGeneratedInvoker
            ? BuildGeneratedTypedStreamDelegate<TRequest, TResponse>(handlerObj, binding.StreamInvoker, behaviors)
            : BuildDirectTypedStreamDelegate((IStreamRequestHandler<TRequest, TResponse>)handlerObj, behaviors);
        StoreSlot(ref _streamSlots, slotId, fastDelegate);
        return true;
    }

    /// <summary>
    ///     Resolves a request handler for a binding with a generated or custom invoker, querying
    ///     <c>binding.HandlerType</c> first and falling back to <see cref="IRequestHandler{TRequest, TResponse}" /> when distinct.
    /// </summary>
    private object? ResolveGeneratedRequestHandler<TRequest, TResponse>(RequestDispatchBinding<TResponse> binding)
        where TRequest : IRequest<TResponse>
    {
        var handler = provider.GetService(binding.HandlerType);
        if (handler is null && binding.HandlerType != typeof(IRequestHandler<TRequest, TResponse>))
        {
            handler = provider.GetService<IRequestHandler<TRequest, TResponse>>();
        }

        return handler;
    }

    /// <summary>
    ///     Resolves a stream handler for a binding with a generated or custom invoker, querying
    ///     <c>binding.HandlerType</c> first and falling back to <see cref="IStreamRequestHandler{TRequest, TResponse}" /> when distinct.
    /// </summary>
    private object? ResolveGeneratedStreamHandler<TRequest, TResponse>(StreamDispatchBinding<TResponse> binding)
        where TRequest : IStreamRequest<TResponse>
    {
        var handler = provider.GetService(binding.HandlerType);
        if (handler is null && binding.HandlerType != typeof(IStreamRequestHandler<TRequest, TResponse>))
        {
            handler = provider.GetService<IStreamRequestHandler<TRequest, TResponse>>();
        }

        return handler;
    }

    /// <summary>
    ///     Determines whether the resolved handler registration for a typed slot can be safely cached for
    ///     <paramref name="dispatcherLifetime" />, honoring concrete <paramref name="bindingHandlerType" /> registrations.
    /// </summary>
    private static bool CanCacheTypedHandler(
        CqrsLifetimeRegistry registry,
        Type bindingHandlerType,
        Type interfaceHandlerType,
        Type openGenericHandlerType,
        ServiceLifetime dispatcherLifetime)
    {
        if (bindingHandlerType == interfaceHandlerType)
        {
            return registry.CanCacheSingleService(interfaceHandlerType, openGenericHandlerType, dispatcherLifetime);
        }

        // Prefer the concrete registration's lifetime whenever present; only inspect the interface registration
        // when resolution will fall back to the interface service type.
        if (registry.HasAnyRegistration(bindingHandlerType, openGenericServiceType: null))
        {
            return registry.CanCacheSingleService(bindingHandlerType, openGenericServiceType: null, dispatcherLifetime);
        }

        return registry.CanCacheSingleService(interfaceHandlerType, openGenericHandlerType, dispatcherLifetime);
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
        if (!registry.CanCacheEnumerableService(handlerType, typeof(INotificationHandler<>), registry.DispatcherLifetime) ||
            !CanCacheNotificationPublisher())
        {
            entry = null;
            return false;
        }

        var publisher = ResolveNotificationPublisher();
        var mode = publisher switch
        {
            SequentialNotificationPublisher => CqrsDirectNotificationMode.Sequential,
            TaskWhenAllNotificationPublisher => CqrsDirectNotificationMode.TaskWhenAll,
            _ => CqrsDirectNotificationMode.None,
        };
        // Never pin a custom notification publisher loaded from a collectible assembly in a slot array.
        if (mode == CqrsDirectNotificationMode.None && IsCollectibleType(publisher.GetType()))
        {
            entry = null;
            return false;
        }

        var storedPublisher = mode == CqrsDirectNotificationMode.Sequential ? null : publisher;
        _ = GetTypedNotificationDispatchBinding<TNotification>();

        if (!registry.HasAnyRegistration(handlerType, typeof(INotificationHandler<>)))
        {
            entry = new NotificationSlotEntry<TNotification>(
                mode,
                [],
                storedPublisher);
            StoreSlot(ref _notificationSlots, slotId, entry);
            return true;
        }

        var handlers = ResolveTypedServices<INotificationHandler<TNotification>>(provider);
        if (HasCollectibleItem(handlers))
        {
            entry = null;
            return false;
        }

        var customInvoker = ResolveCustomNotificationInvoker(typeof(TNotification));
        entry = new NotificationSlotEntry<TNotification>(mode, handlers, storedPublisher, customInvoker);
        StoreSlot(ref _notificationSlots, slotId, entry);
        return true;
    }

    private static NotificationInvoker? ResolveCustomNotificationInvoker(Type notificationType)
    {
        var descriptor = TryGetGeneratedNotificationInvokerDescriptor(notificationType);
        return descriptor is { IsDirectHandlerInvocation: false } customDescriptor
            ? customDescriptor.Invoker
            : null;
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

        if (entry.Invoker is { } customInvoker)
        {
            if (entry.Mode == CqrsDirectNotificationMode.Sequential)
            {
                return PublishSequentialAsync(notification, handlers, customInvoker, cancellationToken);
            }

            var customContext = CreateNotificationPublishContext(notification, handlers, customInvoker);
            return entry.Publisher!.PublishAsync(customContext, cancellationToken);
        }

        return entry.Mode switch
        {
            CqrsDirectNotificationMode.Sequential => PublishTypedSequentialAsync(notification, handlers, cancellationToken),
            CqrsDirectNotificationMode.TaskWhenAll => PublishTypedTaskWhenAllAsync(notification, handlers, cancellationToken),
            _ => entry.Publisher!.PublishAsync(CreateTypedNotificationPublishContext(notification, handlers), cancellationToken),
        };
    }

    private static ValueTask PublishTypedTaskWhenAllAsync<TNotification>(
        TNotification notification,
        INotificationHandler<TNotification>[] handlers,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        if (handlers.Length == 1)
        {
            return handlers[0].Handle(notification, cancellationToken);
        }

        Exception? firstException = null;
        List<Exception>? exceptions = null;
        OperationCanceledException? firstCancellation = null;

        for (var i = 0; i < handlers.Length; i++)
        {
            ValueTask task;
            try
            {
                task = handlers[i].Handle(notification, cancellationToken);
            }
            catch (Exception exception)
            {
                RecordNotificationOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                continue;
            }

            if (task.IsCompletedSuccessfully)
            {
#pragma warning disable MA0042 // Verified IsCompletedSuccessfully above; consumes synchronous IValueTaskSource without async state machine.
                task.GetAwaiter().GetResult();
#pragma warning restore MA0042
                continue;
            }

            if (task.IsCompleted)
            {
                try
                {
#pragma warning disable MA0042 // Verified IsCompleted above; consumes faulted/canceled IValueTaskSource synchronously without async state machine.
                    task.GetAwaiter().GetResult();
#pragma warning restore MA0042
                }
                catch (Exception exception)
                {
                    RecordNotificationOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                }

                continue;
            }

            return ContinuePublishTypedTaskWhenAllAsync(
                notification,
                handlers,
                i + 1,
                task,
                firstException,
                exceptions,
                firstCancellation,
                cancellationToken);
        }

        return CompleteSynchronousWhenAll(firstException, exceptions, firstCancellation);
    }

    private static ValueTask ContinuePublishTypedTaskWhenAllAsync<TNotification>(
        TNotification notification,
        INotificationHandler<TNotification>[] handlers,
        int nextIndex,
        ValueTask firstPending,
        Exception? firstException,
        List<Exception>? exceptions,
        OperationCanceledException? firstCancellation,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        var pendingTasks = StartRemainingTypedHandlers(
            notification,
            handlers,
            nextIndex,
            ref firstException,
            ref exceptions,
            ref firstCancellation,
            cancellationToken);

        return AwaitPendingTypedHandlersAsync(firstPending, pendingTasks, exceptions, firstException, firstCancellation);
    }

    private static List<ValueTask>? StartRemainingTypedHandlers<TNotification>(
        TNotification notification,
        INotificationHandler<TNotification>[] handlers,
        int nextIndex,
        ref Exception? firstException,
        ref List<Exception>? exceptions,
        ref OperationCanceledException? firstCancellation,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        List<ValueTask>? pendingTasks = null;

        for (var i = nextIndex; i < handlers.Length; i++)
        {
            ValueTask task;
            try
            {
                task = handlers[i].Handle(notification, cancellationToken);
            }
            catch (Exception exception)
            {
                RecordNotificationOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                continue;
            }

            if (task.IsCompletedSuccessfully)
            {
#pragma warning disable MA0042 // Verified IsCompletedSuccessfully above; consumes synchronous IValueTaskSource without blocking.
                task.GetAwaiter().GetResult();
#pragma warning restore MA0042
                continue;
            }

            if (task.IsCompleted)
            {
                try
                {
#pragma warning disable MA0042 // Verified IsCompleted above; consumes faulted/canceled IValueTaskSource without blocking.
                    task.GetAwaiter().GetResult();
#pragma warning restore MA0042
                }
                catch (Exception exception)
                {
                    RecordNotificationOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                }

                continue;
            }

            (pendingTasks ??= []).Add(task);
        }

        return pendingTasks;
    }

    private static async ValueTask AwaitPendingTypedHandlersAsync(
        ValueTask firstPending,
        List<ValueTask>? pendingTasks,
        List<Exception>? exceptions,
        Exception? firstException,
        OperationCanceledException? firstCancellation)
    {
        try
        {
            await firstPending.ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            RecordNotificationOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
        }

        if (pendingTasks is not null)
        {
            for (var i = 0; i < pendingTasks.Count; i++)
            {
                try
                {
                    await pendingTasks[i].ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    RecordNotificationOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                }
            }
        }

        if (exceptions is not null)
        {
            throw new AggregateException(exceptions);
        }

        if (firstException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(firstException).Throw();
        }

        if (firstCancellation is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(firstCancellation).Throw();
        }
    }

    private static ValueTask CompleteSynchronousWhenAll(
        Exception? firstException,
        List<Exception>? exceptions,
        OperationCanceledException? firstCancellation)
    {
        if (exceptions is not null)
        {
            return ValueTask.FromException(new AggregateException(exceptions));
        }

        if (firstException is not null)
        {
            return ValueTask.FromException(firstException);
        }

        if (firstCancellation is not null)
        {
            return ThrowCanceledAsync(firstCancellation);
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    ///     Preserves the exact <see cref="OperationCanceledException" /> instance and original token
    ///     (including uncanceled tokens) while transitioning the returned <see cref="ValueTask" /> to canceled.
    /// </summary>
    private static async ValueTask ThrowCanceledAsync(OperationCanceledException exception)
    {
        await Task.CompletedTask.ConfigureAwait(false);
        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception).Throw();
    }

    private static void RecordNotificationOutcome(
        Exception exception,
        ref Exception? firstException,
        ref List<Exception>? exceptions,
        ref OperationCanceledException? firstCancellation)
    {
        if (exception is OperationCanceledException canceledException)
        {
            firstCancellation ??= canceledException;
            return;
        }

        if (exceptions is not null)
        {
            exceptions.Add(exception);
            return;
        }

        if (firstException is null)
        {
            firstException = exception;
            return;
        }

        exceptions = [firstException, exception];
        firstException = null;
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

    private static Func<TRequest, CancellationToken, ValueTask<TResponse>> BuildDirectTypedRequestDelegate<TRequest, TResponse>(
        IRequestHandler<TRequest, TResponse> handler,
        IPipelineBehavior<TRequest, TResponse>[] behaviors)
        where TRequest : IRequest<TResponse>
    {
        if (behaviors.Length == 0)
            return handler.Handle;

        return WrapTypedRequestBehaviors(
            new CachedTerminalRequestStep<TRequest, TResponse>(handler).InvokeAsync,
            behaviors);
    }

    private static Func<TRequest, CancellationToken, ValueTask<TResponse>> BuildGeneratedTypedRequestDelegate<TRequest, TResponse>(
        object handler,
        RequestInvoker<TResponse> requestInvoker,
        IPipelineBehavior<TRequest, TResponse>[] behaviors)
        where TRequest : IRequest<TResponse>
    {
        var terminal = new TerminalRequestStep<TRequest, TResponse>(handler, requestInvoker);
        if (behaviors.Length == 0)
            return terminal.InvokeAsync;

        return WrapTypedRequestBehaviors(terminal.InvokeAsync, behaviors);
    }

    private static Func<TRequest, CancellationToken, ValueTask<TResponse>> WrapTypedRequestBehaviors<TRequest, TResponse>(
        MessageHandlerDelegate<TRequest, TResponse> terminalDelegate,
        IPipelineBehavior<TRequest, TResponse>[] behaviors)
        where TRequest : IRequest<TResponse>
    {
        var next = terminalDelegate;
        for (var i = behaviors.Length - 1; i >= 1; i--)
        {
            next = new RequestPipelineStep<TRequest, TResponse>(behaviors[i], next).InvokeAsync;
        }

        var head = new RequestPipelineStep<TRequest, TResponse>(behaviors[0], next);
        return head.InvokeAsync;
    }

    private static Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>> BuildDirectTypedStreamDelegate<TRequest, TResponse>(
        IStreamRequestHandler<TRequest, TResponse> handler,
        IStreamPipelineBehavior<TRequest, TResponse>[] behaviors)
        where TRequest : IStreamRequest<TResponse>
    {
        if (behaviors.Length == 0)
            return handler.Handle;

        return WrapTypedStreamBehaviors(
            new CachedTerminalStreamStep<TRequest, TResponse>(handler).Invoke,
            behaviors);
    }

    private static Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>> BuildGeneratedTypedStreamDelegate<TRequest, TResponse>(
        object handler,
        StreamInvoker<TResponse> streamInvoker,
        IStreamPipelineBehavior<TRequest, TResponse>[] behaviors)
        where TRequest : IStreamRequest<TResponse>
    {
        var terminal = new TerminalStreamStep<TRequest, TResponse>(handler, streamInvoker);
        if (behaviors.Length == 0)
            return terminal.Invoke;

        return WrapTypedStreamBehaviors(terminal.Invoke, behaviors);
    }

    private static Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>> WrapTypedStreamBehaviors<TRequest, TResponse>(
        StreamMessageHandlerDelegate<TRequest, TResponse> terminalDelegate,
        IStreamPipelineBehavior<TRequest, TResponse>[] behaviors)
        where TRequest : IStreamRequest<TResponse>
    {
        var next = terminalDelegate;
        for (var i = behaviors.Length - 1; i >= 1; i--)
        {
            next = new StreamPipelineStep<TRequest, TResponse>(behaviors[i], next).Invoke;
        }

        var head = new StreamPipelineStep<TRequest, TResponse>(behaviors[0], next);
        return head.Invoke;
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
