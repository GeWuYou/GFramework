// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     按列分片的写时复制（Copy-on-Write）二维网格容器：
///     克隆快照仅复制列引用数组（<c>O(Width)</c>），写入单格仅在目标列被共享时复制单列（<c>O(Height)</c>），
///     适合高频快照/回滚或渲染线程只读视图场景。
/// </summary>
/// <typeparam name="T">单元格元素类型。</typeparam>
public sealed class CopyOnWriteColumnGrid<T>
{
    private readonly T[][] _columns;
    private readonly bool[] _shared;

    /// <summary>
    ///     创建指定尺寸的按列写时复制二维网格。
    /// </summary>
    /// <param name="width">网格列数（至少为 1）。</param>
    /// <param name="height">网格行数（至少为 1）。</param>
    /// <param name="defaultValue">可选初始填充值。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width" /> 或 <paramref name="height" /> 小于 1 时抛出。</exception>
    public CopyOnWriteColumnGrid(int width, int height, T defaultValue = default!)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);

        Width = width;
        Height = height;
        _columns = new T[width][];
        _shared = new bool[width];

        for (var x = 0; x < width; x++)
        {
            var col = new T[height];
            if (!EqualityComparer<T>.Default.Equals(defaultValue, default!))
            {
                Array.Fill(col, defaultValue);
            }

            _columns[x] = col;
        }
    }

    private CopyOnWriteColumnGrid(int width, int height, T[][] sharedColumns)
    {
        Width = width;
        Height = height;
        _columns = sharedColumns;
        _shared = new bool[width];
        Array.Fill(_shared, value: true);
    }

    /// <summary>获取网格宽度（列数）。</summary>
    public int Width
    {
        get;
    }

    /// <summary>获取网格高度（行数）。</summary>
    public int Height
    {
        get;
    }

    /// <summary>获取当前网格的矩形边界 <c>[0, Width) × [0, Height)</c>。</summary>
    public GridRect Bounds => new(0, 0, Width, Height);

    /// <summary>判断坐标是否位于网格边界内。</summary>
    /// <param name="x">列索引。</param>
    /// <param name="y">行索引。</param>
    /// <returns>在边界内返回 <see langword="true" />。</returns>
    public bool InBounds(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height;

    /// <summary>判断坐标是否位于网格边界内。</summary>
    /// <param name="point">单元格坐标。</param>
    /// <returns>在边界内返回 <see langword="true" />。</returns>
    public bool InBounds(GridPoint point) => InBounds(point.X, point.Y);

    /// <summary>按行列索引读取或写入单元格值；写入共享列时自动执行列级写时复制。</summary>
    /// <param name="x">列索引。</param>
    /// <param name="y">行索引。</param>
    /// <returns>单元格值。</returns>
    public T this[int x, int y]
    {
        get
        {
            ValidateBounds(x, y);
            return _columns[x][y];
        }
        set
        {
            ValidateBounds(x, y);
            if (EqualityComparer<T>.Default.Equals(_columns[x][y], value))
            {
                return;
            }

            EnsureColumnOwned(x);
            _columns[x][y] = value;
        }
    }

    /// <summary>按 <see cref="GridPoint" /> 读取或写入单元格值。</summary>
    /// <param name="point">单元格坐标。</param>
    /// <returns>单元格值。</returns>
    public T this[GridPoint point]
    {
        get => this[point.X, point.Y];
        set => this[point.X, point.Y] = value;
    }

    /// <summary>以写时复制语义创建独立逻辑副本（共享全部底层列数组直至任意一侧写入）。</summary>
    /// <returns>逻辑独立的网格快照。</returns>
    public CopyOnWriteColumnGrid<T> Clone()
    {
        Array.Fill(_shared, value: true);
        var clonedColumns = new T[Width][];
        Array.Copy(_columns, clonedColumns, Width);
        return new CopyOnWriteColumnGrid<T>(Width, Height, clonedColumns);
    }

    /// <summary>将指定列的只读切片返回给调用方（用于批量扫描或行/列编码）。</summary>
    /// <param name="x">列索引。</param>
    /// <returns>该列的只读元素切片。</returns>
    public ReadOnlySpan<T> GetColumnSpan(int x)
    {
        if ((uint)x >= (uint)Width)
        {
            throw new ArgumentOutOfRangeException(nameof(x), x, "Column index is out of bounds.");
        }

        return _columns[x];
    }

    /// <summary>
    ///     判断当前网格第 <paramref name="x" /> 列是否与 <paramref name="other" /> 共享同一底层列数组实例（<c>O(1)</c> 引用比较），
    ///     便于双快照差分扫描跳过未修改列。
    /// </summary>
    /// <param name="other">另一份写时复制网格快照。</param>
    /// <param name="x">列索引。</param>
    /// <returns>底层列数组为同一引用返回 <see langword="true" />。</returns>
    public bool SharesColumnWith(CopyOnWriteColumnGrid<T> other, int x)
    {
        ArgumentNullException.ThrowIfNull(other);
        if ((uint)x >= (uint)Width)
        {
            throw new ArgumentOutOfRangeException(nameof(x), x, "Column index is out of bounds.");
        }

        return (uint)x < (uint)other.Width && ReferenceEquals(_columns[x], other._columns[x]);
    }

    /// <summary>将所有单元格按给定值重新填充（解除共享并复用自有列缓冲）。</summary>
    /// <param name="value">填充值。</param>
    public void Fill(T value)
    {
        for (var x = 0; x < Width; x++)
        {
            EnsureColumnOwned(x);
            Array.Fill(_columns[x], value);
        }
    }

    private void EnsureColumnOwned(int x)
    {
        if (!_shared[x])
        {
            return;
        }

        var copy = new T[Height];
        Array.Copy(_columns[x], copy, Height);
        _columns[x] = copy;
        _shared[x] = false;
    }

    private void ValidateBounds(int x, int y)
    {
        if ((uint)x >= (uint)Width)
        {
            throw new ArgumentOutOfRangeException(nameof(x), x, "X coordinate is out of bounds.");
        }

        if ((uint)y >= (uint)Height)
        {
            throw new ArgumentOutOfRangeException(nameof(y), y, "Y coordinate is out of bounds.");
        }
    }
}
