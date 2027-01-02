---
title: "Mount Godot Scenes"
description: "Connect PackedScene assets to SceneRouter, bind roots before mount, add transition curtains, and play startup splash sequences."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotSceneRegistry", "GodotSceneLoadingProgress", "GodotSceneFactory", "SceneBehaviorFactory", "GodotSceneTransitionCurtain", "GodotFadeTransitionCurtain", "GodotSplashOverlay", "GodotSplashSlide", "SplashSequenceController", "SplashPlaybackOptions"]
difficulty: "intermediate"
---

# Mount Godot Scenes {#overview}

`GodotSceneRegistry` and `GodotSceneFactory` connect Godot `PackedScene` assets to GFramework's engine-neutral `SceneRouter`. Register scenes on the Godot main thread, pass `GodotSceneFactory`, the host's `ISceneRoot` (such as `GodotGameHost`), and the main-thread `IGameDispatcher` to `SceneRouter` (or use `services.AddGodotGameRuntime(...)`), and let the router coordinate mounting, switching, and teardown.

```csharp
using GFramework.Game.Scene;
using GFramework.Godot.Scene;
using Godot;

var registry = new GodotSceneRegistry()
    .RegisterGodotScene<Control>("play", GD.Load<PackedScene>("res://scenes/play.tscn"), static root =>
    {
        root.MouseFilter = Control.MouseFilterEnum.Ignore;
    });

var factory = new GodotSceneFactory(registry);
await using var scenes = new SceneRouter(factory, sceneRoot, dispatcher);
await scenes.ReplaceAsync("play", cancellationToken: cancellationToken);
```

When a custom `ISceneFactory` only uses the typed `Create<TNode>(PackedScene, string, Action<TNode>)` helper, construct `new GodotSceneFactory()` directly without supplying an empty registry. During host shutdown, always await `SceneRouter` disposal before freeing the scene tree root. See [scene routing](../game/scene.md) for general stack and replacement operations.

## Bind Scene Roots Before Mounting {#pre-mount-binding}

When a scene needs host-injected dependencies or initial configuration before entering `SceneTree`, call the strongly typed `GodotSceneFactory.Create<TNode>` overload inside your `ISceneFactory.Create(string sceneKey)` implementation:

```csharp
// Runs on the Godot main thread. `scene` is a PackedScene owned by the host.
return factory.Create<Control>(scene, sceneKey, static root =>
{
    root.MouseFilter = Control.MouseFilterEnum.Ignore;
});
```

- The callback receives the freshly instantiated, **detached** root node. Assign dependencies or configuration here, and leave mounting to `SceneRouter`. Move any `SceneTree`-dependent initialization to `_Ready`.
- After binding succeeds, `GodotSceneFactory` validates that the root is still alive, not queued for deletion, and still unparented, then uses `ISceneBehaviorProvider.GetScene()` if the root implements it or creates a matching behavior via `SceneBehaviorFactory.Create(node, sceneKey)` (`ControlSceneBehavior`, `Node2DSceneBehavior`, `Node3DSceneBehavior`, or `GenericSceneBehavior`).
- If the root node does not match `TNode`, the thrown `InvalidOperationException` includes the `sceneKey`, `PackedScene.ResourcePath`, and actual node type. If type validation, binding, or behavior creation fails, the factory frees the newly instantiated node automatically.

The [native smoke sample](../../Samples/GodotIntegration/GettingStarted/QuickStartSmoke.cs) verifies pre-mount binding, root type mismatch diagnostics, automatic cleanup when binding throws, and key-based scene creation.

## Async Scene Loading & Registration {#async-registration}

Use `GodotSceneRegistry.RegisterGodotSceneAsync` (plain or strongly typed `<TNode>`) to load a `PackedScene` asynchronously through `GodotThreadedResourceLoader`, report monotonic progress via `IProgress<ISceneLoadingProgress>` (`GodotSceneLoadingProgress`), and commit the scene into the registry before emitting `IsCompleted = true`:

```csharp
using GFramework.Game.Abstractions.Scene;
using GFramework.Godot.Data;
using GFramework.Godot.Scene;
using Godot;

var loader = new GodotThreadedResourceLoader();
var progress = new Progress<ISceneLoadingProgress>(p =>
{
    UpdateLoadingBar(p.SceneKey, p.Progress, p.IsCompleted);
});

await registry.RegisterGodotSceneAsync<Control>(
    "arena",
    "res://scenes/arena.tscn",
    loader,
    bind: static root => root.MouseFilter = Control.MouseFilterEnum.Ignore,
    progress: progress,
    cancellationToken: cancellationToken).ConfigureAwait(true);
```

- Duplicate keys fail fast with `ArgumentException` before launching a background resource load.
- `IsCompleted = true` is emitted only after registration finishes, so listeners can route to `sceneKey` immediately upon completion.

## Scene Transition Curtain {#transition-curtain}

- For a zero-boilerplate solid-color fade curtain, use the built-in **`GodotFadeTransitionCurtain`** (`CanvasLayer` + full-rect `ColorRect`, default `OverlayLayer = 110`) with configurable `FadeColor`, `CloseDurationSeconds`, `OpenDurationSeconds`, and `UseReducedMotion`.
- For custom transition visuals, derive from `GFramework.Godot.Scene.GodotSceneTransitionCurtain` (`CanvasLayer`, implementing `ISceneTransitionCurtain`) to provide a full-screen transition curtain coordinated serially by `SceneTransitionCoordinator`:

```mermaid
sequenceDiagram
    participant Coord as "SceneTransitionCoordinator"
    participant Curtain as "GodotSceneTransitionCurtain"
    participant Router as "SceneRouter"
    Coord->>Curtain: "CloseAsync() (Block input, progress 0 -> 1)"
    Coord->>Router: "ReplaceAsync(sceneKey)"
    Coord->>Curtain: "OpenAsync() (Optional skippable TipLayer hold, progress 1 -> 0)"
    Curtain->>Curtain: "HideImmediately() (Restore input)"
```

- Implement the required `Curtain` property returning your full-screen `Control`.
- Optionally override `TipLayer`, `PrepareTransition()`, `SetProgress(float)`, `ShaderProgressParameter`, `CloseSeconds`, `OpenSeconds`, and `HoldSeconds`.
- When `ShaderProgressParameter` is non-empty and `Curtain.Material` is a `ShaderMaterial`, the default `SetProgress` writes the progress uniform automatically; otherwise it modulates `Curtain` alpha.
- While active, `_Input` consumes input events and any press skips the tip hold phase. Cancellation, exceptions, and `_ExitTree` call `HideImmediately()` automatically so input is never stuck blocked.
- Call `ShowPreview(showTip)` to render a deterministic full-curtain frame (progress `1.0`) for automated screenshot verification without running animations.

## Startup Splash Sequence Overlay {#splash-overlay}

Use `GodotSplashOverlay` to play a sequence of startup splash slides on an independent high-priority `CanvasLayer` (`DefaultLayer = 120`, `ProcessMode = ProcessModeEnum.Always`). Each `GodotSplashSlide` supplies a lazy `CreateContent` factory plus optional `OnEntered`, `OnUpdate`, and `OnExiting` callbacks, while slide timing, skip cooldowns, and reduced-motion behavior are driven by the engine-free `SplashSequenceController` state machine.

```csharp
using GFramework.Godot.Scene;
using Godot;

var splash = new GodotSplashOverlay { Name = "IntroSplashOverlay" };
AddChild(splash);

var options = new SplashPlaybackOptions
{
    BackgroundColor = new Color(0.031f, 0.039f, 0.059f, 1f),
    ReducedMotion = reducedMotion,
    SkipImmediately = isHeadlessOrSmoke,
    SkipHintText = "Press any key to skip",
};

if (!options.SkipImmediately)
{
    splash.CoverWithBackground(options.BackgroundColor);
}

var slides = new[]
{
    new GodotSplashSlide
    {
        CreateContent = CreatePrimaryCard,
        Timing = SplashSlideTiming.Default,
        OnEntered = PlayIntroStinger,
    },
};

await splash.PlayAsync(slides, options, onRevealStarting: StartMenuBgmFadeIn);
```

- **Zero-flash startup**: Call `CoverWithBackground` before mounting your initial menu so the menu never flashes for a single frame during cold boot; use `onRevealStarting` to fade in menu BGM right as the backdrop begins revealing and input unlocks.
- **Input handling**: While slides play, underlying input is consumed; `Escape` / `ui_cancel` skips all remaining slides (`SplashSkipMode.SkipAll`), while any other key, mouse, touch, or gamepad press smoothly accelerates out of the current slide (`SplashSkipMode.SkipCurrentSlide`).
- **Headless & visual verification**: Set `SplashPlaybackOptions.SkipImmediately = true` in headless or smoke runs for zero-delay bypass, and call `ShowPreviewSlide(slides, index, options, normalizedHoldProgress)` to render a deterministic hold-phase frame for screenshot inspection.

::: warning Main-Thread Only & Single Active Playback
All public members of `GodotSceneFactory`, `GodotSceneTransitionCurtain`, and `GodotSplashOverlay` must be called on the Godot main thread. Both `GodotSceneTransitionCurtain.CloseAsync` and `GodotSplashOverlay.PlayAsync` require the node to be inside `SceneTree` and reject overlapping concurrent runs with `InvalidOperationException`.
:::

## Key APIs & Contracts

| Type | Namespace | Threading | Ownership / Disposal |
| --- | --- | --- | --- |
| `GodotSceneRegistry` | `GFramework.Godot.Scene` | Godot main thread | Stores `PackedScene` mappings, typed pre-mount binders, and `RegisterGodotSceneAsync` progress-bridged loading. |
| `GodotSceneLoadingProgress` | `GFramework.Godot.Scene` | Pure managed | Immutable `ISceneLoadingProgress` snapshot emitted during `RegisterGodotSceneAsync`. |
| `GodotSceneFactory` | `GFramework.Godot.Scene` | Godot main thread | Instantiates scenes; reclaims failed instances automatically. |
| `GodotSceneTransitionCurtain` | `GFramework.Godot.Scene` | Godot main thread | `CanvasLayer` base; restores input on failure, cancel, or `_ExitTree`. |
| `GodotFadeTransitionCurtain` | `GFramework.Godot.Scene` | Godot main thread | Ready-to-use `CanvasLayer` + `ColorRect` fade curtain (`DefaultOverlayLayer = 110`). |
| `GodotSplashOverlay` | `GFramework.Godot.Scene` | Godot main thread | `CanvasLayer` (`DefaultLayer = 120`); queues slide controls for free on exit. |
| `SplashSequenceController` | `GFramework.Godot.Scene` | Pure managed (testable engine-free) | Drives slide phase progression, skip cooldowns, and preview snapshots. |

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Compose a Godot Host", "description": "Register SceneRouter, UiService, and optional transition curtains together via AddGodotGameRuntime.", "href": "/godot/architecture", "badge": "Host" },
  { "title": "Mount Godot UI", "description": "Pair gameplay scenes with typed HUD, pause, and settings overlays.", "href": "/godot/ui", "badge": "UI" },
  { "title": "Core Scene Routing", "description": "Learn ReplaceAsync, PushAsync, PopAsync, and transition coordinator contracts.", "href": "/game/scene", "badge": "Game" },
  { "title": "Build a Godot Game", "description": "See SceneRouter and gameplay worlds working together in Dodge the Creeps.", "href": "/tutorials/godot-complete-project", "badge": "Tutorial" }
]' />
