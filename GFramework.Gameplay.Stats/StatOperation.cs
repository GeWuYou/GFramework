// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Stats;

/// <summary>A single step in an ordered stat calculation.</summary>
/// <param name="Kind">The operation applied to the current value.</param>
/// <param name="Operand">The operand combined with the current value.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct StatOperation(StatOperationKind Kind, float Operand)
{
    /// <summary>Creates an additive operation that adds <paramref name="operand" /> to the running value.</summary>
    /// <param name="operand">The value to add.</param>
    /// <returns>An additive <see cref="StatOperation" />.</returns>
    public static StatOperation Add(float operand) => new(StatOperationKind.Add, operand);

    /// <summary>Creates a multiplicative operation that scales the running value by <paramref name="operand" />.</summary>
    /// <param name="operand">The scale factor.</param>
    /// <returns>A multiplicative <see cref="StatOperation" />.</returns>
    public static StatOperation Multiply(float operand) => new(StatOperationKind.Multiply, operand);

    /// <summary>Creates an upper-bound operation that keeps the smaller of the running value and <paramref name="operand" />.</summary>
    /// <param name="operand">The upper bound.</param>
    /// <returns>A minimum-clamping <see cref="StatOperation" />.</returns>
    public static StatOperation Min(float operand) => new(StatOperationKind.Minimum, operand);

    /// <summary>Creates a lower-bound operation that keeps the larger of the running value and <paramref name="operand" />.</summary>
    /// <param name="operand">The lower bound.</param>
    /// <returns>A maximum-clamping <see cref="StatOperation" />.</returns>
    public static StatOperation Max(float operand) => new(StatOperationKind.Maximum, operand);

    /// <summary>
    ///     Creates a lower-bound (floor) clamping operation that guarantees the running value is at least
    ///     <paramref name="value" /> (equivalent to <c>MathF.Max(current, value)</c>, i.e. <see cref="StatOperationKind.Maximum" />).
    /// </summary>
    /// <param name="value">The minimum allowed value (lower bound).</param>
    /// <returns>A lower-bound clamping <see cref="StatOperation" />.</returns>
    public static StatOperation Floor(float value) => new(StatOperationKind.Maximum, value);

    /// <summary>
    ///     Creates an upper-bound (ceiling) clamping operation that guarantees the running value is at most
    ///     <paramref name="value" /> (equivalent to <c>MathF.Min(current, value)</c>, i.e. <see cref="StatOperationKind.Minimum" />).
    /// </summary>
    /// <param name="value">The maximum allowed value (upper bound).</param>
    /// <returns>An upper-bound clamping <see cref="StatOperation" />.</returns>
    public static StatOperation Ceiling(float value) => new(StatOperationKind.Minimum, value);

    /// <summary>
    ///     Creates an additive percentage operation (e.g. <c>0.25f</c> for <c>+25%</c>) that stacks additively
    ///     across consecutive <see cref="StatOperationKind.PercentAdd" /> entries.
    /// </summary>
    /// <param name="operand">The fractional percentage delta (e.g., <c>0.2f</c> for +20%).</param>
    /// <returns>An additive-percentage <see cref="StatOperation" />.</returns>
    public static StatOperation PercentAdd(float operand) => new(StatOperationKind.PercentAdd, operand);

    /// <summary>Creates an override operation that replaces the running value with <paramref name="operand" />.</summary>
    /// <param name="operand">The replacement value.</param>
    /// <returns>An override <see cref="StatOperation" />.</returns>
    public static StatOperation Override(float operand) => new(StatOperationKind.Override, operand);
}
