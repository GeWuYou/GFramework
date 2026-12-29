---
title: "API reference"
description: "Complete package-to-namespace-to-entry-point reference map across all shipped GFramework NuGet packages."
packages:
  - "GeWuYou.GFramework"
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Cqrs"
  - "GeWuYou.GFramework.Game"
  - "GeWuYou.GFramework.Game.Yaml"
  - "GeWuYou.GFramework.Godot.All"
  - "GeWuYou.GFramework.Godot"
  - "GeWuYou.GFramework.Godot.Yaml"
  - "GeWuYou.GFramework.Godot.Vfx"
  - "GeWuYou.GFramework.Ecs.Arch"
  - "GeWuYou.GFramework.Networking"
  - "GeWuYou.GFramework.Godot.Networking"
  - "GeWuYou.GFramework.Networking.Steam"
  - "GeWuYou.GFramework.Gameplay.Common"
  - "GeWuYou.GFramework.Gameplay.Grid"
  - "GeWuYou.GFramework.Gameplay.Stats"
  - "GeWuYou.GFramework.Gameplay.Timing"
  - "GeWuYou.GFramework.Testing"
  - "GeWuYou.GFramework.Godot.Testing"
  - "GeWuYou.GFramework.Analyzers"
host: "any-dotnet-or-godot"
key_apis:
  - "Architecture"
  - "ICqrsRuntime"
  - "IEventBus"
  - "YamlConfigLoader"
  - "SaveRepository<T>"
  - "UiService"
  - "GodotGameHost"
  - "IArchRuntime"
  - "HostSeatAuthority"
  - "TestArchitectureHarness"
difficulty: "reference"
doc_type: "reference"
---

# API reference {#overview}

Use this reference map to locate the NuGet package, primary namespaces, public entry points, target frameworks, and documentation guide for every shipped GFramework module.

## Core, CQRS & Game runtime packages {#runtime-packages}

| NuGet PackageId | Target frameworks | Primary namespaces | Public entry points | Guide |
| --- | --- | --- | --- | --- |
| `GeWuYou.GFramework` | `net8.0;net9.0;net10.0` | Meta-package | Aggregates `Core`, `Cqrs`, `Cqrs.Abstractions`, `Game`, and `Game.Yaml` | [Installation](../getting-started/installation.md) |
| `GeWuYou.GFramework.Core` | `net8.0;net9.0;net10.0` | `GFramework.Core.Architectures`, `.Events`, `.Coroutine`, `.State`, `.StateManagement`, `.Resource`, `.Pool`, `.Pause`, `.Localization`, `.Functional`, `.Logging`, `.Time`, `.Diagnostics` | `Architecture`, `EventBus`, `CoroutineScheduler`, `AsyncStateMachine`, `Store<TState>`, `ResourceManager`, `ObjectPoolSystem<TKey, TValue>`, `PauseStackManager`, `Result<T>`, `Option<T>`, `RuntimePerformanceMonitor`, `DiagnosticSessionJournal`, `ZipDiagnosticBundleWriter` | [Core framework](../core/index.md) |
| `GeWuYou.GFramework.Cqrs` | `net8.0;net9.0;net10.0` | `GFramework.Cqrs` | `AddCqrsRuntime()`, `AddCqrsHandlers(...)`, `AddCqrsHandlersFromAssembly(...)`, `ICqrsRuntime`, `ICqrsHandlerRegistry` | [CQRS](../core/cqrs.md) |
| `GeWuYou.GFramework.Game` | `net8.0;net9.0;net10.0` | `GFramework.Game.Config`, `.Content`, `.Data`, `.Storage`, `.Scene`, `.UI`, `.Input`, `.Setting`, `.Modding` | `ConfigRegistry`, `SaveRepository<T>`, `VersionedDocumentStore<T>`, `SceneRouter`, `UiService`, `SettingsSystem`, `ContentPackDiscovery`, `ContentPackResolver` | [Game systems](../game/index.md) |
| `GeWuYou.GFramework.Game.Yaml` | `net8.0;net9.0;net10.0` | `GFramework.Game.Config`, `.Content` | `YamlConfigLoader`, `GameConfigBootstrap`, `GameConfigModule`, `ContentCatalogLoader` | [Typed game configuration](../game/config-system.md) |
| `GeWuYou.GFramework.Game.Harmony` | `net8.0;net9.0;net10.0` | `GFramework.Game.Harmony` | `HarmonyModExtension`, `IModPatchService`, `ModPatchDiagnostic`, `ModPatchMethod` | [Code mods & Harmony](../game/code-mods.md) |
| `GeWuYou.GFramework.Ecs.Arch` | `net8.0;net9.0;net10.0` | `GFramework.Ecs.Arch` | `ArchRuntime`, `IArchRuntime`, `IArchSystemAdapter<T>`, `ArchOptions` | [Arch ECS](../ecs/arch.md) |
| `GeWuYou.GFramework.Testing` | `net8.0;net9.0;net10.0` | `GFramework.Testing.Architectures`, `.Events`, `.Fuzzing`, `.Settings`, `.Simulation`, `.Storage`, `.Time` | `TestArchitectureHarness`, `ManualTimeSource`, `InMemoryStorage`, `EventRecorder<TEvent>`, `InMemorySettingsRepository`, `MonkeyFuzzRunner<TState, TAction>`, `SimulationMatrixRunner<TScenario, TResult>` | [Unit testing tutorial](../tutorials/unit-testing.md) |
| `GeWuYou.GFramework.Godot.Testing` | `net10.0` | `GFramework.Godot.Testing` | `HeadlessSceneHarness`, `DeterministicSceneDriver`, `GodotSceneTreeDriver`, `GodotInputSimulator`, `RecordingInputEventSink`, `GodotNativeInputEventSink` | [Unit testing tutorial](../tutorials/unit-testing.md) |

## Standalone Gameplay packages {#gameplay-packages}

Pure-C# gameplay building blocks with zero engine dependencies:

| NuGet PackageId | Target frameworks | Primary namespaces | Public entry points | Guide |
| --- | --- | --- | --- | --- |
| `GeWuYou.GFramework.Gameplay.Common` | `net8.0;net9.0;net10.0` | `GFramework.Gameplay.Common` | `DeterministicRandom`, `DeterministicSeed`, `ShuffleBag<T>`, `EventBuffer`, `EmbeddedRules` | [Standalone gameplay packages](../game/gameplay-packages.md) |
| `GeWuYou.GFramework.Gameplay.Grid` | `net8.0;net9.0;net10.0` | `GFramework.Gameplay.Grid` | `GridPoint` | [Standalone gameplay packages](../game/gameplay-packages.md) |
| `GeWuYou.GFramework.Gameplay.Stats` | `net8.0;net9.0;net10.0` | `GFramework.Gameplay.Stats` | `StatEvaluator`, `StatOperation`, `StatOperationKind`, `StatEvaluationTrace`, `StatTraceEntry` | [Gameplay stat evaluation](../game/gameplay-stats.md) |
| `GeWuYou.GFramework.Gameplay.Timing` | `net8.0;net9.0;net10.0` | `GFramework.Core.Time` | `FixedTimestepClock`, `FixedTimestepOptions`, `FixedTimestepOverflow`, `FixedTimestepState` | [Standalone gameplay packages](../game/gameplay-packages.md) |

## Godot 4.8 & Networking packages {#godot-networking-packages}

| NuGet PackageId | Target frameworks | Primary namespaces | Public entry points | Guide |
| --- | --- | --- | --- | --- |
| `GeWuYou.GFramework.Godot.All` | `net10.0` | Meta-package | Aggregates `Godot`, `Godot.Vfx`, `Godot.Yaml`, `Godot.Networking`, `Godot.SourceGenerators`, and `Analyzers` | [Installation](../getting-started/installation.md) |
| `GeWuYou.GFramework.Godot` | `net10.0` | `GFramework.Godot.Host`, `.Architectures`, `.Scene`, `.UI`, `.Input`, `.Audio`, `.Storage`, `.Setting`, `.Localization`, `.Coroutine`, `.Pool`, `.Logging`, `.Text`, `.Testing`, `.Diagnostics` | `GodotGameHost`, `AbstractArchitecture`, `GodotUiRoot`, `GodotSceneFactory`, `GodotSplashOverlay`, `GodotFileStorage`, `GodotInputBindingStore`, `GodotSettingsRuntime`, `GodotLocalizationService`, `GodotPauseHandler`, `AbstractNodePoolSystem<TKey, TNode>`, `SignalBuilder`, `GodotUiReadabilityProbe`, `GodotDiagnosticsCoordinator` | [Godot 4.8 integration](../godot/index.md) |
| `GeWuYou.GFramework.Godot.Yaml` | `net10.0` | `GFramework.Godot.Config` | `GodotYamlConfigLoader`, `GodotYamlConfigLoaderOptions`, `GodotYamlConfigTableSource` | [Typed game configuration](../game/config-system.md#godot) |
| `GeWuYou.GFramework.Godot.Vfx` | `net10.0` | `GFramework.Godot.Vfx.Sprites`, `.Rendering`, `.Choreography`, `.Text`, `.Pooling`, `.Shaders`, `.Portraits`, `.Preview` | `SpriteSheetManifestParser`, `SpriteFramesBuilder`, `PixelRegionAnimator`, `GodotMultiMesh2DBuffer`, `ActChoreography`, `ActTimelinePlayer`, `HitstopController`, `CameraTraumaController`, `CombatFeelCoordinator`, `VfxBudgetPool`, `GodotVfxService`, `GodotVisualShaders`, `PortraitRigParser`, `LayeredMeshDeformer`, `GodotLayeredPortrait2D`, `VisualWorkbenchSnapshots` | [Godot VFX & shaders](../godot/vfx.md) |
| `GeWuYou.GFramework.Networking` | `net8.0;net9.0;net10.0` | `GFramework.Networking.Authority`, `.Codec`, `.Transport` | `HostSeatAuthority`, `HostSeatAuthorityOptions`, `PeerSeatRateLimiter`, `ReconnectGraceWindow`, `PeerReconnectCoordinator`, `DelegatePacketCodec<TEnvelope>`, `JsonPacketCodec<TEnvelope>`, `InMemoryPeerTransport<TEnvelope>` | [Networking](../networking/index.md) |
| `GeWuYou.GFramework.Godot.Networking` | `net10.0` | `GFramework.Godot.Networking.Enet`, `.Lan` | `GodotEnetPeerTransport<TEnvelope>`, `GodotEnetTransportOptions`, `GodotLanDiscovery<TBeacon>`, `LanAddressResolver` | [Networking](../networking/index.md) |
| `GeWuYou.GFramework.Networking.Steam` | `net8.0;net9.0;net10.0` | `GFramework.Networking.Steam.Lobby`, `.Transport`, `.Loopback`, `.Native` | `ISteamPlatform`, `SteamworksPlatform`, `NullSteamPlatform`, `LoopbackSteamPlatform`, `SteamPeerTransport<TEnvelope>`, `SteamworksSocketsBackend`, `SteamworksNativeResolver` | [Networking](../networking/index.md) |

## Abstractions packages (`netstandard2.1`) {#abstractions-packages}

| NuGet PackageId | Primary namespaces | Public entry points | Guide |
| --- | --- | --- | --- |
| `GeWuYou.GFramework.Core.Abstractions` | `GFramework.Core.Abstractions.*` | `IArchitecture`, `IArchitectureModule`, `IInitializable`, `IAsyncInitializable`, `IEventBus`, `IResourceManager`, `IResourceHandle<T>`, `IStore<TState>`, `IPauseStackManager`, `ITimeProvider` | [Core contracts](../abstractions/core-abstractions.md) |
| `GeWuYou.GFramework.Cqrs.Abstractions` | `GFramework.Cqrs.Abstractions.Cqrs` | `IRequest<TResponse>`, `IRequestHandler<TRequest, TResponse>`, `INotification`, `INotificationHandler<TNotification>`, `IStreamRequest<TResponse>`, `IStreamRequestHandler<TRequest, TResponse>`, `IPipelineBehavior<TRequest, TResponse>`, `ICqrsRuntime` | [CQRS](../core/cqrs.md) |
| `GeWuYou.GFramework.Game.Abstractions` | `GFramework.Game.Abstractions.*` | `IConfigRegistry`, `IDataRepository`, `IFileStorage`, `IGameMod`, `ISceneRouter`, `IUiService`, `ISettingsSystem`, `IGameDispatcher`, `IInputBindingStore` | [Game contracts](../abstractions/game-abstractions.md) |
| `GeWuYou.GFramework.Ecs.Arch.Abstractions` | `GFramework.Ecs.Arch.Abstractions` | `IArchRuntime`, `IArchSystemAdapter<T>`, `ArchOptions`, `ArchUpdatePhase`, `ArchStatisticsSnapshot` | [Arch ECS contracts](../abstractions/ecs-arch-abstractions.md) |
| `GeWuYou.GFramework.Networking.Abstractions` | `GFramework.Networking.Abstractions.Transport`, `.Authority` | `IPeerTransport<TEnvelope>`, `IPacketCodec<TEnvelope>`, `IHostSeatAuthority`, `NetworkingConstants`, `PeerDisconnectReason` | [Networking contracts](../abstractions/networking-abstractions.md) |

## Source Generators & Analyzers (`netstandard2.0` build-time) {#build-time-packages}

| NuGet PackageId | Attributes / diagnostics | Generated entry points / rules | Guide |
| --- | --- | --- | --- |
| `GeWuYou.GFramework.Core.SourceGenerators` | `[GenerateEnumExtensions]`, `[Priority]` | `<Enum>Extensions` (`IsXxx`, `IsIn`), `IPrioritized.Priority` | [Core generators](../source-generators/index.md) |
| `GeWuYou.GFramework.Game.SourceGenerators` | `schemas/**/*.schema.json` (`GF_ConfigSchema_001..017`) | `<Entity>Config`, `<Entity>Table`, `GeneratedConfigCatalog`, `RegisterAllGeneratedConfigTables()` | [Schema config generator](../source-generators/schema-config-generator.md) |
| `GeWuYou.GFramework.Cqrs.SourceGenerators` | Automatic concrete handler discovery (`GF_Cqrs_001..002`) | `GFramework.Generated.Cqrs.CqrsRegistration.CreateRegistry()`, typed invoker descriptors | [CQRS registry generator](../source-generators/cqrs-handler-registry-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | `project.godot`, `AudioBusLayout`, `.po` catalogs (`PoLocalizationGenerator`), `[SceneTree]`, `[AutoLoad]`, `[GetNode]`, `[BindNodeSignal]`, `[AutoScene]`, `[AutoRegisterExportedCollections]`, `[RegisterExportedCollection]` | `AutoLoads`, `InputActions`, `LayerNames`, `AudioBuses`, `LocalizationKeys`, `TypedLocalizationAccessor`, `Nodes` accessor, `__InjectGetNodes_Generated()`, `__BindNodeSignals_Generated()`, `GetScene()`, `__RegisterExportedCollections_Generated()` | [Godot generators](../source-generators/index.md) |
| `GeWuYou.GFramework.Analyzers` | `.editorconfig` & `GFramework.Partials.txt` (`GF_Size_001..004`, `GF_Arch_001..002`, `GF_Life_001..003`, `GF_Godot_001..004`, `GF_Reflect_001`, `GF_Det_001`, `GF_Config_001`) | Compile-time file/partial size, architecture layering, resource lease/subscription/`SynchronizationContext`, Godot UI/input/allocation, reflection, and determinism enforcement | [Roslyn analyzers](../analyzers/index.md) |

## Quick task lookup {#task-lookup}

- Need exact parameter signatures and XML docs? Inspect symbols directly via IDE IntelliSense (all shipped runtime and abstractions packages include XML documentation files).
- Need runnable end-to-end composition? Browse [Tutorials & examples](../tutorials/index.md).
- Need AI-ready plain Markdown or modular `llms-*.txt` bundles? See [AI & LLM Docs Guide](../ai-docs.md).
