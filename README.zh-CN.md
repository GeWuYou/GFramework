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

**为 C# 与 Godot 4.8 .NET 游戏打造的模块化开源架构（`v4.0.0`）。**

把场景、物理和渲染留给 Godot，把生命周期、状态流转、玩法规则、类型化 YAML 配置、版本化存档、UI 路由、Arch ECS 与 ENet / Steam 联机交给 GFramework——全部建立在 NativeAOT 核心、独立测试替身与 5 项 Roslyn 自动修复之上。

[![NuGet](https://img.shields.io/nuget/v/GeWuYou.GFramework?style=flat-square&label=NuGet&logo=nuget)](https://www.nuget.org/packages/GeWuYou.GFramework)
[![Downloads](https://img.shields.io/nuget/dt/GeWuYou.GFramework.Core?style=flat-square&label=downloads)](https://www.nuget.org/packages/GeWuYou.GFramework.Core)
[![CI](https://img.shields.io/github/actions/workflow/status/GeWuYou/GFramework/ci.yml?branch=main&style=flat-square&label=CI)](https://github.com/GeWuYou/GFramework/actions/workflows/ci.yml)
[![CodeQL](https://img.shields.io/github/actions/workflow/status/GeWuYou/GFramework/codeql.yml?branch=main&style=flat-square&label=CodeQL)](https://github.com/GeWuYou/GFramework/actions/workflows/codeql.yml)
[![Docs](https://img.shields.io/github/actions/workflow/status/GeWuYou/GFramework/publish-docs.yml?branch=main&style=flat-square&label=docs)](https://gewuyou.github.io/GFramework/zh-CN/)
[![License](https://img.shields.io/badge/license-Apache%202.0-blue?style=flat-square)](https://github.com/GeWuYou/GFramework/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010%20%7C%20NativeAOT-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![Godot](https://img.shields.io/badge/Godot-4.8%20.NET-478CBF?style=flat-square&logo=godotengine&logoColor=white)](https://godotengine.org/)

[English](https://github.com/GeWuYou/GFramework/blob/main/README.md) · **简体中文**

[入门](https://gewuyou.github.io/GFramework/zh-CN/getting-started/) ·
[教程](https://gewuyou.github.io/GFramework/zh-CN/tutorials/) ·
[手册](https://gewuyou.github.io/GFramework/zh-CN/guides/) ·
[参考](https://gewuyou.github.io/GFramework/zh-CN/api-reference/) ·
[v4.0.0 迁移](https://gewuyou.github.io/GFramework/zh-CN/guides/migration-v4.html)

</div>

---

## v4.0.0 核心升级

- **Godot 4.8 一行接入（`GeWuYou.GFramework.Godot.All`）**：一个包聚合 `Godot`、`Godot.Vfx`、`Godot.Yaml`、`Godot.Networking`、`Godot.SourceGenerators` 与 `Analyzers`，快速开箱；纯 C# 玩法核心库仍可按需细分引用。
- **核心栈全面支持 NativeAOT 与裁剪**：`Core`、`Cqrs`、`Game`、`Ecs.Arch` 标注 `IsAotCompatible` / `IsTrimmable`，HFSM 分层状态机负载分发、CQRS 注册表与 Arch ECS 多阶段调度全链路零反射。
- **不启动引擎也能测游戏（`GeWuYou.GFramework.Testing`）**：与测试框架无关、兼容 NativeAOT 的测试替身包，提供 `TestArchitectureHarness`、`ManualTimeSource`、可注错 `InMemoryStorage`、`EventRecorder<TEvent>` 与 `InMemorySettingsRepository`。
- **5 项 Roslyn 自动修复与一键预设**：在项目文件中配置 `<GFrameworkAnalyzerPreset>GodotStrict</GFrameworkAnalyzerPreset>` 或 `CoreAot`，自动修复控件锚点、硬编码输入动作名、丢弃订阅句柄、Godot 主线程 `ConfigureAwait(false)` 与遗漏的 `partial` 修饰符。
- **玩法、Godot 4 与 Steam 生产级能力**：新增 `GameplayTag`、`StatContainer`、`InputBuffer` 与 `CoyoteTime`；Godot 侧新增 `GodotThreadedResourceLoader`、`GodotUiInputBridge` 焦点恢复与手柄字形、`GodotSafeAreaContainer`、`GodotLocalizedControlBinder` 与 UI 焦点音效；Steam 侧新增 `SteamCloudStorage`、SDR 中继就绪检测、私有大厅与实时成员/聊天事件。

从 `v3.x` 升级？请直接对照 [v4.0.0 迁移指南](https://gewuyou.github.io/GFramework/zh-CN/guides/migration-v4.html) 逐步完成迁移。

## 为什么选择 GFramework

- **项目长到哪一步，就装哪一层。** 各项能力以独立 NuGet 包发布，关键边界配有 `.Abstractions` 契约包，原型期保持轻快，中大型工程也能稳步演进。
- **零引擎依赖的玩法规则。** `Gameplay.Common`（`GameplayTag`）、`Gameplay.Stats`（`StatContainer`）、`Gameplay.Timing`（`InputBuffer` / `CoyoteTime`）、`Gameplay.Grid`、`Core` 与联机核心都能直接运行在纯 C# 单元测试与独立服务端中。
- **数据驱动内容与安全存档。** `GeWuYou.GFramework.Game` 内置类型化 YAML/Schema 配置、内容包、代码模组、严格 LSP 作用域存储（`ScopedStorage.Create`、`BackupScopedStorage`）以及版本化存档迁移。
- **一流的 Godot 4.8 集成。** 原生场景与 UI 路由、异步资源加载、手柄图标识别、安全区容器、VFX 打击感编排以及 ENet / Steam 联机适配，都建立在同一套无引擎核心之上。
- **编译期护栏，而不是运行时惊喜。** Roslyn 源码生成器帮你省去重复样板，可配置的静态分析器与 CodeFix 直接在 IDE 里守住分层边界与生命周期安全。

## 包一览

| 分层 | 包 |
| --- | --- |
| **核心基座与测试（NativeAOT）** | `GeWuYou.GFramework.Core`（组合根、事件总线、HFSM 分层状态机、协程、本地化、对象池、资源租约）· `GeWuYou.GFramework.Cqrs`（请求、通知、流与可观测性管道）· `GeWuYou.GFramework.Testing`（测试脚手架与确定性替身）· 对应 `.Abstractions` 契约包 |
| **游戏系统与独立玩法包** | `GeWuYou.GFramework.Game`（YAML/Schema 配置、内容包、代码模组、版本化存档、作用域存储、场景与 UI 路由）· `Gameplay.Common` · `Gameplay.Stats` · `Gameplay.Timing` · `Gameplay.Grid` |
| **Godot 4.8、ECS 与联机适配** | **`GeWuYou.GFramework.Godot.All`**（Godot 4.8 / `net10.0` 一站式聚合包）· `Godot` · `Godot.Vfx` · `Godot.Yaml` · `Godot.Networking` · `Networking` · `Networking.Steam` · `Ecs.Arch` |
| **编译期与开发工具** | 各模块 `.SourceGenerators` · `GeWuYou.GFramework.Analyzers`（含 5 项自动修复与 `GodotStrict` / `CoreAot` 预设）· VS Code 配置扩展 · `gframework-game-tools` |

Core、Cqrs、Game、Testing、Gameplay.*、Ecs.Arch 等运行时包面向 `net8.0`、`net9.0` 与 `net10.0`；Godot 4.8 适配包面向 `net10.0`。完整选包矩阵见[安装与选包](https://gewuyou.github.io/GFramework/zh-CN/getting-started/installation.html)。

## 快速起步

如果你正在开发 Godot 4.8 C# 游戏，只需一行安装聚合包：

```bash
dotnet add package GeWuYou.GFramework.Godot.All
```

如果你想先用纯 C# 跑通游戏逻辑、规则模拟或控制台原型（v4.0 起控制台宿主需显式安装 `Microsoft.Extensions.Logging.Console`）：

```bash
dotnet add package GeWuYou.GFramework.Core
dotnet add package Microsoft.Extensions.Logging.Console
```

在 `Architecture` 组合根里声明玩家状态、输入缓冲、战斗服务与状态机，由 `InitializeAsync()` / `DestroyAsync()` 负责确定性的顺序启动与逆序清理：

```csharp
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Abstractions.State;
using GFramework.Core.Architectures;
using GFramework.Core.Events;
using GFramework.Core.State;
using GFramework.Core.Time;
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

- **[入门](https://gewuyou.github.io/GFramework/zh-CN/getting-started/)**：入门总览、架构与核心概念、安装选包（`Godot.All`）、5 分钟快速开始与 [v4.0.0 升级迁移](https://gewuyou.github.io/GFramework/zh-CN/guides/migration-v4.html)
- **[教程](https://gewuyou.github.io/GFramework/zh-CN/tutorials/)**：Godot 实战项目、游戏系统专题教程与 7 步纯 C# 进阶教程
- **[手册](https://gewuyou.github.io/GFramework/zh-CN/guides/)**：按游戏开发工作流组织的专题手册——[Core 核心](https://gewuyou.github.io/GFramework/zh-CN/core/) · [Game 与玩法](https://gewuyou.github.io/GFramework/zh-CN/game/) · [Godot 4.8 集成](https://gewuyou.github.io/GFramework/zh-CN/godot/) · [Arch ECS](https://gewuyou.github.io/GFramework/zh-CN/ecs/) · [联机网络（ENet / Steam）](https://gewuyou.github.io/GFramework/zh-CN/networking/) · [项目实践](https://gewuyou.github.io/GFramework/zh-CN/best-practices/)
- **[参考](https://gewuyou.github.io/GFramework/zh-CN/api-reference/)**：[API 入口地图](https://gewuyou.github.io/GFramework/zh-CN/api-reference/) · [抽象契约包](https://gewuyou.github.io/GFramework/zh-CN/abstractions/) · [源码生成器](https://gewuyou.github.io/GFramework/zh-CN/source-generators/) · [分析器与自动修复](https://gewuyou.github.io/GFramework/zh-CN/analyzers/) · [开发工具集](https://gewuyou.github.io/GFramework/zh-CN/tools/) · [FAQ](https://gewuyou.github.io/GFramework/zh-CN/faq.html) · [故障排查](https://gewuyou.github.io/GFramework/zh-CN/troubleshooting.html)

## 面向 AI 编程助手的文档入口

文档站同时提供机器可读的索引与纯净 Markdown 镜像，方便搭配 AI 编程助手使用：

- [`zh-CN/llms.txt`](https://gewuyou.github.io/GFramework/zh-CN/llms.txt) · [`zh-CN/llms-full.txt`](https://gewuyou.github.io/GFramework/zh-CN/llms-full.txt) · [`llms-manifest.json`](https://gewuyou.github.io/GFramework/llms-manifest.json)
- 按模块拆分的低 Token 索引包、页面级 `.md` 镜像、版本固定与 Context7 配置见 [AI 文档接入](https://gewuyou.github.io/GFramework/zh-CN/ai-docs.html)。

## 参与贡献

欢迎提交 Issue 与 Pull Request，请先阅读[贡献指南](https://gewuyou.github.io/GFramework/zh-CN/contributing.html)。

## 许可证

基于 [Apache License 2.0](https://github.com/GeWuYou/GFramework/blob/main/LICENSE) 发布。
