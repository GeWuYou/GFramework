// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     纯 C# 网格视线检测（Bresenham / 保守型 Supercover DDA）与八象限对称递归阴影投射视野（FOV）算法集。
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             <description>
///                 <see cref="HasLineOfSight" /> 仅检测起点与终点之间的中间格，起点 <c>from</c> 与终点 <c>to</c> 本身不参与遮挡判定；
///                 当 <c>from == to</c> 时直接返回 <see langword="true" /> 且不调用 <c>isOpaque</c>。
///             </description>
///         </item>
///         <item>
///             <description>
///                 <see cref="TraceLine" /> 始终使用标准 8 邻接 Bresenham 算法输出包含起点与终点两端在内的格序列，不执行超覆盖格角展开。
///             </description>
///         </item>
///         <item>
///             <description>
///                 <see cref="ComputeFieldOfView(GridPoint, int, GridRect, Func{int, int, bool}, Action{int, int})" /> 始终标记观察者所在格与可见墙体表面为可见，并在越界处按不透明遮挡处理。
///             </description>
///         </item>
///     </list>
/// </remarks>
public static class GridLineOfSight
{
    private static readonly int[] MultXx = [1, 0, 0, -1, -1, 0, 0, 1];
    private static readonly int[] MultXy = [0, 1, -1, 0, 0, -1, 1, 0];
    private static readonly int[] MultYx = [0, 1, 1, 0, 0, -1, -1, 0];
    private static readonly int[] MultYy = [1, 0, 0, 1, -1, 0, 0, -1];

    /// <summary>
    ///     检测从 <paramref name="from" /> 中心到 <paramref name="to" /> 中心是否存在未被遮挡的直线视线。
    ///     起点与终点自身均不调用 <paramref name="isOpaque" />（允许站在遮挡格内或看到目标/墙体表面）；
    ///     当 <paramref name="from" /> 等于 <paramref name="to" /> 时立即返回 <see langword="true" />。
    /// </summary>
    /// <param name="from">起点格（不作为遮挡格检测）。</param>
    /// <param name="to">终点格（不作为遮挡格检测）。</param>
    /// <param name="isOpaque">判定中间单元格 <c>(x, y)</c> 是否阻挡视线的谓词。</param>
    /// <param name="supercover">
    ///     为 <see langword="false" /> 时使用标准 8 邻接 Bresenham 步进（对角单步移动时不额外检测两侧正交格角）；
    ///     为 <see langword="true" /> 时对非轴对齐线段使用精确整数超覆盖 DDA 遍历线段穿过的全部中间格，
    ///     当射线精确穿过格角时会同时检测两侧正交邻格（排除与 <paramref name="to" /> 重合的格），任一侧不透明即判定阻挡（保守型防擦角穿墙）。
    /// </param>
    /// <returns>中间路径无阻挡返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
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
    ///     使用标准 8 邻接 Bresenham 算法将从 <paramref name="from" /> 到 <paramref name="to" />
    ///     （包含起点与终点两端）的直线单元格依次写入 <paramref name="buffer" />。
    /// </summary>
    /// <param name="from">起点格（始终写入 <c>buffer[0]</c>）。</param>
    /// <param name="to">终点格（始终写入 <c>buffer[count - 1]</c>；与起点相同时仅写入 1 个点）。</param>
    /// <param name="buffer">输出缓冲区，所需最小长度为 <c>max(|to.X - from.X|, |to.Y - from.Y|) + 1</c>。</param>
    /// <param name="count">输出实际写入点数；容量不足时置为 <c>0</c> 且不修改 <paramref name="buffer" />。</param>
    /// <returns>缓冲区足够容纳整条线段返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    /// <remarks>
    ///     本方法使用标准 Bresenham 步进（每步沿主轴推进 1 格，对角步进直接斜移），
    ///     不执行 <see cref="HasLineOfSight" /> 在 <c>supercover: true</c> 下的格角两侧正交邻格展开。
    /// </remarks>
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
    ///     使用八象限递归阴影投射计算以 <paramref name="origin" /> 为中心、欧氏半径不超过 <paramref name="radius" /> 的视野范围。
    /// </summary>
    /// <param name="origin">观察者所在格；当位于 <paramref name="bounds" /> 外时不产生任何回调。</param>
    /// <param name="radius">非负整数视野半径；为 <c>0</c> 时仅标记 <paramref name="origin" /> 可见。</param>
    /// <param name="bounds">地图矩形边界；越界格视为不透明遮挡物且不会调用 <paramref name="markVisible" />。</param>
    /// <param name="isOpaque">判定边界内单元格 <c>(x, y)</c> 是否遮挡视线的谓词；<paramref name="origin" /> 自身不经此谓词判定。</param>
    /// <param name="markVisible">
    ///     对每个可见格调用的回调（含 <paramref name="origin" /> 与处于边界和半径内的可见不透明墙体表面；
    ///     同一格可能在象限接缝处触发多次，调用方实现应幂等）。
    /// </param>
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

        var radiusSq = (double)radius * radius;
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

    /// <summary>
    ///     使用八象限递归阴影投射计算以 <paramref name="origin" /> 为中心、精确浮点欧氏半径不超过 <paramref name="radius" /> 的视野范围。
    /// </summary>
    /// <param name="origin">观察者所在格；当位于 <paramref name="bounds" /> 外时不产生任何回调。</param>
    /// <param name="radius">非负有限浮点视野半径；小于 <c>1f</c> 时仅标记 <paramref name="origin" /> 可见。</param>
    /// <param name="bounds">地图矩形边界；越界格视为不透明遮挡物且不会调用 <paramref name="markVisible" />。</param>
    /// <param name="isOpaque">判定边界内单元格 <c>(x, y)</c> 是否遮挡视线的谓词。</param>
    /// <param name="markVisible">对每个可见格调用的幂等回调。</param>
    public static void ComputeFieldOfView(
        GridPoint origin,
        float radius,
        GridRect bounds,
        Func<int, int, bool> isOpaque,
        Action<int, int> markVisible)
    {
        ArgumentNullException.ThrowIfNull(isOpaque);
        ArgumentNullException.ThrowIfNull(markVisible);
        if (!float.IsFinite(radius) || radius < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), radius, "Radius must be finite and non-negative.");
        }

        if (!bounds.Contains(origin))
        {
            return;
        }

        markVisible(origin.X, origin.Y);
        var maxBoundSpan = Math.Max(
            Math.Max((long)origin.X - bounds.X, (long)bounds.Right - 1 - origin.X),
            Math.Max((long)origin.Y - bounds.Y, (long)bounds.Bottom - 1 - origin.Y));
        var flooredRadius = Math.Floor((double)radius);
        var maxRow = (int)Math.Min(flooredRadius, maxBoundSpan);
        if (maxRow <= 0)
        {
            return;
        }

        var radiusSq = (double)radius * radius;
        for (var octant = 0; octant < 8; octant++)
        {
            CastLight(
                origin,
                maxRow,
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
        double radiusSq,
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
        double radiusSq,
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
            if (inBounds && (((double)dx * dx) + ((double)dy * dy)) <= radiusSq)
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
