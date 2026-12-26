// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.State;

namespace GFramework.Core.State;

public partial class StateMachine
{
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
        bool isSelfTransition,
        bool hasPayload = false)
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

        // Transitioning with a payload to an already-active ancestor must re-enter that ancestor so it receives the payload.
        if (hasPayload && lcaLength == newChain.Count && lcaLength > 0)
        {
            return lcaLength - 1;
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
}
