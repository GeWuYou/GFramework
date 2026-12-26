// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GodotIntegration;

/// <summary>Sample 2D position component owned by the Godot integration sample.</summary>
/// <param name="x">Initial X coordinate.</param>
/// <param name="y">Initial Y coordinate.</param>
[StructLayout(LayoutKind.Auto)]
internal struct DemoPosition(float x, float y)
{
    /// <summary>Gets or sets the X coordinate.</summary>
    public float X { get; set; } = x;

    /// <summary>Gets or sets the Y coordinate.</summary>
    public float Y { get; set; } = y;
}
