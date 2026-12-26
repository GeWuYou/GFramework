// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Notification;

namespace GFramework.Cqrs.Internal;

/// <summary>
///     承载 CQRS 分发器内部使用的绑定包装、管道执行器与元数据记录类型。
/// </summary>
internal sealed partial class CqrsDispatcher
{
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
    private sealed class NotificationDispatchBinding(
        Type handlerType,
        Type enumerableHandlerType,
        NotificationInvoker invoker)
    {
        /// <summary>
        ///     获取通知处理器在容器中的服务类型。
        /// </summary>
        public Type HandlerType { get; } = handlerType;

        /// <summary>
        ///     获取用于批量解析通知处理器的 <see cref="IEnumerable{T}" /> 服务类型。
        /// </summary>
        public Type EnumerableHandlerType { get; } = enumerableHandlerType;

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
        Type enumerableBehaviorType,
        StreamInvoker<TResponse> streamInvoker,
        StreamPipelineInvoker<TResponse>? pipelineInvoker,
        Type? requestType = null,
        bool hasGeneratedInvoker = false)
    {
        // 线程安全：该缓存按 behaviorCount 复用 stream pipeline executor 形状，缓存项只保存委托与数量信息，
        // 不会跨建流缓存 handler 或 behavior 实例。若不同请求持续出现新的行为数量组合，字典会随之增长。
        private readonly ConcurrentDictionary<int, StreamPipelineExecutor<TResponse>> _pipelineExecutors = new();
        private readonly Type? _requestType = requestType;
        private StreamPipelineInvoker<TResponse>? _pipelineInvoker = pipelineInvoker;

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
        public Type EnumerableBehaviorType { get; } = enumerableBehaviorType;

        /// <summary>
        ///     获取执行流式请求处理器的调用委托。
        /// </summary>
        public StreamInvoker<TResponse> StreamInvoker { get; } = streamInvoker;

        /// <summary>
        ///     指示该绑定是否来自显式注册的 generated stream invoker 描述符。
        /// </summary>
        public bool HasGeneratedInvoker { get; } = hasGeneratedInvoker;

        /// <summary>
        ///     获取指定行为数量对应的 stream pipeline executor。
        ///     executor 形状会按行为数量缓存，但不会缓存 handler 或 behavior 实例。
        /// </summary>
        public StreamPipelineExecutor<TResponse> GetPipelineExecutor(int behaviorCount)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(behaviorCount);
            var resolvedInvoker = ResolvePipelineInvoker();
            return _pipelineExecutors.GetOrAdd<StreamPipelineExecutorFactoryState<TResponse>>(
                behaviorCount,
                static (count, state) => CreateStreamPipelineExecutor(count, state.PipelineInvoker),
                new StreamPipelineExecutorFactoryState<TResponse>(resolvedInvoker));
        }

        private StreamPipelineInvoker<TResponse> ResolvePipelineInvoker()
        {
            var existing = Volatile.Read(ref _pipelineInvoker);
            if (existing is not null)
                return existing;

            var created = CreateStreamPipelineInvoker<TResponse>(_requestType!);
            return Interlocked.CompareExchange(ref _pipelineInvoker, created, comparand: null) ?? created;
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
        Type enumerableBehaviorType,
        RequestInvoker<TResponse> requestInvoker,
        RequestPipelineInvoker<TResponse>? pipelineInvoker,
        Type? requestType = null,
        bool hasGeneratedInvoker = false)
    {
        // 线程安全：该缓存按 behaviorCount 复用 pipeline executor 形状，GetPipelineExecutor 通过 ConcurrentDictionary
        // 的 GetOrAdd 支持并发读写。缓存项只保存委托形状，不保留 handler/behavior 实例；若行为数量组合持续增长，
        // 字典会随之增长且当前实现不提供回收。
        private readonly ConcurrentDictionary<int, RequestPipelineExecutor<TResponse>> _pipelineExecutors = new();
        private readonly Type? _requestType = requestType;
        private RequestPipelineInvoker<TResponse>? _pipelineInvoker = pipelineInvoker;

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
        public Type EnumerableBehaviorType { get; } = enumerableBehaviorType;

        /// <summary>
        ///     获取直接调用请求处理器的强类型委托。
        /// </summary>
        public RequestInvoker<TResponse> RequestInvoker { get; } = requestInvoker;

        /// <summary>
        ///     指示该绑定是否来自显式注册的 generated request invoker 描述符。
        /// </summary>
        public bool HasGeneratedInvoker { get; } = hasGeneratedInvoker;

        /// <summary>
        ///     获取指定行为数量对应的 pipeline executor。
        ///     executor 形状会按请求/响应类型与行为数量缓存，但不会缓存 handler 或 behavior 实例。
        /// </summary>
        public RequestPipelineExecutor<TResponse> GetPipelineExecutor(int behaviorCount)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(behaviorCount);
            var resolvedInvoker = ResolvePipelineInvoker();
            return _pipelineExecutors.GetOrAdd<RequestPipelineExecutorFactoryState<TResponse>>(
                behaviorCount,
                static (count, state) => CreateRequestPipelineExecutor(count, state.PipelineInvoker),
                new RequestPipelineExecutorFactoryState<TResponse>(resolvedInvoker));
        }

        private RequestPipelineInvoker<TResponse> ResolvePipelineInvoker()
        {
            var existing = Volatile.Read(ref _pipelineInvoker);
            if (existing is not null)
                return existing;

            var created = CreateRequestPipelineInvoker<TResponse>(_requestType!);
            return Interlocked.CompareExchange(ref _pipelineInvoker, created, comparand: null) ?? created;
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
    ///     记录 registrar 写入的 generated notification invoker 元数据。
    /// </summary>
    /// <param name="HandlerType">通知处理器在容器中的服务类型。</param>
    /// <param name="InvokerMethod">执行通知处理器的开放静态方法。</param>
    /// <param name="Invoker">Compiled generated delegate; null only for explicit runtime reflection metadata.</param>
    /// <param name="IsDirectHandlerInvocation">Whether the delegate is a pure generated forwarding stub.</param>
    private sealed record GeneratedNotificationInvokerMetadata(
        Type HandlerType,
        MethodInfo InvokerMethod,
        Delegate? Invoker,
        bool IsDirectHandlerInvocation = false);

    /// <summary>
    ///     保存 provider 返回的通知处理器服务类型与强类型 notification invoker。
    /// </summary>
    private readonly record struct NotificationInvokerDescriptor(
        Type HandlerType,
        NotificationInvoker Invoker,
        bool IsDirectHandlerInvocation = false);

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
    ///     将 2 层 Transient request pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。
    /// </summary>
    private sealed class RequestPipelineChain2<TRequest, TResponse>(
        object handler,
        RequestInvoker<TResponse> requestInvoker,
        IPipelineBehavior<TRequest, TResponse> behavior1)
        where TRequest : IRequest<TResponse>
    {
        private MessageHandlerDelegate<TRequest, TResponse>? _invokeTerminal;

        /// <summary>执行第 2 层行为并将终端处理器作为 <c>next</c> 传入。</summary>
        public ValueTask<TResponse> Invoke1(TRequest request, CancellationToken cancellationToken) =>
            behavior1.Handle(request, _invokeTerminal ??= InvokeTerminal, cancellationToken);

        /// <summary>调用最终请求处理器。</summary>
        public ValueTask<TResponse> InvokeTerminal(TRequest request, CancellationToken cancellationToken) =>
            requestInvoker(handler, request, cancellationToken);
    }

    /// <summary>
    ///     将 3 层 Transient request pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。
    /// </summary>
    private sealed class RequestPipelineChain3<TRequest, TResponse>(
        object handler,
        RequestInvoker<TResponse> requestInvoker,
        IPipelineBehavior<TRequest, TResponse> behavior1,
        IPipelineBehavior<TRequest, TResponse> behavior2)
        where TRequest : IRequest<TResponse>
    {
        private MessageHandlerDelegate<TRequest, TResponse>? _invoke2;
        private MessageHandlerDelegate<TRequest, TResponse>? _invokeTerminal;

        /// <summary>执行第 2 层行为并推进到第 3 层。</summary>
        public ValueTask<TResponse> Invoke1(TRequest request, CancellationToken cancellationToken) =>
            behavior1.Handle(request, _invoke2 ??= Invoke2, cancellationToken);

        /// <summary>执行第 3 层行为并推进到终端处理器。</summary>
        public ValueTask<TResponse> Invoke2(TRequest request, CancellationToken cancellationToken) =>
            behavior2.Handle(request, _invokeTerminal ??= InvokeTerminal, cancellationToken);

        /// <summary>调用最终请求处理器。</summary>
        public ValueTask<TResponse> InvokeTerminal(TRequest request, CancellationToken cancellationToken) =>
            requestInvoker(handler, request, cancellationToken);
    }

    /// <summary>
    ///     将 4 层 Transient request pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。
    /// </summary>
    private sealed class RequestPipelineChain4<TRequest, TResponse>(
        object handler,
        RequestInvoker<TResponse> requestInvoker,
        IPipelineBehavior<TRequest, TResponse> behavior1,
        IPipelineBehavior<TRequest, TResponse> behavior2,
        IPipelineBehavior<TRequest, TResponse> behavior3)
        where TRequest : IRequest<TResponse>
    {
        private MessageHandlerDelegate<TRequest, TResponse>? _invoke2;
        private MessageHandlerDelegate<TRequest, TResponse>? _invoke3;
        private MessageHandlerDelegate<TRequest, TResponse>? _invokeTerminal;

        /// <summary>执行第 2 层行为并推进到第 3 层。</summary>
        public ValueTask<TResponse> Invoke1(TRequest request, CancellationToken cancellationToken) =>
            behavior1.Handle(request, _invoke2 ??= Invoke2, cancellationToken);

        /// <summary>执行第 3 层行为并推进到第 4 层。</summary>
        public ValueTask<TResponse> Invoke2(TRequest request, CancellationToken cancellationToken) =>
            behavior2.Handle(request, _invoke3 ??= Invoke3, cancellationToken);

        /// <summary>执行第 4 层行为并推进到终端处理器。</summary>
        public ValueTask<TResponse> Invoke3(TRequest request, CancellationToken cancellationToken) =>
            behavior3.Handle(request, _invokeTerminal ??= InvokeTerminal, cancellationToken);

        /// <summary>调用最终请求处理器。</summary>
        public ValueTask<TResponse> InvokeTerminal(TRequest request, CancellationToken cancellationToken) =>
            requestInvoker(handler, request, cancellationToken);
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

    /// <summary>
    ///     将 2 层 Transient stream pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。
    /// </summary>
    private sealed class StreamPipelineChain2<TRequest, TResponse>(
        object handler,
        StreamInvoker<TResponse> streamInvoker,
        IStreamPipelineBehavior<TRequest, TResponse> behavior1)
        where TRequest : IStreamRequest<TResponse>
    {
        private StreamMessageHandlerDelegate<TRequest, TResponse>? _invokeTerminal;

        /// <summary>执行第 2 层流式行为并将终端处理器作为 <c>next</c> 传入。</summary>
        public IAsyncEnumerable<TResponse> Invoke1(TRequest request, CancellationToken cancellationToken) =>
            behavior1.Handle(request, _invokeTerminal ??= InvokeTerminal, cancellationToken);

        /// <summary>调用最终流式请求处理器。</summary>
        public IAsyncEnumerable<TResponse> InvokeTerminal(TRequest request, CancellationToken cancellationToken) =>
            streamInvoker(handler, request, cancellationToken);
    }

    /// <summary>
    ///     将 3 层 Transient stream pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。
    /// </summary>
    private sealed class StreamPipelineChain3<TRequest, TResponse>(
        object handler,
        StreamInvoker<TResponse> streamInvoker,
        IStreamPipelineBehavior<TRequest, TResponse> behavior1,
        IStreamPipelineBehavior<TRequest, TResponse> behavior2)
        where TRequest : IStreamRequest<TResponse>
    {
        private StreamMessageHandlerDelegate<TRequest, TResponse>? _invoke2;
        private StreamMessageHandlerDelegate<TRequest, TResponse>? _invokeTerminal;

        /// <summary>执行第 2 层流式行为并推进到第 3 层。</summary>
        public IAsyncEnumerable<TResponse> Invoke1(TRequest request, CancellationToken cancellationToken) =>
            behavior1.Handle(request, _invoke2 ??= Invoke2, cancellationToken);

        /// <summary>执行第 3 层流式行为并推进到终端处理器。</summary>
        public IAsyncEnumerable<TResponse> Invoke2(TRequest request, CancellationToken cancellationToken) =>
            behavior2.Handle(request, _invokeTerminal ??= InvokeTerminal, cancellationToken);

        /// <summary>调用最终流式请求处理器。</summary>
        public IAsyncEnumerable<TResponse> InvokeTerminal(TRequest request, CancellationToken cancellationToken) =>
            streamInvoker(handler, request, cancellationToken);
    }

    /// <summary>
    ///     将 4 层 Transient stream pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。
    /// </summary>
    private sealed class StreamPipelineChain4<TRequest, TResponse>(
        object handler,
        StreamInvoker<TResponse> streamInvoker,
        IStreamPipelineBehavior<TRequest, TResponse> behavior1,
        IStreamPipelineBehavior<TRequest, TResponse> behavior2,
        IStreamPipelineBehavior<TRequest, TResponse> behavior3)
        where TRequest : IStreamRequest<TResponse>
    {
        private StreamMessageHandlerDelegate<TRequest, TResponse>? _invoke2;
        private StreamMessageHandlerDelegate<TRequest, TResponse>? _invoke3;
        private StreamMessageHandlerDelegate<TRequest, TResponse>? _invokeTerminal;

        /// <summary>执行第 2 层流式行为并推进到第 3 层。</summary>
        public IAsyncEnumerable<TResponse> Invoke1(TRequest request, CancellationToken cancellationToken) =>
            behavior1.Handle(request, _invoke2 ??= Invoke2, cancellationToken);

        /// <summary>执行第 3 层流式行为并推进到第 4 层。</summary>
        public IAsyncEnumerable<TResponse> Invoke2(TRequest request, CancellationToken cancellationToken) =>
            behavior2.Handle(request, _invoke3 ??= Invoke3, cancellationToken);

        /// <summary>执行第 4 层流式行为并推进到终端处理器。</summary>
        public IAsyncEnumerable<TResponse> Invoke3(TRequest request, CancellationToken cancellationToken) =>
            behavior3.Handle(request, _invokeTerminal ??= InvokeTerminal, cancellationToken);

        /// <summary>调用最终流式请求处理器。</summary>
        public IAsyncEnumerable<TResponse> InvokeTerminal(TRequest request, CancellationToken cancellationToken) =>
            streamInvoker(handler, request, cancellationToken);
    }
}
