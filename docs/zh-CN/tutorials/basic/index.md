---
title: "第一个 C# 应用（7 步教程）"
description: "循序渐进拆解 Samples/MinimalApp，依次掌握环境检查、标准 DI、状态服务、领域规则、业务用例、Architecture 组合根与生命周期组件。"
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10 控制台"
key_apis: ["Architecture", "ConfigureServices", "AddComponent", "InitializeAsync", "DestroyAsync", "IInitializable", "IDestroyable"]
difficulty: "beginner"
---

# 第一个 C# 应用（7 步教程） {#overview}

本系列通过 7 个步骤逐文件拆解 [`Samples/MinimalApp`](../../../../Samples/MinimalApp)，带你完整理解 GFramework 如何建立在标准 `.NET` 依赖注入与日志之上，而不向业务类强加框架基类或全局单例。

## `Samples/MinimalApp` 结构总览 {#structure}

```mermaid
flowchart LR
    Program["Program.cs (启动入口)"] --> PlainDI["ServiceCollection (纯标准 .NET)"]
    PlainDI --> Greeter["Greeter (ILogger<Greeter>)"]
    Program --> Arch["OrderArchitecture (组合根)"]
    Arch --> Proc["OrderProcessor (业务用例)"]
    Proc --> Svc["OrderService (订单状态)"]
    Proc --> Log["ILogger<OrderProcessor>"]
    CoreLife["CoreOnlyLifecycle.cs"] --> Worker["Worker (AddComponent<Worker>)"]
```

## 7 步学习路径 {#steps}

| 步骤 | 主题 | 涉及源码文件 | 核心概念 |
| --- | --- | --- | --- |
| 1 | [准备示例环境](./01-environment.md) | `global.json`、`MinimalApp.csproj` | `.NET` SDK 版本校验与最小依赖图 |
| 2 | [理解启动入口](./02-project-setup.md) | `Program.cs`、`Greeter.cs` | 对比纯标准 `.NET` DI 与 `Architecture` 宿主编排 |
| 3 | [管理订单状态](./03-counter-basic.md) | `OrderService.cs` | 让业务状态类完全不感知框架类型 |
| 4 | [定义领域规则](./04-model-refactor.md) | `OrderService.cs`（规则演进） | 保护不变量并对外暴露只读快照 |
| 5 | [执行业务用例](./05-command-system.md) | `OrderProcessor.cs` | 构造函数注入协作服务与结构化日志 |
| 6 | [装配依赖与组合根](./06-utility-system.md) | `OrderArchitecture.cs`、`CoreOnlyLifecycle.cs` | 组合根、`ConfigureServices` 与 `AddComponent<T>` 生命周期 |
| 7 | [总结与进阶路线](./07-summary.md) | `MinimalApp` 全篇回顾 | 进阶接入 CQRS、Game、Arch ECS 或 Godot 4.8 |

::: tip 想先花 5 分钟跑起来？
可以直接先看[5 分钟快速开始](../../getting-started/quick-start.md)运行示例，再回到这里逐文件深入理解设计原因。
:::

从[第 1 步：准备示例环境](./01-environment.md)开始。
