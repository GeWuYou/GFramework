// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Stats;

/// <summary>Selects how a single operand combines with the current value.</summary>
public enum StatOperationKind
{
    /// <summary>Adds the operand to the current value.</summary>
    Add,
    /// <summary>Multiplies the current value by the operand.</summary>
    Multiply,
    /// <summary>Keeps the smaller of the current value and the operand.</summary>
    Minimum,
    /// <summary>Keeps the larger of the current value and the operand.</summary>
    Maximum,
    /// <summary>
    ///     Applies an additive percentage modifier relative to the value at the start of a consecutive
    ///     <see cref="PercentAdd" /> run (e.g., consecutive <c>+0.2</c> and <c>+0.3</c> yield <c>+50%</c> total).
    /// </summary>
    PercentAdd,
    /// <summary>Replaces the current value directly with the operand.</summary>
    Override,
}
