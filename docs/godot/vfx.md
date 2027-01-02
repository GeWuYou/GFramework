---
title: "Godot VFX, Choreography & Shaders"
description: "Use opt-in GeWuYou.GFramework.Godot.Vfx for sprite-sheet manifests, act beat choreography, target-dummy sandboxes, hitstop, quadratic camera trauma, budgeted VFX pools, zero-SDK layered mesh portraits, gl_compatibility shaders, and workbench A/B snapshots."
packages: ["GeWuYou.GFramework.Godot.Vfx", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Gameplay.Common"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["SpriteSheetManifestParser", "SpriteFramesBuilder", "PixelRegionAnimator", "ActChoreography", "ActTimelinePlayer", "ActTargetDummyState", "HitstopController", "CameraTraumaController", "DirectionalKickSpring", "CombatFeelCoordinator", "VfxBudgetPool", "GodotVfxService", "GodotSprite2DPool", "GodotSprite2DPoolOptions", "VfxCoordinateSpace", "GodotBurstVfxInstance", "GodotMultiMesh2DBuffer", "GodotPingPongBlurBuffer", "GodotVisualAssetRegistry", "ProceduralVfxTextureFactory", "FloatingNumberAggregator", "GodotWorldTextOverlay", "FloatingTextStyleOverride", "GodotVisualShaders", "PortraitRigParser", "LayeredMeshDeformer", "GodotLayeredPortrait2D", "VisualWorkbenchSnapshots"]
difficulty: "intermediate"
---

# Godot VFX, Choreography & Shaders {#overview}

`GeWuYou.GFramework.Godot.Vfx` is an opt-in package targeting **Godot 4.8 .NET (`net10.0`)**. It keeps deterministic VFX scheduling, sprite-sheet and portrait rig parsing, mesh deformation auditing, hitstop, camera trauma, and workbench snapshots in pure C# so they can be verified in headless unit tests, while providing thin Godot node and `gl_compatibility` shader adapters:

- **Sprite-sheet manifests, region animation & batched instances (`GFramework.Godot.Vfx.Sprites`, `GFramework.Godot.Vfx.Rendering`)**: Parse schema v1 JSON sprite-sheet manifests via `SpriteSheetManifestParser.Parse` and build zero-copy `SpriteFrames` via `SpriteFramesBuilder.Build`; drive loop/ping-pong/one-shot atlas frames with dirty tracking via `PixelRegionAnimator`; batch high-count 2D quads with automatic power-of-two growth via `GodotMultiMesh2DBuffer`.
- **Choreography, unified game feel & floating numbers (`GFramework.Godot.Vfx.Choreography`, `GFramework.Godot.Vfx.Text`)**: Configure `ActChoreography.WindupSeconds` and `ActChoreography.RecoverySeconds` and inspect `GetTimingSummary()` (`ActTimingSummary`); synchronize VFX, audio, hitstop, and camera trauma beats with `ActTimelinePlayer`, `HitstopController` (without mutating global `Engine.TimeScale`), `CameraTraumaController` (`shake = trauma^2`), and damped `DirectionalKickSpring`; drive sandbox impact feedback with `ActTargetDummyState`; coordinate hitstop, screen-shake scaling, reduced motion, and density throttling in one step via `CombatFeelCoordinator` (`CombatFeelFrameResult`); aggregate and draw world-space combat numbers via `FloatingNumberAggregator` (`FloatingTextEntry`, `FloatingTextSnapshot`, zero-allocation `ForEachActive` / `CopyActiveTo`, and `FloatingTextStyleOverride`), `GodotWorldTextOverlay`, and `GodotWorldTextControlLayer`.
- **Budgeted VFX pooling & procedural textures (`GFramework.Godot.Vfx.Pooling`, `GFramework.Godot.Vfx.Rendering`)**: Bound global and per-effect concurrency with density-scaled cooldowns and priority preemption via `VfxBudgetPool`, `GodotVfxService`, and `GodotSprite2DPool` (`GodotSprite2DPoolOptions`, `VfxCoordinateSpace`), generate runtime textures via `ProceduralVfxTextureFactory`, and reuse `GodotBurstVfxInstance` for particle one-shots.
- **Embedded `gl_compatibility` shaders (`GFramework.Godot.Vfx.Shaders`)**: Create GPU entity tint/rim/hit-flash, dual-layer `blend_add` glow, RGB palette-mask, stepped 2D normal-map metallic (with `clay_mode` gray-clay volume debugging), 1D palette-ramp + additive glow dual-buffer FX, and adaptive portrait glint materials via `GodotVisualShaders` (using typed `GodotVisualShaders.UniformNames` / `Uniforms` constants).
- **Zero-SDK layered mesh portraits (`GFramework.Godot.Vfx.Portraits`)**: Parse schema v1 layered rigs via `PortraitRigParser.Parse`, deform and audit meshes in pure C# via `LayeredMeshDeformer`, and render them in Godot via `GodotLayeredPortrait2D` (`Control`).
- **Visual workbench snapshots (`GFramework.Godot.Vfx.Preview`)**: Manage default values, live edits, A/B comparison slots, resets, and diff-line exports with `VisualWorkbenchSnapshots`.

## Installation

```bash
dotnet add package GeWuYou.GFramework.Godot.Vfx
```

## Act Choreography, Hitstop, Camera Trauma & Target Dummy

`ActChoreography` supports explicit `WindupSeconds` and `RecoverySeconds` windows alongside `GetTimingSummary()` (`ActTimingSummary`). For interactive hit-feel sandboxes, pair beat callbacks with `ActTargetDummyState` (`ApplyHit`, `Step`, `Reset`) and bind `SwayRadians`, `KnockbackOffset`, and `FlashAmount` to the preview dummy node:

```csharp
using GFramework.Godot.Vfx.Choreography;

var act = new ActChoreography
{
    ActId = "heavy_strike",
    DurationSeconds = 0.35d,
    WindupSeconds = 0.14d,
    RecoverySeconds = 0.12d,
    Beats =
    [
        new ActHitBeat(0.0d, VfxCueId: "windup_glow"),
        new ActHitBeat(0.14d, VfxCueId: "impact_burst", AudioCueId: "HeavyHit", HitstopSeconds: 0.045d, Trauma: 0.55f),
    ],
};

ActTimingSummary summary = act.GetTimingSummary();

var timeline = new ActTimelinePlayer();
var hitstop = new HitstopController();
var trauma = new CameraTraumaController();
var dummy = new ActTargetDummyState();

timeline.Start(act);
var step = hitstop.Step(delta);
timeline.Advance(step.ScaledDeltaSeconds, beat =>
{
    hitstop.Request(beat.HitstopSeconds, reducedMotion: reducedMotion);
    trauma.AddTrauma(beat.Trauma, reducedMotion: reducedMotion);
    if (beat.Trauma > 0f)
    {
        dummy.ApplyHit(beat.Trauma, reducedMotion: reducedMotion);
    }
});

var shake = trauma.Step(delta);
dummy.Step(step.ScaledDeltaSeconds);
// Drive dummy visuals from dummy.SwayRadians, dummy.KnockbackOffset, and dummy.FlashAmount; call dummy.Reset() to clear.
```

## Budgeted VFX Pool & `gl_compatibility` Shaders

All materials created by `GodotVisualShaders` target the `gl_compatibility` renderer:

- `CreateEntityTintRimFlashMaterial()`: GPU faction/biome tinting, rim lighting, and hit-flash.
- `CreateDualLayerGlowMaterial()`: Dual-layer `blend_add` additive glow.
- `CreatePaletteMaskMaterial()`: RGB 3-channel mask palette swap.
- `CreateSteppedNormalMetallicMaterial()`: Stepped 2D normal-map diffuse, metallic specular, and a `clay_mode` gray-clay volume debug switch.
- `CreateDualBufferPaletteFxMaterial()`: 1D palette-ramp remapping plus an additive glow channel for pixel or procedural VFX.
- `CreatePortraitGlintMaterial()`: Warm/cool adaptive sweeping specular glint for layered portraits.
- `CreateAtlas2DInstancedMaterial()`: 2D `(col, row)` atlas instancing via `INSTANCE_CUSTOM` with per-instance horizontal flip, hit flash, UV Y-flip toggle, and desaturation.
- `CreateScreenSpaceAcrylicBlurMaterial()`: Single-pass `hint_screen_texture` Kawase frosted backdrop blur with optional rounded-rect SDF mask and inner border highlight.
- `CreatePixelGridDissolveMaterial()`: Texel-grid-aligned hard-edge dissolve locked to `1.0 / TEXTURE_PIXEL_SIZE` with configurable `pixel_block_size`, directional bias, and atlas `region_uv_rect` support.

Pair these with **`GodotPingPongBlurBuffer`** (dual-`SubViewport` Kawase ping-pong pipeline with pure-managed sizing/pass schedule and leak-free `Dispose()`) and **`GodotVisualAssetRegistry<TAsset>`** (thread-safe visual asset cache with path aliases, missing-asset fallback factory, bounded LRU eviction, and ownership-safe disposal).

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
var normalMetallicMaterial = GodotVisualShaders.CreateSteppedNormalMetallicMaterial();
var dualBufferFxMaterial = GodotVisualShaders.CreateDualBufferPaletteFxMaterial();
var portraitGlintMaterial = GodotVisualShaders.CreatePortraitGlintMaterial();
```

## Zero-SDK Layered Mesh Portraits

`GFramework.Godot.Vfx.Portraits` provides layered mesh portrait animation without external Live2D/Spine SDK dependencies:

- **`PortraitRigParser.Parse(string json)`**: Parses a schema v1 portrait rig JSON into `PortraitRigSpec`, supporting `PortraitDeformMode` (`Rigid`, `Linear`, `StrandFlow`, `SplineFlow`) and `PortraitLayerKind` (`Background`, `Part`, `Blink`, `Glow`).
- **`LayeredMeshDeformer`**: Pure-managed mesh subdivision, vertex evaluation, and blink/pulse evaluation, plus `AuditMeshIntegrity(layer, phases, cols, rows)` (zero flipped triangles and edge-stretch guard) and `EvaluatePointDisplacementPx(...)` for headless regression checks.
- **`GodotLayeredPortrait2D`**: Godot `Control` adapter with `Configure(PortraitRigSpec spec, IReadOnlyDictionary<string, Texture2D> textures)`, `ReducedMotion`, `ShowStaticMaster`, `Paused`, `Phase`, and `Advance(double deltaSeconds)`.

```csharp
using System.Collections.Generic;
using GFramework.Godot.Vfx.Portraits;
using Godot;

PortraitRigSpec rigSpec = PortraitRigParser.Parse(rigJson);

var portrait = new GodotLayeredPortrait2D
{
    ReducedMotion = reducedMotion,
    ShowStaticMaster = false,
    Paused = false,
};
portrait.Configure(rigSpec, textures);

// When added to the scene tree, GodotLayeredPortrait2D._Process advances playback automatically.
// For deterministic or manual stepping, disable automatic _Process first:
portrait.SetProcess(false);
portrait.Advance(delta);
var currentPhase = portrait.Phase;
```

## Floating Number Density & Combat-Feel Controls {#floating-text-and-feel}

- **`FloatingNumberAggregator` & `GodotWorldTextOverlay`**: Configure `MaxPerTarget`, `MaxPerSpatialCluster` (with `SpatialClusterRadiusPx`), and deterministic golden-angle `RadialSeparationPx` to prevent overlapping stacks even across merged hits; render hot paths with zero steady-state allocations via value-type `FloatingTextSnapshot`, `ForEachActive` (guarded against reentrant mutation), and `CopyActiveTo(Span<FloatingTextSnapshot>)`; enable `UseScreenSpaceProjection = true` on `GodotWorldTextOverlay` for crisp pixel-snapped screen-space rendering under camera zoom and `DrawOutline = true` for 4-way cardinal outlines.
- **`CombatFeelCoordinator`**: Toggle `HitstopEnabled = false` to suppress hitstop independently of camera shake, pass `maxTraumaCap` to `TriggerImpact(...)` so minor chip hits never exceed their ceiling or reduce a stronger active shake, inject zero-frame directional pushes via `RequestImmediateKick(...)`, and customize high-density falloff via `DensityAttenuationCurve`.

## Visual Workbench Snapshots

`GFramework.Godot.Vfx.Preview.VisualWorkbenchSnapshots` provides pure-managed parameter defaults, A/B comparison slots, reset handling, and diff-line export for preview workbenches:

```csharp
using GFramework.Godot.Vfx.Preview;

var snapshots = new VisualWorkbenchSnapshots();
snapshots.RegisterDefault("rim_strength", 0.35f);
snapshots.RegisterDefault("flash_amount", 0.0f);

snapshots.SaveSlotA();

snapshots.SetValue("rim_strength", 0.72f);
snapshots.SaveSlotB();

snapshots.ToggleAB();
var diffLines = snapshots.ExportDiffLines();
snapshots.ResetToDefaults();
```

## Related Topics

- [Godot Audio Service & Procedural SFX](./audio.md): Pair `ActHitBeat.AudioCueId` with `GodotAudioService` and `FeedbackDensityGovernor`.
- [Reuse Godot Nodes](./pool.md): General node pooling patterns in Godot 4.8.
