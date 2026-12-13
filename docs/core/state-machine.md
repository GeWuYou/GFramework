---
title: "Asynchronous State Machines"
description: "Coordinate serialized synchronous and asynchronous state transitions, guards, bounded back history, fault isolation, and deterministic shutdown."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["StateMachine", "IStateMachine", "IState", "IAsyncState", "StateBase", "AsyncStateBase", "StateChangedEvent"]
difficulty: "intermediate"
---

# Asynchronous State Machines {#overview}

`StateMachine` coordinates mutually exclusive runtime modes—such as boot, title menu, match gameplay, and results—where entering or leaving a mode may require asynchronous setup, guard checks, or ordered teardown. Transitions are strictly serialized so two concurrent requests never overlap exit and entry hooks.

## When to Use

Use `StateMachine` when an application or game subsystem transitions across distinct lifecycle states that must run exit and entry logic in order. For frame-by-frame gameplay sequences that wait on timers or conditions, use [Coroutine Scheduling](./coroutine.md). For pure data snapshots without lifecycle hooks, use [Shared State](./state-management.md).

| Need | Recommended Abstraction |
| --- | --- |
| Synchronous mode hooks (`OnEnter`, `OnExit`, `CanTransitionTo`) | `IState` / `StateBase` |
| Asynchronous setup, resource loading, or cancellation-aware guards | `IAsyncState` / `AsyncStateBase` |
| Automatic reverse-order teardown during `StopAsync` | Implement `IAsyncDestroyable` or `IDestroyable` on states |

## Setup

Install `GeWuYou.GFramework.Core` (targets `net8.0`, `net9.0`, and `net10.0`):

```bash
dotnet add package GeWuYou.GFramework.Core
```

## Transitions {#transitions}

Register every concrete state type before starting the first transition; the first `ChangeToAsync`, `GoBackAsync`, or `StopAsync` call freezes registration. Each transition executes serially under an internal semaphore (`SemaphoreSlim(1, 1)`) and preserves the caller's `SynchronizationContext`.

```mermaid
stateDiagram-v2
    [*] --> Configuring: "new StateMachine()"
    Configuring --> Ready: "Register(state) / Unregister<T>()"
    Ready --> GuardCheck: "ChangeToAsync<T>() or GoBackAsync()"
    GuardCheck --> Ready: "Guard returns false or token canceled (not faulted)"
    GuardCheck --> Faulted: "Guard throws non-cancellation error"
    GuardCheck --> ExitingOld: "Guard returns true"
    ExitingOld --> Faulted: "OnExit / OnExitAsync throws"
    ExitingOld --> EnteringNew: "Update Current & track started state"
    EnteringNew --> Faulted: "OnEnter / OnEnterAsync throws (or cancels)"
    EnteringNew --> Ready: "Commit history & notify StateChanged"
    Ready --> Stopping: "StopAsync() / DisposeAsync()"
    Faulted --> Stopping: "StopAsync() / DisposeAsync()"
    Stopping --> Stopped: "Exit Current(null) + Destroy started states in reverse"
    Stopped --> [*]
```

Key transition guarantees verified by `StateMachine`:

- **Same-state and rejected transitions**: Transitioning to the already-active state or failing `CanTransitionTo` / `CanTransitionToAsync` returns `false` without mutating `Current` or history.
- **Cancellation vs. fault behavior**:
  - If `CancellationToken` is canceled **before exit begins** (including while waiting for the operation gate or inside `CanTransitionToAsync`), `OperationCanceledException` is thrown and the machine is **not** poisoned (`Fault` remains `null`).
  - Once `OnExit` / `OnExitAsync` starts, any thrown exception (including cancellation during exit or entry) records the first error in `Fault` and transitions the machine into a terminal faulted state where only `StopAsync` / `DisposeAsync` is permitted.
- **Partial entry tracking**: `Current` is updated and the target state is added to the started list before `OnEnter` / `OnEnterAsync` runs, ensuring `StopAsync` still invokes cleanup on a state that failed halfway through acquiring resources.
- **Bounded history & back navigation**: `maxHistorySize` caps retained previous states (`0` disables history). `GoBackAsync` pops the most recent previous state only after its guard, exit, and entry succeed.

## Minimal Working Example

Construct states with their constructor dependencies before registering them. Mix synchronous (`StateBase`) and asynchronous (`AsyncStateBase`) states in the same machine:

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Abstractions.State;
using GFramework.Core.State;

public sealed class MenuState : StateBase
{
    public override void OnEnter(IState? from) => Console.WriteLine("Entered Menu");
    public override void OnExit(IState? to) => Console.WriteLine("Exited Menu");
}

public sealed class PlayingState : AsyncStateBase, IAsyncDestroyable
{
    private bool _matchDirty;

    public override async Task OnEnterAsync(IState? from, CancellationToken cancellationToken = default)
    {
        await Task.Delay(50, cancellationToken);
        _matchDirty = true;
        Console.WriteLine("Entered Playing");
    }

    public override Task<bool> CanTransitionToAsync(IState target, CancellationToken cancellationToken = default)
        => Task.FromResult(true);

    public override Task OnExitAsync(IState? to, CancellationToken cancellationToken = default)
    {
        Console.WriteLine(to is null ? "Terminal Playing exit" : $"Leaving Playing for {to.GetType().Name}");
        return Task.CompletedTask;
    }

    public ValueTask DestroyAsync()
    {
        _matchDirty = false;
        Console.WriteLine("Cleaned up Playing business state");
        return ValueTask.CompletedTask;
    }
}

public static class StateMachineDemo
{
    public static async Task RunAsync()
    {
        await using var machine = new StateMachine(maxHistorySize: 10);
        machine.Register(new MenuState()).Register(new PlayingState());
        machine.StateChanged += (_, e) =>
            Console.WriteLine($"{e.OldState?.GetType().Name ?? "None"} -> {e.NewState?.GetType().Name ?? "None"}");

        await machine.ChangeToAsync<MenuState>();
        if (await machine.CanChangeToAsync<PlayingState>())
        {
            await machine.ChangeToAsync<PlayingState>();
        }

        // Returns to MenuState using the same guard, exit, entry, and notification pipeline.
        await machine.GoBackAsync();

        // Explicit shutdown (also invoked by DisposeAsync / await using).
        await machine.StopAsync();
    }
}
```

## Faults and Shutdown {#shutdown}

When a callback throws during a transition, inspect `machine.Fault` to read the first captured exception. A faulted machine rejects further `ChangeToAsync`, `CanChangeToAsync`, `GoBackAsync`, and `ClearHistory` calls with `InvalidOperationException` until it is stopped and replaced.

Calling `StopAsync()` (or `DisposeAsync()` / `DestroyAsync()`, which share the exact same terminal task):

1. Freezes the machine and waits for any in-flight transition to finish.
2. Exits `Current` with `to: null` and `CancellationToken.None` (terminal cleanup is never canceled).
3. Iterates over every state that ever began entry in **reverse order**, calling `IAsyncDestroyable.DestroyAsync()` (preferred) or `IDestroyable.Destroy()`.
4. Clears `Current`, history, registrations, and `StateChanged` subscribers. If any cleanup callbacks threw, all errors are aggregated into an `AggregateException`.

Registered state instances are **borrowed**: `StateMachine` runs business cleanup hooks (`OnExit*` and `Destroy*`), while the creator or DI container remains responsible for disposing any `IDisposable` / `IAsyncDisposable` resources held by state objects.

## Key API & Contract

| API | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `StateMachine(int maxHistorySize = 10, ILogger? observerLogger = null)` | `GFramework.Core.State` | Standalone serialized state machine implementing `IStateMachine` and `IAsyncDestroyable`. | Serializes operations via `SemaphoreSlim`; retains caller `SynchronizationContext`; isolates `StateChanged` observer failures. |
| `Register(IState)` / `Unregister<T>()` | `GFramework.Core.Abstractions.State` | Registers or removes unique concrete state types before the first transition. | Throws `InvalidOperationException` if registration is frozen or the concrete type is already registered. |
| `ChangeToAsync<T>(CancellationToken)` | `GFramework.Core.Abstractions.State` | Runs guard, exit, entry, history commit, and `StateChanged` notification. | Rejects re-entrancy from inside a state callback (`InvalidOperationException`). |
| `CanChangeToAsync<T>(CancellationToken)` | `GFramework.Core.Abstractions.State` | Evaluates registration, non-same-state check, and outgoing guard without mutating state. | Serialized with transitions; canceled guard does not fault the machine. |
| `GoBackAsync(CancellationToken)` / `GetStateHistory()` / `ClearHistory()` | `GFramework.Core.Abstractions.State` | Navigates or inspects bounded successful state history (most recent first). | `ClearHistory()` throws if called while a transition is in progress or inside a callback. |
| `StopAsync()` / `DisposeAsync()` | `GFramework.Core.Abstractions.State` | Idempotent terminal shutdown and reverse-order cleanup of started states. | Repeated calls await the same terminal `Task`; throws `AggregateException` if cleanup fails. |

## Pitfalls & Best Practices

::: warning Never Re-Enter the Machine from State Callbacks
Calling `ChangeToAsync`, `GoBackAsync`, `CanChangeToAsync`, `ClearHistory`, or `StopAsync` from inside `OnEnter*`, `OnExit*`, or `CanTransitionTo*` throws `InvalidOperationException` instead of deadlocking. Trigger follow-up transitions outside state callbacks (for example, from an orchestrator or after `await machine.ChangeToAsync<T>()` returns).
:::

::: warning Engine Thread Affinity
`StateMachine` retains the calling `SynchronizationContext` (`ConfigureAwait(true)`). Start transitions that touch Godot nodes or UI controls on the engine's main thread so continuations resume on the owning thread.
:::

::: tip `AsyncStateBase` Requires Async Execution
`AsyncStateBase` explicitly throws `NotSupportedException` if its synchronous `IState` members are called directly. `StateMachine` automatically prefers `IAsyncState` methods whenever a state implements `IAsyncState`.
:::

## Related Topics

- [State Machine Tutorial](../tutorials/state-machine-tutorial.md) — Step-by-step walkthrough of gameplay state flows.
- [Coroutine Scheduling](./coroutine.md) — Frame-driven multi-step flows for animations and gameplay timers.
- [Pause Requests](./pause.md) — Coordinate menu and cutscene pauses independently of state transitions.
