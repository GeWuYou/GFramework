// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Notification;

namespace GFramework.Cqrs.Internal;

/// <summary>
///     GFramework 自有 CQRS 运行时分发器。
///     该类型基于标准 <see cref="IServiceProvider" /> 解析请求/通知/流式处理器与 pipeline 行为，
///     处理器和行为始终通过构造函数接收依赖，不执行可变上下文注入。
/// </summary>
/// <param name="provider">
///     承载 handler、behavior 与 notification publisher 注册的标准服务提供者。
///     runtime 单例由 provider 自身创建，因此其解析结果与调用方使用的 provider 一致。
/// </param>
/// <param name="logger">用于 runtime 诊断的日志器。</param>
/// <param name="notificationPublisher">可选的固定通知发布策略；缺省时在首次发布时按容器注册解析。</param>
internal sealed class CqrsDispatcher(
    IServiceProvider provider,
    ILogger logger,
    INotificationPublisher? notificationPublisher) : ICqrsRuntime
{
    // 实例级热路径缓存：默认 runtime 在 provider 构建后才解析，行为注册此后保持稳定。
    // 因此这里按 behavior service type 记住“当前 dispatcher 对应 provider 里是否存在该行为”，避免 0-pipeline steady-state
    // 每次 SendAsync 都重复询问容器。缓存值只反映当前 dispatcher 持有 provider 的注册可见性，不跨 runtime 共享。
    private readonly ConcurrentDictionary<Type, bool> _requestBehaviorPresenceCache = new();

    // 与 request 路径相同，stream 的 behavior 注册可见性在当前 dispatcher 生命周期内保持稳定。
    // 这里缓存 “CreateStream(...) 对应 behaviorType 是否存在注册”，避免零管道 stream 每次建流都重复询问容器。
    private readonly ConcurrentDictionary<Type, bool> _streamBehaviorPresenceCache = new();

    // 卸载安全的进程级缓存：当 generated registry 提供 request invoker 元数据时，
    // registrar 会按请求/响应类型对把它们写入这里；若类型被卸载，条目会自然失效。
    private static readonly WeakTypePairCache<GeneratedRequestInvokerMetadata>
        GeneratedRequestInvokers = new();

    // 卸载安全的进程级缓存：当 generated registry 提供 stream invoker 元数据时，
    // registrar 会按流式请求/响应类型对把它们写入这里；若类型被卸载，条目会自然失效。
    private static readonly WeakTypePairCache<GeneratedStreamInvokerMetadata>
        GeneratedStreamInvokers = new();

    // 卸载安全的进程级缓存：通知类型只以弱键语义保留。
    // 若插件/热重载程序集中的通知类型被卸载，对应分发绑定会自然失效，下次命中时再重新计算。
    private static readonly WeakKeyCache<Type, NotificationDispatchBinding>
        NotificationDispatchBindings = new();

    // 卸载安全的进程级缓存：流式请求/响应类型对命中后复用强类型 dispatch binding 盒子，
    // 避免 stream 响应元素在热路径上退化为 object 桥接，同时仍保持弱键卸载安全语义。
    private static readonly WeakTypePairCache<StreamDispatchBindingBox>
        StreamDispatchBindings = new();

    // 卸载安全的进程级缓存：请求/响应类型对命中后复用强类型 dispatch binding；
    // 若任一类型被回收，后续首次发送时会按当前加载状态重新生成。
    private static readonly WeakTypePairCache<RequestDispatchBindingBox>
        RequestDispatchBindings = new();

    // 静态类型缓存：避免解析通知发布器时每次反射构造 IEnumerable<INotificationPublisher>。
    private static readonly Type EnumerableNotificationPublisherType = typeof(IEnumerable<INotificationPublisher>);

    // 静态方法定义缓存：这些反射查找与消息类型无关，只需解析一次即可复用。
    private static readonly MethodInfo RequestHandlerInvokerMethodDefinition = typeof(CqrsDispatcher)
        .GetMethod(nameof(InvokeRequestHandlerAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static readonly MethodInfo RequestPipelineInvokerMethodDefinition = typeof(CqrsDispatcher)
        .GetMethod(nameof(InvokeRequestPipelineExecutorAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static readonly MethodInfo NotificationHandlerInvokerMethodDefinition = typeof(CqrsDispatcher)
        .GetMethod(nameof(InvokeNotificationHandlerAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static readonly MethodInfo StreamHandlerInvokerMethodDefinition = typeof(CqrsDispatcher)
        .GetMethod(nameof(InvokeStreamHandler), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static readonly MethodInfo StreamPipelineInvokerMethodDefinition = typeof(CqrsDispatcher)
        .GetMethod(nameof(InvokeStreamPipelineExecutor), BindingFlags.NonPublic | BindingFlags.Static)!;

    // runtime 单例在 provider 构建后才解析；此时通过实现类型注册的 notification publisher
    // 也已经物化，但显式传入实例的路径仍优先于容器解析，保持组合根可覆盖的语义。
    private readonly INotificationPublisher? _notificationPublisher = notificationPublisher;

    // provider 构建后 notification publisher 解析结果在当前 dispatcher 生命周期内保持稳定；
    // 因此首次 publish 后缓存最终策略实例，避免后续热路径重复查容器和重复分配默认 publisher。
    private INotificationPublisher? _resolvedNotificationPublisher;

    /// <summary>
    ///     发布通知到所有已注册处理器。
    /// </summary>
    /// <typeparam name="TNotification">通知类型。</typeparam>
    /// <param name="notification">通知对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public ValueTask PublishAsync<TNotification>(
        TNotification notification,
        CancellationToken cancellationToken = default)
        where TNotification : INotification
    {
        try
        {
            ArgumentNullException.ThrowIfNull(notification);

            var notificationType = notification.GetType();
            var dispatchBinding = NotificationDispatchBindings.GetOrAdd(
                notificationType,
                static cachedNotificationType => CreateNotificationDispatchBinding(cachedNotificationType));
            var handlers = ResolveServices(dispatchBinding.EnumerableHandlerType);

            if (handlers.Count == 0)
            {
                if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
                {
                    logger.LogDebug("No CQRS notification handler registered for {NotificationType}.", notificationType.FullName);
                }

                return ValueTask.CompletedTask;
            }

            var publisher = ResolveNotificationPublisher();
            if (publisher is SequentialNotificationPublisher)
            {
                return PublishSequentialAsync(notification, handlers, dispatchBinding.Invoker, cancellationToken);
            }

            var publishContext = CreateNotificationPublishContext(notification, handlers, dispatchBinding.Invoker);
            return publisher.PublishAsync(publishContext, cancellationToken);
        }
        catch (OperationCanceledException exception)
        {
            // 保留旧 async 实现对同步抛出取消异常的 canceled-ValueTask 语义，而不是退化为 faulted。
            var token = exception.CancellationToken.IsCancellationRequested
                ? exception.CancellationToken
                : cancellationToken.IsCancellationRequested
                    ? cancellationToken
                    : new CancellationToken(canceled: true);
            return ValueTask.FromCanceled(token);
        }
        catch (Exception exception)
        {
            // 保留旧 async 实现的 faulted-ValueTask 失败语义，同时为同步完成热路径省去状态机分配。
            return ValueTask.FromException(exception);
        }
    }

    /// <summary>
    ///     按顺序执行已解析通知处理器，在全部同步完成时保持零额外状态机与发布上下文分配。
    /// </summary>
    private static ValueTask PublishSequentialAsync<TNotification>(
        TNotification notification,
        IReadOnlyList<object> handlers,
        NotificationInvoker invoker,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        object notificationObject = notification;
        if (handlers is object[] handlerArray)
        {
            for (var i = 0; i < handlerArray.Length; i++)
            {
                var task = invoker(handlerArray[i], notificationObject, cancellationToken);
                if (!task.IsCompletedSuccessfully)
                {
                    return ContinuePublishSequentialAsync(
                        task,
                        notificationObject,
                        handlerArray,
                        invoker,
                        i + 1,
                        cancellationToken);
                }

#pragma warning disable MA0042 // Verified IsCompletedSuccessfully above; consumes synchronous IValueTaskSource without async state machine.
                task.GetAwaiter().GetResult();
#pragma warning restore MA0042
            }

            return ValueTask.CompletedTask;
        }

        for (var i = 0; i < handlers.Count; i++)
        {
            var task = invoker(handlers[i], notificationObject, cancellationToken);
            if (!task.IsCompletedSuccessfully)
            {
                return ContinuePublishSequentialAsync(
                    task,
                    notificationObject,
                    handlers,
                    invoker,
                    i + 1,
                    cancellationToken);
            }

#pragma warning disable MA0042 // Verified IsCompletedSuccessfully above; consumes synchronous IValueTaskSource without async state machine.
            task.GetAwaiter().GetResult();
#pragma warning restore MA0042
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    ///     当某个顺序通知处理器异步挂起时，继续依次执行剩余处理器并在首个失败处停止。
    /// </summary>
    private static async ValueTask ContinuePublishSequentialAsync(
        ValueTask pendingTask,
        object notification,
        IReadOnlyList<object> handlers,
        NotificationInvoker invoker,
        int nextIndex,
        CancellationToken cancellationToken)
    {
        await pendingTask.ConfigureAwait(false);

        for (var i = nextIndex; i < handlers.Count; i++)
        {
            await invoker(handlers[i], notification, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    ///     发送请求并返回结果。
    /// </summary>
    /// <typeparam name="TResponse">响应类型。</typeparam>
    /// <param name="request">请求对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>请求响应。</returns>
    public ValueTask<TResponse> SendAsync<TResponse>(
        IRequest<TResponse> request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            var requestType = request.GetType();
            var dispatchBinding = GetRequestDispatchBinding<TResponse>(requestType);
            var handler = provider.GetService(dispatchBinding.HandlerType)
                          ?? throw new InvalidOperationException(
                              $"No CQRS request handler registered for {requestType.FullName}.");
            if (!HasRequestBehaviorRegistration(dispatchBinding.BehaviorType))
            {
                return dispatchBinding.RequestInvoker(handler, request, cancellationToken);
            }

            var behaviors = ResolveServices(dispatchBinding.EnumerableBehaviorType);
            if (behaviors.Count == 0)
            {
                return dispatchBinding.RequestInvoker(handler, request, cancellationToken);
            }

            return dispatchBinding.GetPipelineExecutor(behaviors.Count)
                .Invoke(handler, behaviors, dispatchBinding.RequestInvoker, request, cancellationToken);
        }
        catch (Exception exception)
        {
            // 保留旧 async 实现的 faulted-ValueTask 失败语义，同时继续复用 direct-return 的热路径。
            return ValueTask.FromException<TResponse>(exception);
        }
    }

    /// <summary>
    ///     读取当前 dispatcher provider 里是否存在指定 request pipeline 行为注册，并在首次命中后缓存结果。
    /// </summary>
    /// <param name="behaviorType">目标 pipeline 行为服务类型。</param>
    /// <returns>存在注册时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    private bool HasRequestBehaviorRegistration(Type behaviorType)
    {
        ArgumentNullException.ThrowIfNull(behaviorType);

        return _requestBehaviorPresenceCache.GetOrAdd(
            behaviorType,
            static (cachedBehaviorType, currentProvider) => HasRegistration(currentProvider, cachedBehaviorType),
            provider);
    }

    /// <summary>
    ///     创建流式请求并返回异步响应序列。
    /// </summary>
    /// <typeparam name="TResponse">响应元素类型。</typeparam>
    /// <param name="request">流式请求对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>异步响应序列。</returns>
    public IAsyncEnumerable<TResponse> CreateStream<TResponse>(
        IStreamRequest<TResponse> request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var requestType = request.GetType();
        var dispatchBinding = GetStreamDispatchBinding<TResponse>(requestType);
        var handler = provider.GetService(dispatchBinding.HandlerType)
                      ?? throw new InvalidOperationException(
                          $"No CQRS stream handler registered for {requestType.FullName}.");
        if (!HasStreamBehaviorRegistration(dispatchBinding.BehaviorType))
        {
            return dispatchBinding.StreamInvoker(handler, request, cancellationToken);
        }

        var behaviors = ResolveServices(dispatchBinding.EnumerableBehaviorType);
        if (behaviors.Count == 0)
        {
            return dispatchBinding.StreamInvoker(handler, request, cancellationToken);
        }

        return dispatchBinding.GetPipelineExecutor(behaviors.Count)
            .Invoke(handler, behaviors, dispatchBinding.StreamInvoker, request, cancellationToken);
    }

    /// <summary>
    ///     读取当前 dispatcher provider 里是否存在指定 stream pipeline 行为注册，并在首次命中后缓存结果。
    /// </summary>
    /// <param name="behaviorType">目标 stream pipeline 行为服务类型。</param>
    /// <returns>存在注册时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    private bool HasStreamBehaviorRegistration(Type behaviorType)
    {
        ArgumentNullException.ThrowIfNull(behaviorType);

        return _streamBehaviorPresenceCache.GetOrAdd(
            behaviorType,
            static (cachedBehaviorType, currentProvider) => HasRegistration(currentProvider, cachedBehaviorType),
            provider);
    }

    /// <summary>
    ///     通过预缓存的 <c>IEnumerable&lt;T&gt;</c> 服务类型零拷贝解析全部非空实例。
    /// </summary>
    /// <param name="enumerableServiceType">已闭合的 <see cref="IEnumerable{T}" /> 服务类型。</param>
    /// <returns>已解析的非空实例只读列表；无注册时返回空数组。</returns>
    private IReadOnlyList<object> ResolveServices(Type enumerableServiceType)
    {
        var resolved = provider.GetService(enumerableServiceType);
        if (resolved is null)
            return [];

        if (resolved is object[] array)
            return FilterNonNullArrayIfNeeded(array);

        if (resolved is IReadOnlyList<object> readOnlyList)
            return FilterNonNullListIfNeeded(readOnlyList);

        if (resolved is System.Collections.IEnumerable enumerable)
            return MaterializeNonNullItems(enumerable);

        return [];
    }

    private static IReadOnlyList<object> FilterNonNullArrayIfNeeded(object[] array)
    {
        if (array.Length == 0)
            return [];

        for (var i = 0; i < array.Length; i++)
        {
            if (array[i] is not null)
                continue;

            var filtered = new List<object>(array.Length - 1);
            for (var j = 0; j < i; j++)
                filtered.Add(array[j]);
            for (var j = i + 1; j < array.Length; j++)
            {
                if (array[j] is not null)
                    filtered.Add(array[j]);
            }

            return filtered.Count == 0 ? Array.Empty<object>() : filtered;
        }

        return array;
    }

    private static IReadOnlyList<object> FilterNonNullListIfNeeded(IReadOnlyList<object> list)
    {
        if (list.Count == 0)
            return [];

        for (var i = 0; i < list.Count; i++)
        {
            if (list[i] is not null)
                continue;

            var filtered = new List<object>(list.Count - 1);
            for (var j = 0; j < i; j++)
                filtered.Add(list[j]);
            for (var j = i + 1; j < list.Count; j++)
            {
                if (list[j] is not null)
                    filtered.Add(list[j]);
            }

            return filtered.Count == 0 ? Array.Empty<object>() : filtered;
        }

        return list;
    }

    private static IReadOnlyList<object> MaterializeNonNullItems(System.Collections.IEnumerable enumerable)
    {
        List<object>? list = null;
        foreach (var item in enumerable)
        {
            if (item is not null)
            {
                (list ??= []).Add(item);
            }
        }

        return list is null ? Array.Empty<object>() : list;
    }

    /// <summary>
    ///     判断标准 provider 中是否存在指定服务类型的注册。
    ///     优先使用 <see cref="IServiceProviderIsService" /> 做非物化探测，
    ///     避免为只判断“是否有行为”的热路径实例化 Transient 行为。
    /// </summary>
    /// <param name="currentProvider">当前 dispatcher 持有的 provider。</param>
    /// <param name="serviceType">目标服务类型。</param>
    /// <returns>存在注册时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    private static bool HasRegistration(IServiceProvider currentProvider, Type serviceType)
    {
        var isService = currentProvider as IServiceProviderIsService
                        ?? currentProvider.GetService<IServiceProviderIsService>();
        if (isService is not null)
            return isService.IsService(serviceType);

        // 兜底路径仅面向未实现 IServiceProviderIsService 的自定义 provider；
        // 该探测会物化实例，调用方负责其资源责任。
        return currentProvider.GetServices(serviceType).Any();
    }

    /// <summary>
    ///     解析当前 publish 调用应使用的 notification publisher。
    /// </summary>
    /// <remarks>
    ///     显式传入实例的路径优先；若调用方只在组合根里声明了 <see cref="INotificationPublisher" /> 类型映射，
    ///     则在容器冻结后的首次 publish 才能拿到底层 provider 构造出来的实例。
    ///     若容器中仍未声明任何策略，则回退到默认顺序发布器。
    /// </remarks>
    private INotificationPublisher ResolveNotificationPublisher()
    {
        if (_notificationPublisher is not null)
        {
            return _notificationPublisher;
        }

        var resolvedNotificationPublisher = _resolvedNotificationPublisher;
        if (resolvedNotificationPublisher is not null)
        {
            return resolvedNotificationPublisher;
        }

        var registeredPublishers = ResolveServices(EnumerableNotificationPublisherType);
        resolvedNotificationPublisher = registeredPublishers.Count switch
        {
            0 => new SequentialNotificationPublisher(),
            1 => (INotificationPublisher)registeredPublishers[0],
            _ => throw new InvalidOperationException(
                $"Multiple {typeof(INotificationPublisher).FullName} instances are registered. Remove duplicate notification publisher strategies before publishing notifications."),
        };

        LazyInitializer.EnsureInitialized(ref _resolvedNotificationPublisher, () => resolvedNotificationPublisher);

        return _resolvedNotificationPublisher;
    }

    /// <summary>
    ///     为指定请求类型构造完整分发绑定，把服务类型与强类型调用委托一次性收敛到同一缓存项。
    /// </summary>
    private static RequestDispatchBinding<TResponse> CreateRequestDispatchBinding<TResponse>(Type requestType)
    {
        var generatedDescriptor = TryGetGeneratedRequestInvokerDescriptor<TResponse>(requestType);
        if (generatedDescriptor is not null)
        {
            var resolvedGeneratedDescriptor = generatedDescriptor.Value;
            return new RequestDispatchBinding<TResponse>(
                resolvedGeneratedDescriptor.HandlerType,
                typeof(IPipelineBehavior<,>).MakeGenericType(requestType, typeof(TResponse)),
                resolvedGeneratedDescriptor.Invoker,
                requestType);
        }

        return new RequestDispatchBinding<TResponse>(
            typeof(IRequestHandler<,>).MakeGenericType(requestType, typeof(TResponse)),
            typeof(IPipelineBehavior<,>).MakeGenericType(requestType, typeof(TResponse)),
            CreateRequestInvoker<TResponse>(requestType),
            requestType);
    }

    /// <summary>
    ///     获取指定请求/响应类型对的 dispatch binding；若缓存未命中则按当前加载状态创建。
    /// </summary>
    private static RequestDispatchBinding<TResponse> GetRequestDispatchBinding<TResponse>(Type requestType)
    {
        var bindingBox = RequestDispatchBindings.GetOrAdd(
            requestType,
            typeof(TResponse),
            static (cachedRequestType, cachedResponseType) =>
                CreateRequestDispatchBindingBox<TResponse>(cachedRequestType, cachedResponseType));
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
    ///     为指定通知类型构造完整分发绑定，把服务类型与调用委托聚合到同一缓存项。
    /// </summary>
    private static NotificationDispatchBinding CreateNotificationDispatchBinding(Type notificationType)
    {
        return new NotificationDispatchBinding(
            typeof(INotificationHandler<>).MakeGenericType(notificationType),
            CreateNotificationInvoker(notificationType));
    }

    /// <summary>
    ///     为指定流式请求类型构造完整分发绑定，把服务类型与调用委托聚合到同一缓存项。
    /// </summary>
    private static StreamDispatchBinding<TResponse> CreateStreamDispatchBinding<TResponse>(Type requestType)
    {
        var generatedDescriptor = TryGetGeneratedStreamInvokerDescriptor<TResponse>(requestType);
        if (generatedDescriptor is not null)
        {
            var resolvedGeneratedDescriptor = generatedDescriptor.Value;
            return new StreamDispatchBinding<TResponse>(
                resolvedGeneratedDescriptor.HandlerType,
                typeof(IStreamPipelineBehavior<,>).MakeGenericType(requestType, typeof(TResponse)),
                requestType,
                resolvedGeneratedDescriptor.Invoker);
        }

        return new StreamDispatchBinding<TResponse>(
            typeof(IStreamRequestHandler<,>).MakeGenericType(requestType, typeof(TResponse)),
            typeof(IStreamPipelineBehavior<,>).MakeGenericType(requestType, typeof(TResponse)),
            requestType,
            CreateStreamInvoker<TResponse>(requestType));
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
            static (cachedRequestType, cachedResponseType) =>
                CreateStreamDispatchBindingBox<TResponse>(cachedRequestType, cachedResponseType));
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
    ///     生成请求处理器调用委托，避免每次发送都重复反射。
    /// </summary>
    private static RequestInvoker<TResponse> CreateRequestInvoker<TResponse>(Type requestType)
    {
        var method = RequestHandlerInvokerMethodDefinition
            .MakeGenericMethod(requestType, typeof(TResponse));
        return (RequestInvoker<TResponse>)Delegate.CreateDelegate(typeof(RequestInvoker<TResponse>), method);
    }

    /// <summary>
    ///     生成通知处理器调用委托，避免每次发布都重复反射。
    /// </summary>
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
        if (behaviors.Count == 0)
        {
            return requestInvoker(handler, request, cancellationToken);
        }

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
        if (behaviors.Count == 0)
        {
            return streamInvoker(handler, request, cancellationToken);
        }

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
    ///     将不同响应类型的 request dispatch binding 包装到统一弱缓存值中，
    ///     同时保留强类型委托，避免值类型响应退化为 object 桥接。
    /// </summary>
    private abstract class RequestDispatchBindingBox
    {
        /// <summary>
        ///     创建一个新的强类型 dispatch binding 盒子。
        /// </summary>
        public static RequestDispatchBindingBox<TResponse> Create<TResponse>(RequestDispatchBinding<TResponse> binding)
        {
            ArgumentNullException.ThrowIfNull(binding);
            return new RequestDispatchBindingBox<TResponse>(binding);
        }

        /// <summary>
        ///     读取指定响应类型的 request dispatch binding。
        /// </summary>
        public abstract RequestDispatchBinding<TResponse> Get<TResponse>();
    }

    /// <summary>
    ///     保存特定响应类型的 request dispatch binding。
    /// </summary>
    /// <typeparam name="TResponse">请求响应类型。</typeparam>
    private sealed class RequestDispatchBindingBox<TResponse>(RequestDispatchBinding<TResponse> binding)
        : RequestDispatchBindingBox
    {
        private readonly RequestDispatchBinding<TResponse> _binding = binding;

        /// <summary>
        ///     以原始强类型返回当前 binding；若请求的响应类型不匹配则抛出异常。
        /// </summary>
        public override RequestDispatchBinding<TRequestedResponse> Get<TRequestedResponse>()
        {
            if (typeof(TRequestedResponse) != typeof(TResponse))
            {
                throw new InvalidOperationException(
                    $"Cached request dispatch binding for {typeof(TResponse).FullName} cannot be used as {typeof(TRequestedResponse).FullName}.");
            }

            return (RequestDispatchBinding<TRequestedResponse>)(object)_binding;
        }
    }

    /// <summary>
    ///     将不同响应类型的 stream dispatch binding 包装到统一弱缓存值中，
    ///     同时保留强类型流式委托，避免响应元素退化为 object 桥接。
    /// </summary>
    private abstract class StreamDispatchBindingBox
    {
        /// <summary>
        ///     创建一个新的强类型 stream dispatch binding 盒子。
        /// </summary>
        public static StreamDispatchBindingBox<TResponse> Create<TResponse>(StreamDispatchBinding<TResponse> binding)
        {
            ArgumentNullException.ThrowIfNull(binding);
            return new StreamDispatchBindingBox<TResponse>(binding);
        }

        /// <summary>
        ///     读取指定响应类型的 stream dispatch binding。
        /// </summary>
        public abstract StreamDispatchBinding<TResponse> Get<TResponse>();
    }

    /// <summary>
    ///     保存特定响应类型的 stream dispatch binding。
    /// </summary>
    /// <typeparam name="TResponse">流式响应元素类型。</typeparam>
    private sealed class StreamDispatchBindingBox<TResponse>(StreamDispatchBinding<TResponse> binding)
        : StreamDispatchBindingBox
    {
        private readonly StreamDispatchBinding<TResponse> _binding = binding;

        /// <summary>
        ///     以原始强类型返回当前 binding；若请求的响应类型不匹配则抛出异常。
        /// </summary>
        public override StreamDispatchBinding<TRequestedResponse> Get<TRequestedResponse>()
        {
            if (typeof(TRequestedResponse) != typeof(TResponse))
            {
                throw new InvalidOperationException(
                    $"Cached stream dispatch binding for {typeof(TResponse).FullName} cannot be used as {typeof(TRequestedResponse).FullName}.");
            }

            return (StreamDispatchBinding<TRequestedResponse>)(object)_binding;
        }
    }

    /// <summary>
    ///     将 generated stream provider 的弱类型开放静态入口适配为 dispatcher 内部的强类型流式委托。
    ///     适配对象与 binding 同生命周期缓存，避免在每次建流时重复创建桥接闭包。
    /// </summary>
    /// <typeparam name="TResponse">流式响应元素类型。</typeparam>
    private sealed class GeneratedStreamInvokerAdapter<TResponse>(WeakStreamInvoker invoker)
    {
        private readonly WeakStreamInvoker _invoker = invoker;

        /// <summary>
        ///     调用 generated provider 暴露的弱类型入口，并把返回结果物化为当前响应类型的异步流。
        /// </summary>
        public IAsyncEnumerable<TResponse> Invoke(
            object handler,
            object request,
            CancellationToken cancellationToken)
        {
            return (IAsyncEnumerable<TResponse>)_invoker(handler, request, cancellationToken);
        }
    }

    /// <summary>
    ///     保存通知分发路径所需的服务类型与强类型调用委托。
    ///     该绑定把“容器解析哪个服务类型”与“如何调用处理器”聚合到同一缓存项中。
    /// </summary>
    private sealed class NotificationDispatchBinding(Type handlerType, NotificationInvoker invoker)
    {
        /// <summary>
        ///     获取通知处理器在容器中的服务类型。
        /// </summary>
        public Type HandlerType { get; } = handlerType;

        /// <summary>
        ///     获取用于批量解析通知处理器的 <see cref="IEnumerable{T}" /> 服务类型。
        /// </summary>
        public Type EnumerableHandlerType { get; } = typeof(IEnumerable<>).MakeGenericType(handlerType);

        /// <summary>
        ///     获取执行通知处理器的强类型调用委托。
        /// </summary>
        public NotificationInvoker Invoker { get; } = invoker;
    }

    /// <summary>
    ///     保存通知发布器执行单个 handler 时需要复用的 dispatcher 状态。
    /// </summary>
    /// <param name="Invoker">执行单个通知处理器的强类型调用委托。</param>
    private readonly record struct NotificationDispatchState(
        NotificationInvoker Invoker);

    /// <summary>
    ///     保存流式请求分发路径所需的服务类型与调用委托。
    ///     该绑定让建流热路径只需一次缓存命中即可获得解析与调用所需元数据。
    /// </summary>
    private sealed class StreamDispatchBinding<TResponse>(
        Type handlerType,
        Type behaviorType,
        Type requestType,
        StreamInvoker<TResponse> streamInvoker)
    {
        // 线程安全：该缓存按 behaviorCount 复用 stream pipeline executor 形状，缓存项只保存委托与数量信息，
        // 不会跨建流缓存 handler 或 behavior 实例。若不同请求持续出现新的行为数量组合，字典会随之增长。
        private readonly ConcurrentDictionary<int, StreamPipelineExecutor<TResponse>> _pipelineExecutors = new();
        private readonly StreamPipelineInvoker<TResponse> _pipelineInvoker = CreateStreamPipelineInvoker<TResponse>(requestType);

        /// <summary>
        ///     获取流式请求处理器在容器中的服务类型。
        /// </summary>
        public Type HandlerType { get; } = handlerType;

        /// <summary>
        ///     获取 stream pipeline 行为在容器中的服务类型。
        /// </summary>
        public Type BehaviorType { get; } = behaviorType;

        /// <summary>
        ///     获取用于批量解析 stream pipeline 行为的 <see cref="IEnumerable{T}" /> 服务类型。
        /// </summary>
        public Type EnumerableBehaviorType { get; } = typeof(IEnumerable<>).MakeGenericType(behaviorType);

        /// <summary>
        ///     获取执行流式请求处理器的调用委托。
        /// </summary>
        public StreamInvoker<TResponse> StreamInvoker { get; } = streamInvoker;

        /// <summary>
        ///     获取指定行为数量对应的 stream pipeline executor。
        ///     executor 形状会按行为数量缓存，但不会缓存 handler 或 behavior 实例。
        /// </summary>
        public StreamPipelineExecutor<TResponse> GetPipelineExecutor(int behaviorCount)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(behaviorCount);
            return _pipelineExecutors.GetOrAdd<StreamPipelineExecutorFactoryState<TResponse>>(
                behaviorCount,
                static (count, state) => CreateStreamPipelineExecutor(count, state.PipelineInvoker),
                new StreamPipelineExecutorFactoryState<TResponse>(_pipelineInvoker));
        }

        /// <summary>
        ///     仅供测试读取指定行为数量是否已存在缓存 executor。
        /// </summary>
        public StreamPipelineExecutor<TResponse>? GetPipelineExecutorForTesting(int behaviorCount)
        {
            _pipelineExecutors.TryGetValue(behaviorCount, out var executor);
            return executor;
        }
    }

    /// <summary>
    ///     保存普通请求分发路径所需的 handler 服务类型、pipeline 服务类型与强类型调用委托。
    ///     该绑定同时覆盖“直接请求处理”和“按行为数量缓存 pipeline executor 形状”的两条路径。
    /// </summary>
    /// <typeparam name="TResponse">请求响应类型。</typeparam>
    private sealed class RequestDispatchBinding<TResponse>(
        Type handlerType,
        Type behaviorType,
        RequestInvoker<TResponse> requestInvoker,
        Type requestType)
    {
        // 线程安全：该缓存按 behaviorCount 复用 pipeline executor 形状，GetPipelineExecutor 通过 ConcurrentDictionary
        // 的 GetOrAdd 支持并发读写。缓存项只保存委托形状，不保留 handler/behavior 实例；若行为数量组合持续增长，
        // 字典会随之增长且当前实现不提供回收。
        private readonly ConcurrentDictionary<int, RequestPipelineExecutor<TResponse>> _pipelineExecutors = new();
        private readonly RequestPipelineInvoker<TResponse> _pipelineInvoker = CreateRequestPipelineInvoker<TResponse>(requestType);

        /// <summary>
        ///     获取请求处理器在容器中的服务类型。
        /// </summary>
        public Type HandlerType { get; } = handlerType;

        /// <summary>
        ///     获取 pipeline 行为在容器中的服务类型。
        /// </summary>
        public Type BehaviorType { get; } = behaviorType;

        /// <summary>
        ///     获取用于批量解析 pipeline 行为的 <see cref="IEnumerable{T}" /> 服务类型。
        /// </summary>
        public Type EnumerableBehaviorType { get; } = typeof(IEnumerable<>).MakeGenericType(behaviorType);

        /// <summary>
        ///     获取直接调用请求处理器的强类型委托。
        /// </summary>
        public RequestInvoker<TResponse> RequestInvoker { get; } = requestInvoker;

        /// <summary>
        ///     获取指定行为数量对应的 pipeline executor。
        ///     executor 形状会按请求/响应类型与行为数量缓存，但不会缓存 handler 或 behavior 实例。
        /// </summary>
        public RequestPipelineExecutor<TResponse> GetPipelineExecutor(int behaviorCount)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(behaviorCount);
            return _pipelineExecutors.GetOrAdd<RequestPipelineExecutorFactoryState<TResponse>>(
                behaviorCount,
                static (count, state) => CreateRequestPipelineExecutor(count, state.PipelineInvoker),
                new RequestPipelineExecutorFactoryState<TResponse>(_pipelineInvoker));
        }

        /// <summary>
        ///     仅供测试读取指定行为数量是否已存在缓存 executor。
        /// </summary>
        public RequestPipelineExecutor<TResponse>? GetPipelineExecutorForTesting(int behaviorCount)
        {
            _pipelineExecutors.TryGetValue(behaviorCount, out var executor);
            return executor;
        }
    }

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
    private static RequestPipelineInvoker<TResponse> CreateRequestPipelineInvoker<TResponse>(Type requestType)
    {
        var method = RequestPipelineInvokerMethodDefinition
            .MakeGenericMethod(requestType, typeof(TResponse));
        return (RequestPipelineInvoker<TResponse>)Delegate.CreateDelegate(
            typeof(RequestPipelineInvoker<TResponse>),
            method);
    }

    /// <summary>
    ///     保存固定行为数量下的 typed pipeline executor 形状。
    ///     该对象自身可跨分发复用，但每次调用都只绑定当前 handler 与 behavior 实例。
    /// </summary>
    /// <typeparam name="TResponse">请求响应类型。</typeparam>
    private sealed class RequestPipelineExecutor<TResponse>(
        int behaviorCount,
        RequestPipelineInvoker<TResponse> invoker)
    {
        /// <summary>
        ///     获取此 executor 预期处理的行为数量。
        /// </summary>
        public int BehaviorCount { get; } = behaviorCount;

        /// <summary>
        ///     使用当前 handler / behaviors / request 执行缓存的 pipeline 形状。
        /// </summary>
        public ValueTask<TResponse> Invoke(
            object handler,
            IReadOnlyList<object> behaviors,
            RequestInvoker<TResponse> requestInvoker,
            object request,
            CancellationToken cancellationToken)
        {
            if (behaviors.Count != BehaviorCount)
            {
                throw new InvalidOperationException(
                    string.Create(CultureInfo.InvariantCulture, $"Cached request pipeline executor expected {BehaviorCount} behaviors, but received {behaviors.Count}."));
            }

            return invoker(handler, behaviors, requestInvoker, request, cancellationToken);
        }
    }

    /// <summary>
    ///     为 pipeline executor 缓存携带当前请求类型，避免按行为数量建缓存时创建闭包。
    /// </summary>
    /// <typeparam name="TResponse">请求响应类型。</typeparam>
    private readonly record struct RequestPipelineExecutorFactoryState<TResponse>(
        RequestPipelineInvoker<TResponse> PipelineInvoker);

    /// <summary>
    ///     记录 registrar 写入的 generated request invoker 元数据。
    /// </summary>
    /// <param name="HandlerType">请求处理器在容器中的服务类型。</param>
    /// <param name="InvokerMethod">执行请求处理器的开放静态方法。</param>
    /// <param name="Invoker">Compiled generated delegate; null only for explicit runtime reflection metadata.</param>
    private sealed record GeneratedRequestInvokerMetadata(
        Type HandlerType,
        MethodInfo InvokerMethod,
        Delegate? Invoker);

    /// <summary>
    ///     记录 registrar 写入的 generated stream invoker 元数据。
    /// </summary>
    /// <param name="HandlerType">流式请求处理器在容器中的服务类型。</param>
    /// <param name="InvokerMethod">执行流式请求处理器的开放静态方法。</param>
    /// <param name="Invoker">Compiled generated delegate; null only for explicit runtime reflection metadata.</param>
    private sealed record GeneratedStreamInvokerMetadata(
        Type HandlerType,
        MethodInfo InvokerMethod,
        Delegate? Invoker);

    /// <summary>
    ///     保存 provider 返回的请求处理器服务类型与强类型 request invoker。
    /// </summary>
    /// <typeparam name="TResponse">当前请求响应类型。</typeparam>
    private readonly record struct RequestInvokerDescriptor<TResponse>(
        Type HandlerType,
        RequestInvoker<TResponse> Invoker);

    /// <summary>
    ///     保存 provider 返回的流式请求处理器服务类型与 stream invoker。
    /// </summary>
    /// <param name="HandlerType">流式请求处理器在容器中的服务类型。</param>
    /// <param name="Invoker">执行流式请求处理器的调用委托。</param>
    private readonly record struct StreamInvokerDescriptor<TResponse>(
        Type HandlerType,
        StreamInvoker<TResponse> Invoker);

    /// <summary>
    ///     为指定流式请求类型创建可跨多个 behaviorCount 复用的 typed pipeline invoker。
    /// </summary>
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
    ///     保存固定行为数量下的 typed stream pipeline executor 形状。
    ///     该对象自身可跨建流复用，但每次调用都只绑定当前 handler 与 behavior 实例。
    /// </summary>
    private sealed class StreamPipelineExecutor<TResponse>(
        int behaviorCount,
        StreamPipelineInvoker<TResponse> invoker)
    {
        /// <summary>
        ///     获取此 executor 预期处理的行为数量。
        /// </summary>
        public int BehaviorCount { get; } = behaviorCount;

        /// <summary>
        ///     使用当前 handler / behaviors / request 执行缓存的 pipeline 形状。
        /// </summary>
        public IAsyncEnumerable<TResponse> Invoke(
            object handler,
            IReadOnlyList<object> behaviors,
            StreamInvoker<TResponse> streamInvoker,
            object request,
            CancellationToken cancellationToken)
        {
            if (behaviors.Count != BehaviorCount)
            {
                throw new InvalidOperationException(
                    string.Create(CultureInfo.InvariantCulture, $"Cached stream pipeline executor expected {BehaviorCount} behaviors, but received {behaviors.Count}."));
            }

            return invoker(handler, behaviors, streamInvoker, request, cancellationToken);
        }
    }

    /// <summary>
    ///     为 stream pipeline executor 缓存携带 typed pipeline invoker，避免按行为数量建缓存时创建闭包。
    /// </summary>
    private readonly record struct StreamPipelineExecutorFactoryState<TResponse>(
        StreamPipelineInvoker<TResponse> PipelineInvoker);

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

        _ = GeneratedStreamInvokers.GetOrAdd(
            requestType,
            responseType,
            (_, _) => new GeneratedStreamInvokerMetadata(
                descriptor.HandlerType,
                descriptor.InvokerMethod,
                descriptor.Invoker));
    }

    /// <summary>
    ///     承载 request pipeline 末端调用的不可变节点，继续复用当前 binding 缓存的 <see cref="RequestInvoker{TResponse}" />。
    /// </summary>
    private sealed class TerminalRequestStep<TRequest, TResponse>(
        object handler,
        RequestInvoker<TResponse> requestInvoker)
        where TRequest : IRequest<TResponse>
    {
        /// <summary>
        ///     调用最终请求处理器。
        /// </summary>
        public ValueTask<TResponse> InvokeAsync(TRequest request, CancellationToken cancellationToken)
        {
            return requestInvoker(handler, request, cancellationToken);
        }
    }

    /// <summary>
    ///     承载单个 request pipeline 行为与下游委托的不可变链表节点，避免数组与索引 0 continuation 分配。
    /// </summary>
    private sealed class RequestPipelineStep<TRequest, TResponse>(
        IPipelineBehavior<TRequest, TResponse> behavior,
        MessageHandlerDelegate<TRequest, TResponse> next)
        where TRequest : IRequest<TResponse>
    {
        /// <summary>
        ///     执行当前行为并向下游推进。
        /// </summary>
        public ValueTask<TResponse> InvokeAsync(TRequest request, CancellationToken cancellationToken)
        {
            return behavior.Handle(request, next, cancellationToken);
        }
    }

    /// <summary>
    ///     承载 stream pipeline 末端调用的不可变节点，继续复用当前 binding 缓存的 <see cref="StreamInvoker{TResponse}" />。
    /// </summary>
    private sealed class TerminalStreamStep<TRequest, TResponse>(
        object handler,
        StreamInvoker<TResponse> streamInvoker)
        where TRequest : IStreamRequest<TResponse>
    {
        /// <summary>
        ///     调用最终流式请求处理器。
        /// </summary>
        public IAsyncEnumerable<TResponse> Invoke(TRequest request, CancellationToken cancellationToken)
        {
            return streamInvoker(handler, request, cancellationToken);
        }
    }

    /// <summary>
    ///     承载单个 stream pipeline 行为与下游委托的不可变链表节点，避免数组与索引 0 continuation 分配。
    /// </summary>
    private sealed class StreamPipelineStep<TRequest, TResponse>(
        IStreamPipelineBehavior<TRequest, TResponse> behavior,
        StreamMessageHandlerDelegate<TRequest, TResponse> next)
        where TRequest : IStreamRequest<TResponse>
    {
        /// <summary>
        ///     执行当前流式行为并向下游推进。
        /// </summary>
        public IAsyncEnumerable<TResponse> Invoke(TRequest request, CancellationToken cancellationToken)
        {
            return behavior.Handle(request, next, cancellationToken);
        }
    }
}
