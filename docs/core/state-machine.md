---
title: "Asynchronous State Machines"
description: "Coordinate serialized synchronous and asynchronous state transitions, hierarchical states (HFSM), typed payloads, re-entrant transition queues, opt-in self-transitions, guards, bounded back history, fault isolation, and cancellable deterministic shutdown."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["StateMachine", "IStateMachine", "IState", "IAsyncState", "IHierarchicalState", "IPayloadState", "IAsyncPayloadState", "StateBase", "AsyncStateBase", "StateChangedEvent"]
difficulty: "intermediate"
---

# Asynchronous State Machines {#overview}

`StateMachine` coordinates mutually exclusive runtime modes—such as boot, title menu, match gameplay, and results—where entering or leaving a mode may require asynchronous setup, hierarchical parent/child lifecycles, strongly typed transition payloads, guard checks, or ordered teardown. Transitions are strictly serialized so two concurrent requests never overlap exit and entry hooks.

## When to Use

Use `StateMachine` when an application or game subsystem transitions across distinct lifecycle states that must run exit and entry logic in order. For frame-by-frame gameplay sequences that wait on timers or conditions, use [Coroutine Scheduling](./coroutine.md). For pure data snapshots without lifecycle hooks, use [Shared State](./state-management.md).

| Need | Recommended Abstraction |
| --- | --- |
| Synchronous mode hooks (`OnEnter`, `OnExit`, `CanTransitionTo`) | `IState` / `StateBase` |
| Asynchronous setup, resource loading, or cancellation-aware guards | `IAsyncState` / `AsyncStateBase` |
| Parent/child state hierarchies with LCA enter/exit semantics | `IHierarchicalState` |
| Strongly typed transition payloads (AOT-safe, zero reflection) | `IPayloadState<in TPayload>` / `IAsyncPayloadState<in TPayload>` |
| Automatic reverse-order teardown during `StopAsync` | Implement `IAsyncDestroyable` or `IDestroyable` on states |

## Setup

Install `GeWuYou.GFramework.Core` (targets `net8.0`, `net9.0`, and `net10.0`):

```bash
dotnet add package GeWuYou.GFramework.Core
```

## Transitions {#transitions}

Register every concrete state type before starting the first transition; the first successful transition setup or `StopAsync` call validates the hierarchy topology and freezes registration. Each transition executes serially under an internal semaphore (`SemaphoreSlim(1, 1)`) and preserves the caller's `SynchronizationContext`.

```mermaid
stateDiagram-v2
    [*] --> Configuring: "new StateMachine()"
    Configuring --> Ready: "Register(state) / Unregister<T>()"
    Ready --> GuardCheck: "ChangeToAsync<T>() / GoBackAsync() / ProcessQueuedTransitionsAsync()"
    GuardCheck --> Ready: "Guard returns false or token canceled (not faulted)"
    GuardCheck --> Faulted: "Guard throws non-cancellation error"
    GuardCheck --> ExitingOld: "Guard returns true"
    ExitingOld --> Faulted: "OnExit / OnExitAsync throws"
    ExitingOld --> EnteringNew: "LCA exit -> enter root-to-leaf & track started states"
    EnteringNew --> Faulted: "OnEnter / OnEnterAsync throws (or cancels)"
    EnteringNew --> DrainQueue: "Commit history & notify StateChanged"
    DrainQueue --> Ready: "FIFO queued transitions drained"
    Ready --> Stopping: "StopAsync(ct) / DisposeAsync()"
    Faulted --> Stopping: "StopAsync(ct) / DisposeAsync()"
    Stopping --> Stopped: "Exit active hierarchy leaf-to-root + Destroy started states in reverse"
    Stopped --> [*]
```

Key transition guarantees verified by `StateMachine`:

- **Same-state and opt-in self-transitions**: By default (`allowSelfTransition: false`), transitioning to the already-active state returns `false` without mutating `Current` or history. Passing `allowSelfTransition: true` evaluates outgoing guards, runs `OnExit` / `OnExitAsync` followed by `OnEnter` / `OnEnterAsync` (or payload entry) on the active leaf without duplicating history, and raises `StateChanged`.
- **Cancellation vs. fault behavior**:
  - If `CancellationToken` is canceled **before exit begins** (including while waiting for the operation gate, inside `CanTransitionToAsync`, or between queued transitions), `OperationCanceledException` is thrown and the machine is **not** poisoned (`Fault` remains `null`).
  - Once `OnExit` / `OnExitAsync` starts, any thrown exception (including cancellation during exit or entry) records the first error in `Fault`, clears pending queued transitions, and moves the machine into a terminal faulted state where only `StopAsync` / `DisposeAsync` is permitted.
- **Partial entry tracking**: Each entering state is appended to `ActiveStateHierarchy` and `_started` before `OnEnter` / `OnEnterAsync` runs, ensuring `StopAsync` still exits and destroys states that failed halfway through acquiring resources.
- **Bounded history & back navigation**: `maxHistorySize` caps retained previous states (`0` disables history). `GoBackAsync` pops the most recent previous state only after its guard, exit, and entry succeed.

## Hierarchical States (HFSM) {#hierarchy}

Implement `IHierarchicalState` and return the registered parent state's `Type` from `ParentStateType` to compose parent/child state trees while keeping flat states 100% compatible:

- **Lowest Common Ancestor (LCA) ordering**:
  - Transitioning between siblings (`CombatRoot/CombatIdle` -> `CombatRoot/CombatAttack`) exits `CombatIdle` and enters `CombatAttack` **without** exiting or re-entering `CombatRoot`.
  - Transitioning across branches (`CombatRoot/CombatIdle` -> `MenuRoot/MenuSettings`) exits innermost-to-outermost (`CombatIdle` -> `CombatRoot`) and enters outermost-to-innermost (`MenuRoot` -> `MenuSettings`).
  - Hierarchical self-transitions (`allowSelfTransition: true` on `CombatRoot/CombatIdle`) exit and re-enter only the leaf (`CombatIdle`), keeping `CombatRoot` active.
- **Active hierarchy inspection**: Read `ActiveStateHierarchy` for a root-to-leaf snapshot of all active states, or call `IsInState<TState>()` / `IsInState(Type)` to check whether a concrete state is active as either the leaf or an ancestor.
- **Topology validation**: Self-parenting and non-`IState` parent types are rejected immediately in `Register`. Multi-node cycles and unregistered parents throw `InvalidOperationException` before freezing or faulting the machine.

## Typed Transition Payloads {#payloads}

Implement `IPayloadState<in TPayload>` (synchronous) or `IAsyncPayloadState<in TPayload>` (asynchronous, preferred if both are implemented) on target states and call `ChangeToAsync<TState, TPayload>(payload, allowSelfTransition, cancellationToken)`:

- Payload dispatch uses compile-time generic type checks with **zero reflection** (`IsAotCompatible=true`).
- Contravariant `in TPayload` allows a state accepting a base payload type to receive derived payload instances.
- Unsupported payload types throw `InvalidOperationException` before exiting the active state and without faulting the machine.
- When entering a hierarchical leaf with a payload, newly entered ancestors run standard `OnEnter` / `OnEnterAsync`, and the target leaf receives the typed payload.

## Safe Re-entrant Queued Transitions {#queued-transitions}

Direct re-entrant calls to `ChangeToAsync`, `GoBackAsync`, `CanChangeToAsync`, `ClearHistory`, `ProcessQueuedTransitionsAsync`, or `StopAsync` from inside state callbacks throw `InvalidOperationException` instead of deadlocking. To schedule follow-up transitions safely from inside `OnEnter*`, `OnExit*`, `CanTransitionTo*`, or `StateChanged` observers, call:

- `QueueTransition<TState>(bool allowSelfTransition = false)`
- `QueueTransition<TState, TPayload>(TPayload payload, bool allowSelfTransition = false)`
- `QueueTransition(Type targetStateType, bool allowSelfTransition = false)`

Queued transitions execute in strict FIFO order:

- When enqueued during an active transition, they drain automatically after the current transition commits and notifies observers.
- When enqueued while idle, they remain queued without spawning fire-and-forget tasks; await `ProcessQueuedTransitionsAsync(cancellationToken)` to execute them deterministically and receive the number of transitions that succeeded.
- `maxQueuedTransitionDepth` (default `StateMachine.DefaultMaxQueuedTransitionDepth = 32`) guards against infinite ping-pong loops by clearing the runaway queue and throwing `InvalidOperationException`.

## Minimal Working Example

Construct states with their constructor dependencies before registering them. Mix flat, hierarchical, payload, synchronous (`StateBase`), and asynchronous (`AsyncStateBase`) states in the same machine:

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Abstractions.State;
using GFramework.Core.State;

public sealed record StagePayload(string StageId, int Difficulty);

public sealed class MatchRootState : StateBase
{
    public override void OnEnter(IState? from) => Console.WriteLine("Entered MatchRoot");
    public override void OnExit(IState? to) => Console.WriteLine("Exited MatchRoot");
}

public sealed class StageLoadingState(StateMachine machine)
    : AsyncStateBase, IHierarchicalState, IAsyncPayloadState<StagePayload>
{
    public Type? ParentStateType => typeof(MatchRootState);

    public override async Task OnEnterAsync(IState? from, CancellationToken cancellationToken = default)
        => await Task.CompletedTask;

    public async Task OnEnterAsync(
        IState? from,
        StagePayload payload,
        CancellationToken cancellationToken = default)
    {
        await Task.Delay(50, cancellationToken);
        Console.WriteLine($"Loaded {payload.StageId} (difficulty {payload.Difficulty})");
        // Safely schedule the next state without re-entering ChangeToAsync directly.
        machine.QueueTransition<StageActiveState>();
    }
}

public sealed class StageActiveState : StateBase, IHierarchicalState, IDestroyable
{
    public Type? ParentStateType => typeof(MatchRootState);

    public override void OnEnter(IState? from) => Console.WriteLine("Entered StageActive");
    public override void OnExit(IState? to) => Console.WriteLine("Exited StageActive");
    public void Destroy() => Console.WriteLine("Cleaned up StageActive");
}

public static class StateMachineDemo
{
    public static async Task RunAsync(CancellationToken cancellationToken = default)
    {
        await using var machine = new StateMachine(maxHistorySize: 10);
        machine.Register(new MatchRootState())
            .Register(new StageLoadingState(machine))
            .Register(new StageActiveState());

        // Enters MatchRoot -> StageLoading(payload), then automatically drains StageActive
        // while keeping MatchRoot active (LCA).
        await machine.ChangeToAsync<StageLoadingState, StagePayload>(
            new StagePayload("arena-01", 2),
            cancellationToken: cancellationToken);

        Console.WriteLine($"In MatchRoot: {machine.IsInState<MatchRootState>()}");

        // Explicit opt-in self-transition re-runs StageActive exit/entry without cycling MatchRoot.
        await machine.ChangeToAsync<StageActiveState>(allowSelfTransition: true, cancellationToken);

        // Exits StageActive -> MatchRoot and destroys started states in reverse order.
        await machine.StopAsync(cancellationToken);
    }
}
```

## Faults and Shutdown {#shutdown}

When a callback throws during a transition, inspect `machine.Fault` to read the first captured exception. A faulted machine rejects further transition, query, queue, and history-clear operations with `InvalidOperationException` until it is stopped and replaced.

Calling `StopAsync(CancellationToken)` (`DisposeAsync()` and `DestroyAsync()` invoke `StopAsync(CancellationToken.None)` and share the exact same terminal `Task`):

1. If `cancellationToken` is already canceled, immediately returns a canceled `ValueTask` without stopping the machine.
2. Freezes the machine and waits for any in-flight transition to finish. If `cancellationToken` cancels while waiting, the caller receives `OperationCanceledException` while the shared terminal cleanup still completes safely once the active transition releases.
3. Exits every state in `ActiveStateHierarchy` from **innermost leaf to outermost root** with `to: null` and `CancellationToken.None` (terminal cleanup is never canceled).
4. Iterates over every state that ever began entry in **reverse order**, calling `IAsyncDestroyable.DestroyAsync()` (preferred) or `IDestroyable.Destroy()`.
5. Clears `Current`, `ActiveStateHierarchy`, history, registrations, queued transitions, and `StateChanged` subscribers. If any cleanup callbacks threw, all errors are aggregated into an `AggregateException`.

Registered state instances are **borrowed**: `StateMachine` runs business cleanup hooks (`OnExit*` and `Destroy*`), while the creator or DI container remains responsible for disposing any `IDisposable` / `IAsyncDisposable` resources held by state objects.

## Key API & Contract

| API | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `StateMachine(int maxHistorySize = 10, ILogger? observerLogger = null, int maxQueuedTransitionDepth = 32)` | `GFramework.Core.State` | Standalone serialized state machine implementing `IStateMachine` and `IAsyncDestroyable`. | Serializes operations via `SemaphoreSlim`; retains caller `SynchronizationContext`; isolates `StateChanged` observer failures. |
| `Register(IState)` / `Unregister<T>()` | `GFramework.Core.Abstractions.State` | Registers or removes unique concrete state types before the first transition. | Immediately rejects self-parent or non-`IState` parent declarations; throws `InvalidOperationException` if frozen or duplicated. |
| `ActiveStateHierarchy` / `IsInState<TState>()` / `IsInState(Type)` | `GFramework.Core.Abstractions.State` | Inspects the active root-to-leaf state chain and ancestor membership. | Thread-safe snapshot under internal lock; matches exact concrete state types. |
| `ChangeToAsync<T>(bool allowSelfTransition, CancellationToken)` | `GFramework.Core.Abstractions.State` | Runs hierarchy guards, LCA exit/entry, history commit, `StateChanged`, and FIFO queue drain. | `allowSelfTransition` defaults to `false`; rejects direct callback re-entrancy (`InvalidOperationException`). |
| `ChangeToAsync<TState, TPayload>(TPayload, bool allowSelfTransition = false, CancellationToken)` | `GFramework.Core.Abstractions.State` | Enters a target implementing `IAsyncPayloadState<TPayload>` or `IPayloadState<TPayload>` with zero reflection. | Validates payload support before exiting the current state; AOT-safe. |
| `CanChangeToAsync<T>(bool allowSelfTransition, CancellationToken)` | `GFramework.Core.Abstractions.State` | Evaluates registration, self-transition opt-in, and exiting hierarchy guards without mutating state. | Serialized with transitions; canceled guard does not fault the machine. |
| `QueueTransition<TState>(...)` / `QueueTransition<TState, TPayload>(...)` / `QueueTransition(Type, ...)` / `ProcessQueuedTransitionsAsync(CancellationToken)` | `GFramework.Core.Abstractions.State` | Safe re-entrant FIFO transition queue and explicit idle drain. | Safe inside state callbacks and `StateChanged`; protected by `maxQueuedTransitionDepth` loop guard. |
| `GoBackAsync(CancellationToken)` / `GetStateHistory()` / `ClearHistory()` | `GFramework.Core.Abstractions.State` | Navigates or inspects bounded successful state history (most recent first). | `ClearHistory()` throws if called while a transition is in progress or inside a callback. |
| `StopAsync(CancellationToken)` / `DisposeAsync()` | `GFramework.Core.Abstractions.State` | Idempotent terminal shutdown, leaf-to-root exit, and reverse-order cleanup of started states. | Honors pre-cancellation and wait cancellation; uncanceled `StopAsync()` and `DisposeAsync()` share the same terminal `Task`. |

## Pitfalls & Best Practices

::: warning Use `QueueTransition` Instead of Direct Callback Re-Entry
Calling `ChangeToAsync`, `GoBackAsync`, `CanChangeToAsync`, `ClearHistory`, `ProcessQueuedTransitionsAsync`, or `StopAsync` from inside `OnEnter*`, `OnExit*`, or `CanTransitionTo*` throws `InvalidOperationException` instead of deadlocking. Call `QueueTransition` inside callbacks to schedule follow-up transitions safely.
:::

::: warning Engine Thread Affinity
`StateMachine` retains the calling `SynchronizationContext` (`ConfigureAwait(true)`). Start transitions that touch engine nodes or UI controls on the engine's main thread so continuations resume on the owning thread.
:::

::: tip `AsyncStateBase` Requires Async Execution
`AsyncStateBase` explicitly throws `NotSupportedException` if its synchronous `IState` members are called directly. `StateMachine` automatically prefers `IAsyncState` / `IAsyncPayloadState<TPayload>` methods whenever a state implements them.
:::

## Related Topics

- [State Machine Tutorial](../tutorials/state-machine-tutorial.md) — Step-by-step walkthrough of gameplay state flows.
- [Coroutine Scheduling](./coroutine.md) — Frame-driven multi-step flows for animations and gameplay timers.
- [Pause Requests](./pause.md) — Coordinate menu and cutscene pauses independently of state transitions.
