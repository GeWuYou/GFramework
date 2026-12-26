---
title: "游戏属性求值"
description: "通过零堆分配的 StatEvaluator.Evaluate 组合有序数值修饰，并按需使用 EvaluateWithTrace 输出检视器与提示面板明细。"
packages: ["GeWuYou.GFramework.Gameplay.Stats"]
host: ".NET 8/9/10"
key_apis: ["StatEvaluator", "StatOperation", "StatOperationKind", "StatOperationSource", "StatEvaluationTrace", "StatTraceEntry"]
difficulty: "beginner"
---

# 游戏属性求值 {#overview}

`GeWuYou.GFramework.Gameplay.Stats` 提供无状态、引擎无关的游戏数值求值器（适用于攻击力、护甲、冷却时间、移动速度等属性）。它不强行规定僵化的 RPG Buff 图或隐式优先级桶，而是由调用方明确掌控规则顺序、生效条件、叠加策略与持续时间，由 `StatEvaluator` 保证稳定可预测的单精度浮点顺序计算。

## 快速开始

安装可选包 `GeWuYou.GFramework.Gameplay.Stats`（面向 `net8.0;net9.0;net10.0`，零传递依赖）：

```csharp
using GFramework.Gameplay.Stats;

// 热路径：零堆分配
var attack = StatEvaluator.Evaluate(10f,
[
    StatOperation.Add(4f),       // 10 + 4 = 14
    StatOperation.Multiply(1.5f) // 14 * 1.5 = 21
]);

// UI / 检视器路径：记录每步输入输出、净增量与来源标签
var trace = StatEvaluator.EvaluateWithTrace(
    10f,
    [StatOperation.Add(4f), StatOperation.Multiply(1.5f)],
    ["武器", "光环"]);

// trace.BaseValue == 10f, trace.FinalValue == 21f
// trace.Steps[0] => Index=0, InputValue=10, OutputValue=14, Delta=+4, Label="武器"
// trace.Steps[1] => Index=1, InputValue=14, OutputValue=21, Delta=+7, Label="光环"
```

## 支持的操作类型

所有修饰严格按照传入 `ReadOnlySpan<StatOperation>` 的顺序逐项求值。空序列直接返回 `baseValue`；遇到未识别的 `StatOperationKind` 时抛出 `ArgumentOutOfRangeException`。

| 静态工厂方法 | `StatOperationKind` | 计算公式 | 常见玩法用途 |
| --- | --- | --- | --- |
| `StatOperation.Add(operand)` | `Add` | `value + operand` | 固定值加减（例如 `+4` 武器攻击、`-2` 减速） |
| `StatOperation.PercentAdd(operand)` | `PercentAdd` | 连续多条 `PercentAdd` 先求和再按 `value * (1 + sum)` 合并生效 | 加法百分比堆叠（例如 `+20%` 与 `+30%` 合计 `×1.5` 而非累乘 `×1.56`） |
| `StatOperation.Multiply(operand)` | `Multiply` | `value * operand` | 独立乘区缩放（例如 `1.5x` 最终增伤、`0.8x` 虚弱） |
| `StatOperation.Override(operand)` | `Override` | `operand` | 强制覆写为目标值（例如定身将移速强制设为 `0`） |
| `StatOperation.Min(operand)` | `Minimum` | `MathF.Min(value, operand)` | 上限截断（例如暴击率上限 `0.75f` 或移速封顶） |
| `StatOperation.Max(operand)` | `Maximum` | `MathF.Max(value, operand)` | 下限保底（例如最低伤害 `1f`）或在同类增益中取最强项 |

::: tip 表达同类不叠加（取最强）的修饰组
若多件装备或药剂属于同一类别且“仅最强效果生效”，先使用 `StatOperationKind.Maximum`（或 `Minimum`）对该组独立求值，再将组结果作为单个操作加入主属性计算序列。
:::

## 零分配 `Evaluate` 与明细追踪 `EvaluateWithTrace` 对比

| 方法 | 堆分配行为 | 适用调用点 |
| --- | --- | --- |
| `StatEvaluator.Evaluate(baseValue, ReadOnlySpan<StatOperation>)` | 成功路径**零堆分配**（可配合 `stackalloc` 或复用缓冲数组） | 战斗帧步进、AI 评分、物理/移动热循环 |
| `StatEvaluator.EvaluateWithTrace(baseValue, ReadOnlySpan<StatOperation>, ReadOnlySpan<string?> labels = default)` / `StatEvaluator.EvaluateWithSourceTrace(..., ReadOnlySpan<StatOperationSource> sources)` | 分配不可变 `StatEvaluationTrace` 与 `StatTraceEntry[]`（非空 `labels` / `sources` 长度与 `operations` 不一致时抛 `ArgumentException`；`StatOperationSource` 额外填充 `SourceId` 与 `Category`） | 角色属性面板、悬停提示 Tooltip、调试检视器 |

## 可运行示例：回合制装备与药剂

`Samples/TurnBasedStats` 演示了如何将[生成的 YAML 配置表](./config-system.md)（`schemas/potion.schema.json` 与 `config/potion/*.yaml`）接入 `StatEvaluator`，在每个回合挑选最强有效药剂并叠加在装备固定加成之后：

<<< ../../../Samples/TurnBasedStats/Program.cs{csharp}

在仓库根目录运行示例：

```bash
dotnet run --project Samples/TurnBasedStats -c Release
```

完整的 schema 与 YAML 数据见[回合制装备与药剂示例](../../../Samples/TurnBasedStats/README.md)。从已有项目接入时，建议先把现有计算顺序和边界截断写成回归用例，再逐阶段映射为有序 `StatOperation`。

## 核心 API 与契约

| 类型 | 命名空间 | 职责 | 线程与所有权 |
| --- | --- | --- | --- |
| `StatEvaluator` | `GFramework.Gameplay.Stats` | 无状态 `Evaluate`、`EvaluateWithTrace` 与 `EvaluateWithSourceTrace` | 纯静态方法，完全线程安全 |
| `StatOperation` | `GFramework.Gameplay.Stats` | `readonly record struct`（`Kind`、`Operand`），附带 `Add`、`PercentAdd`、`Multiply`、`Override`、`Min`、`Max` 工厂 | 值类型（`Sequential` 布局） |
| `StatOperationSource` | `GFramework.Gameplay.Stats` | `readonly record struct`，为 `EvaluateWithSourceTrace` 提供结构化的 `Label`、`SourceId` 与 `Category` | 值类型 |
| `StatEvaluationTrace` | `GFramework.Gameplay.Stats` | 不可变结果，包含 `BaseValue`、`FinalValue` 与 `IReadOnlyList<StatTraceEntry> Steps` | 可安全缓存与跨线程共享 |
| `StatTraceEntry` | `GFramework.Gameplay.Stats` | `readonly record struct`，记录 `Index`、`Operation`、`InputValue`、`OutputValue`、`Delta` 以及可选 `Label`、`SourceId`、`Category` | 值类型 |

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "独立玩法规则包总览", "description": "了解 FixedTimestepClock、GridPoint、DeterministicRandom 与 ShuffleBag。", "href": "/game/gameplay-packages", "badge": "零引擎"},
  {"title": "类型化游戏配置", "description": "像 TurnBasedStats 一样通过 JSON Schema 与 YAML 定义装备与药剂表。", "href": "/game/config-system", "badge": "配置"}
]' />
