---
title: "Scene routing"
description: "Manage scene stacks, route guards, lifecycle transitions, and atomic cross-layer curtain coordination."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["SceneRouter", "ISceneRouter", "ISceneFactory", "ISceneRoot", "SceneTransitionCoordinator", "ISceneTransitionCoordinator", "ISceneTransitionCurtain", "GameServiceCollectionExtensions"]
difficulty: "intermediate"
---

# Scene routing {#overview}

`SceneRouter` manages a stack of gameplay scenes (such as title screen, world level, and sub-levels) independently of any engine API. It serializes navigation requests, evaluates `ISceneRouteGuard` checks before mutating state, runs transition handlers, and dispatches every scene attachment and lifecycle callback onto your host `IGameDispatcher`.

## Set up the router {#setup}

Supply `ISceneFactory`, `ISceneRoot`, and `IGameDispatcher` to `SceneRouter` directly or via `services.AddGameScenes(...)`:

```csharp
using GFramework.Game.Runtime;
using GFramework.Game.Scene;
using Microsoft.Extensions.DependencyInjection;

var dispatcher = new InlineGameDispatcher(); // Use GodotGameDispatcher in Godot hosts

var services = new ServiceCollection();
services
    .AddGameScenes(sceneFactory, sceneRoot, dispatcher)
    .AddSceneTransitionCoordinator(curtain, defaultSkipAnimation: false, dispatcher: dispatcher);
```

- Pure managed hosts and unit tests can use `InlineGameDispatcher`.
- Godot 4.8 projects should use the [Godot scene adapter](../godot/scene.md) together with the host's main-thread dispatcher.
- Register optional `ISceneRouteGuard` and `ISceneTransitionHandler` / `ISceneAroundTransitionHandler` extensions at composition time before starting navigation.

## Navigate {#navigation}

| Operation | Call | Stack effect |
| --- | --- | --- |
| Replace the scene stack | `ReplaceAsync` | Unloads active scenes and mounts the target scene as the sole stack entry |
| Overlay a new scene | `PushAsync` | Pauses/suspends the current top scene and pushes a new scene above it |
| Return to the previous scene | `PopAsync` | Exits and unloads the top scene, then resumes the scene underneath |

Inspect the returned `SceneOperationResult` to handle guard rejections cleanly without treating them as unhandled exceptions.

::: warning Avoid reentrant navigation and follow shutdown order
- Schedule follow-up navigation **outside** scene lifecycle callbacks rather than calling `ReplaceAsync`/`PushAsync`/`PopAsync` recursively inside `OnEnter`/`OnExit`.
- On shutdown, await `router.DisposeAsync()` (or stop the router) **before** releasing `ISceneRoot`, `ISceneFactory`, and `IGameDispatcher`.
:::

## Cross-layer transition coordination {#transition-coordinator}

Switching between major game states (for example, Title → Match or Match → Summary) often requires closing UI routes, swapping audio tracks, and calling `ISceneRouter.ReplaceAsync` atomically behind a single fade-to-black or shader wipe.

Implement `ISceneTransitionCurtain` (`CloseAsync` / `OpenAsync`) and register `SceneTransitionCoordinator` via `AddSceneTransitionCoordinator`:

```mermaid
sequenceDiagram
    participant Caller as "Flow Coordinator"
    participant Coord as "SceneTransitionCoordinator"
    participant Curtain as "ISceneTransitionCurtain"
    participant Action as "Transition Action (UI + Audio + SceneRouter)"

    Caller->>Coord: RunAsync(action, skipAnimation)
    Coord->>Coord: Serialize in queue & reject reentrancy
    alt skipAnimation == false
        Coord->>Curtain: CloseAsync(ct) on host dispatcher
        Curtain-->>Coord: Screen covered & input blocked
    end
    Coord->>Action: Execute transitionAction(ct)
    Action-->>Coord: Complete (or throws error)
    alt Curtain was closed
        Coord->>Curtain: OpenAsync() guaranteed in finally
        Curtain-->>Coord: Screen revealed
    end
    Coord-->>Caller: Return result or propagate error
```

```csharp
using GFramework.Game.Abstractions.Scene;

await transitionCoordinator.RunAsync(async ct =>
{
    await uiService.BackAsync(ct).ConfigureAwait(true);
    await sceneRouter.ReplaceAsync("gameplay", enterParam, ct).ConfigureAwait(true);
    await uiService.ShowAsync(AppRoutes.Hud, initialScore, ct).ConfigureAwait(true);
}, skipAnimation: isHeadlessSmoke).ConfigureAwait(false);
```

Key guarantees of `SceneTransitionCoordinator`:

- **Serialized queue**: Concurrent calls to `RunAsync` execute strictly one after another so fades and scene swaps never interleave.
- **Reentrancy rejection**: Calling `RunAsync` or `StopAsync` from inside an active `RunAsync` callback throws `InvalidOperationException` immediately instead of deadlocking.
- **Guaranteed curtain open**: Once `CloseAsync` succeeds, `OpenAsync` is always invoked even if `transitionAction` throws, preventing a permanently black screen.
- **Headless / smoke bypass**: Pass `skipAnimation: true` (or configure `defaultSkipAnimation: true`) to run transitions with zero visual delay in automated tests.
- **Host thread affinity**: Inject `IGameDispatcher` (or let `AddSceneTransitionCoordinator` resolve it from DI) so curtain animations and scene swaps stay on the engine main thread.

## Key APIs and contracts

| Type | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `SceneRouter` | `GFramework.Game.Scene` | Serialized scene stack navigator (`ReplaceAsync`, `PushAsync`, `PopAsync`) | Dispatches mutations onto `IGameDispatcher`; caller owns `ISceneFactory` and `ISceneRoot` |
| `ISceneTransitionCurtain` | `GFramework.Game.Abstractions.Scene` | Presentation-layer `CloseAsync` / `OpenAsync` contract | Caller owns native curtain node/overlay |
| `SceneTransitionCoordinator` | `GFramework.Game.Scene` | Serializes atomic cross-layer transitions around an optional curtain | Rejects reentrancy; await `StopAsync`/`DisposeAsync` before disposing curtain |

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "Godot scenes", "description": "Bind SceneRouter to Godot PackedScenes and a Node scene root.", "href": "/godot/scene", "badge": "Godot"},
  {"title": "UI routes and dialogs", "description": "Coordinate layered pages, modal windows, and dialogs alongside scene changes.", "href": "/game/ui", "badge": "UI"}
]' />
