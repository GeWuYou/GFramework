---
title: "Player Settings"
description: "Separate pure settings data from engine applicators, coalesce high-frequency slider writes with detached snapshot cloning, and reset sections cleanly with v4.0 ResetAsync<T>."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["SettingsModel<TRepository>", "SettingsSystem", "ISettingsSystem", "IResetApplyAbleSettings", "ISettingsData", "SettingsDraftController<TDraft>", "DefaultSettingsLocationProvider", "UnifiedSettingsDataRepository", "DataRepositoryOptions", "AudioSettings", "GraphicsSettings", "LocalizationSettings", "InputBindingsSettings", "AccessibilitySettings"]
difficulty: "beginner"
---

# Player Settings {#overview}

Settings screens tend to get messy in three classic ways: a player drags a volume slider and fires sixty disk writes in a single second, stuttering the frame rate; you can't unit-test settings logic without booting the full Godot engine because data classes call `AudioServer` and `DisplayServer` directly; or the player clicks "Reset to Defaults" (or cancels a live preview) and the numbers change while the engine stays stuck on the old state.

GFramework's settings pipeline solves all three with a clean boundary: **settings data (`ISettingsData`) holds pure C# preference values, while applicators (`IResetApplyAbleSettings`) translate those values into engine side effects**. Your data models stay trivially testable in plain .NET, and every engine call (audio buses, display mode, locale, input map) is dispatched safely onto the host's owning thread via `IGameDispatcher`.

## When to use (and when not to use) {#when-to-use}

- **When to use it**: whenever your game persists audio, display, localization, keybinding, or accessibility preferences and needs reliable "Reset to Defaults", coalesced slider saving, and corruption protection.
- **When NOT to use it**:
  - **Gameplay progress and save slots** do not belong in settings—settings don't provide multi-slot backups or two-phase player migration prompts. Use [Data & Versioned Saves](./data.md) for progression.
  - **Ephemeral developer debug toggles** (like invincibility or collider overlays) usually belong in an in-memory debug console rather than the player's persistent config file.

## Separating data from applicators {#separation}

```mermaid
flowchart LR
    UI["Settings UI / Volume Slider"] -->|Mutates fields| Data["ISettingsData (Pure C# Data)"]
    UI -->|RequestSaveAsync| System["SettingsSystem"]
    UI -->|ResetAsync&lt;T&gt; / ApplyAllAsync| System
    System -->|Capture detached snapshot on host thread| Model["SettingsModel&lt;TRepository&gt;"]
    Model -->|Coalesced background write| Repo["UnifiedSettingsDataRepository"]
    System -->|Dispatch via IGameDispatcher| App["IResetApplyAbleSettings (Engine Applicator)"]
    App -->|Update audio/display/locale| Engine["Host Engine (e.g. Godot)"]
```

This separation gives you two immediate wins:

1. **One canonical data instance, any number of applicators**: `SettingsModel<TRepository>.GetData<T>()` returns the single data instance owned by the model. Hand that same instance to your `IResetApplyAbleSettings` applicator so loads, migrations, resets, and saves always target the same object.
2. **v4.0 data-type-driven resets (`ResetAsync<T>`)**: starting in v4.0, `ISettingsSystem.ResetAsync<T>` requires only `where T : class, ISettingsData, new()`. Calling `await settingsSystem.ResetAsync<AudioSettings>()` resets the data via `ISettingsModel.Reset<AudioSettings>()` and automatically re-applies every registered applicator whose `DataType == typeof(AudioSettings)`. Both separated (data + applicator) and combined implementations work seamlessly.

### Built-in settings data types {#built-in-data}

`GFramework.Game.Abstractions.Setting.Data` ships five standard `ISettingsData` models. `DefaultSettingsLocationProvider` strips the trailing `Settings` suffix and converts names to `snake_case` automatically (and lets you override any key with `.Register<T>("custom_key")`):

| Type | Default section key | What it stores |
| --- | --- | --- |
| `AudioSettings` | `audio` | Master, music, SFX, and UI volumes plus mute flags |
| `GraphicsSettings` | `graphics` | Resolution, window/fullscreen display mode, VSync, and quality options |
| `LocalizationSettings` | `localization` | Active language / culture code |
| `InputBindingsSettings` | `input_bindings` | Delta keybinding overrides paired with [Input Bindings & UI Actions](./input.md) |
| `AccessibilitySettings` | `accessibility` | `ReducedMotion`, `ReducedFlash`, `ScreenShakeScale`, `UiScale`, `HighContrast`, `TextScaleIndex`, `ShowDamageNumbers`, `EnableTypewriterText` |

## Wiring, coalesced saves, and resets {#setup-and-coalesced-save}

The snippet below wires a unified repository, model, applicator, and `SettingsSystem` in plain .NET, demonstrating coalesced slider saves (`RequestSaveAsync` + `FlushAsync`) and v4.0 section reset (`ResetAsync<T>`). In a Godot project, use the built-in Godot applicators and main-thread dispatcher documented in [Apply Godot Settings & Localization](../godot/setting.md).

```csharp
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Data;
using GFramework.Game.Runtime;
using GFramework.Game.Serializer;
using GFramework.Game.Setting;
using GFramework.Game.Storage;

var serializer = new JsonSerializer(MySettingsJsonContext.Default);
using var storage = new FileStorage("GameData", serializer, ".json");
using var repository = new UnifiedSettingsDataRepository(
    storage,
    serializer,
    options: new DataRepositoryOptions { LatchReadOnlyOnCorruptLoad = true },
    fileName: "settings");

var locations = new DefaultSettingsLocationProvider();
var dispatcher = new InlineGameDispatcher(); // Inject your Godot main-thread IGameDispatcher in Godot hosts

var model = new SettingsModel<UnifiedSettingsDataRepository>(
    locations,
    repository,
    dispatcher: dispatcher);

// Always fetch the canonical instance from GetData<T>() and pass it to the applicator
var audio = model.GetData<AudioSettings>();
model.RegisterApplicator(new ConsoleAudioApplicator(audio));

var settingsSystem = new SettingsSystem(model, dispatcher: dispatcher);

// On startup: load persisted settings (and run migrations), then apply everything
await model.InitializeAsync().ConfigureAwait(false);
await settingsSystem.ApplyAllAsync().ConfigureAwait(false);

// During rapid slider drags, coalesce disk writes with RequestSaveAsync
audio.MasterVolume = 0.75f;
await settingsSystem.RequestSaveAsync().ConfigureAwait(false);

// When the player clicks "Reset Audio": resets AudioSettings and re-applies matching applicators
await settingsSystem.ResetAsync<AudioSettings>().ConfigureAwait(false);
await settingsSystem.RequestSaveAsync().ConfigureAwait(false);

// Before shutdown: flush any pending coalesced write so the latest change reaches disk
await settingsSystem.FlushAsync().ConfigureAwait(false);

public sealed class ConsoleAudioApplicator(AudioSettings data) : IResetApplyAbleSettings
{
    public ISettingsData Data => data;
    public Type DataType => typeof(AudioSettings);

    public void Reset() => data.Reset();

    public Task ApplyAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // In an engine host, push data.MasterVolume etc. to the audio bus here
        return Task.CompletedTask;
    }
}
```

- **`SaveAllAsync()`**: performs an immediate full save—ideal for an explicit "Apply / Save" button.
- **`RequestSaveAsync()`**: coalesces overlapping writes during rapid UI edits. If a write is already in flight, subsequent mutations roll into one follow-up write cycle so nothing is lost and the UI stays smooth.
- **`FlushAsync()` / `StopAsync()` / `DiscardPending()`**: `FlushAsync()` awaits completion of all pending coalesced save cycles; `StopAsync()` stops accepting edits (`IsAcceptingChanges == false`), joins any in-flight initialization, and flushes pending writes; `DiscardPending()` abandons failed pending writes when the user chooses to exit anyway. `SettingsModel<TRepository>` also implements `IAsyncDisposable` to drain pending writes and release an optional `ownedResource`.

## Detached snapshot cloning, threading, and drafts {#snapshot-and-drafts}

### How detached snapshot cloning prevents races {#snapshot-cloner}

While `SettingsModel<TRepository>` writes settings on a background task, the player may keep dragging sliders on the main thread. Serializing the live mutable object from a background thread would risk torn state or concurrent modification failures.

To prevent this, `SettingsModel<TRepository>` runs its internal snapshot cloner (`SettingsSnapshotCloner`) on the host `IGameDispatcher` first, creating an isolated copy of each `ISettingsData` before handing it off to disk I/O:

- **Two zero-reflection paths for custom `ISettingsData` types**:
  1. Implement `ICloneable` returning a non-null, exact-type detached copy (all 5 built-in settings types implement `ICloneable`, and `[GenerateSettingsData]` generates it automatically); or
  2. Register via `model.GetData<T>()` with a public parameterless constructor plus `LoadFrom(...)`, which compiles a zero-reflection `new T()` + `LoadFrom(source)` delegate.
- **What happens if neither is available**: non-`ICloneable` types registered only via `RegisterApplicator` (without `GetData<T>()`) throw `NotSupportedException` during snapshot capture because `SettingsSnapshotCloner` performs zero reflection.

::: warning Inject a host-thread `IGameDispatcher` into BOTH Model and System
The default `InlineGameDispatcher` runs synchronously on whatever thread resumes the continuation. In single-threaded engines like Godot, pass your main-thread `IGameDispatcher` to **both** `SettingsModel<TRepository>` and `SettingsSystem` so snapshot capture and engine API calls stay on the main thread.
:::

### Live preview and cancel rollback: `SettingsDraftController<TDraft>` {#draft-controller}

When a settings modal lets players preview volume or UI scale live and still click "Cancel" to undo everything, `SettingsDraftController<TDraft>` (best paired with an immutable `record`) manages the entire interaction cleanly:

- `BeginEdit(committedSnapshot)`: records both the baseline `Original` snapshot and editable `Current` draft.
- `Update(mutator)` / `PreviewAsync(mutator, applyPreviewAsync)`: mutates the draft and optionally runs a live preview callback (setting `HasLivePreview = true`).
- `IsDirty`: tells your UI whether unsaved edits exist so you can enable the Save button or prompt on close.
- `CommitAsync(...)` / `CancelAsync(...)`: commits the draft on confirm, or automatically re-applies `Original` on cancel if live preview ran.

### Read-only latch on corrupt settings files {#corrupt-latch}

Passing `new DataRepositoryOptions { LatchReadOnlyOnCorruptLoad = true }` to `UnifiedSettingsDataRepository` protects broken preference files from silent overwrites:

1. If loading `settings.json` (or any section inside it) fails, the repository enters a **read-only latch** (`repository.IsReadOnlyLatched == true`) and preserves the failure in `repository.LastLoadFailure`.
2. While latched, `SaveAsync`, `SaveAllAsync`, and `DeleteAsync` throw `InvalidOperationException`, stopping background auto-saves from clobbering the corrupt file with defaults.
3. Once the player confirms a reset, call `await repository.ClearReadOnlyLatchAsync(reloadFromStorage: false)` to allow overwriting with fresh defaults—or `await repository.ClearReadOnlyLatchAsync(reloadFromStorage: true)` if the player repaired the file on disk.

## Common pitfalls {#common-pitfalls}

- **Pitfall 1: Instantiating `new AudioSettings()` inside an applicator instead of using `model.GetData<AudioSettings>()`**
  If your applicator holds a separate instance, `model.InitializeAsync()` and `model.Reset<AudioSettings>()` mutate the model's instance while your applicator reads stale defaults. **Always retrieve the canonical instance from `model.GetData<T>()` and inject it into the applicator.**
- **Pitfall 2: Calling `RequestSaveAsync()` without calling `FlushAsync()` on exit**
  If a player adjusts volume and immediately closes the window while a coalesced save is still queued, skipping `await settingsSystem.FlushAsync()` during shutdown can lose the last edit.
- **Pitfall 3: Assuming `ApplyAllAsync()` stops at the first failing applicator**
  `SettingsSystem.ApplyAllAsync()` intentionally runs every registered applicator and aggregates all errors into an `AggregateException` so a failing audio device never prevents display or localization settings from applying. Inspect `AggregateException.InnerExceptions` when handling failures.
- **Pitfall 4: Returning `this` from `ICloneable.Clone()`**
  `SettingsSnapshotCloner` checks `ReferenceEquals` explicitly and throws `InvalidOperationException` if `Clone()` returns the live instance instead of a detached copy.

## Key API summary {#api-summary}

| Type | Namespace | Responsibility |
| --- | --- | --- |
| `SettingsModel<TRepository>` | `GFramework.Game.Setting` | Owns canonical `ISettingsData` instances, migrations, applicator registry, and coalesced save loop |
| `SettingsSystem` | `GFramework.Game.Setting` | Coordinates `ApplyAllAsync`, `ApplyAsync<T>`, `SaveAllAsync`, `RequestSaveAsync`, `FlushAsync`, `ResetAsync<T>`, and `ResetAllAsync` |
| `IResetApplyAbleSettings` | `GFramework.Game.Abstractions.Setting` | Applicator contract exposing `Data`, `DataType`, `Reset()`, and `ApplyAsync(...)` |
| `SettingsDraftController<TDraft>` | `GFramework.Game.Setting` | Manages baseline vs. draft snapshots, live preview, `IsDirty` detection, and cancel rollback |
| `DefaultSettingsLocationProvider` | `GFramework.Game.Data` | Derives `snake_case` section keys automatically with `.Register<T>(key)` overrides |
| `UnifiedSettingsDataRepository` | `GFramework.Game.Data` | Persists multiple `ISettingsData` sections as single-layer UTF-8 JSON via `VersionedDocumentStore` + `SaveMigrationGraph`, with `LatchReadOnlyOnCorruptLoad` and async `ClearReadOnlyLatchAsync` |

## Where to go next {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "Apply Godot Settings & Localization", "description": "Use built-in GodotAudioSettings, GodotGraphicsSettings, and GodotLocalizationSettings.", "href": "/godot/setting", "badge": "Godot"},
  {"title": "Input Bindings & UI Actions", "description": "Persist player keybinding overrides through InputBindingsSettings.", "href": "/game/input", "badge": "Input"},
  {"title": "Data & Versioned Saves", "description": "Protect gameplay saves with VersionedDocumentStore and GuardedSaveWorkflow.", "href": "/game/data", "badge": "Persistence"}
]' />
