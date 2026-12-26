// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Threading;
using Arch.Core;
using GFramework.Ecs.Arch.Abstractions;

namespace GFramework.Ecs.Arch.Tests.Ecs;

/// <summary>
///     Verifies host-context marshaling and cooperative cancellation for <see cref="ContextRuntimeLifetime" />.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ContextRuntimeLifetimeTests
{
    /// <summary>
    ///     Verifies normal initialization and shutdown execute on the host context thread and support idempotent disposal.
    /// </summary>
    [Test]
    public async Task InitializeAndStop_MarshalToHostContextAndDisposeCleanly()
    {
        using var context = new DedicatedHostContext();
        using var world = World.Create();
        var runtime = new ArchRuntime(world, []);
        var createdThread = 0;

        await using var lifetime = new ContextRuntimeLifetime(
            () =>
            {
                createdThread = Environment.CurrentManagedThreadId;
                return runtime;
            },
            context);

        await lifetime.InitializeAsync().ConfigureAwait(false);
        await lifetime.StopAsync().ConfigureAwait(false);
        await lifetime.DisposeAsync().ConfigureAwait(false);

        Assert.That(createdThread, Is.EqualTo(context.ThreadId));
    }

    /// <summary>
    ///     Verifies a pre-canceled token cancels <see cref="ContextRuntimeLifetime.InitializeAsync" /> without posting work
    ///     to the host context.
    /// </summary>
    [Test]
    public async Task InitializeAsync_WithPreCanceledToken_DoesNotPostToHostContext()
    {
        var context = new ManualPumpContext();
        var factoryCalls = 0;
        var lifetime = new ContextRuntimeLifetime(
            () =>
            {
                factoryCalls++;
                throw new InvalidOperationException("Should never execute.");
            },
            context);

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAsync<TaskCanceledException>(async () =>
            await lifetime.InitializeAsync(cts.Token).ConfigureAwait(false)).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(context.PostedCount, Is.Zero);
            Assert.That(factoryCalls, Is.Zero);
        });
    }

    /// <summary>
    ///     Verifies canceling <see cref="ContextRuntimeLifetime.InitializeAsync" /> while the host context is stalled
    ///     unblocks promptly and prevents late execution if the queue later drains.
    /// </summary>
    [Test]
    public async Task InitializeAsync_CanceledWhileHostStalled_CancelsPromptlyAndSkipsLateCallback()
    {
        var context = new ManualPumpContext();
        var factoryCalls = 0;
        var lifetime = new ContextRuntimeLifetime(
            () =>
            {
                factoryCalls++;
                throw new InvalidOperationException("Late callback must not run.");
            },
            context);

        using var cts = new CancellationTokenSource();
        var initTask = lifetime.InitializeAsync(cts.Token);
        Assert.That(context.PostedCount, Is.EqualTo(1));
        await cts.CancelAsync();
        await Assert.ThrowsAsync<TaskCanceledException>(async () => await initTask.ConfigureAwait(false))
            .ConfigureAwait(false);

        context.DrainAll();
        Assert.That(factoryCalls, Is.Zero);
    }

    /// <summary>
    ///     Verifies canceling <see cref="ContextRuntimeLifetime.StopAsync" /> and <see cref="ContextRuntimeLifetime.DestroyAsync" />
    ///     via explicit token or configured <c>shutdownToken</c> unblocks promptly on a stalled host context.
    /// </summary>
    [Test]
    public async Task StopAndDestroyAsync_CancelPromptlyWhenHostContextStopsPumping()
    {
        var context = new ManualPumpContext();
        using var world = World.Create();
        var runtime = new ArchRuntime(world, []);
        using var shutdownCts = new CancellationTokenSource();

        var lifetime = new ContextRuntimeLifetime(() => runtime, context, shutdownCts.Token);
        var initTask = lifetime.InitializeAsync(CancellationToken.None);
        context.DrainAll();
        await initTask.ConfigureAwait(false);

        using var explicitStopCts = new CancellationTokenSource();
        var explicitStopTask = lifetime.StopAsync(explicitStopCts.Token);
        await explicitStopCts.CancelAsync().ConfigureAwait(false);
        await Assert.ThrowsAsync<TaskCanceledException>(async () => await explicitStopTask.ConfigureAwait(false))
            .ConfigureAwait(false);

        var destroyTask = lifetime.DestroyAsync().AsTask();
        await shutdownCts.CancelAsync().ConfigureAwait(false);
        await Assert.ThrowsAsync<TaskCanceledException>(async () => await destroyTask.ConfigureAwait(false))
            .ConfigureAwait(false);

        // Drain late canceled stop callbacks and then cleanly stop on the owning thread.
        context.DrainAll();
        var finalStopTask = lifetime.StopAsync(CancellationToken.None);
        await Assert.ThrowsAsync<TaskCanceledException>(async () => await finalStopTask.ConfigureAwait(false))
            .ConfigureAwait(false);

        // Direct stop with a fresh lifetime finishes cleanly when the host context pumps.
        using var freshContext = new DedicatedHostContext();
        using var freshWorld = World.Create();
        var freshRuntime = new ArchRuntime(freshWorld, []);
        var freshLifetime = new ContextRuntimeLifetime(() => freshRuntime, freshContext);
        try
        {
            await freshLifetime.InitializeAsync(CancellationToken.None).ConfigureAwait(false);
            await freshLifetime.StopAsync(CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            await freshLifetime.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    ///     Verifies that once a posted initialization callback has begun executing on the host thread, cancellation joins
    ///     its completion instead of abandoning in-flight native work.
    /// </summary>
    [Test]
    public async Task InitializeAsync_CanceledDuringActiveCallback_JoinsInFlightExecution()
    {
        using var context = new DedicatedHostContext();
        using var world = World.Create();
        using var entered = new ManualResetEventSlim(initialState: false);
        using var release = new ManualResetEventSlim(initialState: false);
        var completed = false;

        var runtime = new ArchRuntime(world, []);
        await using var lifetime = new ContextRuntimeLifetime(
            () =>
            {
                entered.Set();
                release.Wait();
                completed = true;
                return runtime;
            },
            context);

        using var cts = new CancellationTokenSource();
        var initTask = lifetime.InitializeAsync(cts.Token);
        Assert.That(entered.Wait(TimeSpan.FromSeconds(5), cts.Token), Is.True);
        await cts.CancelAsync();
        Assert.That(initTask.IsCompleted, Is.False);

        release.Set();
        await initTask.ConfigureAwait(false);
        Assert.That(completed, Is.True);
    }

    /// <summary>
    ///     Verifies calling <see cref="ContextRuntimeLifetime.StopAsync" /> before initialization completes immediately
    ///     without posting to a stalled context.
    /// </summary>
    [Test]
    public async Task StopAsync_BeforeInitialize_CompletesWithoutPosting()
    {
        var context = new ManualPumpContext();
        var lifetime = new ContextRuntimeLifetime(() => throw new InvalidOperationException("Unused"), context);

        await lifetime.StopAsync().ConfigureAwait(false);
        await lifetime.DestroyAsync().ConfigureAwait(false);

        Assert.That(context.PostedCount, Is.Zero);
    }

    /// <summary>Manual synchronization context that queues callbacks until explicitly drained.</summary>
    private sealed class ManualPumpContext : SynchronizationContext
    {
        private readonly ConcurrentQueue<(SendOrPostCallback Callback, object? State)> _queue = new();

        /// <summary>Gets the number of posted callbacks currently queued.</summary>
        public int PostedCount => _queue.Count;

        /// <inheritdoc />
        public override void Post(SendOrPostCallback d, object? state) => _queue.Enqueue((d, state));

        /// <summary>Drains and executes all currently queued callbacks on the calling thread.</summary>
        public void DrainAll()
        {
            var previous = Current;
            SetSynchronizationContext(this);
            try
            {
                while (_queue.TryDequeue(out var item))
                {
                    item.Callback(item.State);
                }
            }
            finally
            {
                SetSynchronizationContext(previous);
            }
        }
    }

    /// <summary>Dedicated single-thread host synchronization context for marshaling tests.</summary>
    private sealed class DedicatedHostContext : SynchronizationContext, IDisposable
    {
        private readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> _queue = [];
        private readonly Thread _thread;

        /// <summary>Starts the dedicated host dispatcher thread.</summary>
        public DedicatedHostContext()
        {
            _thread = new Thread(() =>
            {
                SetSynchronizationContext(this);
                foreach (var (callback, state) in _queue.GetConsumingEnumerable())
                {
                    callback(state);
                }
            });
            _thread.Start();
        }

        /// <summary>Gets the managed thread identifier of the host thread.</summary>
        public int ThreadId => _thread.ManagedThreadId;

        /// <inheritdoc />
        public override void Post(SendOrPostCallback d, object? state) => _queue.Add((d, state));

        /// <inheritdoc />
        public void Dispose()
        {
            _queue.CompleteAdding();
            _thread.Join();
            _queue.Dispose();
        }
    }
}
