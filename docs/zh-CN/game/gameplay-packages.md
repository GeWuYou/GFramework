---
title: "独立玩法规则包总览"
description: "在纯 C# 领域工程或无头模拟中独立使用 Stats、Timing、Grid 与 Common 规则包，零引擎与容器依赖。"
packages: ["GeWuYou.GFramework.Gameplay.Stats", "GeWuYou.GFramework.Gameplay.Timing", "GeWuYou.GFramework.Gameplay.Grid", "GeWuYou.GFramework.Gameplay.Common"]
host: ".NET 8/9/10"
key_apis: ["StatEvaluator", "FixedTimestepClock", "FixedTimestepOptions", "GridPoint", "EmbeddedRules", "EventBuffer", "DeterministicSeed", "DeterministicRandom", "ShuffleBag<T>"]
difficulty: "beginner"
---

# 独立玩法规则包总览 {#overview}

`GFramework.Gameplay.*` 系列包对游戏引擎、DI 容器、序列化框架和源码生成器均为**零依赖**，面向 `net8.0;net9.0;net10.0` 纯 CLR 值与类型，适合直接引入无头战斗模拟、权威联机服务器、单元测试与共享规则库。

| NuGet 包 | 命名空间 | 职责 |
| --- | --- | --- |
| `GeWuYou.GFramework.Gameplay.Stats` | `GFramework.Gameplay.Stats` | 有序、零堆分配的数值修饰求值与可选明细追踪（见[游戏属性求值](./gameplay-stats.md)） |
| `GeWuYou.GFramework.Gameplay.Timing` | `GFramework.Core.Time` | 确定性固定步长模拟时钟累加器（`FixedTimestepClock`），支持积压策略、时间倍率、暂停与状态快照 |
| `GeWuYou.GFramework.Gameplay.Grid` | `GFramework.Gameplay.Grid` | 值类型整数坐标 `GridPoint`、带溢出检查的曼哈顿/切比雪夫/欧氏平方距离与零分配四邻域写入 |
| `GeWuYou.GFramework.Gameplay.Common` | `GFramework.Gameplay.Common` | `EmbeddedRules`、`EventBuffer`、`DeterministicSeed`、`DeterministicRandom` 与 `ShuffleBag<T>` |

::: tip `Gameplay.Timing` 的命名空间约定
`GeWuYou.GFramework.Gameplay.Timing` 有意保留 `GFramework.Core.Time` 作为 `FixedTimestepClock`、`FixedTimestepOptions`、`FixedTimestepOverflow` 与 `FixedTimestepState` 的公开命名空间，以兼容核心层与独立消费方。
:::

## 属性求值（`GeWuYou.GFramework.Gameplay.Stats`）

按调用方决定的顺序组合 `StatOperation`（`Add`、`Multiply`、`Min`、`Max`）：热路径 `StatEvaluator.Evaluate` 保持零堆分配，UI 面板或检视器需要展示每步增量与来源标签时可调用 `StatEvaluator.EvaluateWithTrace`。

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
- **线程约束**：`FixedTimestepClock` 不含内部锁，应由模拟会话在单一线程或外层同步边界内驱动。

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

## 确定性模拟工具（`GeWuYou.GFramework.Gameplay.Common`）

`GeWuYou.GFramework.Gameplay.Common` 提供纯 C# 领域模拟常用的轻量工具集：

| 类型 | 用途 | 核心契约 |
| --- | --- | --- |
| `DeterministicSeed` | 跨进程、跨平台稳定的种子派生与哈希混合（`FNV-1a` + `Murmur3`/`SplitMix64`） | 与 `string.GetHashCode()` 不同，`FromString`、`FromString64`、`Combine` 与 `Combine64` 在重启与不同架构间输出完全一致 |
| `DeterministicRandom` | 基于 SplitMix64 的轻量 PRNG，支持 `CaptureState()` / `RestoreState(DeterministicRandomState)` 无损恢复 | 零分配 `NextUInt64`、无偏 `NextInt`、`NextSingle`、`NextDouble`；**非**加密安全 |
| `ShuffleBag<T>` | 基于 Fisher-Yates 与 `DeterministicRandom` 的无放回随机抽取袋 | 支持跨轮防连续重复（`avoidConsecutiveRepeat: true`）与 `Reset(ulong? seed)` |
| `EventBuffer` | `EventBuffer.Drain<T>(IList<T>)` 将有序事件列表提取为独立 `T[]` 并清空原列表（复用容量） | 由会话外层负责同步 |
| `EmbeddedRules` | 通过 `ReadBytes` 与 `ReadJson<T>(assembly, name, options, validate)` 读取程序集内嵌规则资源 | 不持有流或全局状态；资源缺失或为空时抛 `InvalidDataException` |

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
```

::: warning `DeterministicRandom` 不可用于安全令牌
切勿将 `DeterministicRandom` 或 `DeterministicSeed` 用于安全密钥、会话凭证或断线重连令牌。联机重连令牌请使用 [HostSeatAuthority](../networking/index.md#authority)。
:::

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "游戏属性求值", "description": "了解零堆分配 Evaluate 与明细追踪 EvaluateWithTrace 的用法与规则组合。", "href": "/game/gameplay-stats", "badge": "属性"},
  {"title": "Game 层总览", "description": "将独立玩法规则包与类型化配置表、存档、UI 及场景路由组合使用。", "href": "/game/index", "badge": "Game"}
]' />
