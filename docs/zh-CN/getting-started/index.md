---
title: "入门总览"
description: "按纯 C# 规则模拟、Godot 4.8 .NET 完整游戏或 AI 辅助开发场景，选择 GFramework 的起步路径。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot"]
host: ".NET 8/9/10 & Godot 4.8 .NET"
key_apis: ["Architecture", "AddComponent", "GodotGameHost", "IEventBus", "ICqrsRuntime"]
difficulty: "beginner"
---

# 入门总览 {#overview}

GFramework 是面向游戏开发与 `.NET` 应用的模块化 C# 框架。所有 NuGet 包遵循严格的单向依赖关系：你可以只引入零引擎依赖的纯 C# 玩法规则包，也可以从标准 DI 应用生命周期起步，或直接组合完整的 Godot 4.8 `.NET` 游戏运行时。

## 按目标选择起点 {#paths}

| 角色或目标 | 推荐安装的包 | 推荐入口 |
| --- | --- | --- |
| 理解四层包边界、生命周期所有权与核心机制选型 | `Core`、`Game`、`Godot`、`Gameplay.*` | [架构与核心概念](./architecture-overview.md) |
| 5 分钟运行最小 C# 控制台示例 | `GeWuYou.GFramework.Core` | [5 分钟快速开始](./quick-start.md) |
| 查看完整包目录、目标框架或 Godot 4.7 升级说明 | 任意 GFramework 包 | [安装与选包](./installation.md) |
| 循序渐进拆解 `Samples/MinimalApp` 的 7 步教程 | `GeWuYou.GFramework.Core` | [第一个 C# 应用（7 步教程）](../tutorials/basic/index.md) |
| 在 Godot 4.8 中挂载首个强类型场景与 UI 页面 | `GeWuYou.GFramework.Godot` | [接入 Godot](../tutorials/godot-integration.md) |
| 按开发任务定位公开 API 或将文档固定到发布标签 | 全部模块 | [任务速查与接入指南](../guides/index.md) |
| 为 AI 编码助手或 MCP 客户端配置低 Token 文档索引 | 全部模块 | [AI 辅助开发与爬取接入](../ai-docs.md) |

## 快速导航 {#navigation}

<NextStepCards :columns="2" :items='[{"badge":"第 1 步","title":"架构与核心概念","description":"掌握四层包依赖、组合根边界与消息、存档、宿主的核心选型矩阵。","href":"/getting-started/architecture-overview.html"},{"badge":"第 2 步","title":"安装与选包","description":"查阅全部 NuGet 包、目标框架、源码生成器、静态分析器及 Godot 4.8 迁移路径。","href":"/getting-started/installation.html"},{"badge":"第 3 步","title":"5 分钟快速开始","description":"运行 Samples/MinimalApp，对照查看标准 DI 与 Architecture 的启动和优雅关闭。","href":"/getting-started/quick-start.html"},{"badge":"Godot 4.8","title":"接入 Godot","description":"在 Godot 4.8 .NET 中装配 GodotGameHost、强类型 UI 页面、资源索引与主线程调度。","href":"/tutorials/godot-integration.html"}]' />

## 安装前核对 {#prerequisites}

- **非 Godot 运行时包**（`Core`、`Cqrs`、`Game`、`Game.Yaml`、`Game.Harmony`、`Gameplay.*`、`Ecs.Arch`、`Networking`、`Networking.Steam` 与聚合包 `GeWuYou.GFramework`）均支持 `net8.0`、`net9.0` 与 `net10.0`。
- **Godot 集成包**（`GeWuYou.GFramework.Godot`、`GeWuYou.GFramework.Godot.Yaml`、`GeWuYou.GFramework.Godot.Vfx` 与 `GeWuYou.GFramework.Godot.Networking`）随 **Godot .NET 4.8** 基线仅面向 `net10.0`。
- **契约包**（`*.Abstractions`）面向 `netstandard2.1`；**源码生成器与静态分析器**面向 `netstandard2.0`，且仅安装在消费项目中。

::: tip Godot 4.7 与 `net8.0` / `net9.0` 兼容说明
如果你的 Godot 宿主尚未升级到 4.8，请先阅读[从 Godot 4.7 / 1.x 升级](./installation.md#migration-godot-4-8)，确认版本固定策略后再安装包。
:::
