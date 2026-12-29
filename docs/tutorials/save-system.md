---
title: "Implement Saves"
description: "Design a recoverable IData snapshot, persist it atomically with GodotFileStorage, JsonSaveDocumentCodec, and SaveMigrationGraph, and continue cleanly across restarts."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["IData", "JsonSaveDocumentCodec", "SaveMigrationGraph", "VersionedDocumentStore<T>", "GuardedSaveWorkflow", "GodotFileStorage"]
difficulty: "intermediate"
---

# Implement Saves {#overview}

Reliable game saves require more than serializing a few fields to disk: you need a self-contained snapshot that can reconstruct gameplay state deterministically, atomic writes so crashes never leave half-written JSON, explicit handling for schema migrations or missing content, and clean slot retirement when a run ends. This tutorial walks through how `Samples/DodgeTheCreeps` implements saving and continuing.

```mermaid
flowchart LR
    World["Live Gameplay (DodgeWorld)"] --> Capture["Capture Snapshot (DodgeProgress : IData)"]
    Capture --> Repo["JsonSaveDocumentCodec + DodgeSaveStore (VersionedDocumentStore / GuardedSaveWorkflow)"]
    Repo --> Storage["GodotFileStorage (Atomic user:// Write)"]
    Storage --> Load["PrepareLoadAsync(slot) on Restart"]
    Load --> Decision{"Needs Migration / Confirmation?"}
    Decision -- "Yes" --> Confirm["Prompt Player -> CommitPreparedAsync"]
    Decision -- "No" --> Restore["Restore World State"]
    Confirm --> Restore
    Restore --> End["Game Over -> Retire Save Slot"]
```

## Prerequisites & Goal

- **Prerequisites**: Familiarity with [Godot storage paths](../godot/storage.md) and the [Dodge the Creeps sample](./godot-complete-project.md).
- **Goal**: Define an `IData` snapshot DTO, save it through zero-reflection `JsonSaveDocumentCodec` + `GodotFileStorage` (or `VersionedDocumentStore<T>` / `GuardedSaveWorkflow`), handle prepared loads on restart, and verify cross-process continuation with the persistence smoke test.

## Define a snapshot {#snapshot}

Implement `IData` on a plain DTO containing every value needed to reconstruct the live board deterministically. In `DodgeProgress`, that includes the player coordinates and facing, active arena ID, score and fractional score timer, spawn and grace timers, deterministic PRNG seed/state, and every active enemy's transform and velocity:

<<< ../../Samples/DodgeTheCreeps/DodgeProgress.cs{csharp}

::: tip Keep Snapshots Engine-Free
Store primitives (`float`, `int`, `ulong`, `string`) and plain nested DTOs rather than Godot `Node` references or `Vector2` objects with hidden engine state. That keeps snapshots portable, unit-testable, and easy to migrate across versions.
:::

## Create a repository and save {#repository}

Use `GodotFileStorage` rooted under `user://` for player-writable save slots (never `res://`). Compose a thin game-owned store (such as `DodgeSaveStore` in the sample, or `VersionedDocumentStore<T>` / `GuardedSaveWorkflow` / `SaveCatalogStore<TEntry, TPayload>` from `GFramework.Game.Data`) on top of `JsonSaveDocumentCodec` and `SaveMigrationGraph`. When the player saves, capture the snapshot, await persistence, mark the current state clean, and update menu Continue availability only **after** the write succeeds:

<<< ../../Samples/DodgeTheCreeps/DodgeApp.cs#tutorial-save-game{csharp}

## Load, restore, and retire a save {#restore}

When the player chooses **Continue**:
1. Call `PrepareLoadAsync` so the store reads the raw `StorageSnapshot`, decodes via `JsonSaveDocumentCodec`, checks schema version and content dependencies, and plans any needed `SaveMigrationGraph` conversion **without** modifying the original save file yet.
2. If the prepared load reports a lossy migration or missing content pack that requires confirmation, prompt the player first. If they decline, stop without touching the live world or disk.
3. Call `CommitPreparedAsync` after confirmation (creating a lossless backup before writing the converted document) and restore the world from the resulting `DodgeProgress`.
4. When a run ends (for example on player death), retire the run's save slot so an ended run cannot be resumed after restart.

See [Migrate versioned saves](./data-migration.md) for defining `SaveMigrationStep` upgrades and downgrades.

## Verification

Run the automated persistence smoke test from the repository root, then verify loading in a separate process using the printed run ID:

```bash
godot --headless --path Samples/DodgeTheCreeps -- --persistence-smoke
godot --headless --path Samples/DodgeTheCreeps -- --persistence-smoke-continue=<printed-id>
```

Confirm both runs print `DODGE_SMOKE_RESULT PASS` and restore the saved score, player position, and arena state accurately.

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Migrate Versioned Saves", "description": "Define upgrade and lossy downgrade steps with SaveMigrationGraph.", "href": "/tutorials/data-migration", "badge": "Next Tutorial" },
  { "title": "Godot Storage Paths", "description": "Review res:// vs user:// rules and atomic snapshot writes.", "href": "/godot/storage", "badge": "Storage" },
  { "title": "Versioned Save Repositories", "description": "Explore multi-slot options, backups, and mod state persistence.", "href": "/game/data", "badge": "Reference" }
]' />
