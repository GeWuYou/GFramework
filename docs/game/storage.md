---
title: "File storage"
description: "Map application keys to files, isolate subsystems with ScopedStorage, preserve raw byte snapshots, and run zero-disk tests with InMemoryStorage."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["FileStorage", "ScopedStorage", "BackupScopedStorage", "ExclusiveBackupScopedStorage", "InMemoryStorage", "IStorage", "IStorageBackup", "IExclusiveSnapshotStorage", "StorageSnapshot", "DocumentStorageExtensions"]
difficulty: "beginner"
---

# File storage {#overview}

The storage layer maps logical application keys (such as `"profile/score"`) to files or memory buffers while enforcing path-escape protection, per-key locking, and atomic replacement. Prefer [data repositories](./data.md) for versioned saves and settings, and use storage directly for low-level key/value persistence, raw snapshots, or composition-root wiring.

## Choosing a storage implementation

| Implementation | Package | Interfaces | Best for |
| --- | --- | --- | --- |
| `FileStorage` | `GeWuYou.GFramework.Game` | `IFileStorage`, `IStorageBackup`, `IExclusiveSnapshotStorage`, `IDisposable` | Desktop/server .NET hosts storing files under an OS root directory |
| `ScopedStorage` | `GeWuYou.GFramework.Game` | `IScopedStorage` (`IStorage`) only | Assigning an isolated key prefix (e.g., `"profile"`) over any `IStorage` without falsely claiming snapshot interfaces |
| `BackupScopedStorage` / `ExclusiveBackupScopedStorage` | `GeWuYou.GFramework.Game` | `IScopedStorage`, `IStorageBackup` (and `IExclusiveSnapshotStorage` for exclusive subclass) | Prefixed storage created via `ScopedStorage.Create(inner, prefix)` that faithfully forwards lossless snapshots and exclusive create without runtime `NotSupportedException` |
| `InMemoryStorage` | `GeWuYou.GFramework.Game` | `IStorage`, `IStorageBackup`, `IExclusiveSnapshotStorage` | Unit tests and headless smoke runs requiring zero disk I/O (supports `user://` URI-style keys) |
| `GodotFileStorage` | `GeWuYou.GFramework.Godot` | `IStorage`, `IStorageBackup`, `IExclusiveSnapshotStorage` | Godot 4.8 hosts targeting `user://` and `res://` paths ([Godot storage](../godot/storage.md)) |

## Basic typed reads and scoped keys

```csharp
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

using var files = new FileStorage("GameData", new JsonSerializer(), ".json");
var profile = ScopedStorage.Create(files, "profile");

await profile.WriteAsync("score", 42).ConfigureAwait(false);
int score = await profile.ReadAsync<int>("score").ConfigureAwait(false);
```

- `FileStorage` stores files at relative keys under its root directory, rejecting path traversal outside that root.
- Use `ScopedStorage.Create(inner, prefix)` to give each subsystem its own prefix while preserving exact capability interfaces (`ScopedStorage` for plain `IStorage`, `BackupScopedStorage` for `IStorageBackup`, and `ExclusiveBackupScopedStorage` when `IExclusiveSnapshotStorage` is also supported). Direct `new ScopedStorage(...)` implements `IScopedStorage` only.
- The creator owns and disposes the underlying `FileStorage` (and its internal `AsyncKeyLockManager` unless an external `IAsyncKeyLockManager` was injected).

For zero-disk automated tests and headless smoke sessions, construct `InMemoryStorage`. It provides thread-safe UTF-8 snapshots, virtual directory queries, and URI-style keys (such as `user://settings.json`). The `ISerializer` parameter is optional when only snapshot APIs are used:

```csharp
using GFramework.Game.Storage;

var memory = new InMemoryStorage(); // No serializer needed for raw snapshots / VersionedDocumentStore<T>
```

<a id="snapshots" name="snapshots"></a>

## Preserve raw snapshots and replace a save safely

`IStorageBackup` provides byte-exact, schema-agnostic snapshot operations (`ReadSnapshotAsync`, `WriteSnapshotAsync`, `DeserializeSnapshot<T>`). Use snapshots when handling already-serialized text or bytes, or when taking a byte-for-byte backup that preserves unknown fields outside your current DTO.

```csharp
using System.Text;
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

using var files = new FileStorage("GameData", new JsonSerializer(), ".json");
IStorageBackup snapshots = files;

const string saveKey = "profile/progress";
const string recoveryKey = "recovery/progress-before-update";

await snapshots.WriteSnapshotAsync(saveKey,
    new StorageSnapshot(Encoding.UTF8.GetBytes("""{"level":2,"extra":"keep me"}"""))).ConfigureAwait(false);
StorageSnapshot original = await snapshots.ReadSnapshotAsync(saveKey).ConfigureAwait(false);
await snapshots.WriteSnapshotAsync(recoveryKey, original).ConfigureAwait(false);

await snapshots.WriteSnapshotAsync(saveKey,
    new StorageSnapshot(Encoding.UTF8.GetBytes("""{"level":3,"extra":"keep me"}"""))).ConfigureAwait(false);
```

After running this snippet in a scratch directory, `GameData/recovery/progress-before-update.json` retains level `2` with `"extra":"keep me"` intact, while `GameData/profile/progress.json` contains level `3`.

### Exclusive creation (`IExclusiveSnapshotStorage`)

`IExclusiveSnapshotStorage` exposes `TryCreateSnapshotAsync(key, snapshot, cancellationToken)`. It creates a new document atomically only if the target key does not already exist (using OS-level `FileMode.CreateNew` on physical files), returning `false` without overwriting existing bytes. `VersionedDocumentStore<T>` leverages this automatically when `SaveGuardedAsync` runs against a `Missing` load result.

## Concurrency, atomicity, and retention rules

- **Reuse one storage instance per root**: `FileStorage` serializes individual operations per resolved path and writes full payloads to a sibling temporary file before atomically replacing the destination.
- **Multi-step workflows need higher-level coordination**: A per-path lock covers one storage call at a time. Another writer could modify a file between `ReadSnapshotAsync` and `WriteSnapshotAsync`. Use `VersionedDocumentStore<T>` / `GuardedDocumentSlot<T>` or `SaveRepository<TSaveData>` for atomic multi-step read-backup-replace sequences, or coordinate all writers under a shared application lock.
- **Power-loss and cross-process boundaries**: Atomic file replacement covers a single file on the OS filesystem and does not guarantee durability across sudden power loss. Multiple independent processes require external OS-level coordination.
- **Application-owned retention**: Your game defines which saves are obsolete, backup retention limits, and what resetting progress means. Call `DeleteAsync` only on keys chosen by your domain policy.

## Guarded document saves and DI registration

When saving through `VersionedDocumentStore<T>`:

1. Pass the full `DocumentLoadResult<T>` returned by `LoadAsync` into `SaveGuardedAsync(value, original)`.
2. `Missing` permits creation only (via `IExclusiveSnapshotStorage` when supported); continuing to pass `Missing` after initial creation is rejected as a conflict.
3. `Corrupt` and `IncompatibleVersion` preserve the original file until `confirmRecovery: true` is passed explicitly. `ReadFailed` requires retrying `LoadAsync` first.
4. On `DocumentSaveStatus.Conflict`, reload the document and reconfirm before writing again. After `Saved`, retain the new fingerprint (or use `GuardedDocumentSlot<T>` to track it automatically).

Register a single caller-owned storage instance as both `IStorage` and `IStorageBackup` in DI via `services.AddDocumentStorage(storage)` (from `GFramework.Game.Data.DocumentStorageExtensions`). Coordination applies to document stores sharing that exact storage instance and key within the same process; the caller disposes the storage after all document operations stop.

## Key APIs and contracts

| Type | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `IStorage` | `GFramework.Core.Abstractions.Storage` | Typed async/sync read, write, exists, delete, and directory queries | Thread-safety defined by implementation |
| `IStorageBackup` | `GFramework.Game.Abstractions.Storage` | Lossless `StorageSnapshot` read/write and `DeserializeSnapshot<T>` | Serialized with per-key lock; atomic replacement |
| `IExclusiveSnapshotStorage` | `GFramework.Game.Abstractions.Storage` | Atomic create-if-missing via `TryCreateSnapshotAsync` | Eliminates first-create race on `Missing` keys |
| `FileStorage` | `GFramework.Game.Storage` | Local filesystem store with sibling temp-file atomic replace and path-escape guard | Per-key async lock; caller disposes instance |
| `ScopedStorage` | `GFramework.Game.Storage` | Base key-prefix wrapper implementing `IScopedStorage` only; `Create(inner, prefix)` selects the exact capability subclass | Does not dispose the wrapped storage |
| `BackupScopedStorage` / `ExclusiveBackupScopedStorage` | `GFramework.Game.Storage` | Strict-LSP `ScopedStorage` subclasses forwarding `IStorageBackup` and `IExclusiveSnapshotStorage` | Fail-fast construction if inner lacks required capability; nested `Scope(...)` preserves capability |
| `InMemoryStorage` | `GFramework.Game.Storage` | Lock-protected in-memory UTF-8 store for tests and headless runs | Thread-safe; supports `user://` keys; `ISerializer` optional |

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "Data and versioned saves", "description": "Build guarded single-file documents or full slot-based saves on top of IStorageBackup.", "href": "/game/data", "badge": "Persistence"},
  {"title": "JSON serialization", "description": "Configure System.Text.Json via JsonSerializer or supply explicit source-generated delegates.", "href": "/game/serialization", "badge": "Serialization"},
  {"title": "Godot storage", "description": "Map user:// and res:// paths safely with GodotFileStorage.", "href": "/godot/storage", "badge": "Godot"}
]' />
