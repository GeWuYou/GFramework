---
title: "UI routes and dialogs"
description: "Navigate layered pages, modal windows, and strongly typed dialogs with pause stack coordination and semantic UI input dispatch."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["UiService", "IUiService", "UiRegistry", "UiRoute", "UiRoute<TArgs>", "UiDialogRoute<TResult>", "UiDialogRoute<TArgs, TResult>", "UiRouteOptions", "UiViewContext", "UiSnapshot"]
difficulty: "intermediate"
---

# UI routes and dialogs {#overview}

`UiService` manages layered UI pages, floating/modal windows, and strongly typed dialogs independently of any UI toolkit. All navigation mutations run through a serialized task chain on your host `IGameDispatcher`, while awaiting a player's dialog choice never blocks that chain—so nested confirmation dialogs can open cleanly on top of modal windows.

```mermaid
flowchart LR
    Caller["Caller / UiViewContext"] --> Queue["UiService Serialized Task Chain"]
    Queue --> Guards["IUiGuard Admission & Close Checks"]
    Guards --> Host["IUiHost (Mount / Layer / Focus on Dispatcher)"]
    Queue --> Pause["IPauseStackManager (Optional PauseWhileVisible)"]
    Queue --> Snap["UiSnapshot (Volatile Read for World Input Gating)"]
    Input["IUiInputDispatcher / DispatchActionAsync"] --> Queue
```

## Define routes and register views {#routes}

Define route tokens once in a shared static class so both registration and call sites share compile-time argument and result types:

| Route token | Use case | Service call |
| --- | --- | --- |
| `UiRoute` | Parameterless page or window | `PushAsync`, `ReplaceAsync`, `ShowAsync` |
| `UiRoute<TArgs>` | Page or window receiving typed arguments | `PushAsync`, `ReplaceAsync`, `ShowAsync` |
| `UiDialogRoute<TResult>` | Parameterless dialog returning `DialogResult<TResult>` | `ShowDialogAsync` |
| `UiDialogRoute<TArgs, TResult>` | Parameterized dialog returning `DialogResult<TResult>` | `ShowDialogAsync` |

Configure visual layering, modality, back-button handling, world action/pointer input blocking, and pause stack participation through `UiRouteOptions`:

<<< ../../Samples/DodgeTheCreeps/DodgeRoutes.cs{csharp}

Register routes and view factories in `UiRegistry`, or use the deferred DI overload `services.AddGameUi((routes, provider) => ..., uiHost, dispatcher)` when view factories need to resolve services from `IServiceProvider`:

::: tip Avoiding circular DI dependencies with `AddGameUi`
When a route factory needs a service that itself depends on `IUiService` (such as a top-level game flow coordinator), resolve that service **inside the route's view factory lambda** rather than eagerly inside `configureRoutes`.
:::

## Open, close, and dispatch input {#navigation}

Provide `UiService` with a `UiRegistry`, an `IUiHost`, an `IGameDispatcher`, and an optional `IPauseStackManager` (required if any registered route sets `UiRouteOptions.PauseWhileVisible = true`).

```csharp
using GFramework.Game.Abstractions.UI;

// Open a page or window with typed arguments
var hudResult = await uiService.ShowAsync(DodgeRoutes.Hud, 0).ConfigureAwait(false);

// Await a strongly typed modal dialog result without blocking nested UI operations
DialogResult<bool> confirmed = await uiService.ShowDialogAsync(
    DodgeRoutes.Confirm,
    () => "Discard unsaved progress?").ConfigureAwait(false);

if (confirmed.Accepted && confirmed.Value)
{
    await uiService.ReplaceAsync(DodgeRoutes.Menu, false).ConfigureAwait(false);
}
```

- **Inside a view**: Access the current instance handle or close/complete the view through `UiViewContext`.
- **World input gating**: Read the lock-free `uiService.Snapshot` (`BlocksWorldActionInput`, `BlocksWorldPointerInput`, active entries) in your gameplay input loop to suppress world actions or clicks while modal UI is visible.
- **Semantic UI actions**: Route confirm, cancel/back, and navigation events into the active UI stack via `uiService.DispatchActionAsync(UiInputAction)` (or through [IUiInputDispatcher](./input.md)).

## Release views {#shutdown}

- Have each view factory return a view lease (`IUiViewLease` / disposable lease) that owns releasing the native UI node or view resources when closed or stopped.
- Schedule follow-up navigation **outside** lifecycle callbacks to avoid reentrancy.
- During shutdown, await `uiService.StopAsync()` (or `DisposeAsync()`) **before** releasing the native `IUiHost` mount root, `IGameDispatcher`, and `IPauseStackManager`.

See [Godot UI mounting](../godot/ui.md) for a complete Godot `Control` host integration.

## Key APIs and contracts

| Type | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `UiService` | `GFramework.Game.UI` | Serialized page/window/dialog lifecycle, guards, pause coordination, and `Snapshot` | Dispatches factory/host callbacks to `IGameDispatcher`; owns view leases until close/stop |
| `UiRegistry` | `GFramework.Game.UI` | Collects route definitions and view/dialog factories before service construction | Copied into `UiService` at construction time |
| `UiRouteOptions` | `GFramework.Game.Abstractions.UI` | Declares `Kind`, `Layer`, `Modal`, `AllowBack`, `BlocksWorldActionInput`, `BlocksWorldPointerInput`, `PauseWhileVisible` | Immutable policy per route |
| `UiSnapshot` | `GFramework.Game.Abstractions.UI` | Immutable snapshot of visible entries and world-input blocking flags | Safe lock-free volatile read (`Volatile.Read`) from gameplay loop |
| `IUiHost` | `GFramework.Game.Abstractions.UI` | Engine-specific mount, z-layer ordering, and focus adapter | Caller-owned; keep alive until `UiService.StopAsync` completes |

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "Godot UI", "description": "Bind UiService to Godot Control layers, focus handling, and PauseStackManager.", "href": "/godot/ui", "badge": "Godot"},
  {"title": "Input bindings and UI actions", "description": "Map keyboard/gamepad actions to UiInputAction and dispatch into UiService.", "href": "/game/input", "badge": "Input"},
  {"title": "Scene routing", "description": "Coordinate UI teardown and scene replacement behind SceneTransitionCoordinator.", "href": "/game/scene#transition-coordinator", "badge": "Transitions"}
]' />
