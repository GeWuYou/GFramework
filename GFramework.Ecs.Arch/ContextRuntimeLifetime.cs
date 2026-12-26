// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using GFramework.Core.Abstractions.Lifecycle;

namespace GFramework.Ecs.Arch;

/// <summary>
///     Activates, initializes, and stops an <see cref="IArchRuntime" /> on an explicit host
///     <see cref="SynchronizationContext" /> with cooperative <see cref="CancellationToken" /> support on both startup
///     and shutdown.
/// </summary>
/// <param name="runtimeFactory">Deferred factory resolving the canonical runtime on the owning host context.</param>
/// <param name="hostContext">The host dispatcher that owns all native ECS lifecycle calls.</param>
/// <param name="shutdownToken">
///     Optional default cancellation token observed by <see cref="DestroyAsync" />, <see cref="DisposeAsync" />, and
///     <see cref="StopAsync" /> when shutting down on a stalled or unavailable host context.
/// </param>
public sealed class ContextRuntimeLifetime(
    Func<IArchRuntime> runtimeFactory,
    SynchronizationContext hostContext,
    CancellationToken shutdownToken = default)
    : IAsyncInitializable, IAsyncDestroyable, IAsyncDisposable
{
    private readonly Func<IArchRuntime> _runtimeFactory =
        runtimeFactory ?? throw new ArgumentNullException(nameof(runtimeFactory));

    private readonly SynchronizationContext _hostContext =
        hostContext ?? throw new ArgumentNullException(nameof(hostContext));

    private readonly CancellationToken _shutdownToken = shutdownToken;
    private IArchRuntime? _runtime;

    /// <inheritdoc />
    public Task InitializeAsync(CancellationToken cancellationToken = default) =>
        InvokeAsync(
            () =>
            {
                var runtime = _runtimeFactory();
                Volatile.Write(ref _runtime, runtime);
                runtime.Initialize();
            },
            cancellationToken);

    /// <summary>
    ///     Stops the initialized runtime on the owning host context with cooperative cancellation.
    /// </summary>
    /// <param name="cancellationToken">
    ///     Cancels waiting for the host dispatcher before the stop callback begins executing. Once the callback has begun on
    ///     the host thread, shutdown joins its completion so native stop work is never abandoned mid-flight.
    /// </param>
    /// <returns>A task that completes when the runtime has stopped or when waiting is canceled.</returns>
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (cancellationToken.CanBeCanceled && _shutdownToken.CanBeCanceled && !cancellationToken.Equals(_shutdownToken))
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _shutdownToken);
            await StopCoreAsync(linked.Token).ConfigureAwait(false);
            return;
        }

        var effectiveToken = cancellationToken.CanBeCanceled ? cancellationToken : _shutdownToken;
        await StopCoreAsync(effectiveToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public ValueTask DestroyAsync() => new(StopCoreAsync(_shutdownToken));

    /// <inheritdoc />
    public ValueTask DisposeAsync() => DestroyAsync();

    /// <summary>
    ///     Executes runtime stop on the host context when a runtime has been created.
    /// </summary>
    /// <param name="cancellationToken">The effective shutdown cancellation token.</param>
    /// <returns>A task representing the asynchronous stop operation.</returns>
    private Task StopCoreAsync(CancellationToken cancellationToken)
    {
        var runtime = Volatile.Read(ref _runtime);
        if (runtime is null)
        {
            return cancellationToken.IsCancellationRequested
                ? Task.FromCanceled(cancellationToken)
                : Task.CompletedTask;
        }

        return InvokeAsync(runtime.Stop, cancellationToken);
    }

    /// <summary>
    ///     Marshals <paramref name="action" /> onto the owning host context, honoring pre-execution cancellation while
    ///     joining any callback that has already started running on the host thread.
    /// </summary>
    /// <param name="action">The native runtime operation to run on the host thread.</param>
    /// <param name="cancellationToken">The token that cancels waiting before the posted callback starts.</param>
    /// <returns>A task representing completion or cancellation of the marshaled action.</returns>
    private Task InvokeAsync(Action action, CancellationToken cancellationToken)
    {
        if (ReferenceEquals(SynchronizationContext.Current, _hostContext))
        {
            cancellationToken.ThrowIfCancellationRequested();
            action();
            return Task.CompletedTask;
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }

        return PostAndAwaitAsync(action, cancellationToken);
    }

    /// <summary>
    ///     Posts an invocation to the host context and links cancellation registration for the lifetime of the wait.
    /// </summary>
    private async Task PostAndAwaitAsync(Action action, CancellationToken cancellationToken)
    {
        var invocation = new PendingInvocation(action, cancellationToken);
        var registration = cancellationToken.CanBeCanceled
            ? cancellationToken.Register(static state => ((PendingInvocation)state!).TryCancel(), invocation)
            : default;

        try
        {
            _hostContext.Post(static state => ((PendingInvocation)state!).Execute(), invocation);
            await invocation.Task.ConfigureAwait(false);
        }
        finally
        {
            await registration.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    ///     Coordinates atomic cancellation versus host-thread execution for a single posted callback.
    /// </summary>
    /// <param name="action">The native callback to execute.</param>
    /// <param name="cancellationToken">The token observed until execution begins.</param>
    private sealed class PendingInvocation(Action action, CancellationToken cancellationToken)
    {
        private const int StatePending = 0;
        private const int StateRunning = 1;
        private const int StateCanceled = 2;

        private readonly TaskCompletionSource _completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        private int _state = StatePending;

        /// <summary>
        ///     Gets the task that completes when execution finishes or pending wait is canceled.
        /// </summary>
        public Task Task => _completion.Task;

        /// <summary>
        ///     Attempts to cancel the invocation before the host thread begins executing it.
        /// </summary>
        public void TryCancel()
        {
            if (Interlocked.CompareExchange(ref _state, StateCanceled, StatePending) == StatePending)
            {
                _completion.TrySetCanceled(cancellationToken);
            }
        }

        /// <summary>
        ///     Runs the action on the host thread unless cancellation already claimed the pending invocation.
        /// </summary>
        public void Execute()
        {
            if (Interlocked.CompareExchange(ref _state, StateRunning, StatePending) != StatePending)
            {
                return;
            }

            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                action();
                _completion.TrySetResult();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                _completion.TrySetCanceled(cancellationToken);
            }
            catch (Exception error)
            {
                _completion.TrySetException(error);
            }
        }
    }
}
