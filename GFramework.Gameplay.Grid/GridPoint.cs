// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Grid;

/// <summary>正交网格中的整数坐标。</summary>
/// <param name="X">横坐标。</param>
/// <param name="Y">纵坐标。</param>
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
public readonly record struct GridPoint(int X, int Y)
{
    /// <summary>平移坐标。</summary>
    /// <param name="dx">横向偏移。</param>
    /// <param name="dy">纵向偏移。</param>
    /// <returns>平移后的坐标。</returns>
    /// <exception cref="OverflowException">坐标超出 Int32 范围。</exception>
    public GridPoint Offset(int dx, int dy) => new(checked(X + dx), checked(Y + dy));

    /// <summary>计算曼哈顿距离。</summary>
    /// <param name="other">目标坐标。</param>
    /// <returns>曼哈顿距离。</returns>
    /// <exception cref="OverflowException">坐标差或结果超出 Int32 范围。</exception>
    public int ManhattanTo(GridPoint other) => checked(Math.Abs(X - other.X) + Math.Abs(Y - other.Y));

    /// <summary>计算切比雪夫距离。</summary>
    /// <param name="other">目标坐标。</param>
    /// <returns>切比雪夫距离。</returns>
    /// <exception cref="OverflowException">坐标差或结果超出 Int32 范围。</exception>
    public int ChebyshevTo(GridPoint other) => checked(Math.Max(Math.Abs(X - other.X), Math.Abs(Y - other.Y)));

    /// <summary>计算欧氏距离平方。</summary>
    /// <param name="other">目标坐标。</param>
    /// <returns>欧氏距离平方。</returns>
    /// <exception cref="OverflowException">坐标差或结果超出 Int32 范围。</exception>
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
    /// <param name="output">至少容纳四个坐标的目标缓冲区。</param>
    /// <exception cref="ArgumentException">目标长度小于四。</exception>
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
