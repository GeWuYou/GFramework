---
title: "GFramework.Ecs.Arch.Abstractions API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Ecs.Arch.Abstractions."
packages:
  - "GeWuYou.GFramework.Ecs.Arch.Abstractions"
doc_type: "reference"
generated: true
---

# GFramework.Ecs.Arch.Abstractions {#overview}

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Ecs.Arch.Abstractions` |
| Assembly | `GFramework.Ecs.Arch.Abstractions` |
| Target Frameworks | `netstandard2.1` |
| Namespaces | 1 |
| Documented Types | 6 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-ecs-arch-abstractions) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Ecs.Arch.Abstractions`](#ns-gframework-ecs-arch-abstractions) | 6 |

## `GFramework.Ecs.Arch.Abstractions` {#ns-gframework-ecs-arch-abstractions}

### `ArchOptions` {#type-gframework-ecs-arch-abstractions-archoptions}

`public sealed class ArchOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ArchOptions()` | — |
| Property | `bool EnableStatistics { get; set; }` | — |
| Property | `int ChunkSizeInBytes { get; set; }` | — |
| Property | `int EntityCapacity { get; set; }` | — |
| Property | `int MinimumEntitiesPerChunk { get; set; }` | — |
| Property | `int Priority { get; set; }` | — |
| Property | `int WorldCapacity { get; set; }` | — |

### `ArchStatisticsSnapshot` {#type-gframework-ecs-arch-abstractions-archstatisticssnapshot}

`public sealed class ArchStatisticsSnapshot`

An immutable copy of counters and the latest attempted frame, safe to publish to another thread.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ArchStatisticsSnapshot(int entityCount, long completedFrames, long failedFrames, TimeSpan lastFrameDuration, IEnumerable<ArchSystemStatistics> systems)` | An immutable copy of counters and the latest attempted frame, safe to publish to another thread. |
| Property | `int EntityCount { get; }` | Entity count observed when the snapshot was captured, or at stop after runtime shutdown. |
| Property | `int SystemCount { get; }` | Number of systems registered directly with this runtime. |
| Property | `IReadOnlyList<ArchSystemStatistics> Systems { get; }` | A defensive read-only copy of the latest phase measurements. |
| Property | `long CompletedFrames { get; }` | Frames that completed all three phases. |
| Property | `long FailedFrames { get; }` | Frames terminated by a callback exception. |
| Property | `TimeSpan LastFrameDuration { get; }` | Total wall-clock duration of the latest attempted frame. |

### `ArchSystemStatistics` {#type-gframework-ecs-arch-abstractions-archsystemstatistics}

`public sealed class ArchSystemStatistics`

Immutable measurements of one top-level system; Group timings include its children.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ArchSystemStatistics(int index, string systemType, TimeSpan? beforeUpdateDuration, TimeSpan? updateDuration, TimeSpan? afterUpdateDuration, ArchUpdatePhase? failedPhase)` | Immutable measurements of one top-level system; Group timings include its children. |
| Property | `ArchUpdatePhase? FailedPhase { get; }` | The failed phase, or null when this system has not failed. |
| Property | `bool Completed { get; }` | Whether all three phases completed successfully in the measured frame. |
| Property | `int Index { get; }` | The stable position in the ordered top-level system list. |
| Property | `string SystemType { get; }` | The system type name; nested Group children are not separately instrumented. |
| Property | `TimeSpan? AfterUpdateDuration { get; }` | Elapsed post-update time, including a failing callback, or null when skipped. |
| Property | `TimeSpan? BeforeUpdateDuration { get; }` | Elapsed pre-update time, including a failing callback, or null when skipped. |
| Property | `TimeSpan? UpdateDuration { get; }` | Elapsed update time, including a failing callback, or null when skipped. |

### `ArchUpdatePhase` {#type-gframework-ecs-arch-abstractions-archupdatephase}

`public enum ArchUpdatePhase`

The native system callback measured or reported as failed.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `AfterUpdate` | The post-update callback. |
| Field | `BeforeUpdate` | The pre-update callback. |
| Field | `Update` | The main update callback. |

### `IArchRuntime` {#type-gframework-ecs-arch-abstractions-iarchruntime}

`public interface IArchRuntime`

Drives one borrowed World and its ordered native systems on the owning host thread.

> The runtime owns business start/stop, not final resource disposal. A composition root owns the World and systems. Instances cannot restart after failure or stop; callers must join frame work before stopping.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ArchStatisticsSnapshot? GetStatistics()` | Copies the latest frame measurements; disabled statistics return null without reading a timer. Returns: An immutable snapshot, or null when statistics were not enabled at construction. |
| Method | `void Initialize()` | Initializes once in stable priority order; failed attempts still participate in Stop. |
| Method | `void Stop()` | Stops attempted systems in reverse order, aggregating errors without disposing dependencies. |
| Method | `void Update(float deltaTime)` | Runs all BeforeUpdate, then all Update, then all AfterUpdate callbacks. |

### `IArchSystemAdapter<T>` {#type-gframework-ecs-arch-abstractions-iarchsystemadapter-1}

`public interface IArchSystemAdapter<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void Update(in T t)` | — |
