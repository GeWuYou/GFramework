// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Stats;

/// <summary>
///     Opaque value-type handle uniquely identifying a modifier registered in a <see cref="StatContainer" />.
/// </summary>
/// <param name="Id">Monotonically assigned positive modifier identifier; <c>0</c> denotes <see cref="Empty" />.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct StatModifierHandle(long Id)
{
    /// <summary>Gets an empty (unassigned) modifier handle.</summary>
    public static StatModifierHandle Empty => default;

    /// <summary>Gets a value indicating whether this handle represents a valid positive identifier.</summary>
    public bool IsValid => Id > 0;
}
