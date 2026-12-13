---
title: "运行 Arch ECS 系统"
description: "装配 Arch World、驱动按优先级排序的三阶段原生系统、处理失败停机，并在多线程宿主中配合 SynchronizationContext 使用 DI。"
packages: ["GeWuYou.GFramework.Ecs.Arch", "GeWuYou.GFramework.Ecs.Arch.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["ArchRuntime", "IArchRuntime", "ArchOptions", "ArchUpdatePhase", "ArchStatisticsSnapshot", "ArchExtensions", "ArchEcsModule", "IPrioritized", "IDestroyable"]
difficulty: "intermediate"
---

# 运行 Arch ECS 系统 {#overview}

`ArchRuntime` 在单一宿主拥有线程上驱动一个 `Arch.Core.World` 以及一组按优先级排序的顶层 `Arch.System.ISystem<float>` 系统。每次调用 `Update(float deltaTime)` 都会按严格的三阶段顺序遍历全部系统。

```mermaid
flowchart TD
    Init["Initialize() (按 IPrioritized 稳定排序)"] --> Ready["状态: Ready (锁定拥有线程)"]
    Ready --> P1["阶段 1: 遍历全部系统执行 BeforeUpdate(in dt)"]
    P1 --> P2["阶段 2: 遍历全部系统执行 Update(in dt)"]
    P2 --> P3["阶段 3: 遍历全部系统执行 AfterUpdate(in dt)"]
    P3 -->|下一帧| Ready
    P1 -->|抛出异常| Failed["状态: Failed (禁止继续 Update)"]
    P2 -->|抛出异常| Failed
    P3 -->|抛出异常| Failed
    Init -->|抛出异常| Failed
    Ready --> Stop["Stop() (逆序调用 IDestroyable.Destroy)"]
    Failed --> Stop
    Stop --> Stopped["状态: Stopped (不可重启；调用方释放系统 -> World)"]
```

## 直接装配 {#direct}

`Samples/ArchRuntimeDemo` 演示了在不引入 DI 的情况下直接创建 `World`、原生 `BaseSystem<World, float>` 与 `ArchRuntime`：

<<< ../../../Samples/ArchRuntimeDemo/Program.cs#native-runtime

运行示例（可追加 `-- --benchmark` 对比关闭与开启 `EnableStatistics` 的每帧开销）：

```bash
dotnet run --project Samples/ArchRuntimeDemo -c Release
```

看到 `ARCH_RUNTIME_PASS` 表示三个原生阶段（`BeforeUpdate`、`Update`、`AfterUpdate`）均已执行且实体位移正确。

### 生命周期、优先级与失败契约

- **优先级排序**：实现 `GFramework.Core.Abstractions.Bases.IPrioritized` 的系统按 `Priority` 升序执行（未实现则默认为 `0`），同优先级保留注册枚举顺序。同一个顶层系统实例只能注册一次。
- **单向生命周期与失败锁定**：若 `Initialize()` 或 `Update(deltaTime)` 的任一阶段抛出异常，运行时会立即转入 `Failed` 状态并向上传播异常；之后任何 `Update` 调用都会抛出 `InvalidOperationException`，仅允许调用 `Stop()`。失败或停止后的运行时不能重启。
- **逆序业务停止与释放分离**：`Stop()` 会对 `Initialize()` 阶段所有已尝试初始化的系统按**逆序**调用可选的 `IDestroyable.Destroy()`（即便初始化中途失败也会清理已尝试项），并将多处异常聚合为 `AggregateException`。`ArchRuntime` 仅借用 `World` 与系统，**绝不释放它们**：调用方必须先调用 `runtime.Stop()`，再释放各系统，最后释放 `World`。
- **单线程与防重入保护**：在非拥有线程或在系统回调内部递归调用 `Initialize`、`Update`、`Stop`、`GetStatistics` 都会抛出 `InvalidOperationException`。
- **`Group<float>` 所有权**：`Arch.System.Group<float>` 是其子系统的唯一顶层根所有者。请**只**将 `Group<float>` 本身注册到 `ArchRuntime` 或 DI 中，切勿同时将其子系统重复注册为顶层 `ISystem<float>` 服务。

## 使用 DI {#di}

在组合根调用 `GFramework.Ecs.Arch.Extensions.AddArch(...)` 注册单例 `World`、`IArchRuntime` 以及 `Architecture` 生命周期参与者，随后将每个顶层系统注册为 `Arch.System.ISystem<float>` 单例：

```csharp
using System.Threading;
using Arch.System;
using GFramework.Ecs.Arch.Abstractions;
using GFramework.Ecs.Arch.Extensions;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();

// 在 Godot 等具有主线程亲和要求的宿主中，传入主线程捕获的 SynchronizationContext.Current。
services.AddArch(
    options =>
    {
        options.WorldCapacity = 2048;
        options.EnableStatistics = false;
        options.Priority = 50;
    },
    hostContext: SynchronizationContext.Current);

services.AddSingleton<ISystem<float>, MovementSystem>();
```

### 为什么 Godot 与异步宿主需要 `hostContext`

当 `Architecture` 中存在先行的异步启动参与者（`IAsyncInitializable`）时，后续异步延续可能恢复到线程池线程。在组合根主线程捕获并传入 `hostContext: SynchronizationContext.Current` 后，`ArchEcsModule` 会把 `World`/系统激活、`IArchRuntime.Initialize()` 与 `IArchRuntime.Stop()` 统一封送回宿主主线程，使其与每帧调用 `IArchRuntime.Update(deltaTime)` 的线程保持一致。

::: warning 停机期间保持宿主调度器存活
向 `AddArch` 传入 `hostContext` 后，务必保持宿主 `SynchronizationContext` 存活并持续泵取，直至 `Architecture` 停机（`DestroyAsync`）完成 `IArchRuntime.Stop()`。
:::

### 帧统计与性能评估

开启 `ArchOptions.EnableStatistics = true` 后，可在拥有线程调用 `runtime.GetStatistics()` 获取不可变的 `ArchStatisticsSnapshot`，包含 `EntityCount`、`SystemCount`、`CompletedFrames`、`FailedFrames`、`LastFrameDuration` 以及每个顶层系统的 `ArchSystemStatistics`（`Before`、`Update`、`After`、`FailedPhase`）。快照为防御性拷贝，可安全发布至 UI 或监控线程。在正式构建启用前，请在自身负载中实测开销。

## 核心 API 与契约

| 类型 | 命名空间 | 职责 | 线程与所有权 |
| --- | --- | --- | --- |
| `ArchRuntime` | `GFramework.Ecs.Arch` | 实现 `IArchRuntime`，提供三阶段执行、失败锁定与可选测量 | 单一拥有线程；借用 `World` 与系统（不负责释放） |
| `ArchOptions` | `GFramework.Ecs.Arch.Abstractions` | 配置 `WorldCapacity`（默认 `1000`）、`EnableStatistics`（默认 `false`）与 `Priority`（默认 `50`） | 构造/注册时复制并校验 |
| `ArchEcsModule` | `GFramework.Ecs.Arch` | `IArchitectureModule`，注册单例 `World`、`IArchRuntime` 与同步/上下文生命周期 | 拒绝重复注册 `World` 或 `IArchRuntime` |
| `ArchExtensions.AddArch` | `GFramework.Ecs.Arch.Extensions` | 标准 `IServiceCollection` 扩展，接收 `Action<ArchOptions>?` 与可选 `SynchronizationContext? hostContext` | 多线程原生宿主应传入 `SynchronizationContext.Current` |
| `ArchStatisticsSnapshot` | `GFramework.Ecs.Arch.Abstractions` | 不可变帧与系统耗时快照（未启用统计时 `GetStatistics()` 返回 `null`） | 在拥有线程采样，可安全跨线程共享 |

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "Arch ECS 总览", "description": "回顾包结构与两种接入模式。", "href": "/ecs/index", "badge": "总览"},
  {"title": "独立玩法规则包总览", "description": "使用 FixedTimestepClock 驱动确定性的 ArchRuntime.Update 步进。", "href": "/game/gameplay-packages", "badge": "时钟"}
]' />
