// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Stats;

/// <summary>
///     Describes structured provenance metadata for a single <see cref="StatOperation" /> in a traced evaluation.
/// </summary>
/// <param name="Label">Human-readable display label (e.g., buff or equipment name).</param>
/// <param name="SourceId">Optional stable identifier of the rule, item, or effect source.</param>
/// <param name="Category">Optional grouping category (e.g., <c>"Equipment"</c>, <c>"Buff"</c>, <c>"Aura"</c>).</param>
public readonly record struct StatOperationSource(
    string? Label,
    string? SourceId = null,
    string? Category = null);
