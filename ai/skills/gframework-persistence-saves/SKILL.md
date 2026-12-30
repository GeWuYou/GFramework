---
name: gframework-persistence-saves
description: Use when implementing game saves, profile catalogs, schema migrations, user settings, autosave debouncing, or storage backends with GFramework (IStorage, GodotFileStorage, VersionedDocumentStore, GuardedSaveWorkflow, DirtyFlushDebouncePolicy).
---

# GFramework Persistence, Saves & Settings

## Mandatory Discovery First

Verify exact method signatures from the installed GFramework packages before writing persistence code:

```bash
gft api search "storage"
gft api show VersionedDocumentStore --signatures
gft api show DirtyFlushDebouncePolicy --signatures
```

## Non-Negotiable Persistence Rules

1. **Never Write Raw Files Directly (`GF_Godot_006`)**
   - Do **not** call `System.IO.File.WriteAllText*`, `WriteAllBytes*`, `WriteAllLines*`, `AppendAll*`, `Create`, `Copy`, `Delete`, `Move`, `Replace`, or writable `File.Open*` in game runtime code.
   - Route all runtime persistence through async-only `IStorage`:
     - Godot runtime shell: `GFramework.Godot.Storage.GodotFileStorage` (`user://...` atomic temp-write + rename).
     - Namespaced isolation: wrap with `new ScopedStorage(innerStorage, "saves")` (or `"settings"`).
     - Unit tests: `GFramework.Testing.Storage.InMemoryStorage` (or `GFramework.Game.Storage.InMemoryStorage`).
   - `GF_Godot_006` intentionally guards both Godot shell projects and engine-free `*.Core` assemblies (where save services live). Exempt only legitimate non-runtime boundaries in `.editorconfig` (`[tests/**.cs]`, `[game/acceptance/**.cs]`, `[tools/**.cs]`), or set `<GFrameworkAnalyzerPreset>CoreAot</GFrameworkAnalyzerPreset>` on offline CLI tool projects under `tools/`.

2. **Versioned Saves, Coalesced Guarded Slots & Catalogs (`GeWuYou.GFramework.Game`)**
   - Single structured document: `VersionedDocumentStore<T>` with explicit schema version, `JsonTypeInfo<T>` (source-generated `JsonSerializerContext` for NativeAOT), ordered migration steps, and opt-in `.corrupt`/`.bak` sidecar preservation (`LoadBackupAsync`).
   - Background latest-wins coalescing writes: `CoalescingDocumentWriter<T>` (`Enqueue`, `FlushPendingWritesAsync`, graceful `DisposeAsync`) and `GuardedDocumentSlot<T>` (`GuardedDocumentRecoveryDecision<T>` / `GuardedDocumentRecoveryAction`) so rapid mutations never thrash disk I/O and corrupt loads can recover explicitly.
   - Multi-slot save management: `SaveCatalogStore<TEntry, TPayload>` with `SaveCatalogStoreCodec<TEntry, TPayload>`, `SaveCatalogHeader`, retention policies, and `SweepOrphanPayloadsAsync`.
   - End-to-end load/save/backup/fingerprint guard: `GuardedSaveWorkflow<TProfile, TCheckpoint>` (plus multi-slot coalescing/debounce) so corrupt saves, schema downgrades, and interrupted writes are handled safely instead of silently overwritten.
   - Use first-class `IStorage` snapshot APIs (`ReadSnapshotAsync` / `WriteSnapshotAsync` / `ExistsAsync`) — GFramework v5+ `IStorage` is async-only with zero synchronous wrappers; configure Godot storage roots via `GodotFileStorageOptions` / `GodotRelativeKeyRoot`.

3. **Settings Lifecycle, Section Controllers & Direct `res://` YAML (`UnifiedSettingsDataRepository` + `SettingsModel`)**
   - Use `SettingsModel<UnifiedSettingsDataRepository>` + `SettingsSystem` (`SettingsDiagnosticSnapshot`, `SettingsShutdownFlushResult`, `GodotSettingsOptions`) for single-layer UTF-8 settings persistence with coalesced writes, read-only corrupt latching, and deterministic `IAsyncDisposable` flush on shutdown.
   - Reuse built-in section controllers (`AudioSettingsSectionController`, `DisplaySettingsSectionController`, `ControlsSettingsSectionController`, `AccessibilitySettingsSectionController`, `LocalizationSettingsSectionController` with `LocalizationSettingsOptions`) and `InputBindingStore.MergeDefaultSnapshot` instead of hand-rolling per-tab draft/commit/rollback logic.
   - Generate typed settings boilerplate with `[GenerateSettingsData]` from `GeWuYou.GFramework.Game.SourceGenerators`; load read-only YAML configs via `IReadOnlyFileProvider` (`PhysicalFileProvider` / `GodotReadOnlyFileProvider` for direct exported `res://` reads without `user://` disk cache copies).

4. **Coalesced Autosave Debouncing (`DirtyFlushDebouncePolicy`)**
   - Never hand-roll ad-hoc autosave float timers, max-wait accumulators, or re-entrant flush flags.
   - Use `GFramework.Gameplay.Common.Persistence.DirtyFlushDebouncePolicy` + `DirtyFlushDebounceOptions` (`IdleSeconds`, `MinIntervalSeconds`, `MaxDirtyAgeSeconds`):
     - Call `MarkDirty()` or `MarkDirty(long revision, bool highPriority = false)` on state mutation (set `highPriority: true` on pause/quit checkpoints to bypass `IdleSeconds` and `MinIntervalSeconds`).
     - Advance timers deterministically via `Step(deltaSeconds)` or evaluate readiness via `ShouldFlush(deltaSeconds)` (pure check, does not consume dirty state).
     - Reserve an in-flight revision with `TryReserveFlush(out long revision)` before starting async persistence, then report completion via `NotifyFlushSucceeded(revision)` or `NotifyFlushFailed(revision)` so mutations arriving mid-save re-arm cleanly and stale failures never roll back newer revisions.
