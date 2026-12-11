---
title: "Adapt Godot InputMap"
description: "Rebind, reset, and persist native actions."
---

# Adapt Godot InputMap {#overview}

Define default actions in `project.godot`. Read and update `InputMap` through `GodotInputBindingStore` (with optional `InputRebindOptions` to restrict allowed actions and reject reserved keys). To persist non-default primary overrides inside `SettingsModel`, register `GodotInputBindingsSettings`, call `SyncFromStore()` after `TrySetPrimaryBinding(...)`, and save through `SettingsSystem`. Import full snapshots with `ImportSnapshot` or `MergeSnapshot`, and use reset operations to restore defaults.

Keyboard snapshots preserve the configured logical key, physical key with location, or key label, together with the required modifiers. Show `InputBindingDescriptor.DisplayName` in the UI and store the descriptor's `Code` as an opaque value. Existing plain keyboard codes remain readable as logical bindings. To distinguish an unmodified key from a chord, pass `exactMatch: true` to `InputEvent.IsActionPressed`.

Generate `InputActions` with the [project metadata generator](../source-generators/godot-project-generator.md) for named constants. Map actions such as open menu, confirm, and cancel to [UI input dispatch](../godot/ui.md).
