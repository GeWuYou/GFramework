---
title: "Coordinate Game State Transitions"
description: "Model Menu, Playing, and guarded back navigation with GFramework's serialized async StateMachine and AsyncStateBase."
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8 / 9 / 10 (Host-agnostic)"
key_apis: ["StateMachine", "IStateMachine", "AsyncStateBase", "IAsyncState", "StateChangedEvent"]
difficulty: "beginner"
---

# Coordinate Game State Transitions {#overview}

Game flow modes — such as `MenuState` and `PlayingState` — often need async transitions (loading a level, showing an exit confirmation guard before leaving play) and must never overlap or corrupt state when triggered concurrently. `GFramework.Core.State.StateMachine` serializes all transitions, enforces outgoing guards (`CanTransitionToAsync`), tracks bounded history for `GoBackAsync()`, notifies observers via `StateChanged`, and cleans up cleanly on `StopAsync()`.

```mermaid
stateDiagram-v2
    [*] --> MenuState : "ChangeToAsync<MenuState>()"
    MenuState --> PlayingState : "ChangeToAsync<PlayingState>()"
    PlayingState --> PlayingState : "CanTransitionToAsync == false (Exit Rejected)"
    PlayingState --> MenuState : "GoBackAsync() (Guard Accepted)"
    MenuState --> [*] : "StopAsync()"
    PlayingState --> [*] : "StopAsync()"
```

## Prerequisites & Goal

- **Prerequisites**: .NET 8 / 9 / 10 SDK and `GeWuYou.GFramework.Core`.
- **Goal**: Define constructor-injected `MenuState` and `PlayingState` classes inheriting `AsyncStateBase`, register them, observe `StateChanged`, test a rejected exit guard, navigate back via `GoBackAsync()`, and stop cleanly with `StopAsync()`.

## Step-by-Step Implementation

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.State;
using GFramework.Core.State;

public sealed class MenuState(Action<string> updateView) : AsyncStateBase
{
    public override Task OnEnterAsync(IState? from, CancellationToken cancellationToken = default)
    {
        updateView("Menu");
        return Task.CompletedTask;
    }
}

public sealed class PlayingState(Func<Task<bool>> confirmLeaveAsync, Action<string> updateView) : AsyncStateBase
{
    public override Task OnEnterAsync(IState? from, CancellationToken cancellationToken = default)
    {
        updateView("Playing");
        return Task.CompletedTask;
    }

    public override Task<bool> CanTransitionToAsync(IState target, CancellationToken cancellationToken = default)
    {
        // Guard returning to Menu (e.g., ask whether to discard unsaved progress)
        return target is MenuState ? confirmLeaveAsync() : Task.FromResult(true);
    }
}

public static class GameFlowExample
{
    public static async Task RunAsync()
    {
        var allowLeave = false;
        var activeScreen = string.Empty;

        await using var machine = new StateMachine(maxHistorySize: 5);
        machine.StateChanged += (_, e) => activeScreen = $"Transitioned -> {e.NewState.GetType().Name}";

        // 1. Register all states before the first transition (registration freezes on first ChangeToAsync)
        machine
            .Register(new MenuState(screen => activeScreen = screen))
            .Register(new PlayingState(() => Task.FromResult(allowLeave), screen => activeScreen = screen));

        // 2. Enter Menu, then move to Playing
        await machine.ChangeToAsync<MenuState>();
        await machine.ChangeToAsync<PlayingState>();

        // 3. Guard rejects exit -> machine stays in PlayingState and returns false
        var leftEarly = await machine.GoBackAsync();
        // leftEarly == false, machine.Current is PlayingState

        // 4. Guard approves -> GoBackAsync returns to MenuState
        allowLeave = true;
        var returnedToMenu = await machine.GoBackAsync();
        // returnedToMenu == true, machine.Current is MenuState

        // 5. Stop cleanly on host exit
        await machine.StopAsync();
    }
}
```

::: warning Avoid Reentrant Transitions & Own External Resources
- **No reentrant transitions**: Never await `ChangeToAsync`, `GoBackAsync`, or `StopAsync` from inside `OnEnterAsync`, `OnExitAsync`, or `CanTransitionToAsync` — `StateMachine` rejects reentrant calls to prevent deadlocks. Trigger follow-up transitions from an external coordinator or after `StateChanged`.
- **Borrowed states**: `StateMachine` invokes exit cleanup on `StopAsync()` but never calls `IDisposable.Dispose()` on registered states; the host owns state resource lifetimes.
- **Observer isolation**: Exceptions thrown by `StateChanged` subscribers are isolated and never fault the state machine.
:::

## Verification

Verify the four key invariants in unit tests (or run the Core state machine tests from the repository root):
1. Entering `MenuState` and transitioning to `PlayingState` fires `StateChanged` in order.
2. When `CanTransitionToAsync` returns `false`, `ChangeToAsync<MenuState>()` and `GoBackAsync()` both return `false` and `machine.Current` remains `PlayingState`.
3. `GoBackAsync()` succeeds once the guard approves and restores `MenuState`.
4. `await machine.StopAsync()` awaits any active transition, runs cleanup, and clears `Current` to `null`.

```bash
dotnet test GFramework.Core.Tests -c Release --filter "FullyQualifiedName~StateMachine"
```

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Core State Machine Reference", "description": "Explore Fault semantics, CanChangeToAsync, history inspection, and cancellation.", "href": "/core/state-machine", "badge": "Reference" },
  { "title": "Compose a Godot Host", "description": "Dispatch StateMachine operations on Godot main thread via IGameDispatcher.", "href": "/godot/architecture", "badge": "Godot" },
  { "title": "Test Game Rules and Use Cases", "description": "Write fast engine-free unit tests for flow and domain logic.", "href": "/tutorials/unit-testing", "badge": "Testing" }
]' />
