// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Notification;

namespace GFramework.Cqrs.Internal;

/// <summary>
///     承载 CQRS 分发绑定构建、调用描述符注册与管道工厂逻辑。
/// </summary>
internal sealed partial class CqrsDispatcher
{
    private const string PolymorphicFallbackJustification =
        "Polymorphic runtime-type dispatch on ICqrsRuntime constructs closed generic bindings only as a fallback when callers do not use the AOT-safe ICqrsTypedRuntime or source-generated mediator APIs.";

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
    ///     基于编译期泛型参数直接构造请求 dispatch binding，避免调用 <see cref="Type.MakeGenericType" /> 与 <see cref="MethodInfo.MakeGenericMethod" />。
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
                typeof(IPipelineBehavior<TRequest, TResponse>),
                typeof(IEnumerable<IPipelineBehavior<TRequest, TResponse>>),
                resolvedGeneratedDescriptor.Invoker,
                InvokeRequestPipelineExecutorAsync<TRequest, TResponse>,
                hasGeneratedInvoker: true);
        }

        return new RequestDispatchBinding<TResponse>(
            typeof(IRequestHandler<TRequest, TResponse>),
            typeof(IPipelineBehavior<TRequest, TResponse>),
            typeof(IEnumerable<IPipelineBehavior<TRequest, TResponse>>),
            InvokeRequestHandlerAsync<TRequest, TResponse>,
            InvokeRequestPipelineExecutorAsync<TRequest, TResponse>);
    }

    /// <summary>
    ///     为指定请求类型构造完整分发绑定，把服务类型与强类型调用委托一次性收敛到同一缓存项。
    /// </summary>
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = PolymorphicFallbackJustification)]
    private static RequestDispatchBinding<TResponse> CreateRequestDispatchBinding<TResponse>(Type requestType)
    {
        var behaviorType = typeof(IPipelineBehavior<,>).MakeGenericType(requestType, typeof(TResponse));
        var enumerableBehaviorType = MakeClosedEnumerableType(behaviorType);
        var generatedDescriptor = TryGetGeneratedRequestInvokerDescriptor<TResponse>(requestType);
        if (generatedDescriptor is not null)
        {
            var resolvedGeneratedDescriptor = generatedDescriptor.Value;
            return new RequestDispatchBinding<TResponse>(
                resolvedGeneratedDescriptor.HandlerType,
                behaviorType,
                enumerableBehaviorType,
                resolvedGeneratedDescriptor.Invoker,
                pipelineInvoker: null,
                requestType: requestType,
                hasGeneratedInvoker: true);
        }

        return new RequestDispatchBinding<TResponse>(
            typeof(IRequestHandler<,>).MakeGenericType(requestType, typeof(TResponse)),
            behaviorType,
            enumerableBehaviorType,
            CreateRequestInvoker<TResponse>(requestType),
            pipelineInvoker: null,
            requestType: requestType);
    }

    /// <summary>
    ///     获取指定请求/响应类型对的 dispatch binding；若缓存未命中则按当前加载状态创建。
    /// </summary>
    private static RequestDispatchBinding<TResponse> GetRequestDispatchBinding<TResponse>(Type requestType)
    {
        var bindingBox = RequestDispatchBindings.GetOrAdd(
            requestType,
            typeof(TResponse),
            CreateRequestDispatchBindingBox<TResponse>);
        return bindingBox.Get<TResponse>();
    }

    /// <summary>
    ///     为弱键请求缓存创建强类型 binding 盒子，避免 value-type 响应走 object 结果桥接。
    /// </summary>
    private static RequestDispatchBindingBox<TResponse> CreateRequestDispatchBindingBox<TResponse>(
        Type requestType,
        Type responseType)
    {
        if (responseType != typeof(TResponse))
            throw new InvalidOperationException(
                $"Request dispatch binding cache expected response type {typeof(TResponse).FullName}, but received {responseType.FullName}.");

        return RequestDispatchBindingBox.Create(CreateRequestDispatchBinding<TResponse>(requestType));
    }

    /// <summary>
    ///     尝试从容器已注册的 generated request invoker provider 中获取指定请求/响应类型对的元数据。
    /// </summary>
    /// <typeparam name="TResponse">当前请求响应类型。</typeparam>
    /// <param name="requestType">请求运行时类型。</param>
    /// <returns>命中时返回强类型化后的描述符；否则返回 <see langword="null" />。</returns>
    private static RequestInvokerDescriptor<TResponse>? TryGetGeneratedRequestInvokerDescriptor<TResponse>(Type requestType)
    {
        return GeneratedRequestInvokers.TryGetValue(requestType, typeof(TResponse), out var metadata) &&
               metadata is not null
            ? CreateRequestInvokerDescriptor<TResponse>(requestType, metadata)
            : null;
    }

    /// <summary>
    ///     把 provider 返回的弱类型描述符转换为 dispatcher 内部使用的强类型 request invoker 描述符。
    /// </summary>
    /// <typeparam name="TResponse">当前请求响应类型。</typeparam>
    /// <param name="requestType">请求运行时类型。</param>
    /// <param name="descriptor">provider 返回的弱类型描述符。</param>
    /// <returns>可直接用于创建 request dispatch binding 的强类型描述符。</returns>
    /// <exception cref="InvalidOperationException">当 provider 返回的委托签名与当前请求/响应类型对不匹配时抛出。</exception>
    private static RequestInvokerDescriptor<TResponse> CreateRequestInvokerDescriptor<TResponse>(
        Type requestType,
        GeneratedRequestInvokerMetadata descriptor)
    {
        if (descriptor.Invoker is { } compiled)
        {
            if (compiled is not Func<object, object, CancellationToken, ValueTask<TResponse>> typedInvoker)
                throw new InvalidOperationException(
                    $"Generated CQRS request invoker has an incompatible response type for {requestType.FullName}.");
            return new RequestInvokerDescriptor<TResponse>(descriptor.HandlerType, typedInvoker.Invoke);
        }

        if (!descriptor.InvokerMethod.IsStatic)
        {
            throw new InvalidOperationException(
                $"Generated CQRS request invoker provider returned a non-static invoker method for request type {requestType.FullName} and response type {typeof(TResponse).FullName}.");
        }

        try
        {
            if (Delegate.CreateDelegate(typeof(RequestInvoker<TResponse>), descriptor.InvokerMethod) is not
                RequestInvoker<TResponse> invoker)
            {
                throw new InvalidOperationException(
                    $"Generated CQRS request invoker provider returned an incompatible invoker for request type {requestType.FullName} and response type {typeof(TResponse).FullName}.");
            }

            return new RequestInvokerDescriptor<TResponse>(descriptor.HandlerType, invoker);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidOperationException(
                $"Generated CQRS request invoker provider returned an incompatible invoker for request type {requestType.FullName} and response type {typeof(TResponse).FullName}.",
                exception);
        }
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
            var enumerableType = resolved.HandlerType == typeof(INotificationHandler<TNotification>)
                ? typeof(IEnumerable<INotificationHandler<TNotification>>)
                : MakeClosedEnumerableType(resolved.HandlerType);
            return new NotificationDispatchBinding(
                resolved.HandlerType,
                enumerableType,
                resolved.Invoker);
        }

        return new NotificationDispatchBinding(
            typeof(INotificationHandler<TNotification>),
            typeof(IEnumerable<INotificationHandler<TNotification>>),
            InvokeNotificationHandlerAsync<TNotification>);
    }

    /// <summary>
    ///     为指定通知类型构造完整分发绑定，把服务类型与调用委托聚合到同一缓存项。
    /// </summary>
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = PolymorphicFallbackJustification)]
    private static NotificationDispatchBinding CreateNotificationDispatchBinding(Type notificationType)
    {
        var generatedDescriptor = TryGetGeneratedNotificationInvokerDescriptor(notificationType);
        if (generatedDescriptor is not null)
        {
            return new NotificationDispatchBinding(
                generatedDescriptor.Value.HandlerType,
                MakeClosedEnumerableType(generatedDescriptor.Value.HandlerType),
                generatedDescriptor.Value.Invoker);
        }

        var handlerType = typeof(INotificationHandler<>).MakeGenericType(notificationType);
        return new NotificationDispatchBinding(
            handlerType,
            MakeClosedEnumerableType(handlerType),
            CreateNotificationInvoker(notificationType));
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
        if (descriptor.Invoker is { } compiled)
        {
            if (compiled is not Func<object, object, CancellationToken, ValueTask> typedInvoker)
            {
                throw new InvalidOperationException(
                    $"Generated CQRS notification invoker has an incompatible signature for {notificationType.FullName}.");
            }

            return new NotificationInvokerDescriptor(
                descriptor.HandlerType,
                typedInvoker.Invoke,
                descriptor.IsDirectHandlerInvocation);
        }

        if (!descriptor.InvokerMethod.IsStatic)
        {
            throw new InvalidOperationException(
                $"Generated CQRS notification invoker provider returned a non-static invoker method for notification type {notificationType.FullName}.");
        }

        try
        {
            if (Delegate.CreateDelegate(typeof(NotificationInvoker), descriptor.InvokerMethod) is not
                NotificationInvoker invoker)
            {
                throw new InvalidOperationException(
                    $"Generated CQRS notification invoker provider returned an incompatible invoker for notification type {notificationType.FullName}.");
            }

            return new NotificationInvokerDescriptor(
                descriptor.HandlerType,
                invoker,
                descriptor.IsDirectHandlerInvocation);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidOperationException(
                $"Generated CQRS notification invoker provider returned an incompatible invoker for notification type {notificationType.FullName}.",
                exception);
        }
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
    ///     基于编译期泛型参数直接构造流式请求 dispatch binding，避免调用 <see cref="Type.MakeGenericType" /> 与 <see cref="MethodInfo.MakeGenericMethod" />。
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
                typeof(IStreamPipelineBehavior<TRequest, TResponse>),
                typeof(IEnumerable<IStreamPipelineBehavior<TRequest, TResponse>>),
                resolvedGeneratedDescriptor.Invoker,
                InvokeStreamPipelineExecutor<TRequest, TResponse>,
                hasGeneratedInvoker: true);
        }

        return new StreamDispatchBinding<TResponse>(
            typeof(IStreamRequestHandler<TRequest, TResponse>),
            typeof(IStreamPipelineBehavior<TRequest, TResponse>),
            typeof(IEnumerable<IStreamPipelineBehavior<TRequest, TResponse>>),
            InvokeStreamHandler<TRequest, TResponse>,
            InvokeStreamPipelineExecutor<TRequest, TResponse>);
    }

    /// <summary>
    ///     为指定流式请求类型构造完整分发绑定，把服务类型与调用委托聚合到同一缓存项。
    /// </summary>
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = PolymorphicFallbackJustification)]
    private static StreamDispatchBinding<TResponse> CreateStreamDispatchBinding<TResponse>(Type requestType)
    {
        var behaviorType = typeof(IStreamPipelineBehavior<,>).MakeGenericType(requestType, typeof(TResponse));
        var enumerableBehaviorType = MakeClosedEnumerableType(behaviorType);
        var generatedDescriptor = TryGetGeneratedStreamInvokerDescriptor<TResponse>(requestType);
        if (generatedDescriptor is not null)
        {
            var resolvedGeneratedDescriptor = generatedDescriptor.Value;
            return new StreamDispatchBinding<TResponse>(
                resolvedGeneratedDescriptor.HandlerType,
                behaviorType,
                enumerableBehaviorType,
                resolvedGeneratedDescriptor.Invoker,
                pipelineInvoker: null,
                requestType: requestType,
                hasGeneratedInvoker: true);
        }

        return new StreamDispatchBinding<TResponse>(
            typeof(IStreamRequestHandler<,>).MakeGenericType(requestType, typeof(TResponse)),
            behaviorType,
            enumerableBehaviorType,
            CreateStreamInvoker<TResponse>(requestType),
            pipelineInvoker: null,
            requestType: requestType);
    }

    /// <summary>
    ///     获取指定流式请求/响应类型对的 dispatch binding；若缓存未命中则按当前加载状态创建。
    /// </summary>
    /// <typeparam name="TResponse">流式响应元素类型。</typeparam>
    /// <param name="requestType">流式请求运行时类型。</param>
    /// <returns>当前请求/响应类型对对应的强类型 stream dispatch binding。</returns>
    private static StreamDispatchBinding<TResponse> GetStreamDispatchBinding<TResponse>(Type requestType)
    {
        var bindingBox = StreamDispatchBindings.GetOrAdd(
            requestType,
            typeof(TResponse),
            CreateStreamDispatchBindingBox<TResponse>);
        return bindingBox.Get<TResponse>();
    }

    /// <summary>
    ///     为弱键流式请求缓存创建强类型 binding 盒子，避免响应元素走 object 结果桥接。
    /// </summary>
    /// <typeparam name="TResponse">流式响应元素类型。</typeparam>
    /// <param name="requestType">流式请求运行时类型。</param>
    /// <param name="responseType">缓存命中的响应运行时类型。</param>
    /// <returns>可放入弱键缓存的强类型 binding 盒子。</returns>
    private static StreamDispatchBindingBox<TResponse> CreateStreamDispatchBindingBox<TResponse>(
        Type requestType,
        Type responseType)
    {
        if (responseType != typeof(TResponse))
        {
            throw new InvalidOperationException(
                $"Stream dispatch binding cache expected response type {typeof(TResponse).FullName}, but received {responseType.FullName}.");
        }

        return StreamDispatchBindingBox.Create(CreateStreamDispatchBinding<TResponse>(requestType));
    }

    /// <summary>
    ///     尝试从容器已注册的 generated stream invoker provider 中获取指定流式请求/响应类型对的元数据。
    /// </summary>
    /// <typeparam name="TResponse">流式响应元素类型。</typeparam>
    /// <param name="requestType">流式请求运行时类型。</param>
    /// <returns>命中时返回强类型化后的描述符；否则返回 <see langword="null" />。</returns>
    private static StreamInvokerDescriptor<TResponse>? TryGetGeneratedStreamInvokerDescriptor<TResponse>(Type requestType)
    {
        return GeneratedStreamInvokers.TryGetValue(requestType, typeof(TResponse), out var metadata) &&
               metadata is not null
            ? CreateStreamInvokerDescriptor<TResponse>(requestType, metadata)
            : null;
    }

    /// <summary>
    ///     把 provider 返回的弱类型描述符转换为 dispatcher 内部使用的 stream invoker 描述符。
    /// </summary>
    /// <typeparam name="TResponse">流式响应元素类型。</typeparam>
    /// <param name="requestType">流式请求运行时类型。</param>
    /// <param name="descriptor">provider 返回的弱类型描述符。</param>
    /// <returns>可直接用于创建 stream dispatch binding 的描述符。</returns>
    /// <exception cref="InvalidOperationException">当 provider 返回的委托签名与当前流式请求/响应类型对不匹配时抛出。</exception>
    private static StreamInvokerDescriptor<TResponse> CreateStreamInvokerDescriptor<TResponse>(
        Type requestType,
        GeneratedStreamInvokerMetadata descriptor)
    {
        if (descriptor.Invoker is { } compiled)
        {
            if (compiled is not Func<object, object, CancellationToken, IAsyncEnumerable<TResponse>> typedInvoker)
                throw new InvalidOperationException(
                    $"Generated CQRS stream invoker has an incompatible response type for {requestType.FullName}.");
            return new StreamInvokerDescriptor<TResponse>(descriptor.HandlerType, typedInvoker.Invoke);
        }

        if (!descriptor.InvokerMethod.IsStatic)
        {
            throw new InvalidOperationException(
                $"Generated CQRS stream invoker provider returned a non-static invoker method for request type {requestType.FullName} and response type {typeof(TResponse).FullName}.");
        }

        try
        {
            if (Delegate.CreateDelegate(typeof(WeakStreamInvoker), descriptor.InvokerMethod) is not
                WeakStreamInvoker weakInvoker)
            {
                throw new InvalidOperationException(
                    $"Generated CQRS stream invoker provider returned an incompatible invoker for request type {requestType.FullName} and response type {typeof(TResponse).FullName}.");
            }

            // generated stream descriptor 的公开契约仍以 object 返回值暴露异步流；
            // 这里在 binding 创建时只做一次适配，把后续 CreateStream 热路径保持为强类型调用。
            var adapter = new GeneratedStreamInvokerAdapter<TResponse>(weakInvoker);
            IAsyncEnumerable<TResponse> invoker(object handler, object request, CancellationToken cancellationToken) =>
                adapter.Invoke(handler, request, cancellationToken);
            return new StreamInvokerDescriptor<TResponse>(descriptor.HandlerType, invoker);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidOperationException(
                $"Generated CQRS stream invoker provider returned an incompatible invoker for request type {requestType.FullName} and response type {typeof(TResponse).FullName}.",
                exception);
        }
    }

    /// <summary>
    ///     为多态回退路径构造闭合的 <see cref="IEnumerable{T}" /> 服务类型。
    /// </summary>
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = PolymorphicFallbackJustification)]
    private static Type MakeClosedEnumerableType(Type elementType) => typeof(IEnumerable<>).MakeGenericType(elementType);

    /// <summary>
    ///     生成请求处理器调用委托，避免每次发送都重复反射。
    /// </summary>
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = PolymorphicFallbackJustification)]
    [UnconditionalSuppressMessage("Trimming", "IL2060:MakeGenericMethod", Justification = PolymorphicFallbackJustification)]
    private static RequestInvoker<TResponse> CreateRequestInvoker<TResponse>(Type requestType)
    {
        var method = RequestHandlerInvokerMethodDefinition
            .MakeGenericMethod(requestType, typeof(TResponse));
        return (RequestInvoker<TResponse>)Delegate.CreateDelegate(typeof(RequestInvoker<TResponse>), method);
    }

    /// <summary>
    ///     生成通知处理器调用委托，避免每次发布都重复反射。
    /// </summary>
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = PolymorphicFallbackJustification)]
    [UnconditionalSuppressMessage("Trimming", "IL2060:MakeGenericMethod", Justification = PolymorphicFallbackJustification)]
    private static NotificationInvoker CreateNotificationInvoker(Type notificationType)
    {
        var method = NotificationHandlerInvokerMethodDefinition
            .MakeGenericMethod(notificationType);
        return (NotificationInvoker)Delegate.CreateDelegate(typeof(NotificationInvoker), method);
    }

    /// <summary>
    ///     为当前通知发布调用创建发布上下文，把处理器集合与执行入口收敛到同一对象。
    /// </summary>
    /// <typeparam name="TNotification">通知类型。</typeparam>
    /// <param name="notification">当前通知。</param>
    /// <param name="handlers">当前发布调用已解析到的处理器集合。</param>
    /// <param name="invoker">执行单个通知处理器时复用的强类型调用委托。</param>
    /// <returns>供通知发布器消费的执行上下文。</returns>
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
    ///     执行通知发布器选中的单个处理器，并在调用前注入当前分发上下文。
    /// </summary>
    /// <typeparam name="TNotification">通知类型。</typeparam>
    /// <param name="handler">要执行的处理器实例。</param>
    /// <param name="notification">当前通知。</param>
    /// <param name="state">当前处理器执行所需的 dispatcher 状态。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示当前处理器执行完成的值任务。</returns>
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
    ///     生成流式处理器调用委托，避免每次创建流都重复反射。
    /// </summary>
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = PolymorphicFallbackJustification)]
    [UnconditionalSuppressMessage("Trimming", "IL2060:MakeGenericMethod", Justification = PolymorphicFallbackJustification)]
    private static StreamInvoker<TResponse> CreateStreamInvoker<TResponse>(Type requestType)
    {
        var method = StreamHandlerInvokerMethodDefinition
            .MakeGenericMethod(requestType, typeof(TResponse));
        return (StreamInvoker<TResponse>)Delegate.CreateDelegate(typeof(StreamInvoker<TResponse>), method);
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

    private delegate object WeakStreamInvoker(object handler, object request, CancellationToken cancellationToken);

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
    ///     为指定请求/响应类型创建可跨多个 behaviorCount 复用的 typed pipeline invoker。
    /// </summary>
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = PolymorphicFallbackJustification)]
    [UnconditionalSuppressMessage("Trimming", "IL2060:MakeGenericMethod", Justification = PolymorphicFallbackJustification)]
    private static RequestPipelineInvoker<TResponse> CreateRequestPipelineInvoker<TResponse>(Type requestType)
    {
        var method = RequestPipelineInvokerMethodDefinition
            .MakeGenericMethod(requestType, typeof(TResponse));
        return (RequestPipelineInvoker<TResponse>)Delegate.CreateDelegate(
            typeof(RequestPipelineInvoker<TResponse>),
            method);
    }

    /// <summary>
    ///     为指定流式请求类型创建可跨多个 behaviorCount 复用的 typed pipeline invoker。
    /// </summary>
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = PolymorphicFallbackJustification)]
    [UnconditionalSuppressMessage("Trimming", "IL2060:MakeGenericMethod", Justification = PolymorphicFallbackJustification)]
    private static StreamPipelineInvoker<TResponse> CreateStreamPipelineInvoker<TResponse>(Type requestType)
    {
        var method = StreamPipelineInvokerMethodDefinition
            .MakeGenericMethod(requestType, typeof(TResponse));
        return (StreamPipelineInvoker<TResponse>)Delegate.CreateDelegate(
            typeof(StreamPipelineInvoker<TResponse>),
            method);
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
    /// <param name="requestType">请求运行时类型。</param>
    /// <param name="responseType">响应运行时类型。</param>
    /// <param name="descriptor">要登记的 generated request invoker 描述符。</param>
    internal static void RegisterGeneratedRequestInvokerDescriptor(
        Type requestType,
        Type responseType,
        CqrsRequestInvokerDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(requestType);
        ArgumentNullException.ThrowIfNull(responseType);
        ArgumentNullException.ThrowIfNull(descriptor);

        if (IsCollectibleInvoker(descriptor.HandlerType, descriptor.InvokerMethod, descriptor.Invoker))
            return;

        _ = GeneratedRequestInvokers.GetOrAdd(
            requestType,
            responseType,
            (_, _) => new GeneratedRequestInvokerMetadata(
                descriptor.HandlerType,
                descriptor.InvokerMethod,
                descriptor.Invoker));
    }

    /// <summary>
    ///     供 registrar 在 generated registry 激活后登记 stream invoker 元数据。
    /// </summary>
    /// <param name="requestType">流式请求运行时类型。</param>
    /// <param name="responseType">流式响应元素类型。</param>
    /// <param name="descriptor">要登记的 generated stream invoker 描述符。</param>
    internal static void RegisterGeneratedStreamInvokerDescriptor(
        Type requestType,
        Type responseType,
        CqrsStreamInvokerDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(requestType);
        ArgumentNullException.ThrowIfNull(responseType);
        ArgumentNullException.ThrowIfNull(descriptor);

        if (IsCollectibleInvoker(descriptor.HandlerType, descriptor.InvokerMethod, descriptor.Invoker))
            return;

        _ = GeneratedStreamInvokers.GetOrAdd(
            requestType,
            responseType,
            (_, _) => new GeneratedStreamInvokerMetadata(
                descriptor.HandlerType,
                descriptor.InvokerMethod,
                descriptor.Invoker));
    }

    /// <summary>
    ///     供 registrar 在 generated registry 激活后登记 notification invoker 元数据。
    /// </summary>
    /// <param name="notificationType">通知运行时类型。</param>
    /// <param name="descriptor">要登记的 generated notification invoker 描述符。</param>
    internal static void RegisterGeneratedNotificationInvokerDescriptor(
        Type notificationType,
        CqrsNotificationInvokerDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(notificationType);
        ArgumentNullException.ThrowIfNull(descriptor);

        // Skip global caching when the invoker originates from a collectible assembly so a
        // shared non-collectible notification type key never pins a plugin AssemblyLoadContext.
        if (IsCollectibleType(notificationType) ||
            IsCollectibleInvoker(descriptor.HandlerType, descriptor.InvokerMethod, descriptor.Invoker))
        {
            return;
        }

        _ = GeneratedNotificationInvokers.GetOrAdd(
            notificationType,
            state: (descriptor.HandlerType, descriptor.InvokerMethod, descriptor.Invoker, descriptor.IsDirectHandlerInvocation),
            static (_, metadata) => new GeneratedNotificationInvokerMetadata(
                metadata.HandlerType,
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
