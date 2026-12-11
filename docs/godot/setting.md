---
title: "Apply Godot settings"
description: "Apply audio, graphics, and language preferences on the engine thread."
---

# Apply Godot settings {#overview}

Create a [settings model](../game/setting.md) and a location provider. Use the host dispatcher when creating the model and `SettingsSystem`. Register `GodotAudioSettings`, `GodotGraphicsSettings`, `GodotLocalizationSettings`, or `GodotInputBindingsSettings` as needed.

Wait for the model to load before applying values to the engine. Update the data from settings UI and save when the player confirms. Verify the audio buses, window configuration, input bindings, and localization service used by the project.

- `GodotAudioSettings` accepts an optional `ILogger<GodotAudioSettings>` and supports per-bus gain offsets (`MasterBaseDb`, `BgmBaseDb`, `SfxBaseDb`), multi-bus SFX targets (`AudioBusMap.SfxTargets` using `AudioBusTarget(Name, BaseDb)`), and configurable silence thresholds (`SilentDb`, `SilenceLinearThreshold`).
- `GodotGraphicsSettings` skips native window mutations under headless runtimes and embedded editor windows, preserves windowed geometry when entering fullscreen, restores it when returning to windowed mode at the same resolution, clamps oversized centered positions to non-negative screen coordinates, and supports optional UI content-scaling and post-apply callbacks through `GodotGraphicsSettingsOptions`.
- `GodotInputBindingsSettings` bridges `InputBindingsSettings` to an `IInputBindingStore` (`GodotInputBindingStore`), applying saved overrides in `ApplyAsync` and capturing rebind diffs back to the model via `SyncFromStore()`.
- The default `LocalizationMap` accepts both display names (`简体中文`, `English`) and canonical locale codes (such as `zh_CN`, `zh-CN`, `en`, and `en_US`).

See the [pause and settings example](../tutorials/godot-complete-project.md#pause-settings).

## Persist and synchronize input rebindings

Share a single `GodotInputBindingStore` instance in your composition root, register `GodotInputBindingsSettings` with the settings model, initialize and apply settings on startup, and call `SyncFromStore()` before saving after a player rebinds a key:

```csharp
var inputStore = new GodotInputBindingStore(new InputRebindOptions
{
    AllowedActions = ["move_left", "move_right"],
});

var inputApplicator = new GodotInputBindingsSettings(model, inputStore);
model.RegisterApplicator(inputApplicator);

var settings = new SettingsSystem(model, dispatcher: dispatcher);
await model.InitializeAsync(cancellationToken);
await settings.ApplyAllAsync(cancellationToken);

// After the player rebinds an action, sync overrides back to the model and save
var keyQ = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:81", "Q");
var result = inputStore.TrySetPrimaryBinding("move_left", keyQ);
if (result.Changed)
{
    inputApplicator.SyncFromStore();
    await settings.RequestSaveAsync(cancellationToken);
    await settings.FlushAsync(cancellationToken);
}
```
