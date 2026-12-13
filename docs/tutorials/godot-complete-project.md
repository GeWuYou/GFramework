---
title: "Build a Godot Game"
description: "Run and walk through Samples/DodgeTheCreeps with player movement, enemy spawning, typed UI routes, nested pause, settings, saves, and mods."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["SceneRouter", "UiService", "UiRoute<TArgs>", "UiDialogRoute<TArgs, TResult>", "PauseStackManager", "GodotPauseHandler", "GodotFileStorage", "SaveRepository<T>"]
difficulty: "intermediate"
---

# Build a Godot Game {#overview}

`Samples/DodgeTheCreeps` is a complete playable Godot 4.8 .NET arcade game that connects real-time player movement, enemy spawning, collision detection, and scoring to GFramework's typed UI routes, nested pause stack, settings preview/save flow, versioned saves, content packs, and code mods. Run the project first, then follow the architecture walkthrough below.

```mermaid
flowchart TD
    App["DodgeApp (Host & ISceneRoot)"] --> Services["UiService + SceneRouter + PauseStackManager + SaveRepository"]
    App --> World["DodgeWorld (Gameplay Scene)"]
    World --> Player["DodgePlayer (Movement & Animation)"]
    World --> Mobs["DodgeMob Spawner & Collision"]
    Services --> Routes["DodgeRoutes (Menu / HUD / Pause / Settings / Content / Dialogs)"]
    Services --> Storage["GodotFileStorage (user://dodge_the_creeps)"]
```

## Prepare the tools {#prepare}

Install the [repository SDK and matching Godot 4.8 .NET editor](../getting-started/installation.md#requirements). Run all commands below from the repository root.

## Build and launch {#project}

```bash
dotnet build Samples/DodgeTheCreeps/DodgeTheCreeps.csproj -c Debug
godot --headless --editor --path Samples/DodgeTheCreeps --import
godot --path Samples/DodgeTheCreeps
```

![Dodge the Creeps main menu showing New Game, Continue, Settings, Content, and Quit actions](/images/tutorials/dodge-the-creeps/menu.png)

## Assets {#assets}

See the [asset credits and licenses](https://github.com/GeWuYou/GFramework/blob/main/Samples/DodgeTheCreeps/ASSETS.md). Keep the relevant notices and credits if you reuse assets.

## Player movement {#player}

`DodgePlayer` handles Godot-native directional input, viewport clamping, and sprite animation while keeping application orchestration out of the character script.

<<< ../../Samples/DodgeTheCreeps/Gameplay/DodgePlayer.cs#tutorial-movement{csharp}

## Enemies, collisions, and scoring {#world}

`DodgeWorld` steps the active run's timers, spawns enemies from the active content catalog, increments score, and notifies `DodgeApp` when a collision ends the run so the save slot can be retired.

<<< ../../Samples/DodgeTheCreeps/Gameplay/DodgeWorld.cs#tutorial-loop{csharp}

<<< ../../Samples/DodgeTheCreeps/Gameplay/DodgeWorld.cs#tutorial-collision{csharp}

## Pages and windows {#routes}

`DodgeRoutes` declares every page, HUD window, modal overlay, and typed dialog once with explicit layers, input capture masks, and pause policies. Both Pause (`Layer = 20`) and Settings (`Layer = 30`) set `PauseWhileVisible = true` and `ContinueProcessingWhenPaused = true`.

<<< ../../Samples/DodgeTheCreeps/DodgeRoutes.cs{csharp}

## Compose the services {#services}

During `_Ready`, `DodgeApp` creates the main-thread `SynchronizationContextGameDispatcher`, mounts `GodotUiRoot`, registers `GodotPauseHandler` on the shared `PauseStackManager`, wires `SceneRouter`, `UiService`, and `GodotUiInputBridge`, and kicks off async startup (`StartAsync`).

<<< ../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-services{csharp}

## Start a run {#start-game}

Menu buttons invoke application use cases on `DodgeApp` instead of manipulating gameplay nodes directly. `StartGameAsync(bool restore)` validates content readiness, optionally prepares and restores a saved snapshot, clears menu UI, mounts `"play"` through `SceneRouter`, and opens the HUD.

<<< ../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-start-game{csharp}

## Pause and settings {#pause-settings}

Press **Escape** during play to open Pause, then open **Settings** on top. Because each modal route acquires its own pause token from the shared `PauseStackManager`, closing Settings leaves the Pause token active until you return to gameplay. Settings edits preview live without mutating persisted preferences until confirmed.

![Dodge the Creeps Settings modal displaying audio, language, and keybinding controls with save and cancel options](/images/tutorials/dodge-the-creeps/settings.png)

<<< ../../Samples/DodgeTheCreeps/DodgeApp.Settings.cs#tutorial-save-settings{csharp}

## Save and continue {#save-confirm}

Saving captures a self-contained snapshot of the player, active enemies, spawn timers, arena ID, and deterministic PRNG state, writes it atomically through `SaveRepository<DodgeProgress>`, and updates menu Continue availability. See [Implement saves](./save-system.md) for the complete snapshot and restoration flow.

<<< ../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-save-game{csharp}

## Shut down the host {#shutdown}

When quitting, `DodgeApp` cancels its lifetime token, awaits in-flight observed actions, stops `UiService` and `SceneRouter`, disposes `PauseStackManager` and `GodotFileStorage`, and only then quits the scene tree.

<<< ../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-shutdown{csharp}

## Smoke test and export {#export}

Verify gameplay, pause, settings, and cross-process save persistence headlessly from the repository root:

```bash
godot --headless --path Samples/DodgeTheCreeps -- --smoke
godot --headless --path Samples/DodgeTheCreeps -- --persistence-smoke
```

Check stdout for `DODGE_SMOKE_RESULT PASS`. Then pass the run ID printed by each flow to `--smoke-continue=<id>` or `--persistence-smoke-continue=<id>` to verify loading in a brand-new process. To export desktop builds, install the matching Godot 4.8 .NET export templates and select **Windows Desktop** or **Linux Desktop** in Godot's Export panel.

## Add DLC and mods {#content-extension}

Open the **Content** screen to inspect and toggle content packs or authorized code mods. Use [content packs](../game/content-packs.md) to add arenas, enemies, and assets, or implement a [code mod contract](../game/code-mods.md). Always preserve stable content IDs so saved runs resolve their referenced arenas and enemies reliably.

![Dodge the Creeps Content selection screen listing official and third-party content packs and mod status](/images/tutorials/dodge-the-creeps/content.png)

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Structure an Advanced Godot Project", "description": "Move pure C# rules and use cases into an engine-free Core library with unit tests.", "href": "/tutorials/godot-advanced-project", "badge": "Next Tutorial" },
  { "title": "Implement Saves", "description": "Inspect DodgeProgress, SaveRepository, and PrepareLoadAsync in detail.", "href": "/tutorials/save-system", "badge": "Saves" },
  { "title": "Implement Nested Pause Menus", "description": "Verify how Pause and Settings hold independent pause requests.", "href": "/tutorials/pause-system", "badge": "Pause" },
  { "title": "Migrate Versioned Saves", "description": "Walk through DodgeProgressMigration for v1->v2 upgrades and v3->v2 lossy downgrades.", "href": "/tutorials/data-migration", "badge": "Migration" }
]' />
