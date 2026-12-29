---
title: "Apply Godot Settings"
description: "Apply and persist audio, three-state graphics, multi-domain gettext localization, and input binding preferences on the Godot main thread."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotSettings", "GodotAudioSettings", "GodotGraphicsSettings", "GodotGraphicsSettingsOptions", "GodotLocalizationSettings", "GodotLocalizationService", "GodotInputBindingsSettings", "GodotAccessibilitySettings", "GodotAudioService", "GodotUiAudioBinder", "ProceduralAudio", "AudioBusMap", "GenerateSettingsDataAttribute", "GodotSettingsShell", "IGameSettingsSection", "IGameSettingsSection<TDraft>", "SettingsRowFactory", "GodotRebindRow", "InputBindingStoreExportExtensions"]
difficulty: "intermediate"
---

# Apply Godot Settings {#overview}

Create a [settings model](../game/setting.md) (or compose one with `GodotSettings.CreateModel`) using the host's main-thread `IGameDispatcher` and `SettingsSystem`. Register only the native applicators your project needs: `GodotAudioSettings`, `GodotGraphicsSettings`, `GodotLocalizationSettings`, and `GodotInputBindingsSettings`.

Always await model initialization before applying values to the engine. Mutate data from settings UI, keep preview and confirmed save separate, and verify the actual audio buses, window display options, input bindings, and localization service configured in your project. See the [pause and settings example](../tutorials/godot-complete-project.md#pause-settings) for full in-game usage.

## Native Applicator Capabilities

- **`GodotAudioSettings`**: Accepts an optional `ILogger<GodotAudioSettings>` and configures per-bus gain offsets (`MasterBaseDb`, `BgmBaseDb`, `SfxBaseDb`, `UiBaseDb`, `AmbientBaseDb`), declarative multi-bus target lists (`AudioBusMap.SfxTargets`, `BgmTargets`, `UiTargets`, and `AmbientTargets` using `AudioBusTarget(Name, BaseDb)`), mutable `ManageAmbientBus`, unified silence thresholds (`SilentDb = -72f`, `SilenceLinearThreshold`, `MuteBusWhenSilent`), complete `Reset()`, `ToAudioServiceOptions()` / `GodotAudioServiceOptions.FromBusMap(busMap)` parity, and manual or unfocused master muting (`MasterMuted`, `MuteWhenUnfocused`, and `SetWindowFocused(bool)`).
- **`GodotGraphicsSettings`**:
  - Supports three-state `WindowDisplayMode`: `Windowed`, `BorderlessFullscreen` (mapped directly to Godot 4's native `Fullscreen`), and `ExclusiveFullscreen`.
  - Restores saved windowed geometry when leaving fullscreen at an unchanged target resolution (and centers on the new size when resolution changes), applies windowed geometry idempotently, clears `Borderless` only when enabled, supports optional `VSync` / `MaxFps`, and clamps/centers windows safely inside the screen usable rect via `ClampWindowSizeToUsableRect`.
  - Automatically skips window mode and geometry mutations under headless runtimes, embedded windows (embedded windows can opt into `ContentScaleFactor` and `OnApplied` via `ApplyScaleInEmbeddedWindow`), or whenever `screenCount <= 0`.
  - When `SkipWindowGeometry = true` (useful for isolated smoke tests or fixed-resolution captures), skips native window geometry, `VSync`, scale hooks, and `OnApplied` while still applying `MaxFps` if configured.
  - Accepts `GodotGraphicsSettingsOptions` for `TargetWindow` (controls embedded detection, `ContentScaleFactor`, and `OnApplied` callback size, while window mode/size/position always target the main window).
  - For standalone mutable display data, use `GodotGraphicsSettings.ForData(data, options)`, reuse one applicator across the main window lifetime, and call `Apply()` on the main thread after updates.
- **`GodotInputBindingsSettings`**: Bridges `InputBindingsSettings` to an `IInputBindingStore` (`GodotInputBindingStore`), applying saved overrides in `ApplyAsync` and writing player rebind diffs back to the model via `SyncFromStore()`.
- **`GodotLocalizationSettings` & `LocalizationMap`**: Default `LocalizationMap` accepts both display names (`简体中文`, `English`) and canonical locale codes (`zh_CN`, `zh-CN`, `en`, `en_US`).
- **`GodotAccessibilitySettings`**: Applies `AccessibilitySettings` to the Godot runtime, synchronizing `GodotUiMotion.GlobalReducedMotion` and invoking an optional `onApplied` callback for UI scale, text scale, high contrast, reduced flash, and screen-shake intensity.

## Persist and Synchronize Input Rebindings {#input-rebind-persistence}

Share a single `GodotInputBindingStore` instance in your composition root, register `GodotInputBindingsSettings` with the settings model, initialize and apply settings on startup, and call `SyncFromStore()` before saving after a player rebinds a key:

```csharp
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Setting;
using GFramework.Godot.Input;
using GFramework.Godot.Setting;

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

## Control Multiple SFX Buses from One Volume Slider {#audio-buses}

In Godot's audio bus layout, keep distinct base gains for each sound category and route them to a shared parent `SFX` bus (placed to the left of its child buses):

| Bus | Sends To | Layout Base Gain |
| --- | --- | --- |
| `Master` | Output | `0 dB` |
| `Music` | `Master` | `0 dB` |
| `SFX` | `Master` | `0 dB` |
| `UI` | `Master` | `0 dB` |
| `Ambient` | `Master` | `0 dB` |
| `Interface` | `SFX` | `-3 dB` |
| `Combat` | `SFX` | `-6 dB` |

::: tip 3.9.0 Unified AudioBusMap Defaults
Starting in `3.9.0`, `AudioBusMap` defaults to `Master` / `Music` / `SFX` / `UI` / `Ambient` (`Bgm` default changed from `"BGM"` to `"Music"`; `UI` and `Ambient` remain optional buses that do not emit warnings when absent). Projects whose `default_bus_layout.tres` still uses `"BGM"` can pass `new AudioBusMap { Bgm = "BGM" }`. `GodotGameHost` also exposes `IsApplicationFocused`, `ApplicationFocusChanged`, and `OnApplicationFocusChanged(bool)` to wire directly into `GodotAudioSettings.SetWindowFocused(bool)`.
:::

Sound players target `Interface` or `Combat`. By default `AudioBusMap` maps `AudioSettings.SfxVolume` to `SFX`:

```csharp
using GFramework.Game.Setting;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;

model.RegisterApplicator(new GodotAudioSettings(model, new AudioBusMap()));
var settings = new SettingsSystem(model, dispatcher: dispatcher);
await model.InitializeAsync(cancellationToken);
await settings.ApplyAllAsync(cancellationToken);
```

At 50% SFX volume, `SFX` sits around `-6.02 dB`, giving effective totals of `-9.02 dB` for `Interface` and `-12.02 dB` for `Combat`. For an independent mute toggle, call `AudioServer.SetBusMute` on the Godot main thread (resetting settings restores slider defaults without overriding a separate game-controlled mute toggle). The [native smoke example](../../Samples/GodotIntegration/GettingStarted/QuickStartSmoke.cs) verifies actual `AudioServer` bus routing, parent/child gains, parent mute state, and settings reset.

## Runtime Localization and Audio Service Wiring {#localization-audio}

### `GodotLocalizationService` and Multi-Domain Gettext `.po` Catalogs

Create `GodotLocalizationService` in your composition root and pass it to `GodotLocalizationSettings(model, localizationMap, localization)` so applying language settings updates Godot's `TranslationServer`, `.NET` `CultureInfo`, and the `LocaleChanged` event together while formatting domain `LocalizedMessage` values:

```csharp
using GFramework.Godot.Localization;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;

var localizationMap = new LocalizationMap();
var localization = new GodotLocalizationService(new GodotLocalizationOptions
{
    DefaultLocale = "zh_CN",
    LocalizationMap = localizationMap,
});
localization.SetLocale(localization.CurrentLocale);
model.RegisterApplicator(new GodotLocalizationSettings(model, localizationMap, localization));
```

`GodotLocalizationService` delegates to Godot's native `TranslationServer` and works identically whether each locale loads one `.po` file or multiple domain-split `.po` files. Once a project grows past several hundred strings or uses parallel feature branches, split catalogs by locale directory and functional domain (for example `res://localization/en/system.po` and `res://localization/en/gameplay.po`, targeting roughly 100–600 entries per domain), keep a complete `Language: <locale>\n` header in every `.po` file, and register all `.po` files in `project.godot` under `locale/translations`.

For catalogs with separate `msgid` entries for singular and plural, call `GetPluralFromKeys` to choose a key using the current `CultureInfo` and then look up and format it normally:

```csharp
var label = localization.GetPluralFromKeys("inventory.item.one", "inventory.item.many", count, count);
```

Entries that use `msgid_plural` can continue using `GetPlural`, which prefers the native Godot plural backend.

::: warning Avoid Silent Duplicate `msgid` Shadowing
Godot silently shadows duplicate `msgid` entries across `.po` files of the same locale according to registration order. Pair a multi-domain `.po` layout with the `localization` module in `gframework-game-tools` to enforce uniqueness and parity in CI.
:::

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

With `gframework-game-tools` `1.6.0` vendored under `scripts/`, invoke `gframework_game_tools.localization.cli_main` for validation, formatting, or flat-catalog migration:

```bash
# Validate domain routing, cross-file uniqueness, parity, UTF-16 Ordinal order, and project.godot sync
PYTHONPATH=scripts python3 -c 'import sys; from gframework_game_tools.localization import cli_main; raise SystemExit(cli_main(sys.argv[1:]))' check

# Migrate legacy flat game/localization/<locale>.po catalogs into split domain files and sync project.godot
PYTHONPATH=scripts python3 -c 'import sys; from gframework_game_tools.localization import cli_main; raise SystemExit(cli_main(sys.argv[1:]))' format --migrate-flat

# Check or apply canonical formatting in CI/local scripts
PYTHONPATH=scripts python3 -c 'import sys; from gframework_game_tools.localization import cli_main; raise SystemExit(cli_main(sys.argv[1:]))' format --check
```

### `GodotAudioService`, `GodotUiAudioBinder`, and `ProceduralAudio`

- **`GodotAudioService`**: Attach to your root host for grouped SFX voice pools (per-cue throttling, priority preemption, `MaxConcurrentSameCue`, `PitchJitter` / `VolumeJitterDb`), equal-power dual-voice BGM crossfades, and ambient beds (`TryLoadBgm` / `TryLoadAmbient`).
- **`GodotUiAudioBinder`**: Wire hover (`MouseEntered`), focus (`FocusEntered`, configured via `GodotUiAudioOptions.FocusCueId` / `EnableFocusAudio`), and click sounds across an entire UI subtree idempotently via `GodotUiAudioBinder.AttachTree(rootControl, audio)`.
- **`GodotLocalizedControlBinder`**: Bind `Label`, `Button`, `RichTextLabel`, `LinkButton`, or custom targets to `ILocalizationService` keys or `LocalizedMessage` providers with automatic refresh on `LocaleChanged` and cleanup on `TreeExited`.
- **`ProceduralAudio`**: `new ProceduralAudio(44100)` generates mono PCM16 streams (sweeps, note sequences, noise, chords) on the Godot thread. Use `RegisterSfxWithFallback` with an external path and lazy procedural fallback factory; the boolean return indicates whether the external asset loaded, and the `out` parameter returns the active stream. Release streams only after playback and all consumers have stopped.

## Compose Settings & Coordinate Shutdown (`GodotSettings` & `SettingsModel`) {#settings-runtime}

Use `GodotSettings.CreateModel(storage, serializer, path, dispatcher, ...)` to register only the selected native applicators (`audio`, `localization`, `input`, `graphics`), append any game-specific applicators, and construct `SettingsSystem`. When you already hold `AudioSettings`, you can also call `GodotAudioSettings.Apply(data, map)` directly; a non-empty `AudioBusMap.BgmTargets` replaces the single `Bgm` target so music and ambient buses can carry independent base gains.

Starting in **v5.0**, the coalescing save/stop/discard/dispose lifecycle previously in `GodotSettingsRuntime` is merged directly into `SettingsModel<TRepository>` (implementing `IAsyncDisposable`, with `IsAcceptingChanges`, `RequestSaveAsync`, `FlushAsync`, `StopAsync`, and `DiscardPending`), and `GodotSettings.CreateModel(...)` transfers ownership of its internally created `UnifiedSettingsDataRepository` to the model so `await model.DisposeAsync()` drains pending writes and releases the repository cleanly:

```csharp
using GFramework.Game.Setting;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;

await using var model = GodotSettings.CreateModel(
    storage,
    serializer,
    "user://settings.json",
    dispatcher,
    audio: new AudioBusMap(),
    graphics: new GodotGraphicsSettingsOptions());

var settings = new SettingsSystem(model, dispatcher: dispatcher);
await model.InitializeAsync(cancellationToken);
await settings.ApplyAllAsync(cancellationToken);

// During host shutdown:
await settings.StopAsync(cancellationToken);
```

1. **Initialize before editing**: Await `InitializeAsync()` on the Godot main thread before enabling settings controls. Concurrent calls to `InitializeAsync()` deduplicate cleanly, and failures can be retried.
2. **Coalesced saves**: Check `model.IsAcceptingChanges` before edits, then call and observe `settings.RequestSaveAsync()`. Concurrent edits while a write is in flight coalesce into one follow-up write reading the latest detached snapshot. Call `FlushAsync()` before a cancelable dialog closes so failures allow retry.
3. **Graceful stop, discard & storage ownership**: On confirmed quit, await `StopAsync()` (or `DisposeAsync()`) to stop accepting edits, join any in-flight initialization, and flush pending writes. If a save fails on shutdown, dirty state is preserved for retry until the user explicitly calls `DiscardPending()`. Do **not** pass storage shared by multiple documents as `ownedResource`; register shared storage via `services.AddDocumentStorage(storage)` and dispose it only after every consumer has stopped.

## Zero-Reflection Settings Data Generation (`[GenerateSettingsData]`) {#settings-sourcegen}

Decorate custom `partial` `ISettingsData` types with `[GenerateSettingsData]` from `GeWuYou.GFramework.Game.SourceGenerators` to emit zero-reflection, NativeAOT-safe `Clone()`, `CopyFrom(T)`, `LoadFrom(ISettingsData)`, `Reset()`, and optional `Version` / `LastModified` members at compile time:

```csharp
using System.Collections.Generic;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.SourceGenerators.Abstractions;

[GenerateSettingsData(Version = 2)]
public sealed partial class GameplayProfileSettings : ISettingsData
{
    public float CameraShake { get; set; } = 1.0f;
    public List<string> PinnedPanels { get; set; } = new() { "hud" };

    [SettingsIgnore]
    public string TransientNote { get; set; } = string.Empty;
}
```

- **Recursive deep-copy safety**: The generator recursively deep-clones `List<T>`, `HashSet<T>`, `Dictionary<TKey, TValue>`, single-dimensional arrays, and nested types exposing a typed `Clone()`. Unsupported mutable reference properties are rejected at compile time with diagnostic `GF_SettingsData_005` (mark them `[SettingsIgnore]` or add a public typed `Clone()`) so save snapshots never alias live drafts.
- **Import fidelity and compatibility**: Generated `Reset()` restores defaults from a fresh default-constructed instance, preserving file-local `using` aliases and base-class initializers. Generation is strictly opt-in and coexists cleanly with hand-written `v4.0.0` `ISettingsData` types.

## Tabbed Settings Shell, Cross-Section Drafts, Rebind Rows, and Sanitized Export {#settings-shell}

Compose modular audio, video, control, and accessibility tabs with `GodotSettingsShell` (`GFramework.Godot.UI.Settings`), pluggable `IGameSettingsSection` or shared-draft `IGameSettingsSection<TDraft>` modules ordered by `SettingsSectionOrders`, `SettingsRowFactory` (returning `Label` handles alongside controls so callers can update localized labels dynamically), and `GodotRebindRow` (interactive key/button listener with conflict swap prompts):

```csharp
using GFramework.Game.Setting;
using GFramework.Godot.Input;
using GFramework.Godot.UI.Settings;

var shell = new GodotSettingsShell();
var draft = new SettingsDraftController<MySettingsDraft>();
shell.ConfigureDraft(
    draft,
    loadSnapshot: CaptureCommittedDraft,
    createDefaults: static () => MySettingsDraft.Default,
    commitAsync: CommitDraftAsync,
    revertPreviewAsync: RevertPreviewAsync);
shell.RegisterDraftSection(audioSection);
shell.RegisterDraftSection(controlsSection);
shell.OperationFailed += (_, e) => GD.PushError($"Settings {e.OperationName} failed: {e.Exception.Message}");

// After locale switches, refresh chrome + all section labels in one call:
shell.RefreshLocalizedTexts();

// Export sanitized input bindings JSON (safe for diagnostics or bug reports)
var sanitizedJson = inputStore.ExportSanitizedJson();
```

- **Godot lifecycle & zero `async void`**: `GodotSettingsShell` defers all Godot node construction to `_Ready()`, tracks every UI-triggered transaction via `PendingOperationTask` (zero `async void` signal handlers), unsubscribes every signal and controller event in `_ExitTree()`, and routes Escape/Back cleanly via `HandleCancelInput()`.
- **Main-thread context and serialized actions**: `SettingsShellController` preserves the caller's `SynchronizationContext` across `ApplyAllAsync`, `RevertAllAsync`, `ResetActiveSectionAsync`, and `ResetAllSectionsAsync`, disables footer controls and tabs while an async transaction is in flight, and reports recoverable save failures through `OperationFailed` while keeping unsaved drafts intact for retry.

## Key APIs & Contracts

| Type | Namespace | Threading | Responsibility |
| --- | --- | --- | --- |
| `GodotSettings` | `GFramework.Godot.Setting` | Composition root | Factory (`CreateModel`) wiring unified settings storage and `SettingsModel` lifecycle with selected Godot applicators. |
| `GodotSettingsShell` | `GFramework.Godot.UI.Settings` | Godot main thread | `_Ready()`-built tabbed settings shell with cross-section `SettingsDraftController<TDraft>`, `RefreshLocalizedTexts()`, `HandleCancelInput()`, and `_ExitTree()` cleanup. |
| `GodotAudioSettings` | `GFramework.Godot.Setting` | Godot main thread | Applies `AudioSettings` to `AudioServer` buses with base dB offsets and focus muting. |
| `GodotGraphicsSettings` | `GFramework.Godot.Setting` | Godot main thread | Applies three-state `WindowDisplayMode`, geometry restore, clamping, `VSync`, `MaxFps`, and UI scale. |
| `GodotAccessibilitySettings` | `GFramework.Godot.Setting` | Godot main thread | Applies accessibility preferences (`GodotUiMotion.GlobalReducedMotion` plus optional host callback). |
| `GodotLocalizationService` | `GFramework.Godot.Localization` | Godot main thread | Synchronizes `TranslationServer`, `.NET` `CultureInfo`, `LocaleChanged`, and `LocalizedMessage`. |
| `GodotAudioService` | `GFramework.Godot.Audio` | Godot main thread | Pooled SFX voices, dual-voice BGM crossfader, and ambient bed player. |

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Godot Storage Paths", "description": "Choose res:// vs user:// paths and atomic snapshot writes with GodotFileStorage.", "href": "/godot/storage", "badge": "Storage" },
  { "title": "Adapt Godot InputMap", "description": "Configure scoped key rebinding, single-binding shortcuts, and device tracking.", "href": "/godot/input", "badge": "Input" },
  { "title": "Core Settings System", "description": "Learn ISettingsModel, SettingsSystem, and custom domain settings sections.", "href": "/game/setting", "badge": "Game" },
  { "title": "Build a Godot Game", "description": "See pause and settings preview/save flow in Dodge the Creeps.", "href": "/tutorials/godot-complete-project#pause-settings", "badge": "Tutorial" }
]' />
