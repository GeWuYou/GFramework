---
title: "Arch ECS"
description: "在独立宿主、标准 DI 容器或 Godot 主循环中确定性地驱动 Arch.Core.World 与原生 Arch.System 系统。"
packages: ["GeWuYou.GFramework.Ecs.Arch", "GeWuYou.GFramework.Ecs.Arch.Abstractions"]
host: ".NET 10"
key_apis: ["IArchRuntime", "ArchRuntime", "ArchOptions", "ArchEcsModule", "ArchExtensions", "ArchStatisticsSnapshot", "IArchSystemAdapter<T>"]
difficulty: "intermediate"
---

# Arch ECS {#overview}

GFramework 的 Arch ECS 集成围绕 [Arch](https://github.com/genaray/Arch)（`Arch.Core.World` 与 `Arch.System.ISystem<float>`）提供确定性的宿主驱动运行时 `IArchRuntime`，统一约束宿主线程亲和、按优先级排序的三阶段帧更新、失败隔离停机，以及默认零开销的可选帧统计快照。

## 相关 NuGet 包

| NuGet 包 | 目标框架 | 依赖项 | 职责 |
| --- | --- | --- | --- |
| `GeWuYou.GFramework.Ecs.Arch.Abstractions` | `net10.0` | `Core.Abstractions` | 供共享领域库引用的契约（`IArchRuntime`、`ArchOptions`、`ArchUpdatePhase`、`ArchStatisticsSnapshot`、`ArchSystemStatistics`、`IArchSystemAdapter<T>`） |
| `GeWuYou.GFramework.Ecs.Arch` | `net10.0` | `Core`、`Ecs.Arch.Abstractions`、`Arch`、`Arch.System` | `ArchRuntime`、`ArchEcsModule`、`AddArch` DI 扩展、`ArchSystemAdapter`、`ArchCommandBuffer` 与 `IArchWorldRegistry` |

## 两种接入模式

| 模式 | 适用场景 | 所有权边界 |
| --- | --- | --- |
| 直接构造（`new ArchRuntime(world, systems, options)`） | 无头模拟、基准测试、单元测试或不引入 DI 的宿主 | `ArchRuntime` 仅借用 `World` 与系统，不负责释放；调用方依次执行 `Stop()`、释放系统、最后释放 `World` |
| 标准 DI / `Architecture`（`services.AddArch(...)`） | 与 Game 层或 Godot 服务协同装配的应用 | DI 容器持有单例 `World`、系统与 `IArchRuntime`；`ArchEcsModule` 注册启停生命周期（可选通过 `hostContext` 封送至宿主线程） |

::: tip 保持原生 Arch 热路径零额外分配
当 `ArchOptions.EnableStatistics` 为 `false`（默认值）时，`ArchRuntime.Update(deltaTime)` 直接走原生调用路径，不调用高精度计时器，也不产生每帧统计分配。
:::

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "运行 Arch ECS 系统", "description": "深入了解直接装配、三阶段更新、Group 所有权、DI 配置与 SynchronizationContext 线程封送。", "href": "/ecs/arch", "badge": "指南"},
  {"title": "独立玩法规则包总览", "description": "将 FixedTimestepClock 与 StatEvaluator 接入你的 Arch 模拟主循环。", "href": "/game/gameplay-packages", "badge": "玩法"}
]' />
