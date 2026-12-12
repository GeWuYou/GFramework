---
title: "Apply Godot settings"
description: "Apply audio, graphics, and language preferences on the engine thread."
---

# Apply Godot settings {#overview}

Create a [settings model](../game/setting.md) and a location provider. Use the host dispatcher when creating the model and `SettingsSystem`. Register `GodotAudioSettings`, `GodotGraphicsSettings`, `GodotLocalizationSettings`, or `GodotInputBindingsSettings` as needed.

Wait for the model to load before applying values to the engine. Update the data from settings UI and save when the player confirms. Verify the audio buses, window configuration, input bindings, and localization service used by the project.

- `GodotAudioSettings` accepts an optional `ILogger<GodotAudioSettings>` and supports per-bus gain offsets (`MasterBaseDb`, `BgmBaseDb`, `SfxBaseDb`), multi-bus SFX targets (`AudioBusMap.SfxTargets` using `AudioBusTarget(Name, BaseDb)`), and configurable silence thresholds (`SilentDb`, `SilenceLinearThreshold`).
- `GodotGraphicsSettings` skips native window mutations under headless runtimes, embedded windows, or `SkipWindowGeometry`, and skips window mode/geometry calls whenever no active screens are reported (`screenCount <= 0`). It supports three-state `WindowDisplayMode` (`Windowed`, `BorderlessFullscreen` mapped directly to Godot 4's native `Fullscreen`, and `ExclusiveFullscreen`), idempotent windowed geometry updates, clearing the `Borderless` flag only when currently enabled, optional `VSync`/`MaxFps`, safe usable-rect centering with optional `ClampWindowSizeToUsableRect`, and `GodotGraphicsSettingsOptions` for `TargetWindow`, UI content scaling (`ContentScaleFactor`), and post-apply callbacks.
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

## Runtime localization and audio service wiring

- **`GodotLocalizationService`**: create the service in your composition root and pass it to `GodotLocalizationSettings(model, localizationMap, localization)` so applying settings updates `TranslationServer`, `.NET` `CultureInfo`, and `LocaleChanged` together while supporting `LocalizedMessage` formatting.

```csharp
var localizationMap = new LocalizationMap();
var localization = new GodotLocalizationService(new GodotLocalizationOptions
{
    DefaultLocale = "zh_CN",
    LocalizationMap = localizationMap,
});
localization.SetLocale(localization.CurrentLocale);
model.RegisterApplicator(new GodotLocalizationSettings(model, localizationMap, localization));
```

- **`GodotAudioService` and `GodotUiAudioBinder`**: attach `GodotAudioService` to your root host for grouped SFX voice pools (per-cue throttling, priority preemption, pitch jitter), equal-power dual-voice BGM crossfades, and ambient beds, and wire UI buttons idempotently with `GodotUiAudioBinder.AttachTree(rootControl, audio)`.

## Sound and settings

GodotSettings.CreateModel registers only selected applicators. AudioBusMap.BgmTargets and SfxTargets can drive multiple buses with independent gain offsets. ProceduralAudio generates mono PCM16 streams on the Godot thread. Release the streams after playback and all users have stopped.
