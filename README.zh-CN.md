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

**面向 C# 游戏开发与 Godot 4.8 .NET 的模块化开源框架。**

可独立引用零引擎依赖的纯 C# 规则包,也可随项目成长组合应用生命周期、CQRS、类型化配置、版本化存档、UI 路由、ECS、联机、源码生成器与静态分析器。

[![NuGet](https://img.shields.io/nuget/v/GeWuYou.GFramework?style=flat-square&label=NuGet&logo=nuget)](https://www.nuget.org/packages/GeWuYou.GFramework)
[![Downloads](https://img.shields.io/nuget/dt/GeWuYou.GFramework.Core?style=flat-square&label=downloads)](https://www.nuget.org/packages/GeWuYou.GFramework.Core)
[![CI](https://img.shields.io/github/actions/workflow/status/GeWuYou/GFramework/ci.yml?branch=main&style=flat-square&label=CI)](https://github.com/GeWuYou/GFramework/actions/workflows/ci.yml)
[![CodeQL](https://img.shields.io/github/actions/workflow/status/GeWuYou/GFramework/codeql.yml?branch=main&style=flat-square&label=CodeQL)](https://github.com/GeWuYou/GFramework/actions/workflows/codeql.yml)
[![Docs](https://img.shields.io/github/actions/workflow/status/GeWuYou/GFramework/publish-docs.yml?style=flat-square&label=docs)](https://gewuyou.github.io/GFramework/zh-CN/)
[![License](https://img.shields.io/badge/license-Apache%202.0-blue?style=flat-square)](https://github.com/GeWuYou/GFramework/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![Godot](https://img.shields.io/badge/Godot-4.8%20.NET-478CBF?style=flat-square&logo=godotengine&logoColor=white)](https://godotengine.org/)

[English](https://github.com/GeWuYou/GFramework/blob/main/README.md) · **简体中文**

[入门](https://gewuyou.github.io/GFramework/zh-CN/getting-started/) ·
[指南](https://gewuyou.github.io/GFramework/zh-CN/guides/) ·
[教程与示例](https://gewuyou.github.io/GFramework/zh-CN/tutorials/) ·
[参考与工具](https://gewuyou.github.io/GFramework/zh-CN/api-reference/) ·
[AI 接入](https://gewuyou.github.io/GFramework/zh-CN/ai-docs.html)

</div>

---

## 为什么选择 GFramework

- **按需引用。** 各项能力以独立 NuGet 包发布,关键模块带有 `.Abstractions` 契约包,项目只依赖实际用到的部分。
- **零引擎依赖的规则包。** `Gameplay.Stats`、`Gameplay.Timing`、`Gameplay.Grid`、`Gameplay.Common` 与联机核心不依赖任何引擎,可直接用于纯 C# 测试与服务端。
- **数据驱动内容。** `GeWuYou.GFramework.Game` 内置类型化 YAML/Schema 配置、内容包、代码模组与版本化存档。
- **一流的 Godot 4.8 集成。** 场景与 UI 路由、资源租约、VFX 编排以及 ENet / Steam 联机适配,都建立在同一套无引擎核心之上。
- **编译期保障。** Roslyn 源码生成器消除样板代码,可配置的分析器约束分层边界、组合根纪律与生命周期安全。
- **面向 AI 的文档。** 文档站发布 `llms.txt`、按模块拆分的文档包与页面级 Markdown 镜像,方便 AI 编程助手使用。

## 包一览

| 分层 | 包 |
| --- | --- |
| **核心基座** | `GeWuYou.GFramework.Core`(生命周期、事件、状态机、协程、资源租约)· `GeWuYou.GFramework.Cqrs`(请求、通知、流管道)· 对应 `.Abstractions` 契约包 |
| **游戏业务与独立规则包** | `GeWuYou.GFramework.Game`(YAML/Schema 配置、内容包、代码模组、版本化存档、场景与 UI 路由)· `Gameplay.Stats` · `Gameplay.Timing` · `Gameplay.Grid` · `Gameplay.Common` |
| **宿主与联机适配** | `GeWuYou.GFramework.Godot`(Godot 4.8 / `net10.0`)· `Godot.Vfx` · `Ecs.Arch` · `Networking` · `Godot.Networking` · `Networking.Steam` |
| **编译期与开发工具** | 各模块 `.SourceGenerators` · `GeWuYou.GFramework.Analyzers` · VS Code 配置扩展 · `gframework-game-tools` |

Core、Cqrs、Game 等运行时包面向 `net8.0`、`net9.0` 与 `net10.0`;Godot 适配包面向 `net10.0`。元包 `GeWuYou.GFramework` 聚合 Core、Cqrs 与 Game,适合一次性接入。完整依赖关系见[安装与选包](https://gewuyou.github.io/GFramework/zh-CN/getting-started/installation.html)。

## 快速起步

```bash
dotnet add package GeWuYou.GFramework.Core
```

普通服务使用标准依赖注入注册,由 `Architecture` 编排启动与停止:

```csharp
using GFramework.Core.Architectures;
using Microsoft.Extensions.DependencyInjection;

var architecture = new OrderArchitecture();
await architecture.InitializeAsync();
architecture.PlaceDemoOrder("demo-0001");
await architecture.DestroyAsync();

internal sealed class OrderArchitecture : Architecture
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<OrderService>();
        services.AddSingleton<OrderProcessor>();
    }

    public void PlaceDemoOrder(string orderId) =>
        Services.GetRequiredService<OrderProcessor>().Process(orderId);
}
```

先阅读[架构与核心概念](https://gewuyou.github.io/GFramework/zh-CN/getting-started/architecture-overview.html),再运行[最小 C# 示例](https://gewuyou.github.io/GFramework/zh-CN/getting-started/quick-start.html)或跟随 [Godot 4.8 接入教程](https://gewuyou.github.io/GFramework/zh-CN/tutorials/godot-integration.html)。可运行的完整版本(含 `OrderService` 与 `OrderProcessor`)见 [`Samples/MinimalApp`](https://github.com/GeWuYou/GFramework/tree/main/Samples/MinimalApp)。

## 示例

可运行的示例工程位于 [`Samples/`](https://github.com/GeWuYou/GFramework/tree/main/Samples):

| 示例 | 内容 |
| --- | --- |
| [MinimalApp](https://github.com/GeWuYou/GFramework/tree/main/Samples/MinimalApp) | 标准依赖注入,以及由 `Architecture` 编排的订单服务 |
| [CqrsPipelineDemo](https://github.com/GeWuYou/GFramework/tree/main/Samples/CqrsPipelineDemo) | 生成注册表、开放泛型行为与 scoped 依赖 |
| [ArchRuntimeDemo](https://github.com/GeWuYou/GFramework/tree/main/Samples/ArchRuntimeDemo) | 使用原生 Arch 系统更新实体 |
| [GodotIntegration](https://github.com/GeWuYou/GFramework/tree/main/Samples/GodotIntegration) | Godot 中的移动、收集、暂停、设置与存档 |
| [DodgeTheCreeps](https://github.com/GeWuYou/GFramework/tree/main/Samples/DodgeTheCreeps) · [Advanced](https://github.com/GeWuYou/GFramework/tree/main/Samples/DodgeTheCreeps.Advanced) | 完整的 Godot 游戏,以及把领域规则和用例拆到独立 C# 工程并接入模组的进阶版 |

## 文档

以下栏目与文档站顶层导航保持一致:

- [入门引导](https://gewuyou.github.io/GFramework/zh-CN/getting-started/):架构、安装、快速开始
- [任务速查与指南](https://gewuyou.github.io/GFramework/zh-CN/guides/):按任务选择能力、版本固定、迁移
- [教程与示例](https://gewuyou.github.io/GFramework/zh-CN/tutorials/):端到端教程
- [参考与工具](https://gewuyou.github.io/GFramework/zh-CN/api-reference/):API 入口、源码生成器、分析器、工具链

模块入口:[Core](https://gewuyou.github.io/GFramework/zh-CN/core/) · [Game](https://gewuyou.github.io/GFramework/zh-CN/game/) · [Godot](https://gewuyou.github.io/GFramework/zh-CN/godot/) · [ECS](https://gewuyou.github.io/GFramework/zh-CN/ecs/) · [联机](https://gewuyou.github.io/GFramework/zh-CN/networking/) · [源码生成器](https://gewuyou.github.io/GFramework/zh-CN/source-generators/) · [分析器](https://gewuyou.github.io/GFramework/zh-CN/analyzers/) · [工具](https://gewuyou.github.io/GFramework/zh-CN/tools/)

## 面向 AI 编程助手的文档入口

- [`zh-CN/llms.txt`](https://gewuyou.github.io/GFramework/zh-CN/llms.txt) · [`zh-CN/llms-full.txt`](https://gewuyou.github.io/GFramework/zh-CN/llms-full.txt) · [`llms-manifest.json`](https://gewuyou.github.io/GFramework/llms-manifest.json)
- 按模块拆分的低 Token 索引包、页面级 `.md` 镜像、版本固定与 Context7 配置见 [AI 辅助开发与爬取接入](https://gewuyou.github.io/GFramework/zh-CN/ai-docs.html)。

## 参与贡献

欢迎提交 Issue 与 Pull Request,请先阅读[贡献指南](https://gewuyou.github.io/GFramework/zh-CN/contributing.html)。

## 许可证

基于 [Apache License 2.0](https://github.com/GeWuYou/GFramework/blob/main/LICENSE) 发布。
