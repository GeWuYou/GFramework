// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Abstractions.State;

namespace GFramework.Core.State;

public partial class StateMachine
{
    /// <inheritdoc />
    public ValueTask StopAsync(CancellationToken cancellationToken = default)
    {
        RejectReentry();
        if (cancellationToken.IsCancellationRequested)
        {
            return ValueTask.FromCanceled(cancellationToken);
        }

        TaskCompletionSource? completion = null;
        Task stopTask;
        lock (_gate)
        {
            if (_stopTask is null)
            {
                completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                _stopTask = completion.Task;
                _frozen = true;
            }

            stopTask = _stopTask;
        }

        if (completion is not null)
        {
            _ = CompleteStopAsync(completion);
        }

        return cancellationToken.CanBeCanceled
            ? new ValueTask(stopTask.WaitAsync(cancellationToken))
            : new ValueTask(stopTask);
    }

    /// <inheritdoc />
    public ValueTask DestroyAsync() => StopAsync(CancellationToken.None);

    /// <inheritdoc />
    [SuppressMessage("Usage", "CA1816",
        Justification = "Successful shared stop completion suppresses finalization while this entrypoint preserves cached terminal task identity.")]
    public ValueTask DisposeAsync() => StopAsync(CancellationToken.None);

    /// <summary>Select the asynchronous exit callback, including terminal exit.</summary>
    private static Task ExitAsync(IState? state, IState? to, CancellationToken token)
    {
        if (state is IAsyncState asyncState)
        {
            return asyncState.OnExitAsync(to, token);
        }

        state?.OnExit(to);
        return Task.CompletedTask;
    }

    /// <summary>Wait for the active operation, then exit active states leaf-to-root and destroy started states in reverse.</summary>
    [SuppressMessage("Usage", "CA1816",
        Justification = "Business stop and DisposeAsync share one terminal task; finalization is suppressed only after the shared cleanup succeeds.")]
    private async Task CompleteStopAsync(TaskCompletionSource completion)
    {
        await _operation.WaitAsync().ConfigureAwait(true);
        var callbackScope = new CallbackScope();
        _callbackScope.Value = callbackScope;
        var errors = new List<Exception>();
        try
        {
            List<IState> activeSnapshot;
            List<IState> startedSnapshot;
            lock (_gate)
            {
                activeSnapshot = [.. _activeHierarchy];
                startedSnapshot = [.. _started];
            }

            await ExitActiveHierarchyForStopAsync(activeSnapshot, errors).ConfigureAwait(true);
            await DestroyStartedStatesForStopAsync(startedSnapshot, errors).ConfigureAwait(true);
            ResetMachineStateLocked();
        }
        finally
        {
            callbackScope.Deactivate();
            _callbackScope.Value = null;
            _operation.Release();
        }

        if (errors.Count == 0)
        {
            GC.SuppressFinalize(this);
            completion.TrySetResult();
        }
        else
        {
            completion.TrySetException(new AggregateException("State cleanup failed.", errors));
        }
    }

    private static async Task ExitActiveHierarchyForStopAsync(List<IState> activeSnapshot, List<Exception> errors)
    {
        for (var index = activeSnapshot.Count - 1; index >= 0; index--)
        {
            try
            {
                await ExitAsync(activeSnapshot[index], to: null, CancellationToken.None).ConfigureAwait(true);
            }
            catch (Exception error)
            {
                errors.Add(error);
            }
        }
    }

    private static async Task DestroyStartedStatesForStopAsync(List<IState> startedSnapshot, List<Exception> errors)
    {
        for (var index = startedSnapshot.Count - 1; index >= 0; index--)
        {
            try
            {
                if (startedSnapshot[index] is IAsyncDestroyable asyncState)
                {
                    await asyncState.DestroyAsync().ConfigureAwait(true);
                }
                else if (startedSnapshot[index] is IDestroyable state)
                {
                    state.Destroy();
                }
            }
            catch (Exception error)
            {
                errors.Add(error);
            }
        }
    }

    private void ResetMachineStateLocked()
    {
        lock (_gate)
        {
            _current = null;
            _activeHierarchy.Clear();
            _history.Clear();
            _states.Clear();
            _started.Clear();
            _queuedTransitions.Clear();
            StateChanged = null;
        }
    }

    /// <summary>Reject registration changes once an operation has fixed the machine's topology.</summary>
    private void EnsureConfigurable()
    {
        EnsureRunning();
        if (_frozen)
        {
            throw new InvalidOperationException("State registration is frozen.");
        }
    }

    /// <summary>Reject operations after stop starts or a callback has failed.</summary>
    private void EnsureRunning()
    {
        ObjectDisposedException.ThrowIf(_stopTask is not null, nameof(StateMachine));
        if (_fault is not null)
        {
            throw new InvalidOperationException("The state machine has faulted; stop it before creating another.", _fault);
        }
    }

    /// <summary>Waiting for this machine from its own callback would deadlock.</summary>
    private void RejectReentry()
    {
        if (_callbackScope.Value is { IsActive: true })
        {
            throw new InvalidOperationException("State callbacks cannot reenter their own state machine.");
        }
    }

    /// <summary>Inherited execution contexts share this lifetime marker rather than copying a permanent boolean.</summary>
    private sealed class CallbackScope
    {
        private int _active = 1;

        /// <summary>Whether the originating callback still owns the operation boundary.</summary>
        public bool IsActive => Volatile.Read(ref _active) != 0;

        /// <summary>Allow captured child contexts to issue later operations after the callback returns.</summary>
        public void Deactivate() => Interlocked.Exchange(ref _active, 0);
    }
}
