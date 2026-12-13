---
title: "Pause the Godot Scene Tree"
description: "Apply reference-counted nested pause requests from PauseStackManager to Godot's SceneTree.Paused via GodotPauseHandler."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Core", "GeWuYou.GFramework.Game"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotPauseHandler", "PauseStackManager", "PauseGroup", "UiRouteOptions.PauseWhileVisible", "UiRouteOptions.ContinueProcessingWhenPaused"]
difficulty: "beginner"
---

# Pause the Godot Scene Tree {#overview}

Setting `GetTree().Paused = true` directly breaks down as soon as two menus overlap (for example opening **Settings** on top of **Pause**: closing Settings would accidentally unpause gameplay). `GFramework.Godot.Pause.GodotPauseHandler` connects GFramework's reference-counted `PauseStackManager` to `SceneTree.Paused` so gameplay resumes only when **every** active global pause request is released.

```mermaid
sequenceDiagram
    participant Game as "Gameplay (Pausable)"
    participant UI as "UiService (Pause + Settings)"
    participant Stack as "PauseStackManager (Global)"
    participant Handler as "GodotPauseHandler (SceneTree)"
    UI->>Stack: "Open Pause (PauseWhileVisible = true, count: 0 -> 1)"
    Stack->>Handler: "OnPauseStateChanged(Global, true) -> SceneTree.Paused = true"
    UI->>Stack: "Open Settings (PauseWhileVisible = true, count: 1 -> 2)"
    Note over Handler: "Already paused (count = 2)"
    UI->>Stack: "Close Settings (count: 2 -> 1)"
    Note over Game: "Still paused because Pause menu remains open"
    UI->>Stack: "Close Pause (count: 1 -> 0)"
    Stack->>Handler: "OnPauseStateChanged(Global, false) -> SceneTree.Paused = false"
```

## Wiring `GodotPauseHandler`

Register one `GodotPauseHandler` on your host's shared `PauseStackManager` on the Godot main thread, then pass that same `PauseStackManager` to `UiService`:

```csharp
using GFramework.Core.Pause;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.UI;
using GFramework.Godot.Pause;

var pauses = new PauseStackManager();
pauses.RegisterHandler(new GodotPauseHandler(GetTree(), logger));

var ui = new UiService(registry, uiRoot, dispatcher, pauses);
```

- `GodotPauseHandler` has `Priority => 0` and updates `SceneTree.Paused` **only for `PauseGroup.Global`**. Other `PauseGroup` values (such as gameplay-specific or audio-specific custom groups) do not freeze the entire `SceneTree`, allowing granular pause handlers to coexist.
- For UI routes that should pause gameplay while open, set both `PauseWhileVisible = true` and `ContinueProcessingWhenPaused = true` on `UiRouteOptions`. `GodotUiView` automatically switches the view's `ProcessMode` to `ProcessModeEnum.Always` when `ContinueProcessingWhenPaused` is `true`, and defaults `Inherit` views to `ProcessModeEnum.Pausable` otherwise.
- When you inherit from `GodotGameHost`, the host node itself uses `ProcessModeEnum.Always` while `SceneMountRoot` uses `ProcessModeEnum.Pausable`, so gameplay scenes automatically pause without extra configuration.
- For direct non-UI gameplay pauses (cutscenes, focus loss, tutorials), acquire a pause token or scope directly from `PauseStackManager` and release it in a `using` block or `finally`.

::: warning Shutdown Ordering
On host shutdown, always finish and stop `UiService` and `SceneRouter` **before** disposing `PauseStackManager` so closing pause-holding routes can release their pause tokens cleanly while the `SceneTree` is still valid.
:::

## Key APIs & Contracts

| Type / Member | Namespace | Threading | Behavior |
| --- | --- | --- | --- |
| `GodotPauseHandler(SceneTree, ILogger<GodotPauseHandler>?)` | `GFramework.Godot.Pause` | Godot main thread | Implements `IPauseHandler` (`Priority = 0`); maps `PauseGroup.Global` to `SceneTree.Paused`. |
| `PauseStackManager` | `GFramework.Core.Pause` | Host thread | Reference-counted nested pause stack shared with `UiService` and gameplay systems. |
| `UiRouteOptions.PauseWhileVisible` | `GFramework.Game.Abstractions.UI` | Configuration | Acquires a `PauseGroup.Global` token while the route is visible. |
| `UiRouteOptions.ContinueProcessingWhenPaused` | `GFramework.Game.Abstractions.UI` | Configuration | Instructs `GodotUiView` to set `ProcessModeEnum.Always` so the view remains interactive while paused. |

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Nested Pause Menus Tutorial", "description": "Walk through Pause -> Settings -> Return verification in Dodge the Creeps.", "href": "/tutorials/pause-system", "badge": "Tutorial" },
  { "title": "Core Pause System", "description": "Learn PauseGroup, manual pause tokens, scopes, and custom IPauseHandler priority.", "href": "/core/pause", "badge": "Core" },
  { "title": "Mount Godot UI", "description": "Configure modal shields, ProcessMode resolution, and GodotUiInputBridge.", "href": "/godot/ui", "badge": "UI" },
  { "title": "Compose a Godot Host", "description": "See how GodotGameHost separates Always host nodes from Pausable SceneMountRoot.", "href": "/godot/architecture", "badge": "Host" }
]' />
