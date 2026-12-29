---
title: "7. 总结与进阶路线"
description: "回顾 Samples/MinimalApp 的核心架构原则，并按项目需求选择 Godot 4.8、CQRS、Game、Arch ECS 或静态分析器作为下一步路线。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Ecs.Arch", "GeWuYou.GFramework.Analyzers"]
host: ".NET 8/9/10 & Godot 4.8 .NET"
key_apis: ["Architecture", "AddComponent", "ICqrsRuntime", "GodotGameHost", "ArchRuntime", "VersionedDocumentStore"]
difficulty: "beginner"
---

# 7. 总结与进阶路线 {#overview}

## 学习目标 {#goal}

将 `Samples/MinimalApp` 展示的五项核心工程习惯沉淀为可复用的检查清单，并根据实际项目目标选择下一阶段的包与实战教程。

## 核心架构回顾清单 {#concept}

在进入场景路由、版本化存档或多人联机之前，保持以下五条从 `MinimalApp` 学到的工程边界：

| 原则 | 在 `MinimalApp` 中的体现 | 扩展到大型游戏后的收益 |
| --- | --- | --- |
| **普通 C# 领域类型** | `OrderService` 与 `Greeter` 零 `using GFramework.*` | 纯领域类库无需启动 Godot 即可在 `dotnet test` 中高速单测 |
| **构造函数注入** | `OrderProcessor(OrderService orders, ILogger<OrderProcessor> logger)` | 依赖关系一目了然；`GF_Arch_002` 自动拦截 `IServiceProvider` 泄露 |
| **单一组合根** | `OrderArchitecture` 集中管理 `ConfigureServices` 与 `Services` | 大型项目通过 `IArchitectureModule` 模块化注册，绝不引入第二套容器 |
| **显式生命周期参与** | 被动服务用 `AddSingleton<T>()`；需要启停回调的 `CoreOnlyLifecycle.Worker` 用 `AddComponent<T>(order)` | 按 `order` 升序启动、按实际启动逆序停止，杜绝半初始化或悬挂资源 |
| **确定性清理** | 在 `finally`（或 `await using`）中调用 `DestroyAsync()` | 业务停止始终早于 `ServiceProvider.DisposeAsync()` 资源释放 |

## 从 `MinimalApp` 迈向完整能力 {#walkthrough}

| 当你的项目需要…… | 添加的包 | 推荐下一篇教程或指南 |
| --- | --- | --- |
| Godot 4.8 `.NET` 根宿主、强类型 UI 页面与场景路由 | `GeWuYou.GFramework.Godot`（`net10.0`）+ `Godot.SourceGenerators` | [接入 Godot（最小场景）](../godot-integration.md) |
| 带暂停栈、音频设置与存档继续的完整 Godot 游戏 | `GeWuYou.GFramework.Godot`（`net10.0`） | [制作 Godot 完整小游戏](../godot-complete-project.md) · [组织进阶 Godot 分层项目](../godot-advanced-project.md) |
| 强类型命令、查询、通知与 DI 管道行为 | `GeWuYou.GFramework.Cqrs` + `Cqrs.SourceGenerators` | [CQRS 请求、通知与流](../../core/cqrs.md#pipeline) |
| 版本化存档、原始备份快照与 Schema 迁移确认 | `GeWuYou.GFramework.Game` | [实现版本化存档](../save-system.md) · [迁移版本化存档](../data-migration.md) |
| 游戏主循环中的高吞吐量实体系统 | `GeWuYou.GFramework.Ecs.Arch` | [运行 Arch ECS 系统](../../ecs/arch.md) |
| 基于 Godot ENet 或 Steamworks 的多人联机 | `GeWuYou.GFramework.Networking` + `Godot.Networking` / `Networking.Steam` | [联机网络与传输适配](../../networking/index.md) |
| 编译期约束文件规模、分层边界、组合根与句柄释放 | `GeWuYou.GFramework.Analyzers` | [静态分析器](../../analyzers/index.md) |

## 自检与验证 {#verify}

当你能够对以下四项自检全部回答“是”，就可以顺利进入下一阶段：

1. 能运行 `dotnet run --project Samples/MinimalApp -c Release`，并将三条输出日志准确对应到 `Greeter`、`OrderArchitecture.OnStarted()` 与 `PlaceDemoOrder()`。
2. 清楚为什么 `OrderService` 和 `OrderProcessor` 使用 `AddSingleton<T>()`，而 `CoreOnlyLifecycle.Worker` 使用 `AddComponent<Worker>()`。
3. 清楚为什么 `ConfigureServices` 阶段禁止解析服务，以及为什么 `DestroyAsync()` 先执行业务停止再释放 DI 容器。
4. 能够在不实例化 `OrderArchitecture` 的前提下单独为 `OrderService` 与 `OrderProcessor` 编写单元测试。

## 下一步 {#next}

<NextStepCards :columns="2" :items='[{"badge":"Godot 4.8","title":"接入 Godot（最小场景）","description":"运行 Samples/GodotIntegration/GettingStarted，挂载首个强类型 UI 页面、确认对话框与资源索引。","href":"/tutorials/godot-integration.html"},{"badge":"消息管道","title":"CQRS 请求、通知与流","description":"配置源码生成的 CQRS 处理器注册表、请求作用域与管道行为。","href":"/core/cqrs.html"},{"badge":"ECS","title":"运行 Arch ECS 系统","description":"接入 ArchEcsModule、三阶段系统更新与 Godot 宿主主线程调度。","href":"/ecs/arch.html"},{"badge":"速查","title":"任务速查与接入指南","description":"按开发任务查阅全部 GFramework 模块，并将文档固定到发布标签。","href":"/guides/index.html"}]' />
