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

    /// <summary>获取当前占地是否为合法的多格占地（宽或高大于 1）。</summary>
    public bool IsMultiTile => IsValid && (Width > 1 || Height > 1);

    /// <summary>
    ///     根据锚点坐标与对齐方式解析占地左上角原点坐标。
    ///     当 <paramref name="centeredAnchor" /> 为 <see langword="false" /> 时直接返回 <paramref name="anchor" />；
    ///     为 <see langword="true" /> 时按 <c>(anchor.X - Width / 2, anchor.Y - Height / 2)</c> 计算左上角原点。
    /// </summary>
    /// <param name="anchor">放置锚点坐标。</param>
    /// <param name="centeredAnchor">锚点是否表示中心格坐标（默认 <see langword="false" /> 表示左上角）。</param>
    /// <returns>对应的左上角原点坐标。</returns>
    /// <exception cref="InvalidOperationException">占地尺寸非法时抛出。</exception>
    /// <exception cref="OverflowException">坐标计算超出 Int32 范围时抛出。</exception>
    public GridPoint GetOrigin(GridPoint anchor, bool centeredAnchor = false)
    {
        EnsureValid();
        return centeredAnchor
            ? new GridPoint(checked(anchor.X - (Width / 2)), checked(anchor.Y - (Height / 2)))
            : anchor;
    }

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

    /// <summary>判断连续网格坐标 <c>(x, y)</c> 是否落在占地矩形 <c>[origin.X, origin.X + Width] × [origin.Y, origin.Y + Height]</c> 内。</summary>
    /// <param name="origin">左上角锚点坐标。</param>
    /// <param name="x">连续横坐标。</param>
    /// <param name="y">连续纵坐标。</param>
    /// <returns>落在矩形内（含边界）返回 <see langword="true" />。</returns>
    public bool ContainsContinuous(GridPoint origin, float x, float y)
    {
        EnsureValid();
        return x >= origin.X && x <= origin.X + Width && y >= origin.Y && y <= origin.Y + Height;
    }

    /// <summary>
    ///     计算连续坐标点 <c>(px, py)</c> 在该占地矩形 <c>[origin.X, origin.X + Width] × [origin.Y, origin.Y + Height]</c>
    ///     上的最近点（外部点投影到最近边界或顶点，内部点保持原位）。
    /// </summary>
    /// <param name="origin">左上角锚点坐标。</param>
    /// <param name="px">目标连续横坐标。</param>
    /// <param name="py">目标连续纵坐标。</param>
    /// <returns>占地矩形上与 <c>(px, py)</c> 最近的连续坐标 <c>(X, Y)</c>。</returns>
    /// <exception cref="InvalidOperationException">占地尺寸非法时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="px" /> 或 <paramref name="py" /> 为非有限数时抛出。</exception>
    public (float X, float Y) ClosestEdgePoint(GridPoint origin, float px, float py)
    {
        EnsureValid();
        if (!float.IsFinite(px))
        {
            throw new ArgumentOutOfRangeException(nameof(px), px, "Coordinate must be finite.");
        }

        if (!float.IsFinite(py))
        {
            throw new ArgumentOutOfRangeException(nameof(py), py, "Coordinate must be finite.");
        }

        return (Math.Clamp(px, origin.X, origin.X + Width), Math.Clamp(py, origin.Y, origin.Y + Height));
    }

    /// <summary>计算连续坐标点 <c>(x, y)</c> 到该占地矩形边界的最短欧氏距离（落在矩形内返回 <c>0</c>）。</summary>
    /// <param name="origin">左上角锚点坐标。</param>
    /// <param name="x">连续横坐标。</param>
    /// <param name="y">连续纵坐标。</param>
    /// <returns>最短欧氏距离。</returns>
    public float EuclideanDistanceToContinuous(GridPoint origin, float x, float y)
    {
        EnsureValid();
        var cx = Math.Clamp(x, origin.X, origin.X + Width);
        var cy = Math.Clamp(y, origin.Y, origin.Y + Height);
        var dx = x - cx;
        var dy = y - cy;
        return MathF.Sqrt((dx * dx) + (dy * dy));
    }

    /// <summary>
    ///     检测圆心位于 <c>(x, y)</c>、半径为 <paramref name="radius" /> 的圆形实体是否与该占地矩形重叠；
    ///     若重叠则输出将圆推出矩形所需的最小分离位移向量 <c>(pushX, pushY)</c>。
    /// </summary>
    /// <param name="origin">占地左上角坐标。</param>
    /// <param name="x">圆心连续横坐标。</param>
    /// <param name="y">圆心连续纵坐标。</param>
    /// <param name="radius">圆形半径（非负有限数）。</param>
    /// <param name="pushX">输出的 X 轴最小分离位移。</param>
    /// <param name="pushY">输出的 Y 轴最小分离位移。</param>
    /// <returns>存在重叠并计算出分离向量返回 <see langword="true" />。</returns>
    public bool TryResolveOverlapSeparation(
        GridPoint origin,
        float x,
        float y,
        float radius,
        out float pushX,
        out float pushY)
    {
        EnsureValid();
        if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(radius) || radius < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), radius, "Coordinates and radius must be finite and non-negative.");
        }

        float minX = origin.X;
        float minY = origin.Y;
        float maxX = origin.X + Width;
        float maxY = origin.Y + Height;

        var cx = Math.Clamp(x, minX, maxX);
        var cy = Math.Clamp(y, minY, maxY);
        var dx = x - cx;
        var dy = y - cy;
        var distSq = (dx * dx) + (dy * dy);

        if (distSq > 0f)
        {
            if (distSq >= radius * radius)
            {
                pushX = 0f;
                pushY = 0f;
                return false;
            }

            var dist = MathF.Sqrt(distSq);
            var pen = radius - dist;
            pushX = (dx / dist) * pen;
            pushY = (dy / dist) * pen;
            return true;
        }

        // 圆心位于矩形内部或恰好在边界上：沿最近边向外推出并附带半径距离。
        ResolveInteriorSeparation(minX, minY, maxX, maxY, x, y, radius, out pushX, out pushY);
        return true;
    }

    private static void ResolveInteriorSeparation(
        float minX,
        float minY,
        float maxX,
        float maxY,
        float x,
        float y,
        float radius,
        out float pushX,
        out float pushY)
    {
        var toLeft = x - minX;
        var toRight = maxX - x;
        var toTop = y - minY;
        var toBottom = maxY - y;
        var minEdge = MathF.Min(MathF.Min(toLeft, toRight), MathF.Min(toTop, toBottom));
        if (minEdge == toLeft)
        {
            pushX = -(toLeft + radius);
            pushY = 0f;
        }
        else if (minEdge == toRight)
        {
            pushX = toRight + radius;
            pushY = 0f;
        }
        else if (minEdge == toTop)
        {
            pushX = 0f;
            pushY = -(toTop + radius);
        }
        else
        {
            pushX = 0f;
            pushY = toBottom + radius;
        }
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

    /// <summary>
    ///     计算两个矩形占地之间的最短欧氏距离（单元格坐标语义：重叠时为 <c>0</c>，正交相邻为 <c>1</c>，
    ///     对角相邻为 <c>√2</c>，与 <see cref="ManhattanDistanceBetween" />、<see cref="ChebyshevDistanceBetween" /> 及
    ///     <see cref="EuclideanDistanceTo(GridPoint, GridPoint)" /> 保持一致）。
    /// </summary>
    /// <param name="originA">第一个占地左上角。</param>
    /// <param name="footprintA">第一个占地尺寸。</param>
    /// <param name="originB">第二个占地左上角。</param>
    /// <param name="footprintB">第二个占地尺寸。</param>
    /// <returns>最短单精度欧氏距离。</returns>
    public static float DistanceBetween(
        GridPoint originA,
        GridFootprint footprintA,
        GridPoint originB,
        GridFootprint footprintB)
    {
        var rectA = footprintA.ToRect(originA);
        var rectB = footprintB.ToRect(originB);
        var dx = (double)AxisGapLong(rectA.X, (long)rectA.X + rectA.Width - 1L, rectB.X, (long)rectB.X + rectB.Width - 1L);
        var dy = (double)AxisGapLong(rectA.Y, (long)rectA.Y + rectA.Height - 1L, rectB.Y, (long)rectB.Y + rectB.Height - 1L);
        return (float)Math.Sqrt((dx * dx) + (dy * dy));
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

    private static long AxisGapLong(long minA, long maxA, long minB, long maxB)
    {
        if (maxA < minB)
        {
            return minB - maxA;
        }

        if (maxB < minA)
        {
            return minA - maxB;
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
