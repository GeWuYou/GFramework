// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     纯 C# 网格视线检测（Bresenham / Supercover）与八象限对称递归阴影投射视野（FOV）算法集。
/// </summary>
public static class GridLineOfSight
{
    private static readonly int[] MultXx = [1, 0, 0, -1, -1, 0, 0, 1];
    private static readonly int[] MultXy = [0, 1, -1, 0, 0, -1, 1, 0];
    private static readonly int[] MultYx = [0, 1, 1, 0, 0, -1, -1, 0];
    private static readonly int[] MultYy = [1, 0, 0, 1, -1, 0, 0, -1];

    /// <summary>
    ///     检测从 <paramref name="from" /> 到 <paramref name="to" /> 是否存在未被遮挡的直线视线。
    ///     起点与终点自身不计为中间遮挡格（允许看到墙壁表面或目标所在格）。
    /// </summary>
    /// <param name="from">起点格。</param>
    /// <param name="to">终点格。</param>
    /// <param name="isOpaque">判定单元格 <c>(x, y)</c> 是否阻挡视线的谓词。</param>
    /// <param name="supercover">为 <see langword="true" /> 时使用精确整数超覆盖 DDA 遍历线段穿过的全部中间格（含精确经过格角时的两侧邻格），防止视线擦角穿墙。</param>
    /// <returns>无阻挡返回 <see langword="true" />。</returns>
    public static bool HasLineOfSight(
        GridPoint from,
        GridPoint to,
        Func<int, int, bool> isOpaque,
        bool supercover = false)
    {
        ArgumentNullException.ThrowIfNull(isOpaque);
        if (from == to)
        {
            return true;
        }

        return supercover
            ? HasSupercoverLineOfSight(from, to, isOpaque)
            : HasBresenhamLineOfSight(from, to, isOpaque);
    }

    private static bool HasBresenhamLineOfSight(
        GridPoint from,
        GridPoint to,
        Func<int, int, bool> isOpaque)
    {
        var x = from.X;
        var y = from.Y;
        var dx = Math.Abs(to.X - from.X);
        var dy = Math.Abs(to.Y - from.Y);
        var sx = from.X < to.X ? 1 : -1;
        var sy = from.Y < to.Y ? 1 : -1;
        var err = dx - dy;

        while (true)
        {
            var e2 = err * 2;
            if (e2 > -dy)
            {
                err -= dy;
                x += sx;
            }

            if (e2 < dx)
            {
                err += dx;
                y += sy;
            }

            if (x == to.X && y == to.Y)
            {
                return true;
            }

            if (isOpaque(x, y))
            {
                return false;
            }
        }
    }

    private static bool HasSupercoverLineOfSight(
        GridPoint from,
        GridPoint to,
        Func<int, int, bool> isOpaque)
    {
        var dx = Math.Abs((long)to.X - from.X);
        var dy = Math.Abs((long)to.Y - from.Y);
        if (dx == 0 || dy == 0)
        {
            return HasBresenhamLineOfSight(from, to, isOpaque);
        }

        var x = from.X;
        var y = from.Y;
        var sx = from.X < to.X ? 1 : -1;
        var sy = from.Y < to.Y ? 1 : -1;
        var tMaxX = dy;
        var tMaxY = dx;
        var tDeltaX = 2L * dy;
        var tDeltaY = 2L * dx;

        while (x != to.X || y != to.Y)
        {
            if (tMaxX < tMaxY)
            {
                x += sx;
                tMaxX += tDeltaX;
            }
            else if (tMaxY < tMaxX)
            {
                y += sy;
                tMaxY += tDeltaY;
            }
            else
            {
                var side1Blocked = (x + sx != to.X || y != to.Y) && isOpaque(x + sx, y);
                var side2Blocked = (x != to.X || y + sy != to.Y) && isOpaque(x, y + sy);
                if (side1Blocked || side2Blocked)
                {
                    return false;
                }

                x += sx;
                y += sy;
                tMaxX += tDeltaX;
                tMaxY += tDeltaY;
            }

            if (x == to.X && y == to.Y)
            {
                return true;
            }

            if (isOpaque(x, y))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     使用 Bresenham 算法将从 <paramref name="from" /> 到 <paramref name="to" />（含两端）的直线单元格写入 <paramref name="buffer" />。
    /// </summary>
    /// <param name="from">起点格。</param>
    /// <param name="to">终点格。</param>
    /// <param name="buffer">输出缓冲区。</param>
    /// <param name="count">输出实际写入点数；容量不足时为 0。</param>
    /// <returns>缓冲区足够容纳整条线段返回 <see langword="true" />。</returns>
    public static bool TraceLine(GridPoint from, GridPoint to, Span<GridPoint> buffer, out int count)
    {
        var x = from.X;
        var y = from.Y;
        var dx = Math.Abs(to.X - from.X);
        var dy = Math.Abs(to.Y - from.Y);
        var required = Math.Max(dx, dy) + 1;
        if (buffer.Length < required)
        {
            count = 0;
            return false;
        }

        var sx = from.X < to.X ? 1 : -1;
        var sy = from.Y < to.Y ? 1 : -1;
        var err = dx - dy;
        var idx = 0;

        while (true)
        {
            buffer[idx++] = new GridPoint(x, y);
            if (x == to.X && y == to.Y)
            {
                count = idx;
                return true;
            }

            var e2 = err * 2;
            if (e2 > -dy)
            {
                err -= dy;
                x += sx;
            }

            if (e2 < dx)
            {
                err += dx;
                y += sy;
            }
        }
    }

    /// <summary>
    ///     使用八象限递归阴影投射计算以 <paramref name="origin" /> 为中心、半径为 <paramref name="radius" /> 的视野范围。
    /// </summary>
    /// <param name="origin">观察者所在格。</param>
    /// <param name="radius">非负整数视野半径。</param>
    /// <param name="bounds">地图矩形边界。</param>
    /// <param name="isOpaque">判定单元格 <c>(x, y)</c> 是否遮挡视线的谓词。</param>
    /// <param name="markVisible">对每个可见格调用的回调（同一格可能在象限接缝处触发多次，调用方实现应幂等）。</param>
    public static void ComputeFieldOfView(
        GridPoint origin,
        int radius,
        GridRect bounds,
        Func<int, int, bool> isOpaque,
        Action<int, int> markVisible)
    {
        ArgumentNullException.ThrowIfNull(isOpaque);
        ArgumentNullException.ThrowIfNull(markVisible);
        ArgumentOutOfRangeException.ThrowIfNegative(radius);
        if (!bounds.Contains(origin))
        {
            return;
        }

        markVisible(origin.X, origin.Y);
        if (radius == 0)
        {
            return;
        }

        var radiusSq = (long)radius * radius;
        for (var octant = 0; octant < 8; octant++)
        {
            CastLight(
                origin,
                radius,
                radiusSq,
                bounds,
                isOpaque,
                markVisible,
                row: 1,
                startSlope: 1.0f,
                endSlope: 0.0f,
                octant);
        }
    }

    private static void CastLight(
        GridPoint origin,
        int radius,
        long radiusSq,
        GridRect bounds,
        Func<int, int, bool> isOpaque,
        Action<int, int> markVisible,
        int row,
        float startSlope,
        float endSlope,
        int octant)
    {
        if (startSlope < endSlope)
        {
            return;
        }

        var xx = MultXx[octant];
        var xy = MultXy[octant];
        var yx = MultYx[octant];
        var yy = MultYy[octant];
        var nextStartSlope = startSlope;

        for (var j = row; j <= radius; j++)
        {
            if (ScanOctantRow(
                    origin,
                    radius,
                    radiusSq,
                    bounds,
                    isOpaque,
                    markVisible,
                    j,
                    octant,
                    xx,
                    xy,
                    yx,
                    yy,
                    ref startSlope,
                    endSlope,
                    ref nextStartSlope))
            {
                break;
            }
        }
    }

    private static bool ScanOctantRow(
        GridPoint origin,
        int radius,
        long radiusSq,
        GridRect bounds,
        Func<int, int, bool> isOpaque,
        Action<int, int> markVisible,
        int j,
        int octant,
        int xx,
        int xy,
        int yx,
        int yy,
        ref float startSlope,
        float endSlope,
        ref float nextStartSlope)
    {
        var blocked = false;
        var dy = -j;
        for (var dx = -j; dx <= 0; dx++)
        {
            var leftSlope = (dx - 0.5f) / (dy + 0.5f);
            var rightSlope = (dx + 0.5f) / (dy - 0.5f);
            if (startSlope < rightSlope)
            {
                continue;
            }

            if (endSlope > leftSlope)
            {
                break;
            }

            var mapX = origin.X + (dx * xx) + (dy * xy);
            var mapY = origin.Y + (dx * yx) + (dy * yy);
            var inBounds = bounds.Contains(mapX, mapY);
            if (inBounds && ((long)dx * dx) + ((long)dy * dy) <= radiusSq)
            {
                markVisible(mapX, mapY);
            }

            var cellOpaque = !inBounds || isOpaque(mapX, mapY);
            if (blocked)
            {
                if (cellOpaque)
                {
                    nextStartSlope = rightSlope;
                }
                else
                {
                    blocked = false;
                    startSlope = nextStartSlope;
                }
            }
            else if (cellOpaque && j < radius)
            {
                blocked = true;
                CastLight(origin, radius, radiusSq, bounds, isOpaque, markVisible, j + 1, startSlope, leftSlope, octant);
                nextStartSlope = rightSlope;
            }
        }

        return blocked;
    }
}
