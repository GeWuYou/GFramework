---
title: "通用工具"
description: "独立的数值格式化、确定性固定步长模拟时钟、内嵌规则读取、事件缓冲、确定性随机与网格坐标工具。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Gameplay.Timing", "GeWuYou.GFramework.Gameplay.Common", "GeWuYou.GFramework.Gameplay.Grid"]
host: ".NET 8/9/10"
key_apis: ["FixedTimestepClock", "FixedTimestepOptions", "FixedTimestepOverflow", "FixedTimestepState", "EmbeddedRules", "EventBuffer", "DeterministicSeed", "DeterministicRandom", "ShuffleBag<T>", "GridPoint", "FlowFieldWorkspace", "FlatAStarWorkspace", "HierarchicalGridPathfinder", "HierarchicalPathQueryWorkspace", "NumericDisplayFormatter"]
difficulty: "intermediate"
---

# 通用工具 {#overview}

将无状态计算写成普通 C# 函数，将时钟、加载器与存储通过构造函数注入需要访问运行时资源的服务。GFramework 将通用工具与引擎主循环解耦，纯领域规则与无头模拟项目可以按需单独引用最小包集。

## 入口总览

| 用途 | 入口 | 所属包 |
| --- | --- | --- |
| 紧凑与自定义数值显示 | `NumericDisplayFormatter`、`NumericDisplay`、[通用扩展方法](./extensions.md) | `GeWuYou.GFramework.Core` |
| 确定性固定步长模拟时钟 | `FixedTimestepClock`（`GFramework.Core.Time`） | `GeWuYou.GFramework.Gameplay.Timing`（`GeWuYou.GFramework.Core` 类型转发） |
| 内嵌 JSON/二进制规则读取与事件缓冲 | `EmbeddedRules`、`EventBuffer`（`GFramework.Gameplay.Common`） | `GeWuYou.GFramework.Gameplay.Common` |
| 跨平台确定性种子、伪随机数与抽签袋 | `DeterministicSeed`、`DeterministicRandom`、`ShuffleBag<T>`（`GFramework.Gameplay.Common`） | `GeWuYou.GFramework.Gameplay.Common` |
| 整数网格坐标、流场、扁平 A* 与分层 HPA* 寻路 | `GridPoint`、`FlowFieldWorkspace`、`FlatAStarWorkspace`、`HierarchicalGridPathfinder`（`GFramework.Gameplay.Grid`） | `GeWuYou.GFramework.Gameplay.Grid` |
| 本地化文本表与延迟结构化消息 | [游戏文本本地化](./localization.md) | `GeWuYou.GFramework.Core` |
| 显式表达缺席或失败 | [Option 与 Result](./functional.md) | `GeWuYou.GFramework.Core` |
| 复用对象或共享资源 | [对象池](./pool.md) · [资源租约](./resource.md) | `GeWuYou.GFramework.Core` |

以上包均支持 `net8.0`、`net9.0` 与 `net10.0`。零引擎玩法包的完整说明参见[独立玩法规则包](../game/gameplay-packages.md)。

## 固定步长模拟时钟

纯规则项目可直接安装 `GeWuYou.GFramework.Gameplay.Timing` 而无需引用 `GeWuYou.GFramework.Core`。已引用 `GeWuYou.GFramework.Core` 的项目通过 `[assembly: TypeForwardedTo(typeof(FixedTimestepClock))]` 继续沿用原 `GFramework.Core.Time` 命名空间（部署时包含同版本的 `GeWuYou.GFramework.Gameplay.Timing` 依赖即可）。

```bash
dotnet add package GeWuYou.GFramework.Gameplay.Timing
```

```csharp
using System;
using GFramework.Core.Time;

var clock = new FixedTimestepClock(new FixedTimestepOptions
{
    StepSeconds = 0.05,
    MaxStepsPerAdvance = 8,
    MaxDeltaSeconds = 0.25,
    Overflow = FixedTimestepOverflow.ClampBeforeAdvance,
    DrainOnZeroDelta = false,
});

// 喂入帧耗时并推进固定步模拟回调。
int executed = clock.AdvanceWhile(0.15, stepSeconds =>
{
    Console.WriteLine($"Step {clock.TotalSteps}, dt={stepSeconds}");
    // 返回 false 可提前中止本帧，未消费积压保留在时钟内。
    return clock.TotalSteps < 2;
});

// 捕获并恢复完整运行态，包括多步积压、TimeScale 与 IsPaused。
FixedTimestepState snapshot = clock.CaptureState();
clock.RestoreState(snapshot);

Console.WriteLine($"Executed={executed}, Remaining={clock.Accumulator:F3}, Alpha={clock.InterpolationAlpha:F2}");
```

### 溢出与积压策略

输入帧耗时 `deltaSeconds` 会**先**按 `MaxDeltaSeconds` 限幅，**再**乘以 `TimeScale`。暂停期间（`IsPaused == true`）或 `TimeScale == 0` 时不新增累积时间。

| `FixedTimestepOverflow` | 追帧达到 `MaxStepsPerAdvance` 且仍剩完整步时的行为 |
| --- | --- |
| `DropOverflow`（默认） | 余量不足一步时保留；达到追帧上限且仍剩完整步时丢弃全部溢出余量。 |
| `KeepOneStep` | 最多保留一个 `StepSeconds` 的余量。 |
| `ClampBeforeAdvance` | 在进入步进循环前将总可用时间限制为 `MaxStepsPerAdvance * StepSeconds`。 |

补充契约：

- **`AdvanceWhile`**：回调返回 `false`（或在回调内暂停/重置时钟）时，已执行的步计入返回总数，剩余时间留在 `Accumulator` 中。
- **`DrainOnZeroDelta`**：设为 `true` 时，传入 `0.0` 秒也可继续排空已有积压；默认 `false` 时 `0.0` 秒直接返回 `0`。
- **`Reset` 与 `RestoreState`**：`Reset(totalSteps, accumulator)` 仅接受 `0 <= accumulator < StepSeconds` 的不足一步余量；恢复暂停中残留的多步积压应使用 `RestoreState(FixedTimestepState)` 且保持相同 `StepSeconds`。升级回放版本时，建议先比对边界帧的步数与事件顺序。

## 内嵌规则、事件缓冲与确定性随机

安装 `GeWuYou.GFramework.Gameplay.Common` 获取零依赖的内嵌规则读取、事件抽取与纯托管确定性随机工具：

```bash
dotnet add package GeWuYou.GFramework.Gameplay.Common
```

- **`EmbeddedRules.ReadBytes(assembly, name)` 与 `ReadJson<T>(assembly, name, options, validate)`**：按资源所属程序集与含命名空间的完整逻辑资源名读取内嵌资源，不持有流或全局状态。需要内容指纹时对 `ReadBytes` 原始字节计算哈希；业务校验可通过 `validate` 回调在返回前执行。
- **`EventBuffer.Drain<T>(IList<T> events)`**：将调用方拥有的有序列表拷贝为独立的 `T[]` 批次并清空原列表（保留容量）。应在模拟会话的同步边界内调用。
- **`DeterministicSeed`**：基于 FNV-1a 与 Murmur3（`Mix32`）/ SplitMix64（`Mix64`）雪崩终结混合的跨进程、跨平台确定性种子派生工具，支持整数（`Combine`、`Combine64`）与 UTF-8 字符串（`FromString`、`FromString64`）。与 `string.GetHashCode()` 不同，输出在进程重启和不同架构间始终一致。
- **`DeterministicRandom`**：轻量级零分配 SplitMix64 确定性伪随机数发生器，提供无偏 `NextInt`、`NextUInt64`、`NextSingle`、`NextDouble`，支持通过 `CaptureState()` / `RestoreState(DeterministicRandomState)` 无损存档与回放断点恢复。
- **`ShuffleBag<T>`**：基于 `DeterministicRandom` 与 Fisher-Yates 洗牌算法的无放回抽签袋。整轮耗尽自动重洗；当 `avoidConsecutiveRepeat` 为 `true`（默认）且袋内存在不同元素时，会在新一轮自动交换首项以避免相邻两轮首尾连续重复。

```csharp
using System;
using System.Collections.Generic;
using GFramework.Gameplay.Common;

// 从可读局号派生隔离的确定性子系统种子。
ulong runSeed = DeterministicSeed.FromString64("DAILY-2026-04-15");
ulong lootSeed = DeterministicSeed.Combine64(runSeed, 1UL, 42UL);

var rng = new DeterministicRandom(lootSeed);
DeterministicRandomState checkpoint = rng.CaptureState();
int rollA = rng.NextInt(1, 101);

rng.RestoreState(checkpoint);
int rollB = rng.NextInt(1, 101); // 严格等于 rollA

var bag = new ShuffleBag<string>(["fire", "ice", "lightning"], seed: lootSeed);
string firstDraw = bag.Next();

// 将有序模拟事件列表抽取为独立快照数组。
var pendingEvents = new List<string> { "Spawned", "Hit" };
string[] batch = EventBuffer.Drain(pendingEvents);
Console.WriteLine($"Rolls={rollA}/{rollB}, Draw={firstDraw}, Batch={batch.Length}, Pending={pendingEvents.Count}");
```

## 网格坐标

安装 `GeWuYou.GFramework.Gameplay.Grid` 使用轻量级二维整数网格坐标：

```bash
dotnet add package GeWuYou.GFramework.Gameplay.Grid
```

`GridPoint(int X, int Y)` 是 `readonly record struct`，提供溢出检查平移（`Offset`）、曼哈顿距离（`ManhattanTo`）、切比雪夫距离（`ChebyshevTo`）、欧氏距离平方（`DistanceSquaredTo`），以及零分配的四方向邻居写入 `WriteNeighbors(Span<GridPoint>)`——按固定顺序依次写入**右 `(X+1, Y)`**、**左 `(X-1, Y)`**、**下 `(X, Y+1)`**、**上 `(X, Y-1)`**。地图边界、障碍物与存档结构由调用方自行定义。

```csharp
using System;
using GFramework.Gameplay.Grid;

var origin = new GridPoint(3, 4);
var target = origin.Offset(2, -1); // (5, 3)
int manhattan = origin.ManhattanTo(target);           // 3
int chebyshev = origin.ChebyshevTo(target);           // 2
int distSq = origin.DistanceSquaredTo(target);        // 5

Span<GridPoint> neighbors = stackalloc GridPoint[4];
origin.WriteNeighbors(neighbors); // (4,4), (2,4), (3,5), (3,3)
Console.WriteLine($"M={manhattan}, C={chebyshev}, D2={distSq}, Right={neighbors[0]}");
```

### 流场、扁平 A* 与分层寻路选型

`FlowFieldWorkspace` 复用扁平数组计算多源正交距离场，支持活动矩形裁剪（`activeBounds`）、带正整数进入代价的反向加权距离场（`ComputeWeighted`，常规代价使用 Dial 环形桶、高 `maxStepCost` 自动回退二叉堆 Dijkstra；从邻格迈向目标格时支付目标邻格的进入代价，因此 `GetDistance` 返回到最近目标的最小剩余代价）、无权距离场增量松弛（`OpenRegion` / `OpenRegions`，严格遵守最近一次 `Compute` 的活动边界并在加权场上抛出 `InvalidOperationException`）、零分配泛型 `TState` 重载以及可选的方向向量缓存烘焙（`BakeDirections` / `TryGetBakedDirection`）。

`FlatAStarWorkspace` 使用代际时间戳重置与 64 位打包最小二叉堆，支持 4/8 方向移动、防穿角、整数代价倍率、节点评估预算、`activeBounds` 裁剪，以及 `List<GridPoint>` / `Span<GridPoint>` 零稳态分配输出。

`HierarchicalGridPathfinder` 实现纯 C# 且兼容 AOT 的 HPA*（分层 A*）四方向加权寻路（`byte` 代价：`0` 表示阻挡，`1..255` 表示进入步进代价）。它将大地图划分为固定边长的簇、在共享边界提取最优入口并打包为不可变 CSR 抽象图快照；动态改动可通过 `SetCellCost` + `RebuildDirtyClusters()` 仅重算受影响的脏簇与共享边界，配合调用方独立的 `HierarchicalPathQueryWorkspace` 实现无锁线程安全且稳态零托管堆分配的点对点长距离查询。

| 场景 | 推荐类型 | 核心特点 |
| --- | --- | --- |
| 大量单位共享少数目标 | `FlowFieldWorkspace` | 一次构建距离场供全体单位采样方向，支持反向加权与方向烘焙。 |
| 中小地图、严格全局最优或含 8 方向移动 | `FlatAStarWorkspace` | 代际时间戳重置、64 位打包最小堆、防穿角与 `activeBounds` 裁剪。 |
| 大尺寸四方向加权网格的长距离高频点对点查询 | `HierarchicalGridPathfinder` | 分层 CSR 抽象图 + 脏簇增量重建 + 独立工作区无锁并发零分配查询。 |

```csharp
using System;
using System.Collections.Generic;
using GFramework.Gameplay.Grid;

var flow = new FlowFieldWorkspace(8, 8);
GridPoint[] goals = [new(0, 0), new(7, 7)];
flow.Compute(goals, static (_, _) => true, new GridRect(0, 0, 8, 8));
flow.OpenRegions([new GridRect(3, 3, 2, 2)], static (_, _) => true); // 仅适用于无权场并遵守 activeBounds
flow.BakeDirections();
bool hasDir = flow.TryGetBakedDirection(2, 2, out float dx, out float dy);

flow.ComputeWeighted(goals, static (_, _) => true, static (x, y) => x == 4 ? 10 : 1, maxStepCost: 31);
var weightedDir = flow.GetCellDirection(3, 0);

var astar = new FlatAStarWorkspace(8, 8);
var path = new List<GridPoint>(32);
bool found = astar.TryFindPath(
    new GridPoint(0, 0),
    new GridPoint(7, 7),
    static (_, _) => true,
    path,
    allowDiagonal: true,
    preventCornerCutting: true,
    getStepCost: static (x, y) => x == 4 ? 5 : 1,
    maxEvaluatedNodes: 256,
    activeBounds: new GridRect(0, 0, 8, 8));

var hpa = new HierarchicalGridPathfinder(128, 128, clusterSize: 32, maxEntranceWidth: 16);
hpa.LoadPassability(static (x, y) => !(x == 64 && y is >= 10 and <= 90));
hpa.Build();
var hpaWorkspace = hpa.CreateQueryWorkspace();
var hpaPath = new List<GridPoint>(256);
bool hpaFound = hpa.TryFindPath(new GridPoint(4, 20), new GridPoint(120, 80), hpaWorkspace, hpaPath);
hpa.SetCellCost(64, 50, 1);
int rebuiltClusters = hpa.RebuildDirtyClusters();

Console.WriteLine($"Baked={hasDir} ({dx},{dy}), WeightedDir={weightedDir}, Found={found}, Steps={path.Count}, Hpa={hpaFound} ({hpaPath.Count}), Rebuilt={rebuiltClusters}");
```

## 核心 API 与契约

| API | 命名空间 | 职责 | 线程模型与所有权 |
| --- | --- | --- | --- |
| `FixedTimestepClock` | `GFramework.Core.Time` | 固定步长累加器，提供 `Advance`、`AdvanceWhile`、`CaptureState`、`RestoreState`、`Reset` 与 `InterpolationAlpha`。 | 不含内部锁；应由所属模拟会话在单线程或外层同步边界内驱动。 |
| `EmbeddedRules` / `EventBuffer` | `GFramework.Gameplay.Common` | 无状态内嵌资源读取器与调用方列表批次抽取器（`Drain` / 零分配 `DrainTo`）。 | 若事件列表存在并发读写，`EventBuffer.Drain` 与 `DrainTo` 需在外部锁内调用。 |
| `DeterministicSeed` / `DeterministicRandom` / `ShuffleBag<T>` | `GFramework.Gameplay.Common` | 跨平台确定性种子派生、SplitMix64 伪随机数发生器与防连重抽签袋。 | 非加密安全；`DeterministicRandom` 与 `ShuffleBag<T>` 持有可变状态，非线程安全。 |
| `GridPoint` | `GFramework.Gameplay.Grid` | 不可变二维整数坐标，带溢出检查的距离计算与 `WriteNeighbors`。 | 纯值类型；`Int32` 溢出抛出 `OverflowException`，目标缓冲区长度不足 4 抛出 `ArgumentException`。 |
| `FlowFieldWorkspace` | `GFramework.Gameplay.Grid` | 可复用多源正交流场：`Compute`（可选 `activeBounds`）、`ComputeWeighted`、`OpenRegion`/`OpenRegions`（无权场且遵守 `activeBounds`）、`TState` 重载、`BakeDirections`。 | 非线程安全；每个线程或工作单元应持有独立实例。 |
| `FlatAStarWorkspace` | `GFramework.Gameplay.Grid` | 可复用扁平数组 A* 寻路，支持 4/8 方向、防穿角、代价倍率、评估预算、活动边界与 `List`/`Span` 输出。 | 非线程安全；预热后配合非捕获委托实现零稳态堆分配。 |
| `HierarchicalGridPathfinder` / `HierarchicalPathQueryWorkspace` | `GFramework.Gameplay.Grid` | 四方向加权网格 HPA* 分层寻路、脏簇增量重建与抽象航点查询（`TryFindAbstractPath`）。 | 不可变快照支持多线程独立工作区无锁并发只读与零稳态分配；写操作需外部同步。 |
| `NumericDisplayFormatter` | `GFramework.Core.Utility.Numeric` | 按后缀规则（默认 `NumericSuffixFormatRule.InternationalCompact`）格式化 `INumber<T>`。 | 构造后无状态，可安全并发调用。 |

## 常见陷阱与最佳实践

::: warning 切勿将 `DeterministicRandom` 用于安全或加密场景
`DeterministicRandom` 与 `DeterministicSeed` 面向可复现的玩法模拟与回放，**不具备**密码学安全性。请勿用于认证令牌、会话 ID 或密钥生成。
:::

::: warning 不要用 `string.GetHashCode()` 生成回放种子
.NET 会在每次进程启动时随机化 `string.GetHashCode()`。由关卡名或玩家输入码派生种子时，请务必使用 `DeterministicSeed.FromString` 或 `FromString64`。
:::

::: warning `RestoreState` 要求步长严格一致
若 `state.StepSeconds != clock.StepSeconds`，`FixedTimestepClock.RestoreState(state)` 会抛出 `ArgumentOutOfRangeException`，防止不同帧率/步长配置下的快照静默导致物理漂移。
:::

## 相关主题

- [独立玩法规则包](../game/gameplay-packages.md) — 含 `StatEvaluator` 在内的全部零引擎 `GFramework.Gameplay.*` 包总览。
- [通用扩展方法](./extensions.md) — `ToCompactString`、`ToDisplayString`、`ArrayPoolExtensions` 与 `SpanExtensions`。
- [游戏文本本地化](./localization.md) — 文本表与 `LocalizedMessage`。
- [Option 与 Result](./functional.md) — 函数式缺席与失败处理。
