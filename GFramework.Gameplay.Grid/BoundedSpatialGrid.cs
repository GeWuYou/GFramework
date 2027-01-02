// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     固定边界 <c>[0..Width) × [0..Height)</c> 的零哈希碰撞二维扁平侵入式空间网格：
///     使用按格直址的桶头/桶尾/代际数组与扁平侵入式链表数组（<c>_bucketHead[]</c> / <c>_next[]</c> / <c>_items[]</c>），
///     提供 <c>O(1)</c> 清空、单格确定性 FIFO 顺序、无装箱值类型单元格枚举器，以及零闭包矩形/圆盘范围查询。
/// </summary>
/// <typeparam name="TItem">索引的实体标识或对象类型。</typeparam>
/// <remarks>
///     本类型不是线程安全的；完成容量预热后，每帧 <see cref="Clear" />、<see cref="Insert(int, int, TItem)" />、
///     <see cref="QueryCell(int, int)" />、<see cref="QueryRect{TState}(int, int, int, int, Action{TItem, TState}, TState)" />
///     与 <see cref="QueryRadius{TState}(int, int, int, Action{TItem, TState}, TState)" /> 均严格保持 0 字节托管堆分配。
/// </remarks>
public sealed class BoundedSpatialGrid<TItem>
{
    private readonly int[] _bucketHead;
    private readonly int[] _bucketTail;
    private readonly uint[] _bucketGen;
    private TItem[] _items;
    private int[] _next;
    private int _count;
    private uint _generation = 1;
    private uint _version;

    /// <summary>
    ///     为固定尺寸二维网格初始化零哈希碰撞空间索引。
    /// </summary>
    /// <param name="width">网格宽度（至少为 1）。</param>
    /// <param name="height">网格高度（至少为 1）。</param>
    /// <param name="initialCapacity">预分配条目数组初始容量（至少为 16，默认 256）。</param>
    /// <exception cref="ArgumentOutOfRangeException">任一参数小于允许最小值时抛出。</exception>
    /// <exception cref="OverflowException">网格总格数超出 Int32 范围时抛出。</exception>
    public BoundedSpatialGrid(int width, int height, int initialCapacity = 256)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(initialCapacity, 16);

        Width = width;
        Height = height;
        var cellCount = checked(width * height);
        _bucketHead = new int[cellCount];
        _bucketTail = new int[cellCount];
        _bucketGen = new uint[cellCount];
        _items = new TItem[initialCapacity];
        _next = new int[initialCapacity];
    }

    /// <summary>获取网格宽度。</summary>
    public int Width
    {
        get;
    }

    /// <summary>获取网格高度。</summary>
    public int Height
    {
        get;
    }

    /// <summary>获取当前帧已插入的条目总数。</summary>
    public int Count => _count;

    /// <summary>
    ///     以 <c>O(1)</c> 代际递增清空当前帧索引（若 <typeparamref name="TItem" /> 包含引用则清理已用区段避免滞留引用）。
    /// </summary>
    public void Clear()
    {
        if (_count > 0 && RuntimeHelpers.IsReferenceOrContainsReferences<TItem>())
        {
            Array.Clear(_items, 0, _count);
        }

        _count = 0;
        _version = unchecked(_version + 1);
        var nextGen = unchecked(_generation + 1);
        if (nextGen == 0)
        {
            Array.Clear(_bucketGen);
            nextGen = 1;
        }

        _generation = nextGen;
    }

    /// <summary>
    ///     将 <paramref name="item" /> 按确定性 FIFO 顺序插入单元格 <c>(cellX, cellY)</c>；
    ///     坐标越界时安全忽略并返回 <see langword="false" />。
    /// </summary>
    /// <param name="cellX">单元格横坐标（有效范围 <c>[0, Width)</c>）。</param>
    /// <param name="cellY">单元格纵坐标（有效范围 <c>[0, Height)</c>）。</param>
    /// <param name="item">待索引实体。</param>
    /// <returns>位于有效网格范围内并成功插入返回 <see langword="true" />；越界返回 <see langword="false" />。</returns>
    public bool Insert(int cellX, int cellY, TItem item)
    {
        if ((uint)cellX >= (uint)Width || (uint)cellY >= (uint)Height)
        {
            return false;
        }

        if (_count == _items.Length)
        {
            var newCapacity = checked(_items.Length * 2);
            Array.Resize(ref _items, newCapacity);
            Array.Resize(ref _next, newCapacity);
        }

        var itemIndex = _count++;
        _items[itemIndex] = item;
        _next[itemIndex] = -1;
        _version = unchecked(_version + 1);

        var cellIndex = (cellY * Width) + cellX;
        if (_bucketGen[cellIndex] != _generation)
        {
            _bucketGen[cellIndex] = _generation;
            _bucketHead[cellIndex] = itemIndex;
            _bucketTail[cellIndex] = itemIndex;
        }
        else
        {
            _next[_bucketTail[cellIndex]] = itemIndex;
            _bucketTail[cellIndex] = itemIndex;
        }

        return true;
    }

    /// <summary>
    ///     将 <paramref name="item" /> 按确定性 FIFO 顺序插入指定单元格；越界时返回 <see langword="false" />。
    /// </summary>
    /// <param name="cell">单元格坐标。</param>
    /// <param name="item">待索引实体。</param>
    /// <returns>位于有效网格范围内并成功插入返回 <see langword="true" />。</returns>
    public bool Insert(GridPoint cell, TItem item) => Insert(cell.X, cell.Y, item);

    /// <summary>
    ///     返回用于零分配 <see langword="foreach" /> 遍历指定单元格内全部条目的值类型枚举包装器；
    ///     越界或空单元格返回空枚举器。
    /// </summary>
    /// <param name="x">单元格横坐标。</param>
    /// <param name="y">单元格纵坐标。</param>
    /// <returns>可零分配遍历的值类型 <see cref="CellEnumerable" />。</returns>
    public CellEnumerable QueryCell(int x, int y)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
        {
            return default;
        }

        var cellIndex = (y * Width) + x;
        if (_bucketGen[cellIndex] != _generation)
        {
            return default;
        }

        return new CellEnumerable(this, _bucketHead[cellIndex], _version);
    }

    /// <summary>返回用于零分配 <see langword="foreach" /> 遍历指定单元格内全部条目的值类型枚举包装器。</summary>
    /// <param name="cell">单元格坐标。</param>
    /// <returns>可零分配遍历的值类型 <see cref="CellEnumerable" />。</returns>
    public CellEnumerable QueryCell(GridPoint cell) => QueryCell(cell.X, cell.Y);

    /// <summary>
    ///     零闭包、零堆分配地遍历闭区间矩形 <c>[minX, maxX] × [minY, maxY]</c> 内的全部单元格条目
    ///     （按行优先与单格 FIFO 顺序）并回调 <paramref name="visitor" />。
    /// </summary>
    /// <typeparam name="TState">透传给回调的上下文状态类型。</typeparam>
    /// <param name="minX">最小横坐标（含）。</param>
    /// <param name="minY">最小纵坐标（含）。</param>
    /// <param name="maxX">最大横坐标（含）。</param>
    /// <param name="maxY">最大纵坐标（含）。</param>
    /// <param name="visitor">对每个命中条目执行的无状态回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <returns>本次查询访问的条目总数。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="visitor" /> 为空时抛出。</exception>
    /// <exception cref="InvalidOperationException">回调期间修改了空间网格内容时抛出。</exception>
    public int QueryRect<TState>(
        int minX,
        int minY,
        int maxX,
        int maxY,
        Action<TItem, TState> visitor,
        TState state)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        if (_count == 0 || maxX < minX || maxY < minY)
        {
            return 0;
        }

        var x0 = Math.Max(0, minX);
        var x1 = Math.Min(Width - 1, maxX);
        var y0 = Math.Max(0, minY);
        var y1 = Math.Min(Height - 1, maxY);
        if (x0 > x1 || y0 > y1)
        {
            return 0;
        }

        var expectedVersion = _version;
        var visited = 0;
        for (var y = y0; y <= y1; y++)
        {
            var rowOffset = y * Width;
            for (var x = x0; x <= x1; x++)
            {
                visited += VisitCell(rowOffset + x, expectedVersion, visitor, state);
            }
        }

        return visited;
    }

    /// <summary>
    ///     零闭包、零堆分配地遍历左闭右开矩形 <paramref name="rect" /> 内的全部单元格条目并回调 <paramref name="visitor" />。
    /// </summary>
    /// <typeparam name="TState">透传给回调的上下文状态类型。</typeparam>
    /// <param name="rect">查询矩形区域（将与网格范围求交）。</param>
    /// <param name="visitor">对每个命中条目执行的无状态回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <returns>本次查询访问的条目总数。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="visitor" /> 为空时抛出。</exception>
    /// <exception cref="InvalidOperationException">回调期间修改了空间网格内容时抛出。</exception>
    public int QueryRect<TState>(GridRect rect, Action<TItem, TState> visitor, TState state)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        if (_count == 0 || rect.IsEmpty)
        {
            return 0;
        }

        var clipped = rect.Intersect(new GridRect(0, 0, Width, Height));
        if (clipped.IsEmpty)
        {
            return 0;
        }

        return QueryRect(clipped.X, clipped.Y, clipped.Right - 1, clipped.Bottom - 1, visitor, state);
    }

    /// <summary>
    ///     零闭包、零堆分配地遍历以 <c>(centerX, centerY)</c> 为圆心、欧氏格距不超过 <paramref name="radius" />
    ///     （满足 <c>dx*dx + dy*dy &lt;= radius*radius</c>）的全部单元格条目并回调 <paramref name="visitor" />。
    /// </summary>
    /// <typeparam name="TState">透传给回调的上下文状态类型。</typeparam>
    /// <param name="centerX">圆心单元格横坐标。</param>
    /// <param name="centerY">圆心单元格纵坐标。</param>
    /// <param name="radius">非负整数半径。</param>
    /// <param name="visitor">对每个命中条目执行的无状态回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <returns>本次查询访问的条目总数。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="visitor" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="radius" /> 为负数时抛出。</exception>
    /// <exception cref="InvalidOperationException">回调期间修改了空间网格内容时抛出。</exception>
    public int QueryRadius<TState>(
        int centerX,
        int centerY,
        int radius,
        Action<TItem, TState> visitor,
        TState state)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        ArgumentOutOfRangeException.ThrowIfNegative(radius);
        if (_count == 0)
        {
            return 0;
        }

        var y0 = (int)Math.Max(0L, (long)centerY - radius);
        var y1 = (int)Math.Min(Height - 1L, (long)centerY + radius);
        if (y0 > y1)
        {
            return 0;
        }

        var r2 = (long)radius * radius;
        var expectedVersion = _version;
        var visited = 0;

        for (var y = y0; y <= y1; y++)
        {
            var dy = (long)y - centerY;
            var rem = r2 - (dy * dy);
            if (rem < 0)
            {
                continue;
            }

            var maxDx = IntegerSquareRoot(rem);
            var x0 = (int)Math.Max(0L, (long)centerX - maxDx);
            var x1 = (int)Math.Min(Width - 1L, (long)centerX + maxDx);
            if (x0 > x1)
            {
                continue;
            }

            var rowOffset = y * Width;
            for (var x = x0; x <= x1; x++)
            {
                visited += VisitCell(rowOffset + x, expectedVersion, visitor, state);
            }
        }

        return visited;
    }

    /// <summary>
    ///     零闭包、零堆分配地遍历以 <paramref name="center" /> 为圆心、欧氏格距不超过 <paramref name="radius" /> 的全部条目。
    /// </summary>
    /// <typeparam name="TState">透传给回调的上下文状态类型。</typeparam>
    /// <param name="center">圆心单元格坐标。</param>
    /// <param name="radius">非负整数半径。</param>
    /// <param name="visitor">对每个命中条目执行的无状态回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <returns>本次查询访问的条目总数。</returns>
    public int QueryRadius<TState>(GridPoint center, int radius, Action<TItem, TState> visitor, TState state) =>
        QueryRadius(center.X, center.Y, radius, visitor, state);

    private int VisitCell<TState>(int cellIndex, uint expectedVersion, Action<TItem, TState> visitor, TState state)
    {
        if (_bucketGen[cellIndex] != _generation)
        {
            return 0;
        }

        var visited = 0;
        for (var idx = _bucketHead[cellIndex]; idx >= 0; idx = _next[idx])
        {
            visitor(_items[idx], state);
            if (_version != expectedVersion)
            {
                throw new InvalidOperationException("BoundedSpatialGrid was modified during query enumeration.");
            }

            visited++;
        }

        return visited;
    }

    private static long IntegerSquareRoot(long value)
    {
        var root = (long)Math.Floor(Math.Sqrt(value));
        while ((root + 1L) * (root + 1L) <= value)
        {
            root++;
        }

        while (root * root > value)
        {
            root--;
        }

        return root;
    }

    /// <summary>
    ///     用于支持无装箱 <see langword="foreach" /> 遍历单个空间格条目的轻量值类型包装器。
    /// </summary>
    [StructLayout(LayoutKind.Auto)]
    public readonly struct CellEnumerable
    {
        private readonly BoundedSpatialGrid<TItem>? _grid;
        private readonly int _head;
        private readonly uint _expectedVersion;

        internal CellEnumerable(BoundedSpatialGrid<TItem> grid, int head, uint expectedVersion)
        {
            _grid = grid;
            _head = head;
            _expectedVersion = expectedVersion;
        }

        /// <summary>获取该单元格当前是否不含任何条目。</summary>
        public bool IsEmpty => _grid is null || _head < 0;

        /// <summary>获取用于 <see langword="foreach" /> 迭代的值类型枚举器。</summary>
        /// <returns>指向该单元格首条目的值类型枚举器。</returns>
        public CellEnumerator GetEnumerator() => new(_grid, _head, _expectedVersion);
    }

    /// <summary>
    ///     遍历单个空间格侵入式链表的值类型枚举器（无装箱、零堆分配、带并发修改守卫）。
    /// </summary>
    [StructLayout(LayoutKind.Auto)]
    public struct CellEnumerator
    {
        private readonly BoundedSpatialGrid<TItem>? _grid;
        private readonly uint _expectedVersion;
        private int _nextIndex;
        private TItem _current;

        internal CellEnumerator(BoundedSpatialGrid<TItem>? grid, int head, uint expectedVersion)
        {
            _grid = grid;
            _nextIndex = head;
            _expectedVersion = expectedVersion;
            _current = default!;
        }

        /// <summary>获取当前迭代位置的条目。</summary>
        public readonly TItem Current => _current;

        /// <summary>推进至该单元格的下一个条目。</summary>
        /// <returns>存在下一条目返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
        /// <exception cref="InvalidOperationException">枚举期间网格被清空或插入新条目时抛出。</exception>
        public bool MoveNext()
        {
            if (_grid is null || _nextIndex < 0)
            {
                return false;
            }

            if (_grid._version != _expectedVersion)
            {
                throw new InvalidOperationException("BoundedSpatialGrid was modified during QueryCell enumeration.");
            }

            _current = _grid._items[_nextIndex];
            _nextIndex = _grid._next[_nextIndex];
            return true;
        }
    }
}
