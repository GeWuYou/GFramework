---
title: "Data and versioned saves"
description: "Choose the right repository, protect single-file documents with SHA-256 fingerprints, and run safe prepare/confirm/commit save migrations."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["VersionedDocumentStore<T>", "GuardedDocumentSlot<T>", "SaveCatalogStore<TEntry, TPayload>", "GuardedSaveWorkflow<TProfile, TCheckpoint>", "SaveRepository<TSaveData>", "PreparedSave<TSaveData>", "DataRepository", "UnifiedSettingsDataRepository", "DataRepositoryOptions", "ModSavePolicy", "DocumentStorageExtensions"]
difficulty: "intermediate"
---

# Data and versioned saves {#overview}

GFramework separates raw key/file I/O ([file storage](./storage.md)) from higher-level persistence repositories so each subsystem gets only the versioning, conflict protection, and recovery guarantees it needs.

| Task | Repository | Best for |
| --- | --- | --- |
| Read or write one independent object | `DataRepository` | Lightweight caches or unversioned records |
| Read or write one versioned file with SHA-256 fingerprint conflict guard | `VersionedDocumentStore<T>` / `GuardedDocumentSlot<T>` | Campaign progress, commander profiles, or mid-run checkpoints using explicit (e.g., source-generated `System.Text.Json`) delegates |
| Store multiple settings sections in one file | `UnifiedSettingsDataRepository` | Consolidated player preferences backed by [Settings](./setting.md) |
| Manage numbered save slots with migrations, backups, content pack snapshots, and mod blocks | `SaveRepository<TSaveData>` | Full multi-slot save games with upgrade/downgrade recovery |

## Single-file versioned documents {#versioned-document-store}

Use `VersionedDocumentStore<T>` when a subsystem persists a single versioned file with explicit `serialize` and `parse` delegates—making it zero-reflection and compatible with `System.Text.Json` source generation. Pass any `IStorage` that also implements `IStorageBackup` (such as `FileStorage`, `GodotFileStorage`, or `InMemoryStorage`).

```mermaid
flowchart TD
    Load["LoadAsync()"] --> Status{"DocumentLoadStatus"}
    Status -->|Missing| Create["SaveGuardedAsync(value, observed) -> Atomic Exclusive Create"]
    Status -->|Valid| Save["SaveGuardedAsync(value, observed) -> SHA-256 Fingerprint Check"]
    Status -->|Corrupt / IncompatibleVersion| Prompt["Retain Original File & Prompt Player"]
    Prompt -->|confirmRecovery = true| Recover["SaveGuardedAsync(value, observed, confirmRecovery: true)"]
    Status -->|ReadFailed| Retry["Surface I/O Error & Retry Load"]
    Create --> Outcome{"DocumentSaveStatus"}
    Save --> Outcome
    Recover --> Outcome
    Outcome -->|Saved| Update["Retain New Fingerprint"]
    Outcome -->|Conflict| Reload["Concurrent Change Detected -> Reload & Reconfirm"]
    Outcome -->|WriteFailed| Err["Surface Write Error"]
```

`LoadAsync` classifies every outcome into `DocumentLoadStatus`:

- `Missing`: Target file or parent directory does not exist; ready for creation.
- `Valid`: File decoded and schema version matched; `Value` and SHA-256 `Fingerprint` are populated.
- `IncompatibleVersion`: File was read, but its schema version is incompatible; original bytes are preserved and `Fingerprint` is returned so recovery requires explicit confirmation.
- `Corrupt`: File was empty, malformed, or failed structural checks; original bytes are preserved and `Fingerprint` is returned.
- `ReadFailed`: Underlying I/O or permission failure prevented reading bytes.

Pass the original `DocumentLoadResult<T>` to `SaveGuardedAsync` (or pass `expectedFingerprint` to `SaveAsync`) to prevent silent overwrites (`DocumentSaveStatus.Conflict`):

- In-process `VersionedDocumentStore<T>` instances sharing the **same `IStorage` instance and key** serialize atomically via a shared per-key gate.
- When the underlying storage also implements `IExclusiveSnapshotStorage` (`FileStorage`, `GodotFileStorage`, `InMemoryStorage`), `SaveGuardedAsync` on a `Missing` document uses atomic exclusive creation (`TryCreateSnapshotAsync` / `FileMode.CreateNew`).
- For stateful single-slot management on a host thread, wrap `VersionedDocumentStore<T>` with `GuardedDocumentSlot<T>`, which tracks the latest `Observed` load result and refreshes its fingerprint automatically across `LoadAsync`, `SaveAsync`, and `DeleteObservedAsync`.
- For large save documents, set `VersionedDocumentStore<T>.OffloadSerialization = true` to run the serialization delegate on a background thread-pool thread (callers must not mutate the object concurrently until serialization finishes).

### Catalog Slot Store & Guarded Save Workflow {#catalog-and-guarded-workflow}

- **`SaveCatalogStore<TEntry, TPayload>`**: Coordinates a catalog index document and independent per-slot payload files on top of `GuardedDocumentSlot<T>`:
  - Automatically loads an existing catalog before the first write/read; enforces unique normalized `payloadKey` ownership across distinct `slotId`s so two slots cannot alias the same payload file.
  - `SaveSlotAsync` and `DeleteSlotAsync` require a healthy catalog by default (pass `confirmRecovery: true` only after explicit user confirmation on corrupt/incompatible documents); failed or cancelled catalog writes roll back both in-memory entries and the previous payload snapshot, and superseded payload keys are cleaned up best-effort after commit.
  - `LoadSlotAsync` and `InspectAllSlotsAsync` return structured `SaveCatalogSlotLoadResult<TEntry, TPayload>` / `SaveCatalogSlotStatus` values that isolate corrupt or incompatible slots without throwing.
- **`GuardedSaveWorkflow<TProfile, TCheckpoint>`**: Coordinates a persistent profile slot alongside an in-run checkpoint slot:
  - `EnqueueAutoSave` coalesces frequent checkpoint writes sequentially without re-entrancy or faulted-task poisoning; `BeginSessionAsync` increments the checkpoint generation so stale queued autosaves are discarded.
  - `SettleAsync` returns `GuardedSettlementResult`, committing the profile with fingerprint protection before clearing the settled checkpoint; if checkpoint cleanup fails transiently, pending cleanup state is preserved and verified by generation/fingerprint in `RetryPendingCheckpointCleanupAsync` so newer sessions' checkpoints are never deleted.
- **Corrupt Settings Read-Only Latch**: When `DataRepositoryOptions.LatchReadOnlyOnCorruptLoad = true` is set on `UnifiedSettingsDataRepository`, a corrupt settings file or section latches the repository read-only (`IsReadOnlyLatched == true`) and throws `InvalidOperationException` on writes so defaults never overwrite corrupt user files; call `ClearReadOnlyLatch(reloadFromStorage: true)` to reload after recovery, or pass `false` after explicit reset confirmation.

```csharp
using System.Text.Json;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;

using var storage = new InMemoryStorage();
using var slot = new GuardedDocumentSlot<ProfileDoc>(
    storage,
    "profile/campaign.json",
    static doc => JsonSerializer.Serialize(doc, ProfileJsonContext.Default.ProfileDoc),
    static raw => ParseProfile(raw));

var loaded = await slot.LoadAsync().ConfigureAwait(false);
if (loaded.RequiresRecoveryConfirmation)
{
    // Ask the player before overwriting corrupt or incompatible data.
    var recovered = await slot.SaveAsync(new ProfileDoc(), confirmRecovery: true).ConfigureAwait(false);
}
else if (loaded.CanWriteWithoutConfirmation)
{
    var current = loaded.Value ?? new ProfileDoc();
    current.Chapter += 1;
    var saved = await slot.SaveAsync(current).ConfigureAwait(false);
}
```

Use `services.AddDocumentStorage(storage)` from `DocumentStorageExtensions` to register one caller-owned storage instance as both `IStorage` and `IStorageBackup` in DI so every document store shares the same in-process lock gate.

::: warning Cross-process concurrency
Per-key gates protect concurrent writers within the **same process** sharing the **same `IStorage` instance**. Out-of-band or cross-process writers (except atomic exclusive creation on `Missing` files) require external OS-level file locking or coordination.
:::

## Configure a save repository {#repository}

Use `SaveRepository<TSaveData>` when your game needs numbered slots, schema migrations, lossless pre-commit backups, content pack snapshots, or per-mod save blocks:

1. Provide storage implementing `IStorageBackup` (such as `FileStorage` or `GodotFileStorage`) in the composition root.
2. Configure the save root directory and slot naming pattern via `SaveConfiguration`.
3. Configure `GameId`, `CurrentVersion`, `ISaveDocumentCodec`, `SaveMigrationGraph`, validation, and optional `ContentSaveOptions` / `ModSavePolicy` in `SaveRepositoryOptions<TSaveData>`.
4. Implement `IData` on your current-schema game snapshot DTO (`TSaveData`). Historical migrations operate on raw document blocks before current DTO deserialization, so `TSaveData` never needs legacy fields.

### NativeAOT and Trimming with `JsonSaveDocumentCodec` {#aot-save-codec}

In trimmed or NativeAOT builds, pass a source-generated `JsonSerializerContext` (which implements `IJsonTypeInfoResolver`) or a `JsonSerializerOptions` configured with `TypeInfoResolver` into `JsonSaveDocumentCodec` so save payloads serialize and deserialize strictly through `JsonTypeInfo<T>` without reflection:

```csharp
using System.Text.Json.Serialization;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;

public sealed class CampaignSaveData : IData
{
    public int Chapter { get; set; }
    public int Gold { get; set; }
}

[JsonSerializable(typeof(CampaignSaveData))]
internal sealed partial class CampaignSaveJsonContext : JsonSerializerContext;

var options = new SaveRepositoryOptions<CampaignSaveData>
{
    GameId = "my-game",
    CurrentVersion = 1,
    Codec = JsonSaveDocumentCodec.Create(CampaignSaveJsonContext.Default),
};
```

When constructed with an explicit `IJsonTypeInfoResolver` (or `JsonSerializerOptions` with `TypeInfoResolver` / `TypeInfoResolverChain`), unregistered payload types fail fast with `InvalidOperationException` instead of silently falling back to reflection.

## Load and confirm {#load}

`SaveRepository<TSaveData>` enforces a pure two-phase load workflow whenever migration or content recovery is needed, ensuring original save files and live game state are never mutated before confirmation:

```mermaid
flowchart TD
    Exists["ExistsAsync(slot)"] -->|Direct load| Load["LoadAsync(slot)"]
    Load -->|No migration/recovery needed| World["Restore Live World from Data"]
    Load -->|SavePreparationRequiredException| Prep["PrepareLoadAsync(slot)"]
    Exists -->|Inspect first| Prep
    Prep --> Candidate["PreparedSave (Original Fingerprint + Candidate Bytes)"]
    Candidate --> CheckConfirm{"RequiresConfirmation?"}
    CheckConfirm -->|Yes: Downgrade / Lossy / Content Repair| UI["Show Issues & MigrationPath to Player"]
    UI -->|Approved| CheckCommit{"RequiresCommit?"}
    UI -->|Cancelled| Keep["Abort; Original File Untouched"]
    CheckConfirm -->|No| CheckCommit
    CheckCommit -->|Yes| Commit["CommitPreparedAsync(slot, prepared)"]
    Commit --> Backup["Write Lossless Backup + Atomic Replace"]
    Backup --> World
    CheckCommit -->|No| World
    Rollback["RestoreBackupAsync(slot, backupKey)"] -. "Recover prior bytes" .-> Exists
```

- Call `ExistsAsync(slot)` to decide whether to enable a Continue button.
- Call `LoadAsync(slot)` for direct loading when a slot matches the current schema and content snapshot. If migration or repair is required, `LoadAsync` throws `SavePreparationRequiredException<TSaveData>` carrying the prepared candidate.
- Call `PrepareLoadAsync(slot)` directly whenever you want to inspect `Issues`, `MigrationPath`, `RequiresConfirmation`, and `RequiresCommit` with zero disk or world side effects.
- When `RequiresConfirmation` is `true` (lossy conversion, downgrade, or content pack repair), obtain explicit player approval before committing.
- When `RequiresCommit` is `true`, call `CommitPreparedAsync(slot, prepared)`. The repository verifies the source file fingerprint has not changed, saves a lossless backup of the original bytes, and atomically replaces the slot. Restore your live world from the returned `SaveCommitResult<TSaveData>`.
- Call `RestoreBackupAsync` to reinstate a previous backup, then load the slot through the normal flow.

## Mod save data {#mod-data}

<span id="模组数据"></span>

Configure a `ModSavePolicy` for each active code mod that persists state inside save slots:

1. Start a new run with an empty `ModSaveSession` created via `saveRepository.CreateModState()`.
2. When resuming a slot, obtain `prepared.ModState` from `PreparedSave<TSaveData>`; opaque blocks belonging to currently disabled mods are preserved automatically rather than silently dropped.
3. Give each active mod its own `ModSaveScope` so mods cannot overwrite one another's blocks.
4. Persist both the game snapshot and the mod draft atomically with `SaveDocumentAsync(slot, data, modState)`.

## Key APIs and contracts

| Type | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `VersionedDocumentStore<T>` | `GFramework.Game.Data` | Single-file load/save/delete with SHA-256 fingerprint guard, optional `OffloadSerialization`, and explicit codecs | Shared in-process per-key gate per `(IStorage, key)`; caller owns `IStorage` |
| `GuardedDocumentSlot<T>` | `GFramework.Game.Data` | Stateful wrapper tracking `Observed` fingerprint across load, save, and delete | Use serially on owning host thread; `Dispose()` releases store handle only |
| `SaveCatalogStore<TEntry, TPayload>` | `GFramework.Game.Data` | Multi-slot catalog index and per-slot payload coordinator with unique key ownership and rollback | Host-thread serial usage; enforces 1:1 slot-to-payload key mapping |
| `GuardedSaveWorkflow<TProfile, TCheckpoint>` | `GFramework.Game.Data` | Profile + checkpoint coalesced autosave and generation-guarded two-phase settlement | Discards stale generations; retries pending cleanup with fingerprint guard |
| `SaveRepository<TSaveData>` | `GFramework.Game.Data` | Slot-based versioned documents, migration graph, content recovery, and backups | Per-slot async gate; one repository per slot root |
| `JsonSaveDocumentCodec` | `GFramework.Game.Data` | Strict UTF-8 JSON envelope & DTO codec with injectable `IJsonTypeInfoResolver` / `JsonSerializerOptions` | Stateless & thread-safe once options are frozen; supply a `JsonSerializerContext` for NativeAOT/trimmed builds |
| `PreparedSave<TSaveData>` | `GFramework.Game.Data` | Immutable candidate holding original fingerprint, `Issues`, `MigrationPath`, and `ModState` | Returning `Data` yields fresh clones; commit uses private verified bytes |
| `UnifiedSettingsDataRepository` | `GFramework.Game.Data` | Stores multiple `ISettingsData` sections inside one file with optional `LatchReadOnlyOnCorruptLoad` | Paired with `SettingsModel<TRepository>` |

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "Implementing saves tutorial", "description": "Walk through configuring slots, backups, and persistence end to end.", "href": "/tutorials/save-system", "badge": "Tutorial"},
  {"title": "Bidirectional migrations tutorial", "description": "Build upgrade and downgrade migration graphs with lossy confirmation.", "href": "/tutorials/data-migration", "badge": "Tutorial"},
  {"title": "File storage", "description": "Learn about FileStorage, InMemoryStorage, IStorageBackup, and atomic replacement.", "href": "/game/storage", "badge": "Storage"},
  {"title": "Player settings", "description": "Manage AudioSettings, GraphicsSettings, and coalesced preference writes.", "href": "/game/setting", "badge": "Settings"}
]' />
