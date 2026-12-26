// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Stats;

/// <summary>Records one evaluated step in a traced stat calculation.</summary>
/// <param name="Index">Zero-based index of the operation in the evaluated sequence.</param>
/// <param name="Operation">The operation that was applied.</param>
/// <param name="InputValue">The running stat value immediately before this step.</param>
/// <param name="OutputValue">The running stat value immediately after this step.</param>
/// <param name="Label">Optional caller-supplied source label for inspector or tooltip display.</param>
public readonly record struct StatTraceEntry(
    int Index,
    StatOperation Operation,
    float InputValue,
    float OutputValue,
    string? Label = null)
{
    /// <summary>Gets the net change introduced by this step (<c>OutputValue - InputValue</c>).</summary>
    public float Delta => OutputValue - InputValue;

    /// <summary>Gets the optional stable identifier of the modifier source.</summary>
    public string? SourceId
    {
        get; init;
    }

    /// <summary>Gets the optional grouping category of the modifier source.</summary>
    public string? Category
    {
        get; init;
    }
}
