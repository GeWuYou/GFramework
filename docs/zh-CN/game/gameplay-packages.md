---
title: "独立玩法规则包总览"
description: "在纯 C# 领域工程或无头模拟中独立使用 Stats、Timing、Grid 与 Common 规则包，零引擎与容器依赖。"
packages: ["GeWuYou.GFramework.Gameplay.Stats", "GeWuYou.GFramework.Gameplay.Timing", "GeWuYou.GFramework.Gameplay.Grid", "GeWuYou.GFramework.Gameplay.Common"]
host: ".NET 8/9/10"
key_apis: ["StatEvaluator", "StatContainer", "StatModifierHandle", "StatContainerSnapshot", "FixedTimestepClock", "FixedTimestepOptions", "CooldownSet<TKey>", "TimedEffectTracker<TKey>", "ActionClock<TActorId>", "InputBuffer", "InputBuffer<TAction>", "CoyoteTime", "GridPoint", "GridFootprint", "CircleSpanCache", "UniformSpatialHashGrid<TItem>", "SparseRowGrid<T>", "GridLineOfSight", "GridVisibilityMask", "FlatAStarWorkspace", "FlowFieldWorkspace", "GameplayTag", "GameplayTagSet", "GameplayTagQuery", "GameplayTagQueryBuilder", "EmbeddedRules", "EventBuffer", "DeterministicSeed", "DeterministicRandom", "ShuffleBag<T>", "FrameBudgetOptions", "BoundedExpressionEvaluator", "SlashCommandRegistry"]
difficulty: "beginner"
---

# 独立玩法规则包总览 {#overview}

`GFramework.Gameplay.*` 系列包对游戏引擎、DI 容器、序列化框架和源码生成器均为**零依赖**，面向 `net8.0;net9.0;net10.0` 纯 CLR 值与类型，适合直接引入无头战斗模拟、权威联机服务器、单元测试与共享规则库。

| NuGet 包 | 命名空间 | 职责 |
| --- | --- | --- |
| `GeWuYou.GFramework.Gameplay.Stats` | `GFramework.Gameplay.Stats` | 有序、零堆分配的数值修饰求值（`StatEvaluator`）以及带分桶排序、按属性脏标记缓存、句柄/来源清理与不可变快照的有状态属性容器 `StatContainer`（支持 Native AOT；见[游戏属性求值](./gameplay-stats.md)） |
| `GeWuYou.GFramework.Gameplay.Timing` | `GFramework.Core.Time` | 确定性固定步长时钟（`FixedTimestepClock`）、冷却集合（`CooldownSet<TKey>`）、定时状态效果追踪（`TimedEffectTracker<TKey>`）、回合/ATB 行动时钟（`ActionClock<TActorId>`）、输入缓冲（`InputBuffer` / `InputBuffer<TAction>`）与土狼时间窗口（`CoyoteTime`），支持 Native AOT |
| `GeWuYou.GFramework.Gameplay.Grid` | `GFramework.Gameplay.Grid` | 整数坐标 `GridPoint`、连续几何/分离 `GridFootprint`、圆盘行跨度缓存 `CircleSpanCache`、均匀空间哈希 `UniformSpatialHashGrid<TItem>`、惰性稀疏行网格 `SparseRowGrid<T>`、视线/视野 `GridLineOfSight` + `GridVisibilityMask`、多目标 A* `FlatAStarWorkspace` 与加权增量流场 `FlowFieldWorkspace` |
| `GeWuYou.GFramework.Gameplay.Common` | `GFramework.Gameplay.Common` | 层级玩法标签（`GameplayTag` / `GameplayTagSet` / `GameplayTagQuery`）、AOT 源生成 `EmbeddedRules`、`EventBuffer`、`DeterministicSeed`、`DeterministicRandom`（含 `NextRange`/`NextChance`/`Pick`/`Shuffle`/`PickWeightedIndex`）、可快照 `ShuffleBag<T>`、`FrameBudgetOptions.ForRefreshRate`、有界表达式求值 `BoundedExpressionEvaluator` 与带隐藏/参数补全的 `SlashCommandRegistry` |

::: tip `Gameplay.Timing` 的命名空间约定
`GeWuYou.GFramework.Gameplay.Timing` 有意保留 `GFramework.Core.Time` 作为 `FixedTimestepClock`、`FixedTimestepOptions`、`FixedTimestepOverflow` 与 `FixedTimestepState` 的公开命名空间，以兼容核心层与独立消费方。
:::

## 属性求值（`GeWuYou.GFramework.Gameplay.Stats`）

按调用方决定的顺序组合 `StatOperation`（`Add`、`PercentAdd`、`Multiply`、`Min`、`Max`、`Override`）：热路径 `StatEvaluator.Evaluate` 保持零堆分配，UI 面板或检视器需要展示每步增量与来源标签时可调用 `StatEvaluator.EvaluateWithTrace` 或 `EvaluateWithSourceTrace`。

对于实体级属性面板，可直接使用基于 `StatEvaluator` 构建的有状态分桶属性容器 `StatContainer`，提供基础值管理、句柄追踪（`StatModifierHandle`）、按来源批量移除（`ClearSource`）、按属性粒度的脏标记缓存、明细追踪（`EvaluateWithTrace`）以及不可变快照导出（`StatContainerSnapshot`）：

```csharp
using GFramework.Gameplay.Stats;

var stats = new StatContainer();
stats.SetBaseValue("Attack", 100f);

var sword = stats.AddModifier(
    "Attack",
    StatOperation.Add(20f),
    new StatOperationSource("Iron Sword", SourceId: "gear.sword", Category: "Equipment"));
stats.AddModifier(
    "Attack",
    StatOperation.PercentAdd(0.25f),
    new StatOperationSource("Battle Shout", SourceId: "buff.shout", Category: "Buff"));

float attack = stats.GetValue("Attack", out StatEvaluationTrace trace); // 150
StatContainerSnapshot snapshot = stats.CaptureSnapshot();

stats.RemoveModifier(sword);
stats.ClearSource("buff.shout");
```

完整指南与 `Samples/TurnBasedStats` 示例见[游戏属性求值](./gameplay-stats.md)。

## 固定步长时钟（`GeWuYou.GFramework.Gameplay.Timing`）

`FixedTimestepClock` 将可变帧耗时稳定切片为确定性固定逻辑步长，并通过追帧上限防止卡顿后的“死亡螺旋”。

```csharp
using GFramework.Core.Time;

var clock = new FixedTimestepClock(new FixedTimestepOptions
{
    StepSeconds = 1.0 / 60.0,
    MaxStepsPerAdvance = 4,
    MaxDeltaSeconds = 0.25,
    Overflow = FixedTimestepOverflow.DropOverflow
});

int executed = clock.Advance(frameDeltaSeconds, dt => StepSimulation(dt));
double alpha = clock.InterpolationAlpha; // [0, 1] 渲染插值比例

// 为局内断点存档或确定性回放捕获/恢复时钟状态
FixedTimestepState snapshot = clock.CaptureState();
clock.RestoreState(snapshot);
```

- **推进方式**：`Advance(delta)` 返回应执行步数；`Advance(delta, Action<double>)` 逐步回调；`AdvanceWhile(delta, Func<double, bool>)` 可在对局结束或暂停时提前中止本帧并保留剩余积压。
- **积压溢出策略（`FixedTimestepOverflow`）**：
  - `DropOverflow`（默认）：余量不足一步时保留，超出 `MaxStepsPerAdvance` 的多余积压丢弃。
  - `KeepOneStep`：触及追帧上限后最多保留一个完整步长的余量。
  - `ClampBeforeAdvance`：在推进前就将可用时长限制为 `MaxStepsPerAdvance * StepSeconds`。
- **线程约束**：`FixedTimestepClock` 不含内部锁，应由模拟会话在单一线程或外层同步边界内驱动；亦可通过带 `maxStepsOverride` 的重载在特定帧临时覆盖最大步数。
- **冷却、状态效果、行动条、输入缓冲与土狼时间（`GFramework.Core.Time`）**：
  - `CooldownSet<TKey>`（`CooldownSnapshot<TKey>`）：确定性管理技能/交互冷却的启动、延长、缩减、步进与快照恢复。
  - `TimedEffectTracker<TKey>`（`TimedEffectStackPolicy` / `TimedEffectSnapshot<TKey>`）：支持叠加策略、最大层数钳制、周期性 DoT/HoT 触发回调、过期通知与无损快照恢复。
  - `ActionClock<TActorId>`（`ActionClockActorState<TActorId>`）：确定性回合制/ATB 能量条调度器，支持速度、行动顺序预测与快照持久化。
  - `InputBuffer` / `InputBuffer<TAction>`：在过期时间窗口内缓存动作输入，支持 `Buffer`、`TryConsume`、`HasBuffered`、`GetRemaining`、`Advance` 与 `Clear`。
  - `CoyoteTime`：离地/离态宽容窗口计时器，提供 `MarkGrounded`、`LeaveGround`、`Advance`、`TryConsume` 与 `Reset`，保证空中重复离地不重置计时、消费后在重新落地前关闭窗口。

```csharp
using GFramework.Core.Time;

var inputBuffer = new InputBuffer(defaultDurationSeconds: 0.12);
var coyote = new CoyoteTime(duration: 0.10, initiallyGrounded: true);

coyote.LeaveGround();
coyote.Advance(0.04);
inputBuffer.Buffer("jump");

if (coyote.CanTrigger && inputBuffer.TryConsume("jump") && coyote.TryConsume())
{
    // 在宽容窗口与输入缓冲重叠期触发一次顺手跳跃
}
```

## 正交网格坐标（`GeWuYou.GFramework.Gameplay.Grid`）

`GridPoint` 是采用 `Sequential` 布局的 `readonly record struct`，适用于二维战棋、塔防与瓦片地图，所有坐标与距离运算均采用 `checked` 检查，极端坐标会抛出 `OverflowException` 而不会静默回绕。

```csharp
using System;
using GFramework.Gameplay.Grid;

var origin = new GridPoint(3, 4);
var target = origin.Offset(2, -1); // (5, 3)

int manhattan = origin.ManhattanTo(target);         // 3
int chebyshev = origin.ChebyshevTo(target);         // 2
int distSq = origin.DistanceSquaredTo(target);      // 5

Span<GridPoint> neighbors = stackalloc GridPoint[4];
origin.WriteNeighbors(neighbors); // 按右(4,4)、左(2,4)、下(3,5)、上(3,3)顺序写入
```

`WriteNeighbors(Span<GridPoint>)` 按固定顺序（右、左、下、上）直接写入调用方提供的缓冲区，不产生数组分配。

进阶空间索引、视野与寻路能力：
- **连续几何与预计算圆盘**：`GridFootprint` 提供连续点包含（`ContainsContinuous`）、欧氏距离（`EuclideanDistanceToContinuous`）与重叠分离向量（`TryResolveOverlapSeparation`）；`CircleSpanCache.GetRowSpans(radius)` 按整数半径缓存对称 `CircleRowSpan` 行跨度。
- **稀疏网格与均匀空间哈希**：`UniformSpatialHashGrid<TItem>` 采用代际清空的桶头数组与扁平节点池实现零稳态分配半径/矩形查询；`SparseRowGrid<T>` 按行惰性分配稀疏覆盖层；`CopyOnWriteColumnGrid<T>.SharesColumnWith` 支持快速检测列共享状态。
- **视线与三态视野迷雾**：`GridLineOfSight` 提供 Bresenham / Supercover 视线与八象限对称递归阴影投射视野（FOV），配合 `GridVisibilityMask`（`VisibilityCellState`：`Unexplored` / `Explored` / `Visible`）实现零分配帧级视野刷新；支持通过 `CaptureState()` / `RestoreState(GridVisibilityMaskState)` 无损持久化与恢复探索迷雾（`RestoreState` 会严格校验宽高、`Cells.Length == Width * Height` 以及枚举值合法性，不匹配时直接拒绝且不破坏现有状态）：

```csharp
var mask = new GridVisibilityMask(width: 32, height: 32);
mask.BeginFrame();
mask.MarkVisible(4, 5);

GridVisibilityMaskState snapshot = mask.CaptureState();

var loadedMask = new GridVisibilityMask(width: 32, height: 32);
loadedMask.RestoreState(snapshot); // 校验尺寸、数组长度与枚举值合法性后再恢复
```
- **多目标寻路与加权增量流场**：`FlatAStarWorkspace.TryFindPathToAny` 支持单次搜索到最近目标点；`FlowFieldWorkspace` 支持中心差分方向烘焙（`BakeDirections(bool)` 与局部 `BakeDirections(GridRect, bool)`）以及加权区域开放增量松弛（`OpenRegionWeighted` / `OpenRegionsWeighted`）。

## 确定性模拟工具（`GeWuYou.GFramework.Gameplay.Common`）

`GeWuYou.GFramework.Gameplay.Common` 提供纯 C# 领域模拟常用的轻量工具集：

| 类型 | 用途 | 核心契约 |
| --- | --- | --- |
| `GameplayTag` / `GameplayTagSet` / `GameplayTagQuery` | 点分层级玩法标签（如 `Status.Debuff.Burn`）、O(1) 引用计数标签容器以及可组合的 `RequireAll`/`RequireAny`/`BlockAny` 与 `And`/`Or`/`Not` 查询（`GameplayTagQueryBuilder`） | 零分配 `ReadOnlySpan<char>` 校验（`IsValid`/`TryParse`）、精确与层级匹配分离、完全兼容 Native AOT |
| `DeterministicSeed` | 跨进程、跨平台稳定的种子派生与哈希混合（`FNV-1a` + `Murmur3`/`SplitMix64`） | 与 `string.GetHashCode()` 不同，`FromString`、`FromString64`、`Combine` 与 `Combine64` 在重启与不同架构间输出完全一致 |
| `DeterministicRandom` | 基于 SplitMix64 的轻量 PRNG，支持 `CaptureState()` / `RestoreState(DeterministicRandomState)` 无损恢复 | 零分配 `NextUInt64`、无偏 `NextInt`、`NextSingle`、`NextDouble`，并提供 `NextRange`、`NextChance`、`Pick`、`Shuffle` 与 `PickWeightedIndex`；**非**加密安全 |
| `ShuffleBag<T>` | 基于 Fisher-Yates 与 `DeterministicRandom` 的无放回随机抽取袋 | 支持跨轮防连续重复（`avoidConsecutiveRepeat: true`）、`Reset(ulong? seed)` 与 `CaptureState()` / `RestoreState(ShuffleBagState)` 无损快照恢复 |
| `EventBuffer` | `EventBuffer.Drain<T>(IList<T>)` 将有序事件列表提取为独立 `T[]` 并清空原列表（复用容量） | 由会话外层负责同步 |
| `EmbeddedRules` | 通过 `ReadBytes`、`ReadJson<T>` 与 AOT 友好的 `ReadJsonWithTypeInfo<T>` 读取程序集内嵌规则资源 | 不持有流或全局状态；资源缺失或为空时抛 `InvalidDataException` |
| `FrameBudgetOptions` | `FrameBudgetOptions.ForRefreshRate(targetFps, ...)` 按刷新率自动推导帧预算降级/恢复阈值 | 配合 `FrameBudgetGovernor` 适配 30/60/120/144 Hz 屏幕 |
| `BoundedExpressionEvaluator` | 纯 C#、AOT 兼容且带语法深度与词元上限的数学/比较/布尔表达式求值器 | 防止恶意或畸形公式耗尽栈空间或 CPU |
| `SlashCommandRegistry` | 斜杠命令解析与自动补全注册表（`SlashCommandDefinition` 支持 `IsHidden` 与 `ArgumentCompleter`） | 提供 `GetVisibleDefinitions`、`Complete` 与 `CompleteArguments` |

```csharp
using System.Collections.Generic;
using GFramework.Gameplay.Common;

// 按子系统确定性派生种子
int worldSeed = DeterministicSeed.FromString("campaign-alpha");
int lootSeed = DeterministicSeed.Combine(worldSeed, "loot", 3);

// 可无损断点存档的确定性随机数
var rng = new DeterministicRandom(lootSeed);
var savedRng = rng.CaptureState();
int roll1 = rng.NextInt(1, 101);
rng.RestoreState(savedRng);
int roll1Again = rng.NextInt(1, 101); // 与 roll1 完全一致

// 无放回抽取袋（随机音轨、提示语、遭遇卡池）
var tracks = new ShuffleBag<string>(["theme_a", "theme_b", "theme_c"], seed: (ulong)lootSeed, avoidConsecutiveRepeat: true);
string nextTrack = tracks.Next();

// 在模拟步结束时排空有序领域事件
var pending = new List<string> { "spawned", "scored" };
string[] batch = EventBuffer.Drain(pending);

// 层级玩法标签、引用计数集合与组合查询
var alive = GameplayTag.Parse("State.Alive");
var burn = GameplayTag.Parse("Status.Debuff.Burn");
var debuff = GameplayTag.Parse("Status.Debuff");

var tags = new GameplayTagSet();
tags.Add(alive);
tags.Add(burn, count: 2);

var canCleanse = GameplayTagQuery.CreateBuilder()
    .RequireAll(alive)
    .RequireAny(debuff)
    .BlockAny(GameplayTag.Parse("Status.Immune"))
    .Build();

bool eligible = canCleanse.Matches(tags); // true（burn 匹配祖先标签 Status.Debuff）
```

::: warning `DeterministicRandom` 不可用于安全令牌
切勿将 `DeterministicRandom` 或 `DeterministicSeed` 用于安全密钥、会话凭证或断线重连令牌。联机重连令牌请使用 [HostSeatAuthority](../networking/index.md#authority)。
:::

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "游戏属性求值", "description": "了解零堆分配 Evaluate 与明细追踪 EvaluateWithTrace 的用法与规则组合。", "href": "/game/gameplay-stats", "badge": "属性"},
  {"title": "Game 层总览", "description": "将独立玩法规则包与类型化配置表、存档、UI 及场景路由组合使用。", "href": "/game/index", "badge": "Game"}
]' />
