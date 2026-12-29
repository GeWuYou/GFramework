// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Notification;

namespace GFramework.Cqrs.Internal;

/// <summary>
///     承载 CQRS 零反射分发绑定构建、调用描述符注册与管道工厂逻辑。
/// </summary>
internal sealed partial class CqrsDispatcher
{
    /// <summary>
    ///     登记编译期闭合的请求分发绑定工厂，使多态 <see cref="ICqrsRuntime.SendAsync{TResponse}" />
    ///     无需反射即可命中该请求/响应类型对。
    ///     底层使用 <see cref="WeakTypePairCache{TValue}" />（基于 <see cref="ConditionalWeakTable{TKey, TValue}" />），
    ///     因此 collectible <see cref="System.Runtime.Loader.AssemblyLoadContext" /> 类型既可正常分发又不会阻止卸载。
    /// </summary>
    internal static void RegisterTypedRequestDispatchBinding<TRequest, TResponse>()
        where TRequest : IRequest<TResponse>
    {
        _ = TypedRequestBindingFactories.GetOrAdd(
            typeof(TRequest),
            typeof(TResponse),
            static (_, _) => CreateTypedRequestDispatchBindingBox<TRequest, TResponse>);
    }

    /// <summary>
    ///     登记编译期闭合的流式请求分发绑定工厂，使多态 <see cref="ICqrsRuntime.CreateStream{TResponse}" />
    ///     无需反射即可命中该流式请求/响应类型对。
    ///     底层使用 <see cref="WeakTypePairCache{TValue}" />，保持 collectible 类型可分发且可卸载。
    /// </summary>
    internal static void RegisterTypedStreamDispatchBinding<TRequest, TResponse>()
        where TRequest : IStreamRequest<TResponse>
    {
        _ = TypedStreamBindingFactories.GetOrAdd(
            typeof(TRequest),
            typeof(TResponse),
            static (_, _) => CreateTypedStreamDispatchBindingBox<TRequest, TResponse>);
    }

    /// <summary>
    ///     登记编译期闭合的通知分发绑定工厂，使通过基类或接口发布通知时无需反射即可解析处理器集合。
    ///     底层使用 <see cref="WeakKeyCache{TKey, TValue}" />，保持 collectible 类型可分发且可卸载。
    /// </summary>
    internal static void RegisterTypedNotificationDispatchBinding<TNotification>()
        where TNotification : INotification
    {
        _ = TypedNotificationBindingFactories.GetOrAdd(
            typeof(TNotification),
            static _ => CreateTypedNotificationDispatchBinding<TNotification>);
    }

    /// <summary>
    ///     供 <see cref="CqrsRequestInvokerDescriptor.Create{TRequest, TResponse}" /> 绑定使用的编译期闭合请求绑定工厂。
    /// </summary>
    internal static object CreateGeneratedRequestDispatchBindingBox<TRequest, TResponse>(
        Type handlerType,
        Delegate invoker)
        where TRequest : IRequest<TResponse>
    {
        if (invoker is not Func<object, object, CancellationToken, ValueTask<TResponse>> typedInvoker)
        {
            throw new InvalidOperationException(
                $"Generated CQRS request invoker has an incompatible response type for {typeof(TRequest).FullName}.");
        }

        return RequestDispatchBindingBox.Create(
            new RequestDispatchBinding<TResponse>(
                handlerType,
                typeof(IRequestHandler<TRequest, TResponse>),
                typeof(IPipelineBehavior<TRequest, TResponse>),
                typeof(IEnumerable<IPipelineBehavior<TRequest, TResponse>>),
                typedInvoker.Invoke,
                InvokeRequestPipelineExecutorAsync<TRequest, TResponse>,
                hasGeneratedInvoker: true));
    }

    /// <summary>
    ///     供 <see cref="CqrsStreamInvokerDescriptor.Create{TRequest, TResponse}" /> 绑定使用的编译期闭合流式绑定工厂。
    /// </summary>
    internal static object CreateGeneratedStreamDispatchBindingBox<TRequest, TResponse>(
        Type handlerType,
        Delegate invoker)
        where TRequest : IStreamRequest<TResponse>
    {
        if (invoker is not Func<object, object, CancellationToken, IAsyncEnumerable<TResponse>> typedInvoker)
        {
            throw new InvalidOperationException(
                $"Generated CQRS stream invoker has an incompatible response type for {typeof(TRequest).FullName}.");
        }

        return StreamDispatchBindingBox.Create(
            new StreamDispatchBinding<TResponse>(
                handlerType,
                typeof(IStreamRequestHandler<TRequest, TResponse>),
                typeof(IStreamPipelineBehavior<TRequest, TResponse>),
                typeof(IEnumerable<IStreamPipelineBehavior<TRequest, TResponse>>),
                typedInvoker.Invoke,
                InvokeStreamPipelineExecutor<TRequest, TResponse>,
                hasGeneratedInvoker: true));
    }

    private static RequestDispatchBindingBox<TResponse> CreateTypedRequestDispatchBindingBox<TRequest, TResponse>()
        where TRequest : IRequest<TResponse> =>
        RequestDispatchBindingBox.Create(CreateTypedRequestDispatchBinding<TRequest, TResponse>());

    private static StreamDispatchBindingBox<TResponse> CreateTypedStreamDispatchBindingBox<TRequest, TResponse>()
        where TRequest : IStreamRequest<TResponse> =>
        StreamDispatchBindingBox.Create(CreateTypedStreamDispatchBinding<TRequest, TResponse>());

    /// <summary>
    ///     为编译期已知的请求/响应类型获取或创建零反射 dispatch binding。
    /// </summary>
    private static RequestDispatchBinding<TResponse> GetTypedRequestDispatchBinding<TRequest, TResponse>()
        where TRequest : IRequest<TResponse>
    {
        var bindingBox = RequestDispatchBindings.GetOrAdd(
            typeof(TRequest),
            typeof(TResponse),
            static (_, _) => RequestDispatchBindingBox.Create(
                CreateTypedRequestDispatchBinding<TRequest, TResponse>()));
        return bindingBox.Get<TResponse>();
    }

    /// <summary>
    ///     基于编译期泛型参数直接构造请求 dispatch binding，全程不调用任何动态泛型反射。
    /// </summary>
    private static RequestDispatchBinding<TResponse> CreateTypedRequestDispatchBinding<TRequest, TResponse>()
        where TRequest : IRequest<TResponse>
    {
        var generatedDescriptor = TryGetGeneratedRequestInvokerDescriptor<TResponse>(typeof(TRequest));
        if (generatedDescriptor is not null)
        {
            var resolvedGeneratedDescriptor = generatedDescriptor.Value;
            return new RequestDispatchBinding<TResponse>(
                resolvedGeneratedDescriptor.HandlerType,
                typeof(IRequestHandler<TRequest, TResponse>),
                typeof(IPipelineBehavior<TRequest, TResponse>),
                typeof(IEnumerable<IPipelineBehavior<TRequest, TResponse>>),
                resolvedGeneratedDescriptor.Invoker,
                InvokeRequestPipelineExecutorAsync<TRequest, TResponse>,
                hasGeneratedInvoker: true);
        }

        return new RequestDispatchBinding<TResponse>(
            typeof(IRequestHandler<TRequest, TResponse>),
            typeof(IRequestHandler<TRequest, TResponse>),
            typeof(IPipelineBehavior<TRequest, TResponse>),
            typeof(IEnumerable<IPipelineBehavior<TRequest, TResponse>>),
            InvokeRequestHandlerAsync<TRequest, TResponse>,
            InvokeRequestPipelineExecutorAsync<TRequest, TResponse>);
    }

    /// <summary>
    ///     获取已注册的请求/响应类型对的 AOT 安全 dispatch binding；未登记时抛出明确诊断异常而非反射回退。
    /// </summary>
    private static RequestDispatchBinding<TResponse> GetRequestDispatchBinding<TResponse>(Type requestType)
    {
        var bindingBox = RequestDispatchBindings.GetOrAdd(
            requestType,
            typeof(TResponse),
            CreateRegisteredRequestDispatchBindingBox<TResponse>);
        return bindingBox.Get<TResponse>();
    }

    private static RequestDispatchBindingBox CreateRegisteredRequestDispatchBindingBox<TResponse>(
        Type requestType,
        Type responseType)
    {
        if (responseType != typeof(TResponse))
        {
            throw new InvalidOperationException(
                $"Request dispatch binding cache expected response type {typeof(TResponse).FullName}, but received {responseType.FullName}.");
        }

        if (GeneratedRequestInvokers.TryGetValue(requestType, responseType, out var metadata) &&
            metadata is not null)
        {
            return (RequestDispatchBindingBox)metadata.BindingBoxFactory(metadata.HandlerType, metadata.Invoker);
        }

        if (TypedRequestBindingFactories.TryGetValue(requestType, responseType, out var factory) &&
            factory is not null)
        {
            return factory();
        }

        throw new InvalidOperationException(
            $"No AOT-safe CQRS request dispatch binding is registered for {requestType.FullName} -> {responseType.FullName}. " +
            "Register handlers via AddCqrsHandlers(ICqrsHandlerRegistry) or AddCqrsRequestHandler<TRequest, TResponse, THandler>(), " +
            "or dispatch through ICqrsTypedRuntime.SendAsync<TRequest, TResponse>().");
    }

    /// <summary>
    ///     尝试从已注册的 generated request invoker 元数据中获取指定请求/响应类型对的强类型描述符。
    /// </summary>
    private static RequestInvokerDescriptor<TResponse>? TryGetGeneratedRequestInvokerDescriptor<TResponse>(Type requestType)
    {
        return GeneratedRequestInvokers.TryGetValue(requestType, typeof(TResponse), out var metadata) &&
               metadata is not null
            ? CreateRequestInvokerDescriptor<TResponse>(requestType, metadata)
            : null;
    }

    private static RequestInvokerDescriptor<TResponse> CreateRequestInvokerDescriptor<TResponse>(
        Type requestType,
        GeneratedRequestInvokerMetadata descriptor)
    {
        if (descriptor.Invoker is not Func<object, object, CancellationToken, ValueTask<TResponse>> typedInvoker)
        {
            throw new InvalidOperationException(
                $"Generated CQRS request invoker has an incompatible response type for {requestType.FullName}.");
        }

        return new RequestInvokerDescriptor<TResponse>(descriptor.HandlerType, typedInvoker.Invoke);
    }

    /// <summary>
    ///     为编译期已知的通知类型获取或创建零反射 dispatch binding。
    /// </summary>
    private static NotificationDispatchBinding GetTypedNotificationDispatchBinding<TNotification>()
        where TNotification : INotification
    {
        return NotificationDispatchBindings.GetOrAdd(
            typeof(TNotification),
            static _ => CreateTypedNotificationDispatchBinding<TNotification>());
    }

    /// <summary>
    ///     基于编译期泛型参数直接构造通知 dispatch binding，避免运行时反射。
    /// </summary>
    private static NotificationDispatchBinding CreateTypedNotificationDispatchBinding<TNotification>()
        where TNotification : INotification
    {
        var generatedDescriptor = TryGetGeneratedNotificationInvokerDescriptor(typeof(TNotification));
        if (generatedDescriptor is not null)
        {
            var resolved = generatedDescriptor.Value;
            return new NotificationDispatchBinding(
                resolved.HandlerType,
                resolved.EnumerableHandlerType,
                resolved.Invoker);
        }

        return new NotificationDispatchBinding(
            typeof(INotificationHandler<TNotification>),
            typeof(IEnumerable<INotificationHandler<TNotification>>),
            InvokeNotificationHandlerAsync<TNotification>);
    }

    /// <summary>
    ///     尝试为多态通知发布获取已注册的 AOT 安全 dispatch binding；未登记时返回 <see langword="false" />。
    /// </summary>
    private static bool TryGetNotificationDispatchBinding(
        Type notificationType,
        [NotNullWhen(true)] out NotificationDispatchBinding? binding)
    {
        if (NotificationDispatchBindings.TryGetValue(notificationType, out var existing) && existing is not null)
        {
            binding = existing;
            return true;
        }

        var generatedDescriptor = TryGetGeneratedNotificationInvokerDescriptor(notificationType);
        if (generatedDescriptor is not null)
        {
            var resolved = generatedDescriptor.Value;
            binding = NotificationDispatchBindings.GetOrAdd(
                notificationType,
                state: resolved,
                static (_, state) => new NotificationDispatchBinding(
                    state.HandlerType,
                    state.EnumerableHandlerType,
                    state.Invoker));
            return true;
        }

        if (TypedNotificationBindingFactories.TryGetValue(notificationType, out var factory) && factory is not null)
        {
            binding = NotificationDispatchBindings.GetOrAdd(
                notificationType,
                state: factory,
                static (_, state) => state());
            return true;
        }

        binding = null;
        return false;
    }

    private static NotificationInvokerDescriptor? TryGetGeneratedNotificationInvokerDescriptor(Type notificationType)
    {
        return GeneratedNotificationInvokers.TryGetValue(notificationType, out var metadata) &&
               metadata is not null
            ? CreateNotificationInvokerDescriptor(notificationType, metadata)
            : null;
    }

    private static NotificationInvokerDescriptor CreateNotificationInvokerDescriptor(
        Type notificationType,
        GeneratedNotificationInvokerMetadata descriptor)
    {
        if (descriptor.Invoker is not Func<object, object, CancellationToken, ValueTask> typedInvoker)
        {
            throw new InvalidOperationException(
                $"Generated CQRS notification invoker has an incompatible signature for {notificationType.FullName}.");
        }

        return new NotificationInvokerDescriptor(
            descriptor.HandlerType,
            descriptor.EnumerableHandlerType,
            typedInvoker.Invoke,
            descriptor.IsDirectHandlerInvocation);
    }

    /// <summary>
    ///     为编译期已知的流式请求/响应类型获取或创建零反射 dispatch binding。
    /// </summary>
    private static StreamDispatchBinding<TResponse> GetTypedStreamDispatchBinding<TRequest, TResponse>()
        where TRequest : IStreamRequest<TResponse>
    {
        var bindingBox = StreamDispatchBindings.GetOrAdd(
            typeof(TRequest),
            typeof(TResponse),
            static (_, _) => StreamDispatchBindingBox.Create(
                CreateTypedStreamDispatchBinding<TRequest, TResponse>()));
        return bindingBox.Get<TResponse>();
    }

    /// <summary>
    ///     基于编译期泛型参数直接构造流式请求 dispatch binding，全程不调用任何动态泛型反射。
    /// </summary>
    private static StreamDispatchBinding<TResponse> CreateTypedStreamDispatchBinding<TRequest, TResponse>()
        where TRequest : IStreamRequest<TResponse>
    {
        var generatedDescriptor = TryGetGeneratedStreamInvokerDescriptor<TResponse>(typeof(TRequest));
        if (generatedDescriptor is not null)
        {
            var resolvedGeneratedDescriptor = generatedDescriptor.Value;
            return new StreamDispatchBinding<TResponse>(
                resolvedGeneratedDescriptor.HandlerType,
                typeof(IStreamRequestHandler<TRequest, TResponse>),
                typeof(IStreamPipelineBehavior<TRequest, TResponse>),
                typeof(IEnumerable<IStreamPipelineBehavior<TRequest, TResponse>>),
                resolvedGeneratedDescriptor.Invoker,
                InvokeStreamPipelineExecutor<TRequest, TResponse>,
                hasGeneratedInvoker: true);
        }

        return new StreamDispatchBinding<TResponse>(
            typeof(IStreamRequestHandler<TRequest, TResponse>),
            typeof(IStreamRequestHandler<TRequest, TResponse>),
            typeof(IStreamPipelineBehavior<TRequest, TResponse>),
            typeof(IEnumerable<IStreamPipelineBehavior<TRequest, TResponse>>),
            InvokeStreamHandler<TRequest, TResponse>,
            InvokeStreamPipelineExecutor<TRequest, TResponse>);
    }

    /// <summary>
    ///     获取已注册的流式请求/响应类型对的 AOT 安全 dispatch binding；未登记时抛出明确诊断异常而非反射回退。
    /// </summary>
    private static StreamDispatchBinding<TResponse> GetStreamDispatchBinding<TResponse>(Type requestType)
    {
        var bindingBox = StreamDispatchBindings.GetOrAdd(
            requestType,
            typeof(TResponse),
            CreateRegisteredStreamDispatchBindingBox<TResponse>);
        return bindingBox.Get<TResponse>();
    }

    private static StreamDispatchBindingBox CreateRegisteredStreamDispatchBindingBox<TResponse>(
        Type requestType,
        Type responseType)
    {
        if (responseType != typeof(TResponse))
        {
            throw new InvalidOperationException(
                $"Stream dispatch binding cache expected response type {typeof(TResponse).FullName}, but received {responseType.FullName}.");
        }

        if (GeneratedStreamInvokers.TryGetValue(requestType, responseType, out var metadata) &&
            metadata is not null)
        {
            return (StreamDispatchBindingBox)metadata.BindingBoxFactory(metadata.HandlerType, metadata.Invoker);
        }

        if (TypedStreamBindingFactories.TryGetValue(requestType, responseType, out var factory) &&
            factory is not null)
        {
            return factory();
        }

        throw new InvalidOperationException(
            $"No AOT-safe CQRS stream dispatch binding is registered for {requestType.FullName} -> {responseType.FullName}. " +
            "Register handlers via AddCqrsHandlers(ICqrsHandlerRegistry) or AddCqrsStreamRequestHandler<TRequest, TResponse, THandler>(), " +
            "or dispatch through ICqrsTypedRuntime.CreateStream<TRequest, TResponse>().");
    }

    /// <summary>
    ///     尝试从已注册的 generated stream invoker 元数据中获取指定流式请求/响应类型对的强类型描述符。
    /// </summary>
    private static StreamInvokerDescriptor<TResponse>? TryGetGeneratedStreamInvokerDescriptor<TResponse>(Type requestType)
    {
        return GeneratedStreamInvokers.TryGetValue(requestType, typeof(TResponse), out var metadata) &&
               metadata is not null
            ? CreateStreamInvokerDescriptor<TResponse>(requestType, metadata)
            : null;
    }

    private static StreamInvokerDescriptor<TResponse> CreateStreamInvokerDescriptor<TResponse>(
        Type requestType,
        GeneratedStreamInvokerMetadata descriptor)
    {
        if (descriptor.Invoker is not Func<object, object, CancellationToken, IAsyncEnumerable<TResponse>> typedInvoker)
        {
            throw new InvalidOperationException(
                $"Generated CQRS stream invoker has an incompatible response type for {requestType.FullName}.");
        }

        return new StreamInvokerDescriptor<TResponse>(descriptor.HandlerType, typedInvoker.Invoke);
    }

    /// <summary>
    ///     为当前通知发布调用创建发布上下文，把处理器集合与执行入口收敛到同一对象。
    /// </summary>
    private static NotificationPublishContext<TNotification> CreateNotificationPublishContext<TNotification>(
        TNotification notification,
        IReadOnlyList<object> handlers,
        NotificationInvoker invoker)
        where TNotification : INotification
    {
        return new DelegatingNotificationPublishContext<TNotification, NotificationDispatchState>(
            notification,
            handlers,
            new NotificationDispatchState(invoker),
            static (handler, currentNotification, state, currentCancellationToken) =>
                InvokePublishedNotificationHandlerAsync(handler, currentNotification, state, currentCancellationToken));
    }

    /// <summary>
    ///     执行通知发布器选中的单个处理器。
    /// </summary>
    private static ValueTask InvokePublishedNotificationHandlerAsync<TNotification>(
        object handler,
        TNotification notification,
        NotificationDispatchState state,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        return state.Invoker(handler, notification!, cancellationToken);
    }

    /// <summary>
    ///     执行已强类型化的请求处理器调用。
    /// </summary>
    private static ValueTask<TResponse> InvokeRequestHandlerAsync<TRequest, TResponse>(
        object handler,
        object request,
        CancellationToken cancellationToken)
        where TRequest : IRequest<TResponse>
    {
        var typedHandler = (IRequestHandler<TRequest, TResponse>)handler;
        var typedRequest = (TRequest)request;
        return typedHandler.Handle(typedRequest, cancellationToken);
    }

    /// <summary>
    ///     执行指定行为数量的强类型 request pipeline executor。
    ///     该入口本身是缓存的固定 executor 形状；每次分发只绑定当前 handler 与 behaviors 实例。
    /// </summary>
    private static ValueTask<TResponse> InvokeRequestPipelineExecutorAsync<TRequest, TResponse>(
        object handler,
        IReadOnlyList<object> behaviors,
        RequestInvoker<TResponse> requestInvoker,
        object request,
        CancellationToken cancellationToken)
        where TRequest : IRequest<TResponse>
    {
        switch (behaviors.Count)
        {
            case 0:
                return requestInvoker(handler, request, cancellationToken);
            case 1:
                var singleTerminal = new TerminalRequestStep<TRequest, TResponse>(handler, requestInvoker);
                return ((IPipelineBehavior<TRequest, TResponse>)behaviors[0])
                    .Handle((TRequest)request, singleTerminal.InvokeAsync, cancellationToken);
            case 2:
                var chain2 = new RequestPipelineChain2<TRequest, TResponse>(
                    handler,
                    requestInvoker,
                    (IPipelineBehavior<TRequest, TResponse>)behaviors[1]);
                return ((IPipelineBehavior<TRequest, TResponse>)behaviors[0])
                    .Handle((TRequest)request, chain2.Invoke1, cancellationToken);
            case 3:
                var chain3 = new RequestPipelineChain3<TRequest, TResponse>(
                    handler,
                    requestInvoker,
                    (IPipelineBehavior<TRequest, TResponse>)behaviors[1],
                    (IPipelineBehavior<TRequest, TResponse>)behaviors[2]);
                return ((IPipelineBehavior<TRequest, TResponse>)behaviors[0])
                    .Handle((TRequest)request, chain3.Invoke1, cancellationToken);
            case 4:
                var chain4 = new RequestPipelineChain4<TRequest, TResponse>(
                    handler,
                    requestInvoker,
                    (IPipelineBehavior<TRequest, TResponse>)behaviors[1],
                    (IPipelineBehavior<TRequest, TResponse>)behaviors[2],
                    (IPipelineBehavior<TRequest, TResponse>)behaviors[3]);
                return ((IPipelineBehavior<TRequest, TResponse>)behaviors[0])
                    .Handle((TRequest)request, chain4.Invoke1, cancellationToken);
            default:
                var terminal = new TerminalRequestStep<TRequest, TResponse>(handler, requestInvoker);
                MessageHandlerDelegate<TRequest, TResponse> next = terminal.InvokeAsync;
                for (var i = behaviors.Count - 1; i >= 1; i--)
                {
                    next = new RequestPipelineStep<TRequest, TResponse>(
                        (IPipelineBehavior<TRequest, TResponse>)behaviors[i],
                        next).InvokeAsync;
                }

                return ((IPipelineBehavior<TRequest, TResponse>)behaviors[0])
                    .Handle((TRequest)request, next, cancellationToken);
        }
    }

    /// <summary>
    ///     执行已强类型化的通知处理器调用。
    /// </summary>
    private static ValueTask InvokeNotificationHandlerAsync<TNotification>(
        object handler,
        object notification,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        var typedHandler = (INotificationHandler<TNotification>)handler;
        var typedNotification = (TNotification)notification;
        return typedHandler.Handle(typedNotification, cancellationToken);
    }

    /// <summary>
    ///     执行已强类型化的流式处理器调用。
    /// </summary>
    private static IAsyncEnumerable<TResponse> InvokeStreamHandler<TRequest, TResponse>(
        object handler,
        object request,
        CancellationToken cancellationToken)
        where TRequest : IStreamRequest<TResponse>
    {
        var typedHandler = (IStreamRequestHandler<TRequest, TResponse>)handler;
        var typedRequest = (TRequest)request;
        return typedHandler.Handle(typedRequest, cancellationToken);
    }

    /// <summary>
    ///     执行指定行为数量的强类型 stream pipeline executor。
    ///     该入口本身是缓存的固定 executor 形状；每次建流只绑定当前 handler 与 behaviors 实例。
    /// </summary>
    private static IAsyncEnumerable<TResponse> InvokeStreamPipelineExecutor<TRequest, TResponse>(
        object handler,
        IReadOnlyList<object> behaviors,
        StreamInvoker<TResponse> streamInvoker,
        object request,
        CancellationToken cancellationToken)
        where TRequest : IStreamRequest<TResponse>
    {
        switch (behaviors.Count)
        {
            case 0:
                return streamInvoker(handler, request, cancellationToken);
            case 1:
                var singleTerminal = new TerminalStreamStep<TRequest, TResponse>(handler, streamInvoker);
                return ((IStreamPipelineBehavior<TRequest, TResponse>)behaviors[0])
                    .Handle((TRequest)request, singleTerminal.Invoke, cancellationToken);
            case 2:
                var chain2 = new StreamPipelineChain2<TRequest, TResponse>(
                    handler,
                    streamInvoker,
                    (IStreamPipelineBehavior<TRequest, TResponse>)behaviors[1]);
                return ((IStreamPipelineBehavior<TRequest, TResponse>)behaviors[0])
                    .Handle((TRequest)request, chain2.Invoke1, cancellationToken);
            case 3:
                var chain3 = new StreamPipelineChain3<TRequest, TResponse>(
                    handler,
                    streamInvoker,
                    (IStreamPipelineBehavior<TRequest, TResponse>)behaviors[1],
                    (IStreamPipelineBehavior<TRequest, TResponse>)behaviors[2]);
                return ((IStreamPipelineBehavior<TRequest, TResponse>)behaviors[0])
                    .Handle((TRequest)request, chain3.Invoke1, cancellationToken);
            case 4:
                var chain4 = new StreamPipelineChain4<TRequest, TResponse>(
                    handler,
                    streamInvoker,
                    (IStreamPipelineBehavior<TRequest, TResponse>)behaviors[1],
                    (IStreamPipelineBehavior<TRequest, TResponse>)behaviors[2],
                    (IStreamPipelineBehavior<TRequest, TResponse>)behaviors[3]);
                return ((IStreamPipelineBehavior<TRequest, TResponse>)behaviors[0])
                    .Handle((TRequest)request, chain4.Invoke1, cancellationToken);
            default:
                var terminal = new TerminalStreamStep<TRequest, TResponse>(handler, streamInvoker);
                StreamMessageHandlerDelegate<TRequest, TResponse> next = terminal.Invoke;
                for (var i = behaviors.Count - 1; i >= 1; i--)
                {
                    next = new StreamPipelineStep<TRequest, TResponse>(
                        (IStreamPipelineBehavior<TRequest, TResponse>)behaviors[i],
                        next).Invoke;
                }

                return ((IStreamPipelineBehavior<TRequest, TResponse>)behaviors[0])
                    .Handle((TRequest)request, next, cancellationToken);
        }
    }

    private delegate ValueTask<TResponse> RequestInvoker<TResponse>(
        object handler,
        object request,
        CancellationToken cancellationToken);

    private delegate ValueTask<TResponse> RequestPipelineInvoker<TResponse>(
        object handler,
        IReadOnlyList<object> behaviors,
        RequestInvoker<TResponse> requestInvoker,
        object request,
        CancellationToken cancellationToken);

    private delegate ValueTask NotificationInvoker(object handler, object notification,
        CancellationToken cancellationToken);

    private delegate IAsyncEnumerable<TResponse> StreamInvoker<TResponse>(
        object handler,
        object request,
        CancellationToken cancellationToken);

    private delegate IAsyncEnumerable<TResponse> StreamPipelineInvoker<TResponse>(
        object handler,
        IReadOnlyList<object> behaviors,
        StreamInvoker<TResponse> streamInvoker,
        object request,
        CancellationToken cancellationToken);

    /// <summary>
    ///     为指定请求/响应类型与固定行为数量创建 pipeline executor。
    ///     行为数量用于表达缓存形状，实际分发仍会消费本次容器解析出的 handler 与 behaviors 实例。
    /// </summary>
    private static RequestPipelineExecutor<TResponse> CreateRequestPipelineExecutor<TResponse>(
        int behaviorCount,
        RequestPipelineInvoker<TResponse> invoker)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(behaviorCount);
        return new RequestPipelineExecutor<TResponse>(behaviorCount, invoker);
    }

    /// <summary>
    ///     为指定流式请求/响应类型与固定行为数量创建 pipeline executor。
    ///     行为数量用于表达缓存形状，实际建流仍会消费本次容器解析出的 handler 与 behaviors 实例。
    /// </summary>
    private static StreamPipelineExecutor<TResponse> CreateStreamPipelineExecutor<TResponse>(
        int behaviorCount,
        StreamPipelineInvoker<TResponse> invoker)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(behaviorCount);
        return new StreamPipelineExecutor<TResponse>(behaviorCount, invoker);
    }

    /// <summary>
    ///     供 registrar 在 generated registry 激活后登记 request invoker 元数据。
    /// </summary>
    internal static void RegisterGeneratedRequestInvokerDescriptor(
        Type requestType,
        Type responseType,
        CqrsRequestInvokerDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(requestType);
        ArgumentNullException.ThrowIfNull(responseType);
        ArgumentNullException.ThrowIfNull(descriptor);

        if (IsCollectibleInvoker(descriptor.HandlerType, descriptor.InvokerMethod, descriptor.Invoker))
        {
            descriptor.RegisterTypedBinding();
            return;
        }

        _ = GeneratedRequestInvokers.GetOrAdd(
            requestType,
            responseType,
            (_, _) => new GeneratedRequestInvokerMetadata(
                descriptor.HandlerType,
                descriptor.InterfaceHandlerType,
                descriptor.InvokerMethod,
                descriptor.Invoker,
                descriptor.BindingBoxFactory));
    }

    /// <summary>
    ///     供 registrar 在 generated registry 激活后登记 stream invoker 元数据。
    /// </summary>
    internal static void RegisterGeneratedStreamInvokerDescriptor(
        Type requestType,
        Type responseType,
        CqrsStreamInvokerDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(requestType);
        ArgumentNullException.ThrowIfNull(responseType);
        ArgumentNullException.ThrowIfNull(descriptor);

        if (IsCollectibleInvoker(descriptor.HandlerType, descriptor.InvokerMethod, descriptor.Invoker))
        {
            descriptor.RegisterTypedBinding();
            return;
        }

        _ = GeneratedStreamInvokers.GetOrAdd(
            requestType,
            responseType,
            (_, _) => new GeneratedStreamInvokerMetadata(
                descriptor.HandlerType,
                descriptor.InterfaceHandlerType,
                descriptor.InvokerMethod,
                descriptor.Invoker,
                descriptor.BindingBoxFactory));
    }

    /// <summary>
    ///     供 registrar 在 generated registry 激活后登记 notification invoker 元数据。
    /// </summary>
    internal static void RegisterGeneratedNotificationInvokerDescriptor(
        Type notificationType,
        CqrsNotificationInvokerDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(notificationType);
        ArgumentNullException.ThrowIfNull(descriptor);

        // Skip global caching of the generated invoker delegate when it originates from a collectible assembly so a
        // shared non-collectible notification type key never pins a plugin AssemblyLoadContext; instead register the
        // unload-safe typed binding factory referencing only TNotification.
        if (IsCollectibleType(notificationType) ||
            IsCollectibleInvoker(descriptor.HandlerType, descriptor.InvokerMethod, descriptor.Invoker))
        {
            descriptor.RegisterTypedBinding();
            return;
        }

        _ = GeneratedNotificationInvokers.GetOrAdd(
            notificationType,
            state: (descriptor.HandlerType, descriptor.EnumerableHandlerType, descriptor.InvokerMethod, descriptor.Invoker, descriptor.IsDirectHandlerInvocation),
            static (_, metadata) => new GeneratedNotificationInvokerMetadata(
                metadata.HandlerType,
                metadata.EnumerableHandlerType,
                metadata.InvokerMethod,
                metadata.Invoker,
                metadata.IsDirectHandlerInvocation));
    }

    private static bool IsCollectibleInvoker(Type handlerType, MethodInfo invokerMethod, Delegate? invoker)
    {
        if (IsCollectibleType(handlerType))
            return true;

        if (invokerMethod.DeclaringType is { } declaringType && IsCollectibleType(declaringType))
            return true;

        if (invoker?.Target is { } target && IsCollectibleType(target.GetType()))
            return true;

        return false;
    }
}
