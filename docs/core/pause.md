---
title: "Pause Requests"
description: "Compose overlapping menu, cutscene, and subsystem pauses safely using independent tokens, pause groups, and RAII scopes."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["PauseStackManager", "IPauseStackManager", "PauseToken", "PauseScope", "PauseGroup", "IPauseHandler", "PauseStateChangedEventArgs"]
difficulty: "beginner"
---

# Pause Requests {#overview}

`PauseStackManager` replaces fragile boolean `isPaused` flags with a token-based, multi-group pause stack. When a pause menu, a settings overlay, and a cutscene overlap, each caller holds its own `PauseToken` (or `PauseScope`) and releases it independently; the group only resumes when the final active token for that group is popped.

## When to Use

Use `IPauseStackManager` whenever two or more independent features can request a pause at the same time (for example, opening an inventory modal during a tutorial popup, or losing application focus while in a cutscene). Using independent tokens guarantees that closing one overlay never prematurely unpauses another.

## Token and Group Lifecycle

Each `PauseGroup` (`Global`, `Gameplay`, `Animation`, `Audio`, `Custom1`–`Custom3`) maintains its own pause stack. Handlers (`IPauseHandler`) and `OnPauseStateChanged` only fire on edge transitions (`depth 0 -> 1` pauses; `depth 1 -> 0` resumes). Tokens can be popped in **any order**, not only LIFO:

```mermaid
flowchart TD
    Running["Group Running (Depth = 0)"] -->|"Push('Pause Menu')"| Paused1["Paused (Depth = 1) -> Notify IPauseHandler(true)"]
    Paused1 -->|"Push('Cutscene') or using PauseScope"| Paused2["Paused (Depth = 2) -> Already Paused (No Duplicate Notify)"]
    Paused2 -->|"Pop(menuToken) out-of-order"| Paused1B["Still Paused (Depth = 1: Cutscene active)"]
    Paused1B -->|"Dispose PauseScope / Pop(cutsceneToken)"| Resumed["Group Resumed (Depth = 0) -> Notify IPauseHandler(false)"]
```

## Setup

Install `GeWuYou.GFramework.Core` (targets `net8.0`, `net9.0`, and `net10.0`):

```bash
dotnet add package GeWuYou.GFramework.Core
```

## Minimal Working Example

Register an `IPauseHandler` to bridge pause transitions to your simulation or engine adapter, use `Push`/`Pop` for event-driven UI routes, and use `PauseScope` for short lexical blocks:

```csharp
using System;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Pause;
using GFramework.Core.Pause;

public sealed class SimulationPauseHandler : IPauseHandler
{
    public int Priority => 0; // Lower value runs first.

    public void OnPauseStateChanged(PauseGroup group, bool isPaused)
    {
        if (group is PauseGroup.Global or PauseGroup.Gameplay)
        {
            Console.WriteLine($"[{group}] Simulation paused = {isPaused}");
        }
    }
}

public static class PauseDemo
{
    public static async Task RunAsync()
    {
        await using var pauses = new PauseStackManager();
        pauses.RegisterHandler(new SimulationPauseHandler());

        // Event-driven requests keep their own PauseToken.
        PauseToken menuToken = pauses.Push("Pause menu", PauseGroup.Gameplay);

        // Short operations use PauseScope with `using` for automatic Pop on exit.
        using (pauses.PauseScope("Settings dialog", PauseGroup.Gameplay))
        {
            Console.WriteLine($"Depth: {pauses.GetPauseDepth(PauseGroup.Gameplay)}"); // 2
            Console.WriteLine($"Reasons: {string.Join(", ", pauses.GetPauseReasons(PauseGroup.Gameplay))}");
        } // Settings dialog popped -> depth is 1, still paused.

        // Popping the final token resumes Gameplay (depth 1 -> 0) and notifies handlers.
        pauses.Pop(menuToken);
    }
}
```

## Key API & Contract

| API | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `PauseStackManager(ILogger? logger = null)` | `GFramework.Core.Pause` | Thread-safe implementation of `IPauseStackManager` and `IAsyncDestroyable`. | Uses `ReaderWriterLockSlim` internally; notifications (`IPauseHandler` and `OnPauseStateChanged`) always run **outside** the lock. |
| `Push(string reason, PauseGroup group = PauseGroup.Global)` | `GFramework.Core.Abstractions.Pause` | Adds a pause request and returns a unique `PauseToken`. | Caller owns the token and must pass it to `Pop(token)` once finished. |
| `Pop(PauseToken token)` | `GFramework.Core.Abstractions.Pause` | Removes the matching request (even if non-top-of-stack) and returns `true` if found. | Returns `false` safely for `PauseToken.Invalid` or already-popped tokens. |
| `PauseScope(string reason, PauseGroup group = PauseGroup.Global)` | `GFramework.Core.Abstractions.Pause` | Pushes a request and returns an `IDisposable` (`PauseScope`) that calls `Pop` on `Dispose()`. | Ideal for `using` statements; idempotent `Dispose()` prevents double-pop. |
| `RegisterHandler(IPauseHandler)` / `UnregisterHandler(IPauseHandler)` | `GFramework.Core.Abstractions.Pause` | Registers subsystem pause adapters ordered by ascending `IPauseHandler.Priority`. | Exceptions from one handler are logged and isolated so remaining handlers still run. |
| `IsPaused(group)` / `GetPauseDepth(group)` / `GetPauseReasons(group)` | `GFramework.Core.Abstractions.Pause` | Queries current state and diagnostic reasons for a specific `PauseGroup`. | Thread-safe read lock; `GetPauseReasons` returns a snapshot list. |
| `ClearGroup(group)` / `ClearAll()` | `GFramework.Core.Abstractions.Pause` | Emergency reset that removes all active tokens for one or all groups and notifies resumed groups. | Previously issued tokens become expired and subsequent `Pop` calls return `false`. |
| `DestroyAsync()` / `DisposeAsync()` | `GFramework.Core.Pause` | Marks the manager disposed, resumes any still-paused groups via handlers/events, and releases locks. | Subsequent operations throw `ObjectDisposedException`. |

## Pitfalls & Best Practices

::: warning Capture Every Token and Scope (`GF_Life_002`)
Discarding the `PauseToken` returned by `Push(...)` or the `IDisposable` returned by `PauseScope(...)` leaves a permanent frame on the pause stack so the group can never resume naturally. If you install `GeWuYou.GFramework.Analyzers`, diagnostic **`GF_Life_002`** warns whenever an `IPauseStackManager` handle or token is ignored.
:::

::: warning Remember Group Independence
`PauseGroup.Global`, `PauseGroup.Gameplay`, `PauseGroup.Animation`, and `PauseGroup.Audio` track separate stacks. Checking `IsPaused(PauseGroup.Gameplay)` does **not** automatically reflect `PauseGroup.Global` unless your `IPauseHandler` or consumer handles both groups explicitly.
:::

::: tip Engine Integration
In Godot projects, register the [Godot Pause Adapter](../godot/pause.md) so `PauseGroup` transitions synchronize with `SceneTree.Paused`, and assign pause policies per UI route instead of toggling `SceneTree.Paused` manually.
:::

## Related Topics

- [Godot Pause Adapter](../godot/pause.md) — Engine-level integration with `SceneTree.Paused` and UI routes.
- [Pause System Tutorial](../tutorials/pause-system.md) — End-to-end walkthrough of layered menus and cutscenes.
- [Static Analyzers](../analyzers/index.md) — Learn how `GF_Life_002` catches leaked pause handles at compile time.
