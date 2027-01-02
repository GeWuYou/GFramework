<div align="center">

<!--
  这里刻意使用绝对 URL：README.md 会作为 NuGet 包自述文件打包，
  nuget.org 不解析仓库相对路径；本文件保持同样的写法以便结构一致。
-->
<a href="https://gewuyou.github.io/GFramework/zh-CN/">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/GeWuYou/GFramework/main/docs/public/logo-dark.png">
    <img src="https://raw.githubusercontent.com/GeWuYou/GFramework/main/docs/public/logo.png" alt="GFramework" width="420">
  </picture>
</a>

**为 C# 与 Godot 4.8 .NET 游戏打造的模块化开源架构（`v5.6.0`）。**

把场景、物理和渲染留给 Godot，把生命周期、状态流转、玩法规则、类型化 YAML 配置、版本化存档、UI 路由、Arch ECS 与 ENet / Steam 联机交给 GFramework——全部建立在 `.NET 10` NativeAOT 核心、零反射 CQRS 与存储、独立测试替身、8 项 Roslyn 自动修复及随 NuGet 分发的离线 AI 技能之上。

[![NuGet](https://img.shields.io/nuget/v/GeWuYou.GFramework?style=flat-square&label=NuGet&logo=nuget)](https://www.nuget.org/packages/GeWuYou.GFramework)
[![Downloads](https://img.shields.io/nuget/dt/GeWuYou.GFramework.Core?style=flat-square&label=downloads)](https://www.nuget.org/packages/GeWuYou.GFramework.Core)
[![CI](https://img.shields.io/github/actions/workflow/status/GeWuYou/GFramework/ci.yml?branch=main&style=flat-square&label=CI)](https://github.com/GeWuYou/GFramework/actions/workflows/ci.yml)
[![CodeQL](https://img.shields.io/github/actions/workflow/status/GeWuYou/GFramework/codeql.yml?branch=main&style=flat-square&label=CodeQL)](https://github.com/GeWuYou/GFramework/actions/workflows/codeql.yml)
[![Docs](https://img.shields.io/github/actions/workflow/status/GeWuYou/GFramework/publish-docs.yml?branch=main&style=flat-square&label=docs)](https://gewuyou.github.io/GFramework/zh-CN/)
[![License](https://img.shields.io/badge/license-Apache%202.0-blue?style=flat-square)](https://github.com/GeWuYou/GFramework/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10%20%7C%20NativeAOT-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![Godot](https://img.shields.io/badge/Godot-4.8%20.NET-478CBF?style=flat-square&logo=godotengine&logoColor=white)](https://godotengine.org/)

[English](https://github.com/GeWuYou/GFramework/blob/main/README.md) · **简体中文**

[入门](https://gewuyou.github.io/GFramework/zh-CN/getting-started/) ·
[教程](https://gewuyou.github.io/GFramework/zh-CN/tutorials/) ·
[手册](https://gewuyou.github.io/GFramework/zh-CN/guides/) ·
[参考](https://gewuyou.github.io/GFramework/zh-CN/api-reference/) ·
[v5.0.0 迁移](https://gewuyou.github.io/GFramework/zh-CN/guides/migration-v5.html)

</div>

---

## v5.6.0 核心升级

- **编译期分析器、单向元数据生成器与核心基座**：`GFramework.Analyzers` 扩充至 111 条活跃 `GF_*` 诊断规则（新增 `GF_Life_004`–`005`、`GF_Godot_007`–`009` 并接入 `GodotStrict`/`GodotGameStrict` 预设）；新增单向 `AudioManifestGenerator`、`GodotShaderMetadataGenerator` 与 `PoLocalizationGenerator` 参数元数元数据；增强 `Gameplay.Grid`（`BoundedSpatialGrid`、八向 `FlowFieldWorkspace`、`GridFootprint`、`UniformSpatialHashGrid`）、`Gameplay.Common`（`WeightedDraftSampler`）、`Gameplay.Timing`（`TimedEffectStepper`）、`Game`（`AotJsonDocumentCodec`、`CoalescedCheckpointSlot`、`SaveMigrationGraph`）与 `Testing`（`ReflectionGateContractAssert`、`SimulationMatrixReportFormatter`）。
- **Godot UI 容器、跨设备输入本地化与宿主/验收壳层**：新增 `UiListDiffPlanner<TKey>`、`UiPooledList<TKey, TItem, TRow>`、`CollectionFilterPaginator<T>`、`DockedCardLayoutSolver`、`GodotDockedInspectorCard`、支持优先级与互斥分组的 `UiModalStackCoordinator`、`InputPromptTokenExpander` / `GodotInputPromptFormatter`、支持离树重入恢复的 `GodotLocalizedControlBinder`、`GodotGameHost` 非致命 UI 观测与自有资源逆序释放、`GodotFadeTransitionCurtain`、异步 `GodotSceneRegistry.RegisterGodotSceneAsync`、一站式 `GodotDiagnosticsRuntime` 与主题感知 `GodotFailureOverlay`，以及 `GodotAcceptance` 与四套 UI 审计探针预设。
- **音频、2D 相机、VFX、联机可靠性、Steam UGC 与 `gft 2.5.0`**：新增 BGM 中点/相位对齐交叉淡入淡出（`BgmSeekMode`）、缩放感知零分配 `AudioSpatialCalculator`、`IsDummyAudioDriver` / `TryPlayPreview`、`GodotTopDownCamera2D` 目标跟随/HUD 边距补偿/无头探针、`CombatFeelCoordinator` 瞬时位移冲击与可插拔拥挤度曲线、`GodotPingPongBlurBuffer`、`GodotVisualAssetRegistry<TAsset>`、3 套通用 `gl_compatibility` 引擎着色器、`IPeerTransportDiagnostics`、`PeerHeartbeatMonitor`、`AutoReconnectPolicy`、`PeerBackpressureController`、`ISteamUgcClient`（`SteamworksUgcClient` + `LoopbackDirectoryUgcClient`）与 `gframework-game-tools 2.5.0`（`AUD010`/`AUD011`、`net-smoke --steam-mock`、`run --coop`、`windows_pe_icon`）。

从 `v4.x` 升级？请直接对照 [v5.0.0 迁移指南](https://gewuyou.github.io/GFramework/zh-CN/guides/migration-v5.html) 逐步完成迁移。

## 为什么选择 GFramework

- **项目长到哪一步，就装哪一层。** 各项能力以独立 NuGet 包发布，关键边界配有 `.Abstractions` 契约包，原型期保持轻快，中大型工程也能稳步演进。
- **零引擎依赖的玩法规则。** `Gameplay.Common`（`GameplayTag`）、`Gameplay.Stats`（`StatContainer`）、`Gameplay.Timing`（`InputBuffer` / `CoyoteTime`）、`Gameplay.Grid`、`Core` 与联机核心都能直接运行在纯 C# 单元测试与独立服务端中。
- **数据驱动内容与安全存档。** `GeWuYou.GFramework.Game` 内置类型化 YAML/Schema 配置、内容包、代码模组、全异步快照存储（`IStorage`、`new ScopedStorage(...)`）以及版本化 UTF-8 文档迁移。
- **一流的 Godot 4.8 集成。** 原生场景与 UI 路由、异步资源加载、手柄图标识别、安全区容器、VFX 打击感编排以及 ENet / Steam 联机适配，都建立在同一套无引擎核心之上。
- **编译期护栏，而不是运行时惊喜。** Roslyn 源码生成器帮你省去重复样板，可配置的静态分析器与 CodeFix 直接在 IDE 里守住分层边界与生命周期安全。

## 包一览

| 分层 | 包 |
| --- | --- |
| **核心基座与测试（NativeAOT）** | `GeWuYou.GFramework.Core`（组合根、事件总线、HFSM 分层状态机、协程、本地化、对象池、资源租约）· `GeWuYou.GFramework.Cqrs`（请求、通知、流与可观测性管道）· `GeWuYou.GFramework.Testing`（测试脚手架与确定性替身）· 对应 `.Abstractions` 契约包 |
| **游戏系统与独立玩法包** | `GeWuYou.GFramework.Game`（版本化存档、`SaveCatalogStore`、`GuardedSaveWorkflow`、`SettingsModel<UnifiedSettingsDataRepository>`、内容包、作用域存储、场景与 UI 路由）· `Game.Modding` · `Game.Yaml` · `Gameplay.Common` · `Gameplay.Stats` · `Gameplay.Timing` · `Gameplay.Grid` |
| **Godot 4.8、ECS 与联机适配** | **`GeWuYou.GFramework.Godot.All`**（Godot 4.8 / `net10.0` 一站式聚合包）· `Godot` · `Godot.Acceptance` · `Godot.Vfx` · `Godot.Yaml` · `Godot.Networking` · `Godot.Testing` · `Networking` · `Networking.Steam` · `Ecs.Arch` |
| **编译期与开发工具** | 各模块 `.SourceGenerators`（通过 `RegisterPostInitializationOutput` 零运行时 DLL）· `GeWuYou.GFramework.Analyzers`（含 8 项自动修复、111 条 `GF_*` 规则、`GodotGameStrict` / `GodotStrict` / `CoreAot` 预设与 NuGet AI 技能）· `gframework-game-tools 2.5.0`（`gft` CLI） |

所有运行时与 `.Abstractions` 包均面向 `net10.0`（Godot 4.8 适配包面向 `net10.0`）；Roslyn 源码生成器与分析器面向 `netstandard2.0`。完整选包矩阵见[安装与选包](https://gewuyou.github.io/GFramework/zh-CN/getting-started/installation.html)。

### 架构范式与可选维护冻结层说明

- **纯无头 Core 一等公民范式**：核心状态、玩法规则、持久化与联机模型放在零引擎依赖的纯 `.NET 10` 层（`Core`、`Gameplay.*`、`Game`、`Networking`），可直接运行确定性 NUnit 单元测试；Godot（`Godot` / `Godot.Acceptance`）仅作薄宿主展示壳与输入/渲染/验收适配层。
- **12 个可选维护冻结包**：`GeWuYou.GFramework`（聚合壳）、`Core.SourceGenerators`、`Cqrs` / `Cqrs.Abstractions` / `Cqrs.SourceGenerators`、`Ecs.Arch` / `Ecs.Arch.Abstractions`、`Game.Yaml`、`Godot.Yaml`、`Game.Modding`、`Game.Harmony` 与 `Godot.Testing`。
- **5 个可选维护冻结节点生成器**：`[GetNode]`、`[BindNodeSignal]`、`[AutoScene]`、`[AutoLoad]` 与 `[AutoRegisterExportedCollections]`。
- 上述 12 个包与 5 个节点生成器在 `v5.x` 周期内均继续保留、持续测试且不做破坏性移除，定位为按需选用的稳定维护扩展层；活跃演进聚焦于无头 Core / Gameplay / Data 基座、薄 Godot 宿主/UI/验收工具链、编译期分析器与单向资产元数据生成器。

## 快速起步

如果你正在开发 Godot 4.8 C# 游戏，只需一行安装聚合包：

```bash
dotnet add package GeWuYou.GFramework.Godot.All
```

如果你想先用纯 C# 跑通游戏逻辑、规则模拟或控制台原型（控制台宿主按需显式安装 `Microsoft.Extensions.Logging.Console`，使用 `InputBuffer` 时安装 `GeWuYou.GFramework.Gameplay.Timing`）：

```bash
dotnet add package GeWuYou.GFramework.Core
dotnet add package GeWuYou.GFramework.Gameplay.Timing
dotnet add package Microsoft.Extensions.Logging.Console
```

在 `Architecture` 组合根里声明玩家状态、输入缓冲、战斗服务与状态机，由 `InitializeAsync()` / `DestroyAsync()` 负责确定性的顺序启动与逆序清理：

```csharp
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Abstractions.State;
using GFramework.Core.Architectures;
using GFramework.Core.Events;
using GFramework.Core.State;
using GFramework.Gameplay.Timing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

internal sealed class GameArchitecture : Architecture
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddLogging(builder => builder.AddSimpleConsole());
        services.TryAddSingleton<IEventBus, EventBus>();

        services.AddSingleton<PlayerState>();
        services.AddSingleton(_ => new InputBuffer(defaultDurationSeconds: 0.20));
        services.AddSingleton<CombatService>();

        services.AddSingleton<ExploringState>();
        services.AddSingleton<CombatState>();
        services.AddSingleton<VictoryState>();
        services.AddSingleton<GameOverState>();

        services.AddComponent<IStateMachine>(sp =>
        {
            var machine = new StateMachine();
            machine.Register(sp.GetRequiredService<ExploringState>())
                .Register(sp.GetRequiredService<CombatState>())
                .Register(sp.GetRequiredService<VictoryState>())
                .Register(sp.GetRequiredService<GameOverState>());
            return machine;
        });
    }
}
```

直接运行完整的可执行波次防御样例：

```bash
dotnet run --project Samples/MinimalGameLoop -c Release
```

推荐先阅读[入门总览](https://gewuyou.github.io/GFramework/zh-CN/getting-started/)，再跟着完成[5 分钟快速开始](https://gewuyou.github.io/GFramework/zh-CN/getting-started/quick-start.html)，或直接动手[制作 Godot 完整小游戏](https://gewuyou.github.io/GFramework/zh-CN/tutorials/godot-complete-project.html)。

## 示例工程

所有可运行示例都位于 [`Samples/`](https://github.com/GeWuYou/GFramework/tree/main/Samples)：

| 示例 | 内容 |
| --- | --- |
| [MinimalGameLoop](https://github.com/GeWuYou/GFramework/tree/main/Samples/MinimalGameLoop) | 波次防御最小游戏循环：演示 `Architecture`、`BindableProperty<int>`、`IEventBus`、`InputBuffer` 与 `StateMachine` |
| [GodotIntegration](https://github.com/GeWuYou/GFramework/tree/main/Samples/GodotIntegration) | Godot 4.8 中的移动、收集、暂停、设置、UI 路由与版本化存档 |
| [DodgeTheCreeps](https://github.com/GeWuYou/GFramework/tree/main/Samples/DodgeTheCreeps) · [Advanced](https://github.com/GeWuYou/GFramework/tree/main/Samples/DodgeTheCreeps.Advanced) | 完整的 Godot 游戏，以及把领域规则和用例拆到独立 C# 工程并接入模组的进阶版 |
| [TurnBasedStats](https://github.com/GeWuYou/GFramework/tree/main/Samples/TurnBasedStats) | 零引擎依赖的 `Gameplay.Stats` 回合制属性求值样例 |
| [CqrsPipelineDemo](https://github.com/GeWuYou/GFramework/tree/main/Samples/CqrsPipelineDemo) | 源码生成注册表、开放泛型行为与 scoped 依赖 |
| [ArchRuntimeDemo](https://github.com/GeWuYou/GFramework/tree/main/Samples/ArchRuntimeDemo) | 多阶段原生 Arch ECS 系统更新实体 |
| [MinimalApp](https://github.com/GeWuYou/GFramework/tree/main/Samples/MinimalApp) | 纯非游戏场景的 `Architecture` 依赖注入宿主参考 |

## 文档结构

文档站参照 Godot 官方文档组织为四大支柱：

- **[入门](https://gewuyou.github.io/GFramework/zh-CN/getting-started/)**：入门总览、架构与核心概念、安装选包（`Godot.All`）、5 分钟快速开始与 [v5.0.0 升级迁移](https://gewuyou.github.io/GFramework/zh-CN/guides/migration-v5.html)
- **[教程](https://gewuyou.github.io/GFramework/zh-CN/tutorials/)**：Godot 实战项目、游戏系统专题教程与 7 步纯 C# 进阶教程
- **[手册](https://gewuyou.github.io/GFramework/zh-CN/guides/)**：按游戏开发工作流组织的专题手册——[Core 核心](https://gewuyou.github.io/GFramework/zh-CN/core/) · [Game 与玩法](https://gewuyou.github.io/GFramework/zh-CN/game/) · [Godot 4.8 集成](https://gewuyou.github.io/GFramework/zh-CN/godot/) · [Arch ECS](https://gewuyou.github.io/GFramework/zh-CN/ecs/) · [联机网络（ENet / Steam）](https://gewuyou.github.io/GFramework/zh-CN/networking/) · [项目实践](https://gewuyou.github.io/GFramework/zh-CN/best-practices/)
- **[参考](https://gewuyou.github.io/GFramework/zh-CN/api-reference/)**：[API 入口地图](https://gewuyou.github.io/GFramework/zh-CN/api-reference/) · [抽象契约包](https://gewuyou.github.io/GFramework/zh-CN/abstractions/) · [源码生成器](https://gewuyou.github.io/GFramework/zh-CN/source-generators/) · [分析器与自动修复](https://gewuyou.github.io/GFramework/zh-CN/analyzers/) · [开发工具集](https://gewuyou.github.io/GFramework/zh-CN/tools/) · [FAQ](https://gewuyou.github.io/GFramework/zh-CN/faq.html) · [故障排查](https://gewuyou.github.io/GFramework/zh-CN/troubleshooting.html)

## 面向 AI 编程助手的文档入口

文档站同时提供机器可读的索引与纯净 Markdown 镜像，方便搭配 AI 编程助手使用：

- 随 NuGet 分发的离线 AI 能力地图与技能包（`ai/capability-map.json` + `skills/gframework-*`），通过 `gft api search/show` 检索并通过 `gft ai sync --check` 保持同步。
- [`zh-CN/llms.txt`](https://gewuyou.github.io/GFramework/zh-CN/llms.txt) · [`zh-CN/llms-full.txt`](https://gewuyou.github.io/GFramework/zh-CN/llms-full.txt) · [`llms-manifest.json`](https://gewuyou.github.io/GFramework/llms-manifest.json)
- 离线 NuGet 发现、按模块拆分的低 Token 索引包、页面级 `.md` 镜像、版本固定与 Context7 配置见 [AI 文档接入](https://gewuyou.github.io/GFramework/zh-CN/ai-docs.html)。

## 参与贡献

欢迎提交 Issue 与 Pull Request，请先阅读[贡献指南](https://gewuyou.github.io/GFramework/zh-CN/contributing.html)。

## 许可证

基于 [Apache License 2.0](https://github.com/GeWuYou/GFramework/blob/main/LICENSE) 发布。
