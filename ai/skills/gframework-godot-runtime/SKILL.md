---
name: gframework-godot-runtime
description: Use when building or refactoring Godot 4.8 .NET host wiring, UI components (toasts, popovers, button feedback, safe area), typed localization keys, input actions, scene bindings, or headless acceptance probes with GFramework.
---

# GFramework Godot 4.8 Runtime & UI

## Mandatory Discovery First

Before creating Godot infrastructure, UI widgets, or scene helpers, inspect the exact APIs installed in this repository's restored NuGet cache:

```bash
gft api search "<topic>"
gft api show <TypeOrMember> --signatures
```

Install the unified meta-package in consumer Godot 4.8 (`net10.0`) game projects:

```xml
<PackageReference Include="GeWuYou.GFramework.Godot.All" Version="$(GFrameworkVersion)" />
```

## Core Runtime Rules

1. **Composition & Host (`GodotGameHost` + `GodotRuntimeOptions`)**
   - Mount one composition root via `GodotGameHost` and configure startup behavior through `GodotRuntimeOptions`.
   - Keep domain state and rules in engine-free C# assemblies (`Core`, `Game`, `Gameplay.*`); restrict Godot node references to the presentation shell.
   - Marshal any background-thread callbacks onto the Godot main thread through `IGameDispatcher` before touching the scene tree or `Control` nodes.

2. **Built-in Godot UI, Input, Typography, Diagnostics & VFX (Do Not Hand-Roll)**
   - **Toasts / ephemeral notices**: Use `GFramework.Godot.UI.GodotToastStack` instead of building a custom floating notification stack.
   - **Tooltips / context popovers**: Use `GFramework.Godot.UI.GodotAnchoredPopover` for viewport-clamped anchored popovers instead of custom position clamping; configure `Placement` (`PopoverPlacement.BelowOrAbove`, `AboveOrBelow`, `LeftOrRight`, or `RightOrLeft`) for vertical or side-rail horizontal docking.
   - **Button hover/press feel & StyleBox specs**: Attach `GFramework.Godot.UI.GodotButtonFeedback` (with `reducedMotion`) and declare 9-slice/empty styles via `GodotStyleBoxTextureSpec` / `GodotStyleBoxEmptySpec`.
   - **CJK typography & fatal-error overlay**: Use `GodotCjkFontAtlasManager` for quantized oversampling and time-sliced glyph prewarming, and `GodotFailureOverlay` for default fatal-error recovery UI.
   - **Gamepad, hysteresis & rebinding**: Use `GodotGamepadInputHelper`, `GodotInputDeviceHysteresisTracker`, `GodotGamepadGlyphFormatting`, `GodotInputActionLabelCache`, and `ScopedInputBindingsApplicator` instead of ad-hoc `JoypadMotion` polling or global `InputMap` edits.
   - **Mobile / display cutouts & UI SFX**: Wrap HUD margins in `GFramework.Godot.UI.GodotSafeAreaContainer` and wire hover/click cues through `GFramework.Godot.Audio.GodotUiAudioBinder`.
   - **Pooled VFX & world text (`GeWuYou.GFramework.Godot.Vfx`)**: Use `GodotSprite2DPool`, `ProceduralVfxMeshBuilder`, `DualLayerBurstOverlay`, and `GodotWorldTextControlLayer` alongside `CombatFeelCoordinator`.
   - Keep styling inside `.tres` theme variations; avoid inline `AddTheme*Override(...)` calls (`GF_Godot_003`).

3. **Zero-Boilerplate Compile-Time Bindings (`GeWuYou.GFramework.Godot.SourceGenerators`)**
   - Use `[SceneTree]`, `[GetNode]`, `[BindNodeSignal]`, and `[AutoScene]` instead of raw `GetNode<T>("...")` strings or manual signal wiring.
   - Use generated `InputActions.*`, `AudioBuses.*`, and `LayerNames.*` constants instead of hardcoded string literals (`GF_Godot_002`).
   - Use generated `LocalizationKeys.*` / `TypedLocalizationAccessor` from `.po` catalogs instead of hardcoded localization key strings (`GF_Godot_005`). Configure custom wrapper method names in `.editorconfig` with comma-separated values:
     ```ini
     gframework_godot.localization_methods = Tr, Fmt
     ```

4. **Frame Hot-Path & Lifecycle Safety**
   - Never allocate LINQ enumerables, `new StringBuilder()`, or call `GD.Load` / `ResourceLoader.Load` inside `_Process` or `_PhysicsProcess` (`GF_Godot_004`). Preload or cache resources during initialization.
   - Dispose every `IEventBus` subscription, `BindableProperty` registration, pause scope, and `IResourceHandle<T>` deterministically (`GF_Life_001`, `GF_Life_002`).

5. **Headless Acceptance & QA (`GeWuYou.GFramework.Godot.Acceptance` + `gft 2.3.2`)**
   - Use `GodotAcceptance`, `GodotDiagnosticsRootScope`, `GodotDevScriptRunner`, `GodotUiReadabilityProbe`, `UiAuditMatrix`, and `GodotDebugConsoleOverlay` via `gft smoke`, `gft audit`, `gft dev-probe`, `gft net-smoke`, and `gft editor --ai` under isolated Xvfb instead of mutating live `user://` data.
