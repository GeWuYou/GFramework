---
title: "异步状态机"
description: "按顺序编排同步与异步状态切换、分层状态（HFSM）、强类型切换载荷、可重入切换队列、显式自切换、守卫校验、有界回退历史、故障隔离与可取消的确定性停止清理。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["StateMachine", "IStateMachine", "IState", "IAsyncState", "IHierarchicalState", "IPayloadState", "IAsyncPayloadState", "StateBase", "AsyncStateBase", "StateChangedEvent"]
difficulty: "intermediate"
---

# 异步状态机 {#overview}

`StateMachine` 用于编排互斥的运行模式（如启动加载、标题菜单、对局进行、结算界面），其中离开或进入状态可能需要异步准备、父子分层生命周期、强类型切换载荷、守卫检查与有序清理。所有切换都严格串行执行，避免并发请求导致退出与进入钩子交错运行。

## 适用场景

当应用或游戏子系统需要在明确生命周期状态之间按顺序执行退出与进入逻辑时，使用 `StateMachine`。如果需求是依赖帧循环或计时器的跨帧流程，请使用[协程调度](./coroutine.md)；如果仅需管理不可变数据快照而无状态生命周期钩子，请使用[集中状态](./state-management.md)。

| 需求 | 推荐抽象 |
| --- | --- |
| 同步状态钩子（`OnEnter`、`OnExit`、`CanTransitionTo`） | `IState` / `StateBase` |
| 异步资源准备、场景切换或可取消守卫检查 | `IAsyncState` / `AsyncStateBase` |
| 支持最小公共祖先（LCA）进出语义的父子分层状态 | `IHierarchicalState` |
| 零反射、NativeAOT 安全的强类型切换载荷 | `IPayloadState<in TPayload>` / `IAsyncPayloadState<in TPayload>` |
| 在 `StopAsync` 时按逆序执行业务清理 | 在状态上实现 `IAsyncDestroyable` 或 `IDestroyable` |

## 安装

安装 `GeWuYou.GFramework.Core`（支持 `net8.0`、`net9.0` 与 `net10.0`）：

```bash
dotnet add package GeWuYou.GFramework.Core
```

## 切换 {#transitions}

在发起首次切换之前注册所有具体状态类型；首次有效切换或 `StopAsync` 会校验分层拓扑并冻结注册表。每次切换通过内部信号量（`SemaphoreSlim(1, 1)`）串行化执行，并保留调用方的 `SynchronizationContext`。

```mermaid
stateDiagram-v2
    [*] --> Configuring: "new StateMachine()"
    Configuring --> Ready: "Register(state) / Unregister<T>()"
    Ready --> GuardCheck: "ChangeToAsync<T>() / GoBackAsync() / ProcessQueuedTransitionsAsync()"
    GuardCheck --> Ready: "守卫返回 false 或令牌已取消（不进入故障）"
    GuardCheck --> Faulted: "守卫抛出非取消异常"
    GuardCheck --> ExitingOld: "守卫返回 true"
    ExitingOld --> Faulted: "OnExit / OnExitAsync 抛出异常"
    ExitingOld --> EnteringNew: "按 LCA 退出并自顶向下进入，登记已启动状态"
    EnteringNew --> Faulted: "OnEnter / OnEnterAsync 抛出异常或取消"
    EnteringNew --> DrainQueue: "提交历史并通知 StateChanged"
    DrainQueue --> Ready: "按 FIFO 排空排队切换"
    Ready --> Stopping: "StopAsync(ct) / DisposeAsync()"
    Faulted --> Stopping: "StopAsync(ct) / DisposeAsync()"
    Stopping --> Stopped: "由内而外退出活动层级 + 逆序销毁已启动状态"
    Stopped --> [*]
```

`StateMachine` 保证的核心切换语义：

- **同态与显式自切换**：默认（`allowSelfTransition: false`）下，切换到当前已激活状态直接返回 `false`，不修改 `Current` 或历史记录。显式传入 `allowSelfTransition: true` 时，会先校验退出守卫，再对活动叶子状态依次执行 `OnExit` / `OnExitAsync` 与 `OnEnter` / `OnEnterAsync`（或载荷进入），不重复压入历史栈，并触发 `StateChanged`。
- **取消与故障边界**：
  - 若 `CancellationToken` 在**退出旧状态之前**被取消（包括等待串行门闩期间、`CanTransitionToAsync` 内或排队切换之间），会抛出 `OperationCanceledException`，且**不会**污染状态机（`Fault` 保持为 `null`）。
  - 一旦进入 `OnExit` / `OnExitAsync` 阶段，任何抛出的异常（包括退出或进入阶段的取消）都会将首个异常写入 `Fault`、清空待执行队列，使状态机进入终态故障模式，之后仅允许执行 `StopAsync` / `DisposeAsync`。
- **部分进入清理追踪**：每个即将进入的状态会在调用 `OnEnter` / `OnEnterAsync` 之前加入 `ActiveStateHierarchy` 与已启动列表，确保即使中途失败，`StopAsync` 仍会对其及已进入的父状态执行清理。
- **有界历史与回退**：`maxHistorySize` 限制保留的历史条目上限（`0` 表示禁用历史）。`GoBackAsync` 同样经过守卫、退出与进入流程，仅在切换成功后才弹出历史栈顶。

## 分层状态（HFSM）{#hierarchy}

实现 `IHierarchicalState` 并在 `ParentStateType` 中返回已注册父状态的 `Type`，即可在完全兼容扁平状态的前提下构建父子分层状态树：

- **最小公共祖先（LCA）进出顺序**：
  - 同一父状态下的兄弟切换（`CombatRoot/CombatIdle` -> `CombatRoot/CombatAttack`）仅退出 `CombatIdle` 并进入 `CombatAttack`，**不会**退出或重入 `CombatRoot`。
  - 跨分支切换（`CombatRoot/CombatIdle` -> `MenuRoot/MenuSettings`）按由内而外退出旧分支（`CombatIdle` -> `CombatRoot`），再按由外而内进入新分支（`MenuRoot` -> `MenuSettings`）。
  - 分层叶子自切换（对 `CombatRoot/CombatIdle` 传入 `allowSelfTransition: true`）仅退出并重入叶子 `CombatIdle`，保持 `CombatRoot` 处于激活态。
- **活动层级查询**：通过 `ActiveStateHierarchy` 获取自根到叶子的活动状态快照，或通过 `IsInState<TState>()` / `IsInState(Type)` 检查某个具体状态是否为当前状态或其任意激活祖先。
- **拓扑校验**：`Register` 会立即拒绝自指父状态与非 `IState` 父类型；多节点循环依赖与缺失父状态会在冻结或进入故障前抛出 `InvalidOperationException`。

## 强类型切换载荷 {#payloads}

在目标状态上实现 `IPayloadState<in TPayload>`（同步）或 `IAsyncPayloadState<in TPayload>`（异步，两者并存时优先调用异步），并通过 `ChangeToAsync<TState, TPayload>(payload, allowSelfTransition, cancellationToken)` 发起切换：

- 载荷分发完全依赖编译期泛型类型检查，**零反射**，全面兼容 NativeAOT 与裁剪（`IsAotCompatible=true`）。
- 逆变 `in TPayload` 支持将派生载荷安全传递给接收基类载荷的状态。
- 当目标状态不支持所传载荷类型时，会在退出旧状态之前抛出 `InvalidOperationException`，且不会污染 `Fault`。
- 携带载荷进入分层叶子状态时，新进入的祖先状态执行常规 `OnEnter` / `OnEnterAsync`，叶子目标接收强类型载荷。

## 安全可重入切换队列 {#queued-transitions}

在状态回调内部直接调用 `ChangeToAsync`、`GoBackAsync`、`CanChangeToAsync`、`ClearHistory`、`ProcessQueuedTransitionsAsync` 或 `StopAsync` 会抛出 `InvalidOperationException` 以避免死锁。若需在 `OnEnter*`、`OnExit*`、`CanTransitionTo*` 或 `StateChanged` 观察者中安全安排后续切换，请使用：

- `QueueTransition<TState>(bool allowSelfTransition = false)`
- `QueueTransition<TState, TPayload>(TPayload payload, bool allowSelfTransition = false)`
- `QueueTransition(Type targetStateType, bool allowSelfTransition = false)`

排队请求严格按 FIFO 顺序执行：

- 在切换进行中入队的请求，会在当前切换提交历史并通知观察者后自动依次排空。
- 在空闲状态下入队的请求不会启动火并忘（fire-and-forget）后台任务；调用并等待 `ProcessQueuedTransitionsAsync(cancellationToken)` 即可确定性执行并返回成功切换的次数。
- `maxQueuedTransitionDepth`（默认 `StateMachine.DefaultMaxQueuedTransitionDepth = 32`）防止无限乒乓循环：超过上限时自动清空失控队列并抛出 `InvalidOperationException`。

## 最小可运行示例

在注册前通过构造函数注入依赖，同一状态机可混合注册扁平、分层、载荷、同步（`StateBase`）与异步（`AsyncStateBase`）状态：

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Abstractions.State;
using GFramework.Core.State;

public sealed record StagePayload(string StageId, int Difficulty);

public sealed class MatchRootState : StateBase
{
    public override void OnEnter(IState? from) => Console.WriteLine("Entered MatchRoot");
    public override void OnExit(IState? to) => Console.WriteLine("Exited MatchRoot");
}

public sealed class StageLoadingState(StateMachine machine)
    : AsyncStateBase, IHierarchicalState, IAsyncPayloadState<StagePayload>
{
    public Type? ParentStateType => typeof(MatchRootState);

    public override async Task OnEnterAsync(IState? from, CancellationToken cancellationToken = default)
        => await Task.CompletedTask;

    public async Task OnEnterAsync(
        IState? from,
        StagePayload payload,
        CancellationToken cancellationToken = default)
    {
        await Task.Delay(50, cancellationToken);
        Console.WriteLine($"Loaded {payload.StageId} (difficulty {payload.Difficulty})");
        // 在回调内安全排队后续切换，避免直接重入 ChangeToAsync。
        machine.QueueTransition<StageActiveState>();
    }
}

public sealed class StageActiveState : StateBase, IHierarchicalState, IDestroyable
{
    public Type? ParentStateType => typeof(MatchRootState);

    public override void OnEnter(IState? from) => Console.WriteLine("Entered StageActive");
    public override void OnExit(IState? to) => Console.WriteLine("Exited StageActive");
    public void Destroy() => Console.WriteLine("Cleaned up StageActive");
}

public static class StateMachineDemo
{
    public static async Task RunAsync(CancellationToken cancellationToken = default)
    {
        await using var machine = new StateMachine(maxHistorySize: 10);
        machine.Register(new MatchRootState())
            .Register(new StageLoadingState(machine))
            .Register(new StageActiveState());

        // 进入 MatchRoot -> StageLoading(payload)，随后自动排空切换至 StageActive，
        // 期间基于 LCA 保持 MatchRoot 激活。
        await machine.ChangeToAsync<StageLoadingState, StagePayload>(
            new StagePayload("arena-01", 2),
            cancellationToken: cancellationToken);

        Console.WriteLine($"In MatchRoot: {machine.IsInState<MatchRootState>()}");

        // 显式自切换仅重入 StageActive，不会退出 MatchRoot。
        await machine.ChangeToAsync<StageActiveState>(allowSelfTransition: true, cancellationToken);

        // 按由内而外顺序退出 StageActive -> MatchRoot，并逆序销毁已启动状态。
        await machine.StopAsync(cancellationToken);
    }
}
```

## 故障与停止 {#shutdown}

当状态回调在切换期间抛出异常时，可通过 `machine.Fault` 读取首个捕获的异常。进入故障状态后，所有后续切换、守卫查询、入队与历史清理都会抛出 `InvalidOperationException`，调用方应等待 `StopAsync()` 清理完毕后再创建替代实例。

调用 `StopAsync(CancellationToken)`（`DisposeAsync()` 与 `DestroyAsync()` 调用 `StopAsync(CancellationToken.None)` 并共享同一个终结 `Task`）会依次完成：

1. 若 `cancellationToken` 在调用时已取消，立即返回已取消的 `ValueTask`，不会提前停止状态机。
2. 冻结状态机并等待当前正在执行的切换结束；若在等待期间取消，当前调用方会收到 `OperationCanceledException`，而共享的终结清理会在进行中的切换结束后继续安全完成。
3. 按**由内而外（叶子到根）**顺序以 `to: null` 和 `CancellationToken.None` 退出 `ActiveStateHierarchy` 中的所有状态（终结清理不会被取消）。
4. 按**逆序**遍历每一个曾经开始进入的状态，调用 `IAsyncDestroyable.DestroyAsync()`（优先）或 `IDestroyable.Destroy()`。
5. 清空 `Current`、`ActiveStateHierarchy`、历史记录、状态注册表、待执行队列与 `StateChanged` 订阅者；若任何清理步骤抛出异常，所有错误会汇总为 `AggregateException`。

已注册的状态实例属于**借用对象**：`StateMachine` 只执行业务清理钩子（`OnExit*` 与 `Destroy*`），绝不自动释放状态对象的 `IDisposable` / `IAsyncDisposable` 资源，底层资源释放仍归创建者或 DI 容器所有。

## 核心 API 与契约

| API | 命名空间 | 职责 | 线程模型与所有权 |
| --- | --- | --- | --- |
| `StateMachine(int maxHistorySize = 10, ILogger? observerLogger = null, int maxQueuedTransitionDepth = 32)` | `GFramework.Core.State` | 实现 `IStateMachine` 与 `IAsyncDestroyable` 的独立串行状态机。 | 使用 `SemaphoreSlim` 串行化操作；保留调用方 `SynchronizationContext`；隔离 `StateChanged` 观察者异常。 |
| `Register(IState)` / `Unregister<T>()` | `GFramework.Core.Abstractions.State` | 在首次切换前注册或移除唯一的具体状态类型。 | 立即拒绝自指父状态与非 `IState` 父类型；冻结后修改或重复注册抛出 `InvalidOperationException`。 |
| `ActiveStateHierarchy` / `IsInState<TState>()` / `IsInState(Type)` | `GFramework.Core.Abstractions.State` | 查询自根到叶子的活动状态层级与祖先归属。 | 锁保护下返回快照；按具体状态类型精确匹配。 |
| `ChangeToAsync<T>(bool allowSelfTransition, CancellationToken)` | `GFramework.Core.Abstractions.State` | 依次执行分层守卫、LCA 进出、提交历史、`StateChanged` 通知与 FIFO 队列排空。 | `allowSelfTransition` 默认为 `false`；回调内直接重入抛出 `InvalidOperationException`。 |
| `ChangeToAsync<TState, TPayload>(TPayload, bool allowSelfTransition = false, CancellationToken)` | `GFramework.Core.Abstractions.State` | 零反射进入实现 `IAsyncPayloadState<TPayload>` 或 `IPayloadState<TPayload>` 的目标状态。 | 在退出旧状态前校验载荷兼容性；完全兼容 NativeAOT。 |
| `CanChangeToAsync<T>(bool allowSelfTransition, CancellationToken)` | `GFramework.Core.Abstractions.State` | 校验注册状态、自切换开关与待退出层级守卫，不修改当前状态。 | 与切换操作串行；守卫被取消不会污染状态机。 |
| `QueueTransition<TState>(...)` / `QueueTransition<TState, TPayload>(...)` / `QueueTransition(Type, ...)` / `ProcessQueuedTransitionsAsync(CancellationToken)` | `GFramework.Core.Abstractions.State` | 安全可重入 FIFO 切换队列与空闲显式排空入口。 | 可在状态回调与 `StateChanged` 内安全调用；受 `maxQueuedTransitionDepth` 死循环守卫保护。 |
| `GoBackAsync(CancellationToken)` / `GetStateHistory()` / `ClearHistory()` | `GFramework.Core.Abstractions.State` | 导航或查看有界成功历史（按最近优先顺序）。 | 切换进行中或回调内调用 `ClearHistory()` 会抛出异常。 |
| `StopAsync(CancellationToken)` / `DisposeAsync()` | `GFramework.Core.Abstractions.State` | 幂等终结停机、由内而外退出活动层级并逆序清理所有已启动状态。 | 尊重预取消与等待取消；无取消参数的 `StopAsync()` 与 `DisposeAsync()` 共享同一终结 `Task`。 |

## 常见陷阱与最佳实践

::: warning 在状态回调内使用 `QueueTransition` 替代直接重入
在 `OnEnter*`、`OnExit*` 或 `CanTransitionTo*` 内直接调用 `ChangeToAsync`、`GoBackAsync`、`CanChangeToAsync`、`ClearHistory`、`ProcessQueuedTransitionsAsync` 或 `StopAsync` 会立即抛出 `InvalidOperationException`（避免死锁）。请在回调内调用 `QueueTransition` 安全排队后续切换。
:::

::: warning 引擎线程亲和性
`StateMachine` 在异步等待点保留调用方的 `SynchronizationContext`（`ConfigureAwait(true)`）。涉及引擎节点或原生 UI 的切换应从引擎主线程发起，以保证后续回调回到主线程执行。
:::

::: tip `AsyncStateBase` 需通过异步入口运行
直接调用 `AsyncStateBase` 的同步 `IState` 显式接口成员会抛出 `NotSupportedException`。通过 `StateMachine` 运行时，框架会自动优先调用 `IAsyncState` 与 `IAsyncPayloadState<TPayload>` 异步方法。
:::

## 相关主题

- [异步状态机教程](../tutorials/state-machine-tutorial.md) — 面向游戏流程的完整状态机实战演练。
- [协程调度](./coroutine.md) — 基于宿主帧循环的定时与条件等待流程。
- [暂停请求](./pause.md) — 与状态切换解耦的菜单与过场暂停管理。
