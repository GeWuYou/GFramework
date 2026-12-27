// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Tools.ApiDocExtractor.Tests;

/// <summary>
///     Read-only struct fixture verifying struct kind classification and operator extraction.
/// </summary>
/// <remarks>
///     Initializes a new instance of the <see cref="ReadOnlyPoint" /> struct.
/// </remarks>
/// <param name="x">Horizontal coordinate.</param>
/// <param name="y">Vertical coordinate.</param>
[StructLayout(LayoutKind.Auto)]
public readonly struct ReadOnlyPoint(int x, int y)
{

    /// <summary>
    ///     Gets the horizontal coordinate.
    /// </summary>
    public int X
    {
        get;
    } = x;

    /// <summary>
    ///     Gets the vertical coordinate.
    /// </summary>
    public int Y
    {
        get;
    } = y;

    /// <summary>
    ///     Adds two points component-wise.
    /// </summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <returns>Component-wise sum.</returns>
    public static ReadOnlyPoint Add(ReadOnlyPoint left, ReadOnlyPoint right)
    {
        return new ReadOnlyPoint(left.X + right.X, left.Y + right.Y);
    }

    /// <summary>
    ///     Converts the point to its Manhattan magnitude.
    /// </summary>
    /// <returns>Sum of coordinates.</returns>
    public int ToInt32()
    {
        return X + Y;
    }

    /// <summary>
    ///     Adds two points using the overloaded addition operator.
    /// </summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <returns>Component-wise sum.</returns>
    public static ReadOnlyPoint operator +(ReadOnlyPoint left, ReadOnlyPoint right)
    {
        return Add(left, right);
    }

    /// <summary>
    ///     Explicitly converts a point to an integer magnitude.
    /// </summary>
    /// <param name="point">Point to convert.</param>
    /// <returns>Sum of coordinates.</returns>
    public static explicit operator int(ReadOnlyPoint point)
    {
        return point.ToInt32();
    }
}
