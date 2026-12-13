---
title: "集中状态"
description: "通过单向 action、纯函数 reducer、中间件、批处理、选择器与可选撤销/重做历史管理不可变状态树。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["Store<TState>", "IStore<TState>", "IReadonlyStore<TState>", "StoreBuilder<TState>", "IReducer<TState, TAction>", "IStoreMiddleware<TState>", "StoreSelection<TState, TSelected>"]
difficulty: "intermediate"
---

# 集中状态 {#overview}

`Store<TState>` 是基于不可变快照、强类型 action 与纯函数 reducer 的集中式单向状态容器。它定位于 `BindableProperty<T>` 之上的可选能力，适用于跨模块共享、需要确定性变更顺序、批处理折叠通知、局部视图选择或撤销/重做时间旅行的复杂状态树。

## 适用场景

当多个系统或视图共享耦合状态、需要原子提交并保持变更可追踪时，使用 `Store<TState>`；孤立的简单 UI 字段仍应留在[可绑定属性](./property.md)中。

| 场景 | 推荐方案 | 原因 |
| --- | --- | --- |
| 单个独立字段（如提示框显示状态） | `BindableProperty<T>` | 样板代码少，直接字段绑定 |
| 需同步更新的耦合字段（如生命、护盾、阵亡标记） | `Store<TState>` | 不可变快照保证原子更新，避免视图读到中间态 |
| 编辑器工具、撤销/重做或状态时间旅行 | `Store<TState>`（`WithHistoryCapacity`） | 内置 `Undo`、`Redo`、`TimeTravelTo` 与 `IStoreDiagnostics<TState>` |
| 跨切面审计日志或分发指标统计 | `Store<TState>`（`UseMiddleware`） | 在确定性分发管线中统一拦截 action |

## 分发管线

每次 `Dispatch` 都会经过串行门闩，保证并发调用不会交错提交半成品状态；同时状态读取与订阅管理仅持有极短的内部锁：

```mermaid
flowchart LR
    Action["Dispatch(action)"] --> Gate["串行分发门闩"]
    Gate --> MW["中间件链 (IStoreMiddleware)"]
    MW --> Red["匹配的 Reducer (IReducer)"]
    Red --> Cmp{"状态是否变化? (IEqualityComparer)"}
    Cmp -- "否" --> Done["仅更新诊断记录"]
    Cmp -- "是" --> Commit["提交快照并写入历史"]
    Commit --> Batch{"处于 RunInBatch 内?"}
    Batch -- "是" --> Defer["暂存最终快照"]
    Batch -- "否" --> Notify["通知订阅者与 StoreSelection"]
```

## 安装

安装 `GeWuYou.GFramework.Core`（支持 `net8.0`、`net9.0` 与 `net10.0`）：

```bash
dotnet add package GeWuYou.GFramework.Core
```

## 最小可运行示例

通过 `Store<TState>.CreateBuilder()` 集中配置 reducer、可选历史容量、action 匹配策略、自定义比较器与中间件，并使用 `GFramework.Core.Extensions` 中的 `Select` 或 `ToBindableProperty` 让视图只观察所需的状态片段：

```csharp
using System;
using GFramework.Core.Abstractions.Property;
using GFramework.Core.Abstractions.StateManagement;
using GFramework.Core.Extensions;
using GFramework.Core.StateManagement;

public sealed record PlayerUiState(int Health, int Shield, bool IsDefeated);
public sealed record ApplyDamage(int Amount);
public sealed record RestoreShield(int Amount);

public static class SharedStateDemo
{
    public static void Run()
    {
        IStore<PlayerUiState> store = Store<PlayerUiState>.CreateBuilder()
            .WithHistoryCapacity(16)
            .WithActionMatching(StoreActionMatchingMode.ExactTypeOnly)
            .AddReducer<ApplyDamage>((state, action) =>
            {
                var absorbed = Math.Min(state.Shield, action.Amount);
                var remainingDamage = action.Amount - absorbed;
                var nextHealth = Math.Max(0, state.Health - remainingDamage);
                return state with
                {
                    Shield = state.Shield - absorbed,
                    Health = nextHealth,
                    IsDefeated = nextHealth == 0,
                };
            })
            .AddReducer<RestoreShield>((state, action) =>
                state with { Shield = state.Shield + action.Amount })
            .Build(new PlayerUiState(Health: 100, Shield: 20, IsDefeated: false));

        // 将单个状态片段投影为 IReadonlyBindableProperty<T> 供 UI 绑定。
        IReadonlyBindableProperty<int> healthView = store.ToBindableProperty(s => s.Health);
        using var healthSub = healthView.RegisterWithInitValue(
            hp => Console.WriteLine($"HP: {hp}"));

        // 将多次分发合并为一次订阅者通知。
        store.RunInBatch(() =>
        {
            store.Dispatch(new RestoreShield(10));
            store.Dispatch(new ApplyDamage(45));
        }); // healthView 仅收到一次最终通知：HP: 85

        if (store.CanUndo)
        {
            store.Undo(); // 回退到上一个历史快照
        }
    }
}
```

对于模型中被高频读取的只读属性，若持有具体的 `Store<TState>` 实例，推荐使用 `store.GetOrCreateSelection("health", s => s.Health)`（或 `GetOrCreateBindableProperty`）复用缓存的 `StoreSelection<TState, TSelected>`，避免每次访问 getter 都重新分配选择对象。

## 核心 API 与契约

| API | 命名空间 | 职责 | 线程模型与所有权 |
| --- | --- | --- | --- |
| `Store<TState>` | `GFramework.Core.StateManagement` | 线程安全的状态容器，实现 `IStore<TState>` 与 `IStoreDiagnostics<TState>`。 | 分发门闩串行化 `Dispatch` 与历史跳转；监听器通知在内部锁外执行。 |
| `Store<TState>.CreateBuilder()` | `GFramework.Core.StateManagement` | 返回 `StoreBuilder<TState>`（`IStoreBuilder<TState>`），用于配置比较器、历史容量、匹配模式、reducer 与中间件。 | 默认匹配模式为 `StoreActionMatchingMode.ExactTypeOnly`；默认历史容量为 `0`（禁用）。 |
| `IReadonlyStore<out TState>` | `GFramework.Core.Abstractions.StateManagement` | 只读状态快照（`State`）、`Subscribe`、`SubscribeWithInitValue` 与 `UnSubscribe`。 | 调用方拥有 `Subscribe*` 返回的每个 `IDisposable`，必须在视图销毁时释放。 |
| `RunInBatch(Action)` | `GFramework.Core.Abstractions.StateManagement` | 立即提交批内每次分发/历史跳转，并将订阅通知折叠至最外层批处理结束后触发一次。 | 支持嵌套批处理；订阅者仅接收最终状态快照。 |
| `Undo()` / `Redo()` / `TimeTravelTo(int)` / `ClearHistory()` | `GFramework.Core.Abstractions.StateManagement` | 在 `historyCapacity > 0` 时导航历史快照。 | 未启用历史或超出边界时抛出 `InvalidOperationException`（索引越界抛出 `ArgumentOutOfRangeException`）。 |
| `StoreSelection<TState, TSelected>` | `GFramework.Core.StateManagement` | 将 `IReadonlyStore<TState>` 片段投影为 `IReadonlyBindableProperty<TSelected>`。 | 仅在存在至少一个活跃监听器时才连接底层 Store，最后一个监听器解绑后自动断开。 |
| `RegisterReducerHandle` / `RegisterMiddleware` | `GFramework.Core.StateManagement` | 动态注册 reducer 或中间件并返回注销用 `IDisposable`。 | 分发进行中调用注销不影响当前已抓取的快照，仅作用于后续分发。 |
| `BridgeToEventBus` | `GFramework.Core.Extensions` | 可选兼容桥接（`StoreEventBusExtensions`），向 `IEventBus` 发布 `StoreDispatchedEvent<TState>` 与 `StoreStateChangedEvent<TState>`。 | 返回 `IDisposable` 句柄，释放即可拆除桥接。 |

## 常见陷阱与最佳实践

::: warning 禁止重入分发
在 reducer 或中间件内部对同一个 `Store<TState>` 再次调用 `Dispatch`、`Undo`、`Redo`、`TimeTravelTo` 或 `ClearHistory` 会抛出 `InvalidOperationException`。请保持 reducer 为纯函数，把副作用和后续异步流程放在应用服务层中于当前分发完成后触发。
:::

::: warning 保持状态快照不可变
`Store<TState>` 通过 `IEqualityComparer<TState>`（默认 `EqualityComparer<TState>.Default`）判断状态是否变化。若原地修改引用对象并返回同一引用，Store 会认为状态未变化而跳过通知。请优先使用 C# `record` 与 `with` 表达式（或不可变集合）。
:::

::: warning 及时释放订阅句柄
`Subscribe`、`SubscribeWithInitValue` 与 `StoreSelection.Register*` 返回的订阅在释放前会保持强引用。视图关闭时务必释放句柄；若后台线程可能触发分发，请将原生 UI 刷新切回引擎主线程。
:::

::: tip 精确匹配与多态匹配
默认的 `StoreActionMatchingMode.ExactTypeOnly` 只匹配与 action 运行时具体类型完全一致的 reducer，执行顺序确定且开销最低。仅在明确需要复用基类或接口 action 层次时，再启用 `StoreActionMatchingMode.IncludeAssignableTypes`（执行优先级为：精确类型 → 最近基类 → 接口）。
:::

## 相关主题

- [可绑定属性](./property.md) — 适用于独立单字段的轻量观察。
- [通用扩展方法](./extensions.md) — `Select`、`ToBindableProperty` 与 `BridgeToEventBus` 辅助方法。
- [事件系统](./events.md) — 事件总线发布与订阅生命周期。
