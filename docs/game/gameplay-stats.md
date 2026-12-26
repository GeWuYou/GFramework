---
title: "Gameplay Stat Evaluation"
description: "Compose ordered numeric modifiers cleanly with zero-allocation StatEvaluator.Evaluate and optional tooltip traces via EvaluateWithTrace."
packages: ["GeWuYou.GFramework.Gameplay.Stats"]
host: ".NET 8/9/10"
key_apis: ["StatEvaluator", "StatOperation", "StatOperationKind", "StatOperationSource", "StatEvaluationTrace", "StatTraceEntry"]
difficulty: "beginner"
---

# Gameplay Stat Evaluation {#overview}

`GeWuYou.GFramework.Gameplay.Stats` provides a stateless, engine-independent evaluator for numeric gameplay stats (attack power, armor, cooldowns, movement speed). Instead of imposing a rigid RPG buff graph or hidden priority buckets, the caller explicitly owns rule order, effect eligibility, stacking rules, and lifetimes, while `StatEvaluator` guarantees predictable sequential floating-point math.

## Quick start

Install `GeWuYou.GFramework.Gameplay.Stats` (targeting `net8.0;net9.0;net10.0`, zero transitive dependencies):

```csharp
using GFramework.Gameplay.Stats;

// Hot path: zero heap allocations
var attack = StatEvaluator.Evaluate(10f,
[
    StatOperation.Add(4f),       // 10 + 4 = 14
    StatOperation.Multiply(1.5f) // 14 * 1.5 = 21
]);

// UI / inspector path: capture step-by-step provenance and deltas
var trace = StatEvaluator.EvaluateWithTrace(
    10f,
    [StatOperation.Add(4f), StatOperation.Multiply(1.5f)],
    ["Weapon", "Aura"]);

// trace.BaseValue == 10f, trace.FinalValue == 21f
// trace.Steps[0] => Index=0, InputValue=10, OutputValue=14, Delta=+4, Label="Weapon"
// trace.Steps[1] => Index=1, InputValue=14, OutputValue=21, Delta=+7, Label="Aura"
```

## Supported operations

Operations execute strictly in input order (`ReadOnlySpan<StatOperation>`). An empty span returns `baseValue` unchanged; an unrecognized `StatOperationKind` throws `ArgumentOutOfRangeException`.

| Factory helper | `StatOperationKind` | Formula | Common gameplay use |
| --- | --- | --- | --- |
| `StatOperation.Add(operand)` | `Add` | `value + operand` | Flat bonuses and penalties (`+4` sword, `-2` chill) |
| `StatOperation.PercentAdd(operand)` | `PercentAdd` | Consecutive `PercentAdd` runs sum first, then apply `value * (1 + sum)` | Additive percentage stacking (`+20%` + `+30%` = `1.5x` rather than `1.56x`) |
| `StatOperation.Multiply(operand)` | `Multiply` | `value * operand` | Multiplicative buffs and debuffs (`1.5x` aura, `0.8x` slow) |
| `StatOperation.Override(operand)` | `Override` | `operand` | Hard override (e.g., root setting movement speed to `0`) |
| `StatOperation.Min(operand)` | `Minimum` | `MathF.Min(value, operand)` | Upper-bound cap (e.g., max crit chance `0.75f` or max speed) |
| `StatOperation.Max(operand)` | `Maximum` | `MathF.Max(value, operand)` | Lower-bound floor (e.g., min damage `1f`) or selecting the strongest non-stacking buff |

::: tip Modeling non-stacking modifier groups
When multiple buffs or potions in the same category do not stack (for example, "only the strongest potion multiplier applies"), evaluate that group first with `StatOperationKind.Maximum` (starting from `1f` or `0f`), then pass the group winner into the main stat evaluation.
:::

## Zero-allocation `Evaluate` vs `EvaluateWithTrace`

| Method | Allocation behavior | Intended call site |
| --- | --- | --- |
| `StatEvaluator.Evaluate(baseValue, ReadOnlySpan<StatOperation>)` | **Zero heap allocations** on the successful path (pair with `stackalloc` or reused scratch buffers) | Combat ticks, AI scoring, physics/movement loops |
| `StatEvaluator.EvaluateWithTrace(baseValue, ReadOnlySpan<StatOperation>, ReadOnlySpan<string?> labels = default)` / `StatEvaluator.EvaluateWithSourceTrace(..., ReadOnlySpan<StatOperationSource> sources)` | Allocates an immutable `StatEvaluationTrace` and `StatTraceEntry[]` (throws `ArgumentException` if non-empty `labels`/`sources` length differs from `operations`; `StatOperationSource` also populates `SourceId` and `Category`) | Character sheets, stat tooltips, debug inspectors |

## Runnable sample: Turn-based equipment and potions

The `Samples/TurnBasedStats` console sample combines [generated YAML config tables](./config-system.md) (`schemas/potion.schema.json` + `config/potion/*.yaml`) with `StatEvaluator` to pick the strongest active potion per round and apply it after flat equipment bonuses:

<<< ../../Samples/TurnBasedStats/Program.cs{csharp}

Run the sample from the repository root:

```bash
dotnet run --project Samples/TurnBasedStats -c Release
```

See the [TurnBasedStats sample guide](../../Samples/TurnBasedStats/README.md) for its schema and YAML files. When migrating an existing game, capture your current calculation order and clamping edge cases as regression tests first, then map each stage to ordered `StatOperation` steps.

## Key APIs and contracts

| Type | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `StatEvaluator` | `GFramework.Gameplay.Stats` | Stateless `Evaluate`, `EvaluateWithTrace`, and `EvaluateWithSourceTrace` | Pure static methods; completely thread-safe |
| `StatOperation` | `GFramework.Gameplay.Stats` | `readonly record struct` (`Kind`, `Operand`) with `Add`, `PercentAdd`, `Multiply`, `Override`, `Min`, `Max` helpers | Value type (`Sequential` layout) |
| `StatOperationSource` | `GFramework.Gameplay.Stats` | `readonly record struct` providing structured `Label`, `SourceId`, and `Category` for `EvaluateWithSourceTrace` | Value type |
| `StatEvaluationTrace` | `GFramework.Gameplay.Stats` | Immutable `BaseValue`, `FinalValue`, and `IReadOnlyList<StatTraceEntry> Steps` | Safe to cache or share across threads |
| `StatTraceEntry` | `GFramework.Gameplay.Stats` | `readonly record struct` recording `Index`, `Operation`, `InputValue`, `OutputValue`, `Delta`, and optional `Label`, `SourceId`, `Category` | Value type |

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "Standalone Gameplay Packages", "description": "Explore FixedTimestepClock, GridPoint, DeterministicRandom, and ShuffleBag.", "href": "/game/gameplay-packages", "badge": "Zero-Engine"},
  {"title": "Typed game configuration", "description": "Define potion and item tables with JSON Schema and YAML like TurnBasedStats.", "href": "/game/config-system", "badge": "Config"}
]' />
