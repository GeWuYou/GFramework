---
title: "Godot Storage Paths"
description: "Choose res:// vs user:// paths, perform atomic JSON and raw byte snapshot writes with GodotFileStorage, and export safe local diagnostics."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotFileStorage", "StorageSnapshot", "IStorage"]
difficulty: "intermediate"
---

# Godot Storage Paths {#overview}

Godot separates read-only packaged assets (`res://`) from writable per-user data (`user://`). `GFramework.Godot.Storage.GodotFileStorage` implements the async-only `IStorage` contract (including first-class `ReadSnapshotAsync`, `WriteSnapshotAsync`, `TryCreateSnapshotAsync`) and `IDisposable` with fine-grained per-key async locks and atomic temp-file replacement.

| Path Prefix | Purpose | Read Support | Write / Delete / Snapshot Support |
| --- | --- | --- | --- |
| `res://` | Bundled game assets, static JSON tables inside PCK | Yes (via Godot `FileAccess`, executed synchronously on the caller's Godot thread before any async continuation; include raw JSON in your export preset) | **No** — writes/deletes throw `NotSupportedException`; snapshot APIs throw `ArgumentException` |
| `user://` | Player settings, save slots, backups, local exports | Yes (resolved via `ProjectSettings.GlobalizePath` before async I/O) | Yes — atomic write to sibling temp file, then replace destination |

::: warning Call `user://` and `res://` Operations from the Godot Main Thread
`GodotFileStorage` resolves `user://` paths via `ProjectSettings.GlobalizePath` and completes read-only `res://` `FileAccess` / `DirAccess` calls **before the first `await`**, never invoking Godot native file APIs after `ConfigureAwait(false)`. Initiate `user://` and `res://` operations from the Godot main thread, and reuse one shared `GodotFileStorage` instance so concurrent reads/writes to the same key share the same per-key lock.
:::

## Save Existing JSON {#save-json}

Pass the same `ISerializer` your game already uses so field naming rules, converters, and JSON options remain unchanged. Create and retain one `GodotFileStorage` instance in your composition root. If you only use raw byte snapshots (`ReadSnapshotAsync`, `WriteSnapshotAsync`, `TryCreateSnapshotAsync` — for example with `VersionedDocumentStore<T>` and source-generated JSON), `ExistsAsync`, `DeleteAsync`, or directory operations, you can omit the serializer (`new GodotFileStorage()`).

```csharp
using GFramework.Godot.Storage;

using var storage = new GodotFileStorage(gameSerializer);
```

Write an existing settings or progress DTO through that shared instance:

```csharp
await storage.WriteAsync("user://settings/player.json", settings);
```

If your game has already serialized a complete JSON string, encode it as UTF-8 bytes and write it through `WriteSnapshotAsync` instead of `WriteAsync<string>` (which would double-encode it as a JSON string literal). If you already have raw bytes, pass them directly to `StorageSnapshot`:

```csharp
using System.Text;
using GFramework.Core.Abstractions.Storage;

await storage.WriteSnapshotAsync(
    "user://settings/player.json",
    new StorageSnapshot(Encoding.UTF8.GetBytes(json)));
```

### Semantics for Missing Files and Atomic Replacement

- **Parent directories & atomic swap**: Writes create missing parent directories automatically, write the full payload to a sibling temporary file, and replace the destination in a single operation while preserving the exact filename. Atomic replacement applies to a single file and does not guarantee power-loss durability beyond the underlying filesystem.
- **Missing files**: `ExistsAsync` returns `false`, `ReadAsync` throws `FileNotFoundException`, and `DeleteAsync` succeeds as a no-op. Permission errors and invalid JSON always surface to the caller.
- **Lossless backups & versioned saves**: Use `ReadSnapshotAsync` / `WriteSnapshotAsync` whenever backups must preserve exact original bytes, and use [versioned document stores and workflows](../game/data.md) for save slots and schema migrations.

## Local Diagnostics Bundle Example {#diagnostics-bundle}

When helping players troubleshoot save failures from a settings screen, export a local, user-controlled ZIP bundle built from strict allowlists rather than raw exception dumps or environment state:

| Entry | Content | Collection Rule |
| --- | --- | --- |
| `summary.json` | Game version, save schema version, attachment status | Generated from an explicit field allowlist with fixed status codes indicating inclusion or size limit exceeded. |
| `events.jsonl` | Recent operations and outcomes | Bounded ring buffer (latest 200 entries); numeric operation code, result code, and relative timestamp only (capped at 128 bytes/line). |
| `save.json` | Optional copy of the player's save slot | Off by default ("Attach save"). Preview included entries before export, read bounded bytes (e.g., 64 KiB + 1 sentinel byte to detect overflow), and skip with status note if oversized. |

- Cancel immediately if the player declines. After confirmation, build a temporary ZIP in the chosen directory, close the archive, and atomically move it to the final filename (cleaning up temp files on failure).
- Never bundle raw exception objects, command-line arguments, environment variables, auth tokens, or user directory paths; clearly warn players before attaching save files that may contain user-authored text.
- Use `ReadSnapshotAsync` for known-size save backups (see [snapshots and safe replacement](../game/storage.md#snapshots)), and bounded stream reads for untrusted diagnostic attachments.

Run the [local diagnostics example](../../Samples/GodotIntegration/GettingStarted/LocalDiagnosticsExample.cs) after building and importing the [Godot integration sample](./runtime-sample.md):

```bash
godot --headless --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn -- --diagnostics-example
```

The sample writes and verifies three synthetic archives under `user://diagnostics-example/<run-id>/`: `summary-only.zip` (default), `with-save.zip` (opt-in save attached), and `oversized-save.zip` (attachment skipped as oversized).

## Key APIs & Contracts

| Type | Namespace | Threading | Ownership / Disposal |
| --- | --- | --- | --- |
| `GodotFileStorage` | `GFramework.Godot.Storage` | Initiate `user://` calls on Godot main thread | Implements `IDisposable`; dispose in host teardown after all writers stop. |
| `StorageSnapshot` | `GFramework.Core.Abstractions.Storage` | Thread-safe immutable bytes | Lossless byte buffer for backup and raw UTF-8 snapshot I/O. |

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Implement Saves Tutorial", "description": "Persist recoverable snapshots with VersionedDocumentStore and GodotFileStorage.", "href": "/tutorials/save-system", "badge": "Tutorial" },
  { "title": "Apply Godot Settings", "description": "Coordinate coalesced settings saves and shutdown directly with SettingsModel.", "href": "/godot/setting", "badge": "Settings" },
  { "title": "Core Storage & Snapshots", "description": "Learn atomic replacement, backups, and exclusive snapshot creation.", "href": "/game/storage", "badge": "Game" },
  { "title": "Migrate Versioned Saves", "description": "Upgrade and downgrade save schemas safely with SaveMigrationGraph.", "href": "/tutorials/data-migration", "badge": "Migration" }
]' />
