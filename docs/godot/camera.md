---
title: "Godot Camera & Screen Shake"
description: "Build a polished 2D top-down camera with cursor-anchored zoom, world bounds, smooth framing, and rebindable panning via GodotTopDownCamera2D, paired with CameraTraumaController, CombatFeelCoordinator, and accessibility settings."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Godot.Vfx", "GeWuYou.GFramework.Game.Abstractions"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotTopDownCamera2D", "GodotTopDownCameraOptions", "CameraTraumaController", "CameraTraumaOptions", "CameraShakeSample", "CombatFeelCoordinator", "GodotAccessibilitySettings", "AccessibilitySettings"]
difficulty: "intermediate"
---

# Godot Camera & Screen Shake {#overview}

Writing a basic `Camera2D` script takes ten lines, but making a 2D camera feel *invisible* to the player means squashing a familiar list of rough edges:

- Releasing a middle- or right-mouse drag while the cursor hovers over a HUD panel swallows the release event and leaves the camera stuck dragging;
- Scrolling a mouse wheel over an inventory list zooms the battlefield behind it;
- Zooming always pulls toward screen center instead of the unit under your cursor;
- Adding random offsets directly to `Position` breaks world-bounds clamping and causes motion sickness when players cannot dial shake down.

GFramework separates these concerns into two clean building blocks: **`GodotTopDownCamera2D`** (`GFramework.Godot.Camera`) handles top-down framing, cursor-anchored zoom, edge scrolling, and bounds clamping, while **`CameraTraumaController`** and **`CombatFeelCoordinator`** (`GFramework.Godot.Vfx.Choreography`) drive deterministic squared-trauma shake that respects `ScreenShakeScale` and `ReducedMotion` out of the box.

## When to use—and when not to {#when-to-use}

- **Use them when**: you are building top-down 2D strategy, city-builder, tactics, or ARPG/roguelite maps (`GodotTopDownCamera2D`), or any 2D game that wants layered, accessible, unit-testable camera shake (`CameraTraumaController` / `CombatFeelCoordinator`).
- **Skip `GodotTopDownCamera2D` when**:
  - You are making a side-scrolling platformer camera with lookahead and platform snapping—use Godot's native `Camera2D` limits/drag or a custom follow script, and still reuse `CameraTraumaController` on `Camera2D.Offset` and `Rotation`.
  - You need a 3D orbit/follow camera (`Camera3D`)—again, you can still reuse the pure C# `CameraTraumaController`.

## Top-down 2D strategy camera (`GodotTopDownCamera2D`) {#top-down-camera}

`GodotTopDownCamera2D` inherits `Camera2D` and bundles mouse-wheel zoom, middle/right-button drag (distinguishing short right-clicks from drags past `RightDragThresholdPx`), arrow or rebindable action panning, focus-aware edge scrolling, map-extent adaptive minimum zoom, world bounds clamping, and smooth cinematic pans.

```csharp
using GFramework.Godot.Camera;
using Godot;

public partial class BattleMapHost : Node2D
{
    private GodotTopDownCamera2D _camera = null!;

    public override void _Ready()
    {
        _camera = new GodotTopDownCamera2D
        {
            IgnoreRotation = false, // Set false if you want rotational shake tilt
            Options = new GodotTopDownCameraOptions
            {
                DefaultMinZoom = 0.50f,
                AbsoluteMinZoom = 0.25f,
                MaxZoom = 2.0f,
                DefaultFrameZoom = 1.25f,
                BoundsPaddingPx = 140f,
                ZoomTowardCursor = true,
                IgnoreWheelOverGui = true,
                PanUpAction = "cam_up",
                PanDownAction = "cam_down",
                PanLeftAction = "cam_left",
                PanRightAction = "cam_right",
            },
        };
        AddChild(_camera);

        // Initialize map bounds and starting focal point
        var mapBounds = new Rect2(0f, 0f, 3200f, 2400f);
        _camera.FrameMap(mapBounds, focusWorld: new Vector2(1600f, 1200f), initialZoom: 1.1f);
    }

    public void FocusObjective(Vector2 objectiveWorldPos)
    {
        // Smooth pan + zoom; manual player dragging or panning cancels the tween automatically
        _camera.SmoothMoveAndZoom(objectiveWorldPos, targetZoom: 1.45f, durationSeconds: 0.45f);
    }
}
```

### Common camera controls at a glance {#camera-capabilities}

| Need | Method / Property | Notes |
| --- | --- | --- |
| Initialize or switch maps | `FrameMap(worldBounds, focusWorld, initialZoom)` | Recomputes adaptive `CurrentMinZoom`, frames `focusWorld`, and clamps to bounds. |
| Expand map bounds dynamically | `UpdateWorldBounds(newBounds)` | Updates bounds and minimum zoom without resetting the player's current view. |
| Cinematic focus / snap home | `SmoothPanToWorld(pos, duration)` / `SmoothMoveAndZoom(pos, zoom, duration)` / `CenterAtWorld(pos, edgePanCooldownSeconds)` | Smooth tweens automatically `CancelSmoothPan()` when the player takes over; instant jumps can supply a post-jump edge-pan cooldown to prevent immediate drift. |
| Read-only diagnostic/test probes | `PanSpeedScale`, `ZoomSpeedScale`, `IsInputBlocked`, `IsDragging`, `EdgePanCooldownRemaining`, `HasSmoothPanTween` | Inspect live camera state cleanly from debug panels or automated tests. |
| Lock camera behind modals/cutscenes | `SetInputBlocked(true)` / `CancelDrag()` | Blocks input or explicitly clears an in-flight middle/right drag, releases latched keyboard pan actions, and resets edge-pan hold without locking all controls. |
| Optional target follow | `SetFollowTarget(node, offset)` / `SetFollowWorldPosition(pos, offset)` / `ClearFollowTarget()` | Exponentially tracks a node or ECS world coordinate with configurable `FollowSmoothSpeed`, `FollowDeadzonePx`, and `CancelFollowOnManualPan`. |
| Compensate docked HUD sidebars | `SetHudMargins(l, t, r, b)` / `CenterAtWorldWithHudCompensation(pos)` / `SmoothPanToWorldWithHudCompensation(pos)` | Centers focused targets in the unobstructed viewport and expands bounds clamping by `margin / zoom`. |
| Headless test coordinate injection | `SetHeadlessCoordinateOverride(viewportSize, mousePos)` / `ClearHeadlessCoordinateOverride()` | Supplies deterministic viewport size and cursor coordinates for `--headless` edge-pan and zoom checks. |
| Prevent HUD bleed-through | `EdgePanSuppressed = true` and `Options.IgnoreWheelOverGui = true` | Suppresses edge scrolling over HUD panels and blocks wheel zoom over `MouseFilter.Stop` controls; also reconciles latched keyboard pan actions against physical keys and verifies OS cursor window bounds when unconfined. |
| Player sensitivity sliders | `SetSpeedScales(panScale, zoomScale)` | Clamped safely to `[0.5, 2.0]`. |
| Culling / minimap viewport rect | `GetVisibleWorldRect()` | Returns the currently visible world-space rectangle at the active zoom. |

::: tip Pure C# testable math helpers
`GodotTopDownCamera2D` exposes its core geometric calculations as pure static methods—`ComputeCursorAnchoredZoomPosition`, `ComputeMinZoomForExtent`, `ClampPosition`, `ClampPositionWithHudMargins`, `ComputeHudCompensatedCameraPosition`, `StepFollowPosition`, `ComputeEdgePanVector`, and `StepDeterministicFrameWithFollowAndHud`—so you can lock down edge cases in engine-free unit tests.
:::

## Squared-trauma camera shake (`CameraTraumaController`) {#camera-trauma}

Raw random jitter feels harsh and escalates linearly when several hits land together. `GFramework.Godot.Vfx.Choreography.CameraTraumaController` implements the classic **squared-trauma curve** (`shake = trauma^2`):

- Impacts add trauma in `[0, 1]` via `AddTrauma(amount, reducedMotion, densityScale)`;
- Output offset and roll scale by `trauma^2`, keeping light taps subtle, big hits punchy, and tail decay smooth;
- Deterministic irrational-ratio harmonics produce a `CameraShakeSample(OffsetX, OffsetY, RotationRadians, Trauma)` with zero RNG state, so replays and tests stay repeatable.

```csharp
using GFramework.Godot.Camera;
using GFramework.Godot.Vfx.Choreography;
using Godot;

public sealed class CameraShakeDriver
{
    private readonly CameraTraumaController _trauma = new(new CameraTraumaOptions
    {
        MaxOffsetX = 14f,
        MaxOffsetY = 12f,
        MaxRotationRadians = 0.025f,
        DecayPerSecond = 2.4f,
        ReducedMotionScale = 0.2f,
        FrequencyHz = 22f,
    });

    public void OnExplosion(float intensity, bool reducedMotion)
    {
        _trauma.AddTrauma(intensity, reducedMotion: reducedMotion);
    }

    public void UpdateCamera(GodotTopDownCamera2D camera, double delta, float screenShakeScale)
    {
        var sample = _trauma.Step(delta);
        var scale = Math.Clamp(screenShakeScale, 0f, 1f);

        // Writes only Camera2D.Offset and Rotation—never pollutes Position or bounds clamping
        camera.ApplyShake(
            new Vector2(sample.OffsetX * scale, sample.OffsetY * scale),
            sample.RotationRadians * scale);
    }
}
```

## Wiring accessibility settings & the combat-feel coordinator {#accessibility-and-feel}

In a shippable game, let players tune **`AccessibilitySettings.ScreenShakeScale` (`0..1`)** and toggle **`AccessibilitySettings.ReducedMotion`**. Connecting `GodotAccessibilitySettings`, `CombatFeelCoordinator`, and `GodotTopDownCamera2D` keeps that wiring in one place:

```mermaid
flowchart LR
    Settings["AccessibilitySettings (ReducedMotion / ScreenShakeScale)"] --> Applier["GodotAccessibilitySettings (onApplied callback)"]
    Applier --> Coordinator["CombatFeelCoordinator (Hitstop + CameraTrauma + Density)"]
    Combat["Impact events TriggerImpact(...)"] --> Coordinator
    Coordinator -- "Step(unscaledDelta, activeEntities)" --> Sample["CombatFeelFrameResult.CameraShake"]
    Sample --> Camera["GodotTopDownCamera2D.ApplyShake(offset, rotation)"]
```

```csharp
using GFramework.Game.Abstractions.Setting;
using GFramework.Godot.Camera;
using GFramework.Godot.Setting;
using GFramework.Godot.Vfx.Choreography;
using Godot;

public sealed class BattleCameraFeelBridge
{
    private readonly CombatFeelCoordinator _feel = new();

    public GodotAccessibilitySettings CreateAccessibilityApplier(ISettingsModel settingsModel)
    {
        // Syncs global ReducedMotion and user screen-shake scale whenever settings apply or reset
        return new GodotAccessibilitySettings(settingsModel, settings =>
        {
            _feel.ReducedMotion = settings.ReducedMotion;
            _feel.ScreenShakeScale = settings.ScreenShakeScale;
        });
    }

    public void OnHeavyHit(float trauma = 0.45f, double hitstopSeconds = 0.045)
    {
        _feel.TriggerImpact(traumaAmount: trauma, hitstopSeconds: hitstopSeconds);
    }

    public double StepAndApply(GodotTopDownCamera2D camera, double unscaledDelta, int activeEntities)
    {
        var frame = _feel.Step(unscaledDelta, activeEntities);
        var shake = frame.CameraShake;
        camera.ApplyShake(new Vector2(shake.OffsetX, shake.OffsetY), shake.RotationRadians);

        // Return hitstop-scaled delta for combat simulation while camera/UI keep using unscaledDelta
        return frame.ScaledDeltaSeconds;
    }
}
```

Under heavy combat density, `CombatFeelCoordinator` also uses its internal `FeedbackDensityGovernor` to attenuate each incoming trauma burst (`densityScale` in `[0.25, 1.0]` by default, or customized via `DensityAttenuationCurve`) so sustained brawls never turn unreadable. For crisp zero-frame directional hit pushes alongside trauma shake, call `RequestImmediateKick(dirX, dirY, displacementPixels)` to inject an instant pixel kick that decays smoothly without overshoot.

## Common pitfalls {#pitfalls}

1. **Adding shake directly to `Camera2D.Position`**: Mutating `Position` fights player drags and `ClampPosition`, causing permanent camera drift once shake settles. Always write shake through `camera.ApplyShake(...)` or `camera.ApplyShakeOffset(...)`.
2. **Passing `RotationRadians` while `Camera2D.IgnoreRotation` is still `true`**: Godot enables `IgnoreRotation = true` by default on `Camera2D`. Set `IgnoreRotation = false` if you want subtle rotational shake; otherwise call `ApplyShakeOffset` or set `CameraTraumaOptions.MaxRotationRadians = 0f`.
3. **Leaving camera input active behind full-screen menus**: Call `camera.SetInputBlocked(true)` when opening modal screens, and toggle `camera.EdgePanSuppressed = true` while hovering HUD panels (`IgnoreWheelOverGui = true` already blocks wheel zoom over interactive controls).
4. **Feeding hitstop-scaled delta into `CameraTraumaController.Step`**: During hitstop, `ScaledDeltaSeconds` is `0`, which freezes camera shake mid-impact. Always step `CombatFeelCoordinator` and `CameraTraumaController` with **unscaled real frame delta**.

## Where to go next {#next-steps}

<NextStepCards :columns="2" :items='[
  { "title": "Godot VFX, Choreography & Shaders", "description": "Combine ActTimelinePlayer, HitstopController, and VfxBudgetPool for full impact choreography.", "href": "/godot/vfx", "badge": "Game Feel" },
  { "title": "Apply Godot Settings & Localization", "description": "Persist and reset GodotAccessibilitySettings cleanly alongside audio and graphics settings.", "href": "/godot/setting", "badge": "Accessibility" },
  { "title": "UI Input & Components", "description": "See how GodotUiMotion.GlobalReducedMotion pairs with accessibility settings to skip UI tweens.", "href": "/godot/ui-components", "badge": "UI Motion" },
  { "title": "Godot Rendering & Viewports", "description": "Keep crowded combat smooth with GodotMultiMesh2DBuffer and shader prewarming.", "href": "/godot/rendering", "badge": "Rendering" }
]' />
