---
title: "同步事件总线与轻量事件"
description: "用 IEventBus 广播按优先级排序的游戏事实，按需选用 Event<T>、PriorityEvent<T>、FilterableEvent<T>、WeakEvent<T> 与实例级 EasyEvents，并借助 SubscriptionScope 与 GF_Life_002 杜绝订阅泄漏。"
doc_type: "manual"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions", "GeWuYou.GFramework.Analyzers"]
host: "any-dotnet"
key_apis: ["IEventBus", "EventBus", "EventPropagation", "EventContext<T>", "SubscriptionScope", "EventListenerScope<TEvent>", "Event<T>", "PriorityEvent<T>", "FilterableEvent<T>", "WeakEvent<T>", "EasyEvents", "StoreEventBusExtensions", "IEventStatistics", "GF_Life_002"]
difficulty: "beginner"
---

# 同步事件总线与轻量事件 {#overview}

在一局战斗里，角色吃到一次暴击伤害时，血条 UI 要闪烁、受击音效要响起、镜头要抖动、成就系统要累计承伤，护盾道具甚至可能抢在扣血前把伤害直接挡下来。如果让战斗结算代码直接引用 HUD、音频、镜头、成就和护盾五个模块，代码很快就会纠缠成一团线球；更糟的是，一旦玩家切场景销毁了旧 HUD，忘记解绑的回调还会把已销毁的节点留在内存里，甚至在下次受击时抛 `ObjectDisposedException`。

GFramework 提供两层互补的同步事件工具：面向跨子系统解耦的实例级 **`IEventBus`**，以及面向局部对象信号或特殊语义的 **`Event<T>`、`PriorityEvent<T>`、`FilterableEvent<T>`、`WeakEvent<T>`** 与 **`EasyEvents`**。它们共同遵循一个简单原则：**每次订阅都返回一个可释放的 `IDisposable` 令牌**，让你在视图或组件退出时一眼看清并一次性退订所有监听。

## 何时使用与何时不用 {#when-to-use}

先选对工具，再写代码：

- **适合使用 `IEventBus` 的场景**：
  - 多个彼此无直接依赖的子系统要响应同一个瞬时游戏事实（伤害结算、波次通关、成就解锁、道具拾取）。
  - 你需要按优先级拦截事件（例如无敌帧或护盾在 `priority: 100` 拦住伤害，阻止低优先级的扣血与受击表现继续执行）。
- **适合使用局部事件类（`Event<T>` / `PriorityEvent<T>` / `FilterableEvent<T>` / `WeakEvent<T>`）的场景**：
  - 信号只属于某一个具体对象（例如单把武器的开火事件、单个怪物的仇恨变化），不想把它们广播到全局类型通道里。
- **不要把这些场景硬塞进 `IEventBus`**：
  - **需要返回结果或异步 I/O**（如存档、商店扣款校验）：改用 [CQRS 请求与通知](./cqrs.md)。
  - **持续存在的标量状态**（血量、金币、当前音量）：改用 [可绑定属性](./property.md)（`BindableProperty<T>`），新打开的 UI 面板能立刻拿到当前值而不用等下一次事件。
  - **紧耦合的 60Hz 热循环**：每帧直接调用方法或走 [Arch ECS](../ecs/arch.md) 更清晰、更易追踪。

## 最小可运行示例 {#example}

`Architecture` 会自动注册单例 `IEventBus`（默认实现为 `EventBus`）；在纯规则测试或无容器代码里，也可以直接 `new EventBus()`：

```csharp
using System;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Events;

var events = new EventBus();
using var subscriptions = new SubscriptionScope();

// 优先级更高的护盾处理器先执行；满足条件时通过 MarkAsHandled() 提前终止传播。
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
    damage => Console.WriteLine($"Hero took {damage.Amount} damage"),
    priority: 0));

events.Publish(new DamageEvent(0), EventPropagation.UntilHandled);   // 被护盾拦截，不输出
events.Publish(new DamageEvent(25), EventPropagation.UntilHandled);  // 输出: Hero took 25 damage

public readonly record struct DamageEvent(int Amount);
```

## 投递与传播模式 {#delivery}

`EventBus` 在内部按精确事件类型 `typeof(T)` 维护独立通道（`ConcurrentDictionary<Type, object>`），具备以下运行时保证：

1. **优先级稳定排序**：`priority` 数值越大越先执行；相同优先级严格保留注册先后顺序。
2. **无锁快照遍历**：增删订阅仅对当前类型的通道加锁，并原子替换一份不可变有序快照。`Publish<T>` 无锁读取快照且无额外数组分配——即使回调中途动态增删订阅，也不会破坏本次正在进行的遍历，变更自动在下次发布生效。
3. **嵌套发布隔离**：每次 `Publish<T>` 各自持有独立快照与按需创建的 `EventContext<T>`，内层嵌套发布不会覆盖外层发布的 `IsHandled` 状态。
4. **异常直接传播**：任意监听器抛出异常会立即中断本次发布并原样抛回发布方，方便在开发期第一时间定位问题。
5. **按需开启统计**：通过 `new EventBus(enableStatistics: true)` 启用 `EventBus.Statistics`（`IEventStatistics`），用于排查高频事件风暴或遗留监听器数量（`TotalPublished`、`TotalHandled`、`TotalFailed`、`ActiveEventTypes`、`ActiveListeners`、`GenerateReport()`）。

| 传播模式（`EventPropagation`） | 投递行为 | 典型游戏场景 |
| --- | --- | --- |
| `EventPropagation.All`（默认） | 按优先级从高到低调用快照内全部监听器 | 战斗日志、HUD 刷新、音效、成就计数 |
| `EventPropagation.UntilHandled` | 某个 `SubscribeWithContext` 回调调用 `context.MarkAsHandled()` 后立即停止向低优先级传播 | 模态弹窗吞掉输入、无敌帧/护盾拦截伤害、快捷键覆盖 |
| `EventPropagation.Highest` | 只调用与快照最高 `priority` 同级的监听器组 | 高优先级状态层独占覆写默认行为 |

```mermaid
sequenceDiagram
    participant Combat as "战斗结算 (Publisher)"
    participant Bus as "EventBus (Channel<DamageEvent>)"
    participant Shield as "护盾监听 (priority: 100)"
    participant Hud as "受击反馈 (priority: 0)"

    Combat->>Bus: "Publish(damage, EventPropagation.UntilHandled)"
    Bus->>Bus: "无锁读取不可变有序快照"
    Bus->>Shield: "Invoke(EventContext<DamageEvent>)"
    Shield->>Shield: "伤害被吸收 -> context.MarkAsHandled()"
    Shield-->>Bus: "返回 (IsHandled = true)"
    Note over Bus,Hud: "提前终止传播，跳过 Hud"
    Bus-->>Combat: "同步返回"
```

## 局部轻量事件家族与 `EasyEvents` {#event-variants}

当事件属于单个对象实例，或者需要过滤、弱引用等专项能力时，可以直接选用以下具体类型（全部位于 `GFramework.Core.Events`）：

| 类型 | 核心能力 | 适用场景 |
| --- | --- | --- |
| `Event<T>` / `Event<T, TK>` | 极简强类型单/双参数本地事件，`Register` 返回 `IDisposable` 令牌，支持 `Trigger` 与 `GetListenerCount` | 单个实体或组件内部的轻量信号（例如单发武器开火、冷却完成） |
| `PriorityEvent<T>` | 复用与 `EventBus` 相同的优先级排序、无锁快照和 `EventPropagation` 规则 | 需要拦截链但仅限单个对象作用域的事件（例如单个面板的输入管线） |
| `FilterableEvent<T>` | 支持通过 `AddFilter(IEventFilter<T>)` 挂载条件过滤器与可选 `EventStatistics`（内置 `PredicateEventFilter<T>` 与 `SamplingEventFilter<T>`） | 需要按条件丢弃或按采样率降频的高频遥测与特效信号 |
| `WeakEvent<T>` | 对实例目标保持弱引用（`WeakReference`），目标被 GC 回收后自动清理；静态回调仍强持有直至手动退订；JIT 下缓存开放委托，NativeAOT 下自动回退 `CreateDelegate` | 无法保证短生命周期观察者总是显式退订的缓存/诊断通知（注意：仍推荐优先显式 `Dispose`） |
| `EasyEvents` | 线程安全的**实例级**强类型 `IEvent` 容器（`AddEvent<T>()`、`GetEvent<T>()`、`GetOrAddEvent<T>()`） | 把一组自定义 `IEvent` 类型归拢到一个显式持有的上下文对象里 |

```csharp
using System;
using GFramework.Core.Events;
using GFramework.Core.Events.Filters;

// 1. 按条件或采样率过滤高频特效信号
var sparkEvent = new FilterableEvent<int>();
sparkEvent.AddFilter(new PredicateEventFilter<int>(damage => damage < 10)); // 过滤小于 10 的刮痧伤害
using var sparkSub = sparkEvent.Register(damage => Console.WriteLine($"Spawn heavy spark ({damage})"));
sparkEvent.Trigger(5);   // 被过滤
sparkEvent.Trigger(42);  // 输出: Spawn heavy spark (42)

// 2. 实例级容器 EasyEvents（不再存在全局静态单例）
var roomEvents = new EasyEvents();
var onWaveStarted = roomEvents.GetOrAddEvent<WaveStartedEvent>();
using var waveSub = onWaveStarted.Register(wave => Console.WriteLine($"Wave {wave} started"));
onWaveStarted.Trigger(1);

public sealed class WaveStartedEvent : Event<int>;
```

::: warning v4.0 变更：移除了全局静态 `MGlobalEvents`
v4.0 已彻底移除隐藏的全局静态 `EasyEvents` 单例（`MGlobalEvents`），避免多局重开或并行单元测试之间相互污染状态。现在请统一通过 DI 注入实例级 `IEventBus`，或在你的会话对象上显式持有 `new EasyEvents()`。
:::

## 桥接集中状态 `Store<TState>` {#store-bridge}

如果你的部分老模块依赖 `IEventBus`，而新模块已经迁到了集中状态 `Store<TState>`（见 [集中状态管理](./state-management.md)），可以使用 `GFramework.Core.Extensions.StoreEventBusExtensions` 做渐进式桥接：

```csharp
using System;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Events;
using GFramework.Core.Extensions;
using GFramework.Core.StateManagement;

static IDisposable AttachStoreBridge(Store<int> scoreStore, IEventBus eventBus)
{
    // 返回 IDisposable 桥接句柄；事件严格在 Store 提交并释放内部锁之后发布。
    return scoreStore.BridgeToEventBus(
        eventBus,
        publishDispatches: true,
        publishStateChanges: true);
}
```

- `BridgeDispatchesToEventBus` 会在每次已提交的 `Dispatch` 后发布 `StoreDispatchedEvent<TState>`（即使该次分发未改变状态也会通知；被异常中止的未提交分发不会发布）。
- `BridgeStateChangesToEventBus` 复用 `Store` 自身的折叠语义，仅在状态实际变化时发布 `StoreStateChangedEvent<TState>`（批处理中只发布最终状态）。
- 两个桥接都在 `Store` 释放内部锁之后才触发 `EventBus.Publish`，因此事件监听器可以安全读取已提交状态甚至触发后续分发，不会造成死锁。

## 释放、线程与编译期防泄漏 {#ownership}

### 用 `SubscriptionScope` 管理整组订阅

每次 `Subscribe<T>` 和 `SubscribeWithContext<T>` 返回的 `IDisposable` 令牌内部通过 `Interlocked.Exchange` 保证**幂等退订**（重复 `Dispose()` 安全无副作用），且按注册身份精确移除（同一个委托注册两次也能各自独立退订）。

把视图或组件的所有令牌放进同一个 `SubscriptionScope`：

- `SubscriptionScope.Dispose()` 会在锁外按**注册逆序**依次退订所有令牌；哪怕某个令牌释放时抛错，剩余令牌仍会继续释放，最后聚合为 `AggregateException`。
- 在作用域已释放后再调用 `Add(token)` 会立即释放该 `token`，彻底堵住“异步回调迟到导致的新订阅泄漏”。
- 写单元测试或短生命周期探针时，可以用 `EventListenerScope<TEvent>` 监听单类事件并检查 `IsTriggered` / `EventData`，退出 `using` 块自动解绑。

### 编译期捕获遗漏退订（`GF_Life_002`）

安装 `GeWuYou.GFramework.Analyzers` 后，`SubscriptionAndPauseAnalyzer` 会通过 **`GF_Life_002`** 在编译期立刻标出被静默丢弃的 `IEventBus.Subscribe` / `SubscribeWithContext` 返回令牌：

```csharp
// GF_Life_002 警告：未保存订阅句柄，对象销毁后将造成泄漏！
events.Subscribe<int>(score => Console.WriteLine(score));

// 推荐做法：托管到视图或组件的 SubscriptionScope，在 Destroy() / _ExitTree() 中释放。
subscriptions.Add(events.Subscribe<int>(score => Console.WriteLine(score)));

// 仅当你明确确认该订阅与 EventBus 本身同寿命时，才显式弃元：
_ = events.Subscribe<int>(score => Console.WriteLine(score));
```

### 线程契约

通道锁仅保护增删订阅列表；`EventBus` **不会**串行化回调，也**不会**自动切回引擎主线程。回调永远在调用 `Publish<T>` 的线程上同步运行。如果后台线程或网络接收线程发布了事件，在 Godot 中修改任何节点属性前，务必先切回 Godot 主线程。

## `EventBus`、`CQRS` 与 `BindableProperty` 对比 {#comparison}

| 机制 | 执行方式 | 返回值 | 是否保留当前值 | 管道 / 优先级 | 适用场景 |
| --- | --- | --- | --- | --- | --- |
| **`IEventBus`** | 发布线程同步执行 | 无（`void`） | 否（瞬时事实） | 优先级 + `EventPropagation` | 跨子系统事实广播、输入拦截、护盾/伤害钩子 |
| **`ICqrsRuntime.SendAsync`** | 异步（`ValueTask<TResponse>`） | 单个 `TResponse` / `Unit` | 否 | `IPipelineBehavior<TRequest, TResponse>` | 需要返回值、DI 作用域或日志/追踪中间件的业务命令与查询 |
| **`ICqrsRuntime.PublishAsync`** | 异步（`ValueTask`） | 无（可等待全部完成） | 否 | `Sequential` / `ContinueOnException` / `TaskWhenAll` | 监听器需要执行异步 I/O 的多播通知 |
| **`IBindableProperty<T>`** | 赋值线程同步通知 | 无 | **是**（`Value`） | 注册时支持立即推送当前值 | HUD 持续观察的标量状态（血量、金币、设置值） |

## 核心 API 与契约 {#api-reference}

| API | 命名空间 | 职责 | 线程与所有权契约 |
| --- | --- | --- | --- |
| `IEventBus.Publish<T>(value, propagation)` | `GFramework.Core.Abstractions.Events` | 向精确类型 `T` 的当前快照同步发布 | 无锁读快照；在发布线程同步执行回调；异常直接上抛 |
| `IEventBus.Subscribe<T>` / `SubscribeWithContext<T>` | `GFramework.Core.Abstractions.Events` | 注册 `Action<T>` 或带 `MarkAsHandled()` 的 `Action<EventContext<T>>` | 返回幂等 `IDisposable` 令牌，受 `GF_Life_002` 检查 |
| `SubscriptionScope` / `EventListenerScope<TEvent>` | `GFramework.Core.Events` | 逆序批量退订作用域与单事件断言监听作用域 | `SubscriptionScope` 线程安全；已释放后再 `Add` 会立即释放传入令牌 |
| `Event<T>` / `PriorityEvent<T>` / `FilterableEvent<T>` / `WeakEvent<T>` | `GFramework.Core.Events` | 本地强类型、优先级、可过滤与弱引用同步事件 | 均返回 `IDisposable` 订阅句柄；`PriorityEvent`/`FilterableEvent`/`WeakEvent` 线程安全 |
| `EasyEvents` | `GFramework.Core.Events` | 实例级强类型 `IEvent` 容器 | 线程安全；v4.0 已移除静态 `MGlobalEvents` |
| `StoreEventBusExtensions` | `GFramework.Core.Extensions` | `BridgeToEventBus`、`BridgeDispatchesToEventBus`、`BridgeStateChangesToEventBus` | 返回 `IDisposable` 桥接句柄；严格在 Store 释放锁后发布 |

## 常见踩坑 {#pitfalls}

::: warning 忘记释放订阅令牌导致内存泄漏与“幽灵回调”
单例 `IEventBus` 持有的 lambda 闭包会强引用其中的 UI 视图或 Godot 节点。一旦场景切换时没有释放 `IDisposable` 令牌，旧界面不但不会被 GC 回收，下次发布事件时还会继续回调已脱离场景树的节点。务必把令牌收进 `SubscriptionScope`，在 `Destroy()` / `Dispose()` / `_ExitTree()` 中统一释放，并开启 `GF_Life_002` 编译期告警。
:::

::: warning 通道按精确类型 `typeof(T)` 匹配，不自动按基类多态分发
`EventBus` 使用 `typeof(T)` 查找通道。发布 `Publish(new CritDamageEvent())` **不会**触发 `Subscribe<DamageEvent>`，除非显式调用 `Publish<DamageEvent>(evt)`。
:::

::: warning 不要向 `IEventBus.Subscribe` 传入 `async void` 回调
`EventBus` 同步调用 `Action<T>`，既无法等待 `async void` 完成，也无法捕获它后续抛出的异常（会导致进程直接崩溃）。处理器需要 `await` 异步操作时，请改用 [CQRS 通知](./cqrs.md)。
:::

::: warning 不要用 `WeakEvent<T>` 掩盖正常的生命周期管理
`WeakEvent<T>` 只在 GC 真正发生后才清理死亡目标，且对捕获了外部状态的匿名闭包或静态方法有特定生命周期边界。对于有明确开关边界的界面和组件，显式使用 `IEventBus` + `SubscriptionScope` 永远更确定、更易排查。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"CQRS 请求、通知与流","description":"当处理器需要异步执行、返回结果或横切中间件管道时使用 ICqrsRuntime。","href":"/core/cqrs.html","badge":"消息通信"},
  {"title":"可绑定属性","description":"用 BindableProperty<T> 观察持续存在的标量状态，而非一次性事件。","href":"/core/property.html","badge":"状态"},
  {"title":"集中状态管理","description":"了解不可变 Store<TState> 以及与 EventBus 的渐进桥接方式。","href":"/core/state-management.html","badge":"状态"},
  {"title":"编译期分析器","description":"启用 GF_Life_002 在编译期捕获遗漏释放的事件订阅。","href":"/analyzers/index.html","badge":"诊断"}
]' />
