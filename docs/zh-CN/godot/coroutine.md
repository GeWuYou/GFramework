---
title: "在 Godot 中运行协程"
description: "通过 Timing 与 Segment 在 Godot 的帧处理、忽略暂停 UI、物理与延迟阶段中驱动节点拥有的结构化协程。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["Timing", "Segment", "CoroutineNodeExtensions", "CoroutineHandle", "CoroutineScope", "CoroutineContext", "SwitchTo"]
difficulty: "intermediate"
---

# 在 Godot 中运行协程 {#overview}

`GFramework.Godot.Coroutine.Timing` 是一个继承自 `Node` 的协程宿主，通过 Godot 的 `_Process`、`_PhysicsProcess` 与 `CallDeferred` 驱动引擎无关的 `CoroutineScheduler`。搭配 `CoroutineNodeExtensions`，在 `Node` 上启动的协程归属于该节点的 Supervisor 作用域，节点退出场景树时会自动取消协程及其全部子任务。

## 引擎阶段分段（`Segment`）

每个 Godot 协程启动时都会指定一个 `Segment`，用于确定其初始 `CoroutineExecutionStage` 与暂停策略：

| `Segment` | 映射的 `CoroutineExecutionStage` | 对应 Godot 回调 | 暂停行为 |
| --- | --- | --- | --- |
| `Segment.Process`（默认） | `Update` | `_Process(delta)` | `SceneTree.Paused` 为 `true` 时冻结 |
| `Segment.ProcessIgnorePause` | `Update`（`ignorePause: true`） | `_Process(delta)` | 场景暂停期间继续推进（适合暂停菜单与 UI 流程） |
| `Segment.PhysicsProcess` | `FixedUpdate` | `_PhysicsProcess(delta)` | `SceneTree.Paused` 为 `true` 时冻结 |
| `Segment.DeferredProcess` | `Deferred` | 合并的 `CallDeferred` 空闲派发 | `SceneTree.Paused` 为 `true` 时冻结 |

::: info `Segment.DeferredProcess` 的准确语义
`Segment.DeferredProcess` 表示 Godot 的延迟空闲派发（`CallDeferred`），**不保证**当前帧渲染已经完成。若需要等待视口绘制完毕（例如截图前），请使用 `RenderingServer.FramePostDraw` 或 `GodotAcceptance.CaptureAsync`。
:::

## 节点拥有协程与跨阶段切换

节点进入场景树后（`_Ready` 或之后），优先使用 `this.RunCoroutine(...)` 而非全局 `Timing.RunCoroutine(...)`，确保协程寿命不会超过所属节点：

```csharp
using System.Collections.Generic;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine.Instructions;
using GFramework.Godot.Coroutine;
using Godot;

public partial class AbilityRunner : Node2D
{
    private CoroutineHandle _castHandle;

    public override void _Ready()
    {
        // 绑定到当前节点的 Supervisor 作用域；节点退出场景树时自动取消
        _castHandle = this.RunCoroutine(CastSequence(), Segment.Process, tag: "ability");
    }

    private IEnumerator<IYieldInstruction> CastSequence()
    {
        yield return new Delay(0.2);

        // 操作物理状态或施加冲量前显式切到物理阶段
        yield return new SwitchTo(CoroutineExecutionStage.FixedUpdate);
        ApplyPhysicsKnockback();

        // 切回常规帧更新阶段
        yield return new SwitchTo(CoroutineExecutionStage.Update);
        PlayRecoveryFeedback();
    }

    public void InterruptCast() => Timing.KillCoroutine(_castHandle);

    private void ApplyPhysicsKnockback() { }
    private void PlayRecoveryFeedback() { }
}
```

### 常用宿主与所有权辅助 API

- **结构化子任务**：调用 `this.RunCoroutine(ctx => ParentFlow(ctx), Segment.Process)` 在父流程中通过 `ctx.RunChild(...)` 启动受管子任务，或用 `this.CreateCoroutineScope(CoroutineFailurePolicy.Supervisor)` 创建独立作用域。
- **多节点联合取消**：当流程涉及多个参与节点、任一节点离树都必须立刻取消（包括处于等待中）时，使用 `coroutine.CancelWith(nodeA, nodeB)`。
- **延迟单次回调**：节点绑定的延迟调用使用 `Timing.CallDelayed(seconds, action, cancelWith: this, Segment.Process)`；暂停期间仍需运行的独立 UI 流程使用 `Timing.RunUiCoroutine(...)`。
- **控制与结果观测**：提供 `Timing.PauseCoroutine(handle)`、`Timing.ResumeCoroutine(handle)`、`Timing.KillCoroutine(handle)`、`Timing.KillCoroutines(tag)`、`Timing.TryGetCoroutineSnapshot(handle, out var snapshot)` 与 `await Timing.WaitForResultAsync(handle)`（若需在宿主卸载后仍读取结果，请在宿主退出前获取该任务）。
- **启动预热**：在宿主初始化阶段调用 `Timing.Prewarm()`，提前挂载默认 `Timing` 节点。
- **零分配 `ValueTask` 帧与信号等待**：使用 `Timing.WaitNextFrameAsync(segment, ct)`、`Timing.WaitFramesAsync(frames, segment, ct)` 与 `Timing.DelayAsync(seconds, segment, realtime, ct)` 在主线程复用池化等待源；使用 `node.GetTreeExitCancellationToken()` 获取随节点离树自动取消并释放的缓存令牌，或使用 `await node.WaitForSignalAsync(signal, ct)` 以一次性连接与自动断开语义异步等待 Godot 信号。
- **惰性延迟派发与 O(1) 计数**：`Timing._Process` 仅在 `CoroutineExecutionStage.Deferred` 实际存在活跃、定时或异步等待工作时才调用缓存的 `CallDeferred(ProcessDeferredMethodName)`；`ProcessCoroutines`、`PhysicsCoroutines`、`DeferredCoroutines` 直接读取调度器的 `O(1)` 计数而不再分配快照。

::: warning 主线程控制约束
`Timing` 与 `CoroutineNodeExtensions` 的所有控制方法均须在 Godot 主线程调用。传入 `RunCoroutine` 的外部 `CancellationToken` 会在宿主线程推进 tick 时安全消费。
:::

## 核心 API 与契约

| 类型 / 成员 | 命名空间 | 线程要求 | 所有权与释放 |
| --- | --- | --- | --- |
| `Timing` | `GFramework.Godot.Coroutine` | Godot 主线程（`ProcessMode.Always`） | 默认单例自动挂入 `SceneTree.Root`；`_ExitTree` 时销毁调度器与全部节点作用域。 |
| `Segment` | `GFramework.Godot.Coroutine` | 值枚举 | 指定初始阶段与暂停策略（`Process`、`ProcessIgnorePause`、`PhysicsProcess`、`DeferredProcess`）。 |
| `CoroutineNodeExtensions` | `GFramework.Godot.Coroutine` | Godot 主线程 | 将协程与作用域绑定到节点生命周期（`RunCoroutine`、`CreateCoroutineScope`、`CancelWith`）。 |
| `GodotCoroutineAsyncExtensions` | `GFramework.Godot.Coroutine` | Godot 主线程 | 提供节点离树取消令牌（`GetTreeExitCancellationToken`）与自动断开的池化一次性信号等待（`WaitForSignalAsync`）。 |

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "编排跨帧游戏流程教程", "description": "演练结构化子任务、SwitchTo 跨阶段切换与完成结果观测。", "href": "/tutorials/coroutine-tutorial", "badge": "教程" },
  { "title": "Core 协程系统", "description": "了解内置等待指令、FailFast 与 Supervisor 策略及自定义 ITimeSource。", "href": "/core/coroutine", "badge": "Core" },
  { "title": "暂停 Godot 场景树", "description": "配合 GodotPauseHandler 协调 Segment.Process 与 Segment.ProcessIgnorePause。", "href": "/godot/pause", "badge": "暂停" }
]' />
