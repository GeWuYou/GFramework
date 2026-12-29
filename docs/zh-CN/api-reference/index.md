---
title: "API 参考"
description: "覆盖 GFramework 全部已发布 NuGet 包的包名、命名空间、公开入口与文档指南总览地图。"
packages:
  - "GeWuYou.GFramework"
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Cqrs"
  - "GeWuYou.GFramework.Game"
  - "GeWuYou.GFramework.Game.Modding"
  - "GeWuYou.GFramework.Game.Yaml"
  - "GeWuYou.GFramework.Godot.All"
  - "GeWuYou.GFramework.Godot"
  - "GeWuYou.GFramework.Godot.Acceptance"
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
  - "VersionedDocumentStore<T>"
  - "UiService"
  - "GodotGameHost"
  - "IArchRuntime"
  - "HostSeatAuthority"
  - "TestArchitectureHarness"
difficulty: "reference"
doc_type: "reference"
---

# API 参考 {#overview}

通过以下包地图快速定位每个 GFramework 已发布模块的 NuGet 包名、目标框架、核心命名空间、主要公开入口与对应指南。

## Core、CQRS 与 Game 运行时包 {#runtime-packages}

| NuGet PackageId | 目标框架 | 核心命名空间 | 主要公开入口 | 指南 |
| --- | --- | --- | --- | --- |
| `GeWuYou.GFramework` | `net10.0` | 聚合元包 | 聚合 `Core`、`Cqrs`、`Cqrs.Abstractions` 与 `Game`（保持默认 AOT 洁净；YAML 配置按需安装 `Game.Yaml`） | [安装与选包](../getting-started/installation.md) |
| `GeWuYou.GFramework.Core` | `net10.0` | `GFramework.Core.Architectures`、`.Events`、`.Coroutine`、`.State`、`.StateManagement`、`.Resource`、`.Pool`、`.Pause`、`.Localization`、`.Functional`、`.Logging`、`.Time`、`.Diagnostics` | `Architecture`、`EventBus`、`CoroutineScheduler`、`AsyncStateMachine`、`Store<TState>`、`ResourceManager`、`ObjectPoolSystem<TKey, TValue>`、`PauseStackManager`、`Result<T>`、`Option<T>`、`RuntimePerformanceMonitor`、`DiagnosticSessionJournal`、`ZipDiagnosticBundleWriter` | [Core 基础框架](../core/index.md) |
| `GeWuYou.GFramework.Cqrs` | `net10.0` | `GFramework.Cqrs` | `AddCqrsRuntime()`、`AddCqrsHandlers(...)`、`AddCqrsRequestHandler<...>()`、`ICqrsRuntime`、`ICqrsHandlerRegistry` | [CQRS](../core/cqrs.md) |
| `GeWuYou.GFramework.Game` | `net10.0` | `GFramework.Game.Config`、`.Content`、`.Data`、`.Storage`、`.Scene`、`.UI`、`.Input`、`.Setting` | `ConfigRegistry`、`VersionedDocumentStore<T>`、`GuardedSaveWorkflow`、`SaveCatalogStore<TEntry, TPayload>`、`SceneRouter`、`UiService`、`SettingsSystem`、`ContentPackDiscovery`、`ContentPackResolver` | [Game 业务系统](../game/index.md) |
| `GeWuYou.GFramework.Game.Modding` | `net10.0` | `GFramework.Game.Modding` | `GameModHost`、`GameModHostOptions`、`CodeModAdmission`、`GameModException` | [代码模组与 Harmony](../game/code-mods.md) |
| `GeWuYou.GFramework.Game.Yaml` | `net10.0` | `GFramework.Game.Yaml.Config`、`.Content` | `YamlConfigLoader`、`GameConfigBootstrap`、`GameConfigModule`、`ContentCatalogLoader` | [类型化游戏配置](../game/config-system.md) |
| `GeWuYou.GFramework.Game.Harmony` | `net10.0` | `GFramework.Game.Harmony` | `HarmonyModExtension`、`IModPatchService`、`ModPatchDiagnostic`、`ModPatchMethod` | [代码模组与 Harmony](../game/code-mods.md) |
| `GeWuYou.GFramework.Ecs.Arch` | `net10.0` | `GFramework.Ecs.Arch` | `ArchRuntime`、`IArchRuntime`、`IArchSystemAdapter<T>`、`ArchOptions` | [Arch ECS](../ecs/arch.md) |
| `GeWuYou.GFramework.Testing` | `net10.0` | `GFramework.Testing.Architectures`、`.Events`、`.Fuzzing`、`.Settings`、`.Simulation`、`.Storage`、`.Time` | `TestArchitectureHarness`、`ManualTimeSource`、`InMemoryStorage`、`EventRecorder<TEvent>`、`InMemorySettingsRepository`、`MonkeyFuzzRunner<TState, TAction>`、`SimulationMatrixRunner<TScenario, TResult>` | [单元测试教程](../tutorials/unit-testing.md) |
| `GeWuYou.GFramework.Godot.Testing` | `net10.0` | `GFramework.Godot.Testing` | `HeadlessSceneHarness`、`DeterministicSceneDriver`、`GodotSceneTreeDriver`、`GodotInputSimulator`、`RecordingInputEventSink`、`GodotNativeInputEventSink` | [单元测试教程](../tutorials/unit-testing.md) |

## 独立玩法规则包（Gameplay.*） {#gameplay-packages}

零引擎依赖的纯 C# 玩法积木：

| NuGet PackageId | 目标框架 | 核心命名空间 | 主要公开入口 | 指南 |
| --- | --- | --- | --- | --- |
| `GeWuYou.GFramework.Gameplay.Common` | `net10.0` | `GFramework.Gameplay.Common` | `DeterministicRandom`、`DeterministicSeed`、`ShuffleBag<T>`、`EventBuffer`、`EmbeddedRules` | [独立玩法规则包](../game/gameplay-packages.md) |
| `GeWuYou.GFramework.Gameplay.Grid` | `net10.0` | `GFramework.Gameplay.Grid` | `GridPoint` | [独立玩法规则包](../game/gameplay-packages.md) |
| `GeWuYou.GFramework.Gameplay.Stats` | `net10.0` | `GFramework.Gameplay.Stats` | `StatEvaluator`、`StatOperation`、`StatOperationKind`、`StatEvaluationTrace`、`StatTraceEntry` | [游戏属性求值（Stats）](../game/gameplay-stats.md) |
| `GeWuYou.GFramework.Gameplay.Timing` | `net10.0` | `GFramework.Gameplay.Timing` | `FixedTimestepClock`、`FixedTimestepOptions`、`FixedTimestepOverflow`、`FixedTimestepState`、`InputBuffer`、`CoyoteTime` | [独立玩法规则包](../game/gameplay-packages.md) |

## Godot 4.8 与联机网络包 {#godot-networking-packages}

| NuGet PackageId | 目标框架 | 核心命名空间 | 主要公开入口 | 指南 |
| --- | --- | --- | --- | --- |
| `GeWuYou.GFramework.Godot.All` | `net10.0` | 聚合元包 | 聚合 `Godot`、`Godot.Acceptance`、`Godot.Vfx`、`Godot.Networking`、`Game.SourceGenerators`、`Godot.SourceGenerators` 与 `Analyzers` | [安装与选包](../getting-started/installation.md) |
| `GeWuYou.GFramework.Godot` | `net10.0` | `GFramework.Godot.Host`、`.Scene`、`.UI`、`.Input`、`.Audio`、`.Storage`、`.Setting`、`.Localization`、`.Coroutine`、`.Pool`、`.Logging`、`.Text`、`.Diagnostics` | `GodotGameHost`、`GodotRuntimeOptions`、`GodotUiRoot`、`GodotSceneFactory`、`GodotSplashOverlay`、`GodotFileStorage`、`GodotInputBindingStore`、`GodotSettings`、`GodotSettingsShell`、`GodotLocalizationService`、`GodotPauseHandler`、`AbstractNodePoolSystem<TKey, TNode>`、`SignalBuilder`、`GodotDiagnosticsCoordinator` | [Godot 4.8 集成](../godot/index.md) |
| `GeWuYou.GFramework.Godot.Acceptance` | `net10.0` | `GFramework.Godot.Acceptance` | `GodotAcceptance`、`AddGodotAcceptance(...)`、`GodotDevScriptRunner`、`GodotDebugConsoleOverlay`、`GodotUiReadabilityProbe`、`UiReadabilityAnalyzer` | [Godot 4.8 集成](../godot/index.md) |
| `GeWuYou.GFramework.Godot.Yaml` | `net10.0` | `GFramework.Godot.Yaml.Config` | `GodotYamlConfigLoader`、`GodotYamlConfigLoaderOptions`、`GodotYamlConfigTableSource` | [类型化游戏配置](../game/config-system.md#godot) |
| `GeWuYou.GFramework.Godot.Vfx` | `net10.0` | `GFramework.Godot.Vfx.Sprites`、`.Rendering`、`.Choreography`、`.Text`、`.Pooling`、`.Shaders`、`.Portraits`、`.Preview` | `SpriteSheetManifestParser`、`SpriteFramesBuilder`、`PixelRegionAnimator`、`GodotMultiMesh2DBuffer`、`ActChoreography`、`ActTimelinePlayer`、`HitstopController`、`CameraTraumaController`、`CombatFeelCoordinator`、`VfxBudgetPool`、`GodotVfxService`、`GodotVisualShaders`、`PortraitRigParser`、`LayeredMeshDeformer`、`GodotLayeredPortrait2D`、`VisualWorkbenchSnapshots` | [Godot 视觉特效与着色器](../godot/vfx.md) |
| `GeWuYou.GFramework.Networking` | `net10.0` | `GFramework.Networking.Authority`、`.Codec`、`.Transport` | `HostSeatAuthority`、`HostSeatAuthorityOptions`、`PeerSeatRateLimiter`、`ReconnectGraceWindow`、`PeerReconnectCoordinator`、`DelegatePacketCodec<TEnvelope>`、`JsonPacketCodec<TEnvelope>`、`InMemoryPeerTransport<TEnvelope>` | [联机网络](../networking/index.md) |
| `GeWuYou.GFramework.Godot.Networking` | `net10.0` | `GFramework.Godot.Networking.Enet`、`.Lan` | `GodotEnetPeerTransport<TEnvelope>`、`GodotEnetTransportOptions`、`GodotLanDiscovery<TBeacon>`、`LanAddressResolver` | [联机网络](../networking/index.md) |
| `GeWuYou.GFramework.Networking.Steam` | `net10.0` | `GFramework.Networking.Steam.Lobby`、`.Transport`、`.Loopback`、`.Native` | `ISteamPlatform`、`SteamworksPlatform`、`NullSteamPlatform`、`LoopbackSteamPlatform`、`SteamPeerTransport<TEnvelope>`、`SteamworksSocketsBackend`、`SteamworksNativeResolver` | [联机网络](../networking/index.md) |

## 抽象契约包（`net10.0`） {#abstractions-packages}

| NuGet PackageId | 核心命名空间 | 主要公开入口 | 指南 |
| --- | --- | --- | --- |
| `GeWuYou.GFramework.Core.Abstractions` | `GFramework.Core.Abstractions.*` | `IArchitecture`、`IArchitectureModule`、`IInitializable`、`IAsyncInitializable`、`IEventBus`、`IResourceManager`、`IResourceHandle<T>`、`IStore<TState>`、`IPauseStackManager`、`ITimeProvider` | [Core 接口契约](../abstractions/core-abstractions.md) |
| `GeWuYou.GFramework.Cqrs.Abstractions` | `GFramework.Cqrs.Abstractions.Cqrs` | `IRequest<TResponse>`、`IRequestHandler<TRequest, TResponse>`、`INotification`、`INotificationHandler<TNotification>`、`IStreamRequest<TResponse>`、`IStreamRequestHandler<TRequest, TResponse>`、`IPipelineBehavior<TRequest, TResponse>`、`ICqrsRuntime` | [CQRS](../core/cqrs.md) |
| `GeWuYou.GFramework.Game.Abstractions` | `GFramework.Game.Abstractions.*` | `IConfigRegistry`、`ISettingsDataRepository`、`IFileStorage`、`IGameMod`、`ISceneRouter`、`IUiService`、`ISettingsSystem`、`IGameDispatcher`、`IInputBindingStore` | [Game 接口契约](../abstractions/game-abstractions.md) |
| `GeWuYou.GFramework.Ecs.Arch.Abstractions` | `GFramework.Ecs.Arch.Abstractions` | `IArchRuntime`、`IArchSystemAdapter<T>`、`ArchOptions`、`ArchUpdatePhase`、`ArchStatisticsSnapshot` | [Arch ECS 接口契约](../abstractions/ecs-arch-abstractions.md) |
| `GeWuYou.GFramework.Networking.Abstractions` | `GFramework.Networking.Abstractions.Transport`、`.Authority` | `IPeerTransport<TEnvelope>`、`IPacketCodec<TEnvelope>`、`IHostSeatAuthority`、`NetworkingConstants`、`PeerDisconnectReason` | [网络接口契约](../abstractions/networking-abstractions.md) |

## 源码生成器与静态分析器（`netstandard2.0` 编译期） {#build-time-packages}

| NuGet PackageId | 特性 / 诊断 | 生成入口 / 规则 | 指南 |
| --- | --- | --- | --- |
| `GeWuYou.GFramework.Core.SourceGenerators` | `[GenerateEnumExtensions]`、`[Priority]`（通过 `RegisterPostInitializationOutput` 生成 `internal` 特性；`GF_Priority_001..006`） | `<Enum>Extensions`（`IsXxx`、`IsIn` 与零分配快速方法）、`IPrioritized.Priority` | [源码生成器概览](../source-generators/index.md) |
| `GeWuYou.GFramework.Game.SourceGenerators` | `schemas/**/*.schema.json`（`GF_ConfigSchema_001..017`）、`[GenerateSettingsData]`（`GF_SettingsData_001..006`） | `<Entity>Config`、`<Entity>Table`、`GeneratedConfigCatalog`、`RegisterAllGeneratedConfigTables()`、`LoadFrom` / `Clone` / `Reset` | [Schema 配置生成器](../source-generators/schema-config-generator.md) |
| `GeWuYou.GFramework.Cqrs.SourceGenerators` | 自动扫描具体处理器（`GF_Cqrs_001..002`） | `GFramework.Generated.Cqrs.CqrsRegistration.CreateRegistry()`、强类型调用描述符 | [CQRS 处理器注册表生成器](../source-generators/cqrs-handler-registry-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | `project.godot`、`AudioBusLayout`、`.po` 本地化目录、`[SceneTree]`、`[AutoLoad]`、`[GetNode]`、`[BindNodeSignal]`、`[AutoScene]`、`[AutoRegisterExportedCollections]`、`[RegisterExportedCollection]`（特性全部通过 `RegisterPostInitializationOutput` 生成为 `internal`） | `AutoLoads`、`InputActions`、`LayerNames`、`AudioBuses`、`LocalizationKeys`、`TypedLocalizationAccessor`、`Nodes` 访问器、`__InjectGetNodes_Generated()`、`__BindNodeSignals_Generated()`、`GetScene()`、`__RegisterExportedCollections_Generated()` | [源码生成器概览](../source-generators/index.md) |
| `GeWuYou.GFramework.Analyzers` | `.editorconfig` 与 `GFramework.Partials.txt`（`GF_Size_001..004`、`GF_Arch_001..002`、`GF_Life_001..003`、`GF_Godot_001..004`、`GF_Reflect_001`、`GF_Det_001`、`GF_Config_001`） | 编译期文件与分部规模、架构分层边界、资源租约/事件订阅/`SynchronizationContext`、Godot UI/输入/热路径分配、反射与确定性静态检查 | [静态分析器](../analyzers/index.md) |

## 快速检索提示 {#task-lookup}

- 需要查看精确的参数签名与 XML 文档注释？所有已发布运行时包与抽象包均随附 XML 文档文件，可直接在 IDE IntelliSense 中查看。
- 需要端到端可运行示例？浏览[教程与示例总览](../tutorials/index.md)。
- 需要面向 AI 编程助手的纯 Markdown 镜像或分域 `llms-*.txt` 汇总包？请见[AI 辅助开发与爬取接入](../ai-docs.md)。
