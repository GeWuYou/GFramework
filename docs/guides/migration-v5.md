---
title: "v5.0.0 Migration Guide"
description: "Complete breaking changes, net10.0 single-TFM baseline, zero-reflection NativeAOT boundaries, async-only storage and settings overhaul, post-initialization generator attributes, 97 normalized GF_<Module>_<NNN> diagnostic IDs, and quick upgrade checklist for GFramework v5.0.0."
packages:
  - "GeWuYou.GFramework"
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Cqrs"
  - "GeWuYou.GFramework.Game"
  - "GeWuYou.GFramework.Game.Modding"
  - "GeWuYou.GFramework.Game.Yaml"
  - "GeWuYou.GFramework.Godot"
  - "GeWuYou.GFramework.Godot.Acceptance"
  - "GeWuYou.GFramework.Godot.All"
  - "GeWuYou.GFramework.Networking"
  - "GeWuYou.GFramework.Core.SourceGenerators"
  - "GeWuYou.GFramework.Game.SourceGenerators"
  - "GeWuYou.GFramework.Cqrs.SourceGenerators"
  - "GeWuYou.GFramework.Godot.SourceGenerators"
  - "GeWuYou.GFramework.Analyzers"
host: ".NET 10 & Godot 4.8 .NET"
key_apis:
  - "IStorage"
  - "StorageSnapshot"
  - "UnifiedSettingsDataRepository"
  - "SettingsModel"
  - "GodotSettingsShell"
  - "AddCqrsRequestHandler"
  - "GodotRuntimeOptions"
  - "GodotGameStrict"
difficulty: "intermediate"
---

# GFramework v5.0.0 Migration Guide {#overview}

GFramework `v5.0.0` delivers a **single `.NET 10` baseline, zero-reflection NativeAOT purity, async-only persistence, cleaner package boundaries, and unified Roslyn tooling**. This major release removes all legacy `[Obsolete]` shims, consolidates every runtime and abstractions package onto `net10.0`, eliminates runtime reflection fallbacks across CQRS, JSON serialization, settings persistence, and networking, normalizes all 97 analyzer and source-generator diagnostic IDs, and standardizes all source generators onto zero-DLL `RegisterPostInitializationOutput` attributes.

> Upgrading from `v3.x`? Complete the [v4.0.0 Migration Guide](./migration-v4.md) first, then follow the steps below for `v5.0.0`.

## Quick Upgrade Checklist {#upgrade-checklist}

After updating your GFramework packages to `5.0.0`, walk through these items to finish the upgrade:

- [ ] **Move to `.NET 10`**: Set `<TargetFramework>net10.0</TargetFramework>` on consuming projects (`.NET SDK 10.0.403+`) and use Godot 4.8 `.NET`.
- [ ] **Add split packages where needed**: Install `GeWuYou.GFramework.Game.Yaml` / `GeWuYou.GFramework.Godot.Yaml` explicitly if you load YAML configs; install `GeWuYou.GFramework.Game.Modding` for code mods; install `GeWuYou.GFramework.Godot.Acceptance` (or `GeWuYou.GFramework.Godot.All`) for acceptance probes and debug console overlays.
- [ ] **Migrate `IStorage` to async-only calls**: Replace removed synchronous methods (`Exists`/`Read`/`Write`/`Delete`) with their `CancellationToken`-aware async equivalents and update `StorageSnapshot` imports to `GFramework.Core.Abstractions.Storage`.
- [ ] **Supply zero-reflection `JsonTypeInfo` / `JsonSerializerContext`**: Pass a source-generated `JsonSerializerContext` or `JsonTypeInfo<T>` to `JsonSerializer`, `JsonSaveDocumentCodec`, `EmbeddedRules.ReadJson<T>`, and `JsonPacketCodec<TEnvelope>`.
- [ ] **Replace reflection-based CQRS scanning**: Replace `AddCqrsHandlersFromAssembly` / `CqrsRuntimeModule(params Assembly[])` with `AddCqrsHandlers(CqrsRegistration.CreateRegistry())` from `GeWuYou.GFramework.Cqrs.SourceGenerators` or explicit typed registration (`AddCqrsRequestHandler<...>()`).
- [ ] **Update settings runtime & `GodotSettingsShell`**: Move `GodotSettingsRuntime` coalescing/shutdown lifecycle onto `SettingsModel<TRepository>` (`IAsyncDisposable`), and implement `RefreshLocalizedTexts()` and `HandleCancelInput()` on custom `IGameSettingsSection` classes.
- [ ] **Update renamed `GF_*` diagnostic IDs**: Use the [97-rule diagnostic ID mapping table](#diagnostic-id-normalization) below to update `.editorconfig`, `#pragma`, and `[SuppressMessage]` entries, and optionally opt into `<GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>`.
- [ ] **Remove direct `*.SourceGenerators.Abstractions` references**: Core and Godot generators now emit their `internal` attributes via `RegisterPostInitializationOutput` in the same namespaces with zero runtime DLLs.
- [ ] **Upgrade developer tools (optional)**: Install `gframework-game-tools v2.0.0` (`pip install -e tools/gframework-game-tools`) and configure `game_tools.toml` with the `gft` CLI.

---

## 1. Platform Baseline, Layering & Packaging (Wave A) {#wave-a}

### 1.1 Single `net10.0` Target Framework Baseline {#net10-baseline}

- **What changed**: All runtime packages, all 5 `*.Abstractions` contract packages, test projects, and samples target `net10.0` exclusively. Multi-targeting for `net8.0`/`net9.0`/`netstandard2.1`, `IsExternalInit` shims, and `NET9_0_OR_GREATER` conditional blocks have been removed.
- **Exception**: Roslyn source generators and analyzers (`*.SourceGenerators`, `GeWuYou.GFramework.Analyzers`) remain `netstandard2.0` as required by the Roslyn compiler host.
- **Action**: Update `<TargetFramework>` to `net10.0` across consuming projects.

### 1.2 Obsolete APIs and Legacy Shims Removed {#legacy-removals}

v5.0.0 removes legacy `[Obsolete]` APIs and v4.x compatibility shims cleanly:

| Removed API | Replacement |
| --- | --- |
| `BindableProperty<T>.Comparer` | Pass `IEqualityComparer<T>` via the constructor |
| `AbstractArchitecture`, `IGodotModule`, `ArchitectureAnchor` | Use `Architecture`, `IArchitectureModule`, and `GodotGameHost` |
| Legacy `GuardedSaveWorkflow` slot aliases | Use named slot APIs on `GuardedSaveWorkflow` / `GuardedSaveWorkflow<TProfile, TCheckpoint>` |
| 7-parameter `AddGodotGameRuntime(...)` | Use the `GodotRuntimeOptions` overload of `AddGodotGameRuntime(...)` |
| Static `GodotAudioSettings.Apply(...)` | Use the DI-injected settings applier instance |
| Empty marker interface `ISettingsSection` | Implement `ISettingsData` / `IGameSettingsSection` directly |
| 4 legacy source-generator base classes | Use the incremental generator pipeline |

### 1.3 Core Dependency Layering & Namespace Alignment {#layering-namespaces}

- **Core layering cleanup**: `ISimulationTimingSink`, `SimulationTimingScope`, and `NullSimulationTimingSink` moved to `GFramework.Core.Abstractions.Diagnostics`. `GFramework.Core` no longer references `GFramework.Gameplay.Common` or `GFramework.Gameplay.Timing` and no longer ships `TypeForwardedTo` attributes.
- **Package-aligned namespaces**:
  - `GFramework.Gameplay.Timing` types live under `GFramework.Gameplay.Timing`; `InputBuffer<TAction>` is now `sealed` and non-generic `InputBuffer` delegates via composition.
  - `GFramework.Game.Yaml` and `GFramework.Godot.Yaml` align their namespaces to `GFramework.Game.Yaml.*` and `GFramework.Godot.Yaml.*`.
  - Removed `PrivateAssets="all"` on `Abstractions` references in Godot packages so consumers receive contract assemblies transitively.

### 1.4 Split `Godot.Acceptance` & `Game.Modding` Packages and Meta-Package Redesign {#package-splits}

- **New `GeWuYou.GFramework.Godot.Acceptance`**: Extracts acceptance automation, debug console overlays, and UI readability probes (`GodotAcceptance`, `AddGodotAcceptance(...)`, `GodotDevScriptRunner`, `GodotDebugConsoleOverlay`, `GodotUiReadabilityProbe`, `UiReadabilityAnalyzer`) out of `GFramework.Godot` into the `GFramework.Godot.Acceptance` namespace.
- **New `GeWuYou.GFramework.Game.Modding`**: Extracts code-mod hosting (`GameModHost`, `GameModHostOptions`, `CodeModAdmission`, `GameModException`) out of `GFramework.Game` so pure AOT games that do not load code mods avoid pulling `AssemblyLoadContext` hosting code.
- **Meta-package updates**:
  - `GeWuYou.GFramework` aggregates `Core`, `Cqrs`, `Cqrs.Abstractions`, and `Game`, and **no longer transitively pulls `GeWuYou.GFramework.Game.Yaml` (`YamlDotNet`)** so default builds stay AOT-clean.
  - `GeWuYou.GFramework.Godot.All` aggregates `Godot`, `Godot.Acceptance`, `Godot.Vfx`, `Godot.Networking`, `Game.SourceGenerators`, `Godot.SourceGenerators`, and `Analyzers` (using `buildTransitive` targets for automatic schema and Godot file collection), without pulling `Godot.Yaml` by default.

### 1.5 `gframework-game-tools v2.0.0` Wheel & `gft` CLI {#game-tools-v2}

- **Installable wheel & CLI**: `tools/gframework-game-tools` is now a standard Python 3.11+ installable wheel (`pyproject.toml`) exposing the declarative `gft` CLI configured via `game_tools.toml`.
- **Highlights**: Pinned `.NET`/Godot toolchain resolution, isolated Linux Xvfb capture and UI readability audits, Windows Job Object + POSIX process-group full process-tree cleanup, custom export preset mapping with version stamping, multi-domain `.po` localization hygiene gates, and release tagging. See [Developer Tools](../tools/index.md).

---

## 2. Async-Only Storage, Zero-Reflection AOT & Settings (Wave B) {#wave-b}

### 2.1 Async-Only `IStorage` & First-Class `StorageSnapshot` {#async-storage}

- **Sync methods removed**: `IStorage` removes `Exists`, `Read`, `Write`, and `Delete` along with `.GetAwaiter().GetResult()` wrappers in every implementation; all async methods now accept `CancellationToken cancellationToken = default`.
- **First-class snapshots**: `ReadSnapshotAsync`, `WriteSnapshotAsync`, and `TryCreateSnapshotAsync` are promoted onto `IStorage`, and `StorageSnapshot` moves to `GFramework.Core.Abstractions.Storage`.
- **Simplified storage hierarchy**: `IStorageBackup`, `IExclusiveSnapshotStorage`, `BackupScopedStorage`, and `ExclusiveBackupScopedStorage` are removed. `ScopedStorage`, `FileStorage`, `GodotFileStorage`, `InMemoryStorage`, and `SteamCloudStorage` implement the unified async contract.

**Before (v4.x)**:

```csharp
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Storage;

if (storage.Exists("slot1.json"))
{
    var text = storage.Read("slot1.json");
}
var scoped = ScopedStorage.Create(innerStorage, "profiles/p1");
```

**After (v5.0.0)**:

```csharp
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Storage;

if (await storage.ExistsAsync("slot1.json", cancellationToken))
{
    var snapshot = await storage.ReadSnapshotAsync("slot1.json", cancellationToken);
}
var scoped = new ScopedStorage(innerStorage, "profiles/p1");
```

### 2.2 `DataRepository` / `SaveRepository` Removal & Zero-Reflection Serialization {#zero-reflection-data}

- **Removed unused repository wrappers**: `IDataRepository`, `DataRepository`, `ISaveRepository<T>`, `SaveRepository<T>`, and their dedicated companion types (`SaveConfiguration`, `SaveRepositoryOptions<T>`, `PreparedSave<T>`, `SaveCommitResult<T>`, `SavePreparationState`, `SavePreparationRequiredException<T>`, `ContentSaveOptions`, `ContentSaveReport`, `ContentSaveIssue`, `ContentSaveIssueKind`, `ModSavePolicy`, `ModSaveSession`, `ModSaveScope`) have been removed. `ISettingsDataRepository` no longer inherits `IDataRepository`. Use `VersionedDocumentStore<T>`, `GuardedSaveWorkflow`, and `SaveCatalogStore<TEntry, TPayload>`.
- **Zero-reflection JSON boundaries**:
  - `JsonSerializer` and `JsonSaveDocumentCodec` remove parameterless reflection constructors and reflection fallbacks; supply an explicit `IJsonTypeInfoResolver` (such as a source-generated `JsonSerializerContext`) or resolver-backed `JsonSerializerOptions` / `JsonTypeInfo<T>`.
  - `SettingsSnapshotCloner.Create(Type)` removes reflection activation; implement `ICloneable` (or annotate with `[GenerateSettingsData]`) or register via generic `GetData<T>()`.
  - `EmbeddedRules` removes reflection `ReadJson<T>(..., JsonSerializerOptions?)` and `ReadJsonWithTypeInfo<T>`, consolidating on `ReadJson<T>(Assembly, string, JsonTypeInfo<T>, Action<T>?)`.

### 2.3 Single-Layer UTF-8 Settings, `SettingsModel` Coalescing & Rewritten `GodotSettingsShell` {#settings-overhaul}

- **Single-layer UTF-8 JSON**: `UnifiedSettingsDataRepository` writes single-layer UTF-8 JSON (`{"version":1,"sections":{...}}`) via `VersionedDocumentStore` + `SaveMigrationGraph`, eliminating double-escaped JSON strings and synchronous `_lock.Wait()`. Removes `UnifiedSettingsFile`, synchronous `ClearReadOnlyLatch` (replaced by `ClearReadOnlyLatchAsync`), `ISettingsMigration`, `VersionedMigrationRunner`, and `SettingsModel.RegisterMigration` / `SettingsModel.ApplyAllAsync` (orchestrated via `SettingsSystem.ApplyAllAsync`).
- **`GodotSettingsRuntime` merged into `SettingsModel<TRepository>`**: Coalesced writes, shutdown flushing, discarding pending edits, and `IAsyncDisposable` teardown now live directly in `SettingsModel<TRepository>`.
- **Rewritten `GodotSettingsShell`**: Shares `SettingsDraftController<TDraft>` across sections, defers all node construction to `_Ready()`, cleans up automatically in `_ExitTree()`, eliminates `async void` signal handlers, adds `RefreshLocalizedTexts()` and `HandleCancelInput()` to `IGameSettingsSection`, and returns `Label` handles from `SettingsRowFactory` helpers.

### 2.4 CQRS Reflection-Fallback Purge & Explicit Typed Registration {#cqrs-aot}

- **Zero AOT/trimming suppressions**: Removes reflection assembly scanning, dynamic generic delegate compilation, and polymorphic slot reflection fallback from `GFramework.Cqrs` and `GFramework.Cqrs.Abstractions`, eliminating all 49 `RequiresUnreferencedCode` / `RequiresDynamicCode` / `UnconditionalSuppressMessage` annotations.
- **Removed APIs**:
  - `CqrsRuntimeModule(params Assembly[])` (use `CqrsRuntimeModule()` or `CqrsRuntimeModule(params ICqrsHandlerRegistry[])`)
  - `AddCqrsHandlersFromAssembly` / `AddCqrsHandlersFromAssemblies`
  - `CqrsReflectionFallbackAttribute`, `ICqrsHandlerRegistrar`, `ICqrsRegistrationService`, `CqrsRuntimeFactory.CreateHandlerRegistrar`, `CqrsRuntimeFactory.CreateRegistrationService`
  - `MethodInfo` constructors on `CqrsRequestInvokerDescriptor`, `CqrsStreamInvokerDescriptor`, and `CqrsNotificationInvokerDescriptor` (use generic `Create<...>(...)` / `CreateDirect<...>(...)` factories)
- **Migration**: Use `AddCqrsHandlers(CqrsRegistration.CreateRegistry())` from `GeWuYou.GFramework.Cqrs.SourceGenerators`, or call the new explicit zero-reflection registration extensions:
  - `services.AddCqrsRequestHandler<TRequest, TResponse, THandler>()`
  - `services.AddCqrsNotificationHandler<TNotification, THandler>()`
  - `services.AddCqrsStreamRequestHandler<TRequest, TResponse, THandler>()`
- **Compile-time `GF_Cqrs_001`**: `CqrsHandlerRegistryGenerator` no longer emits reflection fallbacks; inaccessible handlers or message types (such as `private`/`protected` nested handlers) now fail at compile time with `GF_Cqrs_001`.

### 2.5 Networking & Godot Source-Generated JSON AOT Purity {#networking-godot-aot}

- `GFramework.Networking` and `GFramework.Cqrs` now declare `<IsAotCompatible>true</IsAotCompatible>` and `<IsTrimmable>true</IsTrimmable>`.
- `LoopbackSteamPlatform`, `LoopbackSteamSocketsBackend`, `GodotDiagnosticEnvironmentCollector`, and `GodotLoggerSettingsLoader` now serialize via source-generated `JsonSerializerContext` types with zero runtime reflection.

---

## 3. Godot Runtime, Analyzers & Source Generators (Wave C) {#wave-c}

### 3.1 Godot Host, UI, Audio & Extensions Cleanup {#godot-runtime-cleanup}

- **`GodotRuntimeOptions` & UI input bridge wiring**: `AddGodotGameRuntime(..., GodotRuntimeOptions? options = null)` introduces `GodotRuntimeOptions` (`WireUiInputBridge = true` by default, with `GodotUiInputBridgeOptions UiInputBridge` for navigation actions and options), along with `IGodotUiInputBridgeAccessor` (`Current`, `IsAttached`), `IGodotHostActionBoundary`, `GodotUiRoot.InputBridge`, `GodotGameHost.UiInputBridge`, and `GodotUiInputBridge.NavigationActions` / `ApplyOptions` / `_ExitTree()` cleanup.
- **Retained UI disposal hardening**: `UiRegistry.RegisterRetained(..., onDisposeUnused, onDisposeOnStop)` tracks cleanup hooks executed by `UiService.StopAsync()` for owned retained instances. On Godot, `RegisterGodotRetained(..., bool ownsControl = false)` provides pre-created overloads alongside lazy factory overloads (`ownsControl = true`), backed by `GodotUiView.OwnsControl` to prevent dangling subscriptions or leaked controls after scene tree exit.
- **`AudioBusMap` & `GodotAudioServiceOptions` alignment**: Standardizes `AudioBusMap.DefaultSilentDb = -72f`, adds mutable `ManageAmbientBus { get; set; }`, `UiTargets` / `AmbientTargets`, `GetEffective*`, `GetPrimary*BusName()`, `ToAudioServiceOptions()`, and complete `Reset()`, paired with `GodotAudioServiceOptions.FromBusMap` / `ApplyBusMap` / `Reset()`.
- **`NodeExtensions` cleanup & cancellation**: Removes 10 legacy/unsafe methods (`QueueFreeX`, `FreeX`, `FindChildX<T>`, `AddChildXAsync`, `GetParentX<T>`, `GetRootNodeX`, `PrintTreeX`, `LogNodePath`, `WaitUntilReady(Action)`, `Paused(bool)`) and adds `CancellationToken` support to `WaitUntilReadyAsync`.

### 3.2 Source Generators Standardized on `RegisterPostInitializationOutput` {#post-init-attributes}

- **Why**: Previously, `GFramework.Core.SourceGenerators` and `GFramework.Godot.SourceGenerators` bundled companion `GFramework.Core.SourceGenerators.Abstractions.dll` and `GFramework.Godot.SourceGenerators.Abstractions.dll` assemblies that leaked compile-time-only DLLs into consumer build outputs.
- **v5.0.0 behavior**: Matching `GFramework.Game.SourceGenerators`, both generators now emit all compile-time attributes as `internal` sources via `RegisterPostInitializationOutput` (annotated with `[Conditional]` and `[GeneratedCode]`), delivering **zero runtime DLLs and zero build-output artifacts**.
- **All 10 emitted compile-time types (original namespaces preserved)**:
  - `GFramework.Core.SourceGenerators`: `PriorityAttribute` (`GFramework.Core.SourceGenerators.Abstractions.Bases`), `GenerateEnumExtensionsAttribute` (`GFramework.Core.SourceGenerators.Abstractions.Enums`)
  - `GFramework.Godot.SourceGenerators`: `AutoLoadAttribute`, `BindNodeSignalAttribute`, `GetNodeAttribute`, `NodeLookupMode`, `SceneTreeAttribute` (`GFramework.Godot.SourceGenerators.Abstractions`), and `AutoRegisterExportedCollectionsAttribute`, `AutoSceneAttribute`, `RegisterExportedCollectionAttribute` (`GFramework.Godot.SourceGenerators.Abstractions.UI`)
- **Action**: Existing `using` directives and attribute usage stay source-compatible; remove any direct project or assembly references to the retired `GFramework.Core.SourceGenerators.Abstractions` or `GFramework.Godot.SourceGenerators.Abstractions` projects/DLLs, and ensure every project using these attributes references the generator package directly.

### 3.3 All 97 Diagnostic IDs Normalized to `GF_<Module>_<NNN>` {#diagnostic-id-normalization}

v5.0.0 normalizes all 97 Roslyn analyzer and source-generator diagnostic IDs across the entire repository to strict two-segment `GF_<Module>_<NNN>` identifiers with zero duplicates and contiguous `001..N` numbering per module (closing the legacy `GF_AutoBehavior_003` gap and normalizing multi-segment IDs such as `GF_Common_Class_001` and `GF_Priority_Usage_001`).

#### Complete Old → New Mapping Table (51 Renamed IDs) {#diagnostic-id-mapping}

Update any `.editorconfig`, `Directory.Build.props`, `#pragma warning disable`, and `[SuppressMessage]` entries using this table:

| Old ID (v4.x) | New ID (v5.0.0) | Package | Description |
| --- | --- | --- | --- |
| `GF_Common_Class_001` | `GF_Common_001` | `SourceGenerators.Common` | Target class must be declared `partial` for code generation |
| `GF_Common_Class_002` | `GF_Common_002` | `SourceGenerators.Common` | Generated method name conflicts with an existing zero-parameter method |
| `GF_Common_Trace_001` | `GF_Common_003` | `SourceGenerators.Common` | Source generator trace diagnostic (`Info`) |
| `GF_Priority_Usage_001` | `GF_Priority_006` | `Core.SourceGenerators` | Suggests `GetAllByPriority<T>()` instead of `GetAll<T>()` on `IPrioritized` services (`Info`) |
| `GF_AutoBehavior_001` | `GF_GodotAutoScene_001` | `Godot.SourceGenerators` | `[AutoScene]` does not support nested classes |
| `GF_AutoBehavior_002` | `GF_GodotAutoScene_002` | `Godot.SourceGenerators` | `[AutoScene]` target class must inherit from a compatible Godot base type (`Godot.Node`) |
| `GF_AutoBehavior_004` | `GF_GodotAutoScene_003` | `Godot.SourceGenerators` | `[AutoScene]` attribute arguments are invalid (closes the legacy `003` gap) |
| `GF_AutoExport_001` | `GF_GodotAutoExport_001` | `Godot.SourceGenerators` | `[AutoRegisterExportedCollections]` does not support nested classes |
| `GF_AutoExport_002` | `GF_GodotAutoExport_002` | `Godot.SourceGenerators` | Registry member referenced by an exported collection was not found on the host type |
| `GF_AutoExport_003` | `GF_GodotAutoExport_003` | `Godot.SourceGenerators` | Compatible register method was not found on the registry member |
| `GF_AutoExport_004` | `GF_GodotAutoExport_004` | `Godot.SourceGenerators` | Exported collection member must be enumerable |
| `GF_AutoExport_005` | `GF_GodotAutoExport_005` | `Godot.SourceGenerators` | Exported collection must expose a generic enumerable element type |
| `GF_AutoExport_006` | `GF_GodotAutoExport_006` | `Godot.SourceGenerators` | Exported collection member must be an instance field or readable non-indexer instance property |
| `GF_AutoExport_007` | `GF_GodotAutoExport_007` | `Godot.SourceGenerators` | Registry member must be an instance field or readable non-indexer instance property |
| `GF_AutoExport_008` | `GF_GodotAutoExport_008` | `Godot.SourceGenerators` | `[RegisterExportedCollection]` constructor arguments are invalid (requires string member and method names) |
| `GF_Godot_GetNode_001` | `GF_GodotGetNode_001` | `Godot.SourceGenerators` | `[GetNode]` does not support nested classes |
| `GF_Godot_GetNode_002` | `GF_GodotGetNode_002` | `Godot.SourceGenerators` | `[GetNode]` field cannot be `static` |
| `GF_Godot_GetNode_003` | `GF_GodotGetNode_003` | `Godot.SourceGenerators` | `[GetNode]` field cannot be `readonly` |
| `GF_Godot_GetNode_004` | `GF_GodotGetNode_004` | `Godot.SourceGenerators` | `[GetNode]` field type must derive from `Godot.Node` |
| `GF_Godot_GetNode_005` | `GF_GodotGetNode_005` | `Godot.SourceGenerators` | Cannot infer node path from `[GetNode]` field name when no path is provided |
| `GF_Godot_GetNode_006` | `GF_GodotGetNode_006` | `Godot.SourceGenerators` | Custom `_Ready()` does not call `__InjectGetNodes_Generated()` |
| `GF_Godot_GetNode_007` | `GF_GodotGetNode_007` | `Godot.SourceGenerators` | Required `[GetNode]` target path not found in associated `.tscn` scene |
| `GF_Godot_GetNode_008` | `GF_GodotGetNode_008` | `Godot.SourceGenerators` | `[GetNode]` field type does not match node type in associated `.tscn` scene |
| `GF_Godot_BindNodeSignal_001` | `GF_GodotBindNodeSignal_001` | `Godot.SourceGenerators` | `[BindNodeSignal]` does not support nested classes |
| `GF_Godot_BindNodeSignal_002` | `GF_GodotBindNodeSignal_002` | `Godot.SourceGenerators` | `[BindNodeSignal]` handler method cannot be `static` |
| `GF_Godot_BindNodeSignal_003` | `GF_GodotBindNodeSignal_003` | `Godot.SourceGenerators` | Referenced node field was not found on the containing class |
| `GF_Godot_BindNodeSignal_004` | `GF_GodotBindNodeSignal_004` | `Godot.SourceGenerators` | Referenced node field must be an instance field |
| `GF_Godot_BindNodeSignal_005` | `GF_GodotBindNodeSignal_005` | `Godot.SourceGenerators` | Referenced field type must derive from `Godot.Node` |
| `GF_Godot_BindNodeSignal_006` | `GF_GodotBindNodeSignal_006` | `Godot.SourceGenerators` | Referenced CLR signal event was not found on the node field |
| `GF_Godot_BindNodeSignal_007` | `GF_GodotBindNodeSignal_007` | `Godot.SourceGenerators` | Callback method signature is not compatible with the referenced event delegate |
| `GF_Godot_BindNodeSignal_008` | `GF_GodotBindNodeSignal_008` | `Godot.SourceGenerators` | Custom `_Ready()` does not call `__BindNodeSignals_Generated()` |
| `GF_Godot_BindNodeSignal_009` | `GF_GodotBindNodeSignal_009` | `Godot.SourceGenerators` | Custom `_ExitTree()` does not call `__UnbindNodeSignals_Generated()` |
| `GF_Godot_BindNodeSignal_010` | `GF_GodotBindNodeSignal_010` | `Godot.SourceGenerators` | `[BindNodeSignal]` constructor argument must be a non-empty string literal |
| `GF_Godot_Project_001` | `GF_GodotProject_001` | `Godot.SourceGenerators` | Type annotated with `[AutoLoad]` must derive from `Godot.Node` |
| `GF_Godot_Project_002` | `GF_GodotProject_002` | `Godot.SourceGenerators` | Duplicate `[AutoLoad]` type mapping; generated accessor falls back to `Godot.Node` |
| `GF_Godot_Project_003` | `GF_GodotProject_003` | `Godot.SourceGenerators` | Generated AutoLoad identifier collision; stable numeric suffix appended |
| `GF_Godot_Project_004` | `GF_GodotProject_004` | `Godot.SourceGenerators` | Generated Input Action identifier collision; stable numeric suffix appended |
| `GF_Godot_Project_005` | `GF_GodotProject_005` | `Godot.SourceGenerators` | Duplicate AutoLoad entry in `project.godot` |
| `GF_Godot_Project_006` | `GF_GodotProject_006` | `Godot.SourceGenerators` | Duplicate Input Action entry in `project.godot` |
| `GF_Godot_Project_007` | `GF_GodotProject_007` | `Godot.SourceGenerators` | Generated layer name identifier collision; stable numeric suffix appended |
| `GF_Godot_Project_008` | `GF_GodotProject_008` | `Godot.SourceGenerators` | Generated audio bus identifier collision; stable numeric suffix appended |
| `GF_Godot_SceneTree_001` | `GF_GodotSceneTree_001` | `Godot.SourceGenerators` | `[SceneTree]` does not support nested classes |
| `GF_Godot_SceneTree_002` | `GF_GodotSceneTree_002` | `Godot.SourceGenerators` | `[SceneTree]` target class must derive from `Godot.Node` |
| `GF_Godot_SceneTree_003` | `GF_GodotSceneTree_003` | `Godot.SourceGenerators` | Matching `.tscn` scene `AdditionalFile` was not found |
| `GF_Godot_SceneTree_004` | `GF_GodotSceneTree_004` | `Godot.SourceGenerators` | Multiple `.tscn` scene files matched; specify an explicit `ScenePath` in `[SceneTree("...")]` |
| `GF_Godot_SceneTree_005` | `GF_GodotSceneTree_005` | `Godot.SourceGenerators` | Generated scene node property identifier collision; stable numeric suffix appended |
| `GF_Godot_L10n_001` | `GF_GodotL10n_001` | `Godot.SourceGenerators` | Duplicate `msgid` localization key in the same locale |
| `GF_Godot_L10n_002` | `GF_GodotL10n_002` | `Godot.SourceGenerators` | Localization key is missing in one or more locales |
| `GF_Godot_L10n_003` | `GF_GodotL10n_003` | `Godot.SourceGenerators` | Localization placeholder argument count mismatch across locales |
| `GF_Godot_L10n_004` | `GF_GodotL10n_004` | `Godot.SourceGenerators` | Generated localization key identifier collision; stable numeric suffix appended |
| `GF_Godot_L10n_005` | `GF_GodotL10n_005` | `Godot.SourceGenerators` | Malformed composite format placeholder in localization entry |

#### Unchanged Diagnostic IDs (46 Rules) {#diagnostic-id-unchanged}

The remaining 46 diagnostic IDs already conformed to `GF_<Module>_<NNN>` and remain unchanged in v5.0.0 (bringing the repository total to **97 normalized rules**):

- `GeWuYou.GFramework.Analyzers` (16): `GF_Size_001..004`, `GF_Arch_001..002`, `GF_Life_001..003`, `GF_Config_001`, `GF_Godot_001..004`, `GF_Reflect_001`, `GF_Det_001`
- `GeWuYou.GFramework.Core.SourceGenerators` (5): `GF_Priority_001..005`
- `GeWuYou.GFramework.Cqrs.SourceGenerators` (2): `GF_Cqrs_001..002`
- `GeWuYou.GFramework.Game.SourceGenerators` (23): `GF_ConfigSchema_001..017`, `GF_SettingsData_001..006`

### 3.4 New `GodotGameStrict` Preset & `GF_Life_001` / `GF_Det_001` CodeFixes {#preset-and-codefixes}

- **`GodotGameStrict` preset**: Combines strict Godot 4.8 rules with NativeAOT reflection and determinism gates (`forbid_reflection = true`, `allow_embedded_resources = true`, `forbid_reflection_json = true`, `forbid_dynamic = true`, errors on `GF_Reflect_001`, `GF_Det_001`, `GF_Arch_001..002`, `GF_Life_001..003`, `GF_Config_001`, `GF_Godot_001..004`, and warning on `GF_Size_003`):

```xml
<PropertyGroup>
  <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
</PropertyGroup>
```

- **2 new Roslyn CodeFixes (7 built-in total)**:
  - `GF_Life_001` (`ResourceLeaseCodeFixProvider`): Captures bare `Acquire`/`AcquireAsync`/`Retain` calls into `using var lease = ...;` or extracts inline `.Resource` dereferences onto a scoped `using var` lease.
  - `GF_Det_001` (`DeterminismCodeFixProvider`): Rewrites non-deterministic wall-clock calls to an in-scope `TimeProvider` (or injects a `TimeProvider` parameter), maps `Random.Shared` to an in-scope `DeterministicRandom`, or emits an auditable `#pragma warning disable/restore GF_Det_001` pair for non-simulation boundaries.

## Related Pages {#related}

- [Roslyn Analyzers & Built-in CodeFixes](../analyzers/index.md)
- [Source Generators Overview](../source-generators/index.md)
- [Troubleshooting](../troubleshooting.md)
- [API Reference & Package Map](../api-reference/index.md)
- [v4.0.0 Migration Guide](./migration-v4.md)
