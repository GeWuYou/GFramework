---
title: "Input bindings and UI actions"
description: "Store rebindable player actions with conflict swapping, persist delta overrides cleanly, and dispatch semantic UI actions."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 10"
key_apis: ["InputBindingStore", "IInputBindingStore", "InputBindingDescriptor", "InputBindingSnapshot", "InputRebindOptions", "InputRebindResult", "InputBindingsSettings", "InputPromptTokenExpander", "InputPromptTokenOptions", "UiInputAction", "IUiInputActionMap", "IUiInputDispatcher"]
difficulty: "intermediate"
---

# Input bindings and UI actions {#overview}

GFramework's input layer separates **logical action bindings** from engine-specific key codes and event loops. Gameplay and settings UI interact exclusively with `InputBindingDescriptor`, `IInputBindingStore`, and `UiInputAction`, while engine adapters (such as [Godot InputMap integration](../godot/input.md)) translate between native events and these neutral descriptors.

## Core binding workflow

1. **Describe inputs neutrally**: Construct an `InputBindingDescriptor(InputDeviceKind, InputBindingKind, code, displayName, axisDirection?)` for each keyboard key, mouse button, or gamepad button/axis.
2. **Initialize `InputBindingStore`**: Supply a default `InputBindingSnapshot` and an optional `InputRebindOptions`:
   - `AllowedActions`: Whitelist of actions permitted to be rebound, swapped on conflict, or included in override export/import (protecting built-in engine or debug actions).
   - `IsReserved`: Predicate rejecting reserved bindings (such as `Escape` or standalone modifier keys) without mutating existing bindings.
   - `SingleBindingPerAction`: When `true`, rebinding or applying overrides retains a single primary binding per action; default `false` preserves secondary bindings.
3. **Rebind with structured feedback**: Call `TrySetPrimaryBinding(actionName, newBinding, swapIfTaken: true)` to receive an `InputRebindResult` reporting `Changed`, `SwappedActionName`, `PreviousBinding`, and `NewBinding`.
4. **Refresh HUD prompts**: Subscribe to `IInputBindingStore.BindingsChanged` to update on-screen shortcut prompts whenever bindings actually change.

```csharp
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;

var defaults = new InputBindingSnapshot(
[
    new InputActionBinding("move_up",
        [new InputBindingDescriptor(InputDeviceKind.Keyboard, InputBindingKind.Key, "KeyW", "W")]),
    new InputActionBinding("jump",
        [new InputBindingDescriptor(InputDeviceKind.Keyboard, InputBindingKind.Key, "Space", "Space")])
]);

var options = new InputRebindOptions
{
    AllowedActions = ["move_up", "jump"],
    IsReserved = static b => b.Code is "Escape",
    SingleBindingPerAction = true
};

IInputBindingStore store = new InputBindingStore(defaults, options);
store.BindingsChanged += (_, _) => RefreshHudPrompts(store);

var result = store.TrySetPrimaryBinding(
    "jump",
    new InputBindingDescriptor(InputDeviceKind.Keyboard, InputBindingKind.Key, "KeyW", "W"),
    swapIfTaken: true);

// result.Changed == true, result.SwappedActionName == "move_up"
```

## Persisting overrides without breaking updates

Avoid serializing the entire `ExportSnapshot()` into player settings if future game patches will add new actions or adjust defaults for untouched actions:

| Method | Behavior | When to use |
| --- | --- | --- |
| `ExportOverrides()` / `ApplyOverrides(overrides)` | Persists only primary bindings that differ from defaults (using `InputBindingKind.Unbound` for explicitly cleared actions); resets scoped actions to defaults before applying overrides while leaving out-of-scope actions untouched | Recommended for persisting player keybinds into `InputBindingsSettings` |
| `MergeSnapshot(snapshot)` | Non-destructively merges only the actions present in `snapshot`, keeping unlisted existing actions intact | Partial runtime updates or preset imports |
| `ImportSnapshot(snapshot)` | Replaces the full binding set with `snapshot` | Full profile reset or deterministic test setup |
| `ResetAction(name)` / `ResetAll()` | Restores one action or all actions back to the constructor defaults | "Restore defaults" buttons in settings UI |

## Expanding `{action:<name>}` Prompt Tokens {#prompt-token-expander}

Use `InputPromptTokenExpander` (`GFramework.Game.Input`) to expand `{action:<name>}` placeholders inside localized prompt strings with zero engine dependencies, zero reflection, and zero regex allocations:

- **Configurable syntax & rich-text decoration**: Customize `OpenDelimiter`, `CloseDelimiter`, `TokenPrefix`, `PrefixCaseSensitive`, `PromptDecorator` (for BBCode or keycap badge wrapping), and `UnknownActionFallback` / `UnknownActionFallbackFactory` via `InputPromptTokenOptions`.
- **Safe escaping & nesting**: Supports <code v-pre>{{...}}</code> doubled delimiters and `\{...}` backslash escaping, preserves standard `{0}` composite format holes untouched, safely skips malformed outer tokens around nested inner tokens, and falls back without throwing for unknown actions.
- **Direct store + device integration**: Call `Expand(template, bindingStore, deviceTracker)` to resolve bindings for the active `InputDeviceKind` automatically.

## Mapping logical actions to UI actions

Map logical input actions to semantic `UiInputAction` values (such as confirm, cancel, navigate up/down/left/right) via `IUiInputActionMap` / `UiInputActionMap`, and route them to the active UI stack using `IUiInputDispatcher` / `UiInputDispatcher`. This lets pages and modal dialogs react identically to keyboard and gamepad navigation without coupling views to physical keys.

::: warning Single-threaded ownership
`InputBindingStore` uses plain in-memory collections without internal locks. Access it from your host input/UI thread or a serialized configuration phase, and coordinate external locking if background threads ever inspect it.
:::

## Key APIs and contracts

| Type | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `InputBindingDescriptor` | `GFramework.Game.Abstractions.Input` | Engine-neutral device, binding kind, physical code, display label, and optional axis direction | Immutable exchange value |
| `InputBindingStore` | `GFramework.Game.Input` | Default `IInputBindingStore` with scoped rebinding, conflict swapping, delta overrides, and `BindingsChanged` | Not thread-safe; access on host input/UI thread |
| `InputRebindOptions` | `GFramework.Game.Abstractions.Input` | Restricts `AllowedActions`, `IsReserved`, and `SingleBindingPerAction` | Captured at `InputBindingStore` construction |
| `InputRebindResult` | `GFramework.Game.Abstractions.Input` | Reports `Changed`, `ActionName`, `SwappedActionName`, `PreviousBinding`, `NewBinding` | Returned by `TrySetPrimaryBinding` |
| `InputPromptTokenExpander` | `GFramework.Game.Input` | Zero-regex, reflection-free `{action:<name>}` token expander with escaping, fallback, and rich-text decoration | Stateless & thread-safe once constructed |
| `IUiInputDispatcher` | `GFramework.Game.Abstractions.Input` | Dispatches semantic `UiInputAction` events into `IUiService` | Bridges input adapters to UI navigation |

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "Godot InputMap adapter", "description": "Sync IInputBindingStore with Godot InputMap and forward device prompts.", "href": "/godot/input", "badge": "Godot"},
  {"title": "Player settings", "description": "Save ExportOverrides() inside InputBindingsSettings through SettingsModel.", "href": "/game/setting", "badge": "Settings"},
  {"title": "UI routes and dialogs", "description": "Handle semantic UI actions and world-input blocking via UiService.", "href": "/game/ui", "badge": "UI"}
]' />
