// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.CompilerServices;

namespace GFramework.Gameplay.Stats;

/// <summary>Evaluates numeric gameplay modifiers in the order chosen by the caller.</summary>
/// <remarks>
///     The caller owns rule order, effect eligibility, timing and state. This stateless evaluator
///     has no engine or service requirements and makes no allocations on its successful path.
/// </remarks>
public static class StatEvaluator
{
    private static readonly StatTraceEntry[] _emptySteps = [];

    /// <summary>Applies each operation to the running value and returns the final value.</summary>
    /// <param name="baseValue">The initial value before any operations.</param>
    /// <param name="operations">Operations in application order. An empty span returns the initial value.</param>
    /// <returns>The evaluated value using standard single-precision floating-point arithmetic.</returns>
    /// <exception cref="ArgumentOutOfRangeException">An operation kind is unrecognized.</exception>
    public static float Evaluate(float baseValue, ReadOnlySpan<StatOperation> operations)
    {
        var value = baseValue;
        var percentBase = 0f;
        var inPercentRun = false;
        foreach (var operation in operations)
        {
            value = ApplyOperation(value, operation, ref percentBase, ref inPercentRun, nameof(operations));
        }

        return value;
    }

    /// <summary>
    ///     Applies each operation to the running value and records every intermediate step for breakdown or inspector UI.
    /// </summary>
    /// <param name="baseValue">The initial value before any operations.</param>
    /// <param name="operations">Operations in application order.</param>
    /// <param name="labels">
    ///     Optional per-operation labels matching <paramref name="operations" /> in length. Leave empty when labels are not needed.
    /// </param>
    /// <returns>An immutable trace containing the base value, final value, and ordered step details.</returns>
    /// <exception cref="ArgumentException">
    ///     <paramref name="labels" /> is non-empty and its length does not match <paramref name="operations" />.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">An operation kind is unrecognized.</exception>
    public static StatEvaluationTrace EvaluateWithTrace(
        float baseValue,
        ReadOnlySpan<StatOperation> operations,
        ReadOnlySpan<string?> labels = default)
    {
        if (!labels.IsEmpty && labels.Length != operations.Length)
        {
            throw new ArgumentException("Labels length must match operations length when provided.", nameof(labels));
        }

        if (operations.IsEmpty)
        {
            return new StatEvaluationTrace(baseValue, baseValue, _emptySteps);
        }

        var steps = new StatTraceEntry[operations.Length];
        var value = baseValue;
        var percentBase = 0f;
        var inPercentRun = false;
        var hasLabels = !labels.IsEmpty;

        for (var i = 0; i < operations.Length; i++)
        {
            var operation = operations[i];
            var nextValue = ApplyOperation(value, operation, ref percentBase, ref inPercentRun, nameof(operations));
            steps[i] = new StatTraceEntry(i, operation, value, nextValue, hasLabels ? labels[i] : null);
            value = nextValue;
        }

        return new StatEvaluationTrace(baseValue, value, steps);
    }

    /// <summary>
    ///     Applies each operation to the running value and records every intermediate step together with structured
    ///     <see cref="StatOperationSource" /> provenance metadata (label, source ID, and category).
    /// </summary>
    /// <param name="baseValue">The initial value before any operations.</param>
    /// <param name="operations">Operations in application order.</param>
    /// <param name="sources">Structured provenance entries matching <paramref name="operations" /> in length.</param>
    /// <returns>An immutable trace containing the base value, final value, and ordered step details.</returns>
    /// <exception cref="ArgumentException">
    ///     <paramref name="sources" /> is non-empty and its length does not match <paramref name="operations" />.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">An operation kind is unrecognized.</exception>
    public static StatEvaluationTrace EvaluateWithSourceTrace(
        float baseValue,
        ReadOnlySpan<StatOperation> operations,
        ReadOnlySpan<StatOperationSource> sources)
    {
        if (!sources.IsEmpty && sources.Length != operations.Length)
        {
            throw new ArgumentException("Sources length must match operations length when provided.", nameof(sources));
        }

        if (operations.IsEmpty)
        {
            return new StatEvaluationTrace(baseValue, baseValue, _emptySteps);
        }

        var steps = new StatTraceEntry[operations.Length];
        var value = baseValue;
        var percentBase = 0f;
        var inPercentRun = false;
        var hasSources = !sources.IsEmpty;

        for (var i = 0; i < operations.Length; i++)
        {
            var operation = operations[i];
            var nextValue = ApplyOperation(value, operation, ref percentBase, ref inPercentRun, nameof(operations));
            var source = hasSources ? sources[i] : default;
            steps[i] = new StatTraceEntry(i, operation, value, nextValue, source.Label)
            {
                SourceId = source.SourceId,
                Category = source.Category,
            };
            value = nextValue;
        }

        return new StatEvaluationTrace(baseValue, value, steps);
    }

    /// <summary>
    ///     Creates a stack-only, zero-allocation <see cref="StatTraceBuilder" /> over an optional caller-owned
    ///     <see cref="Span{T}" /> trace buffer (leave empty to evaluate without recording trace entries).
    /// </summary>
    /// <param name="baseValue">The initial value before any operations.</param>
    /// <param name="buffer">
    ///     Optional destination span for trace steps (for example backed by <see cref="StatTraceBuffer16" />,
    ///     <see cref="StatTraceBuffer32" />, or a reusable array). Leave empty for trace-off fast evaluation.
    /// </param>
    /// <returns>A zero-allocation <see cref="StatTraceBuilder" /> initialized at <paramref name="baseValue" />.</returns>
    public static StatTraceBuilder CreateTraceBuilder(float baseValue, Span<StatTraceEntry> buffer = default)
    {
        return new StatTraceBuilder(baseValue, buffer);
    }

    /// <summary>
    ///     Applies each operation to the running value and writes intermediate <see cref="StatTraceEntry" /> steps
    ///     directly into <paramref name="destination" /> with zero heap allocations.
    /// </summary>
    /// <param name="baseValue">The initial value before any operations.</param>
    /// <param name="operations">Operations in application order.</param>
    /// <param name="destination">
    ///     Caller-owned destination span receiving recorded steps. When shorter than <paramref name="operations" />,
    ///     evaluation still computes the exact final value while recording as many leading steps as fit.
    /// </param>
    /// <param name="writtenCount">The number of trace entries written into <paramref name="destination" />.</param>
    /// <param name="sources">Optional provenance metadata matching <paramref name="operations" /> in length.</param>
    /// <returns>The evaluated final stat value.</returns>
    /// <exception cref="ArgumentException">
    ///     <paramref name="sources" /> is non-empty and its length does not match <paramref name="operations" />.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">An operation kind is unrecognized.</exception>
    public static float EvaluateInto(
        float baseValue,
        ReadOnlySpan<StatOperation> operations,
        Span<StatTraceEntry> destination,
        out int writtenCount,
        ReadOnlySpan<StatOperationSource> sources = default)
    {
        if (!sources.IsEmpty && sources.Length != operations.Length)
        {
            throw new ArgumentException("Sources length must match operations length when provided.", nameof(sources));
        }

        var builder = new StatTraceBuilder(baseValue, destination);
        var hasSources = !sources.IsEmpty;
        for (var i = 0; i < operations.Length; i++)
        {
            if (hasSources)
            {
                builder.Apply(operations[i], in sources[i]);
            }
            else
            {
                builder.Apply(operations[i]);
            }
        }

        writtenCount = builder.RecordedCount;
        return builder.CurrentValue;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static float ApplyOperation(
        float value,
        StatOperation operation,
        ref float percentBase,
        ref bool inPercentRun,
        string paramName)
    {
        if (operation.Kind == StatOperationKind.PercentAdd)
        {
            if (!inPercentRun)
            {
                percentBase = value;
                inPercentRun = true;
            }

            return value + (percentBase * operation.Operand);
        }

        inPercentRun = false;
        return operation.Kind switch
        {
            StatOperationKind.Add => value + operation.Operand,
            StatOperationKind.Multiply => value * operation.Operand,
            StatOperationKind.Minimum => MathF.Min(value, operation.Operand),
            StatOperationKind.Maximum => MathF.Max(value, operation.Operand),
            StatOperationKind.Override => operation.Operand,
            _ => throw new ArgumentOutOfRangeException(paramName, operation.Kind,
                "Unknown stat operation."),
        };
    }
}
