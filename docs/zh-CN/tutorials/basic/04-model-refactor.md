---
title: "4. 定义领域规则"
description: "将基础状态服务演进为受保护的领域模型：在变更方法内强制执行不变量，并向 UI 与存档系统暴露不可变快照。"
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10 & Godot 4.8 .NET"
key_apis: ["BindableProperty", "Store", "Result", "Option"]
difficulty: "beginner"
---

# 4. 定义领域规则 {#overview}

## 学习目标 {#goal}

掌握如何把最小状态容器（如 `OrderService`）演进为健壮的领域模型：在每次写入时守住业务不变量，并为 UI 视图与异步存档返回隔离的不可变快照。

## 核心概念与原因 {#concept}

`MinimalApp` 中的 `OrderService` 刻意保持极简，便于理解入门概念。但在真实游戏或应用开发中，直接暴露内部状态很快会带来两类问题：

1. **校验逻辑分散**：如果 UI 脚本、网络处理器和存档加载器各自做输入检查，空白 ID、重复注册或非法数值很容易漏入系统。
2. **可变引用泄漏**：把内部 `HashSet<string>` 或 `List<T>` 直接返回给调用方，不仅允许外部绕过规则修改状态，还可能在渲染或异步序列化存档期间引发集合被修改的异常。

把状态与允许的状态转移收口在同一个类型中，可以同时解决上述问题：

- **写入收口于状态拥有者**：在一个位置完成参数校验、去重与不变量检查。
- **读取返回不可变快照**：向 UI 与序列化器交付代表当下状态的只读记录或副本。

## 代码走读 {#walkthrough}

下面展示第 3 步的 `OrderService` 在补充领域规则与快照契约后的自然演进形态（此代码用于演示重构模式，不会改动 `Samples/MinimalApp`）：

```csharp
using System;
using System.Collections.Generic;
using System.Linq;

namespace MyGame.Domain;

public sealed record OrderSnapshot(int TotalCount, IReadOnlyList<string> OrderIds);

public sealed class OrderLedger
{
    private readonly HashSet<string> _orders = new(StringComparer.Ordinal);

    /// <summary>登记非空订单编号；若已存在则返回 false。</summary>
    public bool TryRegister(string orderId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(orderId);
        return _orders.Add(orderId.Trim());
    }

    /// <summary>生成与内部集合解耦的只读快照，可安全用于 UI 展示或异步存档序列化。</summary>
    public OrderSnapshot CaptureSnapshot()
    {
        var sorted = _orders.OrderBy(static id => id, StringComparer.Ordinal).ToArray();
        return new OrderSnapshot(sorted.Length, sorted);
    }
}
```

### 何时引入 Core 响应式或函数式原语

先保持普通 C# 方法，等消费者确实有对应需求时再叠加框架原语：

| 消费方需求 | 推荐使用的 GFramework 原语 | 参考指南 |
| --- | --- | --- |
| 预期内的规则拒绝需要显式返回错误原因，而不是抛异常 | `Result<T>` / `Option<T>` | [Option 与 Result](../../core/functional.md) |
| UI 文本或 HUD 控件观察单个标量值变化（如分数、生命值） | `BindableProperty<T>` | [可绑定属性](../../core/property.md) |
| 需要 Reducer、中间件钩子与状态诊断的集中式不可变状态 | `Store<TState>` | [集中状态管理](../../core/state-management.md) |
| 领域状态变化完成后向互不引用的模块广播事件 | `IEventBus` | [同步事件总线](../../core/events.md) |

::: tip 让 UI 与存档模型与核心领域解耦
返回专门的快照类型（如 `OrderSnapshot`）可防止界面展示格式或 JSON 存档迁移注解侵入核心领域对象。想看完整 Godot 游戏中的落地结构，可参考 `Samples/DodgeTheCreeps.Advanced` 对应的[组织进阶 Godot 分层项目](../godot-advanced-project.md)。
:::

## 验证方式 {#verify}

在接入任何宿主或游戏引擎之前，用普通单元测试验证领域规则：

1. 断言传入 `null` 或空白字符串时抛出 `ArgumentException`（或返回失败的 `Result`）。
2. 断言对同一订单编号调用两次 `TryRegister` 时第二次返回 `false`，且 `TotalCount` 保持不变。
3. 断言调用 `CaptureSnapshot()` 后继续登记新订单，不会影响之前捕获的快照内容。

完整 NUnit 测试写法见[测试游戏规则与用例](../unit-testing.md)。

## 下一步 {#next}

继续阅读[第 5 步：执行业务用例](./05-command-system.md)，观察 `OrderProcessor` 如何协调 `OrderService` 与 `ILogger<OrderProcessor>`。
