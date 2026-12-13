---
title: "Mount Godot scenes"
description: "Connect PackedScene assets to the scene router."
---

# Mount Godot scenes {#overview}

Register `PackedScene` assets in a `GodotSceneRegistry` on the Godot main thread. Instantiate scenes with `GodotSceneFactory` and provide the factory, the host's `ISceneRoot`, and the dispatcher to `SceneRouter`. The root adds and removes native nodes.

```csharp
var registry = new GodotSceneRegistry()
    .RegisterGodotScene<Control>("play", GD.Load<PackedScene>("res://scenes/play.tscn"), static root =>
    {
        root.MouseFilter = Control.MouseFilterEnum.Ignore;
    });
var factory = new GodotSceneFactory(registry);
await using var scenes = new SceneRouter(factory, sceneRoot, dispatcher);
await scenes.ReplaceAsync("play", cancellationToken: cancellationToken);
```

When a custom `ISceneFactory` only uses `Create<TNode>(PackedScene, string, Action<TNode>)`, construct `new GodotSceneFactory()` directly without supplying an empty registry. The host supplies `sceneRoot` and `dispatcher`. On shutdown, await the router before releasing the scene tree root. See [scene routing](../game/scene.md) for navigation operations.

## Startup Splash Sequence Overlay

Use `GodotSplashOverlay` to play a sequence of startup slides on a high-priority `CanvasLayer` (`DefaultLayer = 120`). Each `GodotSplashSlide` supplies a content factory plus optional entry and per-frame progress callbacks, while timing, skip cooldowns, and reduced-motion adjustments are driven by the managed `SplashSequenceController`.

```csharp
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

- Call `CoverWithBackground` before mounting the initial menu to avoid a single-frame flash, and use `onRevealStarting` to begin menu music right as the backdrop fades out.
- Input is captured while slides play: `Escape` / `ui_cancel` skips all remaining slides, while other key, pointer, touch, or gamepad inputs smoothly accelerate out of the current slide.
- Set `SplashPlaybackOptions.SkipImmediately = true` in headless or smoke runs for zero-delay bypass, and call `ShowPreviewSlide` to render deterministic hold-phase preview frames for screenshot verification.
