// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Grid;

/// <summary>正交网格中的整数坐标。</summary>
/// <param name="X">横坐标。</param>
/// <param name="Y">纵坐标。</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct GridPoint(int X, int Y)
{
    private const double OctantAxisRatioThreshold = 2.4142135623730951; // tan(67.5°) = 1 + sqrt(2)

    private static readonly GridPoint[] CardinalDirectionsArray =
    [
        new(1, 0),
        new(-1, 0),
        new(0, 1),
        new(0, -1),
    ];

    private static readonly GridPoint[] AllDirectionsArray =
    [
        new(1, 0),
        new(-1, 0),
        new(0, 1),
        new(0, -1),
        new(1, 1),
        new(1, -1),
        new(-1, 1),
        new(-1, -1),
    ];

    /// <summary>获取坐标原点 <c>(0, 0)</c>。</summary>
    public static GridPoint Zero => default;

    /// <summary>获取四个正交单位方向（右、左、下、上）的只读零分配视图。</summary>
    public static ReadOnlySpan<GridPoint> CardinalDirections => CardinalDirectionsArray;

    /// <summary>获取八个相邻单位方向（前四项为正交方向，后四项为对角方向）的只读零分配视图。</summary>
    public static ReadOnlySpan<GridPoint> AllDirections => AllDirectionsArray;

    /// <summary>获取当前坐标或方向向量是否同时具有非零横纵分量（对角方向）。</summary>
    public bool IsDiagonal => X != 0 && Y != 0;

    /// <summary>获取当前单元格的连续几何中心坐标 <c>(X + 0.5f, Y + 0.5f)</c>。</summary>
    public (float X, float Y) Center => (X + 0.5f, Y + 0.5f);

    /// <summary>按位移坐标平移当前坐标。</summary>
    /// <param name="delta">位移坐标。</param>
    /// <returns>平移后的坐标。</returns>
    /// <exception cref="OverflowException">坐标超出 Int32 范围。</exception>
    public GridPoint Offset(GridPoint delta) => Offset(delta.X, delta.Y);

    /// <summary>平移坐标。</summary>
    /// <param name="dx">横向偏移。</param>
    /// <param name="dy">纵向偏移。</param>
    /// <returns>平移后的坐标。</returns>
    /// <exception cref="OverflowException">坐标超出 Int32 范围。</exception>
    public GridPoint Offset(int dx, int dy) => new(checked(X + dx), checked(Y + dy));

    /// <summary>计算两个坐标分量之和（受溢出检查保护）。</summary>
    /// <param name="left">左操作数。</param>
    /// <param name="right">右操作数。</param>
    /// <returns>相加后的坐标。</returns>
    /// <exception cref="OverflowException">任一分量超出 Int32 范围。</exception>
    public static GridPoint operator +(GridPoint left, GridPoint right) =>
        new(checked(left.X + right.X), checked(left.Y + right.Y));

    /// <summary>计算两个坐标分量之差（受溢出检查保护）。</summary>
    /// <param name="left">被减坐标。</param>
    /// <param name="right">减数坐标。</param>
    /// <returns>相减后的位移坐标。</returns>
    /// <exception cref="OverflowException">任一分量超出 Int32 范围。</exception>
    public static GridPoint operator -(GridPoint left, GridPoint right) =>
        new(checked(left.X - right.X), checked(left.Y - right.Y));

    /// <summary>计算坐标的逐分量取反结果（受溢出检查保护）。</summary>
    /// <param name="point">输入坐标。</param>
    /// <returns>取反后的坐标。</returns>
    /// <exception cref="OverflowException">任一分量等于 <see cref="int.MinValue" /> 时抛出。</exception>
    public static GridPoint operator -(GridPoint point) =>
        new(checked(-point.X), checked(-point.Y));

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

    /// <summary>计算到目标坐标的欧氏直线距离。</summary>
    /// <param name="other">目标坐标。</param>
    /// <returns>单精度欧氏距离。</returns>
    public float EuclideanTo(GridPoint other)
    {
        var dx = (double)X - other.X;
        var dy = (double)Y - other.Y;
        return (float)Math.Sqrt((dx * dx) + (dy * dy));
    }

    /// <summary>
    ///     将任意整数偏移量 <c>(dx, dy)</c> 量化为最接近的四个正交单位方向之一；
    ///     零向量返回 <see cref="Zero" />，横纵绝对值相等时确定性优先水平轴。
    /// </summary>
    /// <param name="dx">横向偏移量。</param>
    /// <param name="dy">纵向偏移量。</param>
    /// <returns>单位正交方向或 <see cref="Zero" />。</returns>
    public static GridPoint NormalizeCardinal(int dx, int dy)
    {
        if (dx == 0 && dy == 0)
        {
            return Zero;
        }

        var absX = Math.Abs((long)dx);
        var absY = Math.Abs((long)dy);
        if (absX >= absY)
        {
            return new GridPoint(dx > 0 ? 1 : -1, 0);
        }

        return new GridPoint(0, dy > 0 ? 1 : -1);
    }

    /// <summary>
    ///     将任意整数偏移量 <c>(dx, dy)</c> 按 8 个 45° 方位扇区（各占 ±22.5°）量化为最接近的八向单位方向；
    ///     零向量返回 <see cref="Zero" />。
    /// </summary>
    /// <param name="dx">横向偏移量。</param>
    /// <param name="dy">纵向偏移量。</param>
    /// <returns>八向单位方向（每分量位于 <c>[-1, 1]</c>）或 <see cref="Zero" />。</returns>
    public static GridPoint NormalizeOctant(int dx, int dy)
    {
        if (dx == 0 && dy == 0)
        {
            return Zero;
        }

        var absX = (double)Math.Abs((long)dx);
        var absY = (double)Math.Abs((long)dy);
        if (absX > absY * OctantAxisRatioThreshold)
        {
            return new GridPoint(dx > 0 ? 1 : -1, 0);
        }

        if (absY > absX * OctantAxisRatioThreshold)
        {
            return new GridPoint(0, dy > 0 ? 1 : -1);
        }

        return new GridPoint(dx > 0 ? 1 : -1, dy > 0 ? 1 : -1);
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
