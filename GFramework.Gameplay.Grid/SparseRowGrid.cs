// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     按行惰性分配的稀疏二维网格容器：未写入非默认值的行不分配内存，适用于大尺寸但稀疏分布的覆盖层、标记层或区域数据。
/// </summary>
/// <typeparam name="T">单元格值类型。</typeparam>
public sealed class SparseRowGrid<T>
{
    private readonly T[]?[] _rows;
    private readonly T _defaultValue;
    private int _allocatedRowCount;

    /// <summary>
    ///     创建指定尺寸的按行惰性分配二维网格。
    /// </summary>
    /// <param name="width">网格列数（至少为 1）。</param>
    /// <param name="height">网格行数（至少为 1）。</param>
    /// <param name="defaultValue">未分配行返回的默认值。</param>
    public SparseRowGrid(int width, int height, T defaultValue = default!)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);

        Width = width;
        Height = height;
        _defaultValue = defaultValue;
        _rows = new T[]?[height];
    }

    /// <summary>获取网格列数。</summary>
    public int Width
    {
        get;
    }

    /// <summary>获取网格行数。</summary>
    public int Height
    {
        get;
    }

    /// <summary>获取当前已实际分配底层数组的行数。</summary>
    public int AllocatedRowCount => _allocatedRowCount;

    /// <summary>判断坐标是否位于网格边界内。</summary>
    /// <param name="x">列索引。</param>
    /// <param name="y">行索引。</param>
    /// <returns>位于边界内返回 <see langword="true" />。</returns>
    public bool InBounds(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height;

    /// <summary>按行列索引读取或写入单元格；向未分配行写入默认值时不触发行数组分配。</summary>
    /// <param name="x">列索引。</param>
    /// <param name="y">行索引。</param>
    /// <returns>单元格值。</returns>
    public T this[int x, int y]
    {
        get
        {
            ValidateBounds(x, y);
            var row = _rows[y];
            return row is null ? _defaultValue : row[x];
        }
        set
        {
            ValidateBounds(x, y);
            var row = _rows[y];
            if (row is null)
            {
                if (EqualityComparer<T>.Default.Equals(value, _defaultValue))
                {
                    return;
                }

                row = new T[Width];
                if (!EqualityComparer<T>.Default.Equals(_defaultValue, default!))
                {
                    Array.Fill(row, _defaultValue);
                }

                _rows[y] = row;
                _allocatedRowCount++;
            }

            row[x] = value;
        }
    }

    /// <summary>尝试安全读取指定坐标的值；越界时返回 <see langword="false" />。</summary>
    /// <param name="x">列索引。</param>
    /// <param name="y">行索引。</param>
    /// <param name="value">成功时输出单元格值；越界时输出默认值。</param>
    /// <returns>坐标有效返回 <see langword="true" />。</returns>
    public bool TryGet(int x, int y, out T value)
    {
        if (!InBounds(x, y))
        {
            value = _defaultValue;
            return false;
        }

        var row = _rows[y];
        value = row is null ? _defaultValue : row[x];
        return true;
    }

    /// <summary>尝试获取已分配行的只读切片；若该行尚未分配则返回 <see langword="false" /> 以便快速跳过整行。</summary>
    /// <param name="y">行索引。</param>
    /// <param name="row">已分配时的行只读切片。</param>
    /// <returns>该行已分配返回 <see langword="true" />。</returns>
    public bool TryGetRowSpan(int y, out ReadOnlySpan<T> row)
    {
        if ((uint)y >= (uint)Height)
        {
            throw new ArgumentOutOfRangeException(nameof(y), y, "Y coordinate is out of bounds.");
        }

        var data = _rows[y];
        if (data is null)
        {
            row = [];
            return false;
        }

        row = data;
        return true;
    }

    /// <summary>释放指定行并恢复为未分配默认状态。</summary>
    /// <param name="y">行索引。</param>
    public void ClearRow(int y)
    {
        if ((uint)y >= (uint)Height)
        {
            throw new ArgumentOutOfRangeException(nameof(y), y, "Y coordinate is out of bounds.");
        }

        if (_rows[y] is not null)
        {
            _rows[y] = null;
            _allocatedRowCount--;
        }
    }

    /// <summary>释放全部已分配行并重置为空网格。</summary>
    public void Clear()
    {
        Array.Clear(_rows);
        _allocatedRowCount = 0;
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
