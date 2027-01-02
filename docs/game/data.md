---
title: "Data & Versioned Saves"
description: "Protect player progress with SHA-256 fingerprint-guarded UTF-8 documents, SaveMigrationGraph, transactional SaveCatalogStore, multi-slot GuardedSaveWorkflow, and zero-reflection JsonSaveDocumentCodec."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 10"
key_apis: ["VersionedDocumentStore<T>", "VersionedDocumentStoreOptions<T>", "AotJsonDocumentCodec", "CoalescedCheckpointSlot<T>", "GuardedDocumentSlot<T>", "SaveCatalogStore<TEntry, TPayload>", "GuardedSaveWorkflow", "GuardedSaveWorkflow<TProfile, TCheckpoint>", "SaveMigrationGraph", "SaveMigrationStep", "JsonSaveDocumentCodec", "UnifiedSettingsDataRepository", "DataRepositoryOptions"]
difficulty: "intermediate"
---

# Data & Versioned Saves {#overview}

Almost every game developer who ships a substantial title eventually runs into the same nightmare: a player puts thirty hours into a campaign, the process crashes or loses power mid-save, and the next launch opens a half-written JSON file. Or you ship a major update that refactors inventory and quests, and returning players either crash on load or—even worse—have their old save silently overwritten with blank defaults before anyone asks them.

GFramework separates low-level file I/O (see [File Storage & Snapshots](./storage.md)) from high-level persistence workflows. Whether you only need a single fingerprint-guarded profile file or a full multi-slot save repository with bidirectional migrations, lossless backups, and mod save isolation, you can adopt only the layer your game actually needs.

## When to use (and when not to use) {#when-to-use}

Pick the repository that fits your real persistence needs rather than over-engineering from day one:

| Your game scenario | Recommended type | When NOT to use it |
| --- | --- | --- |
| A single progression file (commander profile, roguelike mid-run checkpoint) that must never be silently corrupted or overwritten | `VersionedDocumentStore<T>` / `GuardedDocumentSlot<T>` | Upgrade to `SaveCatalogStore` or `GuardedSaveWorkflow` when coordinating multiple files |
| One catalog index document paired with independent slot payload files (UTF-8 or text) | `SaveCatalogStore<TEntry, TPayload>` | Overkill if your game only maintains a single file |
| Multi-slot heterogeneous document orchestration (3+ named slots with unified load, recovery inspection, and two-phase settlement) | `GuardedSaveWorkflow` | Use `GuardedSaveWorkflow<TProfile, TCheckpoint>` if you also need generational debounced checkpoint auto-saving |
| Two-tier "persistent profile + frequent mid-run auto-save checkpoint" loop (plus optional auxiliary named slots) | `GuardedSaveWorkflow<TProfile, TCheckpoint>` | Unnecessary if you don't settle run checkpoints back into a meta-profile |
| Versioned JSON envelope with upgrade/downgrade schema steps and mod payload blocks | `JsonSaveDocumentCodec` + `SaveMigrationGraph` | Don't build a full migration graph for a two-field prototype |
| Bundling audio, graphics, language, and keybinding preferences into one single-layer UTF-8 JSON file | `UnifiedSettingsDataRepository` | Keep gameplay progress in a document store or workflow, not inside player settings |

## Document-first schema migrations: `JsonSaveDocumentCodec` & `SaveMigrationGraph` {#repository}

When your game ships and evolves over multiple patches, **your current-version DTO should never carry legacy fields from old versions**. GFramework v5.0 consolidates persistence around zero-reflection `JsonSaveDocumentCodec` (explicit `IJsonTypeInfoResolver` / `JsonTypeInfo<T>`), `SaveMigrationGraph`, `VersionedDocumentStore<T>`, `SaveCatalogStore<TEntry, TPayload>`, and `GuardedSaveWorkflow` (see the [v5.0.0 Migration Guide](../guides/migration-v5.md) when migrating older repositories).

```csharp
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using GFramework.Game.Data;

var migrations = new SaveMigrationGraph([
    new SaveMigrationStep(
        fromVersion: 1,
        toVersion: 2,
        description: "Rename Coins to Gold and initialize Reputation.",
        convertAsync: static (block, _) =>
        {
            var json = (JsonObject)block.Data.DeepClone();
            json["Gold"] = json["Coins"]?.GetValue<int>() ?? 0;
            json.Remove("Coins");
            json["Reputation"] = 0;
            return Task.FromResult(new SaveDataBlock { Version = 2, Data = json });
        }),
]);

// Plan and convert a raw SaveDataBlock payload before deserializing into the current DTO
var oldBlock = new SaveDataBlock
{
    Version = 1,
    Data = new JsonObject { ["Chapter"] = 3, ["Coins"] = 150 },
};
var planned = migrations.Plan(fromVersion: 1, toVersion: 2);
var upgraded = await SaveMigrationGraph.ConvertAsync(oldBlock, planned).ConfigureAwait(false);
var current = JsonSaveDocumentCodec.DeserializeData(upgraded.Data, CampaignSaveJsonContext.Default.CampaignSaveData);

public sealed class CampaignSaveData
{
    public int Chapter { get; set; } = 1;
    public int Gold { get; set; }
    public int Reputation { get; set; }
}

[JsonSerializable(typeof(CampaignSaveData))]
internal sealed partial class CampaignSaveJsonContext : JsonSerializerContext;
```

::: tip How `SaveMigrationGraph` chooses a route
`SaveMigrationGraph` only traverses edges moving monotonically toward the target version and picks the unique **shortest path**. Use `TryPlan(fromVersion, toVersion, out var plan)` when probing reachability without exception overhead, and register synchronous in-place edges (`SaveMigrationStep.InPlace(...)` or `WithInPlaceStep(...)`) when mutating a `JsonObject` directly to avoid per-step `Task` allocations and deep clones. If two shortest paths tie in length, pass an explicit `versionPath` to `Plan`/`TryPlan`; register upgrade and downgrade edges separately, and set `isLossy: true` on any upward step that discards old data.
:::

### Using `JsonSaveDocumentCodec` with NativeAOT and trimming {#aot-save-codec}

In v5.0, `JsonSaveDocumentCodec` has **zero reflection fallbacks**—every constructor requires an explicit `IJsonTypeInfoResolver` (such as a source-generated `JsonSerializerContext`) or `JsonSerializerOptions` with a configured resolver, and also provides explicit `JsonTypeInfo<T>` overloads (`SerializeData<T>(T, JsonTypeInfo<T>)` and `DeserializeData<T>(JsonObject, JsonTypeInfo<T>)`). If you forget to register a save DTO in your context, it fails immediately with `InvalidOperationException` during testing instead of breaking only in release builds.

## Multi-slot coordination & recovery: `GuardedSaveWorkflow` {#load}

The non-generic `GuardedSaveWorkflow` lets you register any number of heterogeneous named `IGuardedDocumentSlot<T>` instances (`RegisterSlot<T>(slotId, slot)`), load all slots in deterministic order (`LoadAllAsync`), inspect `AnyRequiresRecovery` / `SlotsRequiringRecovery`, save or delete individual slots (`SaveSlotAsync<T>`, `DeleteSlotAsync`), and execute two-phase settlement (`SettleAsync<TPrimary>(primarySlotId, primaryData, clearSlotIds)`) with conflict-safe `RetryPendingCleanupsAsync()`.

## Mod payload blocks {#mod-data}

`SaveDocument.Mods` stores per-mod `SaveDataBlock` entries alongside `SaveDocument.Game` and `SaveDocument.Content`, allowing games that support mods to retain inactive mod data blocks untouched as opaque JSON across saves without executing disabled mod code.

## Single-file versioned documents & corruption recovery {#versioned-document-store}

If your game doesn't need multi-slot migration graphs and only needs to protect a single critical file (such as a meta-progression profile or active run checkpoint), `VersionedDocumentStore<T>` and its stateful wrapper `GuardedDocumentSlot<T>` are much lighter. They accept explicit `serialize` / `parse` delegates (ideal for `System.Text.Json` source generation) and use **SHA-256 fingerprints** to block concurrent overwrites and accidental destruction of corrupt files.

```mermaid
flowchart TD
    Load["LoadAsync()"] --> Status{"DocumentLoadStatus"}
    Status -->|Missing| Create["SaveAsync(value) -> atomic exclusive create"]
    Status -->|Valid| Save["SaveAsync(value) -> SHA-256 fingerprint check"]
    Status -->|Corrupt / IncompatibleVersion| Prompt["Preserve file & ask player to confirm reset"]
    Prompt -->|Player confirms| Recover["SaveAsync(value, confirmRecovery: true)"]
    Status -->|ReadFailed| Retry["Report I/O error & retry load"]
    Create --> Outcome{"DocumentSaveStatus"}
    Save --> Outcome
    Recover --> Outcome
    Outcome -->|Saved| Refresh["Refresh observed fingerprint"]
    Outcome -->|Conflict| Reload["Concurrent change detected -> reload"]
    Outcome -->|WriteFailed| Err["Report write failure"]
```

`LoadAsync` classifies every read into five explicit `DocumentLoadStatus` states so you never have to guess from raw exceptions:

- `Missing`: file or parent directory does not exist; ready to create (using `IStorage.TryCreateSnapshotAsync` with OS-level `FileMode.CreateNew` atomically).
- `Valid`: parsed and validated; returns `Value` and its SHA-256 `Fingerprint`.
- `IncompatibleVersion`: schema version is unsupported; original bytes stay untouched until `confirmRecovery: true`.
- `Corrupt`: empty, truncated JSON, or invalid structure; original bytes stay untouched so the player can export or explicitly confirm a reset.
- `ReadFailed`: permissions or disk I/O error prevented reading; retry `LoadAsync` before attempting any write.

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;

var storage = new InMemoryStorage();
using var slot = new GuardedDocumentSlot<ProfileDoc>(
    storage,
    "profile/campaign.json",
    static doc => JsonSerializer.Serialize(doc, ProfileJsonContext.Default.ProfileDoc),
    static raw =>
    {
        try
        {
            var doc = JsonSerializer.Deserialize(raw, ProfileJsonContext.Default.ProfileDoc);
            if (doc is null)
                return DocumentParseResult.Corrupt<ProfileDoc>("Profile document was empty.");
            if (doc.SchemaVersion != 1)
                return DocumentParseResult.IncompatibleVersion<ProfileDoc>($"Unsupported version: {doc.SchemaVersion}");
            return DocumentParseResult.Valid(doc);
        }
        catch (JsonException ex)
        {
            return DocumentParseResult.Corrupt<ProfileDoc>(ex.Message);
        }
    });

var loaded = await slot.LoadAsync().ConfigureAwait(false);
if (loaded.RequiresRecoveryConfirmation)
{
    // Pass confirmRecovery: true only after the player explicitly confirms resetting the broken file
    await slot.SaveAsync(new ProfileDoc(), confirmRecovery: true).ConfigureAwait(false);
}
else if (loaded.CanWriteWithoutConfirmation)
{
    var profile = loaded.Value ?? new ProfileDoc();
    profile.UnlockedStages += 1;
    await slot.SaveAsync(profile).ConfigureAwait(false);
}

public sealed class ProfileDoc
{
    public int SchemaVersion { get; set; } = 1;
    public int UnlockedStages { get; set; } = 1;
}

[JsonSerializable(typeof(ProfileDoc))]
internal sealed partial class ProfileJsonContext : JsonSerializerContext;
```

### Higher-level workflows: `SaveCatalogStore` & `GuardedSaveWorkflow` {#catalog-and-guarded-workflow}

- **`SaveCatalogStore<TEntry, TPayload>`**: coordinates a catalog index document plus per-slot payload files with transactional rollback, supporting both UTF-8 `ReadOnlyMemory<byte>` and `string` delegate constructors. Every `slotId` must map to a unique normalized `payloadKey`; if writing the catalog fails or is canceled, both the in-memory entry and previous payload snapshot are rolled back. Set `OffloadSerialization = true` to forward background serialization to both the catalog slot and per-slot payload stores.
- **Zero-UTF-16 byte pipelines, AOT codecs & additive fast-path migrations**: Pair `AotJsonDocumentCodec.CreateVersionedUtf8<T>` (with `AotJsonDocumentCodec.WithRelaxedUtf8Escaping` for compact non-ASCII UTF-8) with `VersionedDocumentStore<T>` or `GuardedDocumentSlot<T>` to get zero-allocation root-version pre-checking before deserialization. For pure additive schema upgrades, configure `VersionedDocumentStoreOptions<T>.IsCompatibleReadVersion` and `PostDeserializeMigrate` to bypass full `JsonNode` DOM round-trips while keeping `SaveMigrationGraph` for structural migrations.
- **Turnkey debounced checkpoints (`CoalescedCheckpointSlot<T>`)**: Wrap `IStorage`, `VersionedDocumentStore<T>`, `GuardedDocumentSlot<T>`, debounced latest-wins writes, and `.bak`/`.corrupt` sidecar protection in a single `IAsyncDisposable` facade exposing `IsDirty`, `MarkDirty(bool highPriority)`, `LoadAsync`, `StepAutosaveAsync`, `FlushAsync`, and `ClearAsync`.
- **`GuardedSaveWorkflow` & `GuardedSaveWorkflow<TProfile, TCheckpoint>`**: use non-generic `GuardedSaveWorkflow` for arbitrary heterogeneous named slots, or `GuardedSaveWorkflow<TProfile, TCheckpoint>` (which also supports auxiliary named slots via `RegisterSlot<T>`) for roguelike/campaign loops combining a permanent profile with mid-run checkpoints. Pairing `AutoSaveDebounceOptions(IdleSeconds, MinIntervalSeconds, MaxDirtyAgeSeconds)` with `CanSavePredicate` and `TryStepAutoSave` provides idle coalescing, minimum-interval throttling, max-dirty-age anti-starvation, revision short-circuiting, and automatic dirty-state restoration when a write fails or conflicts; critical milestones can bypass debounce timers via `TryFlushAutoSaveImmediate`.

### Pure-core debounce policy (`DirtyFlushDebouncePolicy`) {#dirty-flush-debounce-policy}

When your pure C# simulation or domain layer (`GF_Arch_001`) cannot reference `GFramework.Game`, use `DirtyFlushDebouncePolicy` and `DirtyFlushDebounceOptions` from `GeWuYou.GFramework.Gameplay.Common` (`GFramework.Gameplay.Common.Persistence`) to track dirty revisions, idle coalescing, minimum flush intervals, and max-dirty-age anti-starvation with zero engine or DI dependencies:

```csharp
using GFramework.Gameplay.Common.Persistence;

var policy = new DirtyFlushDebouncePolicy(
    new DirtyFlushDebounceOptions(IdleSeconds: 2.0, MinIntervalSeconds: 5.0, MaxDirtyAgeSeconds: 30.0));

policy.MarkDirty(revision: 42);
if (policy.ShouldFlush(deltaSeconds: 2.1) && policy.TryReserveFlush(out var rev))
{
    var saved = TryPersistSnapshot(rev);
    if (saved)
        policy.NotifyFlushSucceeded(rev);
    else
        policy.NotifyFlushFailed(rev); // Restores dirty state for retry unless superseded
}
```

```csharp
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;

var storage = new InMemoryStorage();
var migrations = new SaveMigrationGraph(
[
    new SaveMigrationStep(1, 2, "Add default score field", static (block, _) =>
    {
        var next = block.Clone();
        next.Version = 2;
        next.Data["score"] = 0;
        return Task.FromResult(next);
    }),
]);

using var profileSlot = new GuardedDocumentSlot<ProfileDoc>(
    storage,
    "profile.json",
    SerializeProfileUtf8,
    ParseProfileUtf8,
    migrationGraph: migrations);
using var checkpointSlot = new GuardedDocumentSlot<RunCheckpoint>(
    storage,
    "checkpoint.json",
    SerializeCheckpointUtf8,
    ParseCheckpointUtf8);

using var workflow = new GuardedSaveWorkflow<ProfileDoc, RunCheckpoint>(
    profileSlot,
    checkpointSlot,
    new AutoSaveDebounceOptions(IdleSeconds: 2.0, MinIntervalSeconds: 5.0, MaxDirtyAgeSeconds: 30.0),
    canSavePredicate: () => !isTransitioningScene);

await workflow.LoadAllAsync().ConfigureAwait(false);
workflow.MarkAutoSaveDirty(revision: state.Revision);

// Drive debounced saves in your update loop; failed/conflicted writes stay dirty for automatic retry
if (workflow.TryStepAutoSave(deltaSeconds, () => state.CaptureCheckpoint(), out var saveTask))
{
    await saveTask.ConfigureAwait(false);
}

// Critical milestones (boss kill, focus loss) bypass debounce timers immediately
if (workflow.TryFlushAutoSaveImmediate(() => state.CaptureCheckpoint(), out var urgentTask, revision: state.Revision))
{
    await urgentTask.ConfigureAwait(false);
}
```

- **Offloading large save serialization**: set `OffloadSerialization = true` on `VersionedDocumentStore<T>`, `GuardedDocumentSlot<T>`, or `SaveCatalogStore<TEntry, TPayload>` to run your serialization delegate on the thread pool so large saves don't stall the render frame (your caller must not mutate the object until saving finishes).
- **Read-only latch on corrupt settings**: configuring `DataRepositoryOptions.LatchReadOnlyOnCorruptLoad = true` on `UnifiedSettingsDataRepository` locks the repository read-only (`IsReadOnlyLatched == true`) on corrupt loads so auto-saves cannot clobber the broken file until the player confirms recovery via `await ClearReadOnlyLatchAsync(...)` (see [Player Settings](./setting.md)).

## Coalesced background writes, sidecar preservation & catalog maintenance {#coalescing-and-maintenance}

When gameplay state updates rapidly (inventory edits, continuous progression stats, or frequent checkpoint triggers), use `CoalescingDocumentWriter<T>` to funnel bursts through a single latest-wins background channel without dropping the final state:

```csharp
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;

using var slot = new GuardedDocumentSlot<ProfileDoc>(
    storage,
    "profile.json",
    SerializeProfileUtf8,
    ParseProfileUtf8)
{
    PreserveBackupSnapshot = true,
    PreserveCorruptSnapshot = true,
};

// Always observe the slot before writing so GuardedDocumentSlot tracks the latest fingerprint
var loadResult = await slot.LoadAsync().ConfigureAwait(false);
if (loadResult.Status is not (DocumentLoadStatus.Valid or DocumentLoadStatus.Missing))
{
    throw new InvalidOperationException($"Cannot start background saves while profile status is {loadResult.Status}.");
}

await using var writer = CoalescingDocumentWriter.ForSlot(
    slot,
    onWriteError: ex => logger.LogWarning(ex, "Background profile save failed."));

// Always enqueue immutable or cloned snapshots; intermediate pending snapshots coalesce into the latest one
writer.Enqueue(state.CaptureImmutableProfileSnapshot());

// Wait for all enqueued writes up to this point before scene transitions or quitting
await writer.FlushPendingWritesAsync().ConfigureAwait(false);
```

- **Snapshot ownership & shutdown**: Pass immutable or deep-copied snapshots to `Enqueue` so gameplay mutations never race with background serialization. Call `await writer.DisposeAsync()` during graceful shutdown to drain the latest pending write (if no `onWriteError` callback was configured, any unobserved final write exception is rethrown from `DisposeAsync`); synchronous `Dispose()` cancels in-flight work without blocking UI threads.
- **Opt-in `.bak` and `.corrupt` sidecars**: Enabling `PreserveBackupSnapshot` and `PreserveCorruptSnapshot` on `VersionedDocumentStore<T>` or `GuardedDocumentSlot<T>` preserves the last known good bytes in `<key>.bak` (readable via `LoadBackupAsync`) and moves rejected corrupt bytes into `<key>.corrupt` on best-effort basis without failing fallback recovery.
- **Catalog maintenance (`SaveCatalogStore<TEntry, TPayload>`)**:
  - Use `SaveCatalogStoreCodec.CreateJsonEnvelopeUtf8(...)` to persist an optional `SaveCatalogHeader` (`FormatVersion`, `ActiveSlotId`, `UpdatedAtUtc`, `Metadata`) while remaining backward-compatible with legacy bare-array catalog JSON.
  - Update slot metadata or the catalog header without rewriting payload files via `UpdateEntryMetadataAsync` (which enforces exact ordinal payload-key preservation) and `UpdateCatalogHeaderAsync`.
  - Configure `MaxEntries`, `IsPinnedPredicate`, and `EvictionOrderComparer` for automatic or explicit (`ApplyRetentionAsync`) retention pruning, wire `PayloadMigrationGraph` + `PayloadTargetVersion` for transparent slot payload migration, and reclaim unreferenced files safely with `SweepOrphanPayloadsAsync` (which refreshes the catalog from storage under lock before deleting and refuses to sweep when the catalog is corrupt).

## Common pitfalls {#common-pitfalls}

::: warning Pitfall 1: Overwriting corrupt saves with fresh defaults automatically
When `LoadAsync` fails, immediately creating `new SaveData()` and saving over the slot destroys a player's original bytes even when the root cause was a transient permission issue or a newer patch format. With `GuardedDocumentSlot<T>`, always surface `Corrupt` and `IncompatibleVersion` to the player and pass `confirmRecovery: true` only after explicit confirmation.
:::

- **Pitfall 2: Instantiating multiple `FileStorage` objects for the same directory**
  In-process key gates inside `VersionedDocumentStore<T>` only coordinate callers that share the **exact same `IStorage` instance and key**. Create one backing storage singleton in your composition root and register it as `IStorage` via `DocumentStorageExtensions.AddDocumentStorage(storage)`.
- **Pitfall 3: Running two game processes against the same save directory**
  Slot gates and key locks are in-process synchronization primitives (aside from OS-level `FileMode.CreateNew` for `Missing` files). If your game permits multiple concurrent client instances sharing one user directory, coordinate with an external inter-process lock or separate per-instance directories.

## Key API summary {#api-summary}

| Type | Namespace | Responsibility |
| --- | --- | --- |
| `JsonSaveDocumentCodec` | `GFramework.Game.Data` | Strict UTF-8 JSON envelope & DTO codec enforcing zero-reflection `IJsonTypeInfoResolver` / `JsonTypeInfo<T>` |
| `AotJsonDocumentCodec` | `GFramework.Game.Data` | Source-generated UTF-8 versioned codec factory with root-version pre-checking and relaxed UTF-8 escaping |
| `SaveMigrationGraph` | `GFramework.Game.Data` | Monotonic shortest-path schema upgrade/downgrade planner (`Plan` / `TryPlan`) with async and synchronous in-place converters |
| `VersionedDocumentStore<T>` | `GFramework.Game.Data` | Single-file UTF-8/text document store with SHA-256 fingerprint guards, `VersionedDocumentStoreOptions<T>` additive fast-path, optional `SaveMigrationGraph`, and `OffloadSerialization` |
| `GuardedDocumentSlot<T>` | `GFramework.Game.Data` | Stateful single-slot wrapper that tracks and refreshes the latest `Observed` fingerprint and optional `.bak`/`.corrupt` sidecars |
| `CoalescedCheckpointSlot<T>` | `GFramework.Game.Data` | Turnkey `IAsyncDisposable` checkpoint facade combining debounced latest-wins persistence and `.bak`/`.corrupt` sidecar protection |
| `CoalescingDocumentWriter<T>` | `GFramework.Game.Data` | Single-channel latest-wins background write queue with `FlushPendingWritesAsync` and graceful `DisposeAsync` drain |
| `SaveCatalogStore<TEntry, TPayload>` | `GFramework.Game.Data` | Concurrency-gated catalog store with `SaveCatalogHeader`, header-only updates, pinned retention eviction, payload migrations, and orphan sweeps |
| `GuardedSaveWorkflow` | `GFramework.Game.Data` | Multi-slot heterogeneous guarded workflow with unified loading, recovery inspection, and two-phase settlement |
| `GuardedSaveWorkflow<TProfile, TCheckpoint>` | `GFramework.Game.Data` | Coalesced mid-run checkpoint auto-saves, generation-safe settlement, and auxiliary named slots |

## Where to go next {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "File Storage & Snapshots", "description": "Explore async-only FileStorage, ScopedStorage, StorageSnapshot, and atomic replacement.", "href": "/game/storage", "badge": "Storage"},
  {"title": "Player Settings", "description": "Manage player preferences with SettingsModel, SettingsSystem, and read-only corruption latching.", "href": "/game/setting", "badge": "Settings"},
  {"title": "Implement Versioned Saves Tutorial", "description": "Build a multi-slot save flow with backups and loading step by step.", "href": "/tutorials/save-system", "badge": "Tutorial"},
  {"title": "Migrate Versioned Saves Tutorial", "description": "Author upgrade, downgrade, and lossy-confirmation migration graphs.", "href": "/tutorials/data-migration", "badge": "Tutorial"}
]' />
