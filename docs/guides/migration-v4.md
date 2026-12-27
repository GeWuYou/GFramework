---
title: "v4.0.0 Migration Guide"
description: "Breaking cleanups, Before/After migration examples, quick upgrade checklist, and NativeAOT, new packages, Roslyn CodeFixes, Gameplay, Core, CQRS, Arch ECS, Godot 4, and Steam highlights in GFramework v4.0.0."
packages:
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Cqrs"
  - "GeWuYou.GFramework.Game"
  - "GeWuYou.GFramework.Ecs.Arch"
  - "GeWuYou.GFramework.Gameplay.Common"
  - "GeWuYou.GFramework.Gameplay.Stats"
  - "GeWuYou.GFramework.Gameplay.Timing"
  - "GeWuYou.GFramework.Godot"
  - "GeWuYou.GFramework.Godot.All"
  - "GeWuYou.GFramework.Networking.Steam"
  - "GeWuYou.GFramework.Testing"
  - "GeWuYou.GFramework.Analyzers"
host: ".NET 8/9/10 & Godot 4.8 .NET"
key_apis:
  - "ScopedStorage.Create"
  - "BackupScopedStorage"
  - "ExclusiveBackupScopedStorage"
  - "ISettingsSystem.ResetAsync"
  - "GameplayTag"
  - "StatContainer"
  - "InputBuffer"
  - "CoyoteTime"
  - "ArchCommandBuffer"
  - "GodotThreadedResourceLoader"
  - "SteamCloudStorage"
difficulty: "intermediate"
---

# GFramework v4.0.0 Migration Guide {#overview}

GFramework `v4.0.0` focuses on **leaner runtime dependencies, sharper contracts, NativeAOT readiness, and production-grade gameplay, engine, and platform capabilities**. This major release removes five legacy dependencies and contract mismatches cleanly (without `[Obsolete]` shims), while introducing NativeAOT/trimming support, an all-in-one Godot meta-package, a dedicated testing package, five built-in Roslyn CodeFixes, and major upgrades across Core, CQRS, Arch ECS, Gameplay, Godot 4, and Steam.

> Upgrading from `v2.x`? Complete the [v3.0.0 Migration Guide](./migration-v3.md) first, then follow the steps below for `v4.0.0`.

## Quick Upgrade Checklist {#upgrade-checklist}

After bumping your GFramework package versions to `4.0.0`, walk through these items to finish the upgrade in a few minutes:

- [ ] **Explicit console logging**: Standalone apps using `AddConsole()` or `AddSimpleConsole()` must add a direct `<PackageReference Include="Microsoft.Extensions.Logging.Console" />` and register the console provider inside `Architecture.ConfigureServices`.
- [ ] **Replace removed Arch ECS demo types**: Replace any references to `GFramework.Ecs.Arch.Components.Position`, `Velocity`, or `GFramework.Ecs.Arch.Systems.MovementSystem` with your own component structs and systems.
- [ ] **Remove static `EasyEvents` globals**: Migrate `EasyEvents.Get<T>()`, `Register<T>()`, and `GetOrAdd<T>()` to DI-injected `IEventBus` (recommended) or an instance-scoped `EasyEvents`.
- [ ] **Update custom `ISettingsSystem` implementations**: Narrow custom `ResetAsync<T>` implementations to `where T : class, ISettingsData, new()`; callers can now call `ResetAsync<TData>()` directly on pure settings data classes.
- [ ] **Audit `ScopedStorage` backup/exclusive casts**: When snapshot backup (`IStorageBackup`) or exclusive creation (`IExclusiveSnapshotStorage`) is needed on a scoped storage, use `ScopedStorage.Create(inner, prefix)` or construct `BackupScopedStorage` / `ExclusiveBackupScopedStorage` directly.
- [ ] **Adopt v4.0 DX upgrades (optional)**: Consider `GeWuYou.GFramework.Godot.All`, `GeWuYou.GFramework.Testing`, and `<GFrameworkAnalyzerPreset>` (`GodotStrict` / `CoreAot`).

## Breaking Changes {#breaking-changes}

### 1. `GFramework.Core` No Longer Transitively Pulls `Microsoft.Extensions.Logging.Console` {#logging-console}

- **Why**: Godot hosts (which log through `GodotLoggerProvider`), mobile builds, and NativeAOT targets do not need the .NET console logging provider. Pulling `Microsoft.Extensions.Logging.Console` transitively from `GFramework.Core` and calling `builder.AddConsole()` by default inside `Architecture` bloated publish output and spun up an unused console logging queue on non-console hosts.
- **What changed**:
  - Removed `<PackageReference Include="Microsoft.Extensions.Logging.Console" />` from `GeWuYou.GFramework.Core`.
  - `Architecture` default logging setup now calls `descriptions.AddLogging()` without registering a console provider automatically.

**Before (v3.x)**:

```xml
<!-- MyConsoleApp.csproj: implicitly relied on GFramework.Core pulling Logging.Console -->
<ItemGroup>
  <PackageReference Include="GeWuYou.GFramework.Core" Version="3.9.0" />
</ItemGroup>
```

```csharp
// Architecture automatically wrote logs to the console
internal sealed class AppArchitecture : Architecture
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<OrderProcessor>();
    }
}
```

**After (v4.0.0)**:

```xml
<!-- MyConsoleApp.csproj: console apps install the console provider explicitly -->
<ItemGroup>
  <PackageReference Include="GeWuYou.GFramework.Core" Version="4.0.0" />
  <PackageReference Include="Microsoft.Extensions.Logging.Console" Version="10.0.0" />
</ItemGroup>
```

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// Console hosts register a console provider explicitly; Godot hosts register GodotLoggerProvider
internal sealed class AppArchitecture : Architecture
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddLogging(builder => builder.AddSimpleConsole());
        services.AddSingleton<OrderProcessor>();
    }
}
```

See also: [Application Logging](../core/logging.md) · [1. Prepare the Environment](../tutorials/basic/01-environment.md)

---

### 2. `GFramework.Ecs.Arch` Removes Demo `Position`, `Velocity`, and `MovementSystem` {#ecs-demo-types}

- **Why**: `Position`, `Velocity`, and `MovementSystem` were 2D sample types. Real games vary widely in coordinate space (2D vs 3D, fixed-point vs float, `Vector2` vs `Vector3`) and movement physics, so shipping demo types in the runtime package caused naming collisions and unused surface area.
- **Removed types**:
  - `GFramework.Ecs.Arch.Components.Position`
  - `GFramework.Ecs.Arch.Components.Velocity`
  - `GFramework.Ecs.Arch.Systems.MovementSystem`

**Before (v3.x)**:

```csharp
using Arch.Core;
using GFramework.Ecs.Arch;
using GFramework.Ecs.Arch.Components;
using GFramework.Ecs.Arch.Systems;

using var world = World.Create();
using var movement = new MovementSystem(world);
var runtime = new ArchRuntime(world, [movement]);
runtime.Initialize();
world.Create(new Position(0f, 0f), new Velocity(10f, 5f));
```

**After (v4.0.0)**:

```csharp
using System.Runtime.InteropServices;
using Arch.Core;
using Arch.System;
using GFramework.Ecs.Arch;

[StructLayout(LayoutKind.Auto)]
internal struct Position(float x, float y)
{
    public float X { get; set; } = x;
    public float Y { get; set; } = y;
}

[StructLayout(LayoutKind.Auto)]
internal struct Velocity(float x, float y)
{
    public float X { get; set; } = x;
    public float Y { get; set; } = y;
}

internal sealed class MovementSystem(World world)
    : BaseSystem<World, float>(world), IEcsPhaseSystem
{
    private readonly QueryDescription _query =
        new QueryDescription().WithAll<Position, Velocity>();

    public EcsUpdatePhase Phase => EcsUpdatePhase.Simulation;

    public override void Update(in float deltaTime)
    {
        var dt = deltaTime;
        World.Query(in _query, (ref Position pos, ref Velocity vel) =>
        {
            pos.X += vel.X * dt;
            pos.Y += vel.Y * dt;
        });
    }
}
```

See also: [Run Arch ECS Systems](../ecs/arch.md)

---

### 3. `EasyEvents` Removes Static Global Singleton `MGlobalEvents` {#easy-events-global}

- **Why**: Process-wide hidden singletons leak subscriptions across parallel unit tests, multi-world hosts, and hot reloads.
- **Removed members** (`GFramework.Core.Events.EasyEvents`):
  - Private static singleton `MGlobalEvents`
  - Static methods `EasyEvents.Get<T>()`, `EasyEvents.Register<T>()`, and `EasyEvents.GetOrAdd<T>()`
- **Retained members**: Instance methods `AddEvent<T>()`, `GetEvent<T>()`, and `GetOrAddEvent<T>()` remain available; DI-injected `IEventBus` is recommended for application code.

**Before (v3.x)**:

```csharp
using GFramework.Core.Events;

// Relied on a hidden process-wide static singleton
EasyEvents.Register<ScoreEvent>();
var scoreEvent = EasyEvents.GetOrAdd<ScoreEvent>();
scoreEvent.Register(() => OnScoreChanged());
scoreEvent.Trigger();
```

**After (v4.0.0 — Recommended: DI-Injected `IEventBus`)**:

```csharp
using System;
using GFramework.Core.Abstractions.Events;

internal sealed class ScoreHud : IDisposable
{
    private readonly IDisposable _scoreSub;

    public ScoreHud(IEventBus eventBus)
    {
        _scoreSub = eventBus.Subscribe<ScoreChanged>(OnScoreChanged);
    }

    public void Dispose() => _scoreSub.Dispose();

    private void OnScoreChanged(ScoreChanged e) { /* update UI */ }
}
```

**After (v4.0.0 — Instance-Scoped `EasyEvents`)**:

```csharp
using GFramework.Core.Events;

// Owned per composition root or component instead of process-wide static state
var events = new EasyEvents();
var scoreEvent = events.GetOrAddEvent<ScoreEvent>();
using var subscription = scoreEvent.Register(() => OnScoreChanged());
scoreEvent.Trigger();
```

See also: [Synchronous Event Bus](../core/events.md)

---

### 4. `ISettingsSystem.ResetAsync<T>` Constraint Simplified to `ISettingsData` {#settings-reset}

- **Why**: In the recommended split Data + Applicator pattern, pure settings data types (such as `AudioSettings` or `GraphicsSettings`) do not implement `IResetApplyAbleSettings`, which previously prevented calling `settingsSystem.ResetAsync<AudioSettings>()`.
- **What changed** (`GFramework.Game.Abstractions.Setting.ISettingsSystem` and `GFramework.Game.Setting.SettingsSystem`):
  - Generic constraint simplified from `where T : class, ISettingsData, IResetApplyAbleSettings, new()` to **`where T : class, ISettingsData, new()`**.
  - Resets data via `_model.Reset<T>()` and automatically reapplies every registered applicator in `_model.AllApplicators()` whose `DataType == typeof(T)` via `TryApplyAsync`, aggregating any applicator failures into `AggregateException`.
- **Impact**: Custom `ISettingsSystem` implementations or mocks must update their generic constraint; existing callers and combined data/applicator types continue to work while split data types gain direct per-section reset.

**Before (v3.x)**:

```csharp
// v3.x: Pure AudioSettings could not satisfy IResetApplyAbleSettings, forcing ResetAllAsync()
// or coupling applicator logic directly onto the data model.
await settingsSystem.ResetAllAsync(cancellationToken);

// Custom implementations had to carry the combined constraint
public Task ResetAsync<T>(CancellationToken cancellationToken = default)
    where T : class, ISettingsData, IResetApplyAbleSettings, new() => ...;
```

**After (v4.0.0)**:

```csharp
// v4.0.0: Reset a single settings section directly; matching applicators (e.g. GodotAudioSettings) reapply automatically
await settingsSystem.ResetAsync<AudioSettings>(cancellationToken);

// Custom implementations use the simplified data-only constraint
public Task ResetAsync<T>(CancellationToken cancellationToken = default)
    where T : class, ISettingsData, new() => ...;
```

See also: [Player Settings](../game/setting.md)

---

### 5. `ScopedStorage` Split for Strict LSP (`BackupScopedStorage` & `ExclusiveBackupScopedStorage`) {#scoped-storage-lsp}

- **Why**: Previously, `ScopedStorage` unconditionally implemented `IStorageBackup` and `IExclusiveSnapshotStorage` even when the wrapped `IStorage` lacked snapshot support, throwing `NotSupportedException` at runtime and forcing repositories to rely on internal capability flags.
- **What changed** (`GFramework.Game.Storage`):
  - `ScopedStorage` is now non-sealed and implements **only `IScopedStorage` (`IStorage`)**—never falsely advertising `IStorageBackup` or `IExclusiveSnapshotStorage` and never throwing `NotSupportedException`. It exposes `protected IStorage Inner`, `protected string Key(string key)`, and `public virtual IStorage Scope(string scope)`.
  - Added **`BackupScopedStorage : ScopedStorage, IStorageBackup`** (fail-fast constructor validates `IStorageBackup`; `Scope(...)` preserves `BackupScopedStorage`).
  - Added **`ExclusiveBackupScopedStorage : BackupScopedStorage, IExclusiveSnapshotStorage`** (fail-fast constructor validates both interfaces; `Scope(...)` preserves `ExclusiveBackupScopedStorage`).
  - Added factory **`ScopedStorage.Create(IStorage inner, string prefix)`**, which inspects `inner` and returns the exact wrapper matching its real capabilities so `storage is IStorageBackup` and `storage is IExclusiveSnapshotStorage` are always truthful.

**Before (v3.x)**:

```csharp
using GFramework.Game.Storage;

// ScopedStorage always claimed to implement IStorageBackup even if innerStorage did not,
// failing with NotSupportedException only when ReadSnapshotAsync was called.
var scoped = new ScopedStorage(innerStorage, "saves/slot_1");
IStorageBackup backup = scoped; // Compile error in v4.0.0
```

**After (v4.0.0)**:

```csharp
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Storage;

// Option A (recommended): Factory preserves the exact capability set of innerStorage
ScopedStorage scoped = ScopedStorage.Create(innerStorage, "saves/slot_1");
if (scoped is IStorageBackup backup)
{
    var snapshot = await backup.ReadSnapshotAsync("save.json", cancellationToken);
}

// Option B: Explicit construction when backup/exclusive capabilities are guaranteed (fail-fast ctor)
var backupScoped = new BackupScopedStorage(fileStorage, "saves/slot_1");
var exclusiveScoped = new ExclusiveBackupScopedStorage(fileStorage, "saves/slot_1");
```

See also: [File Storage & Snapshots](../game/storage.md)

---

## Major New Capabilities & Adoption Guide {#new-capabilities}

### NativeAOT & Trimming Support {#native-aot}

The core runtime stack is now annotated with `IsAotCompatible=true` and `IsTrimmable=true`, publishing cleanly under `dotnet publish /p:PublishAot=true` with zero `IL2xxx`/`IL3xxx` warnings:

- `GeWuYou.GFramework.Core` (including `WeakEvent<T>`, `LocalizationManager`, zero-reflection HFSM payload dispatch, and generic `ObjectPool<T>`)
- `GeWuYou.GFramework.Cqrs` (source-generated `CqrsRegistration` typed dispatch and `ObservabilityBehavior`)
- `GeWuYou.GFramework.Game` (`System.Text.Json` pipeline, settings, and storage)
- `GeWuYou.GFramework.Ecs.Arch` (multi-phase scheduling, `ArchCommandBuffer`, and `ArchWorldRegistry` with zero reflection)

Pair this with the `CoreAot` analyzer preset below to catch reflection, `dynamic`, and non-deterministic APIs at compile time.

### New NuGet Packages: `Godot.All` & `Testing` {#new-packages}

| NuGet Package | Target Audience | Highlights |
| --- | --- | --- |
| **`GeWuYou.GFramework.Godot.All`** | All-in-one meta-package for final Godot 4.8 `.NET` (`net10.0`) game projects | Bundles `Godot`, `Godot.Vfx`, `Godot.Yaml`, `Godot.Networking`, `Godot.SourceGenerators`, and `Analyzers` in one reference; keep pure domain libraries on granular packages |
| **`GeWuYou.GFramework.Testing`** | Test-runner-agnostic, NativeAOT-compatible test doubles (`net8.0`/`9.0`/`10.0`) | `TestArchitectureHarness`, `ManualTimeSource` (extends BCL `TimeProvider` with deterministic `CreateTimer`), `InMemoryStorage` (`FailNext`/`FaultInjector`), `EventRecorder<TEvent>`, `InMemorySettingsRepository` |

```bash
# Single meta-package install for a Godot 4.8 game project
dotnet add package GeWuYou.GFramework.Godot.All

# Test doubles for any .NET test project (NUnit / xUnit / MSTest / TUnit)
dotnet add package GeWuYou.GFramework.Testing
```

See also: [Installation & Packages](../getting-started/installation.md)

### Roslyn CodeFixes & Opt-In Analyzer Presets {#roslyn-dx}

`GeWuYou.GFramework.Analyzers` now ships **5 zero-runtime-dependency `CodeFixProvider`s** and **2 opt-in `.globalconfig` presets**:

- **Built-in automated fixes**:
  - `GF_Godot_001`: Rewrites `Control.SetAnchorsPreset(...)` to `SetAnchorsAndOffsetsPreset(...)` (dropping the incompatible legacy `keepOffsets` boolean argument).
  - `GF_Godot_002`: Replaces hardcoded input action strings with generated `InputActions.<Constant>` (respecting imports and symbol shadowing).
  - `GF_Life_002`: Captures discarded subscription/pause handles (`var handle = ...;`) or inserts an explicit discard (`_ = ...;`).
  - `GF_Life_003`: Removes `.ConfigureAwait(false)` or preserves `ConfigureAwaitOptions.ContinueOnCapturedContext` inside Godot/UI hosts.
  - `GF_Common_Class_001`: Adds missing `partial` modifiers across single- or multi-file source-generator targets.
- **One-line opt-in presets** (`global_level = -10`, so your project `.editorconfig` always overrides them):

```xml
<PropertyGroup>
  <!-- Choose GodotStrict, CoreAot, or combine them: GodotStrict;CoreAot -->
  <GFrameworkAnalyzerPreset>GodotStrict</GFrameworkAnalyzerPreset>
</PropertyGroup>
```

See also: [Roslyn Analyzers](../analyzers/index.md)

### Standalone Gameplay, Core, CQRS & Arch ECS Upgrades {#core-gameplay-ecs}

- **Standalone Gameplay Packages** ([Standalone Gameplay Packages](../game/gameplay-packages.md) · [Gameplay Stat Evaluation](../game/gameplay-stats.md)):
  - **`GFramework.Gameplay.Common`**: Hierarchical zero-alloc validated `GameplayTag` (e.g. `Status.Debuff.Burn`, `Matches`/`IsParentOf`/`IsAncestorOf`/`IsDescendantOf`), reference-counted `GameplayTagSet`, and composable `GameplayTagQuery` / `GameplayTagQueryBuilder` (`RequireAll`/`RequireAny`/`BlockAny`/`And`/`Or`/`Not`).
  - **`GFramework.Gameplay.Stats`**: Stateful dirty-cached `StatContainer` (`StatModifierHandle`, `StatModifierEntry`, `StatContainerSnapshot`) delegating to `StatEvaluator`, with `ClearSource`, `EvaluateWithTrace`, and `CaptureSnapshot`.
  - **`GFramework.Gameplay.Timing`** (namespace `GFramework.Core.Time`): Action-feel primitives `InputBuffer<TAction>` / `InputBuffer` (`Buffer`/`TryConsume`/`HasBuffered`/`Advance`) and `CoyoteTime` (`MarkGrounded`/`LeaveGround`/`Advance`/`CanTrigger`/`TryConsume`).
- **Core Localization, State Machine & Generic Pooling**:
  - **Localization** ([Game Text Localization](../core/localization.md)): Pluggable `ILocalizationTableSource` (`FileLocalizationTableSource`, `InMemoryLocalizationTableSource`, `JsonLocalizationTableSource`), `Bcp47LocaleFallbackChain` (`zh-Hans-CN` → `zh-Hans` → `zh` → default), `IPluralRuleResolver` / `CldrPluralRuleResolver` + `LocalizationPluralCategory` (`Zero`/`One`/`Two`/`Few`/`Many`/`Other`), and lock-free atomic immutable snapshot swaps on `Initialize`/`SetLocale`/`Reload`.
  - **Hierarchical State Machine (HFSM)** ([Asynchronous State Machines](../core/state-machine.md)): `IHierarchicalState` with Lowest Common Ancestor (LCA) exit/entry ordering (`ActiveStateHierarchy`, `IsInState<TState>()`), zero-reflection typed payloads (`IPayloadState<in TPayload>`, `IAsyncPayloadState<in TPayload>`, `ChangeToAsync<TState, TPayload>(payload)`), re-entrant-safe `QueueTransition` / `ProcessQueuedTransitionsAsync` with loop guard, opt-in `allowSelfTransition: true`, and cancellable `StopAsync(CancellationToken)`.
  - **Generic Object Pool** ([Object Pools](../core/pool.md)): First-class `ObjectPool<T>` (capacity cap, `onGet`/`onRelease`/`onDestroy` callbacks, thread-safe and single-threaded modes) and zero-allocation `PooledObject<T>` rent scopes.
- **CQRS Pipeline & Observability** ([CQRS Requests, Notifications & Streams](../core/cqrs.md)):
  - Configurable `PerformanceBehavior<TRequest, TResponse>` via `PerformanceBehaviorOptions` (`Enabled`, threshold, `OnSlowRequest` with `PerformanceBehaviorSlowRequestContext`) and `AddCqrsPerformanceBehavior(...)`.
  - Zero-extra-dependency observability: `ICqrsObserver`, `CqrsExecutionContext`, `CqrsDiagnostics` (BCL `ActivitySource` + `Meter`), and zero-allocation fast-path `ObservabilityBehavior<TRequest, TResponse>` (`AddCqrsObservability()` / `AddCqrsObserver(...)`).
  - `SequentialContinueOnExceptionNotificationPublisher` (`UseSequentialContinueOnExceptionNotificationPublisher()`): runs all notification handlers sequentially and aggregates all failures into `AggregateException` instead of aborting remaining handlers.
- **Arch ECS Production Scheduling** ([Run Arch ECS Systems](../ecs/arch.md)):
  - Multi-phase scheduling: `EcsUpdatePhase` (`Input` → `PreSimulation` → `Simulation` → `PostSimulation` → `Presentation`), `IEcsPhaseSystem`, and `PhasedArchSystemAdapter<T>`, ordered by `(Phase, Priority, RegistrationOrder)`.
  - Deferred structural changes: `ArchCommandBuffer` and `DeferredEntity` for safe entity/component mutations during query iteration with automatic phase-boundary playback (`FlushCommandBuffer()`).
  - Pause gating: `ArchRuntime` adds `IsPaused`, `Pause()`, `Resume()`, `SetPaused(bool)`, phase-level `SetPhaseRunWhilePaused(phase, bool)`, and per-system `RunWhilePaused`.
  - Multi-world management & cancellable lifetime: `IArchWorldRegistry` / `ArchWorldRegistry` (`AddArchWorldRegistry`) and cancellable `ContextRuntimeLifetime`.

### Godot 4.8 & Steam Platform Upgrades {#godot-steam}

- **Godot 4.8 Integration**:
  - **Threaded Resource & Additive Scene Loading** ([Load Godot Resources](../godot/resource.md)): `GodotThreadedResourceLoader` (`LoadAsync<TResource>`, `LoadSceneAdditiveAsync`, `LoadAdditiveAsync<TScene, TNode>`, `GodotThreadedLoadProgress`, and testable `IGodotThreadedResourceLoaderBackend`).
  - **UI Input Bridge, Focus Recovery & Device Glyphs** ([Mount Godot UI](../godot/ui.md) · [Adapt Godot InputMap](../godot/input.md)): Expanded `GodotUiInputBridge` with unit-testable `GodotUiInputBridgeController`, `GodotControllerFamily` (`KeyboardMouse`/`Xbox`/`PlayStation`/`Nintendo`/`SteamDeck`/`GenericGamepad`), `GodotControllerFamilyDetector`, `GodotInputGlyphResolver`, `GodotStickDeadzoneShaper`, and decoupled input-buffer/coyote hooks.
  - **Safe-Area Container** ([Mount Godot UI](../godot/ui.md)): `GodotSafeAreaContainer` (`MarginContainer` applying `DisplayServer.GetDisplaySafeArea()` insets) with pure `GodotSafeAreaCalculator` / `SafeAreaInsets`.
  - **Live Control Localization Binding** ([Apply Godot Settings & Localization](../godot/setting.md)): `GodotLocalizedControlBinder` (`BindLabel`/`BindButton`/`BindRichTextLabel`/`BindControl`/`BindMessage`/`BindCustom`/`RefreshAll`) automatically refreshes bound controls on locale changes.
  - **UI Focus Audio** ([Godot Audio Service & Procedural SFX](../godot/audio.md)): `GodotUiAudioBinder` and `GodotUiAudioOptions` add `FocusEntered` audio wiring (`FocusCueId`, `FocusMinIntervalMsec`, `EnableFocusAudio`).
- **Steam Platform Integration** ([Networking & Transports](../networking/index.md)):
  - **Steam Cloud Storage**: `ISteamRemoteStorage` (`SteamworksRemoteStorage`, `InMemorySteamRemoteStorage`, `NullSteamRemoteStorage`), `SteamCloudQuota`, `SteamCloudFileInfo`, and `SteamCloudStorage : IStorage`.
  - **Private Lobbies & Live Member/Chat Events**: `SteamLobbyVisibility.Private` plus `LobbyMemberStateChanged`, `LobbyChatMessageReceived`, and `SendLobbyChatMessageAsync` across `SteamworksPlatform`, `LoopbackSteamPlatform`, and `NullSteamPlatform`.
  - **Read-Side Stats & Achievements**: `TryGetStat(string, out int/float)`, `GetAchievement`, `ClearAchievement`, and `IndicateAchievementProgress` on `ISteamPlatform` (with `SteamAchievementProgress` for loopback testing).
  - **SDR (Steam Datagram Relay) Readiness**: `EnsureRelayNetworkAccess()`, `GetRelayNetworkStatus()`, `SteamRelayNetworkStatus`, `SteamRelayNetworkAvailability`, and `SteamRelayNetworkHelper.WaitForRelayNetworkReadyAsync`.
  - **Non-Destructive `steam_display` Rich Presence**: `SteamRichPresenceHelper`, `SetRichPresenceKey`, `SetRichPresenceDisplay`, and `ClearRichPresenceKeys`; leaving a lobby now clears only `"connect"` without wiping unrelated Rich Presence keys.
