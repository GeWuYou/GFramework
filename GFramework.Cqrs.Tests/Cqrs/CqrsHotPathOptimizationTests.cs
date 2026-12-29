// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Cqrs;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Notification;
using GFramework.Cqrs.Tests.Logging;

namespace GFramework.Cqrs.Tests.Cqrs;

/// <summary>
///     验证 CQRS 热路径优化后的顺序通知快/慢路径、链表管道重试/短路与多容器集合形态解析语义。
/// </summary>
[TestFixture]
[Category("Unit")]
internal sealed class CqrsHotPathOptimizationTests
{
    /// <summary>
    ///     验证所有通知处理器同步完成时，顺序发布器与分发器均按序同步完成。
    /// </summary>
    [Test]
    public void SequentialNotification_Should_Complete_Synchronously_When_All_Handlers_Are_Synchronous()
    {
        var order = new List<string>();
        var provider = new FlexibleServiceProvider();
        provider.SetEnumerable(
            typeof(INotificationHandler<HotPathNotification>),
            new INotificationHandler<HotPathNotification>[]
            {
                new SyncHandler("first", order),
                new SyncHandler("second", order),
            });

        var runtime = CqrsRuntimeFactory.CreateRuntime(provider, new TestLogger());
        var task = runtime.PublishAsync(new HotPathNotification("sync"));

        Assert.That(task.IsCompletedSuccessfully, Is.True);
        Assert.That(order, Is.EqualTo(["first:sync", "second:sync"]));

        order.Clear();
        var publisher = new SequentialNotificationPublisher();
        var context = new DirectPublishContext(
            new HotPathNotification("direct"),
            [new SyncHandler("a", order), new SyncHandler("b", order)]);
        var directTask = publisher.PublishAsync(context);

        Assert.That(directTask.IsCompletedSuccessfully, Is.True);
        Assert.That(order, Is.EqualTo(["a:direct", "b:direct"]));
    }

    /// <summary>
    ///     验证中间处理器异步挂起时，顺序通知发布能无缝切换到异步续传并按序完成后续处理器。
    /// </summary>
    [Test]
    public async Task SequentialNotification_Should_Continue_Asynchronously_In_Order_When_Mid_Handler_Yields()
    {
        var order = new List<string>();
        var provider = new FlexibleServiceProvider();
        provider.SetEnumerable(
            typeof(INotificationHandler<HotPathNotification>),
            new List<INotificationHandler<HotPathNotification>>
            {
                new SyncHandler("first", order),
                new YieldingHandler("second", order),
                new SyncHandler("third", order),
            });

        var runtime = CqrsRuntimeFactory.CreateRuntime(provider, new TestLogger());
        await runtime.PublishAsync(new HotPathNotification("mixed")).ConfigureAwait(false);

        Assert.That(order, Is.EqualTo(["first:mixed", "second:mixed", "third:mixed"]));

        order.Clear();
        var publisher = new SequentialNotificationPublisher();
        var context = new DirectPublishContext(
            new HotPathNotification("direct-mixed"),
            [new SyncHandler("a", order), new YieldingHandler("b", order), new SyncHandler("c", order)]);
        await publisher.PublishAsync(context).ConfigureAwait(false);

        Assert.That(order, Is.EqualTo(["a:direct-mixed", "b:direct-mixed", "c:direct-mixed"]));
    }

    /// <summary>
    ///     验证顺序通知在同步抛出、已失败 ValueTask、异步抛出与已取消场景下均立即停止且不执行后续处理器。
    /// </summary>
    [Test]
    public async Task SequentialNotification_Should_Stop_On_First_Failure_Across_All_Failure_Modes()
    {
        var scenarios = new Func<List<string>, INotificationHandler<HotPathNotification>>[]
        {
            static order => new SyncThrowingHandler(order),
            static order => new FaultedValueTaskHandler(order),
            static order => new AsyncThrowingHandler(order),
        };

        foreach (var factory in scenarios)
        {
            var order = new List<string>();
            var provider = new FlexibleServiceProvider();
            provider.SetEnumerable(
                typeof(INotificationHandler<HotPathNotification>),
                new[] { factory(order), new SyncHandler("tail", order) });

            var runtime = CqrsRuntimeFactory.CreateRuntime(provider, new TestLogger());
            var task = runtime.PublishAsync(new HotPathNotification("fail"));

            await Assert.ThrowsAsync<InvalidOperationException>(async () => await task.ConfigureAwait(false)).ConfigureAwait(false);
            Assert.That(order, Is.EqualTo(["boom"]));
        }

        var canceledOrder = new List<string>();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync().ConfigureAwait(false);
        var canceledProvider = new FlexibleServiceProvider();
        canceledProvider.SetEnumerable(
            typeof(INotificationHandler<HotPathNotification>),
            new INotificationHandler<HotPathNotification>[]
            {
                new CanceledValueTaskHandler(canceledOrder, cts.Token),
                new SyncHandler("tail", canceledOrder),
            });

        var canceledRuntime = CqrsRuntimeFactory.CreateRuntime(canceledProvider, new TestLogger());
        var canceledTask = canceledRuntime.PublishAsync(new HotPathNotification("cancel"), cts.Token);
        await Assert.ThrowsAsync<TaskCanceledException>(async () => await canceledTask.ConfigureAwait(false)).ConfigureAwait(false);
        Assert.That(canceledOrder, Is.EqualTo(["canceled"]));
    }

    /// <summary>
    ///     验证同步抛出 <see cref="OperationCanceledException" /> 时保持 canceled 而非 faulted 状态，且不执行后续处理器。
    /// </summary>
    [Test]
    public async Task SequentialNotification_Should_Return_Canceled_ValueTask_When_Handler_Throws_OperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync().ConfigureAwait(false);

        var order = new List<string>();
        var provider = new FlexibleServiceProvider();
        provider.SetEnumerable(
            typeof(INotificationHandler<HotPathNotification>),
            new INotificationHandler<HotPathNotification>[]
            {
                new SyncCancelingHandler(order),
                new SyncHandler("tail", order),
            });

        var runtime = CqrsRuntimeFactory.CreateRuntime(provider, new TestLogger());
        var dispatcherTask = runtime.PublishAsync(new HotPathNotification("sync-cancel"), cts.Token);
        Assert.That(dispatcherTask.IsCanceled, Is.True);
        Assert.That(dispatcherTask.IsFaulted, Is.False);
        Assert.That(order, Is.EqualTo(["sync-canceled"]));

        order.Clear();
        var publisher = new SequentialNotificationPublisher();
        var context = new DirectPublishContext(
            new HotPathNotification("direct-sync-cancel"),
            [new SyncCancelingHandler(order), new SyncHandler("tail", order)]);
        var publisherTask = publisher.PublishAsync(context, cts.Token);
        Assert.That(publisherTask.IsCanceled, Is.True);
        Assert.That(publisherTask.IsFaulted, Is.False);
        Assert.That(order, Is.EqualTo(["sync-canceled"]));
    }

    /// <summary>
    ///     验证空参数调用仍返回带 <see cref="ArgumentNullException" /> 的 faulted ValueTask，保持原 async 契约。
    /// </summary>
    [Test]
    public async Task PublishAsync_Should_Return_Faulted_ValueTask_When_Argument_Is_Null()
    {
        var runtime = CqrsRuntimeFactory.CreateRuntime(new FlexibleServiceProvider(), new TestLogger());
        var dispatcherTask = runtime.PublishAsync<HotPathNotification>(null!);

        Assert.That(dispatcherTask.IsFaulted, Is.True);
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await dispatcherTask.ConfigureAwait(false)).ConfigureAwait(false);

        var publisher = new SequentialNotificationPublisher();
        var publisherTask = publisher.PublishAsync<HotPathNotification>(null!);

        Assert.That(publisherTask.IsFaulted, Is.True);
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await publisherTask.ConfigureAwait(false)).ConfigureAwait(false);
    }

    /// <summary>
    ///     验证不可变链表管道支持重复调用 <c>next</c>（重试）与不调用 <c>next</c>（短路），覆盖 request 与 stream 两条路径。
    /// </summary>
    [Test]
    public async Task Pipelines_Should_Support_Retry_And_ShortCircuit_With_Linked_Steps()
    {
        var handlerCalls = 0;
        var provider = new FlexibleServiceProvider();
        provider.SetSingle(typeof(IRequestHandler<HotPathRequest, int>), new CountingRequestHandler(() => ++handlerCalls));
        provider.SetEnumerable(
            typeof(IPipelineBehavior<HotPathRequest, int>),
            new IPipelineBehavior<HotPathRequest, int>[]
            {
                new RetryingRequestBehavior(attempts: 2),
                new AddingRequestBehavior(delta: 10),
            });

        var runtime = CqrsRuntimeFactory.CreateRuntime(provider, new TestLogger());
        var retriedResult = await runtime.SendAsync<HotPathRequest, int>(new HotPathRequest(1)).ConfigureAwait(false);
        Assert.That(handlerCalls, Is.EqualTo(2));
        Assert.That(retriedResult, Is.EqualTo(12));

        var shortCircuitCalls = 0;
        var shortCircuitProvider = new FlexibleServiceProvider();
        shortCircuitProvider.SetSingle(
            typeof(IRequestHandler<HotPathRequest, int>),
            new CountingRequestHandler(() => ++shortCircuitCalls));
        shortCircuitProvider.SetEnumerable(
            typeof(IPipelineBehavior<HotPathRequest, int>),
            new IPipelineBehavior<HotPathRequest, int>[] { new ShortCircuitRequestBehavior(99) });

        var shortCircuitRuntime = CqrsRuntimeFactory.CreateRuntime(shortCircuitProvider, new TestLogger());
        var shortCircuited = await shortCircuitRuntime.SendAsync<HotPathRequest, int>(new HotPathRequest(1)).ConfigureAwait(false);
        Assert.That(shortCircuitCalls, Is.EqualTo(0));
        Assert.That(shortCircuited, Is.EqualTo(99));

        var streamProvider = new FlexibleServiceProvider();
        streamProvider.SetSingle(typeof(IStreamRequestHandler<HotPathStreamRequest, int>), new CountingStreamHandler());
        streamProvider.SetEnumerable(
            typeof(IStreamPipelineBehavior<HotPathStreamRequest, int>),
            new IStreamPipelineBehavior<HotPathStreamRequest, int>[] { new DoublingStreamBehavior() });

        var streamRuntime = CqrsRuntimeFactory.CreateRuntime(streamProvider, new TestLogger());
        var items = new List<int>();
        await foreach (var value in streamRuntime.CreateStream<HotPathStreamRequest, int>(new HotPathStreamRequest(2)).ConfigureAwait(false))
        {
            items.Add(value);
        }

        Assert.That(items, Is.EqualTo([2, 4]));
    }

    /// <summary>
    ///     验证零拷贝服务集合解析兼容非数组列表、延迟迭代器、<see langword="null" /> 及含空元素的数组（全空时退回零管道直调）。
    /// </summary>
    [Test]
    public async Task ResolveServices_Should_Handle_List_LazyEnumerable_Null_And_NullContainingArrays()
    {
        var order = new List<string>();
        var listProvider = new FlexibleServiceProvider();
        listProvider.SetEnumerable(
            typeof(INotificationHandler<HotPathNotification>),
            new List<object?> { new SyncHandler("l1", order), null, new SyncHandler("l2", order) });
        await CqrsRuntimeFactory.CreateRuntime(listProvider, new TestLogger())
            .PublishAsync(new HotPathNotification("list"))
            .ConfigureAwait(false);
        Assert.That(order, Is.EqualTo(["l1:list", "l2:list"]));

        order.Clear();
        var lazyProvider = new FlexibleServiceProvider();
        lazyProvider.SetEnumerable(
            typeof(INotificationHandler<HotPathNotification>),
            YieldHandlers(new SyncHandler("y1", order), null, new SyncHandler("y2", order)));
        await CqrsRuntimeFactory.CreateRuntime(lazyProvider, new TestLogger())
            .PublishAsync(new HotPathNotification("lazy"))
            .ConfigureAwait(false);
        Assert.That(order, Is.EqualTo(["y1:lazy", "y2:lazy"]));

        var nullProvider = new FlexibleServiceProvider();
        nullProvider.SetEnumerable(typeof(INotificationHandler<HotPathNotification>), sequence: null);
        await CqrsRuntimeFactory.CreateRuntime(nullProvider, new TestLogger())
            .PublishAsync(new HotPathNotification("null"))
            .ConfigureAwait(false);

        var allNullBehaviorProvider = new FlexibleServiceProvider();
        allNullBehaviorProvider.SetSingle(typeof(IRequestHandler<HotPathRequest, int>), new CountingRequestHandler(() => 7));
        allNullBehaviorProvider.SetEnumerable(
            typeof(IPipelineBehavior<HotPathRequest, int>),
            new object?[] { null, null },
            reportIsService: true);

        var allNullRuntime = CqrsRuntimeFactory.CreateRuntime(allNullBehaviorProvider, new TestLogger());
        var directResult = await allNullRuntime.SendAsync<HotPathRequest, int>(new HotPathRequest(0)).ConfigureAwait(false);
        Assert.That(directResult, Is.EqualTo(7));
    }

    private static IEnumerable<object?> YieldHandlers(params object?[] items)
    {
        foreach (var item in items)
            yield return item;
    }

    private sealed record HotPathNotification(string Tag) : INotification;

    private sealed record HotPathRequest(int Seed) : IRequest<int>;

    private sealed record HotPathStreamRequest(int Count) : IStreamRequest<int>;

    private sealed class SyncHandler(string name, List<string> order) : INotificationHandler<HotPathNotification>
    {
        public ValueTask Handle(HotPathNotification notification, CancellationToken cancellationToken)
        {
            order.Add($"{name}:{notification.Tag}");
            return ValueTask.CompletedTask;
        }
    }

    private sealed class YieldingHandler(string name, List<string> order) : INotificationHandler<HotPathNotification>
    {
        public async ValueTask Handle(HotPathNotification notification, CancellationToken cancellationToken)
        {
            await Task.Yield();
            order.Add($"{name}:{notification.Tag}");
        }
    }

    private sealed class SyncThrowingHandler(List<string> order) : INotificationHandler<HotPathNotification>
    {
        public ValueTask Handle(HotPathNotification notification, CancellationToken cancellationToken)
        {
            order.Add("boom");
            throw new InvalidOperationException("sync boom");
        }
    }

    private sealed class FaultedValueTaskHandler(List<string> order) : INotificationHandler<HotPathNotification>
    {
        public ValueTask Handle(HotPathNotification notification, CancellationToken cancellationToken)
        {
            order.Add("boom");
            return ValueTask.FromException(new InvalidOperationException("faulted boom"));
        }
    }

    private sealed class AsyncThrowingHandler(List<string> order) : INotificationHandler<HotPathNotification>
    {
        public async ValueTask Handle(HotPathNotification notification, CancellationToken cancellationToken)
        {
            await Task.Yield();
            order.Add("boom");
            throw new InvalidOperationException("async boom");
        }
    }

    private sealed class CanceledValueTaskHandler(List<string> order, CancellationToken canceledToken)
        : INotificationHandler<HotPathNotification>
    {
        public ValueTask Handle(HotPathNotification notification, CancellationToken cancellationToken)
        {
            order.Add("canceled");
            return ValueTask.FromCanceled(canceledToken);
        }
    }

    private sealed class SyncCancelingHandler(List<string> order) : INotificationHandler<HotPathNotification>
    {
        public ValueTask Handle(HotPathNotification notification, CancellationToken cancellationToken)
        {
            order.Add("sync-canceled");
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class DirectPublishContext(
        HotPathNotification notification,
        IReadOnlyList<object> handlers)
        : NotificationPublishContext<HotPathNotification>(notification, handlers)
    {
        public override ValueTask InvokeHandlerAsync(object handler, CancellationToken cancellationToken)
        {
            return ((INotificationHandler<HotPathNotification>)handler).Handle(Notification, cancellationToken);
        }
    }

    private sealed class CountingRequestHandler(Func<int> nextValue) : IRequestHandler<HotPathRequest, int>
    {
        public ValueTask<int> Handle(HotPathRequest request, CancellationToken cancellationToken)
        {
            return ValueTask.FromResult(nextValue());
        }
    }

    private sealed class RetryingRequestBehavior(int attempts) : IPipelineBehavior<HotPathRequest, int>
    {
        public async ValueTask<int> Handle(
            HotPathRequest message,
            MessageHandlerDelegate<HotPathRequest, int> next,
            CancellationToken cancellationToken)
        {
            var result = 0;
            for (var i = 0; i < attempts; i++)
            {
                result = await next(message, cancellationToken).ConfigureAwait(false);
            }

            return result;
        }
    }

    private sealed class AddingRequestBehavior(int delta) : IPipelineBehavior<HotPathRequest, int>
    {
        public async ValueTask<int> Handle(
            HotPathRequest message,
            MessageHandlerDelegate<HotPathRequest, int> next,
            CancellationToken cancellationToken)
        {
            return await next(message, cancellationToken).ConfigureAwait(false) + delta;
        }
    }

    private sealed class ShortCircuitRequestBehavior(int fixedValue) : IPipelineBehavior<HotPathRequest, int>
    {
        public ValueTask<int> Handle(
            HotPathRequest message,
            MessageHandlerDelegate<HotPathRequest, int> next,
            CancellationToken cancellationToken)
        {
            return ValueTask.FromResult(fixedValue);
        }
    }

    private sealed class CountingStreamHandler : IStreamRequestHandler<HotPathStreamRequest, int>
    {
        public async IAsyncEnumerable<int> Handle(
            HotPathStreamRequest request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            for (var i = 1; i <= request.Count; i++)
            {
                await Task.Yield();
                yield return i;
            }
        }
    }

    private sealed class DoublingStreamBehavior : IStreamPipelineBehavior<HotPathStreamRequest, int>
    {
        public async IAsyncEnumerable<int> Handle(
            HotPathStreamRequest message,
            StreamMessageHandlerDelegate<HotPathStreamRequest, int> next,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (var item in next(message, cancellationToken).WithCancellation(cancellationToken).ConfigureAwait(false))
            {
                yield return item * 2;
            }
        }
    }

    private sealed class FlexibleServiceProvider : IServiceProvider, IServiceProviderIsService
    {
        private readonly Dictionary<Type, object?> _singles = [];
        private readonly Dictionary<Type, object?> _enumerables = [];
        private readonly HashSet<Type> _serviceTypes = [];

        public void SetSingle(Type serviceType, object instance)
        {
            _singles[serviceType] = instance;
            _serviceTypes.Add(serviceType);
        }

        public void SetEnumerable(Type elementType, object? sequence, bool reportIsService = false)
        {
            _enumerables[elementType] = sequence;
            if (reportIsService || sequence is not null)
            {
                _serviceTypes.Add(elementType);
            }
        }

        public object? GetService(Type serviceType)
        {
            if (serviceType.IsGenericType &&
                serviceType.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            {
                var elementType = serviceType.GetGenericArguments()[0];
                return _enumerables.TryGetValue(elementType, out var sequence)
                    ? sequence
                    : Array.Empty<object>();
            }

            return _singles.TryGetValue(serviceType, out var single) ? single : null;
        }

        public bool IsService(Type serviceType) => _serviceTypes.Contains(serviceType);
    }
}
