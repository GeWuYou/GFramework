// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Notification;
using NUnit.Framework;

namespace GFramework.Cqrs.Tests.Cqrs;

/// <summary>
///     验证 <see cref="SequentialContinueOnExceptionNotificationPublisher" /> 的顺序执行、异常聚合与取消传播契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SequentialContinueOnExceptionNotificationPublisherTests
{
    /// <summary>验证传入空上下文时抛出 ArgumentNullException。</summary>
    [Test]
    public async Task PublishAsync_WithNullContext_ThrowsArgumentNullException()
    {
        var publisher = new SequentialContinueOnExceptionNotificationPublisher();

        await Assert.ThrowsAsync<ArgumentNullException>(async () =>
            await publisher.PublishAsync<TestNotification>(null!).ConfigureAwait(false)).ConfigureAwait(false);
    }

    /// <summary>验证空处理器集合直接同步完成。</summary>
    [Test]
    public async Task PublishAsync_WithEmptyHandlers_CompletesSynchronously()
    {
        var publisher = new SequentialContinueOnExceptionNotificationPublisher();
        var context = new DirectPublishContext([]);

        var task = publisher.PublishAsync(context);

        Assert.That(task.IsCompletedSuccessfully, Is.True);
        await task.ConfigureAwait(false);
    }

    /// <summary>验证数组与非数组列表两种处理器集合都会按严格顺序依次完成每个异步处理器。</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task PublishAsync_WithAsyncHandlers_ExecutesStrictlySequentially(bool useArray)
    {
        var timeline = new List<string>();
        var activeHandlers = 0;
        var maxConcurrency = 0;

        INotificationHandler<TestNotification>[] handlerArray =
        [
            new DelegateHandler(async (_, ct) =>
            {
                var current = Interlocked.Increment(ref activeHandlers);
                maxConcurrency = Math.Max(maxConcurrency, current);
                timeline.Add("h1:start");
                await Task.Delay(25, ct).ConfigureAwait(false);
                timeline.Add("h1:end");
                Interlocked.Decrement(ref activeHandlers);
            }),
            new DelegateHandler(async (_, ct) =>
            {
                var current = Interlocked.Increment(ref activeHandlers);
                maxConcurrency = Math.Max(maxConcurrency, current);
                timeline.Add("h2:start");
                await Task.Yield();
                timeline.Add("h2:end");
                Interlocked.Decrement(ref activeHandlers);
            }),
        ];

        IReadOnlyList<object> handlers = useArray ? handlerArray : new List<object>(handlerArray);
        var publisher = new SequentialContinueOnExceptionNotificationPublisher();

        await publisher.PublishAsync(new DirectPublishContext(handlers)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(maxConcurrency, Is.EqualTo(1));
            Assert.That(timeline, Is.EqualTo(["h1:start", "h1:end", "h2:start", "h2:end"]));
        });
    }

    /// <summary>验证单个处理器失败时仍会执行其余处理器，并抛出包含该异常的 AggregateException。</summary>
    [Test]
    public async Task PublishAsync_WhenSingleHandlerFails_ContinuesAndThrowsAggregateException()
    {
        var order = new List<string>();
        var failure = new InvalidOperationException("single-boom");
        IReadOnlyList<object> handlers =
        [
            new DelegateHandler((_, _) =>
            {
                order.Add("first");
                throw failure;
            }),
            new DelegateHandler((_, _) =>
            {
                order.Add("second");
                return ValueTask.CompletedTask;
            }),
        ];

        var publisher = new SequentialContinueOnExceptionNotificationPublisher();
        var aggregate = await Assert.ThrowsAsync<AggregateException>(async () =>
            await publisher.PublishAsync(new DirectPublishContext(handlers)).ConfigureAwait(false)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(order, Is.EqualTo(["first", "second"]));
            Assert.That(aggregate, Is.Not.Null);
            Assert.That(aggregate!.InnerExceptions, Has.Count.EqualTo(1));
            Assert.That(aggregate.InnerExceptions[0], Is.SameAs(failure));
        });
    }

    /// <summary>验证同步抛出、失败 ValueTask 与异步抛出混合失败时全部处理器均顺序执行并按序聚合异常。</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task PublishAsync_WhenMultipleHandlersFailAcrossSyncAndAsync_AggregatesAllInOrder(bool useArray)
    {
        var order = new List<string>();
        INotificationHandler<TestNotification>[] rawHandlers =
        [
            new DelegateHandler((_, _) =>
            {
                order.Add("sync-throw");
                throw new InvalidOperationException("e1");
            }),
            new DelegateHandler((_, _) =>
            {
                order.Add("faulted-valuetask");
                return ValueTask.FromException(new FormatException("e2"));
            }),
            new DelegateHandler(async (_, ct) =>
            {
                order.Add("async-ok");
                await Task.Yield();
                ct.ThrowIfCancellationRequested();
            }),
            new DelegateHandler(async (_, _) =>
            {
                order.Add("async-throw");
                await Task.Yield();
                throw new InvalidOperationException("e3");
            }),
            new DelegateHandler((_, _) =>
            {
                order.Add("trailing-ok");
                return ValueTask.CompletedTask;
            }),
        ];

        IReadOnlyList<object> handlers = useArray ? rawHandlers : new List<object>(rawHandlers);
        var publisher = new SequentialContinueOnExceptionNotificationPublisher();
        var aggregate = await Assert.ThrowsAsync<AggregateException>(async () =>
            await publisher.PublishAsync(new DirectPublishContext(handlers)).ConfigureAwait(false)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(order, Is.EqualTo(["sync-throw", "faulted-valuetask", "async-ok", "async-throw", "trailing-ok"]));
            Assert.That(aggregate, Is.Not.Null);
            Assert.That(aggregate!.InnerExceptions.Select(static ex => ex.Message), Is.EqualTo(["e1", "e2", "e3"]));
        });
    }

    /// <summary>验证调用方令牌被取消且此前无异常时，立即停止剩余处理器并传播原始 OperationCanceledException。</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task PublishAsync_WhenCallerTokenCancelled_AbortsRemainingHandlersAndPropagatesCancellation(bool asyncCancel)
    {
        using var cts = new CancellationTokenSource();
        var trailingInvoked = false;
        IReadOnlyList<object> handlers =
        [
            new DelegateHandler(async (_, ct) =>
            {
                if (asyncCancel)
                {
                    await Task.Yield();
                }

                await cts.CancelAsync().ConfigureAwait(false);
                ct.ThrowIfCancellationRequested();
            }),
            new DelegateHandler((_, _) =>
            {
                trailingInvoked = true;
                return ValueTask.CompletedTask;
            }),
        ];

        var publisher = new SequentialContinueOnExceptionNotificationPublisher();
        OperationCanceledException? captured = null;
        try
        {
            await publisher.PublishAsync(new DirectPublishContext(handlers), cts.Token).ConfigureAwait(false);
            Assert.Fail("Expected OperationCanceledException.");
        }
        catch (OperationCanceledException exception)
        {
            captured = exception;
        }

        Assert.Multiple(() =>
        {
            Assert.That(trailingInvoked, Is.False);
            Assert.That(captured, Is.Not.Null);
            Assert.That(captured!.CancellationToken, Is.EqualTo(cts.Token));
        });
    }

    /// <summary>验证先有处理器失败随后遇到调用方取消时，中止剩余处理器并同时保留先前失败与取消异常。</summary>
    [Test]
    public async Task PublishAsync_WhenFailurePrecedesCallerCancellation_StopsAndAggregatesBoth()
    {
        using var cts = new CancellationTokenSource();
        var trailingInvoked = false;
        var priorFailure = new InvalidOperationException("prior");
        IReadOnlyList<object> handlers =
        [
            new DelegateHandler((_, _) => throw priorFailure),
            new DelegateHandler(async (_, ct) =>
            {
                await Task.Yield();
                await cts.CancelAsync().ConfigureAwait(false);
                ct.ThrowIfCancellationRequested();
            }),
            new DelegateHandler((_, _) =>
            {
                trailingInvoked = true;
                return ValueTask.CompletedTask;
            }),
        ];

        var publisher = new SequentialContinueOnExceptionNotificationPublisher();
        var aggregate = await Assert.ThrowsAsync<AggregateException>(async () =>
            await publisher.PublishAsync(new DirectPublishContext(handlers), cts.Token).ConfigureAwait(false)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(trailingInvoked, Is.False);
            Assert.That(aggregate, Is.Not.Null);
            Assert.That(aggregate!.InnerExceptions, Has.Count.EqualTo(2));
            Assert.That(aggregate.InnerExceptions[0], Is.SameAs(priorFailure));
            Assert.That(aggregate.InnerExceptions[1], Is.InstanceOf<OperationCanceledException>());
        });
    }

    /// <summary>验证调用方令牌未取消时，处理器内部抛出的 OperationCanceledException 视为普通失败并继续执行后续处理器。</summary>
    [Test]
    public async Task PublishAsync_WhenHandlerThrowsInternalCancellation_ContinuesAndAggregates()
    {
        using var internalCts = new CancellationTokenSource();
        await internalCts.CancelAsync().ConfigureAwait(false);
        var trailingInvoked = false;
        IReadOnlyList<object> handlers =
        [
            new DelegateHandler((_, _) => throw new OperationCanceledException("internal-timeout", internalCts.Token)),
            new DelegateHandler((_, _) =>
            {
                trailingInvoked = true;
                return ValueTask.CompletedTask;
            }),
        ];

        var publisher = new SequentialContinueOnExceptionNotificationPublisher();
        var aggregate = await Assert.ThrowsAsync<AggregateException>(async () =>
            await publisher.PublishAsync(new DirectPublishContext(handlers), CancellationToken.None).ConfigureAwait(false)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(trailingInvoked, Is.True);
            Assert.That(aggregate, Is.Not.Null);
            Assert.That(aggregate!.InnerExceptions, Has.Count.EqualTo(1));
            Assert.That(aggregate.InnerExceptions[0], Is.InstanceOf<OperationCanceledException>());
        });
    }

    /// <summary>单元测试使用的最小通知载体。</summary>
    private sealed record TestNotification : INotification;

    /// <summary>委托驱动的通知处理器测试替身。</summary>
    /// <param name="callback">处理通知的回调委托。</param>
    private sealed class DelegateHandler(Func<TestNotification, CancellationToken, ValueTask> callback)
        : INotificationHandler<TestNotification>
    {
        /// <inheritdoc />
        public ValueTask Handle(TestNotification notification, CancellationToken cancellationToken) =>
            callback(notification, cancellationToken);
    }

    /// <summary>直接调用强类型处理器的最小发布上下文。</summary>
    /// <param name="handlers">当前发布的处理器集合。</param>
    private sealed class DirectPublishContext(IReadOnlyList<object> handlers)
        : NotificationPublishContext<TestNotification>(new TestNotification(), handlers)
    {
        /// <inheritdoc />
        public override ValueTask InvokeHandlerAsync(object handler, CancellationToken cancellationToken) =>
            ((INotificationHandler<TestNotification>)handler).Handle(Notification, cancellationToken);
    }
}
