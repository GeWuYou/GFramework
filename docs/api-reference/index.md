---
title: "API reference"
description: "Complete package-to-namespace-to-entry-point reference map across all shipped GFramework NuGet packages."
packages:
  - "GeWuYou.GFramework"
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Cqrs"
  - "GeWuYou.GFramework.Game"
  - "GeWuYou.GFramework.Godot"
  - "GeWuYou.GFramework.Ecs.Arch"
  - "GeWuYou.GFramework.Networking"
  - "GeWuYou.GFramework.Godot.Networking"
  - "GeWuYou.GFramework.Networking.Steam"
  - "GeWuYou.GFramework.Gameplay.Common"
  - "GeWuYou.GFramework.Gameplay.Grid"
  - "GeWuYou.GFramework.Gameplay.Stats"
  - "GeWuYou.GFramework.Gameplay.Timing"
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
difficulty: "reference"
---

# API reference {#overview}

Use this reference map to locate the NuGet package, primary namespaces, public entry points, target frameworks, and documentation guide for every shipped GFramework module.

## Core, CQRS & Game runtime packages {#runtime-packages}

| NuGet PackageId | Target frameworks | Primary namespaces | Public entry points | Guide |
| --- | --- | --- | --- | --- |
| `GeWuYou.GFramework` | `net8.0;net9.0;net10.0` | Meta-package | Aggregates `Core`, `Cqrs`, `Cqrs.Abstractions`, and `Game` | [Installation](../getting-started/installation.md) |
| `GeWuYou.GFramework.Core` | `net8.0;net9.0;net10.0` | `GFramework.Core.Architectures`, `.Events`, `.Coroutine`, `.State`, `.StateManagement`, `.Resource`, `.Pool`, `.Pause`, `.Localization`, `.Functional`, `.Logging`, `.Time` | `Architecture`, `EventBus`, `CoroutineScheduler`, `AsyncStateMachine`, `Store<TState>`, `ResourceManager`, `ObjectPoolSystem<TKey, TValue>`, `PauseStackManager`, `Result<T>`, `Option<T>` | [Core framework](../core/index.md) |
| `GeWuYou.GFramework.Cqrs` | `net8.0;net9.0;net10.0` | `GFramework.Cqrs` | `AddCqrsRuntime()`, `AddCqrsHandlers(...)`, `AddCqrsHandlersFromAssembly(...)`, `ICqrsRuntime`, `ICqrsHandlerRegistry` | [CQRS](../core/cqrs.md) |
| `GeWuYou.GFramework.Game` | `net8.0;net9.0;net10.0` | `GFramework.Game.Config`, `.Content`, `.Data`, `.Storage`, `.Scene`, `.UI`, `.Input`, `.Setting`, `.Modding` | `ConfigRegistry`, `YamlConfigLoader`, `SaveRepository<T>`, `SceneRouter`, `UiService`, `SettingsSystem`, `ContentPackLoader` | [Game systems](../game/index.md) |
| `GeWuYou.GFramework.Game.Harmony` | `net8.0;net9.0;net10.0` | `GFramework.Game.Harmony` | `HarmonyModExtension`, `IModPatchService`, `ModPatchDiagnostic`, `ModPatchMethod` | [Code mods & Harmony](../game/code-mods.md) |
| `GeWuYou.GFramework.Ecs.Arch` | `net8.0;net9.0;net10.0` | `GFramework.Ecs.Arch` | `ArchRuntime`, `IArchRuntime`, `IArchSystemAdapter<T>`, `ArchOptions` | [Arch ECS](../ecs/arch.md) |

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
| `GeWuYou.GFramework.Godot` | `net10.0` | `GFramework.Godot.Host`, `.Architectures`, `.Scene`, `.UI`, `.Input`, `.Audio`, `.Storage`, `.Setting`, `.Localization`, `.Coroutine`, `.Pool`, `.Logging`, `.Text`, `.Testing` | `GodotGameHost`, `AbstractArchitecture`, `GodotUiRoot`, `GodotSceneFactory`, `GodotSplashOverlay`, `GodotFileStorage`, `GodotInputBindingStore`, `GodotSettingsRuntime`, `GodotLocalizationService`, `GodotPauseHandler`, `AbstractNodePoolSystem<TKey, TNode>`, `SignalBuilder`, `GodotUiReadabilityProbe` | [Godot 4.8 integration](../godot/index.md) |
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
| `GeWuYou.GFramework.Godot.SourceGenerators` | `project.godot`, `[AutoLoad]`, `[GetNode]`, `[BindNodeSignal]`, `[AutoScene]`, `[AutoRegisterExportedCollections]`, `[RegisterExportedCollection]` | `AutoLoads`, `InputActions`, `__InjectGetNodes_Generated()`, `__BindNodeSignals_Generated()`, `GetScene()`, `__RegisterExportedCollections_Generated()` | [Godot generators](../source-generators/index.md) |
| `GeWuYou.GFramework.Analyzers` | `.editorconfig` (`GF_Size_001..003`, `GF_Arch_001..002`, `GF_Life_001..003`, `GF_Config_001`) | Compile-time architecture, file-size, resource lease, subscription, and `SynchronizationContext` enforcement | [Roslyn analyzers](../analyzers/index.md) |

## Quick task lookup {#task-lookup}

- Need exact parameter signatures and XML docs? Inspect symbols directly via IDE IntelliSense (all shipped runtime and abstractions packages include XML documentation files).
- Need runnable end-to-end composition? Browse [Tutorials & examples](../tutorials/index.md).
- Need AI-ready plain Markdown or modular `llms-*.txt` bundles? See [AI & LLM Docs Guide](../ai-docs.md).
