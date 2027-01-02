---
title: "Adapt Godot InputMap"
description: "Rebind, swap, reset, track active devices, and persist Godot InputMap actions with GodotInputBindingStore."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotInputBindingStore", "InputRebindOptions", "InputBindingDescriptor", "InputBindingKind", "GodotInputBindingsSettings", "GodotKeyFormatting", "GodotKeyboardBinding", "GodotImeKeyHelper", "GodotInputActionLabelCache", "GodotInputPromptFormatter", "GodotLocalizedControlBinder", "UiReactiveBindingExtensions"]
difficulty: "intermediate"
---

# Adapt Godot InputMap {#overview}

`GodotInputBindingStore` adapts Godot's global `InputMap` and `InputEvent` types to GFramework's `IInputBindingStore` and `IInputDeviceTracker` contracts. Define your default actions in `project.godot`, then use `GodotInputBindingStore` (optionally scoped by `InputRebindOptions`) to inspect, rebind, swap conflicts, import/merge snapshots, reset defaults, and track whether the player last used keyboard/mouse or a gamepad.

## Persist and Restore Rebindings

- **Scope & reserved keys**: Construct `GodotInputBindingStore(new InputRebindOptions { AllowedActions = ..., ReservedBindings = ... })` on the Godot main thread **after** default actions are registered in `InputMap`.
- **Settings persistence**: Register `GodotInputBindingsSettings` with your `SettingsModel` to persist only non-default overrides. After a successful `TrySetPrimaryBinding(...)`, call `SyncFromStore()` and save through `SettingsSystem` (see [Apply Godot settings](./setting.md#input-rebind-persistence)).
- **Snapshots & resets**: Use `ExportSnapshot()`, `ImportSnapshot(...)` (full table replace), `MergeSnapshot(...)` (targeted update of included actions), `ResetAction(actionName)`, and `ResetAll()` to restore defaults.
- **Active device tracking**: Forward raw input events to `UpdateDeviceFromInput(inputEvent)` to keep `CurrentDevice` (`InputDeviceContext`) accurate for dynamic button prompts.

## Keyboard Encoding & Exact Chord Matching

Keyboard snapshots preserve the configured logical key, physical key with `KeyLocation`, or key label together with required modifier masks (`GodotKeyboardBinding`):
- Display `InputBindingDescriptor.DisplayName` (or `GodotKeyFormatting.FormatKey` for compact keycap labels) in your UI, and store `InputBindingDescriptor.Code` as an opaque value.
- Existing plain keyboard codes remain readable as logical bindings for backward compatibility.
- To distinguish an unmodified key press from a modifier chord (for example `R` vs `Ctrl+R`), pass `exactMatch: true` to `InputEvent.IsActionPressed(action, exactMatch: true)`.
- Use `GodotInputBindingStore.PhysicalKey(key, location)`, `TryGetPhysicalKey(...)`, and `TryGetKey(...)` for explicit physical-key bindings. To keep logical key labels while adding IME `Keycode == Key.None` physical fallback on standard layouts, enable `GodotInputRebindOptions.AppendPhysicalKeyFallbackForLogicalKeys = true` (writes companion `Keycode = Key.None, PhysicalKeycode = key` events and folds them on read so single-slot mode and `ExportOverrides()` stay duplicate-free; note that the companion uses the logical keycode directly, so prefer explicit `PhysicalKey(...)` when layout-independent fixed positions on non-QWERTY layouts are required). If your project does not apply bindings through `GodotInputBindingsSettings.ApplyAsync()`, call `store.EnsurePhysicalKeyFallbacks()` once after registering default actions and constructing `GodotInputBindingStore`.
- When leaving text-input modals or entering gameplay, call `GodotImeKeyHelper.SanitizeGameplayInputAndFocus(context, actionsToRelease)` to release GUI focus, deactivate window IME on non-headless backends (`TryDeactivateWindowIme()`), and release held actions; `GodotFocusHelper.RestoreFocusOrFallback(...)` also deactivates window IME whenever focus leaves text-input controls.
- Use `GodotKeyFormatting.IsModifierKey` and `GodotKeyFormatting.IsStandardSystemKey` when filtering candidate keys during interactive key capture; use `GodotKeyFormatting.FormatKeyCombo` and `GodotKeyFormatting.FormatMouseButton` for chord and mouse button labels; use `GodotImeKeyHelper` to detect IME composition key events and prevent stray shortcut triggers while typing.
- Use `GodotInputActionLabelCache` to subscribe to `IInputBindingStore.BindingsChanged` and serve formatted primary keycap labels in O(1) on hot UI paths; configure `InputRebindOptions.AllowedDeviceKinds` when an action should accept only keyboard/mouse or gamepad bindings.

To avoid hand-typing action names as string literals, generate `InputActions` constants with the [Godot project metadata generator](../source-generators/godot-project-generator.md). Route semantic UI actions such as confirm and cancel through [Godot UI input dispatch](./ui.md#navigation).

## Single-Binding Shortcut Mode {#single-binding-mode}

Actions that should only ever hold a single shortcut key can enable `InputRebindOptions.SingleBindingPerAction`.

By default, rebinding keeps secondary bindings intact. When `SingleBindingPerAction` is `true`:
- Both the target action and any action swapped due to a conflict retain only their new primary binding.
- Applying override diffs writes only a single key per affected action, and exporting overrides captures removals of secondary bindings.
- Snapshot imports (`ImportSnapshot` / `MergeSnapshot`) and resets still apply their exact contents.
- If a swap leaves an action with no remaining binding, the store records an explicit clear using `InputBindingKind.Unbound`. This marker exists solely for override diff round-tripping and cannot be assigned directly as a new binding.

::: warning Scope Single-Binding Mode with `AllowedActions`
Always pair `SingleBindingPerAction = true` with an explicit `AllowedActions` list so single-key rebinding never strips gamepad or mouse bindings from unrelated gameplay actions.
:::

```csharp
using GFramework.Game.Abstractions.Input;
using GFramework.Godot.Input;
using Godot;

var bindings = new GodotInputBindingStore(new InputRebindOptions
{
    AllowedActions = ["map", "inventory"],
    SingleBindingPerAction = true,
});

var result = bindings.TrySetPrimaryBinding("map", GodotInputBindingStore.LogicalKey(Key.M));
if (result.Changed)
{
    // Persist overrides via GodotInputBindingsSettings.SyncFromStore()
}
```

### Legacy Single-Key Migration & Settings Preview

- **Initializing from legacy files**: Create `GodotInputBindingStore` on the Godot main thread after default actions exist. Validate integer key codes from legacy config files against valid `Key` enum values and reserved keys, convert with `GodotInputBindingStore.LogicalKey(key)`, and apply them in original order via `TrySetPrimaryBinding` so conflicts resolve deterministically.
- **Preview before applying**: When a settings screen needs live preview with Cancel/Discard support, construct a temporary `InputBindingStore` from `bindings.ExportSnapshot()`, let the user edit that copy, and apply confirmed changes back to the live `GodotInputBindingStore` using `MergeSnapshot(...)` so only managed actions update.
- **Lossless single-key writeback**: Before writing a binding back to a legacy single-key format, check `GodotInputBindingStore.TryGetLogicalKey(descriptor, out var key)`. Physical keys, key labels, key locations, or modifier chords return `false` and must be stored using the full `InputBindingDescriptor`.

## Gamepad Polling, Device Hysteresis & Dynamic Action Tokens {#gamepad-hysteresis-and-scoped-bindings}

- **Zero-allocation 4-pad polling**: Use `GodotGamepadInputHelper` (`ReadStrongestStick`, `ReadStrongestStickOctant`, `IsJoyButtonHeld`, `PollLeftTrigger` / `PollRightTrigger`) to poll fixed pad slots `0..3` without calling `Input.GetConnectedJoypads()` each frame. Pure-C# radial deadzone/power-curve shaping, 45° octant quantization, and `0.55f`/`0.30f` trigger edge hysteresis are available in `GamepadStickMath` (`GFramework.Gameplay.Common.Input`).
- **Device-switch hysteresis & hot-plug family tracking**: Forward input events to `GodotInputDeviceHysteresisTracker` (or `GodotInputBindingStore.UpdateDeviceFromInputWithHysteresis`) and call `AttachJoyConnectionChanged()` so small mouse bumps (`< 144px²`) or stick drift (`< 0.35f`) never cause prompt flicker, and hot-plugging Xbox/Steam Deck, PlayStation, or Nintendo controllers updates `ActiveControllerFamily` and `CurrentDevice` cleanly.
- **Secondary-key conflict swap & scoped protection**: Use `RebindWithConflictSwap(actionName, binding, slotIndex)` to swap primary or secondary bindings without leaving duplicates, persist full multi-slot diffs with `ExportAllSlotOverrides()` / `ApplyAllSlotOverrides(...)`, and wrap game-scoped merges/overrides in `ScopedInputBindingsApplicator` so built-in `ui_*` actions such as `ui_accept` are never touched.
- **Dynamic `%ACTION%` localized prompts**: Format cross-platform button prompts with `GodotGamepadGlyphFormatting` and compact keycap/mouse helpers (`FormatKeyCompact`, `FormatMouseButtonCompact`), and substitute `%action_name%` placeholders in localized strings via `GodotInputActionLabelCache.SubstituteActionTokens(...)`:

```csharp
using GFramework.Game.Abstractions.Input;
using GFramework.Godot.Input;

using var trackerSub = inputStore.AttachJoyConnectionChanged();
using var labelCache = new GodotInputActionLabelCache(inputStore, localization);

// Inside _Input(InputEvent @event):
inputStore.UpdateDeviceFromInputWithHysteresis(@event);

// Render localized prompt for the currently active device & controller family:
var prompt = labelCache.SubstituteActionTokens(
    localization.Get("hud.prompt.interact"), // e.g. "Press %interact% to open"
    inputStore.CurrentDevice.DeviceKind,
    inputStore.ActiveControllerFamily,
    compact: true);
```

- **Cross-device `{action:<name>}` prompt formatting & live localized controls**: Bridge `InputMap` or `IInputBindingStore` + `GodotInputDeviceHysteresisTracker` to the headless `InputPromptTokenExpander` via `GodotInputPromptFormatter` (`FormatInputEvent`, `FormatBinding`, `FormatAction`, `ExpandPrompt`) to format `InputEventKey`, `InputEventMouseButton`, `InputEventJoypadButton`, and `InputEventJoypadMotion` consistently across keyboard, Xbox, PlayStation, and Nintendo styles. Pair with `GodotLocalizedControlBinder` (`Func<string>` dynamic key/text overloads with automatic `TreeExited` suspend and idempotent `TreeEntered` re-subscribe + refresh) or `UiReactiveBindingExtensions.BindLocalizedText` (including `RichTextLabel` and `Func<object?[]>` dynamic formatting arguments) so prompts stay synchronized across locale switches and retained view re-entry.

## Key APIs & Contracts

| Type | Namespace | Threading | Responsibility |
| --- | --- | --- | --- |
| `GodotInputBindingStore` | `GFramework.Godot.Input` | Godot main thread | Adapts `InputMap` to `IInputBindingStore` and `IInputDeviceTracker`; fires `BindingsChanged`. |
| `GodotInputBindingsSettings` | `GFramework.Godot.Setting` | Godot main thread | Bridges `InputBindingsSettings` in `SettingsModel` to `IInputBindingStore` via `ApplyAsync` and `SyncFromStore()`. |
| `GodotKeyboardBinding` | `GFramework.Godot.Input` | Pure managed | Encodes/parses logical, physical (+ location), and label keys with modifier masks. |
| `GodotKeyFormatting` | `GFramework.Godot.Input` | Pure managed | Compact keycap, chord, and mouse formatting (`FormatKey`, `FormatKeyCombo`, `FormatMouseButton`) and modifier/system-key checks. |
| `GodotImeKeyHelper` | `GFramework.Godot.Input` | Pure managed | Detects IME composition key events so shortcuts do not misfire during text input. |
| `GodotInputActionLabelCache` | `GFramework.Godot.Input` | Pure managed | Caches formatted primary action labels and invalidates automatically on `BindingsChanged`. |
| `GodotInputPromptFormatter` | `GFramework.Godot.Input` | Godot main thread (live `InputMap` / `GodotInputBindingStore`) / Pure managed (in-memory `InputBindingStore`) | Bridges `InputMap`, `GodotInputBindingStore`, or `IInputBindingStore` and device trackers to `InputPromptTokenExpander` across keyboard, Xbox, PlayStation, and Nintendo styles. |

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Apply Godot Settings", "description": "Persist rebindings with GodotInputBindingsSettings alongside audio, graphics, and locale.", "href": "/godot/setting", "badge": "Settings" },
  { "title": "Mount Godot UI", "description": "Dispatch semantic cancel and navigation actions with GodotUiInputBridge.", "href": "/godot/ui", "badge": "UI" },
  { "title": "Godot Project Metadata Generator", "description": "Generate strongly typed InputActions constants from project.godot.", "href": "/source-generators/godot-project-generator", "badge": "Generator" },
  { "title": "Run the Godot Runtime Sample", "description": "Test live keybinding changes, saving, and restart recovery.", "href": "/godot/runtime-sample", "badge": "Sample" }
]' />
