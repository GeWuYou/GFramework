---
title: "运行 Arch ECS 系统"
description: "在纯净 Arch ECS 集成中装配 World，使用 v4.0 EcsUpdatePhase 五阶段调度、ArchCommandBuffer 延迟结构变更、暂停门控、IArchWorldRegistry 多世界管理与可取消的 ContextRuntimeLifetime。"
doc_type: "manual"
packages: ["GeWuYou.GFramework.Ecs.Arch", "GeWuYou.GFramework.Ecs.Arch.Abstractions"]
host: "any-dotnet"
key_apis: ["ArchRuntime", "IArchRuntime", "ArchOptions", "EcsUpdatePhase", "IEcsPhaseSystem", "PhasedArchSystemAdapter<T>", "ArchCommandBuffer", "DeferredEntity", "IArchWorldRegistry", "ArchWorldRegistry", "ContextRuntimeLifetime", "ArchStatisticsSnapshot", "ArchExtensions", "ArchEcsModule", "IPrioritized", "IDestroyable"]
difficulty: "intermediate"
---

# 运行 Arch ECS 系统 {#overview}

当你的游戏同屏只有几十个角色时，每个角色挂一个面向对象实体或 Godot 场景树节点完全游刃有余；但一旦玩法进入“同屏 5,000 发弹幕 + 2,000 只追击集群怪物 + 粒子伤害结算”，传统对象图很快就会撞上 CPU 缓存未命中和节点树遍历天花板。哪怕你引入了原生 Arch ECS，真正落到项目里依然会立刻碰到四个工程痛点：遍历查询时创建/销毁实体会破坏 Chunk 迭代、输入/模拟/表现系统需要确定性分阶段执行、打开暂停菜单时要冻住模拟却保留相机和表现系统运行，以及异步宿主启动时必须把 ECS 生命周期安全封送回拥有线程。

`GeWuYou.GFramework.Ecs.Arch` 是面向原生 **Arch ECS** 的薄型、高性能运行宿主集成层。它不重新发明一套 ECS 抽象，而是直接驱动原生 `Arch.Core.World` 与 `Arch.System.ISystem<float>`，在 v4.0 完整提供 **五阶段调度（`EcsUpdatePhase`）**、**零反射延迟命令缓冲（`ArchCommandBuffer`）**、**细粒度暂停门控**、**多世界注册表（`IArchWorldRegistry`）** 以及**可取消的宿主上下文生命周期（`ContextRuntimeLifetime`）**。

::: info v4.0 破坏性清理：移除了内置示例组件与系统
v4.0 已移除旧版内置的演示类型 `Position`、`Velocity` 与 `MovementSystem`，保持 `GeWuYou.GFramework.Ecs.Arch` 成为纯粹的 Arch 运行时集成包。请在你的业务或玩法程序集中按实际领域需求定义自己的组件结构体（例如 `Transform2D`、`Velocity2D`、`Health`）与系统类。
:::

## 何时使用与何时不用 {#when-to-use}

ECS 是一把锋利的手术刀，不是所有代码都该塞进去：

- **适合引入 `GeWuYou.GFramework.Ecs.Arch` 的场景**：
  - 同屏存在数百到数万个高密度、同构批量更新的模拟实体（弹幕、割草怪潮、RTS 单位、集群粒子、塔防寻路单位）。
  - 需要与 Godot 渲染分离的无头权威战斗模拟或高帧率服务端世界，且希望享受缓存友好的 Chunk 内存布局。
- **不要引入 ECS 的场景**：
  - **10 个 UI 按钮、设置界面、剧情对话或存档菜单**：普通 C# 服务 + `BindableProperty<T>` / `IEventBus` 远比把 UI 拆成组件结构体直观。
  - **数量极少、行为各异的全局单例流程**（标题界面、关卡加载器）：用 [异步状态机（HFSM）](../core/state-machine.md) 清晰得多。

## 直接装配（零 DI 快速上手） {#direct}

`Samples/ArchRuntimeDemo` 展示了在不引入 DI 容器的情况下直接创建 `World`、定义自己的组件与原生 `BaseSystem<World, float>`，并交给 `ArchRuntime` 驱动：

<<< ../../../Samples/ArchRuntimeDemo/Program.cs#native-runtime

运行示例验证三段回调（`BeforeUpdate` → `Update` → `AfterUpdate`）与实体位移（追加 `-- --benchmark` 可对比开关 `EnableStatistics` 的每帧开销）：

```bash
dotnet run --project Samples/ArchRuntimeDemo -c Release
```

看到 `ARCH_RUNTIME_PASS` 即表示原生回调顺序与实体位移全部通过。

## 五阶段调度与优先级（`EcsUpdatePhase`） {#phases}

`ArchRuntime` 将全部顶层 `ISystem<float>` 系统按五个确定的 `EcsUpdatePhase` 分组，并按 `(Phase, Priority, RegistrationOrder)` 稳定排序：

1. **`Input`**：采样玩家指令或缓冲输入。
2. **`PreSimulation`**：准备帧前上下文、生成波次或同步外部状态。
3. **`Simulation`**（默认阶段）：核心移动、碰撞、伤害与 AI 模拟。
4. **`PostSimulation`**：清理死亡实体、结算分数与触发后置规则。
5. **`Presentation`**：把模拟结果同步到渲染快照、相机或音效触发器。

```mermaid
flowchart TD
    Init["Initialize() (按 Phase -> Priority -> 注册顺序稳定排序)"] --> Ready["状态: Ready (锁定拥有线程)"]
    Ready --> Loop["依次遍历 EcsUpdatePhase (Input -> PreSimulation -> Simulation -> PostSimulation -> Presentation)"]
    Loop --> PauseCheck{"IsPaused 且阶段/系统未允许暂停运行?"}
    PauseCheck -->|跳过| Flush
    PauseCheck -->|执行| P1["BeforeUpdate -> Update -> AfterUpdate"]
    P1 --> Flush["自动回放 ArchCommandBuffer (非空时)"]
    Flush -->|下一阶段 / 下一帧| Ready
    P1 -->|抛出异常| Failed["状态: Failed (锁定，仅允许 Stop)"]
    Flush -->|抛出异常| Failed
    Init -->|抛出异常| Failed
    Ready --> Stop["Stop() (逆序调用 IDestroyable.Destroy)"]
    Failed --> Stop
    Stop --> Stopped["状态: Stopped (不可重启；调用方释放系统 -> World)"]
```

- **声明系统所属阶段**：实现 `IEcsPhaseSystem` 或直接继承 **`PhasedArchSystemAdapter<T>`**（例如 `PhasedArchSystemAdapter<float>`），即可在构造函数里指定 `phase` 与 `runWhilePaused`；普通未实现该接口的原生 `ISystem<float>` 默认归入 `EcsUpdatePhase.Simulation` 且 `RunWhilePaused = false`。
- **同阶段优先级**：系统实现 `GFramework.Core.Abstractions.Bases.IPrioritized` 时按 `Priority` 升序执行（默认 `0`），同优先级保留注册顺序。
- **单向生命周期与借用所有权**：任一阶段回调或命令缓冲回放抛异常后，运行时立即锁定为 `Failed`（仅允许 `Stop()`，不可重启）。`Stop()` 按逆序调用已尝试初始化系统的 `IDestroyable.Destroy()`，但**绝不释放 `World` 或系统本身**——调用方必须按 `runtime.Stop()` → 释放系统 → 释放 `World` 的顺序收尾。

```csharp
using Arch.Core;
using GFramework.Ecs.Arch;

public readonly record struct Position2D(float X, float Y);
public readonly record struct Velocity2D(float Vx, float Vy);

public sealed class CameraSyncSystem(World world)
    : PhasedArchSystemAdapter<float>(
        world,
        phase: EcsUpdatePhase.Presentation,
        runWhilePaused: true)
{
    protected override void OnUpdate(in float deltaTime)
    {
        // 在 Presentation 阶段把模拟坐标同步给渲染层；即便游戏暂停依然持续运行。
    }
}
```

## 延迟结构变更（`ArchCommandBuffer` 与 `DeferredEntity`） {#command-buffer}

在遍历 Arch `Query` 的循环内部直接调用 `world.Create`、`world.Destroy` 或增删组件，会立刻破坏正在遍历的 Chunk 内存布局。正确做法是把结构变更记录到 **`ArchCommandBuffer`**（通过 `runtime.CommandBuffer` 获取，或在 DI 中直接注入单例 `ArchCommandBuffer`）。`ArchRuntime` 会在每个 `EcsUpdatePhase` 边界自动回放它，也可以随时调用 `buffer.Playback(world)` 或 `runtime.FlushCommandBuffer()` 手动刷新：

```csharp
using Arch.Core;
using GFramework.Ecs.Arch;

public readonly record struct Health(int Current);
public readonly record struct ActiveTag;

public static class CommandBufferExample
{
    public static void QueueSpawnAndCleanup(ArchRuntime runtime, Entity existingEntity, Entity expiredEntity)
    {
        var buffer = runtime.CommandBuffer;

        // 1. 使用 DeferredEntity 占位句柄链式配置尚未真正创建的新实体
        DeferredEntity spawned = buffer.CreateEntity();
        buffer.Add(spawned, new Health(100));
        buffer.Set(spawned, new Health(80));

        // 2. 一步创建带初始组件的实体，或对已有实体记录增删与销毁
        buffer.Create(new Health(50), new ActiveTag());
        buffer.Remove<ActiveTag>(existingEntity);
        buffer.Destroy(expiredEntity);
    }
}
```

- **NativeAOT 零反射**：所有命令内部均采用编译期泛型委托记录，无任何运行时反射。
- **失效实体防崩溃**：回放时若某实体已被同批次 earlier 命令销毁，后续对它的 `Destroy`、`Add<T>`、`Set<T>`、`Remove<T>` 会安全跳过；对已有组件调用 `Add<T>` 会自动转为原地更新。
- **稳态零分配**：当 `CommandBuffer.IsEmpty == true` 且关闭统计时，`ArchRuntime.Update` 每帧保持 0 字节托管分配。

## 细粒度暂停门控 {#pause}

打开游戏暂停菜单时，你通常希望冻结 `Simulation` 里的怪物与子弹，但继续运行 `Presentation` 里的相机插值或高亮动画。`ArchRuntime` 通过 `Pause()`、`Resume()`、`SetPaused(bool)`、`IsPaused` 以及 `SetPhaseRunWhilePaused(EcsUpdatePhase, bool)` 精细控制暂停行为：

```csharp
using GFramework.Ecs.Arch;

static void TickWithPause(ArchRuntime runtime, float deltaTime)
{
    // 放行整个 Presentation 阶段在暂停期间继续更新
    runtime.SetPhaseRunWhilePaused(EcsUpdatePhase.Presentation, true);

    runtime.Pause();
    runtime.Update(deltaTime); // Simulation 被跳过；Presentation 及标记 RunWhilePaused=true 的系统照常运行
    runtime.Resume();
}
```

单个系统也可以通过 `IEcsPhaseSystem.RunWhilePaused` 或 `PhasedArchSystemAdapter<T>(..., runWhilePaused: true)` 单独放行，而无需打开整个阶段。

## 多世界管理（`IArchWorldRegistry`） {#multi-world}

当项目需要在默认主世界之外维护辅助 `World`（例如独立的物理探测世界、过场预览世界或关卡预加载暂存世界）时，使用 `IArchWorldRegistry` / `ArchWorldRegistry`：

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

- **清晰的所有权边界**：`AddArchWorldRegistry` 会以 `ownsDefaultWorld: false` 借用 DI 容器拥有的 `DefaultWorld`，避免容器退出时双重释放。
- 通过 `GetOrCreateWorld(name)` 创建（或 `RegisterWorld(name, world, ownsWorld: true)` 移交所有权）的具名世界，会在 `RemoveWorld(name, disposeIfOwned: true)` 或注册表 `Dispose()` 时自动释放；以 `ownsWorld: false` 借用的外部世界仍由调用方自行释放。

## DI 集成与可取消的 `ContextRuntimeLifetime` {#di}

在组合根中调用 `services.AddArch(...)`（`GFramework.Ecs.Arch.Extensions`）会通过 `ArchEcsModule` 一次性登记单例 `World`、`ArchCommandBuffer`、`IArchRuntime` 以及对应的 `Architecture` 生命周期参与者；随后把每个顶层系统注册为 `ISystem<float>` 单例即可：

```csharp
using System.Threading;
using Arch.Core;
using Arch.System;
using GFramework.Ecs.Arch;
using GFramework.Ecs.Arch.Extensions;
using Microsoft.Extensions.DependencyInjection;

static void ConfigureEcs(IServiceCollection services, CancellationToken shutdownToken)
{
    // 在 Godot 或其他具有主线程亲和要求的宿主中，传入主线程捕获的 SynchronizationContext.Current
    // 和可选 shutdownToken，确保初始化与停机都在拥有线程运行且宿主停泵时可安全取消。
    services.AddArch(
        options =>
        {
            options.WorldCapacity = 2048;
            options.EnableStatistics = false;
            options.Priority = 50;
        },
        hostContext: SynchronizationContext.Current,
        shutdownToken: shutdownToken);

    services.AddSingleton<ISystem<float>, MovementSimulationSystem>();
}

public sealed class MovementSimulationSystem(World world)
    : PhasedArchSystemAdapter<float>(world, EcsUpdatePhase.Simulation)
{
    protected override void OnUpdate(in float deltaTime)
    {
        // 在此处编写你的业务 Arch 查询与模拟逻辑。
    }
}
```

### 为什么异步宿主需要 `hostContext` 与 `shutdownToken`

如果 `Architecture` 中存在先行的异步启动组件（`IAsyncInitializable`），后续延续可能会落到线程池线程。把主线程的 `SynchronizationContext.Current` 传给 `AddArch` 后，`ArchEcsModule` 会自动启用 **`ContextRuntimeLifetime`**，把 `World` / 系统激活、`IArchRuntime.Initialize()` 与 `IArchRuntime.Stop()` 统一封送回主线程，确保和每帧调用 `Update(deltaTime)` 的拥有线程完全一致。

`ContextRuntimeLifetime` 在 `InitializeAsync(CancellationToken)`、`StopAsync(CancellationToken)` 以及由 `shutdownToken` 驱动的 `DestroyAsync()` / `DisposeAsync()` 上均支持协作式取消：

- 若宿主调度器在投递的回调**开始执行之前**停止泵取并取消令牌，等待会立即结束且不会再延迟执行原生逻辑；
- 若回调**已经**在宿主线程开始运行，取消操作会等待它安全收尾，绝不中途丢弃正在进行的清理工作。

### 帧统计快照

将 `ArchOptions.EnableStatistics` 设为 `true` 后，可在拥有线程调用 `runtime.GetStatistics()` 获取不可变防御性拷贝 `ArchStatisticsSnapshot`（包含 `EntityCount`、`SystemCount`、`CompletedFrames`、`FailedFrames`、`LastFrameDuration` 及各顶层系统的 `Before`/`Update`/`After`/`FailedPhase` 耗时；被暂停跳过的系统耗时为 `null`），可安全交给监控 UI 或日志线程展示。

## 核心 API 与契约 {#api-reference}

| 类型 | 命名空间 | 职责 | 线程与所有权契约 |
| --- | --- | --- | --- |
| `ArchRuntime` (`IArchRuntime`) | `GFramework.Ecs.Arch` | 五阶段调度、暂停门控、命令缓冲自动回放、失败锁定与可选帧统计 | 单一拥有线程；借用 `World` 与系统（不负责释放）；禁止重入 |
| `EcsUpdatePhase` / `IEcsPhaseSystem` / `PhasedArchSystemAdapter<T>` | `GFramework.Ecs.Arch` | 声明系统所属五阶段（`Input`..`Presentation`）与 `RunWhilePaused` | 未实现接口的系统默认 `Simulation` 且 `RunWhilePaused = false` |
| `ArchCommandBuffer` / `DeferredEntity` | `GFramework.Ecs.Arch` | 零反射记录延迟实体与组件结构变更，按 FIFO 回放 | 在拥有线程回放；含失效实体安全守卫 |
| `IArchWorldRegistry` / `ArchWorldRegistry` | `GFramework.Ecs.Arch` | 线程安全的具名 `World` 注册表，与 `DefaultWorld` 共存 | 仅释放自有世界，尊重借用世界所有权 |
| `ContextRuntimeLifetime` | `GFramework.Ecs.Arch` | 将 `IArchRuntime` 启停封送至宿主 `SynchronizationContext`，支持可取消停机 | 已开始的宿主回调会安全汇聚；未开始的等待可立即取消 |
| `ArchOptions` | `GFramework.Ecs.Arch.Abstractions` | 配置 `WorldCapacity`（默认 `1000`）、`ChunkSizeInBytes`、`MinimumEntitiesPerChunk`、`EntityCapacity`、`EnableStatistics`（默认 `false`）与 `Priority`（默认 `50`） | 注册时复制并校验 |
| `ArchEcsModule` / `ArchExtensions` | `GFramework.Ecs.Arch` / `GFramework.Ecs.Arch.Extensions` | `AddArch(...)` 与 `AddArchWorldRegistry(...)` 组合根装配入口 | 拒绝重复注册 `World` 或 `IArchRuntime` |

## 常见踩坑 {#pitfalls}

::: warning 不要在非拥有线程或系统回调内部递归调用 `ArchRuntime`
在非初始化线程调用 `Update`、`Stop`、`FlushCommandBuffer` 或 `GetStatistics`，或者在系统的 `Update` 内部递归调用 `FlushCommandBuffer()` / `Update()`，都会立即抛出 `InvalidOperationException`。结构变更请记录到 `CommandBuffer`，交由阶段边界自动回放。
:::

::: warning 不要同时把 `Group<float>` 和它的子系统都注册为顶层 `ISystem<float>`
`Arch.System.Group<float>` 是其子系统的唯一顶层所有者。只把 `Group<float>` 注册给 `ArchRuntime` 或 DI；把子系统也重复注册为顶层服务会导致同一套逻辑每帧跑两遍。
:::

::: warning 停机期间保持宿主调度器存活（或取消 `shutdownToken`）
向 `AddArch` 传入 `hostContext` 后，请保持宿主 `SynchronizationContext` 持续泵取直至 `Architecture.DestroyAsync()` 完成 `IArchRuntime.Stop()`；如果宿主已经提前退出消息循环，请取消 `shutdownToken` 以免停机无限挂起。
:::

::: warning 不要把 `DeferredEntity` 跨帧或跨 `Playback` 保留
`DeferredEntity` 占位句柄只在当前这一批命令的 `Playback` / `Clear` 之前有效。跨批次使用旧句柄会触发 `ArgumentException`；需要跨帧追踪实体时，请在创建回调或组件查询里读取真正的 `Entity`。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Arch ECS 总览","description":"回顾包依赖结构与独立/DI 两种接入路径。","href":"/ecs/index.html","badge":"总览"},
  {"title":"独立玩法规则包总览","description":"用 FixedTimestepClock 驱动确定性的 ArchRuntime.Update 固定步长循环。","href":"/game/gameplay-packages.html","badge":"时钟"},
  {"title":"应用装配与生命周期","description":"了解 AddArch 如何在 Architecture 中按顺序初始化与逆序收尾。","href":"/core/architecture.html","badge":"装配"},
  {"title":"CQRS 请求、通知与流","description":"明确离散业务命令走 CQRS、60Hz 批量模拟走 Arch ECS 的分工边界。","href":"/core/cqrs.html","badge":"架构边界"}
]' />
