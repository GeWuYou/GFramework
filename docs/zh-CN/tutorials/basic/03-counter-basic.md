---
title: "3. 管理订单状态"
description: "通过 OrderService.cs 理解如何用零框架继承、零容器耦合的普通 C# 类持有应用状态。"
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10 控制台"
key_apis: ["OrderService"]
difficulty: "beginner"
---

# 3. 管理订单状态 {#overview}

## 学习目标 {#goal}

以 `OrderService.cs` 为起点，理解为什么 GFramework 把领域状态（`Model`）视为**职责约定**，而不是必须继承的框架基类。

## 核心概念与原因 {#concept}

不少游戏框架会要求状态类继承某个带全局上下文的基类。这种耦合会让单元测试难以隔离，也容易让 UI 或引擎脚本绕过业务规则直接修改状态。

在 GFramework 中：

- **无需继承框架基类**：状态拥有者就是普通 C# 类（`internal sealed class OrderService`）。
- **私有化可变集合**：`_orders` 设为私有字段，防止外部代码随意调用 `.Clear()` 或跳过校验写入脏数据。
- **显式序数比较**：`new HashSet<string>(StringComparer.Ordinal)` 避免不同操作系统或区域设置下的字符串比较差异。

## 代码走读 {#walkthrough}

打开 `Samples/MinimalApp/OrderService.cs`：

<<< ../../../../Samples/MinimalApp/OrderService.cs

关键设计拆解：

| 代码成员 | 设计选择 | 原因 |
| --- | --- | --- |
| `using System; using System.Collections.Generic;` | 零 `GFramework.*` 与 `Microsoft.Extensions.*` 引用 | 状态类可以放入纯领域类库，无需任何框架运行时依赖 |
| `internal sealed class OrderService` | `sealed` 普通 CLR 类 | 无多余虚派发，避免无意义的继承层级 |
| `private readonly HashSet<string> _orders = new(StringComparer.Ordinal);` | 封装集合并使用 `Ordinal` 比较器 | 自动去重并消除跨区域文化（Culture）的字符串比较陷阱 |
| `public void Register(string orderId)` | 显式变更方法 | 所有状态修改都经过命名清晰的业务入口 |

::: info 这和 GFramework 中的 `Model` 是什么关系？
在 GFramework 的架构约定里，负责持有可变领域状态并保护不变量的类承担 **Model** 职责。除非某个类确实需要参与 `Architecture` 的有序启停（如实现 `IInitializable`），否则不需要继承任何框架基类或标记接口。详见[领域状态（Model）](../../core/model.md)。
:::

## 验证方式 {#verify}

由于 `OrderService` 没有任何框架依赖，你可以直接通过 `new OrderService()` 进行实例化与单元测试，无需启动 `Architecture`、DI 容器或游戏引擎：

```csharp
var orders = new OrderService();
orders.Register("boot");
orders.Register("demo-0001");
```

通过构建工程确认 `OrderService.cs` 编译无误：

```bash
dotnet build Samples/MinimalApp -c Release
```

## 下一步 {#next}

继续阅读[第 4 步：定义领域规则](./04-model-refactor.md)，学习如何在状态对象上补充不变量校验，以及如何为 UI 和存档暴露只读快照。
