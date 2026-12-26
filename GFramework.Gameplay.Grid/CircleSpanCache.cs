// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     欧氏圆盘水平行跨度预计算缓存：按整数半径缓存对称的 <see cref="CircleRowSpan" /> 序列，
///     使范围伤害、光环、建筑覆盖与视野填充无需每帧重复执行圆方程判定或堆分配。
/// </summary>
public static class CircleSpanCache
{
    private const int MaxCachedRadius = 128;
    private static readonly ConcurrentDictionary<int, CircleRowSpan[]> Cache = new();

    /// <summary>
    ///     获取指定整数半径（满足 <c>dx*dx + dy*dy &lt;= radius*radius</c>）的对称水平行跨度只读切片。
    /// </summary>
    /// <param name="radius">非负整数半径。</param>
    /// <returns>按 <see cref="CircleRowSpan.Dy" /> 升序排列的水平行跨度切片。</returns>
    public static ReadOnlySpan<CircleRowSpan> GetRowSpans(int radius)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(radius);
        if (radius <= MaxCachedRadius)
        {
            return Cache.GetOrAdd(radius, static r => BuildRowSpans(r));
        }

        return BuildRowSpans(radius);
    }

    /// <summary>
    ///     无堆分配地遍历以 <paramref name="center" /> 为圆心、位于 <paramref name="bounds" /> 内的全部欧氏圆盘单元格。
    /// </summary>
    /// <param name="center">圆心单元格坐标。</param>
    /// <param name="radius">非负整数半径。</param>
    /// <param name="bounds">允许访问的矩形裁剪边界。</param>
    /// <param name="visitor">对每个命中单元格 <c>(x, y)</c> 执行的回调。</param>
    public static void ForEachCell(GridPoint center, int radius, GridRect bounds, Action<int, int> visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        ArgumentOutOfRangeException.ThrowIfNegative(radius);
        if (bounds.IsEmpty)
        {
            return;
        }

        var spans = GetRowSpans(radius);
        for (var i = 0; i < spans.Length; i++)
        {
            var span = spans[i];
            var y = center.Y + span.Dy;
            if (y < bounds.Y || y >= bounds.Bottom)
            {
                continue;
            }

            var xStart = Math.Max(bounds.X, center.X + span.MinDx);
            var xEnd = Math.Min(bounds.Right - 1, center.X + span.MaxDx);
            for (var x = xStart; x <= xEnd; x++)
            {
                visitor(x, y);
            }
        }
    }

    /// <summary>
    ///     枚举以 <paramref name="center" /> 为圆心的全部欧氏圆盘单元格坐标。
    /// </summary>
    /// <param name="center">圆心单元格坐标。</param>
    /// <param name="radius">非负整数半径。</param>
    /// <returns>按行优先顺序排列的单元格坐标序列。</returns>
    public static IEnumerable<GridPoint> EnumerateCells(GridPoint center, int radius)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(radius);
        var spans = radius <= MaxCachedRadius
            ? Cache.GetOrAdd(radius, static r => BuildRowSpans(r))
            : BuildRowSpans(radius);
        return EnumerateCellsCore(center, spans);
    }

    private static IEnumerable<GridPoint> EnumerateCellsCore(GridPoint center, CircleRowSpan[] spans)
    {
        for (var i = 0; i < spans.Length; i++)
        {
            var span = spans[i];
            var y = center.Y + span.Dy;
            for (var dx = span.MinDx; dx <= span.MaxDx; dx++)
            {
                yield return new GridPoint(center.X + dx, y);
            }
        }
    }

    private static CircleRowSpan[] BuildRowSpans(int radius)
    {
        var count = (radius * 2) + 1;
        var spans = new CircleRowSpan[count];
        var r2 = (long)radius * radius;
        for (var dy = -radius; dy <= radius; dy++)
        {
            var remaining = r2 - ((long)dy * dy);
            var maxDx = remaining <= 0 ? 0 : (int)Math.Floor(Math.Sqrt(remaining));
            spans[dy + radius] = new CircleRowSpan(dy, -maxDx, maxDx);
        }

        return spans;
    }
}
