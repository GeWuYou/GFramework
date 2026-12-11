---
title: "Data and versioned saves"
description: "Choose a repository, then save, prepare, and restore game progress."
---

# Data and versioned saves {#overview}

| Task | Repository |
| --- | --- |
| Read or write one independent object | `DataRepository` |
| Read or write one versioned file with fingerprint confirmation | `VersionedDocumentStore<T>` |
| Store several settings sections in one file | `UnifiedSettingsDataRepository` |
| Use slots, versions, and content pack snapshots | `SaveRepository<TSaveData>` |

## Single-file versioned documents {#versioned-document-store}

Use `VersionedDocumentStore<T>` when a subsystem stores one versioned file (such as campaign progress, a commander profile, or a mid-run checkpoint) with explicit serialization and parsing delegates (including `System.Text.Json` source generation). Pass any `IStorage` that implements `IStorageBackup` (such as `FileStorage`, `GodotFileStorage`, or `InMemoryStorage`).

`LoadAsync` classifies outcomes into `Missing`, `Valid`, `IncompatibleVersion`, `Corrupt`, and `ReadFailed`, returning the retained SHA-256 `Fingerprint` so the caller can confirm recovery before overwriting. Pass `expectedFingerprint` to `SaveAsync` to detect concurrent edits (`DocumentSaveStatus.Conflict`) without replacing modified bytes: in-process `VersionedDocumentStore<T>` instances sharing the same `IStorage` serialize per document key atomically, whereas concurrent out-of-band or cross-process writers are not protected by atomic file compare-and-swap and require external coordination.

## Configure a save repository {#repository}

Provide storage that implements `IStorageBackup`, such as `FileStorage`, in the composition root. Set the save root and slot naming through `SaveConfiguration`. Set the game ID, version, migrations, and validation in `SaveRepositoryOptions<T>`. Implement `IData` for the game snapshot. The repository wraps it in a versioned document.

## Load and confirm {#load}

- Use `ExistsAsync` to decide whether to show Continue. Use `LoadAsync` for a slot that can be read directly.
- For a migration or content reconciliation, call `PrepareLoadAsync` to get a candidate. Check `RequiresConfirmation` and let the player approve changes that need consent.
- When `RequiresCommit` is set, call `CommitPreparedAsync` to retain the original backup and commit. Restore the world from the returned data after it succeeds.
- Use `RestoreBackupAsync` to restore a selected backup, then load the slot through the normal flow.

## Mod save data {#mod-data}

<span id="模组数据"></span>

Configure a `ModSavePolicy` for enabled mods. Start a new game with an empty draft and resume with `ModState` from the prepared save. Give each mod its own scope, then save the game and draft with `SaveDocumentAsync`.

Continue with [implementing saves](../tutorials/save-system.md) or [bidirectional migrations](../tutorials/data-migration.md).
