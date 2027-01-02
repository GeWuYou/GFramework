# GeWuYou.GFramework.Gameplay.Stats

[简体中文](#简体中文) · [English](#english)

## 简体中文

面向 `.NET 10` 的零引擎数值属性与修饰器求值包（`IsAotCompatible`），解决装备、光环与 Buff 叠算顺序混乱、重复重算以及面板来源难以追踪的问题。

- **无状态零分配求值**：`StatEvaluator.Evaluate` 支持确定性管线顺序（`Add`、`PercentAdd`、`Multiply`、`Override`、`Floor`/`Max`、`Ceiling`/`Min`），并提供逐步来源追踪 `EvaluateWithTrace` / `EvaluateWithSourceTrace` 及零分配内联追踪构建器 `StatTraceBuilder`（`StatTraceBuffer16` / `StatTraceBuffer32`）。
- **有状态实体属性表**：`StatContainer` 管理基础值、句柄追踪修饰器（`StatModifierHandle`）、按属性脏缓存、按来源批量移除（`ClearSource`）与不可变快照（`CaptureSnapshot`）。

可独立安装于任何纯 C# 项目，无需引入 `Core`、`Game` 或引擎依赖。

[数值属性手册](https://gewuyou.github.io/GFramework/zh-CN/game/gameplay-stats.html) · [玩法模块手册](https://gewuyou.github.io/GFramework/zh-CN/game/gameplay-packages.html) · [回合制装备样例](https://github.com/GeWuYou/GFramework/tree/main/Samples/TurnBasedStats)

## English

Standalone, NativeAOT-compatible (`IsAotCompatible`) stat modifier evaluation and entity stat sheets for `.NET 10`—keeping equipment, buffs, and aura stacking deterministic and easy to inspect.

- **Zero-allocation stateless evaluation**: `StatEvaluator.Evaluate` applies ordered operations (`Add`, `PercentAdd`, `Multiply`, `Override`, `Floor`/`Max`, `Ceiling`/`Min`) with step/source tracing (`EvaluateWithTrace` / `EvaluateWithSourceTrace`) and inline zero-alloc `StatTraceBuilder` (`StatTraceBuffer16` / `StatTraceBuffer32`).
- **Stateful entity stat sheets**: `StatContainer` manages base values, handle-tracked modifiers (`StatModifierHandle`), per-stat dirty caching, bulk removal by source (`ClearSource`), and immutable `CaptureSnapshot()`.

Install standalone in any pure C# project with no engine or DI container required.

[Gameplay Stats Manual](https://gewuyou.github.io/GFramework/game/gameplay-stats.html) · [Gameplay Packages Manual](https://gewuyou.github.io/GFramework/game/gameplay-packages.html) · [Turn-Based Sample](https://github.com/GeWuYou/GFramework/tree/main/Samples/TurnBasedStats)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Gameplay.Stats
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Gameplay.Stats;

var stats = new StatContainer();
stats.SetBaseValue("Attack", 100f);
var sword = stats.AddModifier("Attack", StatOperation.Add(20f));
stats.AddModifier("Attack", StatOperation.PercentAdd(0.25f));
float finalAttack = stats.GetValue("Attack"); // 150f
```
