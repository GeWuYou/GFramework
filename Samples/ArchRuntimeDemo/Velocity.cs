// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace ArchRuntimeDemo;

/// <summary>Sample 2D velocity component defined by the demo application.</summary>
/// <param name="x">Initial horizontal speed in units per second.</param>
/// <param name="y">Initial vertical speed in units per second.</param>
[StructLayout(LayoutKind.Auto)]
internal struct Velocity(float x, float y)
{
    /// <summary>Gets or sets the horizontal speed component.</summary>
    public float X { get; set; } = x;

    /// <summary>Gets or sets the vertical speed component.</summary>
    public float Y { get; set; } = y;
}
