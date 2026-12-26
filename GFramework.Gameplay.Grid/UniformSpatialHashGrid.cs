// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     零稳态分配的二维均匀空间哈希网格：使用代际清空的桶头数组与扁平侵入式链表节点数组，
///     支持连续二维坐标下每帧高频重建与半径/矩形邻近实体查询。
/// </summary>
/// <typeparam name="TItem">索引的实体标识或引用类型。</typeparam>
/// <remarks>
///     本类型不是线程安全的；预热容量后，每帧 <see cref="Clear" />、<see cref="Insert" /> 与查询均不产生托管堆分配。
/// </remarks>
public sealed class UniformSpatialHashGrid<TItem>
{
    private readonly float _invCellSize;
    private readonly int _bucketCount;
    private readonly int[] _bucketHeads;
    private readonly uint[] _bucketGen;
    private uint _generation = 1;
    private Entry[] _entries;
    private int _entryCount;

    private struct Entry
    {
        public TItem Item;
        public float X;
        public float Y;
        public int CellX;
        public int CellY;
        public int Next;
    }

    /// <summary>
    ///     使用单元格尺寸、哈希桶数量与初始条目容量初始化均匀空间哈希网格。
    /// </summary>
    /// <param name="cellSize">单个空间格子的世界边长（必须为有限正数）。</param>
    /// <param name="bucketCount">哈希桶数量（建议为素数或 2 的幂，至少为 16，默认 1024）。</param>
    /// <param name="initialCapacity">预分配节点数组容量（至少为 16，默认 256）。</param>
    public UniformSpatialHashGrid(float cellSize, int bucketCount = 1024, int initialCapacity = 256)
    {
        if (!float.IsFinite(cellSize) || cellSize <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(cellSize), cellSize, "Cell size must be finite and positive.");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(bucketCount, 16);
        ArgumentOutOfRangeException.ThrowIfLessThan(initialCapacity, 16);

        CellSize = cellSize;
        _invCellSize = 1f / cellSize;
        _bucketCount = bucketCount;
        _bucketHeads = new int[bucketCount];
        _bucketGen = new uint[bucketCount];
        _entries = new Entry[initialCapacity];
    }

    /// <summary>获取空间网格单元格边长。</summary>
    public float CellSize
    {
        get;
    }

    /// <summary>获取当前帧已插入的条目总数。</summary>
    public int Count => _entryCount;

    /// <summary>以 <c>O(1)</c> 代际递增清空当前帧索引（当条目为引用类型时清理引用避免内存滞留）。</summary>
    public void Clear()
    {
        if (_entryCount > 0 && System.Runtime.CompilerServices.RuntimeHelpers.IsReferenceOrContainsReferences<TItem>())
        {
            Array.Clear(_entries, 0, _entryCount);
        }

        _entryCount = 0;
        var nextGen = unchecked(_generation + 1);
        if (nextGen == 0)
        {
            Array.Clear(_bucketGen);
            nextGen = 1;
        }

        _generation = nextGen;
    }

    /// <summary>将指定实体插入其世界坐标 <c>(x, y)</c> 对应的空间哈希桶。</summary>
    /// <param name="item">实体标识或对象。</param>
    /// <param name="x">世界横坐标。</param>
    /// <param name="y">世界纵坐标。</param>
    public void Insert(TItem item, float x, float y)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y))
        {
            return;
        }

        if (_entryCount == _entries.Length)
        {
            Array.Resize(ref _entries, checked(_entries.Length * 2));
        }

        var cx = ToCell(x);
        var cy = ToCell(y);
        var bucket = HashCell(cx, cy);
        var head = _bucketGen[bucket] == _generation ? _bucketHeads[bucket] : -1;
        var index = _entryCount++;
        _entries[index] = new Entry
        {
            Item = item,
            X = x,
            Y = y,
            CellX = cx,
            CellY = cy,
            Next = head,
        };
        _bucketGen[bucket] = _generation;
        _bucketHeads[bucket] = index;
    }

    /// <summary>查询与圆心 <c>(centerX, centerY)</c> 距离不超过 <paramref name="radius" /> 的所有实体并写入 <paramref name="results" />。</summary>
    /// <param name="centerX">圆心横坐标。</param>
    /// <param name="centerY">圆心纵坐标。</param>
    /// <param name="radius">查询半径（非负有限数）。</param>
    /// <param name="results">接收命中结果的调用方集合（不自动清空以便组合查询，调用方按需先 <c>Clear</c>）。</param>
    /// <returns>本次查询追加的命中实体数。</returns>
    public int QueryRadius(float centerX, float centerY, float radius, ICollection<TItem> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        if (!float.IsFinite(centerX) || !float.IsFinite(centerY) || !float.IsFinite(radius) || radius < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), radius, "Query coordinates and radius must be finite and non-negative.");
        }

        if (_entryCount == 0)
        {
            return 0;
        }

        var minCx = ToCell(centerX - radius);
        var maxCx = ToCell(centerX + radius);
        var minCy = ToCell(centerY - radius);
        var maxCy = ToCell(centerY + radius);
        var radiusSq = radius * radius;
        var found = 0;

        for (var cy = minCy; cy <= maxCy; cy++)
        {
            for (var cx = minCx; cx <= maxCx; cx++)
            {
                found += CollectCellRadius(cx, cy, centerX, centerY, radiusSq, results);
            }
        }

        return found;
    }

    /// <summary>查询落在轴对齐矩形 <c>[minX, maxX] × [minY, maxY]</c> 内的所有实体并写入 <paramref name="results" />。</summary>
    /// <param name="minX">最小横坐标。</param>
    /// <param name="minY">最小纵坐标。</param>
    /// <param name="maxX">最大横坐标。</param>
    /// <param name="maxY">最大纵坐标。</param>
    /// <param name="results">接收命中结果的调用方集合。</param>
    /// <returns>本次查询追加的命中实体数。</returns>
    public int QueryRect(float minX, float minY, float maxX, float maxY, ICollection<TItem> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        if (_entryCount == 0 || maxX < minX || maxY < minY)
        {
            return 0;
        }

        var minCx = ToCell(minX);
        var maxCx = ToCell(maxX);
        var minCy = ToCell(minY);
        var maxCy = ToCell(maxY);
        var found = 0;

        for (var cy = minCy; cy <= maxCy; cy++)
        {
            for (var cx = minCx; cx <= maxCx; cx++)
            {
                found += CollectCellRect(cx, cy, minX, minY, maxX, maxY, results);
            }
        }

        return found;
    }

    private int CollectCellRadius(int cx, int cy, float centerX, float centerY, float radiusSq, ICollection<TItem> results)
    {
        var bucket = HashCell(cx, cy);
        if (_bucketGen[bucket] != _generation)
        {
            return 0;
        }

        var found = 0;
        for (var idx = _bucketHeads[bucket]; idx >= 0; idx = _entries[idx].Next)
        {
            ref readonly var e = ref _entries[idx];
            if (e.CellX != cx || e.CellY != cy)
            {
                continue;
            }

            var dx = e.X - centerX;
            var dy = e.Y - centerY;
            if ((dx * dx) + (dy * dy) <= radiusSq)
            {
                results.Add(e.Item);
                found++;
            }
        }

        return found;
    }

    private int CollectCellRect(int cx, int cy, float minX, float minY, float maxX, float maxY, ICollection<TItem> results)
    {
        var bucket = HashCell(cx, cy);
        if (_bucketGen[bucket] != _generation)
        {
            return 0;
        }

        var found = 0;
        for (var idx = _bucketHeads[bucket]; idx >= 0; idx = _entries[idx].Next)
        {
            ref readonly var e = ref _entries[idx];
            if (e.CellX != cx || e.CellY != cy)
            {
                continue;
            }

            if (e.X >= minX && e.X <= maxX && e.Y >= minY && e.Y <= maxY)
            {
                results.Add(e.Item);
                found++;
            }
        }

        return found;
    }

    private int ToCell(float coord) => (int)MathF.Floor(coord * _invCellSize);

    private int HashCell(int cx, int cy)
    {
        unchecked
        {
            var hash = ((uint)cx * 73856093u) ^ ((uint)cy * 19349663u);
            return (int)(hash % (uint)_bucketCount);
        }
    }
}
