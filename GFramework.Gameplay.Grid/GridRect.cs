// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     正交整数网格中的轴对齐矩形区域（左闭右开语义：<c>[X, X + Width) × [Y, Y + Height)</c>）。
/// </summary>
/// <param name="X">左上角（最小）横坐标。</param>
/// <param name="Y">左上角（最小）纵坐标。</param>
/// <param name="Width">宽度（非负整数）。</param>
/// <param name="Height">高度（非负整数）。</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct GridRect(int X, int Y, int Width, int Height)
{
    /// <summary>获取空矩形（零面积）。</summary>
    public static GridRect Empty => new(0, 0, 0, 0);

    /// <summary>获取左上角原点坐标。</summary>
    public GridPoint Origin => new(X, Y);

    /// <summary>获取右侧排他边界横坐标（<c>X + Width</c>）。</summary>
    public int Right => checked(X + Width);

    /// <summary>获取底侧排他边界纵坐标（<c>Y + Height</c>）。</summary>
    public int Bottom => checked(Y + Height);

    /// <summary>获取矩形包含的单元格总数；宽度或高度小于等于 0 时为 0。</summary>
    public int Area => Width > 0 && Height > 0 ? checked(Width * Height) : 0;

    /// <summary>获取矩形是否为空（宽度或高度小于等于 0）。</summary>
    public bool IsEmpty => Width <= 0 || Height <= 0;

    /// <summary>由两个对角端点（均包含）构造包围矩形。</summary>
    /// <param name="a">第一个端点。</param>
    /// <param name="b">第二个端点。</param>
    /// <returns>包含两个端点的最小矩形。</returns>
    public static GridRect FromInclusive(GridPoint a, GridPoint b)
    {
        var minX = Math.Min(a.X, b.X);
        var minY = Math.Min(a.Y, b.Y);
        var maxX = Math.Max(a.X, b.X);
        var maxY = Math.Max(a.Y, b.Y);
        return new GridRect(minX, minY, checked(maxX - minX + 1), checked(maxY - minY + 1));
    }

    /// <summary>判断指定坐标是否落在矩形内部。</summary>
    /// <param name="point">待检测坐标。</param>
    /// <returns>坐标在矩形范围内返回 <see langword="true" />。</returns>
    public bool Contains(GridPoint point) => Contains(point.X, point.Y);

    /// <summary>判断指定坐标是否落在矩形内部。</summary>
    /// <param name="x">横坐标。</param>
    /// <param name="y">纵坐标。</param>
    /// <returns>坐标在矩形范围内返回 <see langword="true" />。</returns>
    public bool Contains(int x, int y) =>
        Width > 0 && Height > 0 && x >= X && x < Right && y >= Y && y < Bottom;

    /// <summary>判断当前矩形是否完全包含另一个非空矩形。</summary>
    /// <param name="other">目标矩形。</param>
    /// <returns>完全包含返回 <see langword="true" />。</returns>
    public bool Contains(GridRect other) =>
        !IsEmpty && !other.IsEmpty &&
        other.X >= X && other.Y >= Y && other.Right <= Right && other.Bottom <= Bottom;

    /// <summary>判断两个矩形是否存在重叠单元格。</summary>
    /// <param name="other">另一个矩形。</param>
    /// <returns>存在重叠返回 <see langword="true" />。</returns>
    public bool Intersects(GridRect other) =>
        !IsEmpty && !other.IsEmpty &&
        X < other.Right && Right > other.X && Y < other.Bottom && Bottom > other.Y;

    /// <summary>计算当前矩形与另一个矩形的交集；无交集时返回 <see cref="Empty" />。</summary>
    /// <param name="other">另一个矩形。</param>
    /// <returns>交集矩形。</returns>
    public GridRect Intersect(GridRect other)
    {
        if (!Intersects(other))
        {
            return Empty;
        }

        var left = Math.Max(X, other.X);
        var top = Math.Max(Y, other.Y);
        var right = Math.Min(Right, other.Right);
        var bottom = Math.Min(Bottom, other.Bottom);
        return new GridRect(left, top, right - left, bottom - top);
    }

    /// <summary>按给定外边距向四边扩张（或传入负值收缩）矩形。</summary>
    /// <param name="margin">各边增减量。</param>
    /// <returns>调整后的矩形；若宽高缩减至非正则返回 <see cref="Empty" />。</returns>
    public GridRect Inflate(int margin)
    {
        if (IsEmpty)
        {
            return Empty;
        }

        var newWidth = checked(Width + (margin * 2));
        var newHeight = checked(Height + (margin * 2));
        if (newWidth <= 0 || newHeight <= 0)
        {
            return Empty;
        }

        return new GridRect(checked(X - margin), checked(Y - margin), newWidth, newHeight);
    }

    /// <summary>将坐标夹取至当前非空矩形内部。</summary>
    /// <param name="point">输入坐标。</param>
    /// <returns>夹取后的坐标。</returns>
    /// <exception cref="InvalidOperationException">当前矩形为空时抛出。</exception>
    public GridPoint Clamp(GridPoint point)
    {
        if (IsEmpty)
        {
            throw new InvalidOperationException("Cannot clamp a point to an empty GridRect.");
        }

        return new GridPoint(
            Math.Clamp(point.X, X, Right - 1),
            Math.Clamp(point.Y, Y, Bottom - 1));
    }

    /// <summary>计算指定坐标到当前非空矩形边界的最小切比雪夫距离（在矩形内为 0）。</summary>
    /// <param name="point">目标坐标。</param>
    /// <returns>最小切比雪夫距离。</returns>
    /// <exception cref="InvalidOperationException">当前矩形为空时抛出。</exception>
    public int ChebyshevDistanceTo(GridPoint point)
    {
        var clamped = Clamp(point);
        return clamped.ChebyshevTo(point);
    }

    /// <summary>计算指定坐标到当前非空矩形边界的最小曼哈顿距离（在矩形内为 0）。</summary>
    /// <param name="point">目标坐标。</param>
    /// <returns>最小曼哈顿距离。</returns>
    /// <exception cref="InvalidOperationException">当前矩形为空时抛出。</exception>
    public int ManhattanDistanceTo(GridPoint point)
    {
        var clamped = Clamp(point);
        return clamped.ManhattanTo(point);
    }

    /// <summary>按行优先顺序枚举矩形内的全部单元格坐标。</summary>
    /// <returns>单元格坐标序列。</returns>
    public IEnumerable<GridPoint> EnumeratePoints()
    {
        if (IsEmpty)
        {
            yield break;
        }

        var maxY = Bottom;
        var maxX = Right;
        for (var y = Y; y < maxY; y++)
        {
            for (var x = X; x < maxX; x++)
            {
                yield return new GridPoint(x, y);
            }
        }
    }
}
