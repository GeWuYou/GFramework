---
title: "File Storage & Snapshots"
description: "Safely map logical keys to disk or memory using path-traversal-safe FileStorage, strict-LSP ScopedStorage wrappers, lossless IStorageBackup snapshots, and zero-disk InMemoryStorage."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["FileStorage", "ScopedStorage", "BackupScopedStorage", "ExclusiveBackupScopedStorage", "InMemoryStorage", "IStorage", "IStorageBackup", "IExclusiveSnapshotStorage", "StorageSnapshot", "DocumentStorageExtensions"]
difficulty: "beginner"
---

# File Storage & Snapshots {#overview}

Writing a save file with `File.WriteAllText` looks like a one-liner until your game reaches real players: a malformed key or mod ID with `../../` escapes your save folder, two async operations touch the same path simultaneously and throw `IOException`, or a crash mid-write leaves a zero-byte file behind.

GFramework's storage layer maps logical keys (like `"profile/score"`) to files or in-memory buffers while handling **path-escape validation, per-key async locking, temp-file atomic replacement, lossless byte-for-byte snapshots, and zero-disk testing** in one place—so higher-level [Data & Versioned Saves](./data.md) and [Player Settings](./setting.md) don't have to reimplement filesystem plumbing.

## When to use (and when not to use) {#when-to-use}

- **When to use the storage layer directly**:
  - Wiring your persistence backend (`FileStorage`, `GodotFileStorage`, or `InMemoryStorage`) in the composition root;
  - Partitioning subsystems into isolated key prefixes via `ScopedStorage.Create(inner, prefix)`;
  - Working with schema-agnostic byte snapshots (`IStorageBackup`) or atomic first-time creation (`IExclusiveSnapshotStorage`).
- **When NOT to build directly on raw `IStorage`**:
  - Don't hand-roll multi-step "read → backup → migrate → overwrite" flows for player saves on top of `IStorage`. Use `SaveRepository<TSaveData>` or `GuardedDocumentSlot<T>` from [Data & Versioned Saves](./data.md) instead.

## Choosing a storage implementation {#implementations}

| Implementation | Package | Key interfaces | Best suited for |
| --- | --- | --- | --- |
| `FileStorage` | `GeWuYou.GFramework.Game` | `IFileStorage`, `IStorageBackup`, `IExclusiveSnapshotStorage`, `IDisposable` | Desktop or server .NET hosts reading/writing under a local root folder |
| `GodotFileStorage` | `GeWuYou.GFramework.Godot` | `IStorage`, `IStorageBackup`, `IExclusiveSnapshotStorage` | Godot 4.8 hosts mapping `user://` and `res://` paths safely (see [Godot Storage Paths](../godot/storage.md)) |
| `InMemoryStorage` | `GeWuYou.GFramework.Game` | `IStorage`, `IStorageBackup`, `IExclusiveSnapshotStorage` | Zero-disk unit tests and headless simulations (supports `user://` keys; `ISerializer` is optional) |
| `ScopedStorage` | `GeWuYou.GFramework.Game` | `IScopedStorage` (`IStorage`) only | Prefix-scoping any base `IStorage` without pretending to support snapshots |
| `BackupScopedStorage` | `GeWuYou.GFramework.Game` | `IScopedStorage`, `IStorageBackup` | Prefix-scoping a store that supports lossless snapshots (validated at construction) |
| `ExclusiveBackupScopedStorage` | `GeWuYou.GFramework.Game` | `IScopedStorage`, `IStorageBackup`, `IExclusiveSnapshotStorage` | Prefix-scoping a store that supports both snapshots and atomic exclusive creation |

## Strict-LSP `ScopedStorage` hierarchy (v4.0) {#scoped-storage}

In earlier designs, if a single scoped wrapper unconditionally implemented `IStorageBackup`, wrapping a plain `IStorage` would pass every `is IStorageBackup` check and then explode at runtime with `NotSupportedException`—violating the Liskov Substitution Principle (LSP).

Starting in **v4.0**, `ScopedStorage` is split into an exact-capability hierarchy:

```mermaid
flowchart TD
    Factory["ScopedStorage.Create(inner, prefix)"] --> CheckBackup{"inner is IStorageBackup?"}
    CheckBackup -->|Yes| CheckExcl{"inner is IExclusiveSnapshotStorage?"}
    CheckExcl -->|Yes| EBS["ExclusiveBackupScopedStorage<br/>(IScopedStorage + IStorageBackup + IExclusiveSnapshotStorage)"]
    CheckExcl -->|No| BS["BackupScopedStorage<br/>(IScopedStorage + IStorageBackup)"]
    CheckBackup -->|No| CheckExclOnly{"inner is IExclusiveSnapshotStorage?"}
    CheckExclOnly -->|Yes| EOS["Internal exclusive-only wrapper<br/>(IScopedStorage + IExclusiveSnapshotStorage)"]
    CheckExclOnly -->|No| SS["ScopedStorage<br/>(IScopedStorage only)"]
```

- **Prefer `ScopedStorage.Create(inner, prefix)`**: it inspects `inner`'s actual interfaces and returns the matching wrapper subtype automatically. Nested calls to `.Scope("child")` preserve the exact same capabilities.
- **Fail fast on direct construction**: `new ScopedStorage(inner, prefix)` exposes only `IScopedStorage`, whereas `new BackupScopedStorage(inner, prefix)` and `new ExclusiveBackupScopedStorage(inner, prefix)` validate the inner store in their constructors and never throw `NotSupportedException` later.

```csharp
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

using var files = new FileStorage("GameData", new JsonSerializer(), ".json");

// FileStorage implements IStorageBackup and IExclusiveSnapshotStorage,
// so Create(...) returns an ExclusiveBackupScopedStorage
var profileStorage = ScopedStorage.Create(files, "profile");

await profileStorage.WriteAsync("high_score", 12800).ConfigureAwait(false);
int score = await profileStorage.ReadAsync<int>("high_score").ConfigureAwait(false);

// Nested scopes preserve snapshot and exclusive-create capabilities
var runStorage = profileStorage.Scope("active_run");
bool supportsBackup = runStorage is IStorageBackup; // true
```

::: tip Ownership: `ScopedStorage` never disposes the inner store
`ScopedStorage` and its subclasses are lightweight prefix views. The composition root keeps ownership of and disposes the underlying `FileStorage`.
:::

## Zero-disk testing: `InMemoryStorage` {#in-memory-storage}

Avoid creating and deleting temp directories in unit tests for saves, migrations, or settings. `InMemoryStorage` stores thread-safe immutable UTF-8 byte copies in memory, implements `IStorage`, `IStorageBackup`, and `IExclusiveSnapshotStorage`, and enforces the same key normalization and path-escape guards as `FileStorage` (including `user://settings.json`-style keys).

```csharp
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

// Omit the serializer when you only need raw snapshots (IStorageBackup) or VersionedDocumentStore<T>
var snapshotOnlyMemory = new InMemoryStorage();

// Pass an ISerializer when using typed ReadAsync<T> / WriteAsync<T>
var typedMemory = new InMemoryStorage(new JsonSerializer());
await typedMemory.WriteAsync("profile/chapter", 4).ConfigureAwait(false);
```

::: info Note: `InMemoryStorage` is not `IDisposable`
Because `InMemoryStorage` holds no OS handles or lock managers, it does not implement `IDisposable`. Write `var memory = new InMemoryStorage();` (not `using var`), and call `memory.Clear()` between test cases if needed.
:::

<a id="snapshots" name="snapshots"></a>

## Preserving raw snapshots & safe replacement {#snapshots}

Whenever you need a **lossless pre-migration backup** that preserves unknown fields—or you already hold UTF-8 bytes from a `System.Text.Json` source generator—use `IStorageBackup` (`ReadSnapshotAsync`, `WriteSnapshotAsync`, `DeserializeSnapshot<T>`) instead of round-tripping through a DTO.

```csharp
using System.Text;
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

using var files = new FileStorage("GameData", new JsonSerializer(), ".json");
IStorageBackup snapshots = files;

const string saveKey = "profile/progress";
const string backupKey = "recovery/progress-v1-backup";

await snapshots.WriteSnapshotAsync(
    saveKey,
    new StorageSnapshot(Encoding.UTF8.GetBytes("""{"level":2,"modExtra":"keep-me"}""")))
    .ConfigureAwait(false);

// Preserve original bytes verbatim, including any unknown or mod fields
StorageSnapshot original = await snapshots.ReadSnapshotAsync(saveKey).ConfigureAwait(false);
await snapshots.WriteSnapshotAsync(backupKey, original).ConfigureAwait(false);

// Atomically replace the active slot
await snapshots.WriteSnapshotAsync(
    saveKey,
    new StorageSnapshot(Encoding.UTF8.GetBytes("""{"level":3,"modExtra":"keep-me"}""")))
    .ConfigureAwait(false);
```

### Atomic exclusive creation: `IExclusiveSnapshotStorage` {#exclusive-create}

First-time save creation often suffers from a check-then-write race: two tasks both observe `ExistsAsync == false` and the second silently clobbers the first.

`IExclusiveSnapshotStorage` exposes `TryCreateSnapshotAsync(key, snapshot, cancellationToken)`, which creates the file atomically **only if the key does not already exist** (`FileStorage` uses OS-level `FileMode.CreateNew`). If the key already exists, it returns `false` without touching the existing bytes. `VersionedDocumentStore<T>` leverages this automatically whenever saving against a `DocumentLoadStatus.Missing` observation.

## Concurrency, atomicity, and DI boundaries {#concurrency-and-di}

- **Atomic single-call writes**: `FileStorage` serializes operations per normalized path via an async key lock, writes the complete payload to a temp file in the same directory, and atomically replaces the target file so readers never observe half-written bytes.
- **Multi-step workflows need higher-level coordination**: per-path locks protect individual calls, not multi-step "read → transform → backup → replace" sequences. Use `VersionedDocumentStore<T>`, `GuardedDocumentSlot<T>`, or `SaveRepository<TSaveData>` from [Data & Versioned Saves](./data.md) for multi-step transactions.
- **Registering one singleton in DI**: call `DocumentStorageExtensions.AddDocumentStorage(storage)` in your composition root to register the same caller-owned instance as both `IStorage` and `IStorageBackup`, ensuring every document store shares one in-process key gate.

## Common pitfalls {#common-pitfalls}

::: warning Pitfall 1: Creating multiple `FileStorage` instances for the same root folder
If your save system creates `new FileStorage("GameData", ...)` and your settings system creates another `new FileStorage("GameData", ...)`, each instance owns a separate `AsyncKeyLockManager` and they will NOT serialize against each other. Create a single root `FileStorage` in your composition root and hand out `ScopedStorage.Create(root, "saves")` and `ScopedStorage.Create(root, "settings")`.
:::

- **Pitfall 2: Passing `new ScopedStorage(files, "saves")` to `SaveRepository<T>`**
  In v4.0, `new ScopedStorage(...)` intentionally implements only `IScopedStorage`, not `IStorageBackup`. Passing it to `SaveRepository<T>` or `VersionedDocumentStore<T>` throws immediately. Use `ScopedStorage.Create(files, "saves")` (or construct `BackupScopedStorage` / `ExclusiveBackupScopedStorage` explicitly).
- **Pitfall 3: Treating atomic temp-file replacement as an inter-process lock**
  Atomic replacement prevents torn reads within a single write, but it does not coordinate multiple game processes writing to the same directory. Use an external lock or per-instance directories if multi-instance launches share storage.
- **Pitfall 4: Mixing implicit extensions with explicit file extensions**
  `FileStorage(rootPath, serializer, extension: ".json")` appends `.json` when keys lack that suffix. Keep a consistent convention with upper layers (such as `SaveConfiguration.SaveFileName = "save.json"`) so you don't end up with mismatched or doubled extensions.

## Key API summary {#api-summary}

| Type | Namespace | Responsibility |
| --- | --- | --- |
| `IStorage` | `GFramework.Core.Abstractions.Storage` | Typed sync/async read/write, existence checks, deletion, and directory queries |
| `IStorageBackup` | `GFramework.Game.Abstractions.Storage` | Byte-for-byte `StorageSnapshot` read/write and `DeserializeSnapshot<T>` |
| `IExclusiveSnapshotStorage` | `GFramework.Game.Abstractions.Storage` | Atomic create-if-absent via `TryCreateSnapshotAsync` |
| `FileStorage` | `GFramework.Game.Storage` | Local filesystem store with path-escape checks, per-key async locking, and atomic temp-file replacement |
| `ScopedStorage` | `GFramework.Game.Storage` | Base prefix wrapper; `ScopedStorage.Create(inner, prefix)` selects the exact capability subtype |
| `BackupScopedStorage` / `ExclusiveBackupScopedStorage` | `GFramework.Game.Storage` | Strict-LSP snapshot and exclusive-create scoped wrappers validated at construction |
| `InMemoryStorage` | `GFramework.Game.Storage` | Thread-safe in-memory UTF-8 store for zero-disk tests and headless simulations |

## Where to go next {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "Data & Versioned Saves", "description": "Build fingerprint-guarded documents and multi-slot save repositories on top of IStorageBackup.", "href": "/game/data", "badge": "Persistence"},
  {"title": "Godot Storage Paths", "description": "Use GodotFileStorage to map user:// and res:// paths safely in Godot 4.8.", "href": "/godot/storage", "badge": "Godot"},
  {"title": "JSON Serialization", "description": "Configure System.Text.Json serialization and zero-reflection source generation.", "href": "/game/serialization", "badge": "Serialization"}
]' />
