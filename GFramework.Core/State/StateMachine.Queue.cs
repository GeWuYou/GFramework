// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.State;

namespace GFramework.Core.State;

public partial class StateMachine
{
    /// <inheritdoc />
    public void QueueTransition<TState>(bool allowSelfTransition = false) where TState : IState =>
        EnqueueTransition(typeof(TState), allowSelfTransition, payloadInvoker: null);

    /// <inheritdoc />
    public void QueueTransition<TState, TPayload>(TPayload payload, bool allowSelfTransition = false)
        where TState : IState =>
        EnqueueTransition(typeof(TState), allowSelfTransition, new PayloadEntryInvoker<TPayload>(payload));

    /// <inheritdoc />
    public void QueueTransition(Type targetStateType, bool allowSelfTransition = false)
    {
        ArgumentNullException.ThrowIfNull(targetStateType);
        if (!typeof(IState).IsAssignableFrom(targetStateType))
        {
            throw new ArgumentException(
                $"State type {targetStateType.Name} must implement {nameof(IState)}.",
                nameof(targetStateType));
        }

        EnqueueTransition(targetStateType, allowSelfTransition, payloadInvoker: null);
    }

    /// <inheritdoc />
    public async Task<int> ProcessQueuedTransitionsAsync(CancellationToken cancellationToken = default)
    {
        RejectReentry();
        if (!_operation.Wait(0, cancellationToken))
        {
            await _operation.WaitAsync(cancellationToken).ConfigureAwait(true);
        }

        try
        {
            lock (_gate)
            {
                EnsureRunning();
            }

            return await DrainQueuedTransitionsAsync(cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            _operation.Release();
        }
    }

    private void EnqueueTransition(Type targetType, bool allowSelfTransition, IPayloadEntryInvoker? payloadInvoker)
    {
        lock (_gate)
        {
            EnsureRunning();
            if (!_states.TryGetValue(targetType, out var target))
            {
                throw new InvalidOperationException($"State {targetType.Name} is not registered.");
            }

            ValidatePayloadSupport(target, payloadInvoker);
            _queuedTransitions.Enqueue(new QueuedTransition(targetType, allowSelfTransition, payloadInvoker));
        }
    }

    private async Task<int> DrainQueuedTransitionsAsync(CancellationToken token)
    {
        var drainedCount = 0;
        var succeededCount = 0;

        while (true)
        {
            if (!TryDequeueTransitionLocked(drainedCount, token, out var queued, out var target, out var newChain))
            {
                return succeededCount;
            }

            drainedCount++;
            try
            {
                var succeeded = await TransitionAsync(
                    target,
                    newChain,
                    returning: false,
                    queued.AllowSelfTransition,
                    queued.PayloadInvoker,
                    token).ConfigureAwait(true);

                if (succeeded)
                {
                    succeededCount++;
                }
            }
            catch
            {
                ClearQueueIfFaulted();
                throw;
            }
        }
    }

    private bool TryDequeueTransitionLocked(
        int drainedCount,
        CancellationToken token,
        out QueuedTransition queued,
        out IState target,
        out List<IState> newChain)
    {
        lock (_gate)
        {
            if (_queuedTransitions.Count == 0)
            {
                queued = default;
                target = null!;
                newChain = null!;
                return false;
            }

            EnsureRunning();
            if (drainedCount >= _maxQueuedTransitionDepth)
            {
                _queuedTransitions.Clear();
                throw new InvalidOperationException(
                    string.Format(
                        CultureInfo.InvariantCulture,
                        "Queued transition drain exceeded maximum depth of {0}.",
                        _maxQueuedTransitionDepth));
            }

            token.ThrowIfCancellationRequested();
            queued = _queuedTransitions.Dequeue();
            if (!_states.TryGetValue(queued.TargetType, out target!))
            {
                throw new InvalidOperationException($"State {queued.TargetType.Name} is not registered.");
            }

            ValidatePayloadSupport(target, queued.PayloadInvoker);
            ValidateHierarchyTopologyLocked();
            newChain = ResolveHierarchyLocked(target);
            _frozen = true;
            return true;
        }
    }

    private void ClearQueueIfFaulted()
    {
        lock (_gate)
        {
            if (_fault is not null)
            {
                _queuedTransitions.Clear();
            }
        }
    }

    /// <summary>
    ///     Represents a deferred transition request waiting in the FIFO queue.
    /// </summary>
    /// <param name="targetType">Registered concrete target state type.</param>
    /// <param name="allowSelfTransition">Whether transitioning to the currently active state is permitted.</param>
    /// <param name="payloadInvoker">Optional typed payload invoker for target entry.</param>
    [StructLayout(LayoutKind.Auto)]
    private readonly struct QueuedTransition(
        Type targetType,
        bool allowSelfTransition,
        IPayloadEntryInvoker? payloadInvoker)
    {
        /// <summary>
        ///     Gets the registered concrete target state type.
        /// </summary>
        public Type TargetType { get; } = targetType;

        /// <summary>
        ///     Gets a value indicating whether transitioning to the currently active state is permitted.
        /// </summary>
        public bool AllowSelfTransition { get; } = allowSelfTransition;

        /// <summary>
        ///     Gets the optional typed payload invoker for target entry.
        /// </summary>
        public IPayloadEntryInvoker? PayloadInvoker { get; } = payloadInvoker;
    }
}
