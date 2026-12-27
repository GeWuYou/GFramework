// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Abstractions.State;
using GFramework.Core.Events;
using Microsoft.Extensions.Logging;

namespace GFramework.Core.State;

/// <summary>A standalone state machine with serialized transitions, hierarchical states, typed payloads, queued transitions, explicit failures and bounded successful history.</summary>
/// <remarks>Construct states with their dependencies before registration. Callbacks run outside metadata locks and retain
/// the calling synchronization context. Hosts own thread dispatch and states' IDisposable resources.
/// A callback may not await another operation on this machine: reentry fails instead of deadlocking.
/// Use <see cref="QueueTransition{TState}(bool)" /> to schedule follow-up transitions safely from within callbacks.</remarks>
public partial class StateMachine : IStateMachine, IAsyncDestroyable
{
    /// <summary>
    ///     Gets the default maximum number of queued transitions drained during a single transition or drain operation.
    /// </summary>
    public const int DefaultMaxQueuedTransitionDepth = 32;

#if NET9_0_OR_GREATER
    private readonly System.Threading.Lock _gate = new();
#else
    private readonly object _gate = new();
#endif
    private readonly SemaphoreSlim _operation = new(1, 1);
    private readonly AsyncLocal<CallbackScope?> _callbackScope = new();
    private readonly Dictionary<Type, IState> _states = [];
    private readonly List<IState> _activeHierarchy = [];
    private readonly List<IState> _history = [];
    private readonly List<IState> _started = [];
    private readonly Queue<QueuedTransition> _queuedTransitions = new();
    private readonly int _maxHistorySize;
    private readonly int _maxQueuedTransitionDepth;
    private readonly ILogger? _observerLogger;
    private IState? _current;
    private Exception? _fault;
    private bool _frozen;
    private Task? _stopTask;

    /// <summary>Create a machine retaining at most the requested number of successful previous states.</summary>
    /// <param name="maxHistorySize">Nonnegative history capacity; zero disables history.</param>
    /// <param name="observerLogger">Optional diagnostics for isolated state observers; defaults to Trace.</param>
    /// <param name="maxQueuedTransitionDepth">Positive limit on sequential queued transitions drained in one operation to guard against infinite transition loops.</param>
    public StateMachine(
        int maxHistorySize = 10,
        ILogger? observerLogger = null,
        int maxQueuedTransitionDepth = DefaultMaxQueuedTransitionDepth)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxHistorySize);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxQueuedTransitionDepth);
        _maxHistorySize = maxHistorySize;
        _observerLogger = observerLogger;
        _maxQueuedTransitionDepth = maxQueuedTransitionDepth;
    }

    /// <inheritdoc />
    public IState? Current
    {
        get
        {
            lock (_gate)
            {
                return _current;
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<IState> ActiveStateHierarchy
    {
        get
        {
            lock (_gate)
            {
                return [.. _activeHierarchy];
            }
        }
    }

    /// <inheritdoc />
    public int QueuedTransitionCount
    {
        get
        {
            lock (_gate)
            {
                return _queuedTransitions.Count;
            }
        }
    }

    /// <inheritdoc />
    public Exception? Fault
    {
        get
        {
            lock (_gate)
            {
                return _fault;
            }
        }
    }

    /// <summary>Raised after a successful transition; observer failures never fault the machine.</summary>
    public event EventHandler<StateChangedEvent>? StateChanged;

    /// <inheritdoc />
    public IStateMachine Register(IState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        ValidateHierarchicalRegistration(state);
        lock (_gate)
        {
            EnsureConfigurable();
            if (!_states.TryAdd(state.GetType(), state))
            {
                throw new InvalidOperationException("A concrete state type can only be registered once.");
            }
        }

        return this;
    }

    /// <inheritdoc />
    public bool Unregister<T>() where T : IState
    {
        lock (_gate)
        {
            EnsureConfigurable();
            return _states.Remove(typeof(T));
        }
    }

    /// <inheritdoc />
    public bool IsInState<TState>() where TState : IState => IsInState(typeof(TState));

    /// <inheritdoc />
    public bool IsInState(Type stateType)
    {
        ArgumentNullException.ThrowIfNull(stateType);
        lock (_gate)
        {
            for (var index = 0; index < _activeHierarchy.Count; index++)
            {
                if (_activeHierarchy[index].GetType() == stateType)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <inheritdoc />
    public bool IsRegistered<T>() where T : IState
    {
        lock (_gate)
        {
            return _states.ContainsKey(typeof(T));
        }
    }

    /// <inheritdoc />
    public T? GetState<T>() where T : class, IState
    {
        lock (_gate)
        {
            return _states.TryGetValue(typeof(T), out var state) ? state as T : null;
        }
    }

    /// <inheritdoc />
    public IEnumerable<Type> GetRegisteredStateTypes()
    {
        lock (_gate)
        {
            return [.. _states.Keys];
        }
    }

    /// <inheritdoc />
    public IState? GetPreviousState()
    {
        lock (_gate)
        {
            return _history.Count == 0 ? null : _history[^1];
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<IState> GetStateHistory()
    {
        lock (_gate)
        {
            return [.. _history.AsEnumerable().Reverse()];
        }
    }

    /// <inheritdoc />
    public void ClearHistory()
    {
        RejectReentry();
        lock (_gate)
        {
            EnsureRunning();
            if (_operation.CurrentCount == 0)
            {
                throw new InvalidOperationException("Cannot clear history during a state operation.");
            }

            _history.Clear();
        }
    }

    /// <inheritdoc />
    public Task<bool> CanChangeToAsync<T>(CancellationToken cancellationToken = default) where T : IState =>
        CanChangeToAsync<T>(allowSelfTransition: false, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> CanChangeToAsync<T>(
        bool allowSelfTransition,
        CancellationToken cancellationToken = default) where T : IState
    {
        RejectReentry();
        if (!_operation.Wait(0, cancellationToken))
        {
            await _operation.WaitAsync(cancellationToken).ConfigureAwait(true);
        }

        try
        {
            IState? target;
            List<IState> oldChain;
            List<IState>? newChain = null;
            lock (_gate)
            {
                EnsureRunning();
                _states.TryGetValue(typeof(T), out target);
                oldChain = [.. _activeHierarchy];
                if (target is not null)
                {
                    newChain = ResolveHierarchyLocked(target);
                }
            }

            if (target is null || newChain is null)
            {
                return false;
            }

            var current = oldChain.Count == 0 ? null : oldChain[^1];
            var isSelfTransition = ReferenceEquals(current, target);
            if (isSelfTransition && !allowSelfTransition)
            {
                return false;
            }

            var lcaLength = ComputeLcaLength(oldChain, newChain, isSelfTransition);
            return await GuardHierarchyAsync(oldChain, lcaLength, target, cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            _operation.Release();
        }
    }

    /// <inheritdoc />
    public Task<bool> ChangeToAsync<T>(CancellationToken cancellationToken = default) where T : IState =>
        ChangeToAsync<T>(allowSelfTransition: false, cancellationToken);

    /// <inheritdoc />
    public Task<bool> ChangeToAsync<T>(
        bool allowSelfTransition,
        CancellationToken cancellationToken = default) where T : IState =>
        ChangeToCoreAsync(typeof(T), allowSelfTransition, payloadInvoker: null, cancellationToken);

    /// <inheritdoc />
    public Task<bool> ChangeToAsync<TState, TPayload>(
        TPayload payload,
        bool allowSelfTransition = false,
        CancellationToken cancellationToken = default) where TState : IState =>
        ChangeToCoreAsync(
            typeof(TState),
            allowSelfTransition,
            new PayloadEntryInvoker<TPayload>(payload),
            cancellationToken);

    /// <inheritdoc />
    public async Task<bool> GoBackAsync(CancellationToken cancellationToken = default)
    {
        RejectReentry();
        if (!_operation.Wait(0, cancellationToken))
        {
            await _operation.WaitAsync(cancellationToken).ConfigureAwait(true);
        }

        try
        {
            IState? target;
            List<IState>? newChain = null;
            lock (_gate)
            {
                EnsureRunning();
                ValidateHierarchyTopologyLocked();
                _frozen = true;
                target = _history.Count == 0 ? null : _history[^1];
                if (target is not null)
                {
                    newChain = ResolveHierarchyLocked(target);
                }
            }

            if (target is null || newChain is null)
            {
                return false;
            }

            var succeeded = await TransitionAsync(
                target,
                newChain,
                returning: true,
                allowSelfTransition: false,
                payloadInvoker: null,
                cancellationToken).ConfigureAwait(true);

            _ = await DrainQueuedTransitionsAsync(cancellationToken).ConfigureAwait(true);
            return succeeded;
        }
        finally
        {
            _operation.Release();
        }
    }

    private async Task<bool> ChangeToCoreAsync(
        Type targetType,
        bool allowSelfTransition,
        IPayloadEntryInvoker? payloadInvoker,
        CancellationToken cancellationToken)
    {
        RejectReentry();
        if (!_operation.Wait(0, cancellationToken))
        {
            await _operation.WaitAsync(cancellationToken).ConfigureAwait(true);
        }

        try
        {
            IState target;
            List<IState> newChain;
            lock (_gate)
            {
                EnsureRunning();
                if (!_states.TryGetValue(targetType, out target!))
                {
                    throw new InvalidOperationException($"State {targetType.Name} is not registered.");
                }

                ValidatePayloadSupport(target, payloadInvoker);
                ValidateHierarchyTopologyLocked();
                newChain = ResolveHierarchyLocked(target);
                _frozen = true;
            }

            var succeeded = await TransitionAsync(
                target,
                newChain,
                returning: false,
                allowSelfTransition,
                payloadInvoker,
                cancellationToken).ConfigureAwait(true);

            _ = await DrainQueuedTransitionsAsync(cancellationToken).ConfigureAwait(true);
            return succeeded;
        }
        finally
        {
            _operation.Release();
        }
    }

    /// <summary>Perform guard, LCA exit and entry, then commit history and notify observers.</summary>
    private async Task<bool> TransitionAsync(
        IState next,
        IReadOnlyList<IState> newChain,
        bool returning,
        bool allowSelfTransition,
        IPayloadEntryInvoker? payloadInvoker,
        CancellationToken token)
    {
        List<IState> oldChain;
        lock (_gate)
        {
            oldChain = [.. _activeHierarchy];
        }

        var old = oldChain.Count == 0 ? null : oldChain[^1];
        var isSelfTransition = ReferenceEquals(old, next);
        if (isSelfTransition && !allowSelfTransition)
        {
            return false;
        }

        token.ThrowIfCancellationRequested();
        var lcaLength = ComputeLcaLength(
            oldChain,
            newChain,
            isSelfTransition,
            hasPayload: payloadInvoker is not null);
        var callbackScope = new CallbackScope();
        _callbackScope.Value = callbackScope;
        try
        {
            if (!await EvaluateGuardsWithinScopeAsync(oldChain, lcaLength, next, token).ConfigureAwait(true))
            {
                return false;
            }

            token.ThrowIfCancellationRequested();
            try
            {
                await ExitStatesAsync(oldChain, lcaLength, next, token).ConfigureAwait(true);
                await EnterStatesAsync(newChain, lcaLength, old, payloadInvoker, token).ConfigureAwait(true);
                CommitHistoryAndNotify(old, next, returning, isSelfTransition);
                return true;
            }
            catch (Exception error)
            {
                lock (_gate)
                {
                    _fault ??= error;
                    _queuedTransitions.Clear();
                }

                throw;
            }
        }
        finally
        {
            callbackScope.Deactivate();
            _callbackScope.Value = null;
        }
    }

    private void CommitHistoryAndNotify(IState? old, IState next, bool returning, bool isSelfTransition)
    {
        lock (_gate)
        {
            if (returning)
            {
                _history.RemoveAt(_history.Count - 1);
            }
            else if (!isSelfTransition && old is not null && _maxHistorySize > 0)
            {
                _history.Add(old);
                if (_history.Count > _maxHistorySize)
                {
                    _history.RemoveAt(0);
                }
            }
        }

        if (StateChanged is { } observers)
        {
            ObserverNotification.Notify(
                observers,
                this,
                new StateChangedEvent { OldState = old, NewState = next },
                _observerLogger);
        }
    }
}
