---
title: "Godot UI Input & Components"
description: "Wire gamepad focus recovery, controller-family detection, dynamic prompt glyphs, notch-safe layout containers, live control localization, dialogs, toasts, popovers, and reduced-motion UI feedback."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Core.Abstractions"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotUiInputBridge", "GodotUiInputBridgeOptions", "GodotUiInputBridgeController", "UiFocusPolicy", "GodotInputDeviceHysteresisTracker", "ControllerGlyphFamily", "GodotInputGlyphResolver", "GamepadStickMath", "GodotSafeAreaContainer", "GodotSafeAreaCalculator", "SafeAreaInsets", "GodotLocalizedControlBinder", "GodotConfirmDialog", "GodotToastStack", "GodotAnchoredPopover", "GodotDockedInspectorCard", "DockedCardLayoutSolver", "UiModalStackCoordinator", "UiListDiffPlanner", "CollectionFilterPaginator", "UiPooledList", "GodotUiMotion", "GodotButtonFeedback"]
difficulty: "intermediate"
---

# Godot UI Input & Components {#overview}

Routing pages cleanly is only half the UI story. What makes a Godot game feel *polished* instead of fragile is the cluster of interaction details that always shows up right before shipping:

- A player clicks empty space with the mouse, then presses D-pad down on their controller—and nothing moves because `GuiGetFocusOwner()` is `null`;
- Someone plugs in a DualSense or plays on Steam Deck, yet prompts still say "Press A";
- Mobile notches or handheld rounded corners slice off half a corner HUD button;
- Switching languages in the settings menu leaves half the already-open labels stuck in the previous locale;
- Every project rebuilds themed confirm dialogs, viewport-clamped popovers, toast stacks, and reduced-motion tweens from scratch.

This manual covers the ready-to-use widgets and input helpers in `GFramework.Godot.UI` and `GFramework.Godot.Localization`. For page/dialog routing, layering, and open-lifetime subscriptions, see [Mount Godot UI](./ui.md).

## When to use—and when not to {#when-to-use}

- **Use them when**: you ship across mouse/keyboard and controllers, deploy to mobile or handheld screens with display cutouts, support live language switching, or want consistent dialogs, toasts, popovers, and accessible UI motion.
- **Skip them when**:
  - You are building a desktop-only utility tool with no gamepad support—you do not need `GodotInputGlyphResolver` or `GodotSafeAreaContainer`.
  - You already authored a bespoke confirm-dialog `PackedScene`—register it directly via `RegisterGodotDialogScene` instead of replacing it with `GodotConfirmDialog`.

## Input bridge, focus recovery & controller glyphs (`GodotUiInputBridge`) {#input-bridge}

Mount `GodotUiInputBridge` under your host node; it automatically sets `ProcessMode = ProcessModeEnum.Always` so Back navigation keeps working while gameplay is paused. All device-family tracking, glyph resolution, deadzone math, and action hooks live inside the pure C# **`GodotUiInputBridgeController`** so you can unit-test them without Godot.

```mermaid
flowchart LR
    Input["Godot _Input / _UnhandledInput"] --> Bridge["GodotUiInputBridge (ProcessMode.Always)"]
    Bridge --> Family["GodotInputDeviceHysteresisTracker -> DeviceChanged / ActiveControllerFamilyChanged"]
    Family --> Glyph["GodotInputGlyphResolver.ResolveGlyphKey(...)"]
    Bridge --> Focus["UiFocusPolicy (Always / GamepadOnly) & Focus Recovery"]
    Bridge --> Stick["GamepadStickMath (ShapeAxis / ShapeStick)"]
    Bridge --> Hooks["RecordBufferedInput / ShouldAllowCoyoteAction"]
    Bridge --> Cancel["ui_cancel -> IUiService.DispatchActionAsync(Cancel) / UnhandledCancelAsync"]
```

```csharp
using GFramework.Game.Abstractions.UI;
using GFramework.Gameplay.Common.Input;
using GFramework.Godot.UI;
using Godot;

public static class UiInputBridgeSetup
{
    public static GodotUiInputBridge Attach(
        Node host,
        IUiService uiService,
        Action<Func<Task>> runAction,
        Func<Task> openPauseMenuAsync,
        Func<Control?> resolveFallbackFocus)
    {
        var bridge = new GodotUiInputBridge
        {
            Service = uiService,
            CancelAction = "ui_cancel",
            RunAction = runAction,
            UnhandledCancelAsync = openPauseMenuAsync,
            EnableFocusRecovery = true,
            FocusPolicy = UiFocusPolicy.GamepadOnly,
            FocusRecoveryFallback = resolveFallbackFocus,
            StickInnerDeadzone = 0.22f,
            StickOuterThreshold = 0.95f,
            StickResponseExponent = 1.4f,
            BufferedActions = ["jump", "dodge"],
        };

        // Override prompt glyph keys per family; unregistered pairs fall back to "{prefix}.{actionName}"
        bridge.GlyphResolver
            .RegisterGlyph("ui_accept", ControllerGlyphFamily.Xbox, "xbox.a")
            .RegisterGlyph("ui_accept", ControllerGlyphFamily.PlayStation, "ps.cross")
            .RegisterGlyph("ui_accept", ControllerGlyphFamily.Nintendo, "nintendo.b")
            .RegisterDefaultGlyph("ui_accept", "kbm.enter");

        // Refresh button prompt icons whenever the player switches devices or hot-plugs a controller
        bridge.DeviceChanged += (_, e) =>
        {
            var acceptGlyph = bridge.ResolveGlyphKey("ui_accept");
            GD.Print($"Device switched to {e.Device.DeviceKind} ({bridge.ActiveControllerFamily}), glyph={acceptGlyph}");
        };
        bridge.ActiveControllerFamilyChanged += (_, e) =>
        {
            var acceptGlyph = bridge.ResolveGlyphKey("ui_accept");
            GD.Print($"Controller family {e.PreviousFamily} -> {e.CurrentFamily}, glyph={acceptGlyph}");
        };

        host.AddChild(bridge);
        return bridge;
    }
}
```

### Input sub-components at a glance {#input-subcomponents}

- **Event-driven focus policy (`UiFocusPolicy.GamepadOnly`) & automatic focus recovery (`EnableFocusRecovery` & `NavigationActions`)**: Set `FocusPolicy = UiFocusPolicy.GamepadOnly` to automatically enable interactive focus (and `ScrollContainer` focus tracking) strictly within the active modal/view on Gamepad while clearing non-text focus and setting managed controls to `FocusMode.None` on Keyboard/Mouse—zero `_Process` polling. Whenever a navigation action (defaults to `ui_up`, `ui_down`, `ui_left`, `ui_right`, `ui_focus_next`, `ui_focus_prev`, `ui_accept`; customizable via `NavigationActions` or `GodotUiInputBridgeOptions.NavigationActions`) arrives while `GuiGetFocusOwner()` is `null`, the bridge restores focus to the last valid focused control—or falls back to `FocusRecoveryFallback`—and marks the event handled so navigation does not skip past the first item. When wiring through `AddGodotGameRuntime`, configure all bridge properties declaratively via `GodotRuntimeOptions.UiInputBridge` (including `Configure` for `GlyphResolver` and event subscriptions) and access the live bridge through `GodotGameHost.UiInputBridge`, `GodotUiRoot.InputBridge`, or `IGodotUiInputBridgeAccessor`.
- **Unified hysteresis device & controller-family detection (`GodotInputDeviceHysteresisTracker` & `ControllerGlyphFamily`)**: Applies `144px²` mouse-motion and `0.35f` stick-axis hysteresis plus `Input.JoyConnectionChanged` hot-plug tracking, exposing `DeviceTracker`, `CurrentDevice` (`IInputDeviceTracker`), `ActiveControllerFamily`, `DeviceChanged`, and `ActiveControllerFamilyChanged`. (Legacy `GodotControllerFamily` and `GodotControllerFamilyDetector` remain as `[Obsolete]` v5.x compatibility shims scheduled for removal in v6.0.0.)
- **Axial & radial stick deadzone shaping (`GamepadStickMath`)**: Offers `ShapeAxis(rawValue, innerDeadzone, outerThreshold, responseExponent)` and direction-preserving radial `ShapeStick(rawInput, ...)`, exposed directly as `bridge.ShapeAxis` / `bridge.ShapeStick`. (Legacy `GodotStickDeadzoneShaper` is marked `[Obsolete]` in favor of `GamepadStickMath`.)
- **Decoupled input-buffer & coyote-time hooks**: Without adding extra package dependencies, wire `BufferedActions`, `RecordBufferedInput` (`Action<string, double>`), and `ShouldAllowCoyoteAction` (`Func<string, bool>`) into your gameplay buffering or coyote-window system. An internal coordinator deduplicates identical physical presses across `_Input` and `_UnhandledInput`.

## Notch-safe layout container (`GodotSafeAreaContainer`) {#safe-area}

`GodotSafeAreaContainer` extends `MarginContainer`. On entering the tree it queries `DisplayServer.GetDisplaySafeArea()`, scales physical safe insets to your logical viewport when `ScaleToViewport = true`, adds optional `ExtraPadding`, and subscribes to viewport `SizeChanged` (disconnecting cleanly on `_ExitTree`).

```csharp
using GFramework.Godot.UI;
using Godot;

public static class SafeHudBuilder
{
    public static GodotSafeAreaContainer CreateSafeHudRoot()
    {
        var safeArea = new GodotSafeAreaContainer
        {
            Name = "HudSafeArea",
            ExtraPadding = SafeAreaInsets.Uniform(12),
            ApplyLeft = true,
            ApplyTop = true,
            ApplyRight = true,
            ApplyBottom = true,
            ScaleToViewport = true,
        };
        safeArea.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        safeArea.MouseFilter = Control.MouseFilterEnum.Ignore;
        return safeArea;
    }
}
```

To unit-test notch and aspect-ratio math without Godot, call the pure C# `GodotSafeAreaCalculator.CalculateInsets` and `GodotSafeAreaCalculator.CalculateScaledInsets` helpers directly (returning immutable `SafeAreaInsets(Left, Top, Right, Bottom)`).

## Live control localization (`GodotLocalizedControlBinder`) {#localized-binder}

Register `Label`, `Button`, `RichTextLabel`, `LinkButton`, or custom targets with `GFramework.Godot.Localization.GodotLocalizedControlBinder`. It applies the active locale immediately, refreshes every bound control automatically when `ILocalizationService.LocaleChanged` fires, and auto-unbinds native controls on `TreeExited` or invalidation.

```csharp
using GFramework.Core.Abstractions.Localization;
using GFramework.Godot.Localization;
using Godot;

public partial class SettingsHeaderView : Control
{
    private readonly object _tooltipBindingKey = new();
    private GodotLocalizedControlBinder? _binder;

    public void BindLocalization(
        ILocalizationService localization,
        Label titleLabel,
        Button resetButton,
        Func<int> getSlotIndex)
    {
        _binder?.Dispose();
        _binder = new GodotLocalizedControlBinder(localization);

        _binder.BindLabel(titleLabel, "settings.title");
        _binder.BindButton(resetButton, "settings.reset_all");

        // Use a dedicated key object for TooltipText so it does not overwrite BindLabel above
        _binder.BindCustom(
            target: _tooltipBindingKey,
            key: "settings.slot_header",
            applyText: text => titleLabel.TooltipText = text,
            argumentsProvider: () => [getSlotIndex()],
            isAlive: () => IsInstanceValid(titleLabel));
    }

    public override void _ExitTree()
    {
        _binder?.Dispose();
        _binder = null;
    }
}
```

## Built-in widgets: confirm dialogs, toasts & popovers {#dialogs-toasts-popovers}

### Two- and three-choice themed confirm dialogs (`GodotConfirmDialog`) {#confirm-dialog}

Godot's native `ConfirmationDialog` spawns a separate OS sub-window that breaks fullscreen theming and controller focus. `GodotConfirmDialog` is a pure `Control` tree implementing both `IUiActionTarget` and `IGodotUiInitialFocus`:

- **Destructive guard & notice mode**: When `ConfirmDialogArgs.IsDestructive` is `true`, `GetInitialFocusControl()` focuses **Cancel** by default and `UiInputAction.Confirm` respects whichever button currently holds focus. For single-button alerts, call `GodotConfirmDialog.ShowNoticeAsync(...)` (or `ConfirmDialogArgs.Notice(...)`), and share global dialog styling across calls via `GodotConfirmDialog.DefaultOptions`.
- **Two-choice or three-choice**: Register `UiDialogRoute<ConfirmDialogArgs, bool>` via `routes.RegisterGodotConfirmDialog(route, options)`, or register `UiDialogRoute<ConfirmDialogArgs, ConfirmDialogChoice>` with `ConfirmDialogArgs.SecondaryText` for "Save / Don't Save / Cancel" flows (`ConfirmDialogChoice.Confirmed`, `Secondary`, or `Cancelled`).

```csharp
using GFramework.Game.Abstractions.UI;
using GFramework.Game.UI;
using GFramework.Godot.UI;

public static class ConfirmRoutes
{
    public static readonly UiDialogRoute<ConfirmDialogArgs, bool> DeleteSave = new("dialog.delete_save");
    public static readonly UiDialogRoute<ConfirmDialogArgs, ConfirmDialogChoice> UnsavedChanges = new("dialog.unsaved");

    public static void Register(UiRegistry routes)
    {
        var options = new GodotConfirmDialogOptions
        {
            MinWidth = 420f,
            MaxWidth = 560f,
            DestructiveButtonThemeTypeVariation = "DangerButton",
            SecondaryButtonThemeTypeVariation = "SecondaryButton",
        };

        routes.RegisterGodotConfirmDialog(DeleteSave, options);
        routes.RegisterGodotDialog(UnsavedChanges, (args, ctx) => new GodotConfirmDialog(args, ctx, options));
    }
}
```

### Non-blocking toast stack (`GodotToastStack`) {#toast-stack}

`GodotToastStack` is a `CanvasLayer` (`Layer = 90`, `ProcessMode = ProcessModeEnum.Always`) backed by the pure C# `ToastQueueController` (exposing live read-only collection views), with six alignment presets (`ToastAlignment`: `TopRight`, `TopCenter`, `BottomRight`, `BottomCenter`, `TopLeft`, `BottomLeft`), optional overflow queueing (`MaxQueuedItems`), pixel-height corridor budgeting (`MaxCorridorHeightPx`), exit-animation hold slots (`ExitHoldDurationSeconds`), `deduplicationKey` repeat collapsing (e.g., `Progress saved (x3)`), and explicit `DismissByDedupeKey(deduplicationKey)` removal across active and queued items:

```csharp
using GFramework.Godot.UI;

public static class ToastUsage
{
    public static void NotifySaved(GodotToastStack toasts)
    {
        toasts.Alignment = ToastAlignment.TopRight;
        toasts.MaxQueuedItems = 8;
        toasts.MaxCorridorHeightPx = 280f;
        toasts.ExitHoldDurationSeconds = 0.25;
        toasts.Show(
            text: "Progress saved",
            severity: ToastSeverity.Success,
            durationSeconds: 2.5,
            deduplicationKey: "save.success");
    }
}
```

### Viewport-clamped anchored popover (`GodotAnchoredPopover`) {#anchored-popover}

For skill tooltips, context menus, side-rail panels, or item comparison cards, `GodotAnchoredPopover` extends `PanelContainer`. Set `Placement` to `PopoverPlacement.BelowOrAbove` (default), `AboveOrBelow`, `LeftOrRight` (ideal for right-side rail overlays), or `RightOrLeft`, optionally set per-edge `ViewportInsets` (`SafeAreaInsets`), and optionally assign `AvoidRegistry` (`HudAvoidRectRegistry`, default `null`) to dodge registered persistent HUD regions automatically. Calling `ShowAnchoredTo(anchorControl)` or `ShowAtAnchorRect(rect)` resolves the logical viewport safely (including `SubViewport` isolation and `Window.ContentScaleFactor`), flips along the configured axis, and clamps inside the safe area. Outside wheel scroll does not close the popover by default (`DismissOnOutsideScroll = false`), while `ui_cancel` / `Escape` / gamepad B dismissal (`DismissOnCancel = true`) operates independently of `DismissOnOutsideClick`.

## Hover tooltips, persistent gameplay overlays & StyleBox specs {#tooltips-overlays-styleboxes}

- **Built-in hover tooltips (`GodotTooltipOverlay`)**: Mount `GodotTooltipOverlay` (`Layer = 100`) and register controls with `AttachAutoHover(control, bodyProvider, titleProvider, useRichText)`. The overlay watches `Viewport.GuiGetHoveredControl()` across ancestor chains, inherits the anchor's `Theme` automatically (or uses `OverlayTheme`), supports BBCode `RichTextLabel` bodies (`UseRichTextBody`), removes the forced 240px floor on short tips (`MinWidth = 0f` by default), optionally dodges registered HUD rectangles via `AvoidRegistry` (`HudAvoidRectRegistry`, default `null`), and auto-detaches on `TreeExiting` or handle disposal.
- **Persistent gameplay overlays (`PersistentOverlay` & `GodotUiRoot`)**: Mark long-lived HUD window routes with `UiRouteOptions { Kind = UiRouteKind.Window, PersistentOverlay = true }` (rejected on `UiRouteKind.Page` routes) so they survive gameplay page transitions and default `IUiService.ClearAsync()` until explicitly cleared via `ClearAsync(includePersistentOverlays: true)` or `CloseAsync`. For lightweight non-routed HUD controls, mount directly into `GodotUiRoot.AttachPersistentOverlay(control)` and clear via `ClearPersistentOverlays()` (in-tree controls are hidden and queued for deletion without pre-detaching so shutdown tree teardown cannot leave detached `ObjectDB` leaks; already-detached controls are freed immediately).
- **Extended StyleBox specs & quantized cache (`GodotStyleBoxSpec` / `GodotStyleBoxCache`)**: `GodotStyleBoxSpec` supports `CornerDetail`, `DrawCenter`, and `ExpandMargin*`, while `GodotStyleBoxTextureSpec` (9-slice patch margins, `RegionRect`, axis stretch modes) and `GodotStyleBoxEmptySpec` share bounded FIFO quantized reuse through `GodotStyleBoxCache.GetOrCreate(...)`.
- **Directional focus graph wiring (`GodotFocusHelper`)**: Wire detached or live menus deterministically with `EnableVerticalFocusChain`, `EnableHorizontalFocusChain`, `WireHorizontalTabsAndFooter`, and `WireVerticalActionsAndFooter`, and pair scrollable lists with event-driven `AttachFocusScrollTracking(scrollContainer)` (`Viewport.GuiFocusChanged`, zero per-frame DFS).

## CJK font atlas prewarming & typography coordination {#cjk-typography}

Unify locale fallback chains and accessible text scaling by binding `GodotLocaleFontStack` to `GodotTextScaleCoordinator` (`coordinator.BindFontStack(fontStack)`), which supports arbitrary base pixel sizes (`ResolveSize(int)` / `Apply(control, baseFontSize)` / instance `coordinator.ApplyBaseSize(control, baseFontSize)` updated via `coordinator.SetPreset(...)`, as well as standalone static `GodotTextScaleCoordinator.ApplyBaseSize(control, baseFontSize)` updated via `GodotTextScaleCoordinator.SetGlobalScaleFactor(...)` without leaking freed controls—note that `SetGlobalScaleFactor(...)` only updates statically registered controls, while `coordinator.SetPreset(...)` refreshes its own instance-registered controls and forwards `CurrentScaleFactor` to the global scale), clone-once `LabelSettings` isolation, `ConfirmDialogTitle` / `Window.title_font` synchronization, and tracked `TreeExiting` cleanup.

For CJK-heavy UIs and world-space labels, use `GodotCjkFontAtlasManager` to prevent first-frame glyph rasterization hitches and UI/world oversampling collisions:

```csharp
using GFramework.Godot.Typography;
using Godot;

public static class TypographyAtlasSetup
{
    public static GodotCjkFontAtlasManager SetupCjkPrewarm(FontFile sharedFont, string poContent)
    {
        var (uiFont, worldFont) = GodotCjkFontAtlasManager.CreateIsolatedUiAndWorldFonts(
            sharedFont,
            uiOversampling: 1.5f,
            worldOversampling: 2.0f);

        // Build tabular-numeral and weighted FontVariations without mutating the base FontFile
        var hudCounterFont = GodotCjkFontAtlasManager.CreateOpenTypeVariation(
            uiFont,
            weight: 600f,
            tabularNumerals: true);

        var atlasManager = new GodotCjkFontAtlasManager(defaultGlyphsPerSlice: 16);
        atlasManager.EnqueuePoContent(poContent, fontSize: 16, font: uiFont);
        atlasManager.EnqueueGlyphs("0123456789%+-", fontSize: 18, font: hudCounterFont, includeAscii: true);
        _ = worldFont;
        return atlasManager;
    }
}
```

Drive `atlasManager.StepPrewarmOnIdle(lastFrameDeltaSeconds)` from `_Process` so glyph prewarming only advances during idle frame budget windows, and call `ClearPending()` if you cancel a pending locale queue before re-enqueueing another batch.

## Reduced-motion UI tweens & interaction feedback {#motion-and-feedback}

### Lightweight UI motion (`GodotUiMotion`) {#ui-motion}

Call `GodotUiMotion` **after** a control is inside the scene tree (`_Ready()` or `IGodotUiLifecycle.OpenAsync`):

- `AnimateEntrance(control, reducedMotion)`: Fade + gentle vertical slide (automatically switches to layout-safe scale/fade when `control` is a `Container` child).
- `AnimatePopup(panel, reducedMotion)`: Centered micro-scale + fade popup.
- `StaggerReveal(items, reducedMotion)`: Staggered list or card reveal.
- `PulseHighlight(control, flashColor, baseColor, reducedMotion)`: Brief value-change highlight pulse.
- `CreateUiTween(owner)`: Public low-level factory that configures `TweenPauseMode.Process` and `SetIgnoreTimeScale(true)` so custom UI containers stay animated while paused or slow-mo (does **not** check `GlobalReducedMotion` automatically; custom callers should branch on `GodotUiMotion.GlobalReducedMotion` themselves).
- `AnimateCollapsible(owner, clipHost, content, expand, ref activeTween, reducedMotion)`: Spring-eased collapsible panel expand/collapse; enables `ClipContents` only during transitions and restores original `AnchorRight`/offsets while releasing static clipping at rest. Prefer the native **`GodotCollapsibleContainer`** for new collapsible hosts.
- `CancelAndRestore(control)`: Stop an in-flight tween and cleanly restore resting position, scale, horizontal anchors, and modulate.

Whenever `reducedMotion` or the process-wide **`GodotUiMotion.GlobalReducedMotion`** flag (synced automatically by `GodotAccessibilitySettings`) is `true`, every high-level animation entry (`AnimateEntrance`, `AnimatePopup`, `StaggerReveal`, `PulseHighlight`, `AnimateCollapsible`) skips creating `Tween`s and snaps directly to the crisp resting state—respecting motion-sensitive players and keeping smoke tests deterministic.

### Button scale & surface feedback (`GodotButtonFeedback`) {#button-feedback}

`GodotButtonFeedback.Attach(button, hoverScale: 1.025f, pressedScale: 0.97f, reducedMotion: () => GodotUiMotion.GlobalReducedMotion)` adds hover, focus, and press scaling to any `BaseButton` with centered pivot compensation and automatic reset on disable or tree exit. Repeated calls reuse the existing binding (call `Dispose()` before reconfiguring), or pass `render: (hovered, focused, pressed) => ...` to drive custom visuals without scaling.

- **UI button audio**: To wire hover, keyboard/gamepad `FocusEntered`, and click sounds across an entire UI tree automatically, pair this page with `GodotUiAudioBinder` in [Godot Audio Service: Automatic UI button & focus audio](./audio.md#ui-audio).
- **Theme tokens, typography & readability probing**: Build dark/high-contrast themes in code with `GodotThemeTokens` and `GodotStyleBoxFactory`, add lightweight overlays or reveals with `GodotFpsOverlay`, `GodotSurfaceMotion`, `RichTextMarkup.EscapeBbcode`, and `GodotTypewriterReveal`, and run automated overlap/clipping/WCAG 2.1 contrast audits on live frames with `GodotUiReadabilityProbe` (`GFramework.Godot.Acceptance`, shipped in `GeWuYou.GFramework.Godot.Acceptance`).

## Safe-by-construction UI primitives, dirty slots & modal shell {#safe-ui-primitives}

For code-first Godot C# interfaces, use `Ui.*` factories, `UiDirtyGroup` / `UiDirtySlot<T>`, `UiSubscriptionScope`, and `GodotModalShell`. Every helper returns native Godot `Control` nodes while enforcing scroll safe margins (`UiSafeScroll`), bounded dropdowns (`SafeOptionButton` / `UiFormField`), single-layer `FontFile` variations (`FontRoleFactory`), and 9-slice button state parity (`NineSliceButtonChrome`) at construction time:

```csharp
using GFramework.Godot.UI;
using Godot;

public sealed partial class ExampleModal : Control
{
    private readonly UiDirtyGroup _dirty = new();
    private UiDirtySlot<(int Day, int Hour)> _clockSlot;
    private GodotModalShell? _shell;
    private Label _clockLabel = null!;

    public override void _Ready()
    {
        _clockSlot = _dirty.CreateSlot<(int, int)>();
        _shell = GodotModalShell.Build(this, new GodotModalShellSpec(
            CardVariation: new StringName("PanelElevated"),
            PreferredSize: new Vector2(680f, 520f),
            ShowBackdropScrim: true,
            DismissOnCancel: true),
            onDismissRequested: CloseModal);

        var root = Ui.VBox(new StringName("VBoxStandard"), expandFill: true).AddTo(_shell.Card);
        var scroll = Ui.SafeScroll(new StringName("SettingsPageMargin"), out var body).AddTo(root);
        _clockLabel = Ui.TabularLabel(sampleTextForMinWidth: "99:59").AddTo(body);
        _shell.Scope.AddAction(() => _dirty.InvalidateAll());
        _ = scroll;
    }

    public void OpenModal()
    {
        Visible = true;
        _shell?.OnOpen();
    }

    public void CloseModal()
    {
        _shell?.OnClose();
        Visible = false; // Or call context.CloseAsync(...) / QueueFree() depending on modal lifecycle.
    }

    public void RefreshClock(int day, int hour)
    {
        if (_clockSlot.Update((day, hour)))
        {
            _clockLabel.Text = $"{day:D2}:{hour:D2}";
        }
    }

    public override void _ExitTree()
    {
        // Call OnClose() when closing a retained modal; call _shell.Dispose() on permanent teardown.
        // GodotModalShell.Scope uses BindToTreeLifecycle to detach on TreeExiting and re-arm on TreeEntered.
        _shell?.OnClose();
        base._ExitTree();
    }
}
```

- **Close & dispose ownership**: Pair `GodotModalShell.OnOpen()` and `OnClose()` to capture/restore focus and push/remove only the `UiModalStackCoordinator` entry owned by that shell. Call `_shell.Dispose()` on permanent teardown of one-shot views; retained modals only need `OnClose()` because `UiSubscriptionScope.BindToTreeLifecycle` detaches on `TreeExiting` and rebinds on `TreeEntered`.
- **Zero-allocation HUD updates**: Keep pure C# deterministic simulation models free of `BindableProperty<T>`; push snapshot tuples into `UiDirtySlot<T>.Update(...)` and call `_dirty.InvalidateAll()` once on locale or text-scale changes.
- **Composable settings & slow-state bindings**: Use `GodotSettingsModal` (backed by `GodotModalShell`, `SegmentedChoiceBar`, `InlineConfirmButtonController`, `GodotRebindRowGroup` for mutually exclusive rebind listening, `IGameSettingsSection<TDraft>.ResetTransientState` for tab-switch/reopen cleanup, `SettingsShellCloseCoordinator`, and `SettingsShellOperationTracker`) for multi-tab settings screens without writing modal shell boilerplate. Opt into `ShowHeaderCloseButton`, `ShowStatusBanner` (`SetStatusMessage` / `ClearStatusMessage`), and `EnableShoulderTabSwitch` (guarded automatically against open `OptionButton` popups and active rebind listening) via `GodotSettingsModalSpec`, and pass source-generated `StringName` theme variations directly into `SettingsRowFactoryOptions`, `GodotConfirmDialogOptions`, and `GodotRebindRowOptions` via `*VariationName` properties or `WithThemeVariations(...)` (subtitle columns skip the hardcoded `separation=2` override when `LabelColumnVariation` or `LabelColumnVariationName` is configured). For slow meta/settings state, chain `scope.Bind(...)`, `scope.BindSelected(store, selector, ...)`, `scope.BindTwoWay(...)`, and `scope.BindLocalizedText(...)` on `UiSubscriptionScope`, or connect native Godot signals with `node.Signal(...).ToDisposable(...)`. When `GodotUiView` or `RegisterGodotScene` owns a control, teardown uses `QueueFree()` while inside the tree and `Free()` when detached so off-tree controls do not leak.
- **Craft widgets & Acceptance audits**: Use the native `GodotCollapsibleContainer` (transient-only clipping, native `_GetMinimumSize()` at expanded rest, automatic `GodotTextScaleCoordinator.GlobalScaleFactorChanged` re-measure, and optional `BindLocalization`), `CollapsibleSectionDrawer.Create(...)` (backed by `GodotCollapsibleContainer`, with `ContentHost`, `RefreshLayout()`, and `BindLocalization(...)`), `HoverCardHost` + `HudAvoidRectRegistry`, `GodotUiMotionTokens`, `GodotUiLayoutMeasure.ResolveEffectiveViewportHeightPx`, and `GodotFocusHelper.WireFocusRow` / `WireFocusColumn` / `WireTabPageBridge` for responsive craft controls, and run `UiBorderAuditProbe` (including stationary `ClipContents` overflow auditing via `CheckStationaryClipOverflow` / `InspectStationaryClipOverflow`, enabled in `CreateStrict()`), `ModalTightnessAudit`, and `FormWidthAudit` from `GFramework.Godot.Acceptance` inside smoke checks.

## Modal stack coordination, pooled lists & docked HUD avoidance {#modal-stack-lists-docking}

- **Priority, exclusivity, debounce & focus-root modal stack (`UiModalStackCoordinator`)**: Configure `UiModalEntry` with `Priority` (higher priority stays on top; ties stay LIFO), `ExclusivityGroup` (auto-dismissing same-group modals on `Push`, or call `PushExclusive(entry, group)` for group/global exclusivity), `ConfirmDebounceMs` (`IsInputDebounced(modalId)`), and `FocusRootResolver` (`coordinator.ResolveActiveFocusRoot`, pluggable directly into `GodotUiInputBridgeOptions.FocusRootResolver`).
- **Incremental pooled lists & filter/pagination (`UiListDiffPlanner<TKey>`, `CollectionFilterPaginator<T>`, `UiPooledList<TKey, TItem, TRow>`)**: Use pure C# `CollectionFilterPaginator<T>` to filter and clamp page indices cleanly, and feed the current page slice into `UiPooledList<TKey, TItem, TRow>.Sync(items)` backed by `UiListDiffPlanner<TKey>` (LIS-based minimal reorders) so Godot rows are reused and pooled instead of repeatedly `QueueFree()`'d and rebuilt.
- **Docked inspector cards (`DockedCardLayoutSolver` & `GodotDockedInspectorCard`)**: Compute safe-area docked placement around corners, edges, or a `TargetAnchorRect` using pure C# `DockedCardLayoutSolver`, and mount `GodotDockedInspectorCard` with an optional `HudAvoidRectRegistry` so persistent side/corner inspector cards avoid minimaps and HUD bars deterministically.

## Common pitfalls {#pitfalls}

1. **Mounting `GodotUiInputBridge` without assigning `Service` or `RunAction`**: `_UnhandledInput` returns early if either property is `null`, so pressing Escape appears dead. Always set both `Service` and an exception-observing `RunAction` when attaching the bridge.
2. **Calling both `BindLabel(label, ...)` and `BindCustom(label, ...)` on the same `GodotLocalizedControlBinder`**: Bindings are keyed by object reference, so a second bind on `label` replaces the first. Use a distinct key object (e.g., `new object()`) as `target` for the tooltip binding and guard it with `isAlive: () => IsInstanceValid(label)`.
3. **Running `GodotUiReadabilityProbe` mid-fade**: Capturing frames while `GodotUiMotion` is still fading in causes false empty-screen or low-contrast failures. Set `GodotUiMotion.GlobalReducedMotion = true` and wait 1–2 frames before inspecting.
4. **Enabling all four safe-area edges on a partial-screen panel**: If a `GodotSafeAreaContainer` only hugs the top bar, set `ApplyBottom = false` so the bottom gesture bar inset does not add phantom padding inside an upper panel.

## Where to go next {#next-steps}

<NextStepCards :columns="2" :items='[
  { "title": "Mount Godot UI", "description": "Review GodotUiRoot, RegisterGodotScene, IGodotUiLifecycle, and page subscription cleanup.", "href": "/godot/ui", "badge": "UI Architecture" },
  { "title": "Godot Audio Service & Procedural SFX", "description": "Attach hover, FocusEntered, and click cues across UI trees with GodotUiAudioBinder.", "href": "/godot/audio", "badge": "UI Audio" },
  { "title": "Adapt Godot InputMap", "description": "Support player key rebinding, conflict checks, and InputMap persistence.", "href": "/godot/input", "badge": "InputMap" },
  { "title": "Apply Godot Settings & Localization", "description": "Connect GodotAccessibilitySettings and live locale switching to your settings screen.", "href": "/godot/setting", "badge": "Settings" }
]' />
