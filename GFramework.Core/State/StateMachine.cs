// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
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
public class StateMachine : IStateMachine, IAsyncDestroyable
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
        var lcaLength = ComputeLcaLength(oldChain, newChain, isSelfTransition);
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

    private async Task ExitStatesAsync(
        List<IState> oldChain,
        int lcaLength,
        IState next,
        CancellationToken token)
    {
        for (var index = oldChain.Count - 1; index >= lcaLength; index--)
        {
            var exiting = oldChain[index];
            if (exiting is IAsyncState asyncExit)
            {
                await asyncExit.OnExitAsync(next, token).ConfigureAwait(true);
            }
            else
            {
                exiting.OnExit(next);
            }

            lock (_gate)
            {
                if (_activeHierarchy.Count > 0 && ReferenceEquals(_activeHierarchy[^1], exiting))
                {
                    _activeHierarchy.RemoveAt(_activeHierarchy.Count - 1);
                }

                _current = _activeHierarchy.Count == 0 ? null : _activeHierarchy[^1];
            }
        }
    }

    private async Task EnterStatesAsync(
        IReadOnlyList<IState> newChain,
        int lcaLength,
        IState? old,
        IPayloadEntryInvoker? payloadInvoker,
        CancellationToken token)
    {
        for (var index = lcaLength; index < newChain.Count; index++)
        {
            var entering = newChain[index];
            var isLeafTarget = index == newChain.Count - 1;

            lock (_gate)
            {
                _activeHierarchy.Add(entering);
                _current = entering;
                // Entry can partially acquire resources; terminal cleanup includes the attempted state.
                if (!ContainsReference(_started, entering))
                {
                    _started.Add(entering);
                }
            }

            if (isLeafTarget && payloadInvoker is not null)
            {
                await payloadInvoker.EnterAsync(entering, old, token).ConfigureAwait(true);
            }
            else if (entering is IAsyncState asyncEnter)
            {
                await asyncEnter.OnEnterAsync(old, token).ConfigureAwait(true);
            }
            else
            {
                entering.OnEnter(old);
            }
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

    /// <summary>Invoke outgoing hierarchy guards with reentry protection and expose callback failures.</summary>
    private async Task<bool> GuardHierarchyAsync(
        List<IState> oldChain,
        int lcaLength,
        IState target,
        CancellationToken token)
    {
        if (oldChain.Count == 0)
        {
            return true;
        }

        var callbackScope = new CallbackScope();
        _callbackScope.Value = callbackScope;
        try
        {
            return await EvaluateGuardsWithinScopeAsync(oldChain, lcaLength, target, token).ConfigureAwait(true);
        }
        finally
        {
            callbackScope.Deactivate();
            _callbackScope.Value = null;
        }
    }

    private async Task<bool> EvaluateGuardsWithinScopeAsync(
        List<IState> oldChain,
        int lcaLength,
        IState next,
        CancellationToken token)
    {
        if (oldChain.Count == 0)
        {
            return true;
        }

        if (lcaLength >= oldChain.Count)
        {
            return await GuardStateWithinScopeAsync(oldChain[^1], next, token).ConfigureAwait(true);
        }

        for (var index = oldChain.Count - 1; index >= lcaLength; index--)
        {
            if (!await GuardStateWithinScopeAsync(oldChain[index], next, token).ConfigureAwait(true))
            {
                return false;
            }
        }

        return true;
    }

    private Task<bool> GuardStateWithinScopeAsync(IState current, IState target, CancellationToken token) =>
        current is IAsyncState asyncState
            ? GuardWithinScopeAsync(asyncState, target, token)
            : Task.FromResult(GuardSyncWithinScope(current, target, token));

    private async Task<bool> GuardWithinScopeAsync(IAsyncState current, IState target, CancellationToken token)
    {
        try
        {
            return await current.CanTransitionToAsync(target, token).ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // A canceled guard has not changed state; cancellation must not poison the machine.
            throw;
        }
        catch (Exception error)
        {
            lock (_gate)
            {
                _fault ??= error;
            }

            throw;
        }
    }

    private bool GuardSyncWithinScope(IState current, IState target, CancellationToken token)
    {
        try
        {
            return current.CanTransitionTo(target);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // A canceled guard has not changed state; cancellation must not poison the machine.
            throw;
        }
        catch (Exception error)
        {
            lock (_gate)
            {
                _fault ??= error;
            }

            throw;
        }
    }

    private void ValidateHierarchyTopologyLocked()
    {
        if (_frozen)
        {
            return;
        }

        foreach (var state in _states.Values)
        {
            if (state is IHierarchicalState { ParentStateType: not null })
            {
                _ = ResolveHierarchyLocked(state);
            }
        }
    }

    private List<IState> ResolveHierarchyLocked(IState target)
    {
        if (target is not IHierarchicalState { ParentStateType: not null })
        {
            return [target];
        }

        var chain = new List<IState>();
        var visited = new HashSet<Type>();
        IState? cursor = target;
        while (cursor is not null)
        {
            var cursorType = cursor.GetType();
            if (!visited.Add(cursorType))
            {
                throw new InvalidOperationException(
                    $"Hierarchical state cycle detected involving {cursorType.Name}.");
            }

            chain.Add(cursor);
            if (cursor is not IHierarchicalState { ParentStateType: { } parentType })
            {
                break;
            }

            if (!typeof(IState).IsAssignableFrom(parentType))
            {
                throw new InvalidOperationException(
                    $"Parent state type {parentType.Name} declared by {cursorType.Name} must implement {nameof(IState)}.");
            }

            if (!_states.TryGetValue(parentType, out cursor))
            {
                throw new InvalidOperationException(
                    $"Parent state {parentType.Name} required by {cursorType.Name} is not registered.");
            }
        }

        chain.Reverse();
        return chain;
    }

    private static void ValidateHierarchicalRegistration(IState state)
    {
        if (state is not IHierarchicalState { ParentStateType: { } parentType })
        {
            return;
        }

        if (parentType == state.GetType())
        {
            throw new InvalidOperationException(
                $"State {state.GetType().Name} cannot declare itself as its own parent.");
        }

        if (!typeof(IState).IsAssignableFrom(parentType))
        {
            throw new InvalidOperationException(
                $"Parent state type {parentType.Name} declared by {state.GetType().Name} must implement {nameof(IState)}.");
        }
    }

    private static void ValidatePayloadSupport(IState target, IPayloadEntryInvoker? payloadInvoker)
    {
        if (payloadInvoker is not null && !payloadInvoker.CanEnter(target))
        {
            throw new InvalidOperationException(
                $"State {target.GetType().Name} does not accept a transition payload of type {payloadInvoker.PayloadTypeName}.");
        }
    }

    private static int ComputeLcaLength(
        List<IState> oldChain,
        IReadOnlyList<IState> newChain,
        bool isSelfTransition)
    {
        if (isSelfTransition)
        {
            return Math.Max(0, oldChain.Count - 1);
        }

        var minLength = Math.Min(oldChain.Count, newChain.Count);
        var lcaLength = 0;
        while (lcaLength < minLength && ReferenceEquals(oldChain[lcaLength], newChain[lcaLength]))
        {
            lcaLength++;
        }

        return lcaLength;
    }

    private static bool ContainsReference(List<IState> states, IState target)
    {
        for (var i = 0; i < states.Count; i++)
        {
            if (ReferenceEquals(states[i], target))
            {
                return true;
            }
        }

        return false;
    }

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

    /// <summary>
    ///     Encapsulates strongly typed payload delivery without runtime reflection for NativeAOT compatibility.
    /// </summary>
    private interface IPayloadEntryInvoker
    {
        /// <summary>
        ///     Gets the display name of the payload type for diagnostics.
        /// </summary>
        string PayloadTypeName
        {
            get;
        }

        /// <summary>
        ///     Determines whether the target state accepts this invoker's payload type.
        /// </summary>
        /// <param name="target">Target state instance to inspect.</param>
        /// <returns><see langword="true" /> when the target implements an applicable payload interface; otherwise, <see langword="false" />.</returns>
        bool CanEnter(IState target);

        /// <summary>
        ///     Invokes the target state's asynchronous or synchronous payload entry hook.
        /// </summary>
        /// <param name="target">Target state being entered.</param>
        /// <param name="from">Previous active leaf state, or <see langword="null" />.</param>
        /// <param name="token">Cancellation token for asynchronous entry.</param>
        /// <returns>A task representing entry completion.</returns>
        Task EnterAsync(IState target, IState? from, CancellationToken token);
    }

    /// <summary>
    ///     Delivers a compile-time-typed payload to a state implementing <see cref="IAsyncPayloadState{TPayload}" /> or <see cref="IPayloadState{TPayload}" />.
    /// </summary>
    /// <typeparam name="TPayload">The payload type to deliver.</typeparam>
    /// <param name="payload">The payload instance captured at the call site.</param>
    private sealed class PayloadEntryInvoker<TPayload>(TPayload payload) : IPayloadEntryInvoker
    {
        /// <inheritdoc />
        public string PayloadTypeName => typeof(TPayload).Name;

        /// <inheritdoc />
        public bool CanEnter(IState target) =>
            target is IAsyncPayloadState<TPayload> or IPayloadState<TPayload>;

        /// <inheritdoc />
        public Task EnterAsync(IState target, IState? from, CancellationToken token)
        {
            if (target is IAsyncPayloadState<TPayload> asyncPayloadState)
            {
                return asyncPayloadState.OnEnterAsync(from, payload, token);
            }

            if (target is IPayloadState<TPayload> syncPayloadState)
            {
                syncPayloadState.OnEnter(from, payload);
                return Task.CompletedTask;
            }

            throw new InvalidOperationException(
                $"State {target.GetType().Name} does not accept a transition payload of type {typeof(TPayload).Name}.");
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
