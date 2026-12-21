---
title: "协程调度"
description: "在宿主循环中以确定性方式推进跨帧游戏流程，支持显式执行阶段、等待指令、结构化作用域与完成态观察。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["CoroutineScheduler", "CoroutineScope", "CoroutineContext", "CoroutineHandle", "CoroutineExecutionStage", "IYieldInstruction"]
difficulty: "intermediate"
---

# 协程调度 {#overview}

`CoroutineScheduler` 在宿主驱动循环中协作式推进 C# 迭代器流程（`IEnumerator<IYieldInstruction>`）。与线程池任务不同，协程严格在调度器的驱动线程上按确定顺序运行，原生区分缩放时间与真实时间、响应宿主暂停，并通过结构化作用域统一管理子流程寿命。

## 适用场景

当流程横跨多帧且依赖帧数、缩放游戏时间或宿主暂停状态（如技能前摇、对话演出、镜头过渡、波次刷新）时，使用协程调度器。对于文件读写、网络请求或异步资源加载等 I/O 工作，应继续使用标准 `async`/`await` `Task`，必要时通过 `WaitForTask` 桥接。

| 对比维度 | `CoroutineScheduler` | `async` / `await`（`Task`） |
| --- | --- | --- |
| 驱动方式 | 宿主按阶段显式调用 `Update(...)` | .NET 线程池 / `SynchronizationContext` |
| 时间与暂停语义 | 原生区分缩放时间、真实时间与 `ignorePause` | 需手动维护计时与取消逻辑 |
| 帧与阶段对齐 | `WaitOneFrame`、`WaitForFrames`、`SwitchTo`（`Update`、`FixedUpdate`、`Deferred`） | 无原生帧阶段概念 |
| 子流程结构化寿命 | `CoroutineScope` 与 `CoroutineContext.RunChild`（`FailFast` / `Supervisor`） | 需手动串联 `CancellationTokenSource` |

## 安装

安装 `GeWuYou.GFramework.Core`（支持 `net8.0`、`net9.0` 与 `net10.0`）：

```bash
dotnet add package GeWuYou.GFramework.Core
```

## 选择等待与阶段 {#stages}

创建 `CoroutineScheduler` 时，宿主需显式声明自己实际推进的 `CoroutineExecutionStage` 集合（`Update`、`FixedUpdate`、`Deferred`），并在驱动线程的对应回调中调用 `Update(stage, deltaTime, realtimeDeltaTime, isPaused)`：

```mermaid
flowchart LR
    Tick["宿主推进 (驱动线程)"] --> Drain["排空跨线程待取消队列"]
    Drain --> Snap["按优先级 (4..0) 抓取句柄快照"]
    Snap --> Filter{"阶段匹配且未暂停?"}
    Filter -- "否" --> Skip["留待下一帧"]
    Filter -- "是" --> Wait["推进 IYieldInstruction.Update"]
    Wait --> Ready{"等待指令 IsDone?"}
    Ready -- "否" --> Keep["保持在当前队列"]
    Ready -- "是" --> Step["推进迭代器 MoveNext()"]
    Step --> Next{"产生新等待 / 结束 / 异常?"}
    Next -- "Yield SwitchTo" --> Move["迁移到目标阶段队列"]
    Next -- "Yield 普通指令" --> Keep
    Next -- "结束或故障" --> End["清理子流程并发布 CoroutineResult"]
```

### 常用等待指令

内置指令位于 `GFramework.Core.Coroutine.Instructions`：

| 指令 | 行为 | 时间 / 阶段来源 |
| --- | --- | --- |
| `Delay(double seconds)` / `WaitForSecondsScaled(double seconds)` | 按缩放后的游戏时间等待。 | `deltaTime`（缩放时间） |
| `WaitForSecondsRealtime(double seconds)` | 按真实经过时间等待（适合 UI 动画或跨暂停计时）。 | `realtimeDeltaTime` |
| `WaitOneFrame()` / `WaitForFrames(int frames)` | 在当前阶段等待 1 帧或 `N` 帧。 | 对应阶段推进次数 |
| `CoroutineYield.NextFrame` / `SwitchToUpdate` / `SwitchToFixedUpdate` / `SwitchToDeferred` | 无状态可复用等待单例（及 `CoroutineYield.SwitchTo(stage)`），避免热路径重复分配。 | 当前 / 目标阶段 |
| `WaitForEvent<TEvent>` | 推模式事件等待；未触发时移出活跃队列，仅在事件到达后入队唤醒（`WaitForEventWithTimeout` 仍按帧轮询超时）。 | 事件总线回调 |
| `WaitForAnyCoroutine` | 零分配索引循环等待一组句柄中的首个完成者，暴露 `CompletedIndex` 与 `CompletedHandle`。 | 同一调度器 |
| `WaitUntil(Func<bool>)` / `WaitWhile(Func<bool>)` | 每帧检查谓词，直到变为 `true` / `false`。 | 当前阶段 |
| `SwitchTo(CoroutineExecutionStage)` | 切换到宿主支持的阶段（`Update`、`FixedUpdate` 或 `Deferred`），并在后续等待中保持在该阶段，直到再次切换。 | 目标阶段 |
| `WaitForTask(Task)` / `WaitForTask<T>(Task<T>)` | 在驱动线程上观察外部 `Task`，不阻塞也不接管其取消所有权。 | 当前阶段 |
| `scheduler.Join(handle)` / `scheduler.Await(handle)` | 非拥有式等待另一个协程（`Await` 会传播失败与取消；`Join` 仅等待完成并暴露结果）。 | 同一调度器 |

## 最小可运行示例

`Run` 会同步执行到首个 `yield return` 并返回携带代际标识的 `CoroutineHandle`。使用 `CoroutineScope` 将一组相关流程绑定到场景或组件寿命：

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine;
using GFramework.Core.Coroutine.Instructions;

public sealed class FixedStepTimeSource(double stepSeconds) : ITimeSource
{
    public double DeltaTime { get; private set; }
    public double CurrentTime { get; private set; }
    public void Update()
    {
        DeltaTime = stepSeconds;
        CurrentTime += stepSeconds;
    }
}

public static class CoroutineDemo
{
    public static void Run()
    {
        var timeSource = new FixedStepTimeSource(0.05);
        using var scheduler = new CoroutineScheduler(
            timeSource,
            supportedStages:
            [
                CoroutineExecutionStage.Update,
                CoroutineExecutionStage.FixedUpdate,
                CoroutineExecutionStage.Deferred,
            ]);

        // Supervisor 策略保证同级独立协程中某一个失败时不会级联取消其他协程。
        using var scope = scheduler.CreateScope(CoroutineFailurePolicy.Supervisor);
        using var cts = new CancellationTokenSource();

        CoroutineHandle handle = scope.Run(
            context => CastSkill(context),
            tag: "CastSkill",
            cancellationToken: cts.Token);

        for (var i = 0; i < 6; i++)
        {
            scheduler.Update(CoroutineExecutionStage.Update, deltaTime: 0.05, realtimeDeltaTime: 0.05, isPaused: false);
            scheduler.Update(CoroutineExecutionStage.FixedUpdate, deltaTime: 0.05, realtimeDeltaTime: 0.05, isPaused: false);
            scheduler.Update(CoroutineExecutionStage.Deferred, deltaTime: 0.05, realtimeDeltaTime: 0.05, isPaused: false);
        }

        if (scheduler.TryGetResult(handle, out var result))
        {
            Console.WriteLine($"Final status: {result.Status}");
        }
    }

    private static IEnumerator<IYieldInstruction> CastSkill(CoroutineContext context)
    {
        // 即使父协程主体到达 yield break，也会等待其拥有的所有子协程完成后再发布终态。
        context.RunChild(PlayWindup());
        context.RunChild(ApplyPhysicsHit());
        yield break;
    }

    private static IEnumerator<IYieldInstruction> PlayWindup()
    {
        yield return new Delay(0.1);
        yield return new SwitchTo(CoroutineExecutionStage.Deferred);
        Console.WriteLine("Windup finished in Deferred stage");
    }

    private static IEnumerator<IYieldInstruction> ApplyPhysicsHit()
    {
        yield return new SwitchTo(CoroutineExecutionStage.FixedUpdate);
        yield return new WaitOneFrame();
        Console.WriteLine("Hit applied in FixedUpdate stage");
    }
}
```

完整的宿主循环接入与 `WaitForResultAsync` 编译样例请参见[可运行协程示例](../tutorials/coroutine-tutorial.md)（对应 `Samples/CoroutinePerformance/CoroutineExamples.cs`）。

## 观察结果 {#completion}

`CoroutineScheduler` 最多保留最近 `1024` 条已完成句柄的终态结果（包含 `Status` 与 `Exception` 的 `CoroutineResult`）：

- **同步查询**：调用 `TryGetResult(handle, out var result)` 或 `TryGetCompletionStatus(handle, out var status)`。
- **异步等待**：在协程仍存活（或尚未被历史淘汰）时调用 `WaitForResultAsync(handle)` 或 `WaitForCompletionAsync(handle)`。存活期间获取的任务不受有界历史淘汰影响。
- **诊断事件**：在驱动线程订阅 `OnCoroutineException` 与 `OnCoroutineFinished` 统一记录日志。
- **作用域失败策略**：
  - `CoroutineFailurePolicy.FailFast`（`CreateScope` 与 `RunChild` 的默认策略）：任一成员故障即关闭作用域并取消同级任务。
  - `CoroutineFailurePolicy.Supervisor`（`RootScope` 的策略）：各成员独立保留自身结果，互不牵连。

## 核心 API 与契约

| API | 命名空间 | 职责 | 线程模型与所有权 |
| --- | --- | --- | --- |
| `CoroutineScheduler` | `GFramework.Core.Coroutine` | 单驱动线程协程调度器，按 `(CoroutineExecutionStage, CoroutinePriority)` 管理队列与可复用槽位代际。 | 所有控制与 `Update` 方法都会断言构造线程；仅 `CancellationToken` 回调可跨线程进入（仅入队待取消句柄，待下次宿主 `Update` 执行清理）。 |
| `Run(...)` | `GFramework.Core.Coroutine` | 在 `RootScope` 上启动协程并同步推进至首个等待点。 | 返回带代际号的 `CoroutineHandle`（入参为空或令牌已取消时返回 `default`）。 |
| `Update()` / `Update(stage, deltaTime, realtimeDeltaTime, isPaused)` | `GFramework.Core.Coroutine` | 推进指定宿主阶段；即便 `isPaused` 为 `true` 也会执行待取消清理，并继续推进 `ignorePause: true` 的协程。 | 不可重入；在推进中的协程回调内递归调用 `Update` 会抛出 `InvalidOperationException`。 |
| `CoroutineScope` | `GFramework.Core.Coroutine` | 管理一组协程及其子孙的共同生命周期，`Cancel()` 后可复用，`Dispose()` 后永久关闭。 | 仅限驱动线程；`Dispose()` 先关闭作用域再取消成员，防止清理回调启动替代任务。 |
| `CoroutineContext` | `GFramework.Core.Coroutine` | 传递给工厂协程，用于创建受管子流程（`RunChild`、`WhenAll`、`WhenAny`、`WithTimeout`、`TryWithTimeout`）及附加外部令牌（`CancelWhen`）。 | 不得在父协程结束之后继续持有。 |
| `Kill` / `Pause` / `Resume` / `*Group` / `KillByTag` | `GFramework.Core.Coroutine` | 取消或暂停单个句柄、分组或标签匹配的协程（基于懒索引按匹配规模 `O(K)` 执行，内部复用 `ArrayPool` 缓冲）。 | 代际校验确保已复用槽位的旧句柄不会误伤新协程。 |
| `SetGroupTimeScale` / `GetGroupTimeScale` / `ResetGroupTimeScale` | `GFramework.Core.Coroutine` | 动态调整或查询指定分组的时间缩放倍率（`1.0` 恢复最小堆停泊；非 `1.0` 迁出堆按 `DeltaTime * scale` 推进；`WaitForSecondsRealtime` 不受影响）。 | 仅限驱动线程；分组名称非空且倍率须有限非负。 |
| `HasStageWork` / `CountCoroutines` | `GFramework.Core.Coroutine` | 零分配检查指定阶段是否存在活跃/定时/异步等待工作，并以 `O(1)` 统计该阶段协程数量。 | 仅限驱动线程；避免为计数或空转检查构建快照。 |
| `WaitNextFrameAsync` / `WaitFramesAsync` / `DelayAsync` / `WaitUntilAsync` | `GFramework.Core.Coroutine` | 在驱动线程返回池化 `ValueTask`，稳态复用 `IValueTaskSource` 而不创建协程枚举器或 `TaskCompletionSource`。 | 支持 `stage`、`ignorePause`、`realtime` 与 `cancellationToken`；跨线程取消会在下次 `Update` 安全排空。 |

## 性能与停泊调度特性

- **紧凑槽位池化与侵入式队列**：`CoroutineSlot` 将高频状态位压缩为单个 `ushort` 位掩码，热路径字段集中排布在对象前部；活跃队列使用侵入式双向链表，在 `FinalizeSlot` 重置全部引用并归还至有界槽位池（上限 `1024`）；叶子协程不预分配子协程与等待者集合。
- **四时钟最小堆定时与推模式停泊**：`Delay`、`WaitForSecondsScaled` 与 `WaitForSecondsRealtime` 停泊于每阶段四时钟最小堆（缩放/真实 × 游戏/忽略暂停），暂停与恢复以及分组倍率 `1.0 ↔ != 1.0` 切换时自动保存并延续剩余时间；`WaitForCoroutine`、`JoinCoroutine` 与 `WaitForEvent<TEvent>` 移出活跃队列停泊，仅在目标终结或事件到达时重新入队。
- **无闭包终结与缓冲复用**：终结释放路径直接执行 `try/catch` 辅助方法；同帧延迟异步定时条目复用调度器缓冲回插；批量组/标签控制与 `Clear()` 复用 `ArrayPool<CoroutineHandle>`；跨线程取消仅在 `CancellationToken.CanBeCanceled` 时注册带代际校验的静态回调。
- **无引擎时间源**：在非引擎宿主中，可直接传入基于 `System.TimeProvider` 单调时间戳的 `TimeProviderTimeSource` 驱动 `CoroutineScheduler`。

## 常见陷阱与最佳实践

::: warning 严格遵守单驱动线程约束
`Run`、`Update`、`Kill`、`Pause`、`CreateScope`、`WaitForResultAsync` 与 `Dispose` 等全部控制 API 必须在构造 `CoroutineScheduler` 的线程上调用，否则抛出 `InvalidOperationException`。跨线程取消请触发传入 `Run`（或 `CancelWhen`）的 `CancellationToken`，由驱动线程在下一次 `Update` 完成清理。
:::

::: warning 提前声明所有会切换到的阶段
如果在协程中 `yield return new SwitchTo(CoroutineExecutionStage.FixedUpdate)`，但创建调度器时 `supportedStages` 未包含 `FixedUpdate`，调度器会拒绝该切换。仅声明宿主循环实际推进的阶段。
:::

::: warning `WaitForTask` 不会取消外部 Task
取消或释放正在等待 `WaitForTask(task)` 的协程只会停止观察该任务，而**不会**取消外部 `Task` 本身。若希望随协程一起取消异步任务，请将 `context.CancellationToken` 传入底层异步方法。
:::

::: tip 关闭时及时释放 Scope 与 Scheduler
在场景或视图卸载时释放组件级 `CoroutineScope`，并在宿主停机、底层引擎对象销毁前释放 `CoroutineScheduler`。
:::

## 相关主题

- [可运行协程示例](../tutorials/coroutine-tutorial.md) — 基于 `Samples/CoroutinePerformance/CoroutineExamples.cs` 的完整代码演示。
- [Godot 阶段接入](../godot/coroutine.md) — 将 `Update`、`FixedUpdate`、`Deferred` 对接到 Godot 主循环。
- [异步状态机](./state-machine.md) — 面向模式级生命周期的状态编排。
