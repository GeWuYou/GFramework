---
title: "教程与可运行示例"
description: "面向纯 C# Core 应用、CQRS、Arch ECS、Godot 4.8 实战项目、版本化存档与协程的动手教程与仓库示例索引。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Ecs.Arch"]
host: ".NET 8/9/10 & Godot 4.8 .NET"
key_apis: ["Architecture", "AddComponent", "ICqrsRuntime", "GodotGameHost", "ArchRuntime", "VersionedDocumentStore", "GuardedSaveWorkflow"]
difficulty: "beginner"
---

# 教程与可运行示例 {#overview}

以下每篇教程都对应本仓库 `Samples/` 中可编译运行的示例源码或自动化行为测试。按你的运行宿主与当前目标选择对应路线。

## 1. 纯 C# 与核心运行时基础 {#foundations}

| 教程 | 对应示例 / 参考 | 你将实践与验证的内容 | 难度 |
| --- | --- | --- | --- |
| [第一个 C# 应用（7 步教程）](./basic/index.md) | `Samples/MinimalApp` | 构造函数注入、领域状态对象、用例协调、`Architecture` 组合根与 `AddComponent<T>` 生命周期 | 入门 |
| [5 分钟快速开始](../getting-started/quick-start.md) | `Samples/MinimalApp` | 快速运行 `MinimalApp` 并理解核心启停时序 | 入门 |
| [CQRS 管道](../core/cqrs.md#pipeline) | `GFramework.Cqrs` | 源码生成处理器注册、请求作用域、管道行为与释放 | 进阶 |
| [运行 Arch ECS 系统](../ecs/arch.md) | `GFramework.Ecs.Arch` | 三阶段原生系统更新、优先级排序与 `hostContext` 线程调度 | 进阶 |

## 2. Godot 4.8 `.NET` 实战项目 {#godot-projects}

| 教程 | 示例工程 | 你将实践与验证的内容 | 难度 |
| --- | --- | --- | --- |
| [接入 Godot（最小场景）](./godot-integration.md) | `Samples/GodotIntegration/GettingStarted` | 资源索引、强类型 UI 页面注册、确认对话框与 `Architecture` 关闭 | 入门 |
| [制作 Godot 完整小游戏](./godot-complete-project.md) | `Samples/DodgeTheCreeps` | 完整玩法接入，含暂停栈、音频与设置、存档与继续游戏 | 进阶 |
| [组织进阶 Godot 分层项目](./godot-advanced-project.md) | `Samples/DodgeTheCreeps.Advanced` | 将纯 C# 领域规则与用例同 Godot 引擎适配器彻底解耦，并隔离持久化目录 | 高级 |

## 3. 专题实战教程 {#topics}

| 主题 | 教程 | 核心能力 |
| --- | --- | --- |
| 持久化与迁移 | [实现版本化存档](./save-system.md) · [迁移版本化存档](./data-migration.md) | `VersionedDocumentStore<T>`、`GuardedSaveWorkflow`、`SaveCatalogStore<TEntry, TPayload>`、`StorageSnapshot`、Schema 迁移与确认 |
| 玩法流程控制 | [实现嵌套暂停菜单](./pause-system.md) · [编排跨帧游戏流程](./coroutine-tutorial.md) · [编排游戏状态切换](./state-machine-tutorial.md) | `IPauseStackManager` 作用域、协程调度、异步 `StateMachine` |
| 资源与工程正确性 | [在场景间管理资源](./resource-management.md) · [组合可失败的计算](./functional-programming.md) · [测试游戏规则与用例](./unit-testing.md) | `IResourceHandle<T>` 租约、`Option`/`Result`、无引擎单元测试 |
| 扩展与规模化 | [扩展已有游戏](./advanced-patterns.md) · [按功能组织大型项目](./large-project-organization.md) | 内容包、代码模组、按功能分层的项目组织 |

## 推荐起点 {#next}

<NextStepCards :columns="2" :items='[{"badge":"C# 入门","title":"第一个 C# 应用（7 步教程）","description":"从检查 SDK 到有序生命周期组件清理，逐文件拆解 Samples/MinimalApp。","href":"/tutorials/basic/index.html"},{"badge":"Godot 4.8 入门","title":"接入 Godot（最小场景）","description":"运行 Samples/GodotIntegration/GettingStarted，挂载首个强类型页面与对话框。","href":"/tutorials/godot-integration.html"}]' />
