---
title: "Godot VFX, Choreography & Shaders"
description: "Use opt-in GeWuYou.GFramework.Godot.Vfx for sprite-sheet manifests, act beat choreography, hitstop, quadratic camera trauma, budgeted VFX pools, and gl_compatibility shaders."
packages: ["GeWuYou.GFramework.Godot.Vfx", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Gameplay.Common"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["SpriteSheetManifestParser", "SpriteFramesBuilder", "ActTimelinePlayer", "HitstopController", "CameraTraumaController", "VfxBudgetPool", "GodotVfxService", "GodotVisualShaders"]
difficulty: "intermediate"
---

# Godot VFX, Choreography & Shaders {#overview}

`GeWuYou.GFramework.Godot.Vfx` is an opt-in package targeting **Godot 4.8 .NET (`net10.0`)**. It keeps deterministic VFX scheduling, sprite-sheet parsing, hitstop, and camera trauma pure C# so they can be verified in headless unit tests, while providing thin Godot node and `gl_compatibility` shader adapters:

- **Sprite-sheet manifests (`GFramework.Godot.Vfx.Sprites`)**: Parse schema v1 JSON sprite-sheet manifests via `SpriteSheetManifestParser.Parse` and build zero-copy `SpriteFrames` via `SpriteFramesBuilder.Build`.
- **Choreography & game feel (`GFramework.Godot.Vfx.Choreography`)**: Synchronize VFX, audio, hitstop, and camera trauma beats using `ActTimelinePlayer`, `HitstopController` (without mutating global `Engine.TimeScale`), and `CameraTraumaController` (`shake = trauma^2`).
- **Budgeted VFX pooling (`GFramework.Godot.Vfx.Pooling`)**: Bound global and per-effect concurrency with density-scaled cooldowns and priority preemption via `VfxBudgetPool` and `GodotVfxService`.
- **Embedded `gl_compatibility` shaders (`GFramework.Godot.Vfx.Shaders`)**: Create GPU entity tint/rim/hit-flash, dual-layer `blend_add` glow, and RGB palette-mask materials via `GodotVisualShaders`.

## Installation

```bash
dotnet add package GeWuYou.GFramework.Godot.Vfx
```

## Act Choreography, Hitstop & Camera Trauma

```csharp
using GFramework.Godot.Vfx.Choreography;

var act = new ActChoreography
{
    ActId = "heavy_strike",
    DurationSeconds = 0.35d,
    Beats =
    [
        new ActHitBeat(0.0d, VfxCueId: "windup_glow"),
        new ActHitBeat(0.14d, VfxCueId: "impact_burst", AudioCueId: "HeavyHit", HitstopSeconds: 0.045d, Trauma: 0.55f),
    ],
};

var timeline = new ActTimelinePlayer();
var hitstop = new HitstopController();
var trauma = new CameraTraumaController();

timeline.Start(act);
var step = hitstop.Step(delta);
timeline.Advance(step.ScaledDeltaSeconds, beat =>
{
    hitstop.Request(beat.HitstopSeconds, reducedMotion: reducedMotion);
    trauma.AddTrauma(beat.Trauma, reducedMotion: reducedMotion);
});
var shake = trauma.Step(delta);
```

## Budgeted VFX Pool & `gl_compatibility` Shaders

```csharp
using GFramework.Godot.Vfx.Pooling;
using GFramework.Godot.Vfx.Shaders;

vfxService.RegisterEffect(
    new VfxEffectPolicy
    {
        EffectId = "impact_burst",
        MaxConcurrent = 6,
        MinIntervalMsec = 30UL,
        Priority = 2,
        DefaultDurationSeconds = 0.35f,
    },
    () => new ImpactBurstVfxInstance());

vfxService.TrySpawn(new VfxSpawnRequest("impact_burst", worldPos.X, worldPos.Y, Scale: 1.1f));

var entityMaterial = GodotVisualShaders.CreateEntityTintRimFlashMaterial();
var glowMaterial = GodotVisualShaders.CreateDualLayerGlowMaterial();
```

## Related Topics

- [Godot Audio Service & Procedural SFX](./audio.md): Pair `ActHitBeat.AudioCueId` with `GodotAudioService` and `FeedbackDensityGovernor`.
- [Reuse Godot Nodes](./pool.md): General node pooling patterns in Godot 4.8.
