// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     零稳态分配的二维均匀空间哈希网格：使用代际清空的桶头/桶尾数组与扁平侵入式链表节点数组，
///     支持连续二维坐标下每帧高频重建、单格确定性 FIFO 顺序以及零分配半径/矩形邻近实体查询。
/// </summary>
/// <typeparam name="TItem">索引的实体标识或引用类型。</typeparam>
/// <remarks>
///     本类型不是线程安全的；预热容量后，每帧 <see cref="Clear" />、<see cref="Insert" /> 与所有查询重载均不产生托管堆分配。
///     同一单元格内按确定性 FIFO 插入顺序返回命中项。
/// </remarks>
public sealed class UniformSpatialHashGrid<TItem>
{
    private static readonly Action<TItem, Action<TItem>> InvokeVisitor = static (item, fn) => fn(item);

    private readonly double _invCellSize;
    private readonly int _bucketCount;
    private readonly int[] _bucketHeads;
    private readonly int[] _bucketTails;
    private readonly uint[] _bucketGen;
    private uint _generation = 1;
    private Entry[] _entries;
    private int _entryCount;
    private int _minCellX = int.MaxValue;
    private int _maxCellX = int.MinValue;
    private int _minCellY = int.MaxValue;
    private int _maxCellY = int.MinValue;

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
        _invCellSize = 1.0 / cellSize;
        _bucketCount = bucketCount;
        _bucketHeads = new int[bucketCount];
        _bucketTails = new int[bucketCount];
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
        _minCellX = int.MaxValue;
        _maxCellX = int.MinValue;
        _minCellY = int.MaxValue;
        _maxCellY = int.MinValue;
        var nextGen = unchecked(_generation + 1);
        if (nextGen == 0)
        {
            Array.Clear(_bucketGen);
            nextGen = 1;
        }

        _generation = nextGen;
    }

    /// <summary>将指定实体按确定性 FIFO 顺序追加至其世界坐标 <c>(x, y)</c> 对应的空间哈希桶。</summary>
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
        if (cx < _minCellX)
        {
            _minCellX = cx;
        }

        if (cx > _maxCellX)
        {
            _maxCellX = cx;
        }

        if (cy < _minCellY)
        {
            _minCellY = cy;
        }

        if (cy > _maxCellY)
        {
            _maxCellY = cy;
        }

        var bucket = HashCell(cx, cy);
        var index = _entryCount++;
        _entries[index] = new Entry
        {
            Item = item,
            X = x,
            Y = y,
            CellX = cx,
            CellY = cy,
            Next = -1,
        };

        // 维护桶尾指针以 O(1) 尾部追加，确保同一单元格内遍历严格保持 FIFO 插入顺序。
        if (_bucketGen[bucket] != _generation)
        {
            _bucketGen[bucket] = _generation;
            _bucketHeads[bucket] = index;
            _bucketTails[bucket] = index;
        }
        else
        {
            _entries[_bucketTails[bucket]].Next = index;
            _bucketTails[bucket] = index;
        }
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
        ValidateRadiusQuery(centerX, centerY, radius);
        if (!TryPrepareRadiusQuery(centerX, centerY, radius, out var clamped, out var radiusSq))
        {
            return 0;
        }

        if (ShouldUseLinearScan(clamped))
        {
            return ScanEntriesRadius(centerX, centerY, radiusSq, results);
        }

        var found = 0;
        for (long cy = clamped.MinY; cy <= clamped.MaxY; cy++)
        {
            for (long cx = clamped.MinX; cx <= clamped.MaxX; cx++)
            {
                found += CollectCellRadius((int)cx, (int)cy, centerX, centerY, radiusSq, results);
            }
        }

        return found;
    }

    /// <summary>零堆分配地查询与圆心 <c>(centerX, centerY)</c> 距离不超过 <paramref name="radius" /> 的所有实体并按确定性 FIFO 顺序回调 <paramref name="visitor" />。</summary>
    /// <param name="centerX">圆心横坐标。</param>
    /// <param name="centerY">圆心纵坐标。</param>
    /// <param name="radius">查询半径（非负有限数）。</param>
    /// <param name="visitor">对每个命中实体执行的回调委托。</param>
    /// <returns>本次查询命中的实体总数。</returns>
    public int QueryRadius(float centerX, float centerY, float radius, Action<TItem> visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        return QueryRadius(centerX, centerY, radius, InvokeVisitor, visitor);
    }

    /// <summary>
    ///     使用显式状态上下文零闭包、零堆分配地查询与圆心 <c>(centerX, centerY)</c> 距离不超过
    ///     <paramref name="radius" /> 的所有实体并按确定性 FIFO 顺序回调 <paramref name="visitor" />。
    /// </summary>
    /// <typeparam name="TState">透传给访问器回调的上下文状态类型。</typeparam>
    /// <param name="centerX">圆心横坐标。</param>
    /// <param name="centerY">圆心纵坐标。</param>
    /// <param name="radius">查询半径（非负有限数）。</param>
    /// <param name="visitor">对每个命中实体执行的无状态回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <returns>本次查询命中的实体总数。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="visitor" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">坐标或半径非法时抛出。</exception>
    public int QueryRadius<TState>(
        float centerX,
        float centerY,
        float radius,
        Action<TItem, TState> visitor,
        TState state)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        ValidateRadiusQuery(centerX, centerY, radius);
        if (!TryPrepareRadiusQuery(centerX, centerY, radius, out var clamped, out var radiusSq))
        {
            return 0;
        }

        if (ShouldUseLinearScan(clamped))
        {
            return ScanEntriesRadiusVisitor(centerX, centerY, radiusSq, visitor, state);
        }

        var found = 0;
        for (long cy = clamped.MinY; cy <= clamped.MaxY; cy++)
        {
            for (long cx = clamped.MinX; cx <= clamped.MaxX; cx++)
            {
                found += CollectCellRadiusVisitor((int)cx, (int)cy, centerX, centerY, radiusSq, visitor, state);
            }
        }

        return found;
    }

    /// <summary>零堆分配地查询与圆心 <c>(centerX, centerY)</c> 距离不超过 <paramref name="radius" /> 的实体，并按确定性 FIFO 顺序写入调用方 <paramref name="destination" /> 切片（写满即停止）。</summary>
    /// <param name="centerX">圆心横坐标。</param>
    /// <param name="centerY">圆心纵坐标。</param>
    /// <param name="radius">查询半径（非负有限数）。</param>
    /// <param name="destination">接收命中结果的调用方预分配切片。</param>
    /// <returns>实际写入 <paramref name="destination" /> 的实体数（不超过 <c>destination.Length</c>）。</returns>
    public int QueryRadius(float centerX, float centerY, float radius, Span<TItem> destination)
    {
        ValidateRadiusQuery(centerX, centerY, radius);
        if (destination.IsEmpty || !TryPrepareRadiusQuery(centerX, centerY, radius, out var clamped, out var radiusSq))
        {
            return 0;
        }

        if (ShouldUseLinearScan(clamped))
        {
            return ScanEntriesRadiusSpan(centerX, centerY, radiusSq, destination);
        }

        var written = 0;
        for (long cy = clamped.MinY; cy <= clamped.MaxY && written < destination.Length; cy++)
        {
            for (long cx = clamped.MinX; cx <= clamped.MaxX && written < destination.Length; cx++)
            {
                written = CollectCellRadiusSpan((int)cx, (int)cy, centerX, centerY, radiusSq, destination, written);
            }
        }

        return written;
    }

    /// <summary>查询落在轴对齐矩形 <c>[minX, maxX] × [minY, maxY]</c> 内的所有实体并写入 <paramref name="results" />。</summary>
    /// <param name="minX">最小横坐标（必须为有限数）。</param>
    /// <param name="minY">最小纵坐标（必须为有限数）。</param>
    /// <param name="maxX">最大横坐标（必须为有限数）。</param>
    /// <param name="maxY">最大纵坐标（必须为有限数）。</param>
    /// <param name="results">接收命中结果的调用方集合。</param>
    /// <returns>本次查询追加的命中实体数；矩形倒置（<c>maxX &lt; minX</c> 或 <c>maxY &lt; minY</c>）时返回 <c>0</c>。</returns>
    /// <exception cref="ArgumentOutOfRangeException">任意边界坐标为非有限数（<see cref="float.NaN" /> 或无穷大）时抛出。</exception>
    public int QueryRect(float minX, float minY, float maxX, float maxY, ICollection<TItem> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        ValidateFiniteBound(minX, nameof(minX));
        ValidateFiniteBound(minY, nameof(minY));
        ValidateFiniteBound(maxX, nameof(maxX));
        ValidateFiniteBound(maxY, nameof(maxY));

        if (_entryCount == 0 || maxX < minX || maxY < minY)
        {
            return 0;
        }

        var query = new CellBounds(ToCell(minX), ToCell(maxX), ToCell(minY), ToCell(maxY));
        if (!TryClampToOccupiedCells(query, out var clamped))
        {
            return 0;
        }

        if (ShouldUseLinearScan(clamped))
        {
            return ScanEntriesRect(minX, minY, maxX, maxY, results);
        }

        var found = 0;
        for (long cy = clamped.MinY; cy <= clamped.MaxY; cy++)
        {
            for (long cx = clamped.MinX; cx <= clamped.MaxX; cx++)
            {
                found += CollectCellRect((int)cx, (int)cy, minX, minY, maxX, maxY, results);
            }
        }

        return found;
    }

    /// <summary>
    ///     使用显式状态上下文零闭包、零堆分配地查询落在轴对齐矩形 <c>[minX, maxX] × [minY, maxY]</c>
    ///     内的所有实体并按确定性 FIFO 顺序回调 <paramref name="visitor" />。
    /// </summary>
    /// <typeparam name="TState">透传给访问器回调的上下文状态类型。</typeparam>
    /// <param name="minX">最小横坐标（必须为有限数）。</param>
    /// <param name="minY">最小纵坐标（必须为有限数）。</param>
    /// <param name="maxX">最大横坐标（必须为有限数）。</param>
    /// <param name="maxY">最大纵坐标（必须为有限数）。</param>
    /// <param name="visitor">对每个命中实体执行的无状态回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <returns>本次查询命中的实体总数；矩形倒置时返回 <c>0</c>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="visitor" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">任意边界坐标为非有限数时抛出。</exception>
    public int QueryRect<TState>(
        float minX,
        float minY,
        float maxX,
        float maxY,
        Action<TItem, TState> visitor,
        TState state)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        ValidateFiniteBound(minX, nameof(minX));
        ValidateFiniteBound(minY, nameof(minY));
        ValidateFiniteBound(maxX, nameof(maxX));
        ValidateFiniteBound(maxY, nameof(maxY));

        if (_entryCount == 0 || maxX < minX || maxY < minY)
        {
            return 0;
        }

        var query = new CellBounds(ToCell(minX), ToCell(maxX), ToCell(minY), ToCell(maxY));
        if (!TryClampToOccupiedCells(query, out var clamped))
        {
            return 0;
        }

        if (ShouldUseLinearScan(clamped))
        {
            return ScanEntriesRectVisitor(minX, minY, maxX, maxY, visitor, state);
        }

        var found = 0;
        for (long cy = clamped.MinY; cy <= clamped.MaxY; cy++)
        {
            for (long cx = clamped.MinX; cx <= clamped.MaxX; cx++)
            {
                found += CollectCellRectVisitor((int)cx, (int)cy, minX, minY, maxX, maxY, visitor, state);
            }
        }

        return found;
    }

    /// <summary>
    ///     轴对齐单元格闭区间边界，用于在查询与占用包围盒裁剪之间传递范围。
    /// </summary>
    /// <param name="MinX">最小单元格横坐标。</param>
    /// <param name="MaxX">最大单元格横坐标。</param>
    /// <param name="MinY">最小单元格纵坐标。</param>
    /// <param name="MaxY">最大单元格纵坐标。</param>
    [StructLayout(LayoutKind.Auto)]
    private readonly record struct CellBounds(int MinX, int MaxX, int MinY, int MaxY);

    private static void ValidateRadiusQuery(float centerX, float centerY, float radius)
    {
        if (!float.IsFinite(centerX) || !float.IsFinite(centerY) || !float.IsFinite(radius) || radius < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), radius, "Query coordinates and radius must be finite and non-negative.");
        }
    }

    private bool TryPrepareRadiusQuery(float centerX, float centerY, float radius, out CellBounds clamped, out double radiusSq)
    {
        radiusSq = (double)radius * radius;
        if (_entryCount == 0)
        {
            clamped = default;
            return false;
        }

        var query = new CellBounds(
            ToCell((double)centerX - radius),
            ToCell((double)centerX + radius),
            ToCell((double)centerY - radius),
            ToCell((double)centerY + radius));
        return TryClampToOccupiedCells(query, out clamped);
    }

    private static void ValidateFiniteBound(float value, string paramName)
    {
        if (!float.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Query bounds must be finite.");
        }
    }

    private bool TryClampToOccupiedCells(CellBounds query, out CellBounds clamped)
    {
        if (query.MinX > _maxCellX || query.MaxX < _minCellX || query.MinY > _maxCellY || query.MaxY < _minCellY)
        {
            clamped = default;
            return false;
        }

        clamped = new CellBounds(
            Math.Max(query.MinX, _minCellX),
            Math.Min(query.MaxX, _maxCellX),
            Math.Max(query.MinY, _minCellY),
            Math.Min(query.MaxY, _maxCellY));
        return true;
    }

    private bool ShouldUseLinearScan(CellBounds bounds)
    {
        var spanX = (long)bounds.MaxX - bounds.MinX + 1L;
        var spanY = (long)bounds.MaxY - bounds.MinY + 1L;
        return spanX > _entryCount || spanY > _entryCount || spanX * spanY > _entryCount;
    }

    private int ScanEntriesRadius(float centerX, float centerY, double radiusSq, ICollection<TItem> results)
    {
        var found = 0;
        for (var i = 0; i < _entryCount; i++)
        {
            ref readonly var e = ref _entries[i];
            var dx = (double)e.X - centerX;
            var dy = (double)e.Y - centerY;
            if ((dx * dx) + (dy * dy) <= radiusSq)
            {
                results.Add(e.Item);
                found++;
            }
        }

        return found;
    }

    private int ScanEntriesRadiusVisitor<TState>(
        float centerX,
        float centerY,
        double radiusSq,
        Action<TItem, TState> visitor,
        TState state)
    {
        var found = 0;
        for (var i = 0; i < _entryCount; i++)
        {
            ref readonly var e = ref _entries[i];
            var dx = (double)e.X - centerX;
            var dy = (double)e.Y - centerY;
            if ((dx * dx) + (dy * dy) <= radiusSq)
            {
                visitor(e.Item, state);
                found++;
            }
        }

        return found;
    }

    private int ScanEntriesRadiusSpan(float centerX, float centerY, double radiusSq, Span<TItem> destination)
    {
        var written = 0;
        for (var i = 0; i < _entryCount && written < destination.Length; i++)
        {
            ref readonly var e = ref _entries[i];
            var dx = (double)e.X - centerX;
            var dy = (double)e.Y - centerY;
            if ((dx * dx) + (dy * dy) <= radiusSq)
            {
                destination[written++] = e.Item;
            }
        }

        return written;
    }

    private int ScanEntriesRect(float minX, float minY, float maxX, float maxY, ICollection<TItem> results)
    {
        var found = 0;
        for (var i = 0; i < _entryCount; i++)
        {
            ref readonly var e = ref _entries[i];
            if (e.X >= minX && e.X <= maxX && e.Y >= minY && e.Y <= maxY)
            {
                results.Add(e.Item);
                found++;
            }
        }

        return found;
    }

    private int ScanEntriesRectVisitor<TState>(
        float minX,
        float minY,
        float maxX,
        float maxY,
        Action<TItem, TState> visitor,
        TState state)
    {
        var found = 0;
        for (var i = 0; i < _entryCount; i++)
        {
            ref readonly var e = ref _entries[i];
            if (e.X >= minX && e.X <= maxX && e.Y >= minY && e.Y <= maxY)
            {
                visitor(e.Item, state);
                found++;
            }
        }

        return found;
    }

    private int CollectCellRadius(int cx, int cy, float centerX, float centerY, double radiusSq, ICollection<TItem> results)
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

            var dx = (double)e.X - centerX;
            var dy = (double)e.Y - centerY;
            if ((dx * dx) + (dy * dy) <= radiusSq)
            {
                results.Add(e.Item);
                found++;
            }
        }

        return found;
    }

    private int CollectCellRadiusVisitor<TState>(
        int cx,
        int cy,
        float centerX,
        float centerY,
        double radiusSq,
        Action<TItem, TState> visitor,
        TState state)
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

            var dx = (double)e.X - centerX;
            var dy = (double)e.Y - centerY;
            if ((dx * dx) + (dy * dy) <= radiusSq)
            {
                visitor(e.Item, state);
                found++;
            }
        }

        return found;
    }

    private int CollectCellRadiusSpan(
        int cx,
        int cy,
        float centerX,
        float centerY,
        double radiusSq,
        Span<TItem> destination,
        int written)
    {
        var bucket = HashCell(cx, cy);
        if (_bucketGen[bucket] != _generation)
        {
            return written;
        }

        for (var idx = _bucketHeads[bucket]; idx >= 0 && written < destination.Length; idx = _entries[idx].Next)
        {
            ref readonly var e = ref _entries[idx];
            if (e.CellX != cx || e.CellY != cy)
            {
                continue;
            }

            var dx = (double)e.X - centerX;
            var dy = (double)e.Y - centerY;
            if ((dx * dx) + (dy * dy) <= radiusSq)
            {
                destination[written++] = e.Item;
            }
        }

        return written;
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

    private int CollectCellRectVisitor<TState>(
        int cx,
        int cy,
        float minX,
        float minY,
        float maxX,
        float maxY,
        Action<TItem, TState> visitor,
        TState state)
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
                visitor(e.Item, state);
                found++;
            }
        }

        return found;
    }

    private int ToCell(double coord)
    {
        var scaled = Math.Floor(coord * _invCellSize);
        if (scaled <= int.MinValue)
        {
            return int.MinValue;
        }

        if (scaled >= int.MaxValue)
        {
            return int.MaxValue;
        }

        return (int)scaled;
    }

    private int HashCell(int cx, int cy)
    {
        unchecked
        {
            var hash = ((uint)cx * 73856093u) ^ ((uint)cy * 19349663u);
            return (int)(hash % (uint)_bucketCount);
        }
    }
}
