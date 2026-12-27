// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GFramework.Core.Abstractions.State;

/// <summary>Serializes state transitions and terminal cleanup. Registration freezes at the first transition.</summary>
/// <remarks>Registered states are borrowed: the machine invokes business cleanup but never disposes their resources.
/// Callbacks retain the caller synchronization context; hosts must dispatch operations onto their owning thread.</remarks>
public interface IStateMachine : IAsyncDisposable
{
    /// <summary>The active leaf state, or <see langword="null" /> before entry and after stopping.</summary>
    IState? Current
    {
        get;
    }

    /// <summary>
    ///     Gets a root-to-leaf snapshot of the currently active state hierarchy, or an empty list when no state is active.
    /// </summary>
    IReadOnlyList<IState> ActiveStateHierarchy
    {
        get;
    }

    /// <summary>
    ///     Gets the number of transition requests currently waiting in the FIFO transition queue.
    /// </summary>
    int QueuedTransitionCount
    {
        get;
    }

    /// <summary>The first callback failure; a faulted machine only permits cleanup.</summary>
    Exception? Fault
    {
        get;
    }

    /// <summary>Register a unique concrete state type before the first transition.</summary>
    /// <param name="state">Borrowed state.</param>
    /// <returns>This machine.</returns>
    IStateMachine Register(IState state);

    /// <summary>Remove a state during configuration.</summary>
    /// <typeparam name="T">Concrete type.</typeparam>
    /// <returns><see langword="true" /> if a registration was removed; otherwise, <see langword="false" />.</returns>
    bool Unregister<T>() where T : IState;

    /// <summary>Check whether the specified concrete state type is active as the current state or any active ancestor.</summary>
    /// <typeparam name="TState">Concrete state type to test.</typeparam>
    /// <returns><see langword="true" /> when the state is present in <see cref="ActiveStateHierarchy" />; otherwise, <see langword="false" />.</returns>
    bool IsInState<TState>() where TState : IState;

    /// <summary>Check whether the specified concrete state type is active as the current state or any active ancestor.</summary>
    /// <param name="stateType">Concrete state type to test.</param>
    /// <returns><see langword="true" /> when the state is present in <see cref="ActiveStateHierarchy" />; otherwise, <see langword="false" />.</returns>
    bool IsInState(Type stateType);

    /// <summary>Check a transition without entering or exiting states.</summary>
    /// <typeparam name="T">Target type.</typeparam>
    /// <param name="cancellationToken">Cancels waiting and asynchronous guards.</param>
    /// <returns><see langword="true" /> when the current state permits the registered target; otherwise, <see langword="false" />.</returns>
    Task<bool> CanChangeToAsync<T>(CancellationToken cancellationToken = default) where T : IState;

    /// <summary>Check a transition without entering or exiting states, optionally allowing a self-transition.</summary>
    /// <typeparam name="T">Target type.</typeparam>
    /// <param name="allowSelfTransition">When <see langword="true" />, evaluates outgoing guards even when <typeparamref name="T" /> is already active.</param>
    /// <param name="cancellationToken">Cancels waiting and asynchronous guards.</param>
    /// <returns><see langword="true" /> when the current state permits the registered target; otherwise, <see langword="false" />.</returns>
    Task<bool> CanChangeToAsync<T>(bool allowSelfTransition, CancellationToken cancellationToken = default)
        where T : IState;

    /// <summary>Enter a registered target after its outgoing guard accepts.</summary>
    /// <typeparam name="T">Target type.</typeparam>
    /// <param name="cancellationToken">Cancels waiting and asynchronous callbacks.</param>
    /// <returns><see langword="false" /> for a rejected or same-state transition; otherwise, <see langword="true" />.</returns>
    Task<bool> ChangeToAsync<T>(CancellationToken cancellationToken = default) where T : IState;

    /// <summary>Enter a registered target after its outgoing guard accepts, optionally allowing a self-transition.</summary>
    /// <typeparam name="T">Target type.</typeparam>
    /// <param name="allowSelfTransition">When <see langword="true" />, exits and re-enters the active leaf state when transitioning to itself.</param>
    /// <param name="cancellationToken">Cancels waiting and asynchronous callbacks.</param>
    /// <returns><see langword="false" /> for a rejected or disallowed same-state transition; otherwise, <see langword="true" />.</returns>
    Task<bool> ChangeToAsync<T>(bool allowSelfTransition, CancellationToken cancellationToken = default)
        where T : IState;

    /// <summary>Enter a registered target state with a strongly typed payload.</summary>
    /// <typeparam name="TState">Target state type implementing <see cref="IPayloadState{TPayload}" /> or <see cref="IAsyncPayloadState{TPayload}" />.</typeparam>
    /// <typeparam name="TPayload">Payload type passed to the target state's entry hook.</typeparam>
    /// <param name="payload">Payload supplied to the target state.</param>
    /// <param name="allowSelfTransition">When <see langword="true" />, exits and re-enters the active leaf state with the new payload when transitioning to itself.</param>
    /// <param name="cancellationToken">Cancels waiting and asynchronous callbacks.</param>
    /// <returns><see langword="false" /> for a rejected or disallowed same-state transition; otherwise, <see langword="true" />.</returns>
    Task<bool> ChangeToAsync<TState, TPayload>(
        TPayload payload,
        bool allowSelfTransition = false,
        CancellationToken cancellationToken = default) where TState : IState;

    /// <summary>
    ///     Safely enqueues a transition request into the FIFO transition queue.
    ///     May be called re-entrantly from inside state callbacks; queued requests drain automatically after the active
    ///     transition finishes, or on demand via <see cref="ProcessQueuedTransitionsAsync" /> when idle.
    /// </summary>
    /// <typeparam name="TState">Registered target state type.</typeparam>
    /// <param name="allowSelfTransition">When <see langword="true" />, permits exiting and re-entering the active leaf state.</param>
    void QueueTransition<TState>(bool allowSelfTransition = false) where TState : IState;

    /// <summary>
    ///     Safely enqueues a payload transition request into the FIFO transition queue.
    ///     May be called re-entrantly from inside state callbacks; queued requests drain automatically after the active
    ///     transition finishes, or on demand via <see cref="ProcessQueuedTransitionsAsync" /> when idle.
    /// </summary>
    /// <typeparam name="TState">Registered target state type accepting <typeparamref name="TPayload" />.</typeparam>
    /// <typeparam name="TPayload">Payload type passed to the target state's entry hook.</typeparam>
    /// <param name="payload">Payload supplied to the target state.</param>
    /// <param name="allowSelfTransition">When <see langword="true" />, permits exiting and re-entering the active leaf state.</param>
    void QueueTransition<TState, TPayload>(TPayload payload, bool allowSelfTransition = false) where TState : IState;

    /// <summary>
    ///     Safely enqueues a transition request by runtime state type into the FIFO transition queue.
    ///     May be called re-entrantly from inside state callbacks; queued requests drain automatically after the active
    ///     transition finishes, or on demand via <see cref="ProcessQueuedTransitionsAsync" /> when idle.
    /// </summary>
    /// <param name="targetStateType">Registered concrete target state type.</param>
    /// <param name="allowSelfTransition">When <see langword="true" />, permits exiting and re-entering the active leaf state.</param>
    void QueueTransition(Type targetStateType, bool allowSelfTransition = false);

    /// <summary>
    ///     Drains any pending transitions from the FIFO transition queue sequentially.
    /// </summary>
    /// <param name="cancellationToken">Cancels waiting for the operation gate or between queued transitions.</param>
    /// <returns>The number of queued transitions that succeeded.</returns>
    Task<int> ProcessQueuedTransitionsAsync(CancellationToken cancellationToken = default);

    /// <summary>Check whether a state type is registered.</summary>
    /// <typeparam name="T">Concrete type.</typeparam>
    /// <returns><see langword="true" /> if registered; otherwise, <see langword="false" />.</returns>
    bool IsRegistered<T>() where T : IState;

    /// <summary>Read a borrowed state registration.</summary>
    /// <typeparam name="T">Concrete type.</typeparam>
    /// <returns>The state or <see langword="null" />.</returns>
    T? GetState<T>() where T : class, IState;

    /// <summary>Snapshot registered types.</summary>
    /// <returns>An immutable membership snapshot.</returns>
    IEnumerable<Type> GetRegisteredStateTypes();

    /// <summary>Read the latest successful previous state.</summary>
    /// <returns>Previous state or <see langword="null" />.</returns>
    IState? GetPreviousState();

    /// <summary>Snapshot history, most recent first.</summary>
    /// <returns>Borrowed state references.</returns>
    IReadOnlyList<IState> GetStateHistory();

    /// <summary>Return to the latest previous state using the same guards and notifications.</summary>
    /// <param name="cancellationToken">Cancels waiting and callbacks.</param>
    /// <returns><see langword="true" /> if a transition succeeded; otherwise, <see langword="false" />.</returns>
    Task<bool> GoBackAsync(CancellationToken cancellationToken = default);

    /// <summary>Clear history without changing registrations or the active state.</summary>
    void ClearHistory();

    /// <summary>Stop once, waiting for the active transition and attempting every started state's cleanup.</summary>
    /// <param name="cancellationToken">Cancels initiating stop when already canceled, or cancels awaiting the shared terminal cleanup.</param>
    /// <returns>The shared terminal cleanup result.</returns>
    ValueTask StopAsync(CancellationToken cancellationToken = default);
}
