---
title: "Asynchronous State Machines (HFSM)"
description: "Orchestrate serialized sync and async mode transitions with StateMachine, including v4.0 hierarchical states (HFSM), zero-reflection typed payloads, re-entrant QueueTransition, opt-in self-transitions, and cancellable StopAsync."
doc_type: "manual"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["StateMachine", "IStateMachine", "IState", "IAsyncState", "IHierarchicalState", "IPayloadState<TPayload>", "IAsyncPayloadState<TPayload>", "StateBase", "AsyncStateBase", "StateChangedEvent"]
difficulty: "intermediate"
---

# Asynchronous State Machines (HFSM) {#overview}

Almost every game past prototype size eventually hits mode-transition chaos: a player clicks "Return to Menu" twice while a level is half-loaded and two async transition coroutines interleave, scrambling scenes and audio; or a state checks a condition inside `OnEnter` and calls `ChangeToAsync` directly, deadlocking on its own lock; or splitting combat into "Prep → Action → Resolution" sub-states forces you to tear down and rebuild the shared combat HUD and BGM on every switch.

`StateMachine` (`GFramework.Core.State.StateMachine`) serializes every transition through a single deterministic lane and ships four essential v4.0 capabilities for real games: **Lowest Common Ancestor (LCA) hierarchical states (HFSM)**, **zero-reflection typed transition payloads**, **re-entrant-safe `QueueTransition`**, plus **opt-in self-transitions and cancellable terminal shutdown**.

## When to Use vs When Not to Use {#when-to-use}

Make sure your problem is actually mutually exclusive lifecycle modes:

- **Use `StateMachine` when:**
  - High-level game modes (Boot → Title → Loading → Active Match → Victory/Defeat) involve async resource loading, exit guards, and deterministic teardown.
  - Sub-modes share a parent lifecycle (for example, `MatchRoot` owning `StageLoading`, `StageActive`, and `StagePause` so sibling transitions keep `MatchRoot` alive).
  - Entering a target state requires strongly typed startup parameters (stage ID, difficulty, opponent config) rather than smuggling them through mutable shared fields.
- **Skip `StateMachine` when:**
  - You need frame-driven timers or staged animations: use [Coroutines](./coroutine.md).
  - You only manage immutable data snapshots without enter/exit hooks: use [State Management](./state-management.md).
  - You just have an on/off toggle: a `bool` or `BindableProperty<bool>` is cleaner.

| Need | Recommended Base / Interface |
| --- | --- |
| Synchronous enter, exit, and guard hooks | `IState` / `StateBase` |
| Async asset loading, scene switches, or cancellable guards | `IAsyncState` / `AsyncStateBase` |
| Parent-child hierarchical states with LCA exit/entry ordering | `IHierarchicalState` |
| Zero-reflection, NativeAOT-safe typed entry payloads | `IPayloadState<in TPayload>` / `IAsyncPayloadState<in TPayload>` |
| Reverse-order business cleanup during `StopAsync` | Also implement `IAsyncDestroyable` or `IDestroyable` on the state |

## Installation {#install}

Install `GeWuYou.GFramework.Core` (`net8.0`, `net9.0`, `net10.0`):

```bash
dotnet add package GeWuYou.GFramework.Core
```

## Serialized Transitions, Guards, and Self-Transitions {#transitions}

Register every concrete state type via `Register(state)` before your first transition. The first valid transition—or `StopAsync`—validates the hierarchy topology and freezes the registry. All transitions serialize through an internal `SemaphoreSlim(1, 1)` while preserving the caller's `SynchronizationContext`.

```mermaid
stateDiagram-v2
    [*] --> Configuring: "new StateMachine()"
    Configuring --> Ready: "Register(state) / Unregister<T>()"
    Ready --> GuardCheck: "ChangeToAsync<T>() / GoBackAsync() / ProcessQueuedTransitionsAsync()"
    GuardCheck --> Ready: "Guard returns false or token canceled (stays healthy)"
    GuardCheck --> Faulted: "Guard throws non-cancel exception"
    GuardCheck --> ExitingOld: "Guard returns true"
    ExitingOld --> Faulted: "OnExit / OnExitAsync throws"
    ExitingOld --> EnteringNew: "Exit to LCA, enter top-down, track started states"
    EnteringNew --> Faulted: "OnEnter / OnEnterAsync throws or cancels"
    EnteringNew --> DrainQueue: "Commit history & notify StateChanged"
    DrainQueue --> Ready: "Drain queued transitions in FIFO order"
    Ready --> Stopping: "StopAsync(ct) / DisposeAsync()"
    Faulted --> Stopping: "StopAsync(ct) / DisposeAsync()"
    Stopping --> Stopped: "Exit active hierarchy leaf-to-root + destroy started states in reverse"
    Stopped --> [*]
```

Four transition contracts to keep in mind:

- **Idempotent by default, opt-in self-transitions (`allowSelfTransition`)**: By default (`allowSelfTransition: false`), transitioning to the already-active state returns `false` without running exit/enter hooks or touching history. When you want to restart the current level or reset an active phase, pass `allowSelfTransition: true`: the machine evaluates outgoing guards, exits and re-enters the active leaf state (with an optional new payload), avoids pushing a duplicate history entry, and notifies `StateChanged`.
- **Clean boundary between cancellation and faults**:
  - If `CancellationToken` cancels **before leaving the old state** (while waiting for the gate, inside `CanTransitionToAsync`, or between queued transitions), `OperationCanceledException` is thrown and the machine stays healthy (`Fault == null`).
  - Once `OnExit*` or `OnEnter*` begins, any thrown exception (including mid-transition cancellation) records the first failure in `Fault`, clears pending queued transitions, and locks the machine in a faulted terminal state where only `StopAsync` / `DisposeAsync` are permitted.
- **Partial entry is still cleaned up**: Each state is added to `ActiveStateHierarchy` and the started list right before invoking `OnEnter*`, guaranteeing `StopAsync` still exits and destroys it (and any entered ancestors) if entry fails partway through.
- **Bounded history & back navigation**: `maxHistorySize` caps stored history (`0` disables history). `GoBackAsync` runs the exact same guard, exit, and entry pipeline and pops the history stack only after the transition succeeds.

## Hierarchical States (HFSM) {#hierarchy}

Implement `IHierarchicalState` and return the registered parent state's `Type` from `ParentStateType` to compose parent-child state trees alongside flat states:

- **Lowest Common Ancestor (LCA) exit/entry ordering**:
  - **Sibling switch** (`MatchRoot/StageLoading` → `MatchRoot/StageActive`): exits only `StageLoading` and enters `StageActive` while keeping `MatchRoot` active—shared combat HUD and BGM stay untouched.
  - **Cross-branch switch** (`MatchRoot/StageActive` → `MenuRoot/MenuSettings`): exits the old branch leaf-to-root (`StageActive` → `MatchRoot`), then enters the new branch root-to-leaf (`MenuRoot` → `MenuSettings`).
  - **Hierarchical leaf self-transition** (`allowSelfTransition: true` on `MatchRoot/StageActive`): exits and re-enters only the leaf `StageActive`, keeping `MatchRoot` active.
- **Live hierarchy inspection**: Read `ActiveStateHierarchy` for a root-to-leaf snapshot, or call `IsInState<TState>()` / `IsInState(Type)` to test whether a state is the active leaf or any active ancestor (e.g., checking whether the game is currently anywhere inside `MatchRoot`).
- **Topology validation**: `Register` immediately rejects self-parenting and non-`IState` parent types; multi-node cycles and missing parents throw `InvalidOperationException` before freezing.

## Typed Transition Payloads {#payloads}

Stop stuffing "next stage config" into mutable globals before switching states. Implement `IPayloadState<in TPayload>` (sync) or `IAsyncPayloadState<in TPayload>` (async—preferred if both are implemented) on the target state and call `ChangeToAsync<TState, TPayload>(payload, allowSelfTransition, cancellationToken)`:

- **Zero reflection, NativeAOT-safe**: Payload dispatch relies strictly on compile-time generic type checks with zero reflection.
- **Contravariant `in TPayload`**: A state accepting a base or interface payload smoothly accepts more specific derived payloads.
- **Pre-exit validation**: If the target state does not accept the supplied payload type, `InvalidOperationException` is thrown before exiting the current state and without setting `Fault`.
- **Seamless HFSM composition**: Entering a hierarchical leaf with a payload runs normal `OnEnter*` on newly entered ancestors and delivers the typed `payload` to the leaf.

## Safe Re-entrant Queued Transitions {#queued-transitions}

A classic game flow is: "once `StageLoadingState` finishes loading assets in `OnEnterAsync`, immediately transition into `StageActiveState`." Calling `await machine.ChangeToAsync<StageActiveState>()` directly inside `OnEnterAsync` throws `InvalidOperationException` immediately to prevent self-deadlock.

Instead, enqueue the follow-up with **`QueueTransition`**:

- `QueueTransition<TState>(bool allowSelfTransition = false)`
- `QueueTransition<TState, TPayload>(TPayload payload, bool allowSelfTransition = false)`
- `QueueTransition(Type targetStateType, bool allowSelfTransition = false)`

Queued requests drain strictly in FIFO order:

- **Enqueued during an active transition**: Drains automatically in FIFO order right after the current transition commits history and notifies `StateChanged`.
- **Enqueued while idle**: Never spawns hidden fire-and-forget background tasks; await `machine.ProcessQueuedTransitionsAsync(cancellationToken)` when ready to drain deterministically and get the count of successful transitions.
- **Infinite ping-pong guard**: `maxQueuedTransitionDepth` (default `StateMachine.DefaultMaxQueuedTransitionDepth = 32`) catches runaway loops—exceeding the cap clears the queue and throws `InvalidOperationException`.

## Real-Game Example: Hierarchical Stage Flow with Payloads {#example}

This complete example combines HFSM (`MatchRootState` as the shared parent), an async typed payload (`StagePayload`), re-entrant `QueueTransition<StageActiveState>()`, an opt-in self-transition to restart the stage, and cancellable `StopAsync`:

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
    public override void OnEnter(IState? from) => Console.WriteLine("Entered MatchRoot (HUD & BGM ready)");
    public override void OnExit(IState? to) => Console.WriteLine("Exited MatchRoot");
}

public sealed class StageLoadingState(StateMachine machine)
    : AsyncStateBase, IHierarchicalState, IAsyncPayloadState<StagePayload>
{
    public Type? ParentStateType => typeof(MatchRootState);

    public override Task OnEnterAsync(IState? from, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public async Task OnEnterAsync(
        IState? from,
        StagePayload payload,
        CancellationToken cancellationToken = default)
    {
        await Task.Delay(50, cancellationToken);
        Console.WriteLine($"Loaded {payload.StageId} (difficulty {payload.Difficulty})");
        // Queue the next transition safely inside callbacks instead of re-entering ChangeToAsync.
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

        // 1. Enters MatchRoot -> StageLoading(payload), then auto-drains into StageActive
        //    while keeping MatchRoot active via LCA.
        await machine.ChangeToAsync<StageLoadingState, StagePayload>(
            new StagePayload("arena-01", 2),
            cancellationToken: cancellationToken);

        Console.WriteLine($"In MatchRoot: {machine.IsInState<MatchRootState>()}");

        // 2. Opt-in self-transition re-enters only StageActive without exiting MatchRoot.
        await machine.ChangeToAsync<StageActiveState>(allowSelfTransition: true, cancellationToken);

        // 3. Exits StageActive -> MatchRoot leaf-to-root, then destroys started states in reverse.
        await machine.StopAsync(cancellationToken);
    }
}
```

## Faults and Cancellable Shutdown {#shutdown}

When a callback throws during a transition, `machine.Fault` exposes the first captured exception and every subsequent transition, guard check, queue operation, or history clear throws `InvalidOperationException`. Await `StopAsync()` to clean up, then create a fresh instance if needed.

Calling `StopAsync(CancellationToken)` (`DisposeAsync()` and `DestroyAsync()` forward to `StopAsync(CancellationToken.None)` and share the same terminal task) runs five steps:

1. **Pre-cancel check**: If `cancellationToken` is already canceled on entry, returns a canceled `ValueTask` immediately without stopping the machine.
2. **Await in-flight transition**: Freezes the machine and waits for any active transition to finish. If `cancellationToken` cancels while waiting, that caller receives `OperationCanceledException` while the shared terminal cleanup still finishes safely once the active transition completes.
3. **Leaf-to-root hierarchy exit**: Exits every state in `ActiveStateHierarchy` from leaf to root with `to: null` and `CancellationToken.None` (terminal cleanup is never cut short).
4. **Reverse-order business teardown**: Iterates every state that ever began entering in reverse order, invoking `IAsyncDestroyable.DestroyAsync()` (preferred) or `IDestroyable.Destroy()`.
5. **Clear references & aggregate errors**: Clears `Current`, `ActiveStateHierarchy`, history, registrations, queued transitions, and `StateChanged` subscribers; multiple cleanup failures are aggregated into an `AggregateException`.

::: info Borrowed State Ownership
Registered states are **borrowed**: `StateMachine` invokes business hooks (`OnExit*` and `Destroy*`) and **never** calls `IDisposable.Dispose` / `IAsyncDisposable.DisposeAsync` on them. Underlying resource disposal remains with the creator or DI container.
:::

## Key API and Contracts {#api-reference}

| API | Namespace | Responsibility | Threading & Ownership Contract |
| --- | --- | --- | --- |
| `StateMachine(maxHistorySize = 10, observerLogger = null, maxQueuedTransitionDepth = 32)` | `GFramework.Core.State` | Standalone serialized state machine implementing `IStateMachine` and `IAsyncDestroyable` | Serialized via `SemaphoreSlim`; preserves caller `SynchronizationContext`; isolates `StateChanged` observer errors |
| `Register(IState)` / `Unregister<T>()` | `GFramework.Core.Abstractions.State` | Registers or removes unique concrete state types before first transition | Immediately rejects self-parenting and non-`IState` parents; throws `InvalidOperationException` after freeze |
| `ActiveStateHierarchy` / `IsInState<TState>()` / `IsInState(Type)` | `GFramework.Core.Abstractions.State` | Inspects the active root-to-leaf hierarchy and ancestor membership | Lock-protected snapshot; matches exact concrete state types |
| `ChangeToAsync<T>(bool allowSelfTransition, CancellationToken)` | `GFramework.Core.Abstractions.State` | Runs guards, LCA exit/entry, history commit, `StateChanged`, and FIFO queue drain | `allowSelfTransition` defaults to `false`; direct re-entrancy inside callbacks throws `InvalidOperationException` |
| `ChangeToAsync<TState, TPayload>(payload, allowSelfTransition = false, ct)` | `GFramework.Core.Abstractions.State` | Zero-reflection entry into `IAsyncPayloadState<TPayload>` or `IPayloadState<TPayload>` | Validates payload compatibility before exiting the current state; NativeAOT-safe |
| `QueueTransition<TState>(...)` / `QueueTransition<TState, TPayload>(...)` / `ProcessQueuedTransitionsAsync(ct)` | `GFramework.Core.Abstractions.State` | Re-entrant-safe FIFO transition queue and explicit idle drain | Protected by `maxQueuedTransitionDepth` loop guard |
| `GoBackAsync(ct)` / `GetStateHistory()` / `ClearHistory()` | `GFramework.Core.Abstractions.State` | Bounded successful-transition history navigation (most recent first) | Calling `ClearHistory()` during an active transition or callback throws |
| `StopAsync(CancellationToken)` / `DisposeAsync()` | `GFramework.Core.Abstractions.State` | Idempotent terminal shutdown, leaf-to-root exit, and reverse cleanup of started states | Honors pre-cancellation and wait cancellation; un-canceled stop and `DisposeAsync()` share one terminal task |

## Common Pitfalls {#pitfalls}

::: warning Calling `await ChangeToAsync` directly inside `OnEnter` / `OnExit` throws immediately
Invoking `ChangeToAsync`, `GoBackAsync`, `CanChangeToAsync`, `ClearHistory`, `ProcessQueuedTransitionsAsync`, or `StopAsync` directly inside `OnEnter*`, `OnExit*`, `CanTransitionTo*`, or `StateChanged` throws `InvalidOperationException` to prevent self-deadlock. Always use `QueueTransition(...)` inside callbacks.
:::

::: warning Don't break engine main-thread affinity with `ConfigureAwait(false)`
`StateMachine` preserves the caller's `SynchronizationContext` across `await` points. If your states touch Godot scene-tree nodes or native UI, initiate `ChangeToAsync` on the main thread and avoid `ConfigureAwait(false)` inside state hooks.
:::

::: tip Drive `AsyncStateBase` through the async state machine
Calling the explicit synchronous `IState` interface members on `AsyncStateBase` directly throws `NotSupportedException`. Running through `StateMachine` automatically prefers `IAsyncState` and `IAsyncPayloadState<TPayload>`.
:::

## Next Steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Asynchronous State Machine Tutorial","description":"Walk through a full game-flow state machine with guards and async asset loading.","href":"/tutorials/state-machine-tutorial.html","badge":"Tutorial"},
  {"title":"Coroutines","description":"Handle frame-driven timers, waits, and staged animations outside mode switches.","href":"/core/coroutine.html","badge":"Timing"},
  {"title":"Pause Requests","description":"Decouple pause menus and cutscenes from high-level mode transitions.","href":"/core/pause.html","badge":"Flow"},
  {"title":"Application Composition and Lifecycle","description":"Register StateMachine with AddComponent<IStateMachine> for automatic startup and teardown.","href":"/core/architecture.html","badge":"Composition"}
]' />
