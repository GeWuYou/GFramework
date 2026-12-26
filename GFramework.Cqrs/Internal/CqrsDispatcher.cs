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
internal sealed partial class CqrsDispatcher(
    IServiceProvider provider,
    ILogger logger,
    INotificationPublisher? notificationPublisher) : ICqrsDirectDispatchRuntime, IDisposable
{
    // 实例级生命周期快照：仅通过 AddCqrsRuntime / AddScopedCqrsRuntime 安装时存在；
    // 手工调用 CqrsRuntimeFactory.CreateRuntime(provider) 时为 null，严格禁止缓存 handler/behavior 实例。
    private readonly CqrsLifetimeRegistry? _lifetimeRegistry = provider.GetService<CqrsLifetimeRegistry>();

    // 实例级 dense slot 表：非 collectible 类型按静态分配的 SlotId 索引数组，实现无锁单次读取热路径。
#if NET9_0_OR_GREATER
    private readonly System.Threading.Lock _slotSync = new();
#else
    private readonly object _slotSync = new();
#endif
    private object?[] _requestSlots = [];
    private object?[] _notificationSlots = [];
    private object?[] _streamSlots = [];
    private volatile bool _disposed;

    // 多态 SendAsync / CreateStream 的实例级单次查表缓存：合并绑定、行为存在性与预接线委托。
    // 以 (RequestType, ResponseType) 为键，避免同时实现多个 IRequest<T> / IStreamRequest<T> 的类型相互覆盖或反复未命中。
    private readonly ConcurrentDictionary<MessageTypePair, object> _polymorphicRequestSlots = new();
    private readonly ConcurrentDictionary<MessageTypePair, object> _polymorphicStreamSlots = new();

    /// <summary>Composite dictionary key separating polymorphic slots by request and response type.</summary>
    private readonly record struct MessageTypePair(Type RequestType, Type ResponseType);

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

    // 卸载安全的进程级缓存：当 generated registry 提供 notification invoker 元数据时，
    // registrar 会按通知类型把它们写入这里；若类型被卸载，条目会自然失效。
    private static readonly WeakKeyCache<Type, GeneratedNotificationInvokerMetadata>
        GeneratedNotificationInvokers = new();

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
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(notification);

            var notificationType = notification.GetType();
            if (typeof(TNotification).IsSealed || notificationType == typeof(TNotification))
            {
                var slotId = TypedNotificationSlot<TNotification>.SlotId;
                if (slotId >= 0)
                {
                    var slots = Volatile.Read(ref _notificationSlots);
                    if ((uint)slotId < (uint)slots.Length &&
                        slots[slotId] is NotificationSlotEntry<TNotification> cachedEntry)
                    {
                        return PublishFromNotificationSlot(cachedEntry, notification, cancellationToken);
                    }

                    if (_lifetimeRegistry is not null &&
                        TryPopulateNotificationSlot<TNotification>(slotId, out var createdEntry))
                    {
                        return PublishFromNotificationSlot(createdEntry, notification, cancellationToken);
                    }
                }

                return PublishTypedUncachedAsync(notification, cancellationToken);
            }

            return PublishDynamicAsync(notification, notificationType, cancellationToken);
        }
        catch (OperationCanceledException exception)
        {
            // 保留旧 async 实现对同步抛出取消异常的 canceled-ValueTask 语义，而不是退化为 faulted。
            return ValueTask.FromCanceled(ResolveCanceledToken(exception, cancellationToken));
        }
        catch (Exception exception)
        {
            // 保留旧 async 实现的 faulted-ValueTask 失败语义，同时为同步完成热路径省去状态机分配。
            return ValueTask.FromException(exception);
        }
    }

    private ValueTask PublishDynamicAsync<TNotification>(
        TNotification notification,
        Type notificationType,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        var dispatchBinding = NotificationDispatchBindings.GetOrAdd(
            notificationType,
            CreateNotificationDispatchBinding);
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
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(request);

            var requestType = request.GetType();
            var slot = ResolvePolymorphicRequestSlot<TResponse>(requestType);
            if (slot is not null)
            {
                return SendWithPolymorphicSlot(slot, request, requestType, cancellationToken);
            }

            return SendDynamic(request, requestType, cancellationToken);
        }
        catch (OperationCanceledException exception)
        {
            // Keep canceled-ValueTask semantics consistent with PublishAsync when a handler throws synchronously.
            return ValueTask.FromCanceled<TResponse>(ResolveCanceledToken(exception, cancellationToken));
        }
        catch (Exception exception)
        {
            // 保留旧 async 实现的 faulted-ValueTask 失败语义，同时继续复用 direct-return 的热路径。
            return ValueTask.FromException<TResponse>(exception);
        }
    }

    private ValueTask<TResponse> SendWithPolymorphicSlot<TResponse>(
        ResolvedRequestSlot<TResponse> slot,
        IRequest<TResponse> request,
        Type requestType,
        CancellationToken cancellationToken)
    {
        if (slot.CachedInvoker is { } cachedInvoker)
            return cachedInvoker(request, cancellationToken);

        var slotHandler = provider.GetService(slot.Binding.HandlerType)
                          ?? throw new InvalidOperationException(
                              $"No CQRS request handler registered for {requestType.FullName}.");
        if (!slot.HasBehaviorRegistration)
            return slot.Binding.RequestInvoker(slotHandler, request, cancellationToken);

        var slotBehaviors = ResolveServices(slot.Binding.EnumerableBehaviorType);
        if (slotBehaviors.Count == 0)
            return slot.Binding.RequestInvoker(slotHandler, request, cancellationToken);

        return slot.Binding.GetPipelineExecutor(slotBehaviors.Count)
            .Invoke(slotHandler, slotBehaviors, slot.Binding.RequestInvoker, request, cancellationToken);
    }

    private ValueTask<TResponse> SendDynamic<TResponse>(
        IRequest<TResponse> request,
        Type requestType,
        CancellationToken cancellationToken)
    {
        var dispatchBinding = GetRequestDispatchBinding<TResponse>(requestType);
        var handler = provider.GetService(dispatchBinding.HandlerType)
                      ?? throw new InvalidOperationException(
                          $"No CQRS request handler registered for {requestType.FullName}.");
        if (!HasRequestBehaviorRegistration(dispatchBinding.BehaviorType))
            return dispatchBinding.RequestInvoker(handler, request, cancellationToken);

        var behaviors = ResolveServices(dispatchBinding.EnumerableBehaviorType);
        if (behaviors.Count == 0)
            return dispatchBinding.RequestInvoker(handler, request, cancellationToken);

        return dispatchBinding.GetPipelineExecutor(behaviors.Count)
            .Invoke(handler, behaviors, dispatchBinding.RequestInvoker, request, cancellationToken);
    }

    /// <summary>
    ///     读取当前 dispatcher provider 里是否存在指定 request pipeline 行为注册，并在首次命中后缓存结果。
    /// </summary>
    /// <param name="behaviorType">目标 pipeline 行为服务类型。</param>
    /// <returns>存在注册时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    private bool HasRequestBehaviorRegistration(Type behaviorType)
    {
        ArgumentNullException.ThrowIfNull(behaviorType);

        if (_requestBehaviorPresenceCache.TryGetValue(behaviorType, out var cached))
        {
            return cached;
        }

        var hasRegistration = (_lifetimeRegistry is not null &&
                               _lifetimeRegistry.HasAnyRegistration(behaviorType, typeof(IPipelineBehavior<,>))) ||
                              HasRegistration(provider, behaviorType);
        StoreBehaviorPresence(_requestBehaviorPresenceCache, behaviorType, hasRegistration);
        return hasRegistration;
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
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(request);

        var requestType = request.GetType();
        var slot = ResolvePolymorphicStreamSlot<TResponse>(requestType);
        if (slot is not null)
        {
            if (slot.CachedInvoker is { } cachedInvoker)
            {
                return cachedInvoker(request, cancellationToken);
            }

            var slotHandler = provider.GetService(slot.Binding.HandlerType)
                              ?? throw new InvalidOperationException(
                                  $"No CQRS stream handler registered for {requestType.FullName}.");
            if (!slot.HasBehaviorRegistration)
            {
                return slot.Binding.StreamInvoker(slotHandler, request, cancellationToken);
            }

            var slotBehaviors = ResolveServices(slot.Binding.EnumerableBehaviorType);
            if (slotBehaviors.Count == 0)
            {
                return slot.Binding.StreamInvoker(slotHandler, request, cancellationToken);
            }

            return slot.Binding.GetPipelineExecutor(slotBehaviors.Count)
                .Invoke(slotHandler, slotBehaviors, slot.Binding.StreamInvoker, request, cancellationToken);
        }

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

        if (_streamBehaviorPresenceCache.TryGetValue(behaviorType, out var cached))
        {
            return cached;
        }

        var hasRegistration = (_lifetimeRegistry is not null &&
                               _lifetimeRegistry.HasAnyRegistration(behaviorType, typeof(IStreamPipelineBehavior<,>))) ||
                              HasRegistration(provider, behaviorType);
        StoreBehaviorPresence(_streamBehaviorPresenceCache, behaviorType, hasRegistration);
        return hasRegistration;
    }

    /// <summary>
    ///     在未释放前提下写入行为存在性缓存，防止与 <see cref="Dispose" /> 并发时残留条目。
    /// </summary>
    /// <param name="cache">目标行为存在性缓存字典。</param>
    /// <param name="behaviorType">行为服务类型。</param>
    /// <param name="hasRegistration">是否存在注册。</param>
    private void StoreBehaviorPresence(ConcurrentDictionary<Type, bool> cache, Type behaviorType, bool hasRegistration)
    {
        if (_disposed)
        {
            return;
        }

        lock (_slotSync)
        {
            if (_disposed)
            {
                return;
            }

            cache.TryAdd(behaviorType, hasRegistration);
        }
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
        // 在不支持动态代码的 AOT 环境下直接保守返回 true，交由强类型路径解析避免触发 MakeGenericType。
        if (!System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
            return true;

        return HasRegistrationViaDynamicGetServices(currentProvider, serviceType);
    }

    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage(
        "AOT",
        "IL3050",
        Justification = "Guarded by RuntimeFeature.IsDynamicCodeSupported and only used for custom providers without IServiceProviderIsService.")]
    private static bool HasRegistrationViaDynamicGetServices(IServiceProvider currentProvider, Type serviceType)
    {
        return currentProvider.GetServices(serviceType).Any();
    }

    /// <summary>
    ///     判断当前容器中的 <see cref="INotificationPublisher" /> 注册是否允许在 dispatcher 生命周期内缓存。
    ///     仅显式传入实例，或 <see cref="CqrsLifetimeRegistry" /> 明确确认未注册策略（内置默认发布器）或全部为
    ///     <see cref="ServiceLifetime.Singleton" /> 时允许缓存；缺少生命周期元数据时（例如直接经由
    ///     <see cref="CqrsRuntimeFactory.CreateRuntime(IServiceProvider, INotificationPublisher?)" /> 构造）默认按次解析，防止错误复用 Transient 发布器。
    /// </summary>
    /// <returns>允许缓存返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    private bool CanCacheNotificationPublisher()
    {
        if (_notificationPublisher is not null)
        {
            return true;
        }

        return _lifetimeRegistry is not null &&
               _lifetimeRegistry.CanCacheEnumerableService(
                   typeof(INotificationPublisher),
                   openGenericServiceType: null,
                   ServiceLifetime.Singleton);
    }

    /// <summary>
    ///     解析当前 publish 调用应使用的 notification publisher。
    /// </summary>
    /// <remarks>
    ///     显式传入实例的路径优先；若调用方只在组合根里声明了 <see cref="INotificationPublisher" /> 类型映射，
    ///     则按 <see cref="CqrsLifetimeRegistry" /> 记录的生命周期决定是否缓存：
    ///     仅 Singleton 或默认回退发布器会被缓存，Transient / Scoped 发布器每次调用都会从容器重新解析。
    ///     若容器中仍未声明任何策略，则回退到默认顺序发布器。
    /// </remarks>
    private INotificationPublisher ResolveNotificationPublisher()
    {
        if (_notificationPublisher is not null)
        {
            return _notificationPublisher;
        }

        // 仅当发布器已被确认为 Singleton，或容器未注册任何发布器而回退到内置默认发布器时才会写入缓存；
        // 因此命中缓存即可安全复用，无需再次探测容器。
        var cachedPublisher = Volatile.Read(ref _resolvedNotificationPublisher);
        if (cachedPublisher is not null)
        {
            return cachedPublisher;
        }

        var registeredPublishers = ResolveServices(EnumerableNotificationPublisherType);
        var isFallbackDefault = registeredPublishers.Count == 0;
        var resolvedNotificationPublisher = registeredPublishers.Count switch
        {
            0 => new SequentialNotificationPublisher(),
            1 => (INotificationPublisher)registeredPublishers[0],
            _ => throw new InvalidOperationException(
                $"Multiple {typeof(INotificationPublisher).FullName} instances are registered. Remove duplicate notification publisher strategies before publishing notifications."),
        };

        if (!isFallbackDefault && !CanCacheNotificationPublisher())
        {
            return resolvedNotificationPublisher;
        }

        lock (_slotSync)
        {
            if (_disposed)
            {
                return resolvedNotificationPublisher;
            }

            return _resolvedNotificationPublisher ??= resolvedNotificationPublisher;
        }
    }
}
