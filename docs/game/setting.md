---
title: "Player settings"
description: "Load, migrate, apply, and coalesce writes for audio, graphics, localization, and input binding preferences."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["SettingsModel<TRepository>", "SettingsSystem", "SettingsDraftController<TDraft>", "DefaultSettingsLocationProvider", "UnifiedSettingsDataRepository", "AudioSettings", "GraphicsSettings", "LocalizationSettings", "InputBindingsSettings", "AccessibilitySettings"]
difficulty: "beginner"
---

# Player settings {#overview}

GFramework separates **settings state & persistence** (`SettingsModel<TRepository>`) from **settings application** (`SettingsSystem` and per-section applicators). This keeps domain preferences testable without a running engine while ensuring engine-facing side effects (audio buses, display mode, locale, input map) execute on the host's owning thread.

## Built-in settings data types

`GFramework.Game.Abstractions.Setting.Data` provides ready-to-use `ISettingsData` models that cover the most common preference sections:

| Type | Conventional `DefaultSettingsLocationProvider` key | Typical fields |
| --- | --- | --- |
| `AudioSettings` | `audio` | Master, music, SFX, and UI volume levels / mute flags |
| `GraphicsSettings` | `graphics` | Resolution, window/fullscreen mode, VSync, quality options |
| `LocalizationSettings` | `localization` | Selected culture / language code |
| `InputBindingsSettings` | `input_bindings` | Player-customized action overrides paired with [Input bindings](./input.md) |
| `AccessibilitySettings` | `accessibility` | `ReducedMotion`, `ReducedFlash`, `ScreenShakeScale`, `UiScale`, `HighContrast`, `TextScaleIndex`, `ShowDamageNumbers`, and `EnableTypewriterText` |

`DefaultSettingsLocationProvider` strips a trailing `Settings` suffix and converts the type name to `snake_case` automatically, while letting you override individual keys via `.Register<T>("custom_key")`.

## Setup and lifecycle

1. **Choose a repository**: Use `UnifiedSettingsDataRepository` to store multiple sections in one file (recommended for most games), or a multi-file `ISettingsDataRepository` when sections should live in separate files.
2. **Create `SettingsModel<TRepository>`**: Pass `DefaultSettingsLocationProvider`, your repository, optional logger/event callback, and your host-thread `IGameDispatcher`.
3. **Register data and applicators**: Retrieve model-owned data via `model.GetData<T>()` and pass that exact instance to your applicator so reads, resets, migrations, and saves always target the same object. Register applicators and optional `ISettingsMigration` steps before initializing.
4. **Load and apply**: Await `model.InitializeAsync()` to load stored preferences (retaining the existing file on disk and surfacing an actionable error if loading fails), then call `await settingsSystem.ApplyAllAsync()`.
5. **Save or coalesce writes**:
   - Call `SaveAllAsync()` on explicit confirmation (for example, clicking Apply/Confirm in a settings menu).
   - Call `RequestSaveAsync()` during high-frequency UI changes (such as dragging volume sliders) to coalesce overlapping disk writes without dropping the latest state.
   - Call `await settingsSystem.FlushAsync()` before application shutdown to wait for any pending coalesced write to complete.

```csharp
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Data;
using GFramework.Game.Runtime;
using GFramework.Game.Serializer;
using GFramework.Game.Setting;
using GFramework.Game.Storage;

using var storage = new FileStorage("GameData", new JsonSerializer(), ".json");
var repository = new UnifiedSettingsDataRepository(storage, "settings");
var locations = new DefaultSettingsLocationProvider();
var dispatcher = new InlineGameDispatcher(); // Use GodotGameDispatcher in Godot hosts

var model = new SettingsModel<UnifiedSettingsDataRepository>(
    locations,
    repository,
    dispatcher: dispatcher);

var audio = model.GetData<AudioSettings>();
model.RegisterApplicator(new MyAudioApplicator(audio));

var settingsSystem = new SettingsSystem(model, dispatcher: dispatcher);

await model.InitializeAsync().ConfigureAwait(false);
await settingsSystem.ApplyAllAsync().ConfigureAwait(false);

// During slider drags: coalesce writes
audio.MasterVolume = 0.8f;
await settingsSystem.RequestSaveAsync().ConfigureAwait(false);

// Before shutdown: flush any pending write
await settingsSystem.FlushAsync().ConfigureAwait(false);
```

## Snapshot cloning and threading rules

::: warning Provide a host-thread `IGameDispatcher`
Whenever applicators touch engine objects (such as Godot audio buses or `DisplayServer`), or whenever the host mutates settings on its UI/main thread while a coalesced save may be pending, inject a host-thread `IGameDispatcher` into **both** `SettingsModel<TRepository>` and `SettingsSystem`. `SettingsModel<TRepository>` captures detached clones on that dispatcher before writing to disk so background I/O never races with live UI edits. The default `InlineGameDispatcher` runs directly on the resuming thread.
:::

- To support detached snapshot capture during `SaveAllAsync` / `RequestSaveAsync`, custom `ISettingsData` types must implement either `ICloneable` or have a public parameterless constructor plus `ILoadableFrom<T>.LoadFrom(...)`.
- `SettingsSystem.ApplyAllAsync` runs every registered applicator and aggregates any failures into an `AggregateException` so one failing section does not block independent sections from applying.
- `SettingsSystem.ResetAsync<T>` accepts any `ISettingsData` type (`where T : class, ISettingsData, new()`), resets the section through `ISettingsModel.Reset<T>()`, and reapplies every registered applicator whose `DataType == typeof(T)`—supporting both separate data/applicator designs and combined types.
- For settings menus that support live preview, cancel/revert, and explicit commit, use `SettingsDraftController<TDraft>` (`BeginEdit`, `Update`, `PreviewAsync`, `CommitAsync`, `CancelAsync`, `IsDirty`) to isolate unconfirmed edits from committed settings.
- When `DataRepositoryOptions.LatchReadOnlyOnCorruptLoad = true` is configured, `UnifiedSettingsDataRepository` latches read-only (`IsReadOnlyLatched`) upon encountering a corrupt file or section and throws `InvalidOperationException` on writes until `ClearReadOnlyLatch(...)` is called after explicit recovery confirmation.

## Key APIs and contracts

| Type | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `SettingsModel<TRepository>` | `GFramework.Game.Setting` | Owns `ISettingsData` instances, migrations, applicators, and coalesced save cycles | Inject host `IGameDispatcher` for thread-safe snapshot capture |
| `SettingsSystem` | `GFramework.Game.Setting` | Coordinates `ApplyAllAsync`, `ApplyAsync<T>`, `SaveAllAsync`, `RequestSaveAsync`, `FlushAsync`, `ResetAsync<T>`, `ResetAllAsync` | Dispatches applicators onto `IGameDispatcher` |
| `SettingsDraftController<TDraft>` | `GFramework.Game.Setting` | Manages settings drafts, live previews, dirty tracking, and cancel/revert flows | Host UI thread; supports custom comparer and cloner delegates |
| `DefaultSettingsLocationProvider` | `GFramework.Game.Data` | Maps `ISettingsData` types to `snake_case` keys with optional `.Register<T>(key)` overrides | Thread-safe cached lookups |
| `UnifiedSettingsDataRepository` | `GFramework.Game.Data` | Reads and writes multiple settings sections inside one file | Requires `IStorage` backed by `IRuntimeTypeSerializer` |

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "Godot settings", "description": "Connect AudioSettings, GraphicsSettings, and LocalizationSettings to Godot servers.", "href": "/godot/setting", "badge": "Godot"},
  {"title": "Input bindings and UI actions", "description": "Persist key rebind overrides using InputBindingsSettings and ExportOverrides.", "href": "/game/input", "badge": "Input"}
]' />
