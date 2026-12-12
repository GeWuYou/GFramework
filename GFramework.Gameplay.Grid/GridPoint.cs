// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Grid;

/// <summary>正交网格中的整数坐标。</summary>
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
public readonly record struct GridPoint(int X, int Y)
{
    /// <summary>平移坐标。</summary>
    public GridPoint Offset(int dx, int dy) => new(checked(X + dx), checked(Y + dy));

    /// <summary>计算曼哈顿距离。</summary>
    public int ManhattanTo(GridPoint other) => checked(Math.Abs(X - other.X) + Math.Abs(Y - other.Y));

    /// <summary>计算切比雪夫距离。</summary>
    public int ChebyshevTo(GridPoint other) => checked(Math.Max(Math.Abs(X - other.X), Math.Abs(Y - other.Y)));

    /// <summary>计算欧氏距离平方。</summary>
    public int DistanceSquaredTo(GridPoint other)
    {
        checked
        {
            var dx = X - other.X;
            var dy = Y - other.Y;
            return dx * dx + dy * dy;
        }
    }

    /// <summary>按右、左、下、上依次写入四个正交邻居。</summary>
    public void WriteNeighbors(Span<GridPoint> output)
    {
        if (output.Length < 4)
        {
            throw new ArgumentException("Four neighbor slots are required.", nameof(output));
        }

        output[0] = Offset(1, 0);
        output[1] = Offset(-1, 0);
        output[2] = Offset(0, 1);
        output[3] = Offset(0, -1);
    }
}
