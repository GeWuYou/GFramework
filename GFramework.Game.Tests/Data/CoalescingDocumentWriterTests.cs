// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Threading;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;
using NUnit.Framework;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 <see cref="CoalescingDocumentWriter{T}" /> 的单通道最新快照合并、刷盘同步、
///     错误传播与恢复、取消隔离以及异步/同步释放契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class CoalescingDocumentWriterTests
{
    private sealed record SnapshotDoc(int Revision, string Label);

    /// <summary>验证高频连续入队会合并尚未开始的中间快照，同时严格保证最终快照落盘。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task EnqueueBurst_Should_CoalesceIntermediateSnapshotsAndPersistFinalState()
    {
        var firstWriteEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirstWrite = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var written = new ConcurrentQueue<int>();

        var writer = new CoalescingDocumentWriter<int>(async (value, _) =>
        {
            written.Enqueue(value);
            if (value == 1)
            {
                firstWriteEntered.TrySetResult();
                await releaseFirstWrite.Task.ConfigureAwait(false);
            }
        });
        await using var configuredWriter = writer.ConfigureAwait(false);

        writer.Enqueue(1);
        await firstWriteEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        for (var i = 2; i <= 50; i++)
        {
            writer.EnqueueWrite(i);
        }

        Assert.That(writer.HasPendingWrites, Is.True);

        releaseFirstWrite.TrySetResult();
        await writer.FlushPendingWritesAsync().ConfigureAwait(false);

        var writtenArray = written.ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(writtenArray[0], Is.EqualTo(1));
            Assert.That(writtenArray[^1], Is.EqualTo(50));
            Assert.That(writtenArray.Length, Is.LessThan(50));
            Assert.That(writer.EnqueuedCount, Is.EqualTo(50));
            Assert.That(writer.CompletedCount, Is.EqualTo(50));
            Assert.That(writer.HasPendingWrites, Is.False);
        });
    }

    /// <summary>验证写入失败会触发错误回调并传播至等待中与后续刷盘调用方，且后续成功写入可恢复健康状态。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task WriteFailure_Should_InvokeCallbackPropagateToFlushAndRecoverOnSubsequentSuccess()
    {
        var shouldFail = true;
        var callbackErrors = new ConcurrentQueue<Exception>();
        var callbackCount = 0;

        var writer = new CoalescingDocumentWriter<string>(
            (doc, _) =>
            {
                if (shouldFail)
                {
                    return Task.FromException(new IOException($"Write failed for {doc}"));
                }

                return Task.CompletedTask;
            },
            onWriteError: ex =>
            {
                callbackErrors.Enqueue(ex);
                if (Interlocked.Increment(ref callbackCount) == 1)
                {
                    // 验证错误回调自身抛异常不会击穿后台工作循环。
                    throw new InvalidOperationException("Callback boom");
                }
            });
        await using var configuredWriter = writer.ConfigureAwait(false);

        // 场景 1：先等待刷盘后触发失败。
        writer.Enqueue("doc-1");
        var firstError = await Assert.ThrowsAsync<IOException>(() => writer.FlushPendingWritesAsync())
            .ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(firstError?.Message, Does.Contain("doc-1"));
            Assert.That(writer.LastError, Is.InstanceOf<IOException>());
            Assert.That(callbackErrors, Has.Count.EqualTo(1));
        });

        // 场景 2：失败已在后台完成后再调用 FlushPendingWritesAsync 仍可观测一次未消费异常。
        writer.Enqueue("doc-2");
        await WaitUntilAsync(() => !writer.HasPendingWrites).ConfigureAwait(false);
        var secondError = await Assert.ThrowsAsync<IOException>(() => writer.FlushPendingWritesAsync())
            .ConfigureAwait(false);
        Assert.That(secondError?.Message, Does.Contain("doc-2"));

        // 异常已被消费，空闲刷盘不应重复抛出旧错。
        await writer.FlushPendingWritesAsync().ConfigureAwait(false);

        // 场景 3：后续成功写入清除 LastError。
        shouldFail = false;
        writer.Enqueue("doc-3");
        await writer.FlushPendingWritesAsync().ConfigureAwait(false);
        Assert.That(writer.LastError, Is.Null);
    }

    /// <summary>验证取消 <see cref="CoalescingDocumentWriter{T}.FlushPendingWritesAsync" /> 仅取消调用方等待，不中断后台落盘。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task FlushPendingWritesAsync_Cancellation_Should_NotAbortBackgroundWrite()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var persisted = 0;

        var writer = new CoalescingDocumentWriter<int>(async (value, _) =>
        {
            started.TrySetResult();
            await release.Task.ConfigureAwait(false);
            Volatile.Write(ref persisted, value);
        });
        await using var configuredWriter = writer.ConfigureAwait(false);

        writer.Enqueue(42);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        using var cts = new CancellationTokenSource();
        var flushTask = writer.FlushPendingWritesAsync(cts.Token);
        await cts.CancelAsync().ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<TaskCanceledException>(() => flushTask).ConfigureAwait(false);

        release.TrySetResult();
        await writer.FlushPendingWritesAsync(CancellationToken.None).ConfigureAwait(false);
        Assert.That(Volatile.Read(ref persisted), Is.EqualTo(42));
    }

    /// <summary>验证 <see cref="CoalescingDocumentWriter{T}.DisposeAsync" /> 优雅排空最终写入，且同步 <see cref="CoalescingDocumentWriter{T}.Dispose" /> 不挂起。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task DisposeAsync_And_SyncDispose_Should_FinishCleanlyWithoutHanging()
    {
        var lastPersisted = 0;
        var gracefulWriter = new CoalescingDocumentWriter<int>(async (value, _) =>
        {
            await Task.Delay(10, _).ConfigureAwait(false);
            Volatile.Write(ref lastPersisted, value);
        });

        gracefulWriter.Enqueue(10);
        gracefulWriter.Enqueue(20);
        await gracefulWriter.DisposeAsync().ConfigureAwait(false);
        await gracefulWriter.DisposeAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(Volatile.Read(ref lastPersisted), Is.EqualTo(20));
            Assert.Throws<ObjectDisposedException>(() => gracefulWriter.Enqueue(30));
            Assert.Throws<ObjectDisposedException>(() => _ = gracefulWriter.FlushPendingWritesAsync());
        });

        var writeStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var observedCancellation = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var syncWriter = new CoalescingDocumentWriter<int>(async (_, ct) =>
        {
            writeStarted.TrySetResult();
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(30), ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                observedCancellation.TrySetResult();
                throw;
            }
        });

        syncWriter.Enqueue(1);
        await writeStarted.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        var pendingFlush = syncWriter.FlushPendingWritesAsync();
        DisposeTwiceSynchronously(syncWriter);

        await observedCancellation.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<ObjectDisposedException>(() => pendingFlush.WaitAsync(TimeSpan.FromSeconds(5)))
            .ConfigureAwait(false);
    }

    private static void DisposeTwiceSynchronously<TDisposable>(TDisposable disposable)
        where TDisposable : IDisposable
    {
        disposable.Dispose();
        disposable.Dispose();
    }

    /// <summary>验证入队后立即同步释放（即使工作者尚未调度启动）也绝不会使刷盘等待者永久挂起。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SyncDispose_ImmediatelyAfterEnqueue_Should_AlwaysSettleFlushWaiters()
    {
        for (var i = 0; i < 16; i++)
        {
            var writer = new CoalescingDocumentWriter<int>(async (_, ct) =>
            {
                await Task.Delay(TimeSpan.FromSeconds(10), ct).ConfigureAwait(false);
            });
            writer.Enqueue(i);
            var flushTask = writer.FlushPendingWritesAsync();
            DisposeTwiceSynchronously(writer);

            try
            {
                await flushTask.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
            }
            catch (ObjectDisposedException)
            {
                // 同步释放提前取消后台写入时，等待者必须被快速结算而非挂起。
            }
        }
    }

    /// <summary>验证未配置错误回调且未显式刷盘时，<see cref="CoalescingDocumentWriter{T}.DisposeAsync" /> 会传播未观测的最终写入异常；配置错误回调时不重复抛出。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task DisposeAsync_Should_PropagateUnobservedFinalWriteErrorWhenNoCallbackConfigured()
    {
        var unobservedWriter = new CoalescingDocumentWriter<string>(
            (_, _) => Task.FromException(new IOException("Unobserved final disk error")));
        unobservedWriter.Enqueue("final-doc");

        var error = await Assert.ThrowsAsync<IOException>(async () =>
            await unobservedWriter.DisposeAsync().ConfigureAwait(false)).ConfigureAwait(false);
        Assert.That(error?.Message, Does.Contain("Unobserved final disk error"));

        Exception? handledError = null;
        var handledWriter = new CoalescingDocumentWriter<string>(
            (_, _) => Task.FromException(new IOException("Observed by callback")),
            onWriteError: ex => handledError = ex);
        handledWriter.Enqueue("callback-doc");
        await handledWriter.DisposeAsync().ConfigureAwait(false);
        Assert.That(handledError, Is.InstanceOf<IOException>());
    }

    /// <summary>验证静态工厂方法与 <see cref="VersionedDocumentStore{T}" /> 及 <see cref="GuardedDocumentSlot{T}" /> 协同落盘最终快照。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task StaticFactories_ForStoreAndForSlot_Should_PersistLatestDocument()
    {
        var storage = new InMemoryStorage();
        using var store = new VersionedDocumentStore<SnapshotDoc>(
            storage,
            "store.json",
            static doc => string.Create(CultureInfo.InvariantCulture, $"{doc.Revision}|{doc.Label}"),
            static raw =>
            {
                var parts = raw.Split('|');
                return DocumentParseResult.Valid(new SnapshotDoc(int.Parse(parts[0], CultureInfo.InvariantCulture), parts[1]));
            });

        var storeWriter = CoalescingDocumentWriter.ForStore(store);
        await using (storeWriter.ConfigureAwait(false))
        {
            storeWriter.Enqueue(new SnapshotDoc(1, "A"));
            storeWriter.Enqueue(new SnapshotDoc(2, "B"));
            storeWriter.Enqueue(new SnapshotDoc(3, "C"));
            await storeWriter.FlushPendingWritesAsync().ConfigureAwait(false);
        }

        var loadedStore = await store.LoadAsync().ConfigureAwait(false);
        Assert.That(loadedStore.Value, Is.EqualTo(new SnapshotDoc(3, "C")));

        var slot = new GuardedDocumentSlot<SnapshotDoc>(
            storage,
            "slot.json",
            static doc => string.Create(CultureInfo.InvariantCulture, $"{doc.Revision}|{doc.Label}"),
            static raw =>
            {
                var parts = raw.Split('|');
                return DocumentParseResult.Valid(new SnapshotDoc(int.Parse(parts[0], CultureInfo.InvariantCulture), parts[1]));
            });
        await using (slot.ConfigureAwait(false))
        {
            _ = await slot.LoadAsync().ConfigureAwait(false);

            var slotWriter = CoalescingDocumentWriter.ForSlot(slot);
            await using (slotWriter.ConfigureAwait(false))
            {
                slotWriter.Enqueue(new SnapshotDoc(10, "X"));
                slotWriter.Enqueue(new SnapshotDoc(11, "Y"));
                await slotWriter.FlushPendingWritesAsync().ConfigureAwait(false);
            }

            Assert.That(slot.Value, Is.EqualTo(new SnapshotDoc(11, "Y")));
        }
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            if (DateTime.UtcNow >= deadline)
            {
                Assert.Fail("Timed out waiting for coalescing writer condition.");
            }

            await Task.Delay(5).ConfigureAwait(false);
        }
    }
}
