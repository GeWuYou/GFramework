// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Stats;

/// <summary>
///     Immutable view of an active modifier registered in a <see cref="StatContainer" />.
/// </summary>
/// <param name="Handle">Unique handle identifying the modifier registration.</param>
/// <param name="StatKey">The stat key to which this modifier applies.</param>
/// <param name="Operation">The numeric stat operation performed by this modifier.</param>
/// <param name="Order">Bucket evaluation order (lower values evaluate first).</param>
/// <param name="Source">Structured provenance metadata associated with the modifier.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct StatModifierEntry(
    StatModifierHandle Handle,
    string StatKey,
    StatOperation Operation,
    int Order,
    StatOperationSource Source);
