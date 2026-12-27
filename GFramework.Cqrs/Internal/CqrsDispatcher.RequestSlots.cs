// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Cqrs.Abstractions.Cqrs;

namespace GFramework.Cqrs.Internal;

/// <summary>
///     Provides strongly typed request and stream slot population, uncached typed dispatch, and
///     pre-wired pipeline delegate builders for <see cref="CqrsDispatcher" />.
/// </summary>
internal sealed partial class CqrsDispatcher
{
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
}
