---
title: "异步状态机"
description: "按顺序编排同步与异步状态切换、守卫校验、有界回退历史、故障隔离与确定性停止清理。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["StateMachine", "IStateMachine", "IState", "IAsyncState", "StateBase", "AsyncStateBase", "StateChangedEvent"]
difficulty: "intermediate"
---

# 异步状态机 {#overview}

`StateMachine` 用于编排互斥的运行模式（如启动加载、标题菜单、对局进行、结算界面），其中离开或进入状态可能需要异步准备、守卫检查与有序清理。所有切换都严格串行执行，避免并发请求导致退出与进入钩子交错运行。

## 适用场景

当应用或游戏子系统需要在明确生命周期状态之间按顺序执行退出与进入逻辑时，使用 `StateMachine`。如果需求是依赖帧循环或计时器的跨帧流程，请使用[协程调度](./coroutine.md)；如果仅需管理不可变数据快照而无状态生命周期钩子，请使用[集中状态](./state-management.md)。

| 需求 | 推荐抽象 |
| --- | --- |
| 同步状态钩子（`OnEnter`、`OnExit`、`CanTransitionTo`） | `IState` / `StateBase` |
| 异步资源准备、场景切换或可取消守卫检查 | `IAsyncState` / `AsyncStateBase` |
| 在 `StopAsync` 时按逆序执行业务清理 | 在状态上实现 `IAsyncDestroyable` 或 `IDestroyable` |

## 安装

安装 `GeWuYou.GFramework.Core`（支持 `net8.0`、`net9.0` 与 `net10.0`）：

```bash
dotnet add package GeWuYou.GFramework.Core
```

## 切换 {#transitions}

在发起首次切换之前注册所有具体状态类型；首次调用 `ChangeToAsync`、`GoBackAsync` 或 `StopAsync` 会冻结注册表。每次切换通过内部信号量（`SemaphoreSlim(1, 1)`）串行化执行，并保留调用方的 `SynchronizationContext`。

```mermaid
stateDiagram-v2
    [*] --> Configuring: "new StateMachine()"
    Configuring --> Ready: "Register(state) / Unregister<T>()"
    Ready --> GuardCheck: "ChangeToAsync<T>() 或 GoBackAsync()"
    GuardCheck --> Ready: "守卫返回 false 或令牌已取消（不进入故障）"
    GuardCheck --> Faulted: "守卫抛出非取消异常"
    GuardCheck --> ExitingOld: "守卫返回 true"
    ExitingOld --> Faulted: "OnExit / OnExitAsync 抛出异常"
    ExitingOld --> EnteringNew: "更新 Current 并登记已启动状态"
    EnteringNew --> Faulted: "OnEnter / OnEnterAsync 抛出异常或取消"
    EnteringNew --> Ready: "提交历史并通知 StateChanged"
    Ready --> Stopping: "StopAsync() / DisposeAsync()"
    Faulted --> Stopping: "StopAsync() / DisposeAsync()"
    Stopping --> Stopped: "退出 Current(null) + 逆序销毁已启动状态"
    Stopped --> [*]
```

`StateMachine` 保证的核心切换语义：

- **同态与守卫拒绝**：切换到当前已激活状态，或 `CanTransitionTo` / `CanTransitionToAsync` 返回 `false` 时，直接返回 `false`，不会修改 `Current` 或历史记录。
- **取消与故障边界**：
  - 若 `CancellationToken` 在**退出旧状态之前**被取消（包括等待串行门闩期间或 `CanTransitionToAsync` 内），会抛出 `OperationCanceledException`，且**不会**污染状态机（`Fault` 保持为 `null`）。
  - 一旦进入 `OnExit` / `OnExitAsync` 阶段，任何抛出的异常（包括退出或进入阶段的取消）都会将首个异常写入 `Fault`，使状态机进入终态故障模式，之后仅允许执行 `StopAsync` / `DisposeAsync`。
- **部分进入清理追踪**：在调用 `OnEnter` / `OnEnterAsync` 之前，状态机会先更新 `Current` 并将目标状态加入已启动列表，确保即使状态在申请资源中途失败，`StopAsync` 仍会对其执行清理。
- **有界历史与回退**：`maxHistorySize` 限制保留的历史条目上限（`0` 表示禁用历史）。`GoBackAsync` 同样经过守卫、退出与进入流程，仅在切换成功后才弹出历史栈顶。

## 最小可运行示例

在注册前通过构造函数向状态注入依赖，同一状态机可以混合注册同步状态（`StateBase`）与异步状态（`AsyncStateBase`）：

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Abstractions.State;
using GFramework.Core.State;

public sealed class MenuState : StateBase
{
    public override void OnEnter(IState? from) => Console.WriteLine("Entered Menu");
    public override void OnExit(IState? to) => Console.WriteLine("Exited Menu");
}

public sealed class PlayingState : AsyncStateBase, IAsyncDestroyable
{
    private bool _matchDirty;

    public override async Task OnEnterAsync(IState? from, CancellationToken cancellationToken = default)
    {
        await Task.Delay(50, cancellationToken);
        _matchDirty = true;
        Console.WriteLine("Entered Playing");
    }

    public override Task<bool> CanTransitionToAsync(IState target, CancellationToken cancellationToken = default)
        => Task.FromResult(true);

    public override Task OnExitAsync(IState? to, CancellationToken cancellationToken = default)
    {
        Console.WriteLine(to is null ? "Terminal Playing exit" : $"Leaving Playing for {to.GetType().Name}");
        return Task.CompletedTask;
    }

    public ValueTask DestroyAsync()
    {
        _matchDirty = false;
        Console.WriteLine("Cleaned up Playing business state");
        return ValueTask.CompletedTask;
    }
}

public static class StateMachineDemo
{
    public static async Task RunAsync()
    {
        await using var machine = new StateMachine(maxHistorySize: 10);
        machine.Register(new MenuState()).Register(new PlayingState());
        machine.StateChanged += (_, e) =>
            Console.WriteLine($"{e.OldState?.GetType().Name ?? "None"} -> {e.NewState?.GetType().Name ?? "None"}");

        await machine.ChangeToAsync<MenuState>();
        if (await machine.CanChangeToAsync<PlayingState>())
        {
            await machine.ChangeToAsync<PlayingState>();
        }

        // 通过相同的守卫、退出、进入与通知管线返回 MenuState。
        await machine.GoBackAsync();

        // 显式停止（await using 结束时也会调用 DisposeAsync -> StopAsync）。
        await machine.StopAsync();
    }
}
```

## 故障与停止 {#shutdown}

当状态回调在切换期间抛出异常时，可通过 `machine.Fault` 读取首个捕获的异常。进入故障状态后，所有后续 `ChangeToAsync`、`CanChangeToAsync`、`GoBackAsync` 与 `ClearHistory` 都会抛出 `InvalidOperationException`，调用方应等待 `StopAsync()` 清理完毕后再创建替代实例。

调用 `StopAsync()`（`DisposeAsync()` 与 `DestroyAsync()` 共享同一个终结任务）会依次完成：

1. 冻结状态机并等待当前正在执行的切换结束。
2. 以 `to: null` 和 `CancellationToken.None` 退出 `Current`（终结清理不会被取消）。
3. 按**逆序**遍历每一个曾经开始进入的状态，调用 `IAsyncDestroyable.DestroyAsync()`（优先）或 `IDestroyable.Destroy()`。
4. 清空 `Current`、历史记录、状态注册表与 `StateChanged` 订阅者；若任何清理步骤抛出异常，所有错误会汇总为 `AggregateException`。

已注册的状态实例属于**借用对象**：`StateMachine` 只执行业务清理钩子（`OnExit*` 与 `Destroy*`），绝不自动释放状态对象的 `IDisposable` / `IAsyncDisposable` 资源，底层资源释放仍归创建者或 DI 容器所有。

## 核心 API 与契约

| API | 命名空间 | 职责 | 线程模型与所有权 |
| --- | --- | --- | --- |
| `StateMachine(int maxHistorySize = 10, ILogger? observerLogger = null)` | `GFramework.Core.State` | 实现 `IStateMachine` 与 `IAsyncDestroyable` 的独立串行状态机。 | 使用 `SemaphoreSlim` 串行化操作；保留调用方 `SynchronizationContext`；隔离 `StateChanged` 观察者异常。 |
| `Register(IState)` / `Unregister<T>()` | `GFramework.Core.Abstractions.State` | 在首次切换前注册或移除唯一的具体状态类型。 | 冻结后修改或重复注册同具体类型均抛出 `InvalidOperationException`。 |
| `ChangeToAsync<T>(CancellationToken)` | `GFramework.Core.Abstractions.State` | 依次执行守卫、退出、进入、提交历史与 `StateChanged` 通知。 | 状态回调内重入调用会直接抛出 `InvalidOperationException`。 |
| `CanChangeToAsync<T>(CancellationToken)` | `GFramework.Core.Abstractions.State` | 校验注册状态、非同态与退出守卫，不修改当前状态。 | 与切换操作串行；守卫被取消不会污染状态机。 |
| `GoBackAsync(CancellationToken)` / `GetStateHistory()` / `ClearHistory()` | `GFramework.Core.Abstractions.State` | 导航或查看有界成功历史（按最近优先顺序）。 | 切换进行中或回调内调用 `ClearHistory()` 会抛出异常。 |
| `StopAsync()` / `DisposeAsync()` | `GFramework.Core.Abstractions.State` | 幂等终结停机并逆序清理所有已启动状态。 | 重复调用等待同一个终结任务；清理失败时抛出 `AggregateException`。 |

## 常见陷阱与最佳实践

::: warning 禁止在状态回调内重入状态机
在 `OnEnter*`、`OnExit*` 或 `CanTransitionTo*` 内调用 `ChangeToAsync`、`GoBackAsync`、`CanChangeToAsync`、`ClearHistory` 或 `StopAsync` 会立即抛出 `InvalidOperationException`（避免死锁）。请将后续切换放到状态回调之外发起。
:::

::: warning 引擎线程亲和性
`StateMachine` 在异步等待点保留调用方的 `SynchronizationContext`（`ConfigureAwait(true)`）。涉及 Godot 节点或原生 UI 的切换应从引擎主线程发起，以保证后续回调回到主线程执行。
:::

::: tip `AsyncStateBase` 需通过异步入口运行
直接调用 `AsyncStateBase` 的同步 `IState` 显式接口成员会抛出 `NotSupportedException`。通过 `StateMachine` 运行时，框架会自动优先调用 `IAsyncState` 异步方法。
:::

## 相关主题

- [异步状态机教程](../tutorials/state-machine-tutorial.md) — 面向游戏流程的完整状态机实战演练。
- [协程调度](./coroutine.md) — 基于宿主帧循环的定时与条件等待流程。
- [暂停请求](./pause.md) — 与状态切换解耦的菜单与过场暂停管理。
