// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace ArchRuntimeDemo;

/// <summary>Sample 2D position component defined by the demo application.</summary>
/// <param name="x">Initial X coordinate.</param>
/// <param name="y">Initial Y coordinate.</param>
[StructLayout(LayoutKind.Auto)]
internal struct Position(float x, float y)
{
    /// <summary>Gets or sets the X coordinate.</summary>
    public float X { get; set; } = x;

    /// <summary>Gets or sets the Y coordinate.</summary>
    public float Y { get; set; } = y;
}
