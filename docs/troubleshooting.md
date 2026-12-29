---
title: "Troubleshooting"
description: "Structured symptom-to-fix diagnostic guide for DI scopes, async init, EventBus, Godot threading and exports, save migration, source generators, and Steam/ENet networking."
packages:
  - "GeWuYou.GFramework"
  - "GeWuYou.GFramework.Godot"
  - "GeWuYou.GFramework.Analyzers"
  - "GeWuYou.GFramework.Networking.Steam"
host: "any-dotnet-or-godot"
key_apis:
  - "IServiceScopeFactory"
  - "IAsyncInitializable"
  - "IEventBus"
  - "IGameDispatcher"
  - "VersionedDocumentStore<T>"
  - "SteamworksNativeResolver"
difficulty: "intermediate"
---

# Troubleshooting {#overview}

Use this reference to diagnose common runtime, build-time, and host-integration issues by symptom.

## Dependency injection & scopes {#di-scopes}

| Symptom | Likely root cause | Diagnostic check | Fix |
| --- | --- | --- | --- |
| `InvalidOperationException`: unable to resolve service `T` | Service was never registered, registered under concrete type instead of interface, or handler registry was not added | Check `Architecture` / `IArchitectureModule` registrations and verify `services.AddCqrsHandlers(...)` was called | Register the exact interface/service pair before building the provider; for CQRS handlers in another library, call its public registration facade. |
| Cannot resolve scoped service from root provider / singleton | A singleton constructor injects a scoped dependency directly | Enable `ValidateScopes = true` in debug/test service providers | Inject `IServiceScopeFactory` into long-lived services or dispatch scoped work through `ICqrsRuntime` scopes. |
| `GF_Arch_002` compiler warning/error in a gameplay class | Gameplay service accesses `IArchitecture.Services` or injects `IServiceProvider` outside a composition root | Inspect the diagnostic location reported by `GeWuYou.GFramework.Analyzers` | Refactor to constructor injection; if the file is genuinely a composition root or test harness, mark `gframework_arch.composition_root = true` in `.editorconfig`. |

See [Dependency injection](./core/ioc.md) and [Roslyn analyzers](./analyzers/index.md).

## Asynchronous initialization & shutdown {#async-init}

| Symptom | Likely root cause | Diagnostic check | Fix |
| --- | --- | --- | --- |
| Startup hangs or never reaches ready state | An `IAsyncInitializable` awaits a task that never completes or deadlocks on `.Result`/`.Wait()` on the main thread | Log component names on entry/exit of `InitializeAsync` and check for blocking `.GetAwaiter().GetResult()` calls | Use `async`/`await` end-to-end, pass a bounded `CancellationToken`, and avoid synchronous waits on the Godot main thread. |
| Component A fails because Component B is not initialized yet | Wrong registration order or missing explicit `order:` parameter | Inspect `AddComponent(..., order: ...)` calls in your `Architecture` | Set deterministic `order:` values (lower runs earlier) or model explicit initialization dependencies. |
| `ObjectDisposedException` during shutdown | Background coroutine or async callback runs after `DisposeAsync()` completes | Check whether the host shutdown `CancellationToken` was passed to background tasks and coroutines | Link all scene/service tokens to the host shutdown token and await/cancel pending tasks before disposing shared services. |

See [Asynchronous initialization](./core/async-initialization.md).

## EventBus, subscriptions & resource leases {#events-resources}

| Symptom | Likely root cause | Diagnostic check | Fix |
| --- | --- | --- | --- |
| Event handler is never invoked | Subscribed to a different `IEventBus` instance, mismatched generic event type `T`, or subscription was disposed prematurely | Verify both publisher and subscriber resolve the same singleton `IEventBus` and use the exact same event `struct`/`record` type | Register `IEventBus` as a singleton, verify event type equality, and hold the returned `IDisposable` subscription for the observer's lifetime. |
| Event handler fires twice or after UI page closed | Missing `Dispose()` on `IEventBus.Subscribe(...)` handle or missing `__UnbindNodeSignals_Generated()` in `_ExitTree()` | Enable `GF_Life_002` and check `GF_GodotBindNodeSignal_009` warnings | Store subscription handles in a composite disposable released on page close / `_ExitTree()`, and always pair signal bind/unbind hooks. |
| `GF_Life_001` build error or memory never freed after scene change | `IResourceHandle<T>` returned by `Acquire`/`AcquireAsync`/`Retain` was not captured or not disposed | Check `GF_Life_001` diagnostics and inspect active reference counts in `IResourceManager` | Capture every lease in a `using` variable or an owning field disposed when the scene/page exits. |

See [Synchronous event bus](./core/events.md) and [Resource leases](./core/resource.md).

## Godot 4.8 main thread, UI & exports {#godot-issues}

| Symptom | Likely root cause | Diagnostic check | Fix |
| --- | --- | --- | --- |
| Godot thread-affinity error or random crash when updating nodes | Scene tree API called from thread-pool continuation (for example after `ConfigureAwait(false)` or background socket callback) | Check for `GF_Life_003` warnings and inspect stack trace thread origin | Remove `ConfigureAwait(false)` in Godot nodes/UI views and marshal background callbacks via `IGameDispatcher` initialized on the main thread. |
| YAML configs or schemas missing in exported build (work in Editor) | Export preset filters out `*.yaml`, `*.yml`, or `*.schema.json` non-resource files | Inspect **Project → Export → Resources → Filters to export non-resource files** | Add `*.yaml, *.yml, *.schema.json` to the export filter list and verify case-sensitive paths. See [Godot exports and reloads](./game/config-system.md#godot). |
| `[GetNode]` field is `null` or throws `NodeNotFoundException` at runtime | Node does not have **Access as Unique Name** (`%`) enabled, or custom `_Ready()` forgot to call `__InjectGetNodes_Generated()` | Check for `GF_GodotGetNode_006` warning and verify `%NodeName` in `.tscn` | Enable **Access as Unique Name** or specify an explicit `Path`/`Lookup = NodeLookupMode.RelativePath`, and call `__InjectGetNodes_Generated()` first in `_Ready()`. |

See [Compose a Godot host](./godot/architecture.md) and [Mount Godot UI](./godot/ui.md).

## Save files & version migration {#saves-migration}

| Symptom | Likely root cause | Diagnostic check | Fix |
| --- | --- | --- | --- |
| Old save fails to load after a game update | Missing migration step from saved version to current schema version, or confirmation required before committing migration | Inspect the prepared `DocumentLoadResult<T>` / migration candidate diagnostics before committing | Register an incremental migration chain and handle confirmation states cleanly. See [Load and confirm](./game/data.md#load). |
| Save file corrupted after crash or power loss | Writing directly to target file without atomic snapshot/backup strategy | Verify whether `IStorage.WriteSnapshotAsync` / `VersionedDocumentStore<T>` or `GuardedSaveWorkflow` guards are configured | Route saves through `VersionedDocumentStore<T>` / `GuardedSaveWorkflow` with atomic `StorageSnapshot` staging and backups, and verify `user://` write permissions. |

## Source generators {#generator-issues}

| Symptom | Likely root cause | Diagnostic check | Fix |
| --- | --- | --- | --- |
| Generated class (`AutoLoads`, `InputActions`, `CqrsRegistration`, `GeneratedConfigCatalog`) does not exist | Generator package not installed in the consuming `.csproj`, or input files (`project.godot`, `*.schema.json`) missing from `AdditionalFiles` | Check `<PackageReference Include="GeWuYou.GFramework.*.SourceGenerators" />`, build output warnings/errors, and `<EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>` | Install the matching generator package directly in the consumer project; for project references, add `<AdditionalFiles>` explicitly. |
| `GF_Cqrs_001` build error | Concrete CQRS handler or its message type is inaccessible to generated code (for example a `private`/`protected` nested handler class) and cannot be statically registered without reflection fallback | Inspect the reported handler type and its enclosing type/message accessibility | Change the handler and message types to `internal` or `public`, or register the handler explicitly via the typed registration APIs (`RegisterRequestHandler<TRequest, TResponse, THandler>()` / `RegisterNotificationHandler<TNotification, THandler>()`). |
| `GF_Cqrs_002` build error | Version skew or incompatible contract between `GeWuYou.GFramework.Cqrs` and `GeWuYou.GFramework.Cqrs.SourceGenerators` | Compare package versions in `.csproj` or `Directory.Packages.props` | Align both packages to the exact same version and run `dotnet build --no-incremental`. |
| `GF_ConfigSchema_014` / `015` / `016` / `017` | Schema uses duplicate normalized keys, `oneOf`/`anyOf`, open objects (`additionalProperties != false`), or tuple arrays | Read the exact schema path printed in the MSBuild error | Adjust the schema to GFramework's supported closed-object subset. See [Schema config generator](./source-generators/schema-config-generator.md). |

## Networking & Steam native loading {#networking-steam}

| Symptom | Likely root cause | Diagnostic check | Fix |
| --- | --- | --- | --- |
| `SteamworksPlatform` initialization fails with native library load error (`DllNotFoundException` / `SteamInitFailureKind`) | Platform `steam_api64.dll` / `libsteam_api.so` / `libsteam_api.dylib` missing from output directory, Steam client not running, or missing `steam_appid.txt` during local dev | Inspect `SteamInitFailureKind` and verify `SteamworksNativeResolver` search paths alongside the executable | Place the matching Steamworks native binary in the runtime directory, ensure Steam is running (or use `NullSteamPlatform` / `LoopbackSteamPlatform` for offline/CI runs), and provide `steam_appid.txt` locally. |
| Remote packets rejected or ignored by host | Protocol version mismatch, rate limit exceeded, or sequence number out of window | Subscribe to `PeerMessageDecodeFailedEventArgs` and inspect `SequenceCheckOutcome` / `SeatReconnectRejectReason` logs | Verify client and host use matching `IPacketCodec<TEnvelope>` schema versions and review `HostSeatAuthorityOptions` rate/grace-window settings. |

See [Networking and transports](./networking/index.md).
