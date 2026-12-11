// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Stats;

/// <summary>Captures the base value, per-step intermediate results, and final value of a stat evaluation.</summary>
/// <remarks>
///     Use this diagnostic result for inspector panels and tooltips; hot simulation paths should continue calling
///     <see cref="StatEvaluator.Evaluate" /> to stay allocation-free.
/// </remarks>
public sealed class StatEvaluationTrace
{
    private static readonly IReadOnlyList<StatTraceEntry> _emptySteps =
        Array.AsReadOnly(Array.Empty<StatTraceEntry>());

    /// <summary>Initializes an immutable stat evaluation trace by defensively copying <paramref name="steps" />.</summary>
    /// <param name="baseValue">The initial value before any operations.</param>
    /// <param name="finalValue">The evaluated value after all operations.</param>
    /// <param name="steps">The ordered per-step trace entries.</param>
    /// <exception cref="ArgumentNullException"><paramref name="steps" /> is <see langword="null" />.</exception>
    public StatEvaluationTrace(float baseValue, float finalValue, IReadOnlyList<StatTraceEntry> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);
        BaseValue = baseValue;
        FinalValue = finalValue;
        if (steps.Count == 0)
        {
            Steps = _emptySteps;
        }
        else
        {
            var copy = new StatTraceEntry[steps.Count];
            for (var i = 0; i < steps.Count; i++)
            {
                copy[i] = steps[i];
            }

            Steps = Array.AsReadOnly(copy);
        }
    }

    /// <summary>
    ///     Initializes a trace directly over a freshly allocated array owned exclusively by this instance.
    /// </summary>
    /// <param name="baseValue">The initial value before any operations.</param>
    /// <param name="finalValue">The evaluated value after all operations.</param>
    /// <param name="ownedSteps">Freshly allocated step array not exposed to callers.</param>
    internal StatEvaluationTrace(float baseValue, float finalValue, StatTraceEntry[] ownedSteps)
    {
        BaseValue = baseValue;
        FinalValue = finalValue;
        Steps = ownedSteps.Length == 0 ? _emptySteps : Array.AsReadOnly(ownedSteps);
    }

    /// <summary>Gets the initial value before any operations.</summary>
    public float BaseValue
    {
        get;
    }

    /// <summary>Gets the final value after all operations have been applied.</summary>
    public float FinalValue
    {
        get;
    }

    /// <summary>Gets the ordered per-step evaluation entries.</summary>
    public IReadOnlyList<StatTraceEntry> Steps
    {
        get;
    }
}
