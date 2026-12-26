---
title: "同步事件总线"
description: "通过实例级按类型分通道的事件总线发布按优先级排序的同步通知，并借助 SubscriptionScope 与 GF_Life_002 安全管理订阅寿命。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions", "GeWuYou.GFramework.Analyzers"]
host: "any-dotnet"
key_apis: ["IEventBus", "EventBus", "EventPropagation", "EventContext<T>", "SubscriptionScope", "Subscription", "EventListenerScope<TEvent>", "IEventStatistics", "GF_Life_002"]
difficulty: "beginner"
---

# 同步事件总线 {#overview}

`IEventBus`（`GFramework.Core.Abstractions.Events.IEventBus`）与默认实现 `EventBus`（`GFramework.Core.Events.EventBus`）提供实例级、强类型的进程内同步发布/订阅通道。

`Architecture` 会自动通过 `TryAddSingleton<IEventBus, EventBus>()` 注册事件总线（除非你先注册了自定义实现）；在独立应用或单元测试中也可以直接 `new EventBus()`，无需依赖 `Architecture`。

## 最小可运行示例 {#example}

```csharp
using System;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Events;

public readonly record struct DamageEvent(int Amount);

var events = new EventBus();
using var subscriptions = new SubscriptionScope();

// 优先级更高的处理器先执行；SubscribeWithContext 可在 UntilHandled 模式下提前终止传播。
subscriptions.Add(events.SubscribeWithContext<DamageEvent>(
    context =>
    {
        if (context.Data.Amount <= 0)
        {
            context.MarkAsHandled();
        }
    },
    priority: 100));

subscriptions.Add(events.Subscribe<DamageEvent>(
    damage => Console.WriteLine($"Applied damage: {damage.Amount}"),
    priority: 0));

events.Publish(new DamageEvent(0), EventPropagation.UntilHandled);   // 被 priority 100 拦截
events.Publish(new DamageEvent(25), EventPropagation.UntilHandled);  // 输出: Applied damage: 25
```

## 投递 {#delivery}

`EventBus` 为每种事件类型 `T` 维护一条独立的优先级有序通道（`ConcurrentDictionary<Type, object>`）：

1. **优先级排序**：`priority` 数值越大越先执行；相同优先级保留注册先后顺序。
2. **无锁快照遍历**：增删订阅只对当前事件类型通道加锁，并生成新的不可变有序快照数组（`_snapshot`）。`Publish<T>` 无锁读取快照且无额外数组分配，因此在回调中新增或取消订阅不会破坏本次正在进行的遍历，变更将作用于后续发布。
3. **嵌套发布隔离**：每次 `Publish<T>` 拥有独立的快照与独立的 `EventContext<T>`（仅在存在上下文回调时按需创建），嵌套发布不会覆盖外层发布的 `IsHandled` 状态。
4. **异常传播**：任意订阅回调抛出异常会立即中断本次投递，并将异常直接传播给发布方。
5. **可选实例级统计**：通过 `new EventBus(enableStatistics: true)` 启用 `EventBus.Statistics`（`IEventStatistics`），可读取 `TotalPublished`、`TotalHandled`、`TotalFailed`、`ActiveEventTypes`、`ActiveListeners`、`GetPublishCount(string)`、`GetListenerCount(string)`、`Reset()` 与 `GenerateReport()`。

### 传播模式

| 模式（`EventPropagation`） | 投递行为 | 典型场景 |
| --- | --- | --- |
| `EventPropagation.All`（默认） | 按优先级从高到低依次调用快照中的全部订阅者 | 埋点日志、HUD 刷新、音效触发、成就观察者 |
| `EventPropagation.UntilHandled` | 只要某个 `SubscribeWithContext` 回调调用 `context.MarkAsHandled()`，立即停止向低优先级传播 | 输入拦截、模态弹窗屏蔽、伤害免疫或护盾拦截 |
| `EventPropagation.Highest` | 仅调用与快照最高 `priority` 相同的订阅者组 | 高优先级层独占覆写默认处理器 |

```mermaid
sequenceDiagram
    participant Pub as "发布方 (Publisher)"
    participant Bus as "EventBus (Channel<T>)"
    participant High as "订阅者 (priority: 100)"
    participant Low as "订阅者 (priority: 0)"

    Pub->>Bus: "Publish(value, EventPropagation.UntilHandled)"
    Bus->>Bus: "无锁读取不可变有序快照"
    Bus->>High: "Invoke(EventContext<T>)"
    High->>High: "context.MarkAsHandled()"
    High-->>Bus: "返回 (IsHandled = true)"
    Note over Bus,Low: "提前终止传播，跳过 Low"
    Bus-->>Pub: "同步返回"
```

## 释放与线程 {#ownership}

### 独立 `IDisposable` 令牌与 `SubscriptionScope`

每次 `Subscribe<T>` 与 `SubscribeWithContext<T>` 都返回一个独立且幂等的 `IDisposable` 令牌（`Subscription` 内部通过 `Interlocked.Exchange` 保证最多退订一次；通道按注册对象引用身份移除，因此重复注册同一个委托时也能各自独立退订）。

使用 `SubscriptionScope` 统一托管多个订阅：

- `SubscriptionScope.Dispose()` 会在锁外按**注册逆序**依次释放所有令牌；即便某个释放抛错，仍会尝试释放剩余令牌并将错误聚合为 `AggregateException`。
- 在作用域已释放后再调用 `SubscriptionScope.Add(token)` 会立即释放该 `token`，杜绝迟到订阅泄漏。
- 在测试或临时探针中，可使用 `EventListenerScope<TEvent>` 监听单类事件并通过 `IsTriggered` / `EventData` 断言结果，退出时自动退订。

### 编译期防泄漏检查（`GF_Life_002`）

`GeWuYou.GFramework.Analyzers` 中的 `SubscriptionAndPauseAnalyzer`（`GF_Life_002`）会检测被静默丢弃的 `IEventBus.Subscribe` / `SubscribeWithContext` 返回令牌并报告警告：

```csharp
// GF_Life_002 警告：订阅令牌未捕获，后续无法退订。
events.Subscribe<int>(score => Console.WriteLine(score));

// 正确做法：交给组件或视图拥有的 SubscriptionScope 托管。
subscriptions.Add(events.Subscribe<int>(score => Console.WriteLine(score)));

// 仅在确实与事件总线同寿命时，可显式弃元：
_ = events.Subscribe<int>(score => Console.WriteLine(score));
```

### 线程契约

通道锁仅保护订阅列表修改；`EventBus` **不会**串行化回调，也**不会**自动切回 UI 或引擎线程。回调始终在调用 `Publish<T>` 的线程上同步运行。在 Godot 中若从后台任务或网络线程发布事件，更新节点前必须先切回 Godot 主线程。

## `EventBus`、`CQRS` 与 `BindableProperty` 对比 {#comparison}

| 机制 | 执行方式 | 返回值 | 是否保留当前值 | 管道 / 优先级 | 适用场景 |
| --- | --- | --- | --- | --- | --- |
| **`IEventBus`** | 发布线程同步执行 | 无（`void`） | 否（瞬时事实） | 优先级 + `EventPropagation` | 进程内解耦事实广播、输入拦截、玩法触发器 |
| **`ICqrsRuntime.SendAsync`** | 异步（`ValueTask<TResponse>`） | 单个 `TResponse` / `Unit` | 否 | `IPipelineBehavior<TRequest, TResponse>` | 需要等待结果、DI 作用域或横切管道的命令与查询 |
| **`ICqrsRuntime.PublishAsync`** | 异步（`ValueTask`） | 无（可等待全部完成） | 否 | `Sequential` 或 `TaskWhenAll` 发布器 | 处理器内部需要执行异步 I/O 的多播通知 |
| **`IBindableProperty<T>`** | 赋值线程同步通知 | 无 | **是**（`Value`） | 注册时可选立即推送当前值 | HUD 持续观察的标量状态（血量、分数、音量） |

## 核心 API 与契约 {#api-reference}

| API | 命名空间 | 职责 | 线程与所有权契约 |
| --- | --- | --- | --- |
| `IEventBus.Publish<T>(value, propagation)` | `GFramework.Core.Abstractions.Events` | 向精确类型 `T` 的当前快照同步发布 | 无锁读快照；在发布线程同步执行回调；回调异常直接上抛 |
| `IEventBus.Subscribe<T>(handler, priority)` | `GFramework.Core.Abstractions.Events` | 订阅 `Action<T>` 直接回调 | 调用方拥有返回的幂等 `IDisposable` 令牌（受 `GF_Life_002` 检查） |
| `IEventBus.SubscribeWithContext<T>(handler, priority)` | `GFramework.Core.Abstractions.Events` | 订阅带 `MarkAsHandled()` 控制的 `Action<EventContext<T>>` | `EventContext<T>` 仅在单次发布内有效 |
| `SubscriptionScope` | `GFramework.Core.Events` | 收集并在释放时逆序退订 `IDisposable` 令牌 | `Add` / `Dispose` 线程安全；已释放后再 `Add` 会立即释放传入令牌 |
| `EventListenerScope<TEvent>` | `GFramework.Core.Events` | 轻量单类型事件监听作用域，记录 `IsTriggered` / `EventData` | 使用后需 `Dispose`，适合单元测试与短生命周期探针 |
| `EasyEvents` | `GFramework.Core.Events` | 实例级强类型 `IEvent` 容器（`AddEvent<T>()`、`GetEvent<T>()`、`GetOrAddEvent<T>()`） | 单实例线程安全；v4.0 已移除隐藏的全局静态 `MGlobalEvents` 单例，请通过 DI 注入 `IEventBus` 或显式持有 `EasyEvents` 实例 |
| `EventBus.Statistics` (`IEventStatistics`) | `GFramework.Core.Events` / `Abstractions` | 实例级发布、处理、失败与监听器统计 | 仅在构造参数 `enableStatistics: true` 时非空 |

## 常见陷阱 {#pitfalls}

::: warning 视图与组件退出时务必释放订阅令牌
单例 `IEventBus` 持有的委托会间接引用闭包中的视图、Godot 节点或组件，忘记释放会导致内存泄漏并在已销毁对象上触发回调。请将令牌收入 `SubscriptionScope`，在 `Destroy()` / `Dispose()` / `_ExitTree()` 中统一释放。
:::

::: warning 通道按精确类型 `typeof(T)` 匹配，不自动按基类多态分发
通道以 `typeof(T)` 为键查找（`_channels.TryGetValue(typeof(T), ...)`）。调用 `Publish(new DerivedEvent())` 不会自动投递给 `Subscribe<BaseEvent>`，除非显式以 `Publish<BaseEvent>(...)` 发布。
:::

::: warning 不要在 `IEventBus.Subscribe` 中传入 `async void` 回调
`EventBus` 同步调用 `Action<T>`，无法等待 `async void` 完成，也无法捕获其后续异常。需要异步处理通知时，请改用 `ICqrsRuntime.PublishAsync`。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"CQRS 请求、通知与流","description":"当处理器需要异步执行或横切管道时使用 ICqrsRuntime.PublishAsync / SendAsync。","href":"/core/cqrs","badge":"消息通信"},
  {"title":"可绑定属性","description":"用 IBindableProperty 观察持续存在的标量状态，而非一次性事件。","href":"/core/property","badge":"状态"},
  {"title":"编译期分析器","description":"启用 GF_Life_002 在编译期捕获遗漏释放的事件订阅。","href":"/analyzers/index","badge":"诊断"},
  {"title":"生命周期组件","description":"在 Initialize 与 Destroy 之间整洁地挂载与退订组件事件。","href":"/core/lifecycle","badge":"生命周期"}
]' />
