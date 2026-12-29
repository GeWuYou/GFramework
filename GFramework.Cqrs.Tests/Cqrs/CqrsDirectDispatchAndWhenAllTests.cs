// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Extensions;
using GFramework.Cqrs.Notification;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace GFramework.Cqrs.Tests.Cqrs;

/// <summary>
///     Verifies <see cref="ICqrsDirectDispatchRuntime" />, zero-allocation <see cref="TaskWhenAllNotificationPublisher" />
///     and cached <c>TaskWhenAll</c> slot paths, and compact 2-4 layer Transient pipeline executors.
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class CqrsDirectDispatchAndWhenAllTests
{
    /// <summary>Singleton runtime exposes direct delegates and handler arrays until disposed.</summary>
    [Test]
    public async Task DirectDispatchRuntime_SingletonExposesDirectHandlesUntilDisposed()
    {
        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddSingleton<IRequestHandler<DirectReq, int>, DirectReqHandler>();
        services.AddSingleton<INotificationHandler<DirectNotice>, SyncNoOpNoticeHandler1>();
        services.AddSingleton<INotificationHandler<DirectNotice>, SyncNoOpNoticeHandler2>();
        services.AddSingleton<IStreamRequestHandler<DirectStream, int>, DirectStreamHandler>();

        var provider = services.BuildServiceProvider();
        var direct = (ICqrsDirectDispatchRuntime)provider.GetRequiredService<ICqrsRuntime>();

        Assert.That(direct.IsDisposed, Is.False);
        Assert.That(direct.TryGetDirectRequestDelegate<DirectReq, int>(out var reqDelegate), Is.True);
        Assert.That(reqDelegate, Is.Not.Null);
        Assert.That(await reqDelegate!(new DirectReq(21), CancellationToken.None).ConfigureAwait(false), Is.EqualTo(42));

        Assert.That(direct.TryGetDirectNotificationHandlers<DirectNotice>(out var handlers, out var mode), Is.True);
        Assert.That(handlers, Has.Length.EqualTo(2));
        Assert.That(mode, Is.EqualTo(CqrsDirectNotificationMode.Sequential));

        Assert.That(direct.TryGetDirectStreamDelegate<DirectStream, int>(out var streamDelegate), Is.True);
        Assert.That(streamDelegate, Is.Not.Null);
        var items = await DrainAsync(streamDelegate!(new DirectStream(3), CancellationToken.None)).ConfigureAwait(false);
        Assert.That(items, Is.EqualTo([1, 2, 3]));

        await provider.DisposeAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(direct.IsDisposed, Is.True);
            Assert.That(direct.TryGetDirectRequestDelegate<DirectReq, int>(out _), Is.False);
            Assert.That(direct.TryGetDirectNotificationHandlers<DirectNotice>(out _, out var disposedMode), Is.False);
            Assert.That(disposedMode, Is.EqualTo(CqrsDirectNotificationMode.None));
            Assert.That(direct.TryGetDirectStreamDelegate<DirectStream, int>(out _), Is.False);
        });
    }

    /// <summary>Transient registrations, manual runtimes, custom publishers, and custom notification invokers decline direct exposure.</summary>
    [Test]
    public async Task DirectDispatchRuntime_DeclinesUnsafeOrCustomPaths()
    {
        var transientServices = new ServiceCollection();
        transientServices.AddCqrsRuntime();
        transientServices.AddTransient<IRequestHandler<DirectReq, int>, DirectReqHandler>();
        transientServices.AddTransient<INotificationHandler<DirectNotice>, SyncNoOpNoticeHandler1>();
        transientServices.AddTransient<IStreamRequestHandler<DirectStream, int>, DirectStreamHandler>();

        await using (var transientProvider = transientServices.BuildServiceProvider())
        {
            var direct = (ICqrsDirectDispatchRuntime)transientProvider.GetRequiredService<ICqrsRuntime>();
            Assert.Multiple(() =>
            {
                Assert.That(direct.TryGetDirectRequestDelegate<DirectReq, int>(out _), Is.False);
                Assert.That(direct.TryGetDirectNotificationHandlers<DirectNotice>(out _, out _), Is.False);
                Assert.That(direct.TryGetDirectStreamDelegate<DirectStream, int>(out _), Is.False);
            });
        }

        var manualServices = new ServiceCollection();
        manualServices.AddSingleton<IRequestHandler<DirectReq, int>, DirectReqHandler>();
        manualServices.AddSingleton<INotificationHandler<DirectNotice>, SyncNoOpNoticeHandler1>();
        manualServices.AddSingleton<IStreamRequestHandler<DirectStream, int>, DirectStreamHandler>();
        await using (var manualProvider = manualServices.BuildServiceProvider())
        {
            var manualDirect = (ICqrsDirectDispatchRuntime)CqrsRuntimeFactory.CreateRuntime(manualProvider);
            Assert.Multiple(() =>
            {
                Assert.That(manualDirect.TryGetDirectRequestDelegate<DirectReq, int>(out _), Is.False);
                Assert.That(manualDirect.TryGetDirectNotificationHandlers<DirectNotice>(out _, out _), Is.False);
                Assert.That(manualDirect.TryGetDirectStreamDelegate<DirectStream, int>(out _), Is.False);
            });
        }

        await AssertDeclinesCustomNotificationPathsAsync().ConfigureAwait(false);
    }

    private static async Task AssertDeclinesCustomNotificationPathsAsync()
    {

        var customPublisherServices = new ServiceCollection();
        customPublisherServices.AddCqrsRuntime();
        customPublisherServices.UseNotificationPublisher<CustomTestPublisher>();
        customPublisherServices.AddSingleton<INotificationHandler<DirectNotice>, SyncNoOpNoticeHandler1>();

        var customPublisherProvider = customPublisherServices.BuildServiceProvider();
        await using (customPublisherProvider.ConfigureAwait(false))
        {
            var direct = (ICqrsDirectDispatchRuntime)customPublisherProvider.GetRequiredService<ICqrsRuntime>();
            Assert.That(direct.TryGetDirectNotificationHandlers<DirectNotice>(out _, out var mode), Is.False);
            Assert.That(mode, Is.EqualTo(CqrsDirectNotificationMode.None));
        }

        var customInvokerServices = new ServiceCollection();
        customInvokerServices.AddCqrsRuntime();
        customInvokerServices.UseTaskWhenAllNotificationPublisher();
        customInvokerServices.AddCqrsHandlers(new CustomInvokerNoticeRegistry());

        var customInvokerProvider = customInvokerServices.BuildServiceProvider();
        await using (customInvokerProvider.ConfigureAwait(false))
        {
            var direct = (ICqrsDirectDispatchRuntime)customInvokerProvider.GetRequiredService<ICqrsRuntime>();
            Assert.That(direct.TryGetDirectNotificationHandlers<CustomInvokerNotice>(out _, out var mode), Is.False);
            Assert.That(mode, Is.EqualTo(CqrsDirectNotificationMode.None));

            CustomInvokerNoticeRegistry.Calls = 0;
            await direct.PublishAsync(new CustomInvokerNotice()).ConfigureAwait(false);
            Assert.That(CustomInvokerNoticeRegistry.Calls, Is.EqualTo(1));
        }

        // Zero-handler notifications decline direct array exposure to preserve debug logging.
        var emptyNoticeServices = new ServiceCollection();
        emptyNoticeServices.AddCqrsRuntime();
        var emptyNoticeProvider = emptyNoticeServices.BuildServiceProvider();
        await using (emptyNoticeProvider.ConfigureAwait(false))
        {
            var direct = (ICqrsDirectDispatchRuntime)emptyNoticeProvider.GetRequiredService<ICqrsRuntime>();
            Assert.That(direct.TryGetDirectNotificationHandlers<EmptyDirectNotice>(out _, out var emptyMode), Is.False);
            Assert.That(emptyMode, Is.EqualTo(CqrsDirectNotificationMode.None));
        }
    }

    /// <summary>Generated CreateDirect descriptors preserve zero-allocation direct notification caching in both built-in modes.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task DirectNotificationInvokerDescriptor_AllowsDirectCachingAndZeroAllocation(bool useTaskWhenAll)
    {
        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        if (useTaskWhenAll)
        {
            services.UseTaskWhenAllNotificationPublisher();
        }

        services.AddCqrsHandlers(new DirectInvokerNoticeRegistry());

        var provider = services.BuildServiceProvider();
        await using (provider.ConfigureAwait(false))
        {
            var runtime = provider.GetRequiredService<ICqrsRuntime>();
            var direct = (ICqrsDirectDispatchRuntime)runtime;
            var expectedMode = useTaskWhenAll
                ? CqrsDirectNotificationMode.TaskWhenAll
                : CqrsDirectNotificationMode.Sequential;

            Assert.Multiple(() =>
            {
                Assert.That(direct.TryGetDirectNotificationHandlers<DirectInvokerNotice>(out var handlers, out var mode), Is.True);
                Assert.That(handlers, Has.Length.EqualTo(2));
                Assert.That(mode, Is.EqualTo(expectedMode));
            });

            var notice = new DirectInvokerNotice();
            await runtime.PublishAsync(notice).ConfigureAwait(false);
            var before = GC.GetAllocatedBytesForCurrentThread();
            var completedSync = CompletedSynchronously(runtime.PublishAsync(notice));
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.Multiple(() =>
            {
                Assert.That(completedSync, Is.True);
                Assert.That(allocated, Is.Zero);
            });
        }
    }

    /// <summary>Synchronous TaskWhenAll notifications allocate zero bytes both directly and through the cached dispatcher slot.</summary>
    [Test]
    public async Task TaskWhenAll_SynchronousHandlers_AllocateZeroBytesInSteadyState()
    {
        var publisher = new TaskWhenAllNotificationPublisher();
        var notice = new DirectNotice();
        var context = new DirectPublishContext(notice, [new SyncNoOpNoticeHandler1(), new SyncNoOpNoticeHandler2()]);

        // Warm up JIT and generic specializations before measuring.
        Assert.That(CompletedSynchronously(publisher.PublishAsync(context)), Is.True);
        var publisherBefore = GC.GetAllocatedBytesForCurrentThread();
        var publisherCompletedSync = CompletedSynchronously(publisher.PublishAsync(context));
        var publisherAllocated = GC.GetAllocatedBytesForCurrentThread() - publisherBefore;

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.UseTaskWhenAllNotificationPublisher();
        services.AddSingleton<INotificationHandler<DirectNotice>, SyncNoOpNoticeHandler1>();
        services.AddSingleton<INotificationHandler<DirectNotice>, SyncNoOpNoticeHandler2>();

        await using var provider = services.BuildServiceProvider();
        var runtime = provider.GetRequiredService<ICqrsRuntime>();
        var direct = (ICqrsDirectDispatchRuntime)runtime;

        Assert.That(direct.TryGetDirectNotificationHandlers<DirectNotice>(out var cached, out var mode), Is.True);
        Assert.That(cached, Has.Length.EqualTo(2));
        Assert.That(mode, Is.EqualTo(CqrsDirectNotificationMode.TaskWhenAll));

        await runtime.PublishAsync(notice).ConfigureAwait(false);
        var slotBefore = GC.GetAllocatedBytesForCurrentThread();
        var slotCompletedSync = CompletedSynchronously(runtime.PublishAsync(notice));
        var slotAllocated = GC.GetAllocatedBytesForCurrentThread() - slotBefore;

        Assert.Multiple(() =>
        {
            Assert.That(publisherCompletedSync, Is.True);
            Assert.That(publisherAllocated, Is.Zero);
            Assert.That(slotCompletedSync, Is.True);
            Assert.That(slotAllocated, Is.Zero);
        });
    }

    /// <summary>TaskWhenAll runs every handler and handles single, multi-sync, mixed sync/async failures, and sync cancellation.</summary>
    [Test]
    public async Task TaskWhenAllNotificationPublisher_HandlesAllExceptionAndCancellationShapes()
    {
        var publisher = new TaskWhenAllNotificationPublisher();
        var notice = new DirectNotice();

        // 1. Single synchronous exception: remaining handler still executes and exception is unwrapped.
        var executed = new List<string>();
        var singleTask = publisher.PublishAsync(new DirectPublishContext(
            notice,
            [new SyncThrowHandler("only", executed), new RecordingHandler("tail", executed)]));
        Assert.That(singleTask.IsFaulted, Is.True);
        Assert.That(executed, Is.EqualTo(["only", "tail"]));
        var singleEx = await Assert.ThrowsAsync<InvalidOperationException>(async () => await singleTask.ConfigureAwait(false)).ConfigureAwait(false);
        Assert.That(singleEx!.Message, Is.EqualTo("only"));

        // 2. Multiple synchronous exceptions: all run and aggregate.
        executed.Clear();
        var multiSyncTask = publisher.PublishAsync(new DirectPublishContext(
            notice,
            [new SyncThrowHandler("e1", executed), new RecordingHandler("mid", executed), new SyncThrowHandler("e2", executed)]));
        Assert.That(multiSyncTask.IsFaulted, Is.True);
        Assert.That(executed, Is.EqualTo(["e1", "mid", "e2"]));
        var multiSyncEx = await Assert.ThrowsAsync<AggregateException>(async () => await multiSyncTask.ConfigureAwait(false)).ConfigureAwait(false);
        Assert.That(multiSyncEx!.InnerExceptions.Select(static e => e.Message), Is.EquivalentTo(["e1", "e2"]));

        // 3. Mixed sync exception + async exception + sync ok: all start concurrently and aggregate.
        executed.Clear();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var mixedTask = publisher.PublishAsync(new DirectPublishContext(
            notice,
            [
                new SyncThrowHandler("sync-e", executed),
                new AsyncThrowAfterGateHandler("async-e", gate.Task, executed),
                new RecordingHandler("ok", executed),
            ]));
        Assert.That(executed, Is.EqualTo(["sync-e", "async-e:start", "ok"]));
        gate.SetResult();
        var mixedEx = await Assert.ThrowsAsync<AggregateException>(async () => await mixedTask.ConfigureAwait(false)).ConfigureAwait(false);
        Assert.That(mixedEx!.InnerExceptions.Select(static e => e.Message), Is.EquivalentTo(["sync-e", "async-e"]));

        // 4. Single sync OperationCanceledException: all run and return canceled ValueTask (not faulted).
        executed.Clear();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync().ConfigureAwait(false);
        var cancelTask = publisher.PublishAsync(
            new DirectPublishContext(
                notice,
                [new SyncCancelHandler("cancel", executed), new RecordingHandler("after-cancel", executed)]),
            cts.Token);
        Assert.Multiple(() =>
        {
            Assert.That(cancelTask.IsCanceled, Is.True);
            Assert.That(cancelTask.IsFaulted, Is.False);
            Assert.That(executed, Is.EqualTo(["cancel", "after-cancel"]));
        });
    }

    /// <summary>TaskWhenAll matches Task.WhenAll precedence across multi-cancel, single-fault+cancel, and multi-fault+cancel outcomes.</summary>
    [Test]
    public async Task TaskWhenAll_MatchesTaskWhenAllCancellationPrecedence()
    {
        var publisher = new TaskWhenAllNotificationPublisher();
        var notice = new DirectNotice();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync().ConfigureAwait(false);

        await AssertPublisherCancellationPrecedenceAsync(publisher, notice, cts.Token).ConfigureAwait(false);
        await AssertSlotCancellationPrecedenceAsync(notice, cts.Token).ConfigureAwait(false);
    }

    private static async Task AssertPublisherCancellationPrecedenceAsync(
        TaskWhenAllNotificationPublisher publisher,
        DirectNotice notice,
        CancellationToken canceledToken)
    {
        // 1. Multiple cancellations (sync + async) -> Canceled ValueTask, not AggregateException.
        var executed = new List<string>();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var multiCancelTask = publisher.PublishAsync(
            new DirectPublishContext(
                notice,
                [
                    new SyncCancelHandler("c1", executed),
                    new AsyncCancelAfterGateHandler("c2", gate.Task, executed, canceledToken),
                ]),
            canceledToken);
        gate.SetResult();
        var canceledEx = await Assert.ThrowsAsync<OperationCanceledException>(async () => await multiCancelTask.ConfigureAwait(false)).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(canceledEx, Is.Not.Null);
            Assert.That(canceledEx!.CancellationToken, Is.EqualTo(canceledToken));
            Assert.That(executed, Is.EqualTo(["c1", "c2:start"]));
        });

        // 2. One fault + cancellation (sync) -> exact single fault, not AggregateException.
        executed.Clear();
        var singleFaultAndCancel = publisher.PublishAsync(
            new DirectPublishContext(
                notice,
                [new SyncCancelHandler("c", executed), new SyncThrowHandler("biz", executed)]),
            canceledToken);
        Assert.Multiple(() =>
        {
            Assert.That(singleFaultAndCancel.IsFaulted, Is.True);
            Assert.That(singleFaultAndCancel.IsCanceled, Is.False);
            Assert.That(executed, Is.EqualTo(["c", "biz"]));
        });
        var singleEx = await Assert.ThrowsAsync<InvalidOperationException>(async () => await singleFaultAndCancel.ConfigureAwait(false)).ConfigureAwait(false);
        Assert.That(singleEx!.Message, Is.EqualTo("biz"));

        // 3. Multiple faults + cancellation (sync) -> AggregateException containing only faults.
        executed.Clear();
        var multiFaultAndCancel = publisher.PublishAsync(
            new DirectPublishContext(
                notice,
                [
                    new SyncThrowHandler("biz1", executed),
                    new SyncCancelHandler("c", executed),
                    new SyncThrowHandler("biz2", executed),
                ]),
            canceledToken);
        var aggregate = await Assert.ThrowsAsync<AggregateException>(async () => await multiFaultAndCancel.ConfigureAwait(false)).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(executed, Is.EqualTo(["biz1", "c", "biz2"]));
            Assert.That(aggregate!.InnerExceptions.Select(static e => e.Message), Is.EquivalentTo(["biz1", "biz2"]));
        });
    }

    private static async Task AssertSlotCancellationPrecedenceAsync(DirectNotice notice, CancellationToken canceledToken)
    {
        var executed = new List<string>();
        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.UseTaskWhenAllNotificationPublisher();
        services.AddSingleton<INotificationHandler<DirectNotice>>(new SyncCancelHandler("sc1", executed));
        services.AddSingleton<INotificationHandler<DirectNotice>>(new SyncCancelHandler("sc2", executed));

        var multiCancelProvider = services.BuildServiceProvider();
        await using (multiCancelProvider.ConfigureAwait(false))
        {
            var runtime = multiCancelProvider.GetRequiredService<ICqrsRuntime>();
            var task = runtime.PublishAsync(notice, canceledToken);
            Assert.Multiple(() =>
            {
                Assert.That(task.IsCanceled, Is.True);
                Assert.That(task.IsFaulted, Is.False);
                Assert.That(executed, Is.EqualTo(["sc1", "sc2"]));
            });
        }

        executed.Clear();
        var mixedServices = new ServiceCollection();
        mixedServices.AddCqrsRuntime();
        mixedServices.UseTaskWhenAllNotificationPublisher();
        mixedServices.AddSingleton<INotificationHandler<DirectNotice>>(new SyncThrowHandler("slot-biz", executed));
        mixedServices.AddSingleton<INotificationHandler<DirectNotice>>(new SyncCancelHandler("slot-c", executed));

        var mixedProvider = mixedServices.BuildServiceProvider();
        await using (mixedProvider.ConfigureAwait(false))
        {
            var runtime = mixedProvider.GetRequiredService<ICqrsRuntime>();
            var task = runtime.PublishAsync(notice, canceledToken);
            Assert.Multiple(() =>
            {
                Assert.That(task.IsFaulted, Is.True);
                Assert.That(task.IsCanceled, Is.False);
                Assert.That(executed, Is.EqualTo(["slot-biz", "slot-c"]));
            });
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () => await task.ConfigureAwait(false)).ConfigureAwait(false);
            Assert.That(ex!.Message, Is.EqualTo("slot-biz"));
        }
    }

    /// <summary>Synchronous TaskWhenAll cancellation preserves the exact exception and original uncanceled token.</summary>
    [Test]
    public async Task TaskWhenAll_SynchronousUncanceledTokenCancellation_PreservesOriginalExceptionAndToken()
    {
        using var uncanceledSource = new CancellationTokenSource();
        var uncanceledToken = uncanceledSource.Token;
        var original = new OperationCanceledException("custom-cancel", uncanceledToken);
        var publisher = new TaskWhenAllNotificationPublisher();
        var notice = new DirectNotice();
        var executed = new List<string>();

        var publisherTask = publisher.PublishAsync(
            new DirectPublishContext(
                notice,
                [new ThrowingSpecificExceptionHandler(original, "c1", executed), new RecordingHandler("ok", executed)]),
            CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(publisherTask.IsCanceled, Is.True);
            Assert.That(publisherTask.IsFaulted, Is.False);
            Assert.That(executed, Is.EqualTo(["c1", "ok"]));
        });
        var caughtFromPublisher = await Assert.ThrowsAsync<OperationCanceledException>(
            async () => await publisherTask.ConfigureAwait(false)).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(caughtFromPublisher, Is.SameAs(original));
            Assert.That(caughtFromPublisher!.CancellationToken, Is.EqualTo(uncanceledToken));
        });

        executed.Clear();
        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.UseTaskWhenAllNotificationPublisher();
        services.AddSingleton<INotificationHandler<DirectNotice>>(new ThrowingSpecificExceptionHandler(original, "slot-c1", executed));
        services.AddSingleton<INotificationHandler<DirectNotice>>(new RecordingHandler("slot-ok", executed));

        var provider = services.BuildServiceProvider();
        await using (provider.ConfigureAwait(false))
        {
            var runtime = provider.GetRequiredService<ICqrsRuntime>();
            var slotTask = runtime.PublishAsync(notice, CancellationToken.None);
            Assert.Multiple(() =>
            {
                Assert.That(slotTask.IsCanceled, Is.True);
                Assert.That(slotTask.IsFaulted, Is.False);
                Assert.That(executed, Is.EqualTo(["slot-c1", "slot-ok"]));
            });
            var caughtFromSlot = await Assert.ThrowsAsync<OperationCanceledException>(
                async () => await slotTask.ConfigureAwait(false)).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(caughtFromSlot, Is.SameAs(original));
                Assert.That(caughtFromSlot!.CancellationToken, Is.EqualTo(uncanceledToken));
            });
        }
    }

    /// <summary>Cached TaskWhenAll dispatcher slot preserves mixed sync/async exception aggregation.</summary>
    [Test]
    public async Task TaskWhenAllSlot_AggregatesMixedSyncAndAsyncExceptions()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var executed = new List<string>();

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.UseTaskWhenAllNotificationPublisher();
        services.AddSingleton<INotificationHandler<DirectNotice>>(new SyncThrowHandler("slot-sync", executed));
        services.AddSingleton<INotificationHandler<DirectNotice>>(new AsyncThrowAfterGateHandler("slot-async", gate.Task, executed));
        services.AddSingleton<INotificationHandler<DirectNotice>>(new RecordingHandler("slot-ok", executed));

        await using var provider = services.BuildServiceProvider();
        var runtime = provider.GetRequiredService<ICqrsRuntime>();

        var publishTask = runtime.PublishAsync(new DirectNotice());
        Assert.That(executed, Is.EqualTo(["slot-sync", "slot-async:start", "slot-ok"]));
        gate.SetResult();

        var aggregate = await Assert.ThrowsAsync<AggregateException>(async () => await publishTask.ConfigureAwait(false)).ConfigureAwait(false);
        Assert.That(aggregate!.InnerExceptions.Select(static e => e.Message), Is.EquivalentTo(["slot-sync", "slot-async"]));
    }

    /// <summary>Compact 2, 3, and 4 layer Transient request pipeline chains preserve order and retry semantics.</summary>
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public async Task TransientRequestPipelineCompactChains_PreserveOrderAndRetry(int count)
    {
        var trace = new List<string>();
        var handlerCalls = 0;

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsRequestHandler<ChainReq, int>(_ => new ChainReqHandler(() =>
        {
            handlerCalls++;
            trace.Add("H");
            return handlerCalls;
        }));

        for (var i = 0; i < count; i++)
        {
            var label = "B" + i.ToString(CultureInfo.InvariantCulture);
            if (i == 0)
            {
                services.AddTransient<IPipelineBehavior<ChainReq, int>>(_ => new RetryOuterRequestBehavior(label, trace, attempts: 2));
            }
            else
            {
                services.AddTransient<IPipelineBehavior<ChainReq, int>>(_ => new TraceRequestBehavior(label, trace));
            }
        }

        await using var provider = services.BuildServiceProvider();
        var runtime = provider.GetRequiredService<ICqrsRuntime>();
        var result = await runtime.SendAsync(new ChainReq()).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo(2));
        Assert.That(handlerCalls, Is.EqualTo(2));

        var expected = new List<string> { "B0:in" };
        for (var attempt = 0; attempt < 2; attempt++)
        {
            for (var i = 1; i < count; i++)
                expected.Add("B" + i.ToString(CultureInfo.InvariantCulture) + ":in");
            expected.Add("H");
            for (var i = count - 1; i >= 1; i--)
                expected.Add("B" + i.ToString(CultureInfo.InvariantCulture) + ":out");
        }

        expected.Add("B0:out");
        Assert.That(trace, Is.EqualTo(expected));
    }

    /// <summary>Compact 2, 3, and 4 layer Transient stream pipeline chains preserve order and retry semantics.</summary>
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public async Task TransientStreamPipelineCompactChains_PreserveOrderAndRetry(int count)
    {
        var trace = new List<string>();
        var handlerCalls = 0;

        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsStreamRequestHandler<ChainStream, int>(_ => new ChainStreamHandler(() =>
        {
            handlerCalls++;
            trace.Add("H");
            return handlerCalls;
        }));

        for (var i = 0; i < count; i++)
        {
            var label = "S" + i.ToString(CultureInfo.InvariantCulture);
            if (i == 0)
            {
                services.AddTransient<IStreamPipelineBehavior<ChainStream, int>>(_ => new RetryOuterStreamBehavior(label, trace, attempts: 2));
            }
            else
            {
                services.AddTransient<IStreamPipelineBehavior<ChainStream, int>>(_ => new TraceStreamBehavior(label, trace));
            }
        }

        await using var provider = services.BuildServiceProvider();
        var runtime = provider.GetRequiredService<ICqrsRuntime>();
        var items = await DrainAsync(runtime.CreateStream(new ChainStream())).ConfigureAwait(false);

        Assert.That(items, Is.EqualTo([1, 2]));
        Assert.That(handlerCalls, Is.EqualTo(2));

        var expected = new List<string> { "S0:in" };
        for (var attempt = 0; attempt < 2; attempt++)
        {
            for (var i = 1; i < count; i++)
                expected.Add("S" + i.ToString(CultureInfo.InvariantCulture) + ":in");
            expected.Add("H");
            for (var i = count - 1; i >= 1; i--)
                expected.Add("S" + i.ToString(CultureInfo.InvariantCulture) + ":out");
        }

        expected.Add("S0:out");
        Assert.That(trace, Is.EqualTo(expected));
    }

    /// <summary>Compact 2, 3, and 4 layer Transient request pipeline chains reuse downstream delegates across retries.</summary>
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public async Task TransientRequestPipelineCompactChains_ReuseDownstreamDelegatesOnRetry(int count)
    {
        var observedDelegates = new Dictionary<string, List<Delegate>>(StringComparer.Ordinal);
        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsRequestHandler<ChainReq, int>(_ => new ChainReqHandler(static () => 1));

        for (var i = 0; i < count; i++)
        {
            var label = "B" + i.ToString(CultureInfo.InvariantCulture);
            if (i == 0)
            {
                services.AddTransient<IPipelineBehavior<ChainReq, int>>(_ => new RetryOuterRequestBehavior(label, [], attempts: 2));
            }
            else
            {
                observedDelegates[label] = [];
                services.AddTransient<IPipelineBehavior<ChainReq, int>>(_ => new DelegateCapturingRequestBehavior(observedDelegates[label]));
            }
        }

        var provider = services.BuildServiceProvider();
        await using (provider.ConfigureAwait(false))
        {
            var runtime = provider.GetRequiredService<ICqrsRuntime>();
            _ = await runtime.SendAsync(new ChainReq()).ConfigureAwait(false);
        }

        Assert.Multiple(() =>
        {
            foreach (var entry in observedDelegates)
            {
                Assert.That(entry.Value, Has.Count.EqualTo(2));
                Assert.That(entry.Value[1], Is.SameAs(entry.Value[0]), entry.Key);
            }
        });
    }

    /// <summary>Compact 2, 3, and 4 layer Transient stream pipeline chains reuse downstream delegates across retries.</summary>
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public async Task TransientStreamPipelineCompactChains_ReuseDownstreamDelegatesOnRetry(int count)
    {
        var observedDelegates = new Dictionary<string, List<Delegate>>(StringComparer.Ordinal);
        var services = new ServiceCollection();
        services.AddCqrsRuntime();
        services.AddCqrsStreamRequestHandler<ChainStream, int>(_ => new ChainStreamHandler(static () => 1));

        for (var i = 0; i < count; i++)
        {
            var label = "S" + i.ToString(CultureInfo.InvariantCulture);
            if (i == 0)
            {
                services.AddTransient<IStreamPipelineBehavior<ChainStream, int>>(_ => new RetryOuterStreamBehavior(label, [], attempts: 2));
            }
            else
            {
                observedDelegates[label] = [];
                services.AddTransient<IStreamPipelineBehavior<ChainStream, int>>(_ => new DelegateCapturingStreamBehavior(observedDelegates[label]));
            }
        }

        var provider = services.BuildServiceProvider();
        await using (provider.ConfigureAwait(false))
        {
            var runtime = provider.GetRequiredService<ICqrsRuntime>();
            _ = await DrainAsync(runtime.CreateStream(new ChainStream())).ConfigureAwait(false);
        }

        Assert.Multiple(() =>
        {
            foreach (var entry in observedDelegates)
            {
                Assert.That(entry.Value, Has.Count.EqualTo(2));
                Assert.That(entry.Value[1], Is.SameAs(entry.Value[0]), entry.Key);
            }
        });
    }

    private static bool CompletedSynchronously(ValueTask task) => task.IsCompletedSuccessfully;

    private static async Task<List<T>> DrainAsync<T>(IAsyncEnumerable<T> source)
    {
        var items = new List<T>();
        await foreach (var item in source.ConfigureAwait(false))
        {
            items.Add(item);
        }

        return items;
    }

    private sealed record DirectReq(int Value) : IRequest<int>;

    private sealed record DirectNotice : INotification;

    private sealed record EmptyDirectNotice : INotification;

    private sealed record CustomInvokerNotice : INotification;

    private sealed record DirectInvokerNotice : INotification;

    private sealed record DirectStream(int Count) : IStreamRequest<int>;

    private sealed record ChainReq : IRequest<int>;

    private sealed record ChainStream : IStreamRequest<int>;

    private sealed class DirectReqHandler : IRequestHandler<DirectReq, int>
    {
        /// <inheritdoc />
        public ValueTask<int> Handle(DirectReq request, CancellationToken cancellationToken) =>
            ValueTask.FromResult(request.Value * 2);
    }

    private sealed class SyncNoOpNoticeHandler1 : INotificationHandler<DirectNotice>
    {
        /// <inheritdoc />
        public ValueTask Handle(DirectNotice notification, CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }

    private sealed class SyncNoOpNoticeHandler2 : INotificationHandler<DirectNotice>
    {
        /// <inheritdoc />
        public ValueTask Handle(DirectNotice notification, CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }

    private sealed class CustomInvokerNoticeHandler : INotificationHandler<CustomInvokerNotice>
    {
        /// <inheritdoc />
        public ValueTask Handle(CustomInvokerNotice notification, CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }

    private sealed class DirectInvokerNoticeHandler1 : INotificationHandler<DirectInvokerNotice>
    {
        /// <inheritdoc />
        public ValueTask Handle(DirectInvokerNotice notification, CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }

    private sealed class DirectInvokerNoticeHandler2 : INotificationHandler<DirectInvokerNotice>
    {
        /// <inheritdoc />
        public ValueTask Handle(DirectInvokerNotice notification, CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }

    private sealed class DirectStreamHandler : IStreamRequestHandler<DirectStream, int>
    {
        /// <inheritdoc />
        public async IAsyncEnumerable<int> Handle(
            DirectStream request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            for (var i = 1; i <= request.Count; i++)
            {
                await Task.Yield();
                yield return i;
            }
        }
    }

    private sealed class CustomTestPublisher : INotificationPublisher
    {
        /// <inheritdoc />
        public ValueTask PublishAsync<TNotification>(
            NotificationPublishContext<TNotification> context,
            CancellationToken cancellationToken = default)
            where TNotification : INotification => ValueTask.CompletedTask;
    }

    private sealed class CustomInvokerNoticeRegistry :
        ICqrsHandlerRegistry,
        ICqrsNotificationInvokerProvider,
        IEnumeratesCqrsNotificationInvokerDescriptors
    {
        /// <summary>Gets or sets the invocation count observed by the custom invoker.</summary>
        public static int Calls
        {
            get; set;
        }

        private static readonly CqrsNotificationInvokerDescriptor Descriptor =
            CqrsNotificationInvokerDescriptor.Create<CustomInvokerNotice>(
                typeof(INotificationHandler<CustomInvokerNotice>),
                Invoke);

        private static readonly CqrsNotificationInvokerDescriptorEntry[] Entries =
        [
            new(typeof(CustomInvokerNotice), Descriptor),
        ];

        /// <inheritdoc />
        public void Register(IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger) =>
            services.AddSingleton<INotificationHandler<CustomInvokerNotice>, CustomInvokerNoticeHandler>();

        /// <inheritdoc />
        public bool TryGetDescriptor(Type notificationType, out CqrsNotificationInvokerDescriptor? descriptor)
        {
            if (notificationType == typeof(CustomInvokerNotice))
            {
                descriptor = Descriptor;
                return true;
            }

            descriptor = null;
            return false;
        }

        /// <inheritdoc />
        IReadOnlyList<CqrsNotificationInvokerDescriptorEntry> IEnumeratesCqrsNotificationInvokerDescriptors.GetDescriptors() => Entries;

        private static ValueTask Invoke(object handler, object notification, CancellationToken cancellationToken)
        {
            Calls++;
            return ((INotificationHandler<CustomInvokerNotice>)handler).Handle((CustomInvokerNotice)notification, cancellationToken);
        }
    }

    private sealed class DirectInvokerNoticeRegistry :
        ICqrsHandlerRegistry,
        ICqrsNotificationInvokerProvider,
        IEnumeratesCqrsNotificationInvokerDescriptors
    {
        private static readonly CqrsNotificationInvokerDescriptor Descriptor =
            CqrsNotificationInvokerDescriptor.CreateDirect<DirectInvokerNotice>(
                typeof(INotificationHandler<DirectInvokerNotice>),
                Invoke);

        private static readonly CqrsNotificationInvokerDescriptorEntry[] Entries =
        [
            new(typeof(DirectInvokerNotice), Descriptor),
        ];

        /// <inheritdoc />
        public void Register(IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger)
        {
            services.AddSingleton<INotificationHandler<DirectInvokerNotice>, DirectInvokerNoticeHandler1>();
            services.AddSingleton<INotificationHandler<DirectInvokerNotice>, DirectInvokerNoticeHandler2>();
        }

        /// <inheritdoc />
        public bool TryGetDescriptor(Type notificationType, out CqrsNotificationInvokerDescriptor? descriptor)
        {
            if (notificationType == typeof(DirectInvokerNotice))
            {
                descriptor = Descriptor;
                return true;
            }

            descriptor = null;
            return false;
        }

        /// <inheritdoc />
        IReadOnlyList<CqrsNotificationInvokerDescriptorEntry> IEnumeratesCqrsNotificationInvokerDescriptors.GetDescriptors() => Entries;

        private static ValueTask Invoke(object handler, object notification, CancellationToken cancellationToken) =>
            ((INotificationHandler<DirectInvokerNotice>)handler).Handle((DirectInvokerNotice)notification, cancellationToken);
    }

    private sealed class DirectPublishContext(DirectNotice notification, IReadOnlyList<object> handlers)
        : NotificationPublishContext<DirectNotice>(notification, handlers)
    {
        /// <inheritdoc />
        public override ValueTask InvokeHandlerAsync(object handler, CancellationToken cancellationToken) =>
            ((INotificationHandler<DirectNotice>)handler).Handle(Notification, cancellationToken);
    }

    private sealed class RecordingHandler(string label, List<string> executed) : INotificationHandler<DirectNotice>
    {
        /// <inheritdoc />
        public ValueTask Handle(DirectNotice notification, CancellationToken cancellationToken)
        {
            executed.Add(label);
            return ValueTask.CompletedTask;
        }
    }

    private sealed class SyncThrowHandler(string message, List<string> executed) : INotificationHandler<DirectNotice>
    {
        /// <inheritdoc />
        public ValueTask Handle(DirectNotice notification, CancellationToken cancellationToken)
        {
            executed.Add(message);
            throw new InvalidOperationException(message);
        }
    }

    private sealed class ThrowingSpecificExceptionHandler(Exception toThrow, string label, List<string> executed)
        : INotificationHandler<DirectNotice>
    {
        /// <inheritdoc />
        public ValueTask Handle(DirectNotice notification, CancellationToken cancellationToken)
        {
            executed.Add(label);
            throw toThrow;
        }
    }

    private sealed class SyncCancelHandler(string label, List<string> executed) : INotificationHandler<DirectNotice>
    {
        /// <inheritdoc />
        public ValueTask Handle(DirectNotice notification, CancellationToken cancellationToken)
        {
            executed.Add(label);
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class AsyncCancelAfterGateHandler(
        string label,
        Task gate,
        List<string> executed,
        CancellationToken token) : INotificationHandler<DirectNotice>
    {
        /// <inheritdoc />
        public async ValueTask Handle(DirectNotice notification, CancellationToken cancellationToken)
        {
            executed.Add(label + ":start");
            await gate.ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
        }
    }

    private sealed class AsyncThrowAfterGateHandler(string message, Task gate, List<string> executed) : INotificationHandler<DirectNotice>
    {
        /// <inheritdoc />
        public async ValueTask Handle(DirectNotice notification, CancellationToken cancellationToken)
        {
            executed.Add(message + ":start");
            await gate.ConfigureAwait(false);
            throw new InvalidOperationException(message);
        }
    }

    private sealed class ChainReqHandler(Func<int> onCall) : IRequestHandler<ChainReq, int>
    {
        /// <inheritdoc />
        public ValueTask<int> Handle(ChainReq request, CancellationToken cancellationToken) => ValueTask.FromResult(onCall());
    }

    private sealed class DelegateCapturingRequestBehavior(List<Delegate> observed) : IPipelineBehavior<ChainReq, int>
    {
        /// <inheritdoc />
        public ValueTask<int> Handle(
            ChainReq message,
            MessageHandlerDelegate<ChainReq, int> next,
            CancellationToken cancellationToken)
        {
            observed.Add(next);
            return next(message, cancellationToken);
        }
    }

    private sealed class DelegateCapturingStreamBehavior(List<Delegate> observed) : IStreamPipelineBehavior<ChainStream, int>
    {
        /// <inheritdoc />
        public IAsyncEnumerable<int> Handle(
            ChainStream message,
            StreamMessageHandlerDelegate<ChainStream, int> next,
            CancellationToken cancellationToken)
        {
            observed.Add(next);
            return next(message, cancellationToken);
        }
    }

    private sealed class TraceRequestBehavior(string name, List<string> trace) : IPipelineBehavior<ChainReq, int>
    {
        /// <inheritdoc />
        public async ValueTask<int> Handle(
            ChainReq message,
            MessageHandlerDelegate<ChainReq, int> next,
            CancellationToken cancellationToken)
        {
            trace.Add(name + ":in");
            var result = await next(message, cancellationToken).ConfigureAwait(false);
            trace.Add(name + ":out");
            return result;
        }
    }

    private sealed class RetryOuterRequestBehavior(string name, List<string> trace, int attempts) : IPipelineBehavior<ChainReq, int>
    {
        /// <inheritdoc />
        public async ValueTask<int> Handle(
            ChainReq message,
            MessageHandlerDelegate<ChainReq, int> next,
            CancellationToken cancellationToken)
        {
            trace.Add(name + ":in");
            var result = 0;
            for (var i = 0; i < attempts; i++)
            {
                result = await next(message, cancellationToken).ConfigureAwait(false);
            }

            trace.Add(name + ":out");
            return result;
        }
    }

    private sealed class ChainStreamHandler(Func<int> onCall) : IStreamRequestHandler<ChainStream, int>
    {
        /// <inheritdoc />
        public async IAsyncEnumerable<int> Handle(
            ChainStream request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            yield return onCall();
        }
    }

    private sealed class TraceStreamBehavior(string name, List<string> trace) : IStreamPipelineBehavior<ChainStream, int>
    {
        /// <inheritdoc />
        public async IAsyncEnumerable<int> Handle(
            ChainStream message,
            StreamMessageHandlerDelegate<ChainStream, int> next,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            trace.Add(name + ":in");
            await foreach (var item in next(message, cancellationToken).WithCancellation(cancellationToken).ConfigureAwait(false))
            {
                yield return item;
            }

            trace.Add(name + ":out");
        }
    }

    private sealed class RetryOuterStreamBehavior(string name, List<string> trace, int attempts) : IStreamPipelineBehavior<ChainStream, int>
    {
        /// <inheritdoc />
        public async IAsyncEnumerable<int> Handle(
            ChainStream message,
            StreamMessageHandlerDelegate<ChainStream, int> next,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            trace.Add(name + ":in");
            for (var i = 0; i < attempts; i++)
            {
                await foreach (var item in next(message, cancellationToken).WithCancellation(cancellationToken).ConfigureAwait(false))
                {
                    yield return item;
                }
            }

            trace.Add(name + ":out");
        }
    }
}
