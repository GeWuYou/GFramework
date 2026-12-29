---
title: "Migrate Versioned Saves"
description: "Define lossless upgrades and lossy downgrades with SaveMigrationStep and SaveMigrationGraph, confirm risky changes, and commit safely."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot"]
host: "Godot 4.8 .NET (net10.0) / .NET"
key_apis: ["SaveMigrationStep", "SaveMigrationGraph", "SaveDataBlock", "JsonSaveDocumentCodec", "VersionedDocumentStore<T>", "GuardedSaveWorkflow"]
difficulty: "intermediate"
---

# Migrate Versioned Saves {#overview}

Save formats inevitably evolve as a game adds mechanics, refactors fields, or lets players switch between beta and stable builds. Rather than scattering `if (version < 2)` conditionals across your gameplay DTOs, GFramework models schema evolution as pure JSON-block transformations (`SaveMigrationStep`) connected in a `SaveMigrationGraph`, paired with a two-phase prepare/commit flow so players confirm lossy changes before any file on disk is overwritten.

```mermaid
flowchart LR
    V1["v1 Sparse Save"] -- "Lossless Step (1 -> 2)" --> V2["v2 Current Schema (Complete Board)"]
    V3["v3 Future / Beta Save"] -- "Lossy Step (3 -> 2, isLossy: true)" --> V2
    V2 --> Prepare["PrepareLoadAsync()"]
    Prepare --> Check{"Requires Confirmation?"}
    Check -- "Declined" --> Abort["Keep Original File Untouched"]
    Check -- "Confirmed" --> Commit["Backup Original -> CommitPreparedAsync()"]
```

## Prerequisites & Goal

- **Prerequisites**: Familiarity with [Implement saves](./save-system.md) and [versioned save repositories](../game/data.md).
- **Goal**: Build a `SaveMigrationGraph` with both an upgrade step (`1 -> 2`) and a lossy downgrade step (`3 -> 2`), and walk through the safe `PrepareLoadAsync` → confirmation → `CommitPreparedAsync` sequence.

## Define conversions {#migration}

Each `SaveMigrationStep` transforms a historical `SaveDataBlock` (without constructing live game DTOs or Godot nodes), clones the `JsonObject` so the input stays immutable, and returns a new `SaveDataBlock` stamped with the output version. Mark any step that drops data (such as removing an unsupported future mode during a `3 -> 2` downgrade) with `isLossy: true`:

<<< ../../Samples/DodgeTheCreeps/DodgeProgressMigration.cs{csharp}

::: warning Keep Migration Steps Pure
Never mutate `block.Data` in place or touch disk/engine APIs inside a `SaveMigrationStep`. Always work on `(JsonObject)block.Data.DeepClone()` and respect `cancellationToken` so an aborted load never corrupts state.
:::

## Prepare and commit {#commit}

Wire the graph into `VersionedDocumentStore<T>` or your game save store (built on `JsonSaveDocumentCodec` + `IStorage`), then split loading into two explicit phases:

1. **Prepare (`PrepareLoadAsync`)**: Reads the save slot, locates the shortest path in `SaveMigrationGraph` from the stored version to the current version, and executes conversions in memory. Nothing on disk has changed yet.
2. **Inspect & confirm**: Check whether the prepared result requires player confirmation (triggered automatically when any traversed step has `isLossy: true` or when content packs are missing). If the player declines, exit cleanly — the original save file remains untouched.
3. **Commit (`CommitPreparedAsync`)**: Writes a lossless backup of the original bytes first, atomically replaces the save slot with the migrated document, and returns the hydrated `T` snapshot to restore gameplay.

## Verification

Test three critical scenarios in your project (and inspect how `Samples/DodgeTheCreeps` exercises them via `--persistence-smoke`):
- **Upgrade (`v1 -> v2`)**: Loads old sparse data, populates defaults cleanly, and commits the updated schema.
- **Lossy downgrade (`v3 -> v2`)**: Surfaces confirmation before commit; declining leaves the original `v3` file byte-for-byte unchanged, while confirming writes a backup and commits `v2`.
- **Missing content**: Prompts for recovery/backup rather than crashing during world restoration.

```bash
godot --headless --path Samples/DodgeTheCreeps -- --persistence-smoke
```

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Implement Saves", "description": "Review DodgeProgress snapshot design and JsonSaveDocumentCodec / VersionedDocumentStore setup.", "href": "/tutorials/save-system", "badge": "Saves" },
  { "title": "Versioned Save Repositories", "description": "Explore full PrepareLoadAsync results, backups, and slot policies.", "href": "/game/data", "badge": "Reference" },
  { "title": "Godot Storage Paths", "description": "Learn how GodotFileStorage backs up exact bytes with StorageSnapshot.", "href": "/godot/storage", "badge": "Storage" }
]' />
