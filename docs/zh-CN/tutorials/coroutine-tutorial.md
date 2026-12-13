---
title: "编排跨帧游戏流程"
description: "跨 Update、FixedUpdate 与 Deferred 阶段驱动 CoroutineScheduler，编排带所有权的子协程，并可靠观察完成或取消结果。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Godot"]
host: ".NET 8 / 9 / 10（宿主无关）与 Godot 4.8 .NET"
key_apis: ["CoroutineScheduler", "CoroutineExecutionStage", "CoroutineContext", "CoroutineHandle", "SwitchTo", "Delay", "WaitOneFrame", "WaitForResultAsync"]
difficulty: "intermediate"
---

# 编排跨帧游戏流程 {#overview}

包含前摇延迟、延迟阶段播放特效、物理帧结算击退以及中途打断取消的跨帧玩法流程，如果直接塞进 `Update()` 会迅速演变成难以维护的布尔标志位。GFramework 的结构化 `CoroutineScheduler` 允许你用清晰的 C# 迭代器编排跨帧流程，同时提供显式阶段切换、父子任务所有权和可观察的终态结果。

## 前置条件与目标

- **前置条件**：.NET 8 / 9 / 10 SDK（用于编译 `Samples/CoroutinePerformance`）；接入 Godot 时搭配 Godot 4.8 .NET。
- **学习目标**：在多阶段下驱动 `CoroutineScheduler`，通过 `CoroutineContext` 启动两个跨阶段切换（`SwitchTo`）的子任务，并确定性地取消和观测结果。

```mermaid
flowchart TD
    Parent["PlaySkill(CoroutineContext) (父任务 - FailFast)"] --> Child1["PlayEffect(): Delay(0.1s) -> SwitchTo(Deferred)"]
    Parent --> Child2["ApplyDamage(): SwitchTo(FixedUpdate) -> WaitOneFrame()"]
    Child1 --> Join["父任务仅在所有子任务结束后进入终态"]
    Child2 --> Join
```

## 驱动调度器 {#host}

构造 `CoroutineScheduler` 时显式声明宿主实际会驱动的 `CoroutineExecutionStage`（`Update`、`FixedUpdate`、`Deferred`）。每帧传入对应阶段的缩放增量、真实时间增量与暂停状态；游戏关闭时由所属组件先释放调度器再清理引擎对象：

<<< ../../../Samples/CoroutinePerformance/CoroutineExamples.cs#Host{csharp}

## 启动流程 {#flow}

使用 `Func<CoroutineContext, IEnumerator<IYieldInstruction>>` 工厂即可启用结构化并发：
- `context.RunChild(...)` 将 `PlayEffect()` 与 `ApplyDamage()` 绑定到父流程寿命下。
- 即使 `PlaySkill` 自身立刻执行 `yield break`，**父句柄仍会等待所有子任务完成后才产生产出结果**。
- 在默认 `FailFast` 策略下，任一子任务抛出未处理异常都会自动取消兄弟任务并将异常汇总到父任务的 `CoroutineResult`。
- `yield return new SwitchTo(CoroutineExecutionStage.FixedUpdate)` 会将协程切换到物理阶段，并让后续常规等待（`WaitOneFrame`、`Delay`）继续留在物理阶段。

<<< ../../../Samples/CoroutinePerformance/CoroutineExamples.cs#Flow{csharp}

## 观察结束 {#completion}

务必在调用 `Kill(handle)` 或流程结束**之前**获取 `WaitForResultAsync(handle)` 任务，避免有界的历史结果缓存淘汰尚未读取的终态：

<<< ../../../Samples/CoroutinePerformance/CoroutineExamples.cs#Observe{csharp}

::: tip 在 Godot 工程中使用协程
在 Godot 中无需手动驱动 `CoroutineScheduler`：`Timing` 会自动从 `_Process`、`_PhysicsProcess` 与 `CallDeferred` 推进各阶段，且 `this.RunCoroutine(...)` 会自动将协程绑定到所属 `Node` 的生命周期。详见[在 Godot 中运行协程](../godot/coroutine.md)。
:::

## 验证

在仓库根目录编译示例工程，确认文档所引用的全部代码片段均可正常构建：

```bash
dotnet build Samples/CoroutinePerformance/CoroutinePerformance.csproj -c Release
```

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "在 Godot 中运行协程", "description": "了解 Godot 4.8 .NET 中的 Timing、Segment 与 node.RunCoroutine()。", "href": "/godot/coroutine", "badge": "Godot" },
  { "title": "Core 协程系统", "description": "查阅全部内置等待指令、CoroutineScope 策略与快照 API。", "href": "/core/coroutine", "badge": "Core" }
]' />
