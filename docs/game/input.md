---
title: "Input bindings and UI actions"
description: "Persist rebindable actions and translate input into semantic UI actions."
---

# Input bindings and UI actions {#overview}

Use `InputBindingDescriptor` to describe a device and input code. Use `IInputBindingStore` to query bindings, rebind actions, apply incremental overrides, or restore defaults. Configure `InputRebindOptions` to restrict rebinding and conflict swapping to `AllowedActions` and reject reserved keys via `IsReserved`.

Call `TrySetPrimaryBinding` to receive an `InputRebindResult` indicating whether bindings changed and which action was swapped. Use `MergeSnapshot` for non-destructive partial updates, and `ExportOverrides` / `ApplyOverrides` together with `InputBindingsSettings` to persist only player overrides without clearing unlisted or newly added actions. Subscribe to `BindingsChanged` to refresh HUD shortcut hints.

Map logical actions to `UiInputAction` values such as confirm and cancel. Send mapped actions to the UI with `IUiInputDispatcher`. For Godot, see the [InputMap adapter](../godot/input.md).
