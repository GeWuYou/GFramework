---
title: "Data & Versioned Saves"
description: "Protect player progress with atomic, versioned save repositories and SHA-256 fingerprint-guarded documents, complete with migrations, mod save blocks, and corruption recovery."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["SaveRepository<TSaveData>", "SaveRepositoryOptions<TSaveData>", "SaveConfiguration", "SaveMigrationGraph", "SaveMigrationStep", "PreparedSave<TSaveData>", "ModSavePolicy", "VersionedDocumentStore<T>", "GuardedDocumentSlot<T>", "SaveCatalogStore<TEntry, TPayload>", "GuardedSaveWorkflow<TProfile, TCheckpoint>", "JsonSaveDocumentCodec", "UnifiedSettingsDataRepository", "DataRepository", "DataRepositoryOptions"]
difficulty: "intermediate"
---

# Data & Versioned Saves {#overview}

Almost every game developer who ships a substantial title eventually runs into the same nightmare: a player puts thirty hours into a campaign, the process crashes or loses power mid-save, and the next launch opens a half-written JSON file. Or you ship a major update that refactors inventory and quests, and returning players either crash on load or—even worse—have their old save silently overwritten with blank defaults before anyone asks them.

GFramework separates low-level file I/O (see [File Storage & Snapshots](./storage.md)) from high-level persistence workflows. Whether you only need a single fingerprint-guarded profile file or a full multi-slot save repository with bidirectional migrations, lossless backups, and mod save isolation, you can adopt only the layer your game actually needs.

## When to use (and when not to use) {#when-to-use}

Pick the repository that fits your real persistence needs rather than over-engineering from day one:

| Your game scenario | Recommended type | When NOT to use it |
| --- | --- | --- |
| Saving a lightweight cache or one-off export | `DataRepository` | Skip when you need schema migrations, concurrent overwrite protection, or lossless backups |
| A single progression file (commander profile, roguelike mid-run checkpoint) that must never be silently corrupted or overwritten | `VersionedDocumentStore<T>` / `GuardedDocumentSlot<T>` | Upgrade to `SaveRepository<TSaveData>` once you need multi-slot migration graphs or mod save blocks |
| One catalog index document paired with independent slot payload files | `SaveCatalogStore<TEntry, TPayload>` | Overkill if your game only maintains a single file |
| Two-tier "persistent profile + frequent mid-run auto-save checkpoint" loop | `GuardedSaveWorkflow<TProfile, TCheckpoint>` | Unnecessary if you don't settle run checkpoints back into a meta-profile |
| Multi-slot saves with upgrade/downgrade migration graphs, pre-commit backups, content-pack checks, and mod data blocks | `SaveRepository<TSaveData>` | Don't build a full migration graph for a two-field game jam prototype |
| Bundling audio, graphics, language, and keybinding preferences into one file | `UnifiedSettingsDataRepository` | Keep gameplay progress in a document or save repository, not inside player settings |

## Multi-slot versioned saves: `SaveRepository<TSaveData>` {#repository}

When your game ships and evolves over multiple patches, **your current-version DTO should never carry legacy fields from old versions**. `SaveRepository<TSaveData>` is document-first: every migration runs on raw `SaveDataBlock` payloads before deserializing into `TSaveData`, so your active model only ever describes the current schema.

Composing `SaveRepository<TSaveData>` requires three explicit pieces:

1. **A backing store implementing `IStorageBackup`**: such as `FileStorage`, `GodotFileStorage`, or `InMemoryStorage` in tests.
2. **`SaveConfiguration`**: declares the save root (for example `"saves"`), slot directory prefix (`"slot_"`), and file name (`"save.json"`).
3. **`SaveRepositoryOptions<TSaveData>`**: `GameId` and `CurrentVersion` are `required`, alongside an optional zero-reflection `Codec`, `Migrations` graph, `Validate` callback, `Content` policy, and active `ModPolicies`.

```csharp
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

using var storage = new FileStorage("GameData", new JsonSerializer(), ".json");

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

            return Task.FromResult(new SaveDataBlock
            {
                Version = 2,
                Data = json,
            });
        }),
]);

var options = new SaveRepositoryOptions<CampaignSaveData>
{
    GameId = "starlight-frontier",
    CurrentVersion = 2,
    Codec = JsonSaveDocumentCodec.Create(CampaignSaveJsonContext.Default),
    Migrations = migrations,
    Validate = static data =>
    {
        if (data.Chapter < 1)
            throw new InvalidDataException("Chapter must be at least 1.");
    },
};

var saves = new SaveRepository<CampaignSaveData>(
    storage,
    new SaveConfiguration { SaveRoot = "saves", SaveSlotPrefix = "slot_", SaveFileName = "save.json" },
    options);

await saves.SaveAsync(slot: 1, new CampaignSaveData { Chapter = 3, Gold = 450, Reputation = 12 })
    .ConfigureAwait(false);

public sealed class CampaignSaveData : IData
{
    public int Chapter { get; set; } = 1;
    public int Gold { get; set; }
    public int Reputation { get; set; }
}

[JsonSerializable(typeof(CampaignSaveData))]
internal sealed partial class CampaignSaveJsonContext : JsonSerializerContext;
```

::: tip How `SaveMigrationGraph` chooses a route
`SaveMigrationGraph` only traverses edges moving monotonically toward the target version and picks the unique **shortest path**. If two shortest paths tie in length, it refuses to guess and asks you to pass an explicit `versionPath` to `PrepareLoadAsync(slot, versionPath)`. Register upgrade and downgrade edges separately, and set `isLossy: true` on any upward step that discards old data so the load UI prompts the player before committing.
:::

### Using `JsonSaveDocumentCodec` with NativeAOT and trimming {#aot-save-codec}

If you ship trimmed or NativeAOT builds, construct the codec with `JsonSaveDocumentCodec.Create(MySaveJsonContext.Default)` using a source-generated `JsonSerializerContext`.

Once an explicit `IJsonTypeInfoResolver` is supplied, the codec resolves every payload strictly through `JsonTypeInfo<T>` with zero reflection fallback. If you forget to register a save DTO in your context, it fails immediately with `InvalidOperationException` during testing instead of breaking only in release builds.

## Two-phase load, migration confirmation, and lossless backups {#load}

Players rarely mind that an old save needs migrating—what makes them furious is when a downgrade or missing DLC silently strips items and overwrites the original bytes. `SaveRepository<TSaveData>` prevents that by splitting loading into **Prepare** and **Commit**: preparation runs purely in memory with zero disk writes and zero live-world mutations; only after the player approves and you call commit does the repository save a byte-for-byte backup and atomically replace the slot.

```mermaid
flowchart TD
    Exists["ExistsAsync(slot)"] -->|Direct load| Load["LoadAsync(slot)"]
    Load -->|Current version & content match| World["Restore game world directly"]
    Load -->|Throws SavePreparationRequiredException| Prep["PrepareLoadAsync(slot)"]
    Exists -->|Recommended: inspect first| Prep
    Prep --> Candidate["PreparedSave (original fingerprint + candidate bytes + Issues)"]
    Candidate --> Confirm{"RequiresConfirmation?"}
    Confirm -->|Yes: downgrade / lossy step / content repair| Prompt["Show Issues & MigrationPath to player"]
    Prompt -->|Player approves| CommitCheck{"RequiresCommit?"}
    Prompt -->|Player cancels| Abort["Abort load; disk file untouched"]
    Confirm -->|No| CommitCheck
    CommitCheck -->|Yes| Commit["CommitPreparedAsync(slot, prepared)"]
    Commit --> Backup["Verify fingerprint -> write lossless backup -> atomic replace"]
    Backup --> World
    CommitCheck -->|No| World
    Restore["RestoreBackupAsync(slot, backupKey)"] -. "Roll back original bytes if needed" .-> Exists
```

The safest end-to-end load flow in practice:

1. Use `await saves.ExistsAsync(slot)` on the title screen to decide whether to enable "Continue".
2. When the player picks a slot, call `var prepared = await saves.PrepareLoadAsync(slot)` (or call `LoadAsync` and handle `SavePreparationRequiredException<TSaveData>` via `ex.Prepared`).
3. Check `prepared.RequiresConfirmation`: when `true` (downgrades, `isLossy: true` migrations, or content-pack recovery), display `prepared.Issues` and `prepared.MigrationPath` in a confirmation dialog.
4. Check `prepared.RequiresCommit`: when `true`, call `var committed = await saves.CommitPreparedAsync(slot, prepared)` and load the world from `committed.Data`; otherwise load directly from `prepared.Data`.
5. If a player wants to roll back to the pre-migration bytes, call `RestoreBackupAsync(slot, backupKey)` and re-run the normal load flow.

::: info Isolation guarantee on `PreparedSave<TSaveData>.Data`
Each read of `prepared.Data` returns an independent clone, so mutating fields while previewing a save card can never corrupt the verified candidate bytes waiting to be committed.
:::

## Mod save isolation and retention {#mod-data}

When a player runs a dozen mods, temporarily disables one to debug a conflict, and saves their game, wiping that disabled mod's save data is a terrible user experience. `SaveRepository<TSaveData>` solves this via `ModSavePolicy` and `ModSaveSession`:

- **Declare active mod policies**: add `new ModSavePolicy(modId, currentVersion, migrations)` entries to `SaveRepositoryOptions<TSaveData>.ModPolicies`, giving each mod its own schema version and migration graph.
- **Preserve inactive mods automatically**: on load, blocks belonging to currently disabled mods remain intact as opaque raw blocks inside `prepared.ModState`—missing mod code is never executed and its data is never silently dropped.
- **Scoped write isolation**: call `saves.CreateModState()` for a new run, or reuse `prepared.ModState` when continuing. Each active mod writes only through its own `ModSaveScope` and cannot overwrite another mod's block.
- **Single atomic document**: call `await saves.SaveDocumentAsync(slot, data, modState)` to commit core game data and all mod blocks together in one atomic file replacement.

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

- `Missing`: file or parent directory does not exist; ready to create (when the backing store implements `IExclusiveSnapshotStorage`, creation uses OS-level `FileMode.CreateNew` atomically).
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
                return DocumentParseResult<ProfileDoc>.Corrupt("Profile document was empty.");
            if (doc.SchemaVersion != 1)
                return DocumentParseResult<ProfileDoc>.IncompatibleVersion($"Unsupported version: {doc.SchemaVersion}");
            return DocumentParseResult<ProfileDoc>.Valid(doc);
        }
        catch (JsonException ex)
        {
            return DocumentParseResult<ProfileDoc>.Corrupt(ex.Message);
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

- **`SaveCatalogStore<TEntry, TPayload>`**: coordinates a catalog index document plus per-slot payload files with transactional rollback. Every `slotId` must map to a unique normalized `payloadKey`; if writing the catalog fails or is canceled, both the in-memory entry and previous payload snapshot are rolled back. Set `OffloadSerialization = true` to forward background serialization to both the catalog slot and per-slot payload stores.
- **Zero-UTF-16 byte pipelines & single-file migrations**: `VersionedDocumentStore<T>` and `GuardedDocumentSlot<T>` provide `IStorageBackup` + `ReadOnlyMemory<byte>` constructors that bypass UTF-16 `string` intermediate allocations, and accept an optional `SaveMigrationGraph` (with `TargetVersion` and `VersionPropertyName`) to migrate older JSON payloads in memory while preserving the on-disk fingerprint for guarded write-back.
- **`GuardedSaveWorkflow<TProfile, TCheckpoint>` (interface slots & debounced retries)**: accepts `IGuardedDocumentSlot<T>` (while preserving concrete `GuardedDocumentSlot<T>` constructor and `ProfileSlot`/`CheckpointSlot` property compatibility, and exposing `ProfileDocumentSlot`/`CheckpointDocumentSlot` for custom interface implementations) for roguelike/campaign loops combining a permanent profile with mid-run checkpoints. Pairing `AutoSaveDebounceOptions(IdleSeconds, MinIntervalSeconds, MaxDirtyAgeSeconds)` with `CanSavePredicate` and `TryStepAutoSave` provides idle coalescing, minimum-interval throttling, max-dirty-age anti-starvation, revision short-circuiting, and automatic dirty-state restoration when a write fails or conflicts; critical milestones can bypass debounce timers via `TryFlushAutoSaveImmediate`.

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
- **Read-only latch on corrupt settings**: configuring `DataRepositoryOptions.LatchReadOnlyOnCorruptLoad = true` on `UnifiedSettingsDataRepository` locks the repository read-only (`IsReadOnlyLatched == true`) on corrupt loads so auto-saves cannot clobber the broken file until the player confirms recovery via `ClearReadOnlyLatch(...)` (see [Player Settings](./setting.md)).

## Common pitfalls {#common-pitfalls}

::: warning Pitfall 1: Overwriting corrupt saves with fresh defaults automatically
When `LoadAsync` fails, immediately creating `new SaveData()` and saving over the slot destroys a player's original bytes even when the root cause was a transient permission issue or a newer patch format. With `GuardedDocumentSlot<T>`, always surface `Corrupt` and `IncompatibleVersion` to the player and pass `confirmRecovery: true` only after explicit confirmation.
:::

- **Pitfall 2: Instantiating multiple `FileStorage` objects for the same directory**
  In-process key gates inside `VersionedDocumentStore<T>` only coordinate callers that share the **exact same `IStorage` instance and key**. Create one backing storage singleton in your composition root and register it as both `IStorage` and `IStorageBackup` via `DocumentStorageExtensions.AddDocumentStorage(storage)`.
- **Pitfall 3: Running two game processes against the same save directory**
  Slot gates and key locks are in-process synchronization primitives (aside from OS-level `FileMode.CreateNew` for `Missing` files). If your game permits multiple concurrent client instances sharing one user directory, coordinate with an external inter-process lock or separate per-instance directories.
- **Pitfall 4: Shipping trimmed/NativeAOT builds with the default reflection codec**
  `new JsonSaveDocumentCodec()` without a `TypeInfoResolver` falls back to reflection-based serialization. Switch to `JsonSaveDocumentCodec.Create(MyJsonContext.Default)` early so missing DTO registrations fail fast during development.

## Key API summary {#api-summary}

| Type | Namespace | Responsibility |
| --- | --- | --- |
| `SaveRepository<TSaveData>` | `GFramework.Game.Data` | Multi-slot versioned saves, migration graphs, lossless backups, and mod data blocks |
| `SaveRepositoryOptions<TSaveData>` | `GFramework.Game.Data` | Configures `GameId`, `CurrentVersion`, `Codec`, `Migrations`, `Validate`, `Content`, and `ModPolicies` |
| `PreparedSave<TSaveData>` | `GFramework.Game.Data` | Side-effect-free preparation result carrying original fingerprint, `Issues`, `MigrationPath`, `RequiresConfirmation`, and `ModState` |
| `JsonSaveDocumentCodec` | `GFramework.Game.Data` | Strict UTF-8 JSON envelope & DTO codec supporting zero-reflection `IJsonTypeInfoResolver` |
| `VersionedDocumentStore<T>` | `GFramework.Game.Data` | Single-file document store with SHA-256 fingerprint guards and optional `OffloadSerialization` |
| `GuardedDocumentSlot<T>` | `GFramework.Game.Data` | Stateful single-slot wrapper that tracks and refreshes the latest `Observed` fingerprint |
| `SaveCatalogStore<TEntry, TPayload>` | `GFramework.Game.Data` | Transactional catalog index paired with per-slot payload files |
| `GuardedSaveWorkflow<TProfile, TCheckpoint>` | `GFramework.Game.Data` | Coalesced mid-run checkpoint auto-saves and generation-safe settlement into a main profile |

## Where to go next {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "File Storage & Snapshots", "description": "Explore FileStorage, strict-LSP ScopedStorage types, IStorageBackup, and atomic replacement.", "href": "/game/storage", "badge": "Storage"},
  {"title": "Player Settings", "description": "Manage player preferences with SettingsModel, SettingsSystem, and read-only corruption latching.", "href": "/game/setting", "badge": "Settings"},
  {"title": "Implement Versioned Saves Tutorial", "description": "Build a multi-slot save flow with backups and loading step by step.", "href": "/tutorials/save-system", "badge": "Tutorial"},
  {"title": "Migrate Versioned Saves Tutorial", "description": "Author upgrade, downgrade, and lossy-confirmation migration graphs.", "href": "/tutorials/data-migration", "badge": "Tutorial"}
]' />
