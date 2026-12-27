---
title: "异步状态机（HFSM）"
description: "用 StateMachine 串行编排同步与异步模式切换，掌握 v4.0 分层状态（HFSM）、零反射强类型载荷、安全可重入 QueueTransition、显式自切换与可取消的 StopAsync。"
doc_type: "manual"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["StateMachine", "IStateMachine", "IState", "IAsyncState", "IHierarchicalState", "IPayloadState<TPayload>", "IAsyncPayloadState<TPayload>", "StateBase", "AsyncStateBase", "StateChangedEvent"]
difficulty: "intermediate"
---

# 异步状态机（HFSM） {#overview}

几乎所有中型以上的游戏都会在“模式切换”上栽跟头：玩家在关卡加载到一半时连续点了两次“返回主菜单”，导致两个异步切换协程交错执行，把场景和音频彻底搅乱；或者你在 `OnEnter` 里刚检查完条件就顺手调了一次 `ChangeToAsync`，当场把自己锁死在信号量上；又或者战斗里拆出了“准备—出招—结算”三个子状态，每次切换却不得不把共享的战斗 HUD 和 BGM 拆掉重建一遍。

`StateMachine`（`GFramework.Core.State.StateMachine`）用串行门闩把所有状态切换排成一条确定性的单行道，并在 v4.0 补齐了真实游戏最常用的四件套：**最小公共祖先（LCA）分层状态机（HFSM）**、**零反射强类型切换载荷**、**回调内安全可重入的 `QueueTransition` 队列**，以及**显式自切换与可取消的停机清理**。

## 何时使用与何时不用 {#when-to-use}

先确认你的问题是不是“互斥生命周期模式”：

- **适合使用 `StateMachine` 的场景**：
  - 游戏大流程（启动加载 → 标题菜单 → 关卡加载 → 对局进行 → 结算界面），离开和进入涉及异步资源准备、守卫拦截与确定性清理。
  - 具有共享父生命周期的嵌套子模式（例如 `MatchRoot` 下挂 `StageLoading`、`StageActive`、`StagePause`，兄弟切换期间 `MatchRoot` 保持激活）。
  - 进入目标状态时必须携带强类型启动参数（例如把关卡 ID、难度或对手配置直接传给加载状态，而不是塞进共享可变字段里）。
- **不适合使用 `StateMachine` 的场景**：
  - 依赖每帧倒计时或动画等待的时序脚本：改用 [协程调度](./coroutine.md)。
  - 只需保存不可变状态快照、没有进入/退出副作用：改用 [集中状态管理](./state-management.md)。
  - 只有开/关两个布尔值的简单开关：一个 `bool` 或 `BindableProperty<bool>` 就够了。

| 需求 | 推荐基类 / 接口 |
| --- | --- |
| 同步进入、退出与守卫检查 | `IState` / `StateBase` |
| 异步资源加载、场景切换或可取消守卫 | `IAsyncState` / `AsyncStateBase` |
| 支持最小公共祖先（LCA）进出的父子分层状态 | `IHierarchicalState` |
| 零反射、NativeAOT 安全的强类型进入载荷 | `IPayloadState<in TPayload>` / `IAsyncPayloadState<in TPayload>` |
| 在 `StopAsync` 时按逆序执行业务收尾 | 在状态上同时实现 `IAsyncDestroyable` 或 `IDestroyable` |

## 安装 {#install}

安装 `GeWuYou.GFramework.Core`（支持 `net8.0`、`net9.0`、`net10.0`）：

```bash
dotnet add package GeWuYou.GFramework.Core
```

## 串行切换、守卫与自切换 {#transitions}

在发起第一次切换前，通过 `Register(state)` 把所有具体状态类型注册进 `StateMachine`。第一次有效切换或调用 `StopAsync` 时，状态机会校验整个分层拓扑并冻结注册表。所有切换都由内部 `SemaphoreSlim(1, 1)` 串行化，并保留调用方的 `SynchronizationContext`。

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

理解这四条切换契约，就能避开绝大多数边界问题：

- **默认幂等与 opt-in 显式自切换（`allowSelfTransition`）**：默认情况下（`allowSelfTransition: false`），切换到当前已经激活的状态会直接返回 `false`，不触发退出/进入也不写历史。当你需要“重新进入同一关或刷新同一战斗阶段”时，显式传入 `allowSelfTransition: true`：状态机会先跑退出守卫，再对当前叶子状态依次执行 `OnExit*` 与 `OnEnter*`（支持新载荷），不重复压入历史栈，并触发 `StateChanged`。
- **取消与故障的清晰分界**：
  - 只要 `CancellationToken` 在**退出旧状态之前**触发（等信号量、跑异步守卫 `CanTransitionToAsync` 或排队切换间隙），状态机抛出 `OperationCanceledException` 但保持健康（`Fault == null`），可继续正常切换。
  - 一旦进入 `OnExit*` 或 `OnEnter*`，任何抛出的异常（包括中途取消）都会把首个异常记入 `Fault`、清空待执行队列并把状态机锁定在故障态——之后只允许调用 `StopAsync` / `DisposeAsync` 做收尾。
- **部分进入依然受清理保护**：每个目标状态会在调用 `OnEnter*` 之前登记进 `ActiveStateHierarchy` 与已启动列表，保证哪怕进入中途失败，`StopAsync` 仍会为它及已进入的父状态执行退出与销毁。
- **有界回退历史**：通过构造参数 `maxHistorySize` 限制历史深度（`0` 表示禁用）。`GoBackAsync` 同样经过守卫与完整退出/进入流程，只在切换真正成功后才弹出历史栈顶。

## 分层状态（HFSM）{#hierarchy}

在子状态上实现 `IHierarchicalState`，让 `ParentStateType` 返回已注册父状态的 `Type`，即可在完全兼容扁平状态的同时组建父子状态树：

- **最小公共祖先（LCA）进出顺序**：
  - **兄弟切换**（`MatchRoot/StageLoading` → `MatchRoot/StageActive`）：只退出 `StageLoading`、进入 `StageActive`，公共祖先 `MatchRoot` 保持激活，战斗 HUD 与 BGM 不会抖动重建。
  - **跨分支切换**（`MatchRoot/StageActive` → `MenuRoot/MenuSettings`）：按由内而外退出旧分支（`StageActive` → `MatchRoot`），再按由外而内进入新分支（`MenuRoot` → `MenuSettings`）。
  - **分层叶子自切换**（对 `MatchRoot/StageActive` 传 `allowSelfTransition: true`）：只重入叶子 `StageActive`，父状态 `MatchRoot` 丝毫不受打扰。
- **实时层级查询**：`ActiveStateHierarchy` 返回自根到叶子的活动状态快照；`IsInState<TState>()` / `IsInState(Type)` 可判断某个具体状态是否为当前叶子或其任意激活祖先（例如判断当前是否正处于 `MatchRoot` 对局内）。
- **拓扑防错**：`Register` 会立刻拒绝自指父状态与非 `IState` 父类型；多节点环形父链或缺失父状态会在冻结前抛出 `InvalidOperationException`。

## 强类型切换载荷 {#payloads}

不要再为了把“下一关配置”传给加载状态而去写共享全局字段了。让目标状态实现 `IPayloadState<in TPayload>`（同步）或 `IAsyncPayloadState<in TPayload>`（异步，两者并存时优先异步），再调用 `ChangeToAsync<TState, TPayload>(payload, allowSelfTransition, cancellationToken)`：

- **零反射、NativeAOT 安全**：载荷分发完全依靠编译期泛型约束与类型检查，无反射调用。
- **支持逆变（`in TPayload`）**：接收基类或接口载荷的状态，可以直接接收更具体的派生载荷。
- **切换前校验**：如果目标状态不支持所传载荷类型，会在退出旧状态之前就抛出 `InvalidOperationException`，且不会污染 `Fault`。
- **与 HFSM 无缝配合**：带载荷进入分层叶子状态时，新进入的祖先状态按常规走 `OnEnter*`，叶子目标收到强类型 `payload`。

## 安全可重入切换队列 {#queued-transitions}

游戏里很常见一种需求：“进入 `StageLoadingState` 加载完资源后，立刻自动切进 `StageActiveState`”。如果你在 `OnEnterAsync` 里直接 `await machine.ChangeToAsync<StageActiveState>()`，会立刻撞上重入保护抛出 `InvalidOperationException`（用来避免自死锁）。

正确做法是在回调内部调用 **`QueueTransition`** 家族方法：

- `QueueTransition<TState>(bool allowSelfTransition = false)`
- `QueueTransition<TState, TPayload>(TPayload payload, bool allowSelfTransition = false)`
- `QueueTransition(Type targetStateType, bool allowSelfTransition = false)`

排队切换遵循 FIFO 顺序：

- **切换进行中入队**：在当前切换提交历史并通知 `StateChanged` 后自动按 FIFO 依次排空，你不需要额外触发。
- **空闲时入队**：不会悄悄启动 fire-and-forget 后台任务；在合适时机 `await machine.ProcessQueuedTransitionsAsync(cancellationToken)` 即可确定性排空，并返回成功切换的次数。
- **防无限乒乓守卫**：默认 `maxQueuedTransitionDepth = 32`（`StateMachine.DefaultMaxQueuedTransitionDepth`）。一旦两个状态互相无限排队，超过深度上限会清空失控队列并抛出 `InvalidOperationException`。

## 实战示例：带载荷的分层关卡流转 {#example}

下面这个完整示例把 HFSM（`MatchRootState` 作为共享父状态）、异步强类型载荷（`StagePayload`）、回调内安全排队（`QueueTransition<StageActiveState>`）、显式自切换（重开当前关卡）以及可取消停机（`StopAsync`）串在了一起：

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
    public override void OnEnter(IState? from) => Console.WriteLine("Entered MatchRoot (HUD & BGM ready)");
    public override void OnExit(IState? to) => Console.WriteLine("Exited MatchRoot");
}

public sealed class StageLoadingState(StateMachine machine)
    : AsyncStateBase, IHierarchicalState, IAsyncPayloadState<StagePayload>
{
    public Type? ParentStateType => typeof(MatchRootState);

    public override Task OnEnterAsync(IState? from, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public async Task OnEnterAsync(
        IState? from,
        StagePayload payload,
        CancellationToken cancellationToken = default)
    {
        await Task.Delay(50, cancellationToken);
        Console.WriteLine($"Loaded {payload.StageId} (difficulty {payload.Difficulty})");
        // 在回调内用 QueueTransition 安全排队，切勿直接重入 ChangeToAsync。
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

        // 1. 进入 MatchRoot -> StageLoading(payload)，随后自动排空切换至 StageActive，
        //    期间基于 LCA 保持 MatchRoot 处于激活态。
        await machine.ChangeToAsync<StageLoadingState, StagePayload>(
            new StagePayload("arena-01", 2),
            cancellationToken: cancellationToken);

        Console.WriteLine($"In MatchRoot: {machine.IsInState<MatchRootState>()}");

        // 2. 显式自切换仅重入 StageActive，不退出 MatchRoot。
        await machine.ChangeToAsync<StageActiveState>(allowSelfTransition: true, cancellationToken);

        // 3. 按由内而外顺序退出 StageActive -> MatchRoot，并逆序清理所有已启动状态。
        await machine.StopAsync(cancellationToken);
    }
}
```

## 故障隔离与可取消停机 {#shutdown}

当状态机因回调异常进入故障态时，`machine.Fault` 保存首个异常，所有后续切换、守卫查询、入队和历史清理都会抛出 `InvalidOperationException`。你应当等待 `StopAsync()` 清理完毕，再按需创建新的状态机实例。

调用 `StopAsync(CancellationToken)`（无参 `DisposeAsync()` 与 `DestroyAsync()` 转发到 `StopAsync(CancellationToken.None)` 并共享同一个终结任务）按以下步骤收尾：

1. **预取消检查**：如果传入的 `cancellationToken` 在调用时就已经取消，立刻返回已取消的 `ValueTask`，不会误停正在运行的状态机。
2. **等待在途切换**：冻结状态机并等待当前正在执行的切换完成。如果等待期间 `cancellationToken` 被取消，当前等待方收到 `OperationCanceledException`，但后台的共享终结清理仍会在在途切换结束后安全跑完。
3. **由内而外退出活动层级**：按叶子到根的顺序以 `to: null` 和 `CancellationToken.None` 退出 `ActiveStateHierarchy` 中的每个状态（终结清理不受取消中断）。
4. **逆序业务销毁**：按逆序对所有曾经进入过的状态调用 `IAsyncDestroyable.DestroyAsync()`（优先）或 `IDestroyable.Destroy()`。
5. **清空引用与异常聚合**：清空 `Current`、`ActiveStateHierarchy`、历史、注册表、队列与 `StateChanged` 订阅者；多处清理错误会聚合为 `AggregateException`。

::: info 借用对象所有权
注册进 `StateMachine` 的状态实例属于**借用对象**：`StateMachine` 只调用业务钩子（`OnExit*` 与 `Destroy*`），**绝不**释放状态实现的 `IDisposable` / `IAsyncDisposable`。底层资源释放仍由创建方或 DI 容器负责。
:::

## 核心 API 与契约 {#api-reference}

| API | 命名空间 | 职责 | 线程与所有权契约 |
| --- | --- | --- | --- |
| `StateMachine(maxHistorySize = 10, observerLogger = null, maxQueuedTransitionDepth = 32)` | `GFramework.Core.State` | 实现 `IStateMachine` 与 `IAsyncDestroyable` 的独立串行状态机 | `SemaphoreSlim` 串行化；保留调用方 `SynchronizationContext`；隔离 `StateChanged` 观察者异常 |
| `Register(IState)` / `Unregister<T>()` | `GFramework.Core.Abstractions.State` | 在首次切换前注册或移除唯一的具体状态类型 | 立即拒绝自指父状态与非 `IState` 父类型；冻结后修改抛出 `InvalidOperationException` |
| `ActiveStateHierarchy` / `IsInState<TState>()` / `IsInState(Type)` | `GFramework.Core.Abstractions.State` | 查询自根到叶子的活动层级与祖先归属 | 锁保护下返回快照；按具体类型精确匹配 |
| `ChangeToAsync<T>(bool allowSelfTransition, CancellationToken)` | `GFramework.Core.Abstractions.State` | 执行守卫、LCA 进出、历史记录、`StateChanged` 与队列排空 | `allowSelfTransition` 默认 `false`；回调内直接重入抛出 `InvalidOperationException` |
| `ChangeToAsync<TState, TPayload>(payload, allowSelfTransition = false, ct)` | `GFramework.Core.Abstractions.State` | 零反射进入 `IAsyncPayloadState<TPayload>` 或 `IPayloadState<TPayload>` | 退出旧状态前校验载荷兼容性；全面兼容 NativeAOT |
| `QueueTransition<TState>(...)` / `QueueTransition<TState, TPayload>(...)` / `ProcessQueuedTransitionsAsync(ct)` | `GFramework.Core.Abstractions.State` | 回调内可重入 FIFO 队列与空闲显式排空 | 受 `maxQueuedTransitionDepth` 死循环守卫保护 |
| `GoBackAsync(ct)` / `GetStateHistory()` / `ClearHistory()` | `GFramework.Core.Abstractions.State` | 有界成功历史导航与查看（最近优先） | 切换进行中或回调内调用 `ClearHistory()` 会抛出异常 |
| `StopAsync(CancellationToken)` / `DisposeAsync()` | `GFramework.Core.Abstractions.State` | 幂等终结停机、由内而外退出并逆序清理已启动状态 | 尊重预取消与等待取消；无参停止与 `DisposeAsync()` 共享同一终结任务 |

## 常见踩坑 {#pitfalls}

::: warning 在 `OnEnter` / `OnExit` 回调里直接 `await ChangeToAsync` 会立即抛异常
在 `OnEnter*`、`OnExit*`、`CanTransitionTo*` 或 `StateChanged` 内部直接调用 `ChangeToAsync`、`GoBackAsync`、`CanChangeToAsync`、`ClearHistory`、`ProcessQueuedTransitionsAsync` 或 `StopAsync` 会立即抛出 `InvalidOperationException` 以防止自死锁。请一律改用 `QueueTransition(...)`。
:::

::: warning 引擎主线程亲和性不要被 `ConfigureAwait(false)` 破坏
`StateMachine` 在异步等待点默认保留调用方的 `SynchronizationContext`。如果状态钩子要操作 Godot 场景树或 UI 节点，请从引擎主线程发起 `ChangeToAsync`，并且不要在状态方法内部随意加 `ConfigureAwait(false)`。
:::

::: tip `AsyncStateBase` 必须通过异步状态机入口驱动
直接调用 `AsyncStateBase` 的同步 `IState` 显式接口成员会抛出 `NotSupportedException`。通过 `StateMachine` 运行时，框架会自动优先调用 `IAsyncState` 与 `IAsyncPayloadState<TPayload>` 的异步方法。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"异步状态机教程","description":"跟着实战教程一步步搭出带守卫与异步加载的游戏模式流程。","href":"/tutorials/state-machine-tutorial.html","badge":"教程"},
  {"title":"协程调度","description":"处理依赖帧循环和计时器的跨帧游戏演出与延时逻辑。","href":"/core/coroutine.html","badge":"时序"},
  {"title":"暂停请求","description":"把菜单与过场暂停从状态切换逻辑中解耦出来。","href":"/core/pause.html","badge":"流程"},
  {"title":"应用装配与生命周期","description":"把 StateMachine 通过 AddComponent<IStateMachine> 接入组合根自动启停。","href":"/core/architecture.html","badge":"装配"}
]' />
