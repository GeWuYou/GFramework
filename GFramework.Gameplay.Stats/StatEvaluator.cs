// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Stats;

/// <summary>Evaluates numeric gameplay modifiers in the order chosen by the caller.</summary>
/// <remarks>
///     The caller owns rule order, effect eligibility, timing and state. This stateless evaluator
///     has no engine or service requirements and makes no allocations on its successful path.
/// </remarks>
public static class StatEvaluator
{
    /// <summary>Applies each operation to the running value and returns the final value.</summary>
    /// <param name="baseValue">The initial value before any operations.</param>
    /// <param name="operations">Operations in application order. An empty span returns the initial value.</param>
    /// <returns>The evaluated value using standard single-precision floating-point arithmetic.</returns>
    /// <exception cref="ArgumentOutOfRangeException">An operation kind is unrecognized.</exception>
    public static float Evaluate(float baseValue, ReadOnlySpan<StatOperation> operations)
    {
        var value = baseValue;
        foreach (var operation in operations)
        {
            value = operation.Kind switch
            {
                StatOperationKind.Add => value + operation.Operand,
                StatOperationKind.Multiply => value * operation.Operand,
                StatOperationKind.Minimum => MathF.Min(value, operation.Operand),
                StatOperationKind.Maximum => MathF.Max(value, operation.Operand),
                _ => throw new ArgumentOutOfRangeException(nameof(operations), operation.Kind,
                    "Unknown stat operation."),
            };
        }

        return value;
    }
}
