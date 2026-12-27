---
title: "GFramework.Ecs.Arch.Abstractions API 参考"
description: "GeWuYou.GFramework.Ecs.Arch.Abstractions 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Ecs.Arch.Abstractions"
doc_type: "reference"
generated: true
---

# GFramework.Ecs.Arch.Abstractions API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Ecs.Arch.Abstractions` |
| 程序集 | `GFramework.Ecs.Arch.Abstractions` |
| 目标框架 | `netstandard2.1` |
| 命名空间数 | 1 |
| 已记录类型数 | 6 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-ecs-arch-abstractions)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Ecs.Arch.Abstractions`](#ns-gframework-ecs-arch-abstractions) | 6 |

## `GFramework.Ecs.Arch.Abstractions` {#ns-gframework-ecs-arch-abstractions}

### `ArchOptions` {#type-gframework-ecs-arch-abstractions-archoptions}

`public sealed class ArchOptions`

Arch ECS 配置选项

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchOptions()` | — |
| 属性 | `bool EnableStatistics { get; set; }` | 是否启用宿主线程采集的帧和顶层系统统计；默认关闭 |
| 属性 | `int ChunkSizeInBytes { get; set; }` | 单个 Chunk 的基础字节大小；默认 `16384`（与 Arch 2.2.0 默认值一致）。 |
| 属性 | `int EntityCapacity { get; set; }` | World 初始实体容量；默认 `64`（与 Arch 2.2.0 默认值一致）。 |
| 属性 | `int MinimumEntitiesPerChunk { get; set; }` | 每个 Chunk 至少容纳的实体数量；默认 `100`（与 Arch 2.2.0 默认值一致）。 |
| 属性 | `int Priority { get; set; }` | Architecture 中运行时的启动顺序；系统排序由 IPrioritized 决定 |
| 属性 | `int WorldCapacity { get; set; }` | World 初始 archetype 容量。 |

### `ArchStatisticsSnapshot` {#type-gframework-ecs-arch-abstractions-archstatisticssnapshot}

`public sealed class ArchStatisticsSnapshot`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchStatisticsSnapshot(int entityCount, long completedFrames, long failedFrames, TimeSpan lastFrameDuration, IEnumerable<ArchSystemStatistics> systems)` | — |
| 属性 | `int EntityCount { get; }` | — |
| 属性 | `int SystemCount { get; }` | — |
| 属性 | `IReadOnlyList<ArchSystemStatistics> Systems { get; }` | — |
| 属性 | `long CompletedFrames { get; }` | — |
| 属性 | `long FailedFrames { get; }` | — |
| 属性 | `TimeSpan LastFrameDuration { get; }` | — |

### `ArchSystemStatistics` {#type-gframework-ecs-arch-abstractions-archsystemstatistics}

`public sealed class ArchSystemStatistics`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchSystemStatistics(int index, string systemType, TimeSpan? beforeUpdateDuration, TimeSpan? updateDuration, TimeSpan? afterUpdateDuration, ArchUpdatePhase? failedPhase)` | — |
| 属性 | `ArchUpdatePhase? FailedPhase { get; }` | — |
| 属性 | `bool Completed { get; }` | — |
| 属性 | `int Index { get; }` | — |
| 属性 | `string SystemType { get; }` | — |
| 属性 | `TimeSpan? AfterUpdateDuration { get; }` | — |
| 属性 | `TimeSpan? BeforeUpdateDuration { get; }` | — |
| 属性 | `TimeSpan? UpdateDuration { get; }` | — |

### `ArchUpdatePhase` {#type-gframework-ecs-arch-abstractions-archupdatephase}

`public enum ArchUpdatePhase`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `AfterUpdate` | — |
| 字段 | `BeforeUpdate` | — |
| 字段 | `Update` | — |

### `IArchRuntime` {#type-gframework-ecs-arch-abstractions-iarchruntime}

`public interface IArchRuntime`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ArchStatisticsSnapshot? GetStatistics()` | — |
| 方法 | `void Initialize()` | — |
| 方法 | `void Stop()` | — |
| 方法 | `void Update(float deltaTime)` | — |

### `IArchSystemAdapter<T>` {#type-gframework-ecs-arch-abstractions-iarchsystemadapter-1}

`public interface IArchSystemAdapter<T>`

Arch 系统适配器接口 - 通过显式 World 依赖桥接 Arch.System.ISystem&lt;T&gt;

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void Update(in T t)` | 更新系统 |
