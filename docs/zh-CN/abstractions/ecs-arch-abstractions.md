---
title: "Arch ECS 接口契约"
description: "GeWuYou.GFramework.Ecs.Arch.Abstractions 运行时、系统适配器与统计快照契约速查。"
packages:
  - "GeWuYou.GFramework.Ecs.Arch.Abstractions"
  - "GeWuYou.GFramework.Core.Abstractions"
host: "any-dotnet-netstandard21"
key_apis:
  - "IArchRuntime"
  - "IArchSystemAdapter<T>"
  - "ArchOptions"
  - "ArchUpdatePhase"
  - "ArchStatisticsSnapshot"
difficulty: "intermediate"
---

# Arch ECS 接口 {#overview}

`GeWuYou.GFramework.Ecs.Arch.Abstractions`（`netstandard2.1`）定义了宿主与 `GeWuYou.GFramework.Ecs.Arch` 之间共享的 ECS 运行时契约、更新阶段模型、配置选项与诊断统计快照。

当宿主模块或诊断工具需要驱动 ECS 更新、读取统计信息或注册系统适配器，但不想直接耦合具体的 `Arch` 实现包时，可直接引用此契约包。

```bash
dotnet add package GeWuYou.GFramework.Ecs.Arch.Abstractions
```

**包依赖**：`GeWuYou.GFramework.Core.Abstractions`。

## 契约地图（`GFramework.Ecs.Arch.Abstractions`） {#contract-map}

| 类型 | 类别 | 职责 |
| --- | --- | --- |
| `IArchRuntime` | 接口 | 由宿主驱动的 ECS 运行时入口，负责分阶段推进系统、管理世界生命周期并输出统计快照。 |
| `IArchSystemAdapter<T>` | 接口 | 将强类型 ECS 系统 `T` 桥接到 `IArchRuntime` 的调度与更新阶段。 |
| `ArchUpdatePhase` | 枚举 | 划分 ECS 系统执行阶段，使宿主能精确控制模拟、固定步长与表现同步顺序。 |
| `ArchOptions` | 配置类 | 在组合阶段配置 ECS 世界初始化、调度策略与统计采集选项。 |
| `ArchStatisticsSnapshot` | 快照记录 | 不可变的 ECS 运行时性能与执行统计快照。 |
| `ArchSystemStatistics` | 快照记录 | 包含在 `ArchStatisticsSnapshot` 中的单系统耗时与调用次数统计。 |

## 所有权边界 {#ownership}

- **宿主掌控调度节奏**：`IArchRuntime` 不会在后台偷偷启动独立游戏循环线程；由宿主（如 Godot 的 `_Process` / `_PhysicsProcess` 或独立服务器主循环）显式决定各 `ArchUpdatePhase` 何时步进以及何时停机销毁。
- **确定性测试友好**：借助显式宿主驱动模型，单元测试可以用固定时间步长同步推进 ECS 模拟。

## 相关文档 {#related}

- [运行 Arch ECS 系统](../ecs/arch.md)
- [Arch ECS 概览](../ecs/index.md)
- [抽象契约概览](./index.md)
