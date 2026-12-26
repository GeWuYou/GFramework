# Gameplay Stats

Use this standalone .NET package to apply ordered numeric modifiers to a base value.
Install `GeWuYou.GFramework.Gameplay.Stats` separately from the `GeWuYou.GFramework`
meta-package. Referencing Stats is the only setup a plain .NET 8+ project needs.
Core, Game, and source generators are independent choices for other capabilities.

~~~csharp
using GFramework.Gameplay.Stats;

var attack = StatEvaluator.Evaluate(10f,
[
    StatOperation.Add(4f),
    StatOperation.Multiply(1.5f),
    StatOperation.Max(1f)
]);

// Optional diagnostic trace for tooltips and inspector panels:
var trace = StatEvaluator.EvaluateWithTrace(
    10f,
    [StatOperation.Add(4f), StatOperation.Multiply(1.5f)],
    ["Weapon", "Aura"]);
~~~

The result is 21. Each operation consumes the previous result. `StatOperation.Add`, `PercentAdd` (additive stacking across consecutive `PercentAdd` entries), `Multiply`, `Override`, `Min`, and `Max` construct operations concisely, while `StatEvaluator.EvaluateWithTrace` and `StatEvaluator.EvaluateWithSourceTrace` record per-step inputs, outputs, deltas, and optional labels or structured `StatOperationSource` (`Label`, `SourceId`, `Category`) metadata without affecting the zero-allocation `Evaluate` hot path (Native AOT compatible). For strongest-only effects, evaluate that group first using Minimum or Maximum and pass the result to the rest of the calculation. The game owns eligibility, duration, timing and rule order. Values use ordinary single-precision floating-point behavior.

See the [turn-based equipment and potion sample](../Samples/TurnBasedStats/README.md)
and the [adoption guide](../docs/zh-CN/game/gameplay-stats.md).
