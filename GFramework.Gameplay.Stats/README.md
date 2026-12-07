# Gameplay Stats

Use this standalone .NET package to apply ordered numeric modifiers to a base value.
Install `GeWuYou.GFramework.Gameplay.Stats` separately from the `GeWuYou.GFramework`
meta-package. Referencing Stats is the only setup a plain .NET 8+ project needs.
Core, Game, and source generators are independent choices for other capabilities.

~~~csharp
using GFramework.Gameplay.Stats;

var attack = StatEvaluator.Evaluate(10f,
[
    new(StatOperationKind.Add, 4f),
    new(StatOperationKind.Multiply, 1.5f),
    new(StatOperationKind.Maximum, 1f)
]);
~~~

The result is 21. Each operation consumes the previous result. For strongest-only
effects, evaluate that group first using Minimum or Maximum and pass the result
to the rest of the calculation. The game owns eligibility, duration, timing and
rule order. Values use ordinary single-precision floating-point behavior.

See the [turn-based equipment and potion sample](../Samples/TurnBasedStats/README.md)
and the [adoption guide](../docs/zh-CN/game/gameplay-stats.md).
