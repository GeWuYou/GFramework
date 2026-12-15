// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     描述矩形实体在正交网格上的占地尺寸（宽 × 高），并提供占地边界、中心偏移、
///     外圈邻格枚举以及到点/占地的多种网格距离计算。
/// </summary>
/// <param name="Width">占地宽度（至少为 1）。</param>
/// <param name="Height">占地高度（至少为 1）。</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct GridFootprint(int Width, int Height)
{
    /// <summary>获取 1×1 单格占地。</summary>
    public static GridFootprint Unit => new(1, 1);

    /// <summary>获取当前占地尺寸是否合法（宽、高均大于等于 1）。</summary>
    public bool IsValid => Width >= 1 && Height >= 1;

    /// <summary>获取占用的单元格数量。</summary>
    public int CellCount => IsValid ? checked(Width * Height) : 0;

    /// <summary>获取以给定锚点（左上角）放置时的占用矩形。</summary>
    /// <param name="origin">左上角锚点坐标。</param>
    /// <returns>对应的 <see cref="GridRect" />。</returns>
    /// <exception cref="InvalidOperationException">占地尺寸非法时抛出。</exception>
    public GridRect ToRect(GridPoint origin)
    {
        EnsureValid();
        return new GridRect(origin.X, origin.Y, Width, Height);
    }

    /// <summary>计算占地几何中心在连续网格坐标系中的位置（单位：格，格心偏移 +0.5）。</summary>
    /// <param name="origin">左上角锚点坐标。</param>
    /// <returns>连续中心坐标 <c>(CenterX, CenterY)</c>。</returns>
    public (float CenterX, float CenterY) GetContinuousCenter(GridPoint origin)
    {
        EnsureValid();
        return (origin.X + (Width * 0.5f), origin.Y + (Height * 0.5f));
    }

    /// <summary>按行优先顺序枚举以 <paramref name="origin" /> 为左上角的所有占用格。</summary>
    /// <param name="origin">左上角锚点坐标。</param>
    /// <returns>占用单元格坐标序列。</returns>
    public IEnumerable<GridPoint> EnumerateCells(GridPoint origin) => ToRect(origin).EnumeratePoints();

    /// <summary>枚举与占用矩形正交相邻的外部边缘单元格（不重复）。</summary>
    /// <param name="origin">左上角锚点坐标。</param>
    /// <returns>正交外圈单元格坐标序列。</returns>
    public IEnumerable<GridPoint> EnumerateOrthogonalPerimeter(GridPoint origin)
    {
        EnsureValid();
        for (var dx = 0; dx < Width; dx++)
        {
            yield return origin.Offset(dx, -1);
            yield return origin.Offset(dx, Height);
        }

        for (var dy = 0; dy < Height; dy++)
        {
            yield return origin.Offset(-1, dy);
            yield return origin.Offset(Width, dy);
        }
    }

    /// <summary>计算从该占地到目标坐标的最短欧氏距离（单元格坐标语义，落在占地内为 0）。</summary>
    /// <param name="origin">占地左上角坐标。</param>
    /// <param name="target">目标坐标。</param>
    /// <returns>最短欧氏距离。</returns>
    public double EuclideanDistanceTo(GridPoint origin, GridPoint target)
    {
        var rect = ToRect(origin);
        var clamped = rect.Clamp(target);
        return Math.Sqrt(clamped.DistanceSquaredTo(target));
    }

    /// <summary>计算两个矩形占地之间的最短曼哈顿距离（重叠时为 0，正交相邻时为 1）。</summary>
    /// <param name="originA">第一个占地左上角。</param>
    /// <param name="footprintA">第一个占地尺寸。</param>
    /// <param name="originB">第二个占地左上角。</param>
    /// <param name="footprintB">第二个占地尺寸。</param>
    /// <returns>最短曼哈顿距离。</returns>
    public static int ManhattanDistanceBetween(
        GridPoint originA,
        GridFootprint footprintA,
        GridPoint originB,
        GridFootprint footprintB)
    {
        var rectA = footprintA.ToRect(originA);
        var rectB = footprintB.ToRect(originB);
        var dx = AxisGap(rectA.X, rectA.Right - 1, rectB.X, rectB.Right - 1);
        var dy = AxisGap(rectA.Y, rectA.Bottom - 1, rectB.Y, rectB.Bottom - 1);
        return checked(dx + dy);
    }

    /// <summary>计算两个矩形占地之间的最短切比雪夫距离（重叠时为 0，八向相邻时为 1）。</summary>
    /// <param name="originA">第一个占地左上角。</param>
    /// <param name="footprintA">第一个占地尺寸。</param>
    /// <param name="originB">第二个占地左上角。</param>
    /// <param name="footprintB">第二个占地尺寸。</param>
    /// <returns>最短切比雪夫距离。</returns>
    public static int ChebyshevDistanceBetween(
        GridPoint originA,
        GridFootprint footprintA,
        GridPoint originB,
        GridFootprint footprintB)
    {
        var rectA = footprintA.ToRect(originA);
        var rectB = footprintB.ToRect(originB);
        var dx = AxisGap(rectA.X, rectA.Right - 1, rectB.X, rectB.Right - 1);
        var dy = AxisGap(rectA.Y, rectA.Bottom - 1, rectB.Y, rectB.Bottom - 1);
        return Math.Max(dx, dy);
    }

    private static int AxisGap(int minA, int maxA, int minB, int maxB)
    {
        if (maxA < minB)
        {
            return checked(minB - maxA);
        }

        if (maxB < minA)
        {
            return checked(minA - maxB);
        }

        return 0;
    }

    private void EnsureValid()
    {
        if (!IsValid)
        {
            throw new InvalidOperationException(
                string.Create(CultureInfo.InvariantCulture, $"GridFootprint dimensions must be positive (got {Width}x{Height})."));
        }
    }
}
