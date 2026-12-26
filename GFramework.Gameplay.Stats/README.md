# Gameplay Stats

Use this standalone .NET package to apply ordered numeric modifiers to a base value or manage stateful, bucketed, dirty-cached stat collections.
Install `GeWuYou.GFramework.Gameplay.Stats` separately from the `GeWuYou.GFramework`
meta-package. Referencing Stats is the only setup a plain .NET 8+ project needs.
Core, Game, and source generators are independent choices for other capabilities.

~~~csharp
using GFramework.Gameplay.Stats;

// Stateless zero-allocation evaluation:
var attack = StatEvaluator.Evaluate(10f,
[
    StatOperation.Add(4f),
    StatOperation.Multiply(1.5f),
    StatOperation.Max(1f)
]);

// Stateful bucketed container with per-stat dirty caching, handles, source bulk removal, and traces:
var stats = new StatContainer();
stats.SetBaseValue("Attack", 100f);
var sword = stats.AddModifier("Attack", StatOperation.Add(20f), new StatOperationSource("Sword", "gear.sword", "Equipment"));
stats.AddModifier("Attack", StatOperation.PercentAdd(0.25f), new StatOperationSource("Aura", "buff.aura", "Aura"));
var finalAttack = stats.GetValue("Attack", out var trace);
var snapshot = stats.CaptureSnapshot();
stats.RemoveModifier(sword);
stats.ClearSource("buff.aura");
~~~

The stateless path returns 21 with zero heap allocations. `StatOperation.Add`, `PercentAdd` (additive stacking across consecutive `PercentAdd` entries), `Multiply`, `Override`, `Min`, and `Max` construct operations concisely, while `StatEvaluator.EvaluateWithTrace` and `StatEvaluator.EvaluateWithSourceTrace` record per-step inputs, outputs, deltas, and optional labels or structured `StatOperationSource` (`Label`, `SourceId`, `Category`) metadata (Native AOT compatible).

For entity-owned stat sheets, `StatContainer` manages per-stat base values, handle-tracked modifiers (`StatModifierHandle`, `StatModifierEntry`), deterministic bucket ordering (`GetDefaultOrder` or explicit `order`), per-stat dirty-flag caching, `ClearSource` bulk removal, `EvaluateWithTrace`, and immutable `StatContainerSnapshot` capture while delegating all numeric calculation to `StatEvaluator`.

See the [turn-based equipment and potion sample](../Samples/TurnBasedStats/README.md)
and the [adoption guide](../docs/zh-CN/game/gameplay-stats.md).
