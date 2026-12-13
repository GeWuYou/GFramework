---
title: "Implement Nested Pause Menus"
description: "Configure PauseStackManager, GodotPauseHandler, and UiRouteOptions so Pause, Settings, and confirmation dialogs hold independent pause requests."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["PauseStackManager", "GodotPauseHandler", "UiRouteOptions.PauseWhileVisible", "UiRouteOptions.ContinueProcessingWhenPaused", "UiService"]
difficulty: "beginner"
---

# Implement Nested Pause Menus {#overview}

When a player pauses gameplay, opens **Settings**, triggers an **Unsaved Changes** confirmation dialog, and then closes those dialogs one by one, gameplay must remain paused until the very last pause-owning overlay closes. This tutorial walks through how `Samples/DodgeTheCreeps` guarantees nested pause safety using `PauseStackManager` and `UiRouteOptions`.

## Prerequisites & Goal

- **Prerequisites**: Godot 4.8 .NET (`net10.0`) and a host running `UiService` + `GodotUiRoot` (see [Godot pause](../godot/pause.md)).
- **Goal**: Wire one shared `PauseStackManager` with `GodotPauseHandler`, configure modal routes in `DodgeRoutes.cs`, and verify nested Pause → Settings → Close Settings → Resume behavior.

```mermaid
flowchart LR
    Play["Gameplay Running (Pause Count = 0)"] --> OpenPause["Open Pause (Count = 1, SceneTree.Paused = true)"]
    OpenPause --> OpenSettings["Open Settings (Count = 2)"]
    OpenSettings --> OpenDialog["Open Unsaved Dialog (Count = 3)"]
    OpenDialog --> CloseDialog["Close Dialog (Count = 2, Still Paused)"]
    CloseDialog --> CloseSettings["Close Settings (Count = 1, Still Paused)"]
    CloseSettings --> ClosePause["Close Pause (Count = 0, SceneTree.Paused = false)"]
```

## Step 1: Share One `PauseStackManager` with `UiService`

In your composition root on the Godot main thread:
1. Create a single `PauseStackManager` instance and register `new GodotPauseHandler(GetTree())`.
2. Pass that same `PauseStackManager` instance into `new UiService(registry, uiRoot, dispatcher, pauses)`.
3. Ensure your gameplay container uses `ProcessModeEnum.Pausable` (automatic when inheriting `GodotGameHost`) while your host root and `GodotUiInputBridge` use `ProcessModeEnum.Always`.

## Step 2: Declare Independent Pause Policies on Routes

In `DodgeRoutes.cs`, every modal overlay (`Pause`, `Settings`, `SettingsUnsaved`, `Confirm`, `Content`) uses the shared `Modal(int layer)` helper which sets both `PauseWhileVisible = true` and `ContinueProcessingWhenPaused = true`. By contrast, `Hud` omits `PauseWhileVisible` so it never pauses gameplay:

<<< ../../Samples/DodgeTheCreeps/DodgeRoutes.cs{csharp}

- `PauseWhileVisible = true` instructs `UiService` to acquire a `PauseGroup.Global` token when the route opens and release that exact token when it closes.
- `ContinueProcessingWhenPaused = true` instructs `GodotUiView` to set the view's `ProcessMode` to `ProcessModeEnum.Always` so buttons, sliders, and keyboard navigation remain interactive while `SceneTree.Paused` is `true`.

::: warning Never Dispose `PauseStackManager` Before `UiService.StopAsync()`
During shutdown, always await `UiService.StopAsync()` first so any open pause-holding routes release their tokens cleanly while `SceneTree` and `GodotPauseHandler` are still alive.
:::

## Step 3: Verify Nested Pause Behavior

1. Launch `Samples/DodgeTheCreeps` (`godot --path Samples/DodgeTheCreeps`) and start a new game.
2. Press **Escape** to open **Pause** — confirm enemies and the score timer freeze.
3. Open **Settings** on top of Pause, edit a setting, and close Settings (confirm or discard) — verify gameplay **remains paused** under the Pause menu.
4. Choose **Resume** (or press **Escape** to close Pause) — confirm gameplay resumes smoothly without missing input.

You can also verify the full automated smoke flow headlessly from the repository root:

```bash
godot --headless --path Samples/DodgeTheCreeps -- --smoke
```

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Pause the Godot Scene Tree", "description": "Review GodotPauseHandler priority, PauseGroup.Global, and manual pause scopes.", "href": "/godot/pause", "badge": "Reference" },
  { "title": "Build a Godot Game", "description": "Inspect how DodgeApp wires PauseStackManager, UiService, and Settings.", "href": "/tutorials/godot-complete-project#pause-settings", "badge": "Complete Game" },
  { "title": "Core Pause System", "description": "Learn manual pause tokens and custom IPauseHandler implementations.", "href": "/core/pause", "badge": "Core" }
]' />
