---
title: "Godot Integration"
description: "Connect scenes, UI, input, audio, resources, rendering, camera, and saves to Godot 4.8 .NET (net10.0) using GeWuYou.GFramework.Godot.All and the GodotGameStrict analyzer preset."
packages: ["GeWuYou.GFramework.Godot.All", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Godot.Acceptance", "GeWuYou.GFramework.Godot.Vfx", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotGameHost", "GodotRuntimeExtensions.AddGodotGameRuntime", "GodotRuntimeOptions", "GodotUiRoot", "GodotSceneFactory", "GodotThreadedResourceLoader", "GodotUiInputBridge", "GodotAudioService", "GodotTopDownCamera2D"]
difficulty: "beginner"
---

# Godot Integration {#overview}

Getting a prototype running in Godot 4.8 `.NET` is fast—but once a project grows beyond a few scenes, the same glue bugs start burning your schedule: leaked event subscriptions after scene switches, pause menus that freeze their own animations or ignore Back, UI focus vanishing when a player picks up a controller, first-combat shader compilation hitches, and HUDs clipped by notches or stretched across aspect ratios.

The `GeWuYou.GFramework.Godot` package family bridges GFramework's engine-free C# runtime (`Core` and `Game`) onto native Godot nodes. Your rules, saves, state machines, and combat math stay pure C# and unit-test in milliseconds, while thin Godot adapters keep `SceneTree`, `Control`, `PackedScene`, `InputMap`, `AudioServer`, `RenderingServer`, and `user://` / `res://` storage disciplined.

## One-line install & compiler guardrails {#quick-install}

If you are building a full **Godot 4.8 `.NET` (`net10.0`)** game project, the fastest starting point is the all-in-one meta-package **`GeWuYou.GFramework.Godot.All`** paired with the **`GodotGameStrict`** (or `GodotStrict`) Roslyn analyzer preset from day one:

```bash
dotnet add package GeWuYou.GFramework.Godot.All
```

```xml
<Project Sdk="Godot.NET.Sdk/4.8.0">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <!-- Enable GodotGameStrict to enforce reflection, determinism, lifecycle, and Godot guardrails at compile time -->
    <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="GeWuYou.GFramework.Godot.All" Version="5.0.0" />
  </ItemGroup>
</Project>
```

::: info What the meta-package includes—and when to use granular packages
- **`GeWuYou.GFramework.Godot.All`** ships no runtime DLL of its own; it aggregates `Godot`, `Godot.Acceptance`, `Godot.Vfx`, `Godot.Networking`, `Game.SourceGenerators`, `Godot.SourceGenerators`, and `GFramework.Analyzers` in one reference. Add `GeWuYou.GFramework.Godot.Yaml` separately when your project loads YAML config tables.
- **Do not install `Godot.All` in pure domain or unit-test projects**: keep those on `GeWuYou.GFramework.Core`, `GeWuYou.GFramework.Game`, or `.Abstractions` (`net10.0`) so business tests run without Godot.
- If you only need core host, scene, UI, and audio adapters without acceptance tooling, VFX, or networking, install `GeWuYou.GFramework.Godot` and `GeWuYou.GFramework.Analyzers` individually.
:::

## Choose your path {#path-chooser}

You do not need to read every manual up front. Jump straight to the problem in front of you:

| What you need to solve right now | Recommended starting point | What you get |
| --- | --- | --- |
| Run GFramework inside Godot 4.8 for the first time | [Minimal Godot Integration Tutorial](../tutorials/godot-integration.md) · [Build a Complete Godot Game](../tutorials/godot-complete-project.md) | Runnable project skeleton, startup/shutdown order, and headless self-check |
| Wire main-thread dispatch, composition root, and lifecycle | [Compose a Godot Host](./architecture.md) | `GodotGameHost`, `AddGodotGameRuntime`, and graceful shutdown order |
| Build page stacks, modals, gamepad focus recovery, safe areas, and live localization | [Mount Godot UI](./ui.md) · [UI Input & Components](./ui-components.md) | `GodotUiRoot`, `GodotUiInputBridge`, `GodotSafeAreaContainer`, `GodotLocalizedControlBinder` |
| Eliminate loading freezes, stream additive scenes, and stop shader hitches | [Load Godot Resources](./resource.md) · [Godot Rendering & Viewports](./rendering.md) | `GodotThreadedResourceLoader`, `GodotShaderPrewarmer`, `SubViewportBakeGate` |
| Add multi-variant SFX, UI focus/hover audio, and procedural SFX | [Godot Audio Service & Procedural SFX](./audio.md) | `GodotAudioService`, `GodotUiAudioBinder`, `ProceduralAudio` |
| Build a top-down strategy camera with cursor-anchored zoom and trauma shake | [Godot Camera & Screen Shake](./camera.md) · [Godot VFX, Choreography & Shaders](./vfx.md) | `GodotTopDownCamera2D`, `CameraTraumaController`, `CombatFeelCoordinator` |

## Three Godot invariants to never break {#invariants}

Before integrating any subsystem, keep these three native invariants in mind—almost every flaky crash or shutdown error comes from breaking one of them:

| Invariant | Why it matters | Recommended pattern |
| --- | --- | --- |
| **Godot main-thread affinity** | `Node`, `Control`, `SceneTree`, `InputMap`, `AudioServer`, and `DisplayServer` are not thread-safe. | Capture the main-thread `SynchronizationContext` in `_Ready()` (or derive from `GodotGameHost`), pass that single `IGameDispatcher` to UI, scene, and settings services, and never write `.ConfigureAwait(false)` in node async code. |
| **Stop services before freeing roots** | Open views, scene behaviors, pause scopes, and in-flight saves depend on live host roots and the main-thread dispatcher. | Always `await` `UiService.StopAsync()`, `SceneRouter.StopAsync()`, `SettingsSystem.StopAsync()` / `SettingsModel.StopAsync()`, or `Architecture.DestroyAsync()` before `QueueFree()` or `GetTree().Quit()`. |
| **Borrowed roots, transferred leaves** | Host containers in the scene tree belong to Godot; routed view/scene instances belong to GFramework services. | Add `GodotUiRoot` and your scene mount root to the tree before starting services; return unparented `Control`/`Node` instances from factories so services own mounting and `QueueFree()`. |

```mermaid
flowchart LR
    Host["GodotGameHost (Main Thread)"] --> Dispatcher["IGameDispatcher (SynchronizationContext)"]
    Host --> UiRoot["GodotUiRoot (CanvasLayer Stack)"]
    Host --> SceneRoot["SceneMountRoot (Pausable Container)"]
    Dispatcher --> Runtime["AddGodotGameRuntime (UiService + SceneRouter)"]
    Runtime --> UiRoot
    Runtime --> SceneRoot
    Host --> Infra["Audio / Resources / Rendering / Camera / Settings / Storage / Coroutines"]
```

## Full manual directory {#manual-map}

### Host, scenes, and interaction {#map-host-ui}

| Area | Manual | Key APIs |
| --- | --- | --- |
| Host composition & isolated acceptance | [Compose a Godot Host](./architecture.md) | `GodotGameHost`, `GodotHostLifecycle`, `AddGodotGameRuntime`, `GodotAcceptance` |
| Scene routing, curtains & splash | [Mount Godot Scenes & Splash](./scene.md) | `GodotSceneRegistry`, `GodotSceneFactory`, `GodotSceneTransitionCurtain`, `GodotSplashOverlay` |
| UI routing & view lifecycle | [Mount Godot UI](./ui.md) | `GodotUiRoot`, `GodotUiView`, `RegisterGodotScene`, `IGodotUiLifecycle`, `IGodotUiInitialFocus` |
| UI input bridge & components | [UI Input & Components](./ui-components.md) | `GodotUiInputBridge`, `GodotSafeAreaContainer`, `GodotLocalizedControlBinder`, `GodotConfirmDialog`, `GodotToastStack`, `GodotAnchoredPopover`, `GodotUiMotion` |
| InputMap & key rebinding | [Adapt Godot InputMap](./input.md) | `GodotInputBindingStore`, `InputRebindOptions`, `GodotInputBindingsSettings` |
| Scene-tree pause & signals | [Pause](./pause.md) · [Signals](./signal.md) | `GodotPauseHandler`, `SignalFluentExtensions`, `SignalBuilder` |

### Audio, rendering, resources, and runtime facilities {#map-runtime}

| Area | Manual | Key APIs |
| --- | --- | --- |
| Audio service, UI audio & procedural SFX | [Godot Audio Service & Procedural SFX](./audio.md) | `GodotAudioService`, `GodotAudioServiceOptions`, `GodotUiAudioBinder`, `ProceduralAudio`, `GodotAudioSettings` |
| Resource catalogs, asset cache & threaded loading | [Load Godot Resources](./resource.md) | `GodotResourceRepository`, `GodotAssetCache`, `GodotThreadedResourceLoader`, `GodotThreadedLoadProgress` |
| Shader prewarming, MSAA & subviewports | [Godot Rendering & Viewports](./rendering.md) | `GodotShaderPrewarmer`, `GodotMsaaProbe`, `GodotSubViewportResolution`, `SubViewportBakeGate`, `ThrottledSubViewportController`, `GodotMultiMesh2DBuffer` |
| Top-down camera & trauma shake | [Godot Camera & Screen Shake](./camera.md) | `GodotTopDownCamera2D`, `GodotTopDownCameraOptions`, `CameraTraumaController`, `CombatFeelCoordinator` |
| Visual effects, choreography & shaders | [Godot VFX, Choreography & Shaders](./vfx.md) | `SpriteSheetManifestParser`, `ActTimelinePlayer`, `HitstopController`, `VfxBudgetPool`, `GodotVisualShaders` |
| Settings, storage paths & diagnostics | [Apply Godot Settings](./setting.md) · [Godot Storage Paths](./storage.md) | `GodotSettings`, `GodotAccessibilitySettings`, `GodotLocalizationService`, `GodotFileStorage` |
| Coroutines, node pools, logging & extensions | [Coroutines](./coroutine.md) · [Node Pools](./pool.md) · [Logging](./logging.md) · [Extensions](./extensions.md) | `Timing`, `AbstractNodePoolSystem`, `GodotLog`, `NodeExtensions` |
| Runnable reference sample | [Run the Godot Runtime Sample](./runtime-sample.md) | Interactive and headless self-check suite in `Samples/GodotIntegration` |

## Where to go next {#next-steps}

<NextStepCards :columns="2" :items='[
  { "title": "Compose a Godot Host", "description": "Learn main-thread dispatch, GodotGameHost lifecycle, and clean shutdown ordering.", "href": "/godot/architecture", "badge": "Start Here" },
  { "title": "Mount Godot UI", "description": "Register typed Control PackedScene pages, dialogs, and view-lifetime subscriptions.", "href": "/godot/ui", "badge": "UI Architecture" },
  { "title": "UI Input & Components", "description": "Wire focus recovery, controller-family glyphs, safe-area containers, live localization, and built-in widgets.", "href": "/godot/ui-components", "badge": "UI & Input" },
  { "title": "Load Godot Resources", "description": "Choose between keyed catalogs, hot-path asset caching, and threaded async loading.", "href": "/godot/resource", "badge": "Resources" }
]' />
