---
title: "Apply Godot settings"
description: "Apply audio, graphics, and language preferences on the engine thread."
---

# Apply Godot settings {#overview}

Create a [settings model](../game/setting.md) and a location provider. Use the host dispatcher when creating the model and `SettingsSystem`. Register `GodotAudioSettings`, `GodotGraphicsSettings`, `GodotLocalizationSettings`, or `GodotInputBindingsSettings` as needed.

Wait for the model to load before applying values to the engine. Update the data from settings UI and save when the player confirms. Verify the audio buses, window configuration, input bindings, and localization service used by the project.

- `GodotAudioSettings` accepts an optional `ILogger<GodotAudioSettings>` and supports per-bus gain offsets (`MasterBaseDb`, `BgmBaseDb`, `SfxBaseDb`), multi-bus SFX targets (`AudioBusMap.SfxTargets` using `AudioBusTarget(Name, BaseDb)`), and configurable silence thresholds (`SilentDb`, `SilenceLinearThreshold`).
- `GodotGraphicsSettings` skips window mode and geometry mutations under headless runtimes or embedded windows (embedded windows can opt into `ContentScaleFactor` and `OnApplied` via `ApplyScaleInEmbeddedWindow`), skips native window geometry, `VSync`, scale hooks, and `OnApplied` when `SkipWindowGeometry` is enabled (while still applying `MaxFps` if set), and skips window mode/geometry calls whenever no active screens are reported (`screenCount <= 0`). It supports three-state `WindowDisplayMode` (`Windowed`, `BorderlessFullscreen` mapped directly to Godot 4's native `Fullscreen`, and `ExclusiveFullscreen`), restoring saved windowed geometry when leaving fullscreen at an unchanged target resolution, idempotent windowed geometry updates, clearing the `Borderless` flag only when currently enabled, optional `VSync`/`MaxFps`, safe usable-rect centering and fitting with optional `ClampWindowSizeToUsableRect`, and `GodotGraphicsSettingsOptions` for `TargetWindow` (embedded detection and UI scale/callback target, while window geometry always targets the main window), UI content scaling (`ContentScaleFactor`), and post-apply callbacks.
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

- **Multi-domain gettext `.po` catalog organization**: `GodotLocalizationService` delegates to Godot's native `TranslationServer` and works identically whether each locale loads one `.po` file or multiple domain-split `.po` files. Once a project grows past several hundred strings or uses parallel feature branches, split catalogs by locale directory and functional domain (for example `res://localization/en/system.po` and `res://localization/en/gameplay.po`, targeting roughly 100–600 entries per domain), keep a complete `Language: <locale>\n` header in every `.po` file, and register all `.po` files in `project.godot` under `locale/translations`. Because Godot silently shadows duplicate `msgid` entries across `.po` files of the same locale, pair the split layout with the `localization` module in `gframework-game-tools`.

  Add a declarative routing manifest at `scripts/localization/domains.json`:

  ```json
  {
    "schemaVersion": 1,
    "localizationDir": "game/localization",
    "projectGodot": "game/project.godot",
    "defaultLocale": "zh_CN",
    "locales": [
      { "code": "zh_CN", "pluralForms": "nplurals=1; plural=0;", "disallowHan": false },
      { "code": "en", "pluralForms": "nplurals=2; plural=(n != 1);", "disallowHan": true, "allowHanKeys": [] }
    ],
    "keyPattern": "^l10n(?:\\.[a-z0-9][a-z0-9_]*){2,}$",
    "defaultDomain": null,
    "requireSorted": true,
    "domains": [
      { "name": "system", "prefixes": ["l10n.ui", "l10n.app"] },
      { "name": "gameplay", "prefixes": ["l10n.core"] }
    ]
  }
  ```

  With `gframework-game-tools` `1.2.0` vendored under `scripts/`, invoke `gframework_game_tools.localization.cli_main` for validation, formatting, or flat-catalog migration:

  ```bash
  # Validate domain routing, cross-file uniqueness, parity, UTF-16 Ordinal order, and project.godot sync
  PYTHONPATH=scripts python3 -c 'import sys; from gframework_game_tools.localization import cli_main; raise SystemExit(cli_main(sys.argv[1:]))' check

  # Migrate legacy flat game/localization/<locale>.po catalogs into split domain files and sync project.godot
  PYTHONPATH=scripts python3 -c 'import sys; from gframework_game_tools.localization import cli_main; raise SystemExit(cli_main(sys.argv[1:]))' format --migrate-flat

  # Check or apply canonical formatting in CI/local scripts
  PYTHONPATH=scripts python3 -c 'import sys; from gframework_game_tools.localization import cli_main; raise SystemExit(cli_main(sys.argv[1:]))' format --check
  ```

- **`GodotAudioService` and `GodotUiAudioBinder`**: attach `GodotAudioService` to your root host for grouped SFX voice pools (per-cue throttling, priority preemption, pitch jitter), equal-power dual-voice BGM crossfades, and ambient beds, and wire UI buttons idempotently with `GodotUiAudioBinder.AttachTree(rootControl, audio)`.

## Sound and settings

GodotSettings.CreateModel registers only selected applicators. AudioBusMap.BgmTargets and SfxTargets can drive multiple buses with independent gain offsets. ProceduralAudio generates mono PCM16 streams on the Godot thread. Release the streams after playback and all users have stopped.
