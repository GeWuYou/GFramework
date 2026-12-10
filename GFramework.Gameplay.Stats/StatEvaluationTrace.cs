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
    /// <summary>Initializes an immutable stat evaluation trace.</summary>
    /// <param name="baseValue">The initial value before any operations.</param>
    /// <param name="finalValue">The evaluated value after all operations.</param>
    /// <param name="steps">The ordered per-step trace entries.</param>
    /// <exception cref="ArgumentNullException"><paramref name="steps" /> is <see langword="null" />.</exception>
    public StatEvaluationTrace(float baseValue, float finalValue, IReadOnlyList<StatTraceEntry> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);
        BaseValue = baseValue;
        FinalValue = finalValue;
        Steps = steps;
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
