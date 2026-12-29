---
title: "File Storage & Snapshots"
description: "Safely map logical keys to disk or memory using async-only IStorage, path-traversal-safe FileStorage, prefix-isolated ScopedStorage, first-class lossless StorageSnapshot I/O, and zero-disk InMemoryStorage."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 10"
key_apis: ["FileStorage", "ScopedStorage", "InMemoryStorage", "IStorage", "StorageSnapshot", "DocumentStorageExtensions"]
difficulty: "beginner"
---

# File Storage & Snapshots {#overview}

Writing a save file with `File.WriteAllText` looks like a one-liner until your game reaches real players: a malformed key or mod ID with `../../` escapes your save folder, two async operations touch the same path simultaneously and throw `IOException`, or a crash mid-write leaves a zero-byte file behind.

GFramework's storage layer maps logical keys (like `"profile/score"`) to files or in-memory buffers while handling **path-escape validation, per-key async locking, temp-file atomic replacement, lossless byte-for-byte snapshots, and zero-disk testing** in one place—so higher-level [Data & Versioned Saves](./data.md) and [Player Settings](./setting.md) don't have to reimplement filesystem plumbing.

## When to use (and when not to use) {#when-to-use}

- **When to use the storage layer directly**:
  - Wiring your persistence backend (`FileStorage`, `GodotFileStorage`, or `InMemoryStorage`) in the composition root;
  - Partitioning subsystems into isolated key prefixes via `new ScopedStorage(inner, prefix)`;
  - Working with schema-agnostic byte snapshots (`ReadSnapshotAsync` / `WriteSnapshotAsync`) or atomic first-time creation (`TryCreateSnapshotAsync`) directly on `IStorage`.
- **When NOT to build directly on raw `IStorage`**:
  - Don't hand-roll multi-step "read → backup → migrate → overwrite" flows for player saves on top of `IStorage`. Use `VersionedDocumentStore<T>`, `GuardedDocumentSlot<T>`, `SaveCatalogStore<TEntry, TPayload>`, or `GuardedSaveWorkflow` from [Data & Versioned Saves](./data.md) instead.

## Choosing a storage implementation {#implementations}

| Implementation | Package | Key interfaces | Best suited for |
| --- | --- | --- | --- |
| `FileStorage` | `GeWuYou.GFramework.Game` | `IFileStorage` (`IStorage`), `IDisposable` | Desktop or server .NET hosts reading/writing under a local root folder |
| `GodotFileStorage` | `GeWuYou.GFramework.Godot` | `IStorage`, `IDisposable` | Godot 4.8 hosts mapping `user://` and `res://` paths safely (see [Godot Storage Paths](../godot/storage.md)) |
| `InMemoryStorage` | `GeWuYou.GFramework.Game` | `IStorage` | Zero-disk unit tests and headless simulations (supports `user://` keys; `ISerializer` is optional) |
| `ScopedStorage` | `GeWuYou.GFramework.Game` | `IScopedStorage` (`IStorage`) | Prefix-scoping any `IStorage` while forwarding first-class snapshots, exclusive creation, and cancellation tokens |

## Async-only `IStorage` & `ScopedStorage` {#scoped-storage}

Starting in **v5.0**, `IStorage` is strictly asynchronous (`CancellationToken` on every method) and promotes lossless byte snapshot operations (`ReadSnapshotAsync`, `WriteSnapshotAsync`, `TryCreateSnapshotAsync`) directly onto `IStorage` alongside `StorageSnapshot` in `GFramework.Core.Abstractions.Storage`. Eliminating synchronous wrappers and split capability interfaces removes `.GetAwaiter().GetResult()` deadlock risks and runtime capability mismatches across every storage backend (see the [v5.0.0 Migration Guide](../guides/migration-v5.md) when upgrading from earlier releases).

```csharp
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

using var files = new FileStorage("GameData", new JsonSerializer(MyAppJsonContext.Default), ".json");

var profileStorage = new ScopedStorage(files, "profile");

await profileStorage.WriteAsync("high_score", 12800).ConfigureAwait(false);
int score = await profileStorage.ReadAsync<int>("high_score").ConfigureAwait(false);

// Nested scopes forward snapshot and exclusive-create operations natively on IStorage
var runStorage = profileStorage.Scope("active_run");
var snap = await runStorage.ReadSnapshotAsync("checkpoint").ConfigureAwait(false);
```

::: tip Ownership: `ScopedStorage` never disposes the inner store
`ScopedStorage` is a lightweight prefix view. The composition root keeps ownership of and disposes the underlying `FileStorage`.
:::

## Zero-disk testing: `InMemoryStorage` {#in-memory-storage}

Avoid creating and deleting temp directories in unit tests for saves, migrations, or settings. `InMemoryStorage` stores thread-safe immutable UTF-8 byte copies in memory, implements the full async-only `IStorage` contract (including snapshots and exclusive creation), and enforces the same key normalization and path-escape guards as `FileStorage` (including `user://settings.json`-style keys).

```csharp
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

// Omit the serializer when you only need raw snapshots or VersionedDocumentStore<T>
var snapshotOnlyMemory = new InMemoryStorage();

// Pass an AOT-safe ISerializer when using typed ReadAsync<T> / WriteAsync<T>
var typedMemory = new InMemoryStorage(new JsonSerializer(MyAppJsonContext.Default));
await typedMemory.WriteAsync("profile/chapter", 4).ConfigureAwait(false);
```

::: info Note: `InMemoryStorage` is not `IDisposable`
Because `InMemoryStorage` holds no OS handles or lock managers, it does not implement `IDisposable`. Write `var memory = new InMemoryStorage();` (not `using var`), and call `memory.Clear()` between test cases if needed.
:::

<a id="snapshots" name="snapshots"></a>

## Preserving raw snapshots & safe replacement {#snapshots}

Whenever you need a **lossless pre-migration backup** that preserves unknown fields—or you already hold UTF-8 bytes from a `System.Text.Json` source generator—use `IStorage`'s first-class byte snapshot methods (`ReadSnapshotAsync`, `WriteSnapshotAsync`, `TryCreateSnapshotAsync`) instead of round-tripping through a DTO.

```csharp
using System.Text;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

using var files = new FileStorage("GameData", new JsonSerializer(MyAppJsonContext.Default), ".json");
IStorage snapshots = files;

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

### Atomic exclusive creation: `TryCreateSnapshotAsync` {#exclusive-create}

First-time save creation often suffers from a check-then-write race: two tasks both observe `ExistsAsync == false` and the second silently clobbers the first.

`IStorage.TryCreateSnapshotAsync(key, snapshot, cancellationToken)` creates the file atomically **only if the key does not already exist** (`FileStorage` and `GodotFileStorage` use OS-level `FileMode.CreateNew`). If the key already exists, it returns `false` without touching the existing bytes. `VersionedDocumentStore<T>` leverages this automatically whenever saving against a `DocumentLoadStatus.Missing` observation.

## Concurrency, atomicity, and DI boundaries {#concurrency-and-di}

- **Atomic single-call writes**: `FileStorage` serializes operations per normalized path via an async key lock, writes the complete payload to a temp file in the same directory, and atomically replaces the target file so readers never observe half-written bytes.
- **Multi-step workflows need higher-level coordination**: per-path locks protect individual calls, not multi-step "read → transform → backup → replace" sequences. Use `VersionedDocumentStore<T>`, `GuardedDocumentSlot<T>`, `SaveCatalogStore<TEntry, TPayload>`, or `GuardedSaveWorkflow` from [Data & Versioned Saves](./data.md) for multi-step transactions.
- **Registering one singleton in DI**: call `DocumentStorageExtensions.AddDocumentStorage(storage)` in your composition root to register the single caller-owned `IStorage` singleton, ensuring every document store shares one in-process key gate.

## Common pitfalls {#common-pitfalls}

::: warning Pitfall 1: Creating multiple `FileStorage` instances for the same root folder
If your save system creates `new FileStorage("GameData", ...)` and your settings system creates another `new FileStorage("GameData", ...)`, each instance owns a separate `AsyncKeyLockManager` and they will NOT serialize against each other. Create a single root `FileStorage` in your composition root and hand out `new ScopedStorage(root, "saves")` and `new ScopedStorage(root, "settings")`.
:::

- **Pitfall 2: Treating atomic temp-file replacement as an inter-process lock**
  Atomic replacement prevents torn reads within a single write, but it does not coordinate multiple game processes writing to the same directory. Use an external lock or per-instance directories if multi-instance launches share storage.
- **Pitfall 3: Mixing implicit extensions with explicit file extensions**
  `FileStorage(rootPath, serializer, extension: ".json")` appends `.json` when keys lack that suffix. Keep a consistent convention with upper layers so you don't end up with mismatched or doubled extensions.

## Key API summary {#api-summary}

| Type | Namespace | Responsibility |
| --- | --- | --- |
| `IStorage` | `GFramework.Core.Abstractions.Storage` | Async-only typed I/O, first-class raw `StorageSnapshot` reads/writes/exclusive creation, existence checks, deletion, and directory queries with `CancellationToken` |
| `StorageSnapshot` | `GFramework.Core.Abstractions.Storage` | Immutable UTF-8 byte snapshot with SHA-256 `Fingerprint`, `Length`, `AsSpan()`, and `ReadText()` |
| `FileStorage` | `GFramework.Game.Storage` | Local filesystem store with path-escape checks, per-key async locking, and atomic temp-file replacement |
| `ScopedStorage` | `GFramework.Game.Storage` | Lightweight prefix-isolated `IStorage` wrapper preserving all snapshot and exclusive-create operations |
| `InMemoryStorage` | `GFramework.Game.Storage` | Thread-safe in-memory UTF-8 store for zero-disk tests and headless simulations |

## Where to go next {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "Data & Versioned Saves", "description": "Build fingerprint-guarded documents, UTF-8 catalogs, and multi-slot workflows on top of IStorage.", "href": "/game/data", "badge": "Persistence"},
  {"title": "Godot Storage Paths", "description": "Use GodotFileStorage to map user:// and res:// paths safely in Godot 4.8.", "href": "/godot/storage", "badge": "Godot"},
  {"title": "JSON Serialization", "description": "Configure reflection-free System.Text.Json source generation with JsonSerializer.", "href": "/game/serialization", "badge": "Serialization"}
]' />
