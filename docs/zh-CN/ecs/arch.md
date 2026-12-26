---
title: "运行 Arch ECS 系统"
description: "装配 Arch World、驱动多阶段原生系统与延迟命令缓冲、配置暂停门控与多世界注册表，并在多线程宿主中使用可取消的 SynchronizationContext DI 生命周期。"
packages: ["GeWuYou.GFramework.Ecs.Arch", "GeWuYou.GFramework.Ecs.Arch.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["ArchRuntime", "IArchRuntime", "ArchOptions", "ArchUpdatePhase", "EcsUpdatePhase", "IEcsPhaseSystem", "PhasedArchSystemAdapter", "ArchCommandBuffer", "DeferredEntity", "IArchWorldRegistry", "ArchWorldRegistry", "ContextRuntimeLifetime", "ArchStatisticsSnapshot", "ArchExtensions", "ArchEcsModule", "IPrioritized", "IDestroyable"]
difficulty: "intermediate"
---

# 运行 Arch ECS 系统 {#overview}

`ArchRuntime` 在单一宿主拥有线程上驱动一个 `Arch.Core.World` 以及一组顶层 `Arch.System.ISystem<float>` 系统。系统按 `EcsUpdatePhase`（`Input`、`PreSimulation`、`Simulation`、`PostSimulation`、`Presentation`）分组，并按 `(Phase, Priority, RegistrationOrder)` 稳定排序。每次调用 `Update(float deltaTime)` 时，每个阶段内按 `BeforeUpdate` -> `Update` -> `AfterUpdate` 顺序执行，并在每个阶段边界自动回放 `ArchRuntime.CommandBuffer` 中记录的延迟结构变更。

```mermaid
flowchart TD
    Init["Initialize() (按 Phase -> Priority 稳定排序)"] --> Ready["状态: Ready (锁定拥有线程)"]
    Ready --> Loop["依次执行 EcsUpdatePhase (Input -> PreSimulation -> Simulation -> PostSimulation -> Presentation)"]
    Loop --> PauseCheck{"IsPaused 且阶段/系统未允许暂停运行?"}
    PauseCheck -->|跳过| Flush
    PauseCheck -->|执行| P1["BeforeUpdate -> Update -> AfterUpdate"]
    P1 --> Flush["回放 ArchCommandBuffer (非空时)"]
    Flush -->|下一阶段 / 下一帧| Ready
    P1 -->|抛出异常| Failed["状态: Failed (禁止继续 Update)"]
    Flush -->|抛出异常| Failed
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

看到 `ARCH_RUNTIME_PASS` 表示三个原生回调（`BeforeUpdate`、`Update`、`AfterUpdate`）均已执行且实体位移正确。

::: info v4.0 破坏性清理
v4.0 已移除内置示例类型 `Position`、`Velocity` 与 `MovementSystem`。请在业务代码中按领域需求定义自己的组件结构体与系统。
:::

### 生命周期、调度与失败契约

- **多阶段与优先级排序**：实现 `IEcsPhaseSystem`（或继承 `PhasedArchSystemAdapter<T>`）的系统可指定所属 `EcsUpdatePhase`（`Input`、`PreSimulation`、`Simulation`、`PostSimulation`、`Presentation`）；未实现该接口的系统默认归入 `EcsUpdatePhase.Simulation` 且 `RunWhilePaused = false`。同一阶段内，实现 `GFramework.Core.Abstractions.Bases.IPrioritized` 的系统按 `Priority` 升序执行（默认 `0`），同优先级保留注册枚举顺序。同一个顶层系统实例只能注册一次。
- **单向生命周期与失败锁定**：若 `Initialize()`、`Update(deltaTime)` 的任一阶段回调或命令缓冲回放抛出异常，运行时会立即转入 `Failed` 状态并向上传播异常；之后任何 `Update` 或 `FlushCommandBuffer` 调用都会抛出 `InvalidOperationException`，仅允许调用 `Stop()`。失败或停止后的运行时不能重启。
- **逆序业务停止与释放分离**：`Stop()` 会对 `Initialize()` 阶段所有已尝试初始化的系统按**逆序**调用可选的 `IDestroyable.Destroy()`（即便初始化中途失败也会清理已尝试项），并将多处异常聚合为 `AggregateException`。`ArchRuntime` 仅借用 `World` 与系统，**绝不释放它们**：调用方必须先调用 `runtime.Stop()`，再释放各系统，最后释放 `World`。
- **单线程与防重入保护**：在非拥有线程或在系统回调内部递归调用 `Initialize`、`Update`、`Stop`、`FlushCommandBuffer`、`GetStatistics` 都会抛出 `InvalidOperationException`。
- **`Group<float>` 所有权**：`Arch.System.Group<float>` 是其子系统的唯一顶层根所有者。请**只**将 `Group<float>` 本身注册到 `ArchRuntime` 或 DI 中，切勿同时将其子系统重复注册为顶层 `ISystem<float>` 服务。

## 使用 `ArchCommandBuffer` 执行延迟结构变更 {#command-buffer}

在遍历 Arch 查询期间直接增删实体或变更组件会破坏 Chunk 迭代。可将结构变更记录到 `ArchCommandBuffer`（通过 `runtime.CommandBuffer` 访问，或在 DI 中直接注入单例 `ArchCommandBuffer`），由 `ArchRuntime` 在每个 `EcsUpdatePhase` 边界自动回放，也可手动调用 `buffer.Playback(world)` 或 `runtime.FlushCommandBuffer()`：

```csharp
using Arch.Core;
using GFramework.Ecs.Arch;

var buffer = runtime.CommandBuffer;

// 使用 DeferredEntity 占位句柄链式记录新建实体的组件操作：
var spawned = buffer.CreateEntity();
buffer.Add(spawned, new HealthComponent(100));
buffer.Set(spawned, new HealthComponent(80));

// 对已有实体或新实体记录延迟变更：
buffer.Create(new HealthComponent(50), new ActiveTag());
buffer.Remove<ActiveTag>(existingEntity);
buffer.Destroy(expiredEntity);
```

- **NativeAOT 友好**：全部操作基于编译期泛型委托，零运行时反射。
- **失效实体保护**：回放时 `Destroy`、`Add<T>`、`Set<T>`、`Remove<T>` 会自动检查实体是否存活（`Set<T>` 与 `Remove<T>` 在组件不存在时静默跳过；`Add<T>` 在组件已存在时转为原地更新）。
- **稳态零分配**：当队列为空（`CommandBuffer.IsEmpty == true`）且关闭统计时，`ArchRuntime.Update` 每帧保持 0 字节托管分配。

## 暂停门控 {#pause}

通过 `ArchRuntime` 的 `Pause()`、`Resume()`、`SetPaused(bool)` 与 `IsPaused` 控制暂停状态：

```csharp
// 允许整个 Presentation 阶段在暂停期间继续运行：
runtime.SetPhaseRunWhilePaused(EcsUpdatePhase.Presentation, true);

// 暂停玩法模拟；仅开启了 IEcsPhaseSystem.RunWhilePaused
// 或 SetPhaseRunWhilePaused(...) 的系统与阶段继续更新。
runtime.Pause();
runtime.Update(deltaTime);
runtime.Resume();
```

单个系统也可通过重写 `IEcsPhaseSystem.RunWhilePaused`（或向 `PhasedArchSystemAdapter<T>` 传入 `runWhilePaused: true`）单独声明暂停期间继续运行。

## 多世界管理 {#multi-world}

使用 `IArchWorldRegistry` / `ArchWorldRegistry` 在默认 `DefaultWorld` 之外管理具名辅助 `World`（如物理、界面或暂存世界）：

```csharp
using GFramework.Ecs.Arch;
using GFramework.Ecs.Arch.Extensions;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddArch();
services.AddArchWorldRegistry(registry =>
{
    registry.GetOrCreateWorld("staging");
});
```

- `AddArchWorldRegistry` 借用 DI 容器拥有的默认 `World`（`ownsDefaultWorld: false`），避免容器销毁时重复释放。
- 通过 `GetOrCreateWorld` 创建（或以 `ownsWorld: true` 注册）的具名世界会在 `RemoveWorld(name, disposeIfOwned: true)` 或注册表 `Dispose()` 时自动释放；借用世界（`ownsWorld: false`）仍由外部调用方负责释放。

## 使用 DI 与可取消宿主上下文生命周期 {#di}

在组合根调用 `GFramework.Ecs.Arch.Extensions.AddArch(...)` 注册单例 `World`、`ArchCommandBuffer`、`IArchRuntime` 以及 `Architecture` 生命周期参与者，随后将每个顶层系统注册为 `Arch.System.ISystem<float>` 单例：

```csharp
using System.Threading;
using Arch.Core;
using Arch.System;
using GFramework.Ecs.Arch;
using GFramework.Ecs.Arch.Abstractions;
using GFramework.Ecs.Arch.Extensions;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
using var shutdownCts = new CancellationTokenSource();

// 在具有主线程亲和要求的宿主中，传入主线程捕获的 SynchronizationContext.Current
// 以及可选的 shutdownToken，确保宿主调度器停泵时停机等待可正常取消。
services.AddArch(
    options =>
    {
        options.WorldCapacity = 2048;
        options.EnableStatistics = false;
        options.Priority = 50;
    },
    hostContext: SynchronizationContext.Current,
    shutdownToken: shutdownCts.Token);

services.AddSingleton<ISystem<float>, MySimulationSystem>();
```

### 为什么异步宿主需要 `hostContext` 与 `shutdownToken`

当 `Architecture` 中存在先行的异步启动参与者（`IAsyncInitializable`）时，后续异步延续可能恢复到线程池线程。向 `AddArch` 传入主线程捕获的 `hostContext` 后，`ArchEcsModule` 会注册 `ContextRuntimeLifetime`，将 `World`/系统激活、`IArchRuntime.Initialize()` 与 `IArchRuntime.Stop()` 统一封送回宿主拥有线程，与每帧驱动 `IArchRuntime.Update(deltaTime)` 的线程保持一致。

`ContextRuntimeLifetime` 在 `InitializeAsync(CancellationToken)`、`StopAsync(CancellationToken)` 以及通过 `shutdownToken` 驱动的 `DestroyAsync()` / `DisposeAsync()` 上均支持协作式取消：若宿主调度器在投递回调开始执行前停止泵取，等待会立即取消且不会在后续误执行原生逻辑；若回调已在宿主线程开始运行，取消会等待其安全结束，避免丢弃正在进行的原生清理工作。

::: warning 停机期间保持宿主调度器存活
向 `AddArch` 传入 `hostContext` 后，务必保持宿主 `SynchronizationContext` 存活并持续泵取，直至 `Architecture` 停机（`DestroyAsync`）完成 `IArchRuntime.Stop()`；若宿主调度器已提前退出，请取消 `shutdownToken` 以解除停机等待。
:::

### 帧统计与性能评估

开启 `ArchOptions.EnableStatistics = true` 后，可在拥有线程调用 `runtime.GetStatistics()` 获取不可变的 `ArchStatisticsSnapshot`，包含 `EntityCount`、`SystemCount`、`CompletedFrames`、`FailedFrames`、`LastFrameDuration` 以及每个顶层系统的 `ArchSystemStatistics`（`Before`、`Update`、`After`、`FailedPhase`）。因暂停而被跳过的系统在该帧中的回调耗时为 `null`。快照为防御性拷贝，可安全发布至 UI 或监控线程。

## 核心 API 与契约

| 类型 | 命名空间 | 职责 | 线程与所有权 |
| --- | --- | --- | --- |
| `ArchRuntime` | `GFramework.Ecs.Arch` | 实现 `IArchRuntime`，提供五阶段调度、暂停门控、命令缓冲回放、失败锁定与可选测量 | 单一拥有线程；借用 `World` 与系统（不负责释放） |
| `EcsUpdatePhase` / `IEcsPhaseSystem` / `PhasedArchSystemAdapter<T>` | `GFramework.Ecs.Arch` | 声明系统执行阶段（`Input`..`Presentation`）与 `RunWhilePaused` 选项 | 默认 `Simulation` 且 `RunWhilePaused = false` |
| `ArchCommandBuffer` / `DeferredEntity` | `GFramework.Ecs.Arch` | 以零反射方式记录延迟实体/组件结构变更，并在阶段边界按 FIFO 回放 | 在拥有线程回放；执行前先清空批次队列 |
| `IArchWorldRegistry` / `ArchWorldRegistry` | `GFramework.Ecs.Arch` | 线程安全的具名 `World` 注册表，与 `DefaultWorld` 并存 | 仅释放自有世界，尊重借用世界所有权 |
| `ContextRuntimeLifetime` | `GFramework.Ecs.Arch` | 将 `IArchRuntime` 初始化与停止封送至宿主 `SynchronizationContext`，支持 `CancellationToken` | 已开始的宿主回调会安全汇聚，未开始的等待可立即取消 |
| `ArchOptions` | `GFramework.Ecs.Arch.Abstractions` | 配置 `WorldCapacity`（默认 `1000`）、`ChunkSizeInBytes`、`MinimumEntitiesPerChunk`、`EntityCapacity`、`EnableStatistics`（默认 `false`）与 `Priority`（默认 `50`） | 构造/注册时复制并校验 |
| `ArchEcsModule` | `GFramework.Ecs.Arch` | `IArchitectureModule`，注册单例 `World`、`ArchCommandBuffer`、`IArchRuntime` 与同步/可取消上下文生命周期 | 拒绝重复注册 `World` 或 `IArchRuntime` |
| `ArchExtensions` | `GFramework.Ecs.Arch.Extensions` | `AddArch(...)` 与 `AddArchWorldRegistry(...)` 组合根扩展 | 多线程原生宿主应传入 `SynchronizationContext.Current` 与可选 `shutdownToken` |
| `ArchStatisticsSnapshot` | `GFramework.Ecs.Arch.Abstractions` | 不可变帧与系统耗时快照（未启用统计时 `GetStatistics()` 返回 `null`） | 在拥有线程采样，可安全跨线程共享 |

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "Arch ECS 总览", "description": "回顾包结构与两种接入模式。", "href": "/ecs/index", "badge": "总览"},
  {"title": "独立玩法规则包总览", "description": "使用 FixedTimestepClock 驱动确定性的 ArchRuntime.Update 步进。", "href": "/game/gameplay-packages", "badge": "时钟"}
]' />
