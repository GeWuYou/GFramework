// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Stats;

/// <summary>A single step in an ordered stat calculation.</summary>
/// <param name="Kind">The operation applied to the current value.</param>
/// <param name="Operand">The operand combined with the current value.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct StatOperation(StatOperationKind Kind, float Operand);
