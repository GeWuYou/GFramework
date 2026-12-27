---
title: "Mount Godot UI"
description: "Register native Control PackedScene views, pass typed arguments, manage view-lifetime subscriptions, and use Godot UI motion and readability utilities."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotUiRoot", "GodotUiView", "GodotUiRegistrationExtensions", "IGodotUiLifecycle", "IGodotUiActivation", "GodotUiInputBridge", "GodotUiInputBridgeController", "GodotControllerFamily", "GodotControllerFamilyDetector", "GodotInputGlyphResolver", "GodotStickDeadzoneShaper", "GodotSafeAreaContainer", "GodotSafeAreaCalculator", "GodotLocalizedControlBinder", "GodotUiMotion", "GodotButtonFeedback", "GodotSurfaceMotion", "GodotFpsOverlay", "GodotUiReadabilityProbe", "GodotThemeTokens", "GodotStyleBoxFactory", "GodotToastStack", "GodotAnchoredPopover", "GodotUiAffordance", "GodotLocaleFontStack", "RichTextMarkup", "GodotTypewriterReveal", "SubViewportBakeGate", "GodotShaderPrewarmer", "GodotTopDownCamera2D"]
difficulty: "intermediate"
---

# Mount Godot UI {#overview}

`GeWuYou.GFramework.Godot` lets you build UI pages, windows, and dialogs with ordinary Godot `Control` scenes (`PackedScene`) while `UiService` owns routing, layering, modal shields, focus restoration, pause integration, and teardown. Views do not need any special base class or generated provider boilerplate.

```mermaid
flowchart LR
    Reg["RegisterGodotScene / RegisterGodotDialogScene"] --> Inst["Instantiate PackedScene & Type-Check Root"]
    Inst --> Bind["Bind Detached Control (Failure -> Free)"]
    Bind --> Mount["GodotUiRoot.Attach (CanvasLayer + Optional ModalShield)"]
    Mount --> Open["IGodotUiLifecycle.OpenAsync (Mounted & Hidden)"]
    Open --> Show["SetVisible(true) & SetActive(true)"]
    Show --> Close["CloseAsync() or Node._ExitTree()"]
    Close --> Dispose["GodotUiRoot.Detach -> GodotUiView.DisposeAsync (QueueFree)"]
```

## Create the host {#host}

Add `GodotUiRoot` to the scene tree on the Godot main thread before constructing `UiService`. Pass the host's `IGameDispatcher` to `UiService`, register routes and native view factories in `UiRegistry`, and share the same `PauseStackManager` if any route pauses gameplay while visible.

<<< ../../Samples/GodotIntegration/GettingStarted/QuickStartArchitecture.cs{csharp}

Use `RegisterGodotScene<TControl, TArgs>` to bind typed arguments and callbacks to a `PackedScene` whose root inherits `TControl`. In the quick start, `root.PageScene` is an exported `PackedScene` and the callback receives a `QuickStartPage`:

```csharp
routes.RegisterGodotScene<QuickStartPage, int>(QuickStartRoot.PageRoute, root.PageScene, (page, _, _) =>
    page.Configure(resources.Get("welcome"), root.RequestConfirmation));
```

Choose the registration overload that matches your route shape:

| Route Type | `PackedScene` Helper | Code-Factory Helper |
| --- | --- | --- |
| Parameterless `UiRoute` | `RegisterGodotScene(route, scene, bind)` or `RegisterGodotScene<TControl>(route, scene, bind)` | `RegisterGodot(route, create)` |
| Typed `UiRoute<TArgs>` | `RegisterGodotScene<TArgs>(route, scene, bind)` or `RegisterGodotScene<TControl, TArgs>(route, scene, bind)` | `RegisterGodot<TArgs>(route, create)` |
| Parameterless `UiDialogRoute<TResult>` | `RegisterGodotDialogScene<TResult>(route, scene, bind)` or `RegisterGodotDialogScene<TControl, TResult>(route, scene, bind)` | `RegisterGodotDialog<TResult>(route, create)` |
| Typed `UiDialogRoute<TArgs, TResult>` | `RegisterGodotDialogScene<TArgs, TResult>(route, scene, bind)` or `RegisterGodotDialogScene<TControl, TArgs, TResult>(route, scene, bind)` | `RegisterGodotDialog<TArgs, TResult>(route, create)` |

You can also let the compiler infer both type arguments by typing the callback parameters, for example `(QuickStartPage page, int args, UiViewContext context) => ...`.

::: warning Pre-Mount Binding Rules
The factory validates the instantiated root type on every open and runs the binding callback **while the node is still detached**. If the root type does not match or the callback throws, the factory frees the new node immediately.
- Do **not** start `Tween`s or call `GodotUiMotion` inside the pre-mount binding callback; move tree-dependent work to `_Ready` or `IGodotUiLifecycle.OpenAsync`.
- Leave the bound node detached so `GodotUiRoot` and `GodotUiView` own mounting and disposal.
:::

## Open a page or dialog {#navigation}

Build views from regular `Control` scenes. Pages receive arguments and actions and can close themselves through `UiViewContext`. Dialogs receive `UiDialogContext<TResult>` to complete a typed result (`CompleteAsync(result)`) or dismiss (`CloseAsync()`).

<<< ../../Samples/GodotIntegration/GettingStarted/QuickStartConfirm.cs{csharp}

Use `GodotUiInputBridge` to route unhandled native cancel input (`ui_cancel` by default) to `IUiService.DispatchActionAsync(UiInputAction.Cancel)`, with an optional `UnhandledCancelAsync` fallback (for example opening a pause menu during gameplay). `GodotUiInputBridge` sets `ProcessMode = ProcessModeEnum.Always` so cancel navigation still works while gameplay is paused, and also provides:
- **Focus recovery**: Automatically restores focus to the last valid focused `Control` (or `FocusRecoveryFallback`) when keyboard/gamepad navigation arrives while `GuiGetFocusOwner()` is `null` (`EnableFocusRecovery`).
- **Controller-family detection & dynamic glyphs**: Detects `KeyboardMouse`, `Xbox`, `PlayStation`, `Nintendo`, `SteamDeck`, and `GenericGamepad` via `GodotControllerFamilyDetector`, raises `ControllerFamilyChanged`, implements `IInputDeviceTracker`, and resolves prompt glyph keys via `GodotInputGlyphResolver` (`ResolveGlyphKey`).
- **Stick deadzone shaping & decoupled timing hooks**: Shapes axial/radial stick readings with `GodotStickDeadzoneShaper` (`ShapeAxis` / `ShapeStick`) and exposes lightweight `RecordBufferedInput` / `ShouldAllowCoyoteAction` / `BufferedActions` callbacks compatible with input buffering and coyote-time systems without introducing extra package dependencies.

## View lifecycle {#view-lifecycle}

<span id="可选生命周期"></span>

Implement `IGodotUiLifecycle` on a `Control` script when a view needs async preparation or event subscriptions bounded to its open lifetime:
- **`OpenAsync(CancellationToken)`**: Runs after the `Control` is mounted into `GodotUiRoot` and while it is still hidden. `GodotUiView` resolves `ProcessMode` automatically (`Always` when `UiRouteOptions.ContinueProcessingWhenPaused` is `true`, otherwise `Pausable` for `Inherit` controls) before invoking `OpenAsync`.
- **`CloseAsync(CancellationToken)`**: Runs before `GodotUiRoot.Detach` removes the view. Unsubscribe from application events here.
- **`IGodotUiActivation` (optional)**: Implement `OnActivated()` / `OnDeactivated()` to react when a view becomes topmost or is covered by a higher window, without mutating authored `MouseFilter` or `FocusMode` (which `GodotUiView.SetActive` saves and restores automatically).

<a id="page-subscriptions" name="page-subscriptions"></a>

## Subscribe while a typed page is open

In a Godot .NET project using `GeWuYou.GFramework.Godot`, attach a `Control` script such as [`ScorePage`](../../Samples/GodotIntegration/GettingStarted/ScorePage.cs) to a [`PackedScene`](../../Samples/GodotIntegration/GettingStarted/ScorePage.tscn). Keep the event producer on the Godot thread, or dispatch updates to that thread before modifying any `Control`.

<<< ../../Samples/GodotIntegration/GettingStarted/ScorePage.cs{csharp}

In the composition root, register `scoreScene` with `UiRegistry`. The binding callback only stores the typed event and initial argument. After mounting, `OpenAsync` subscribes and stores the returned `IDisposable`. Both `CloseAsync` and `_ExitTree` call `ReleaseSubscription()` idempotently, so cleanup stays safe even if both run.

```csharp
using GFramework.Core.Events;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.UI;
using GFramework.Godot.UI;

var scoreChanged = new Event<int>();
var scoreRoute = new UiRoute<int>("score");
var routes = new UiRegistry();
routes.RegisterGodotScene<ScorePage, int>(scoreRoute, scoreScene,
    (page, score, _) => page.Configure(scoreChanged, score));
```

To verify subscription hygiene (as exercised in the [native smoke example](../../Samples/GodotIntegration/GettingStarted/QuickStartSmoke.cs)):
- Run at least two open → update → close cycles with the same route and `Event<int>` instance; confirm the listener count returns to zero after `await ui.CloseAsync(handle)` and closed pages receive no subsequent updates.
- Navigating back from the page shares the same cleanup boundary as closing the handle. Pushing another page may hide this page while retaining it in history; its subscription remains active until the page actually closes.
- During host shutdown, always await `ui.StopAsync()` before removing `GodotUiRoot` or quitting so service state and the scene tree stay aligned (direct subtree removal also releases subscriptions via `_ExitTree` as a safety net).

## Motion, feedback, overlays, and readability utilities {#ui-utilities}

### Accessible UI motion (`GodotUiMotion`)

Call `GodotUiMotion` (`AnimateEntrance`, `AnimatePopup`, `StaggerReveal`, `PulseHighlight`, `CancelAndRestore`) **after** controls enter the scene tree (in `_Ready` or `IGodotUiLifecycle.OpenAsync`). Pass either a `reducedMotion` boolean or a shared `GodotUiMotionOptions` (`new GodotUiMotionOptions { ReducedMotion = reducedMotion }`):
- When `ReducedMotion` is `true` (or effective duration `<= 0`), no `Tween` is created and controls settle immediately into their clear resting state for accessibility and deterministic smoke tests.
- Call `GodotUiMotion.CancelAndRestore(control)` to stop an in-flight entrance tween and restore the control's resting position, scale, and modulate cleanly.

### Button and shader surface feedback (`GodotButtonFeedback` & `GodotSurfaceMotion`)

- **`GodotButtonFeedback.Attach(button, hoverScale, pressedScale, reducedMotion, render)`**: Binds hover, focus, and press feedback to a `BaseButton` on the main thread. Calling `Attach` again on the same button returns the existing instance — `Dispose()` it first before reconfiguring parameters. Supply a `render(hovered, focused, pressed)` callback to drive custom visuals while preserving the button's hit area. Call `Reset()` when the player toggles reduced motion.
- **`GodotSurfaceMotion`**: Binds independent `StartSweep(...)` (shader sweep phase) and `TweenHover(...)` tracks to a `Control`'s current scene-tree lifetime. Use a per-control `ShaderMaterial` instance so tweens do not mutate shared materials, and create a new `GodotSurfaceMotion` if the control re-enters the tree.

### Transition curtains, FPS overlay, and readability probe

- **`GodotSceneTransitionCurtain`**: Full-screen transition `CanvasLayer` supporting automatic shader progress driving via `ShaderProgressParameter` and static full-curtain rendering via `ShowPreview(showTip)` for visual verification. See [Mount Godot scenes](./scene.md#transition-curtain) for full usage.
- **`GodotFpsOverlay`**: Zero-idle-overhead top-level `CanvasLayer` (`Layer = 120` by default) that disables `_Process` when hidden and refreshes at `UpdateIntervalSeconds` (default `0.25s`) when `IsOverlayVisible = true`. Bind `IsOverlayVisible` directly to your settings toggle.
- **`GodotUiReadabilityProbe` & `UiReadabilityOptions`**: Inspects a live Godot `Control` subtree and rendered `Viewport` framebuffer for blank frames, non-ancestor overlaps, viewport clipping, label truncation, unlocalized keys or forbidden terms, undersized button hit targets, HUD screen ratio, and WCAG 2.1 pixel contrast, with opt-in gate thresholds (`MaxHudCoveragePercent`, `MinFontSizePx`, `RequireFocusVisibleOnInteractive`, `MaxTextLineLengthChars`, `DisallowEmptyInteractiveLabels`). Call `GodotUiReadabilityProbe.WriteManifest(outputDir, resolution, screens)` to emit a standardized `audit_manifest.json` compatible with `gframework_game_tools.audit`.

### Theme Tokens, Toasts, Popovers, Typography & Rendering Helpers

- **Theme tokens & StyleBox factory**: Build consistent dark or high-contrast themes and focus rings from `GodotThemeTokens` (`CreateDefaultDark`, `CreateHighContrast`, `WithTextScale`) and `GodotStyleBoxFactory` (`CreatePanel`, `CreateCard`, `CreateFocusRing`, `CreateButtonNormal`, `CreateInputField`, `BuildTheme`).
- **3-way confirm dialogs, toasts & anchored popovers**: `GodotConfirmDialog` supports three-way `UiDialogContext<ConfirmDialogChoice>` alongside `UiDialogContext<bool>` (`ConfirmDialogArgs.SecondaryText`, `GodotConfirmDialogOptions.SecondaryButtonThemeTypeVariation`); `ToastQueueController` / `GodotToastStack` (`ToastSeverity`, `ToastMessage`) manage deduplicated, auto-expiring toasts; `GodotAnchoredPopover` pairs with `GodotUiLayoutMeasure` (`MeasureRichTextHeightForWidth`, `ComputeClampedPopoverRect`, `ComputeCenteredModalRect`) to clamp popovers and modals inside viewport bounds; `GodotUiAffordance` applies consistent disabled affordances and cursor shapes.
- **Font scaling, BBCode escaping & typewriter reveal**: `GodotLocaleFontStack` exposes `CurrentTextScale`, `ComputeScaledFontSize`, `ResolveLocaleFamily`, `RegisterFontScaleTarget`, and `ApplyTextScale`; `RichTextMarkup.EscapeBbcode` prevents accidental BBCode injection; `TypewriterRevealState` / `GodotTypewriterReveal` (with `TypewriterCharactersRevealedEventArgs`) drive `GodotUiMotion.GlobalReducedMotion`-aware text reveal.
- **Offscreen baking, shader prewarming & top-down camera**: `SubViewportBakeGate` and `ThrottledSubViewportController` bake or throttle offscreen `SubViewport` updates on demand; `GodotMsaaProbe` checks MSAA support on the active renderer; `GodotShaderPrewarmer` (with `ShaderPrewarmProgressEventArgs`) prewarms shader materials across loading frames; `GodotTopDownCamera2D` and `GodotTopDownCameraOptions` add cursor-anchored zoom (`ZoomTowardCursor` / `ComputeCursorAnchoredZoomPosition`), `IgnoreWheelOverGui`, and rebindable pan actions (`PanUpAction`/`PanDownAction`/`PanLeftAction`/`PanRightAction`).
- **Console selection pause**: `GodotDebugConsoleOverlay` pauses output auto-scroll while the user holds an active text selection.
- **Safe-area container (`GodotSafeAreaContainer` & `GodotSafeAreaCalculator`)**: A `MarginContainer`-derived control applying `DisplayServer.GetDisplaySafeArea()` insets with optional `ExtraPadding`, per-edge toggles (`ApplyLeft`/`ApplyTop`/`ApplyRight`/`ApplyBottom`), viewport scaling (`ScaleToViewport`), and automatic refresh on viewport resize.
- **Localized control binder (`GodotLocalizedControlBinder`)**: Binds `Label`, `Button`, `RichTextLabel`, `LinkButton`, or custom targets (`BindCustom` / `BindMessage`) to `ILocalizationService` keys, refreshing automatically on `LocaleChanged` and cleaning up on `TreeExited` or invalid instance pruning.

::: tip Keep Readability Audits Deterministic
Run `GodotUiReadabilityProbe.InspectScreen` after awaiting `GodotAcceptance.WaitFramesAsync` (or `RenderingServer.FramePostDraw`) with `ReducedMotion = true` so mid-animation fade-ins do not cause false low-contrast or blank-frame errors.
:::

### Embedded viewport resolution {#subviewport-resolution}

When a `TextureRect` displays the render texture of an embedded `SubViewport`, synchronize the resolution on the main thread after layout and whenever the host or window scale changes:

```csharp
using GFramework.Godot.Rendering;

GodotSubViewportResolution.Sync(hostControl, subViewport, minPixels: 64, maxPixels: 4096);
```

The helper applies the host viewport's stretch scale and pixel bounds to the render target while keeping logical coordinates in the host control's layout units. When `SubViewportContainer.Stretch` is enabled, the container manages the pixel size. The application owns the nodes, layout subscriptions, texture, and antialiasing.

## Key APIs & Contracts

| Type | Namespace | Threading | Ownership / Disposal |
| --- | --- | --- | --- |
| `GodotUiRoot` | `GFramework.Godot.UI` | Godot main thread | Mounted by host; stop `UiService` before freeing. |
| `GodotUiView` | `GFramework.Godot.UI` | Godot main thread | Owned lease around `Control`; `DisposeAsync()` calls `QueueFree()`. |
| `GodotUiRegistrationExtensions` | `GFramework.Godot.UI` | Composition root (factory runs on main thread) | Frees detached node on type mismatch or bind failure. |
| `IGodotUiLifecycle` | `GFramework.Godot.UI` | Godot main thread | Optional interface on `Control` scripts for `OpenAsync` / `CloseAsync`. |
| `GodotUiInputBridge` | `GFramework.Godot.UI` | Godot main thread (`ProcessMode.Always`) | Node child on host; delegates Cancel via `RunAction`, recovers focus, tracks `GodotControllerFamily`, resolves glyphs, shapes sticks, and bridges optional buffering/coyote callbacks. |
| `GodotSafeAreaContainer` | `GFramework.Godot.UI` | Godot main thread | `MarginContainer` subscribing to viewport `SizeChanged` and detaching on `_ExitTree`. |
| `GodotLocalizedControlBinder` | `GFramework.Godot.Localization` | Godot main thread | Implements `IDisposable`; unsubscribes from `LocaleChanged` on `Dispose()` and auto-unbinds controls on `TreeExited`. |
| `GodotUiMotion` | `GFramework.Godot.UI` | Godot main thread (in-tree controls) | Static helper; respects `ReducedMotion`. |
| `GodotButtonFeedback` | `GFramework.Godot.UI` | Godot main thread | Disposable binding cached per `BaseButton`; resets on `TreeExiting`. |
| `GodotSurfaceMotion` | `GFramework.Godot.UI` | Godot main thread | Disposable per tree lifetime; auto-disposes on `TreeExiting`. |
| `GodotFpsOverlay` | `GFramework.Godot.UI` | Godot main thread (`ProcessMode.Always`) | Self-managed `CanvasLayer`; zero `_Process` cost when hidden. |
| `GodotUiReadabilityProbe` | `GFramework.Godot.Testing` | Godot main thread | Static analyzer; disposes internally captured `Image`. |

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Minimal Godot Integration Tutorial", "description": "Walk through QuickStartArchitecture, QuickStartConfirm, and the quickstart smoke test.", "href": "/tutorials/godot-integration", "badge": "Tutorial" },
  { "title": "Mount Godot Scenes", "description": "Connect PackedScene gameplay worlds, transition curtains, and startup splash overlays.", "href": "/godot/scene", "badge": "Scenes" },
  { "title": "Pause the Godot Scene Tree", "description": "Coordinate nested pause and settings routes with GodotPauseHandler.", "href": "/godot/pause", "badge": "Pause" },
  { "title": "Adapt Godot InputMap", "description": "Connect semantic actions and player-customizable keybindings.", "href": "/godot/input", "badge": "Input" }
]' />
