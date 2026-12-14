---
title: "Godot Integration"
description: "Connect GFramework scenes, UI, input, audio, settings, coroutines, and saves to Godot 4.8 .NET (net10.0)."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotGameHost", "GodotRuntimeExtensions.AddGodotGameRuntime", "GodotUiRoot", "GodotSceneFactory", "GodotFileStorage", "GodotInputBindingStore", "GodotSettings"]
difficulty: "beginner"
---

# Godot Integration {#overview}

`GeWuYou.GFramework.Godot` adapts GFramework's engine-neutral runtime (`GeWuYou.GFramework.Core` and `GeWuYou.GFramework.Game`) to **Godot 4.8 .NET (`net10.0`)**. It bridges Godot's `SceneTree`, `Control` views, `PackedScene` assets, `InputMap`, `AudioServer`, `TranslationServer`, and `user://` / `res://` storage while keeping your domain rules pure C# and independently testable.

::: info Package & Target Framework Requirements
- **`GeWuYou.GFramework.Godot`** targets **`net10.0`** and pairs with **Godot 4.8 .NET** (`GodotSharp`).
- **`GeWuYou.GFramework.Godot.Networking`** also targets **`net10.0`** for standalone Godot ENet peer transport without mutating `SceneTree` multiplayer state.
- **`GeWuYou.GFramework.Godot.Vfx`** also targets **`net10.0`** as an opt-in package for sprite-sheet manifests, act beat choreography, hitstop/camera-trauma, budgeted VFX pools, and `gl_compatibility` shaders.
- Non-Godot core packages (`GeWuYou.GFramework.Core`, `GeWuYou.GFramework.Game`, etc.) multi-target `net8.0;net9.0;net10.0`, so your pure domain and unit test projects remain completely free of Godot dependencies.
:::

## Core Threading & Ownership Rules

Before wiring individual subsystems, keep three invariants in mind across every Godot adapter:

| Rule | Why It Matters | Recommended Pattern |
| --- | --- | --- |
| **Godot main-thread affinity** | `Node`, `Control`, `SceneTree`, `InputMap`, `AudioServer`, `DisplayServer`, and `ProjectSettings.GlobalizePath` are not thread-safe. | Capture `SynchronizationContext.Current` during `_Ready()` via `SynchronizationContextGameDispatcher` (or inherit `GodotGameHost`), and pass that single `IGameDispatcher` to UI, scenes, and settings. |
| **Stop services before freeing roots** | Active pages, scene behaviors, pause scopes, and pending saves rely on live `GodotUiRoot`, `SceneRoot`, and `IGameDispatcher`. | Always await `UiService.StopAsync()`, `SceneRouter.StopAsync()`, `GodotSettingsRuntime.StopAsync()`, or `Architecture.DestroyAsync()` before calling `QueueFree()` or `GetTree().Quit()`. |
| **Borrowed native roots** | Godot owns nodes inside `SceneTree`; framework services borrow mounted roots and manage the child views they instantiate. | Mount `GodotUiRoot` and your scene container on the host node before starting services, and leave factory-created `PackedScene` roots detached so the service can mount and reclaim them. |

```mermaid
flowchart LR
    Host["GodotGameHost (Main Thread)"] --> Dispatcher["IGameDispatcher (SynchronizationContext)"]
    Host --> UiRoot["GodotUiRoot (CanvasLayer Stack)"]
    Host --> SceneRoot["SceneMountRoot (Pausable Node)"]
    Dispatcher --> Runtime["AddGodotGameRuntime (UiService + SceneRouter)"]
    Runtime --> UiRoot
    Runtime --> SceneRoot
    Host --> Infra["Storage / Settings / InputMap / Pause / Coroutines"]
```

## Adapter Capability Map

Choose the guide matching the subsystem you are integrating:

| Area | Guide | Primary APIs |
| --- | --- | --- |
| Host lifecycle & acceptance | [Compose a Godot host](./architecture.md) | `GodotGameHost`, `GodotHostLifecycle`, `AddGodotGameRuntime`, `GodotAcceptance` |
| Native UI & readability | [Mount Godot UI](./ui.md) | `GodotUiRoot`, `RegisterGodotScene`, `IGodotUiLifecycle`, `GodotUiMotion`, `GodotUiReadabilityProbe` |
| Scene routing & splash | [Mount Godot scenes](./scene.md) | `GodotSceneRegistry`, `GodotSceneFactory`, `GodotSceneTransitionCurtain`, `GodotSplashOverlay` |
| Input & rebinding | [Adapt Godot InputMap](./input.md) | `GodotInputBindingStore`, `InputRebindOptions`, `GodotInputBindingsSettings` |
| Settings, audio & localization | [Apply Godot settings](./setting.md) · [Audio service & procedural SFX](./audio.md) | `GodotSettings`, `GodotAudioService`, `AudioCueCatalog`, `ProceduralPcmSynth`, `GodotLocalizationService` |
| VFX, choreography & shaders | [VFX, choreography & shaders](./vfx.md) | `SpriteSheetManifestParser`, `ActTimelinePlayer`, `HitstopController`, `CameraTraumaController`, `VfxBudgetPool`, `GodotVfxService`, `GodotVisualShaders` |
| Storage & diagnostics | [Godot storage paths](./storage.md) | `GodotFileStorage`, `StorageSnapshot`, `res://` vs `user://` |
| Resources & asset cache | [Load Godot resources](./resource.md) | `GodotResourceRepository<TKey, TResource>`, `GodotAssetCache` |
| Pause & signals | [Pause](./pause.md) · [Signals](./signal.md) | `GodotPauseHandler`, `SignalFluentExtensions`, `SignalBuilder` |
| Coroutines & node pools | [Coroutines](./coroutine.md) · [Node pools](./pool.md) | `Timing`, `Segment`, `CoroutineNodeExtensions`, `AbstractNodePoolSystem<TKey, TNode>` |
| Logging & extensions | [Logging](./logging.md) · [Extensions](./extensions.md) | `GodotLog`, `NodeExtensions`, `GodotPathExtensions`, `SubscriptionExtensions` |
| Runnable reference | [Godot runtime sample](./runtime-sample.md) | `Samples/GodotIntegration` interactive & headless smoke suite |

::: tip Start with a Working Scene
If this is your first Godot integration, run the [minimal Godot integration tutorial](../tutorials/godot-integration.md) first so you can verify your Godot 4.8 .NET toolchain and see `QuickStartArchitecture` in action before wiring additional adapters.
:::

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Compose a Godot Host", "description": "Wire main-thread dispatch, GodotGameHost lifecycle, AddGodotGameRuntime, and isolated acceptance tests.", "href": "/godot/architecture", "badge": "Start Here" },
  { "title": "Minimal Godot Tutorial", "description": "Build and run QuickStart.tscn with a typed page, confirmation dialog, and headless smoke test.", "href": "/tutorials/godot-integration", "badge": "Tutorial" },
  { "title": "Mount Godot UI", "description": "Register PackedScene pages and dialogs, manage view subscriptions, and add reduced-motion transitions.", "href": "/godot/ui", "badge": "UI" },
  { "title": "Run the Godot Runtime Sample", "description": "Try startup, pause, settings rebinding, save/continue, and headless smoke verification.", "href": "/godot/runtime-sample", "badge": "Sample" }
]' />
