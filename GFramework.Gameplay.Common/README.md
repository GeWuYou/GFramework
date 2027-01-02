# GeWuYou.GFramework.Gameplay.Common

[简体中文](#简体中文) · [English](#english)

## 简体中文

面向 .NET 10 的零引擎、零 DI 独立玩法原语包（`IsAotCompatible`），解决层级状态标签查询、可回放随机抽签、安全公式求值与高频反馈限流等常见玩法痛点。

- **层级玩法标签**：`GameplayTag`、`GameplayTagSet`（O(1) 计数叠加）与 `GameplayTagQuery` / `GameplayTagQueryBuilder`（`RequireAll` / `RequireAny` / `BlockAny` 与嵌套布尔组合）。
- **确定性随机、哈希与洗牌**：`DeterministicSeed`、`DeterministicStateHasher`（流式 FNV-1a 64 位）、`DeterministicRandom`（`Fork` / `Derive` / `NextRange` / `Pick` / `Shuffle` / 零分配回调投影 `PickWeightedIndex<TState>`）、支持末槽保底的无放回加权抽样器 `WeightedDraftSampler` 与支持快照恢复的 `ShuffleBag<T>`。
- **规则与调试工具**：零反射 NativeAOT `EmbeddedRules.ReadJson<T>(..., JsonTypeInfo<T>)`、`EventBuffer`、`BoundedExpressionEvaluator`（支持自定义数值/字符串函数与 `TryValidate`）、`SlashCommandRegistry`、`FrameBudgetOptions.ForRefreshRate`、`ZoomLodEvaluator`（`ZoomLodOptions` / `ZoomLodSnapshot` 跨分辨率四档滞回缩放 LOD）、`FeedbackDensityGovernor` 与 `DirtyFlushDebouncePolicy`（脏态防抖/节流刷盘窗口策略）。

可独立安装在任意纯 C# 领域工程中，不依赖引擎、DI 容器或 `GeWuYou.GFramework.Core`。

[玩法模块手册](https://gewuyou.github.io/GFramework/zh-CN/game/gameplay-packages.html)

## English

Standalone, engine-free, DI-free gameplay primitives for .NET 10 (`IsAotCompatible`) covering hierarchical gameplay tags, replayable RNG, safe formula evaluation, and feedback density throttling.

- **Hierarchical gameplay tags**: `GameplayTag`, O(1) ref-counted `GameplayTagSet`, and composable `GameplayTagQuery` / `GameplayTagQueryBuilder` (`RequireAll`, `RequireAny`, `BlockAny`, nested predicates).
- **Deterministic randomness & hashing**: `DeterministicSeed`, `DeterministicStateHasher` (streaming FNV-1a 64-bit), `DeterministicRandom` (`Fork`, `Derive`, `NextRange`, `Pick`, `Shuffle`, zero-allocation selector `PickWeightedIndex<TState>`), guarantee-aware without-replacement `WeightedDraftSampler`, and snapshot-capable `ShuffleBag<T>`.
- **Rules & runtime helpers**: reflection-free NativeAOT `EmbeddedRules.ReadJson<T>(..., JsonTypeInfo<T>)`, `EventBuffer`, `BoundedExpressionEvaluator` (custom numeric/string resolvers & `TryValidate`), `SlashCommandRegistry`, `FrameBudgetOptions.ForRefreshRate`, `ZoomLodEvaluator` (`ZoomLodOptions` / `ZoomLodSnapshot` resolution-normalized 4-tier hysteresis zoom LOD), `FeedbackDensityGovernor`, and `DirtyFlushDebouncePolicy` (deterministic dirty-flush debounce & throttle policy).

Install directly into any pure C# project with zero engine or container setup.

[Gameplay Packages Manual](https://gewuyou.github.io/GFramework/game/gameplay-packages.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Gameplay.Common
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Gameplay.Common;

var tags = new GameplayTagSet();
tags.Add(GameplayTag.Parse("State.Debuff.Burn"));
var canAct = new GameplayTagQueryBuilder()
    .BlockAny(GameplayTag.Parse("State.Stunned"))
    .Build();
bool ready = canAct.Matches(tags); // true
```
