# GFramework

[简体中文](#简体中文) · [English](#english)

[![NuGet](https://img.shields.io/nuget/v/GeWuYou.GFramework.Core?label=NuGet)](https://www.nuget.org/packages/GeWuYou.GFramework.Core)
[![License](https://img.shields.io/badge/license-Apache%202.0-blue)](https://github.com/GeWuYou/GFramework/blob/main/LICENSE)

## 简体中文

GFramework 是面向 C# 游戏开发与 Godot 4.8 .NET 的模块化开源框架。你可以按项目需要独立引用纯 C# 规则包，或组合应用生命周期、CQRS、类型化 YAML/Schema 配置、版本化存档、场景与 UI 路由、Arch ECS、ENet / Steam 联机以及编译期源码生成器与静态分析器。

[入门](https://gewuyou.github.io/GFramework/zh-CN/getting-started/) · [指南](https://gewuyou.github.io/GFramework/zh-CN/guides/) · [教程与示例](https://gewuyou.github.io/GFramework/zh-CN/tutorials/) · [参考与工具](https://gewuyou.github.io/GFramework/zh-CN/api-reference/) · [AI 接入](https://gewuyou.github.io/GFramework/zh-CN/ai-docs.html)

### 核心分层

- **核心基座**：`GeWuYou.GFramework.Core`（生命周期、事件、状态机、协程、资源租约）、`GeWuYou.GFramework.Cqrs`（请求、通知、流管道）与对应 `.Abstractions` 契约包。
- **游戏业务与独立规则包**：`GeWuYou.GFramework.Game`（YAML/Schema 配置、内容包、代码模组、版本化存档、场景与 UI 路由）以及零引擎依赖的 `Gameplay.Stats`、`Gameplay.Timing`、`Gameplay.Grid`、`Gameplay.Common`。
- **宿主与联机适配**：`GeWuYou.GFramework.Godot`（Godot 4.8 / `net10.0`）、`GeWuYou.GFramework.Godot.Vfx`、`GeWuYou.GFramework.Ecs.Arch`、`GeWuYou.GFramework.Networking`、`GeWuYou.GFramework.Godot.Networking`、`GeWuYou.GFramework.Networking.Steam`。
- **编译期与开发工具**：各模块 `.SourceGenerators`、`GeWuYou.GFramework.Analyzers`、VS Code 配置扩展与 `gframework-game-tools`。

### 快速起步

```bash
dotnet add package GeWuYou.GFramework.Core
```

先阅读[架构与核心概念](https://gewuyou.github.io/GFramework/zh-CN/getting-started/architecture-overview.html)和[安装与选包](https://gewuyou.github.io/GFramework/zh-CN/getting-started/installation.html)，再运行[最小 C# 示例](https://gewuyou.github.io/GFramework/zh-CN/getting-started/quick-start.html)或[Godot 4.8 接入教程](https://gewuyou.github.io/GFramework/zh-CN/tutorials/godot-integration.html)。

### 面向 AI 编程助手的文档入口

- [中文文档总索引 (zh-CN/llms.txt)](https://gewuyou.github.io/GFramework/zh-CN/llms.txt) · [中文全集 (zh-CN/llms-full.txt)](https://gewuyou.github.io/GFramework/zh-CN/llms-full.txt) · [机器可读清单 (llms-manifest.json)](https://gewuyou.github.io/GFramework/llms-manifest.json)
- 详细配置与按模块低 Token 索引包见[AI 辅助开发与爬取接入](https://gewuyou.github.io/GFramework/zh-CN/ai-docs.html)。

---

## English

GFramework is a modular open-source C# framework for games and Godot 4.8 .NET projects. Adopt standalone pure-C# rule packages or compose application lifecycle, CQRS, typed YAML/Schema configuration, versioned saves, scene and UI routing, Arch ECS, ENet / Steam networking, Roslyn source generators, and static analyzers as your project needs them.

[Get started](https://gewuyou.github.io/GFramework/getting-started/) · [Guides](https://gewuyou.github.io/GFramework/guides/) · [Tutorials](https://gewuyou.github.io/GFramework/tutorials/) · [Reference](https://gewuyou.github.io/GFramework/api-reference/) · [AI Docs](https://gewuyou.github.io/GFramework/ai-docs.html)

### Layered Architecture

- **Core foundation**: `GeWuYou.GFramework.Core` (lifecycle, events, state machines, coroutines, resource leases), `GeWuYou.GFramework.Cqrs` (requests, notifications, streams), and `.Abstractions` contract packages.
- **Game systems & standalone rules**: `GeWuYou.GFramework.Game` (YAML/Schema configuration, content packs, code mods, versioned saves, scene & UI routing) plus zero-engine-dependency `Gameplay.Stats`, `Gameplay.Timing`, `Gameplay.Grid`, and `Gameplay.Common`.
- **Host & networking adapters**: `GeWuYou.GFramework.Godot` (Godot 4.8 / `net10.0`), `GeWuYou.GFramework.Godot.Vfx`, `GeWuYou.GFramework.Ecs.Arch`, `GeWuYou.GFramework.Networking`, `GeWuYou.GFramework.Godot.Networking`, and `GeWuYou.GFramework.Networking.Steam`.
- **Compile-time & developer tools**: Per-module `.SourceGenerators`, `GeWuYou.GFramework.Analyzers`, the VS Code configuration extension, and `gframework-game-tools`.

### Quick Install

```bash
dotnet add package GeWuYou.GFramework.Core
```

Start with [architecture and concepts](https://gewuyou.github.io/GFramework/getting-started/architecture-overview.html) and [installation](https://gewuyou.github.io/GFramework/getting-started/installation.html), then run the [minimal C# quickstart](https://gewuyou.github.io/GFramework/getting-started/quick-start.html) or the [Godot 4.8 integration tutorial](https://gewuyou.github.io/GFramework/tutorials/godot-integration.html).

### AI & LLM Documentation Entrypoints

- [English Index (llms.txt)](https://gewuyou.github.io/GFramework/llms.txt) · [Full Bundle (llms-full.txt)](https://gewuyou.github.io/GFramework/llms-full.txt) · [Manifest (llms-manifest.json)](https://gewuyou.github.io/GFramework/llms-manifest.json)
- See the [AI & LLM Docs Guide](https://gewuyou.github.io/GFramework/ai-docs.html) for per-module low-token bundles, page-level `.md` mirrors, version pinning, and Context7 setup.

## 贡献 · Contributing

[贡献指南](https://gewuyou.github.io/GFramework/zh-CN/contributing.html) · [Contributing guide](https://gewuyou.github.io/GFramework/contributing.html)
