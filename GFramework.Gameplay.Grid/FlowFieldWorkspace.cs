// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     可复用的正交网格流场工作区：支持多源 BFS 与带权 Dial 积分距离场计算、活动矩形裁剪、
///     双线性平滑方向采样、可选向量场烘焙缓存，以及障碍物移除后对开放区域的增量距离传播
///     （<see cref="OpenRegion" /> / <see cref="OpenRegions" />），避免每次寻路重复分配数组。
/// </summary>
/// <remarks>
///     本类型不是线程安全的；并发场景下请为每个线程或工作单元分配独立实例。
/// </remarks>
public sealed class FlowFieldWorkspace
{
    /// <summary>表示不可达单元格的哨兵距离值。</summary>
    public const int UnreachableDistance = int.MaxValue;

    /// <summary>Dial 环形桶支持的最大单步代价上限。</summary>
    private const int MaxSupportedStepCost = 1_048_576;

    private static readonly int[] NeighborDx = [1, -1, 0, 0];
    private static readonly int[] NeighborDy = [0, 0, 1, -1];

    private readonly int[] _distances;
    private readonly int[] _queue;
    private readonly ulong[] _seedBuffer;
    private readonly uint[] _seedVisited;
    private int _queueHead;
    private int _queueTail;
    private uint _seedGeneration;

    private int[]? _dialBucketHeads;
    private int[]? _dialCellBucket;
    private int[]? _dialNext;
    private int[]? _dialPrev;
    private int[]? _cellEntryCosts;
    private bool _isWeightedField;

    private float[]? _bakedDirX;
    private float[]? _bakedDirY;
    private bool _hasBakedDirections;

    /// <summary>
    ///     为给定尺寸的二维网格分配流场工作区。
    /// </summary>
    /// <param name="width">网格宽度（至少为 1）。</param>
    /// <param name="height">网格高度（至少为 1）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width" /> 或 <paramref name="height" /> 小于 1 时抛出。</exception>
    public FlowFieldWorkspace(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);

        Width = width;
        Height = height;
        var total = checked(width * height);
        _distances = new int[total];
        _queue = new int[total];
        _seedBuffer = new ulong[total];
        _seedVisited = new uint[total];
        Array.Fill(_distances, UnreachableDistance);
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

    /// <summary>获取当前是否持有与距离场同步的烘焙方向向量场。</summary>
    public bool HasBakedDirections => _hasBakedDirections;

    /// <summary>获取指定单元格到最近目标源的距离；越界或不可达返回 <see cref="UnreachableDistance" />。</summary>
    /// <param name="x">横坐标。</param>
    /// <param name="y">纵坐标。</param>
    /// <returns>距离值或 <see cref="UnreachableDistance" />。</returns>
    public int GetDistance(int x, int y)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
        {
            return UnreachableDistance;
        }

        return _distances[(y * Width) + x];
    }

    /// <summary>获取指定单元格到最近目标源的距离。</summary>
    /// <param name="point">单元格坐标。</param>
    /// <returns>距离值或 <see cref="UnreachableDistance" />。</returns>
    public int GetDistance(GridPoint point) => GetDistance(point.X, point.Y);

    /// <summary>
    ///     从一组目标源单元格全量重算多源正交 BFS 距离场。
    /// </summary>
    /// <param name="goals">目标源单元格列表（距离为 0）。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的谓词。</param>
    public void Compute(ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable)
    {
        Compute(goals, isPassable, new GridRect(0, 0, Width, Height));
    }

    /// <summary>
    ///     在指定活动矩形边界内重算多源正交 BFS 距离场；边界外的单元格保持 <see cref="UnreachableDistance" />。
    /// </summary>
    /// <param name="goals">目标源单元格列表（距离为 0）。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的谓词。</param>
    /// <param name="activeBounds">允许传播的活动矩形范围，将与网格边界求交。</param>
    public void Compute(ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable, GridRect activeBounds)
    {
        ArgumentNullException.ThrowIfNull(isPassable);

        Array.Fill(_distances, UnreachableDistance);
        InvalidateBakedDirections();
        _isWeightedField = false;
        _queueHead = 0;
        _queueTail = 0;

        var clipped = activeBounds.Intersect(new GridRect(0, 0, Width, Height));
        if (clipped.IsEmpty)
        {
            return;
        }

        for (var i = 0; i < goals.Length; i++)
        {
            TryEnqueueGoal(goals[i], clipped, isPassable);
        }

        RunPropagation(isPassable, clipped);
    }

    /// <summary>
    ///     从目标源枚举全量重算多源正交 BFS 距离场。
    /// </summary>
    /// <param name="goals">目标源单元格序列。</param>
    /// <param name="isPassable">判定单元格是否可通行的谓词。</param>
    public void Compute(IEnumerable<GridPoint> goals, Func<int, int, bool> isPassable)
    {
        ArgumentNullException.ThrowIfNull(goals);
        ArgumentNullException.ThrowIfNull(isPassable);

        Array.Fill(_distances, UnreachableDistance);
        InvalidateBakedDirections();
        _isWeightedField = false;
        _queueHead = 0;
        _queueTail = 0;

        var fullBounds = new GridRect(0, 0, Width, Height);
        foreach (var goal in goals)
        {
            TryEnqueueGoal(goal, fullBounds, isPassable);
        }

        RunPropagation(isPassable, fullBounds);
    }

    /// <summary>
    ///     使用 Dial 环形桶算法计算带正整数步进代价的多源正交最小剩余代价距离场（向目标反向传播）。
    ///     对于非目标格 <c>u</c>，经过邻居 <c>v</c> 朝目标移动需支付目标邻格的进入代价 <c>getStepCost(v)</c>，
    ///     因此目标格距离恒为 <c>0</c>，且 <see cref="GetDistance(int, int)" /> 返回从该格抵达最近目标的最小剩余代价。
    ///     预热后稳态调用（配合非捕获委托）不产生托管堆分配。
    /// </summary>
    /// <param name="goals">目标源单元格列表（距离为 0）。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的谓词。</param>
    /// <param name="getStepCost">返回进入单元格 <c>(x, y)</c> 所需整数代价的回调，返回值必须位于 <c>[1, maxStepCost]</c>。</param>
    /// <param name="maxStepCost">允许的最大单步代价（位于 <c>[1, 1048576]</c>，默认 31）。</param>
    /// <param name="activeBounds">可选活动矩形边界；未指定时覆盖整张网格。</param>
    /// <exception cref="ArgumentNullException"><paramref name="isPassable" /> 或 <paramref name="getStepCost" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="maxStepCost" /> 非法，或 <paramref name="getStepCost" /> 返回值超出 <c>[1, maxStepCost]</c> 时抛出。
    /// </exception>
    public void ComputeWeighted(
        ReadOnlySpan<GridPoint> goals,
        Func<int, int, bool> isPassable,
        Func<int, int, int> getStepCost,
        int maxStepCost = 31,
        GridRect? activeBounds = null)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        ArgumentNullException.ThrowIfNull(getStepCost);
        if (maxStepCost < 1 || maxStepCost > MaxSupportedStepCost)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxStepCost),
                maxStepCost,
                $"maxStepCost must be between 1 and {MaxSupportedStepCost}.");
        }

        Array.Fill(_distances, UnreachableDistance);
        InvalidateBakedDirections();
        _isWeightedField = true;

        var fullBounds = new GridRect(0, 0, Width, Height);
        var clipped = activeBounds.HasValue ? activeBounds.Value.Intersect(fullBounds) : fullBounds;
        if (clipped.IsEmpty)
        {
            return;
        }

        var bucketCount = maxStepCost + 1;
        EnsureDialBuffers(bucketCount);

        var queuedCount = 0;
        for (var i = 0; i < goals.Length; i++)
        {
            var goal = goals[i];
            if (!clipped.Contains(goal.X, goal.Y) || !isPassable(goal.X, goal.Y))
            {
                continue;
            }

            var index = (goal.Y * Width) + goal.X;
            if (_distances[index] == 0)
            {
                continue;
            }

            _distances[index] = 0;
            DialPush(index, 0, bucketCount);
            queuedCount++;
        }

        RunDialPropagation(clipped, isPassable, getStepCost, maxStepCost, bucketCount, queuedCount);
    }

    /// <summary>
    ///     当某个矩形区域内的障碍被移除、通行性单调放宽时，从该区域外围已有可达边界向内增量松弛距离场，
    ///     无需全图重算。仅适用于通过 <see cref="Compute(ReadOnlySpan{GridPoint}, Func{int, int, bool})" />
    ///     或 <see cref="Compute(IEnumerable{GridPoint}, Func{int, int, bool})" /> 生成的无权全网格距离场。
    ///     预热后稳态调用（配合非捕获委托）不产生托管堆分配。
    /// </summary>
    /// <param name="openedRegion">新开放的矩形区域。</param>
    /// <param name="isPassable">最新的通行性谓词。</param>
    /// <returns>本次增量传播中被改善距离的单元格数量。</returns>
    public int OpenRegion(GridRect openedRegion, Func<int, int, bool> isPassable)
    {
        return OpenRegions(MemoryMarshal.CreateReadOnlySpan(ref openedRegion, 1), isPassable);
    }

    /// <summary>
    ///     批量处理多个新开放的矩形区域，通过代际去重合并重叠边界种子后一次性执行增量松弛。
    ///     仅适用于无权全网格距离场。预热后稳态调用（配合非捕获委托）不产生托管堆分配。
    /// </summary>
    /// <param name="openedRegions">新开放的矩形区域列表。</param>
    /// <param name="isPassable">最新的通行性谓词。</param>
    /// <returns>本次增量传播中被改善距离的单元格数量。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="isPassable" /> 为空时抛出。</exception>
    public int OpenRegions(ReadOnlySpan<GridRect> openedRegions, Func<int, int, bool> isPassable)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        if (openedRegions.IsEmpty)
        {
            return 0;
        }

        var gen = NextSeedGeneration();
        var fullBounds = new GridRect(0, 0, Width, Height);
        var seedCount = 0;

        // 收集所有开放区域及其外扩一格边界内已可达的种子格，借助代际数组在 O(1) 内对重叠边界去重。
        for (var i = 0; i < openedRegions.Length; i++)
        {
            var clipped = openedRegions[i].Intersect(fullBounds);
            if (clipped.IsEmpty)
            {
                continue;
            }

            var border = clipped.Inflate(1).Intersect(fullBounds);
            seedCount = CollectRegionSeeds(border, gen, seedCount);
        }

        if (seedCount == 0)
        {
            return 0;
        }

        // 将 (dist, index) 打包为无符号 64 位整数排序，避免分配临时列表或比较器委托。
        Array.Sort(_seedBuffer, 0, seedCount);
        _queueHead = 0;
        _queueTail = seedCount;
        for (var i = 0; i < seedCount; i++)
        {
            _queue[i] = (int)(_seedBuffer[i] & 0xFFFFFFFFUL);
        }

        return RunRelaxation(isPassable, gen);
    }

    /// <summary>
    ///     为整张网格预计算并缓存离散单位方向向量，供后续 O(1) 查表访问。
    ///     向量缓存会在下次距离场重算或发生有效增量更新时自动失效。
    /// </summary>
    public void BakeDirections()
    {
        var total = _distances.Length;
        _bakedDirX ??= new float[total];
        _bakedDirY ??= new float[total];

        // 必须先标记为未烘焙，确保计算过程中始终读取最新距离场而非旧缓存。
        _hasBakedDirections = false;
        for (var y = 0; y < Height; y++)
        {
            var rowOffset = y * Width;
            for (var x = 0; x < Width; x++)
            {
                var (dx, dy) = ComputeCellDirection(x, y);
                var idx = rowOffset + x;
                _bakedDirX[idx] = dx;
                _bakedDirY[idx] = dy;
            }
        }

        _hasBakedDirections = true;
    }

    /// <summary>
    ///     尝试读取指定单元格的已烘焙离散方向向量。
    /// </summary>
    /// <param name="x">横坐标。</param>
    /// <param name="y">纵坐标。</param>
    /// <param name="dirX">输出的归一化横向分量；不可用时为 <c>0</c>。</param>
    /// <param name="dirY">输出的归一化纵向分量；不可用时为 <c>0</c>。</param>
    /// <returns>若存在有效缓存且坐标在网格范围内则返回 <see langword="true" />。</returns>
    public bool TryGetBakedDirection(int x, int y, out float dirX, out float dirY)
    {
        if (!_hasBakedDirections || (uint)x >= (uint)Width || (uint)y >= (uint)Height)
        {
            dirX = 0f;
            dirY = 0f;
            return false;
        }

        var idx = (y * Width) + x;
        dirX = _bakedDirX![idx];
        dirY = _bakedDirY![idx];
        return true;
    }

    /// <summary>
    ///     获取指定单元格指向最低距离邻居的离散单位方向向量；若不可达或已处于目标格返回 <c>(0, 0)</c>。
    ///     当存在有效烘焙缓存时直接查表返回。
    /// </summary>
    /// <param name="x">横坐标。</param>
    /// <param name="y">纵坐标。</param>
    /// <returns>归一化方向分量 <c>(DirX, DirY)</c>。</returns>
    public (float DirX, float DirY) GetCellDirection(int x, int y)
    {
        if (TryGetBakedDirection(x, y, out var bakedX, out var bakedY))
        {
            return (bakedX, bakedY);
        }

        return ComputeCellDirection(x, y);
    }

    /// <summary>
    ///     在连续网格坐标处通过四邻格双线性插值采样平滑单位流向向量，消除生硬的 90° 拐角折线。
    /// </summary>
    /// <param name="gridX">连续横坐标（单元格中心位于 <c>x + 0.5</c>）。</param>
    /// <param name="gridY">连续纵坐标（单元格中心位于 <c>y + 0.5</c>）。</param>
    /// <returns>归一化后的平滑流向 <c>(DirX, DirY)</c>；无有效流向时返回 <c>(0, 0)</c>。</returns>
    public (float DirX, float DirY) SampleSmoothDirection(float gridX, float gridY)
    {
        var shiftedX = gridX - 0.5f;
        var shiftedY = gridY - 0.5f;
        var x0 = (int)MathF.Floor(shiftedX);
        var y0 = (int)MathF.Floor(shiftedY);
        var tx = Math.Clamp(shiftedX - x0, 0f, 1f);
        var ty = Math.Clamp(shiftedY - y0, 0f, 1f);

        var (d00x, d00y) = GetCellDirection(x0, y0);
        var (d10x, d10y) = GetCellDirection(x0 + 1, y0);
        var (d01x, d01y) = GetCellDirection(x0, y0 + 1);
        var (d11x, d11y) = GetCellDirection(x0 + 1, y0 + 1);

        var w00 = (1f - tx) * (1f - ty);
        var w10 = tx * (1f - ty);
        var w01 = (1f - tx) * ty;
        var w11 = tx * ty;

        var rx = (d00x * w00) + (d10x * w10) + (d01x * w01) + (d11x * w11);
        var ry = (d00y * w00) + (d10y * w10) + (d01y * w01) + (d11y * w11);
        var lenSq = (rx * rx) + (ry * ry);
        if (lenSq <= 1e-6f)
        {
            return GetCellDirection((int)MathF.Floor(gridX), (int)MathF.Floor(gridY));
        }

        var invLen = 1f / MathF.Sqrt(lenSq);
        return (rx * invLen, ry * invLen);
    }

    private (float DirX, float DirY) ComputeCellDirection(int x, int y)
    {
        var current = GetDistance(x, y);
        if (current is 0 or UnreachableDistance)
        {
            return (0f, 0f);
        }

        if (_isWeightedField)
        {
            return ComputeWeightedCellDirection(x, y);
        }

        var bestDist = current;
        var bestDx = 0;
        var bestDy = 0;
        for (var dir = 0; dir < 4; dir++)
        {
            var nx = x + NeighborDx[dir];
            var ny = y + NeighborDy[dir];
            var nd = GetDistance(nx, ny);
            if (nd < bestDist)
            {
                bestDist = nd;
                bestDx = NeighborDx[dir];
                bestDy = NeighborDy[dir];
            }
        }

        return (bestDx, bestDy);
    }

    private (float DirX, float DirY) ComputeWeightedCellDirection(int x, int y)
    {
        // 加权场中从当前格迈向邻格需支付邻格进入代价，因此比较 entryCost(n) + distance(n)。
        var bestCost = long.MaxValue;
        var bestDx = 0;
        var bestDy = 0;
        for (var dir = 0; dir < 4; dir++)
        {
            var nx = x + NeighborDx[dir];
            var ny = y + NeighborDy[dir];
            if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height)
            {
                continue;
            }

            var nIdx = (ny * Width) + nx;
            var nd = _distances[nIdx];
            if (nd == UnreachableDistance)
            {
                continue;
            }

            var totalCost = (long)_cellEntryCosts![nIdx] + nd;
            if (totalCost < bestCost)
            {
                bestCost = totalCost;
                bestDx = NeighborDx[dir];
                bestDy = NeighborDy[dir];
            }
        }

        return (bestDx, bestDy);
    }

    private void InvalidateBakedDirections()
    {
        _hasBakedDirections = false;
    }

    private void TryEnqueueGoal(GridPoint goal, GridRect bounds, Func<int, int, bool> isPassable)
    {
        if (!bounds.Contains(goal.X, goal.Y) || !isPassable(goal.X, goal.Y))
        {
            return;
        }

        var index = (goal.Y * Width) + goal.X;
        if (_distances[index] == 0)
        {
            return;
        }

        _distances[index] = 0;
        _queue[_queueTail++] = index;
    }

    private void RunPropagation(Func<int, int, bool> isPassable, GridRect bounds)
    {
        var minX = bounds.X;
        var minY = bounds.Y;
        var boundsWidth = (uint)bounds.Width;
        var boundsHeight = (uint)bounds.Height;

        while (_queueHead < _queueTail)
        {
            var index = _queue[_queueHead++];
            var x = index % Width;
            var y = index / Width;
            var nextDist = _distances[index] + 1;

            for (var dir = 0; dir < 4; dir++)
            {
                var nx = x + NeighborDx[dir];
                var ny = y + NeighborDy[dir];
                if ((uint)(nx - minX) >= boundsWidth || (uint)(ny - minY) >= boundsHeight)
                {
                    continue;
                }

                var nIdx = (ny * Width) + nx;
                if (_distances[nIdx] != UnreachableDistance || !isPassable(nx, ny))
                {
                    continue;
                }

                _distances[nIdx] = nextDist;
                _queue[_queueTail++] = nIdx;
            }
        }
    }

    private uint NextSeedGeneration()
    {
        var next = unchecked(_seedGeneration + 1);
        if (next == 0)
        {
            Array.Clear(_seedVisited);
            next = 1;
        }

        _seedGeneration = next;
        return next;
    }

    private int CollectRegionSeeds(GridRect border, uint gen, int seedCount)
    {
        for (var y = border.Y; y < border.Bottom; y++)
        {
            var rowOffset = y * Width;
            for (var x = border.X; x < border.Right; x++)
            {
                var idx = rowOffset + x;
                var dist = _distances[idx];
                if (dist == UnreachableDistance || _seedVisited[idx] == gen)
                {
                    continue;
                }

                _seedVisited[idx] = gen;
                _seedBuffer[seedCount++] = ((ulong)(uint)dist << 32) | (uint)idx;
            }
        }

        return seedCount;
    }

    private int RunRelaxation(Func<int, int, bool> isPassable, uint inQueueGen)
    {
        var updated = 0;
        var capacity = _queue.Length;
        var count = _queueTail - _queueHead;
        var head = _queueHead;
        var tail = _queueTail % capacity;

        while (count > 0)
        {
            var index = _queue[head];
            head = (head + 1) % capacity;
            count--;
            // 出队即清除标记，确保该单元后续被更短路径改善时能够重新入队。
            _seedVisited[index] = 0;

            var x = index % Width;
            var y = index / Width;
            var nextDist = _distances[index] + 1;

            for (var dir = 0; dir < 4; dir++)
            {
                var nx = x + NeighborDx[dir];
                var ny = y + NeighborDy[dir];
                if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height)
                {
                    continue;
                }

                var nIdx = (ny * Width) + nx;
                if (_distances[nIdx] <= nextDist || !isPassable(nx, ny))
                {
                    continue;
                }

                if (updated == 0)
                {
                    // 在首次改写距离前即失效方向缓存，避免后续回调抛异常时残留过期方向。
                    InvalidateBakedDirections();
                }

                _distances[nIdx] = nextDist;
                updated++;
                if (_seedVisited[nIdx] != inQueueGen)
                {
                    _seedVisited[nIdx] = inQueueGen;
                    _queue[tail] = nIdx;
                    tail = (tail + 1) % capacity;
                    count++;
                }
            }
        }

        return updated;
    }

    private void EnsureDialBuffers(int bucketCount)
    {
        var total = _distances.Length;
        if (_dialBucketHeads is null || _dialBucketHeads.Length < bucketCount)
        {
            _dialBucketHeads = new int[bucketCount];
        }

        _dialNext ??= new int[total];
        _dialPrev ??= new int[total];
        _dialCellBucket ??= new int[total];
        _cellEntryCosts ??= new int[total];

        // 每次计算前重置桶头与单元所属桶，保证用户回调抛异常后也不会残留脏链表状态。
        Array.Fill(_dialBucketHeads, -1, 0, bucketCount);
        Array.Fill(_dialCellBucket, -1);
    }

    private void RunDialPropagation(
        GridRect bounds,
        Func<int, int, bool> isPassable,
        Func<int, int, int> getStepCost,
        int maxStepCost,
        int bucketCount,
        int queuedCount)
    {
        var cursor = 0;

        while (queuedCount > 0)
        {
            while (_dialBucketHeads![cursor] == -1)
            {
                cursor++;
                if (cursor == bucketCount)
                {
                    cursor = 0;
                }
            }

            var index = DialPop(cursor);
            queuedCount--;
            var x = index % Width;
            var y = index / Width;
            // 从目标反向松弛 edge (neighbor -> current)，需支付被松弛邻格即将进入的 current 格代价。
            var entryCost = getStepCost(x, y);
            if (entryCost < 1 || entryCost > maxStepCost)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(getStepCost),
                    entryCost,
                    $"Step cost must be between 1 and {maxStepCost.ToString(System.Globalization.CultureInfo.InvariantCulture)}.");
            }

            _cellEntryCosts![index] = entryCost;
            // 先用 long 累加，避免边界格的候选距离在没有任何可改善邻格时误触 Int32 溢出。
            var nextDist = (long)_distances[index] + entryCost;
            queuedCount = RelaxDialNeighbors(x, y, nextDist, bounds, isPassable, bucketCount, queuedCount);
        }
    }

    private int RelaxDialNeighbors(
        int x,
        int y,
        long nextDist,
        GridRect bounds,
        Func<int, int, bool> isPassable,
        int bucketCount,
        int queuedCount)
    {
        var minX = bounds.X;
        var minY = bounds.Y;
        var boundsWidth = (uint)bounds.Width;
        var boundsHeight = (uint)bounds.Height;

        for (var dir = 0; dir < 4; dir++)
        {
            var nx = x + NeighborDx[dir];
            var ny = y + NeighborDy[dir];
            if ((uint)(nx - minX) >= boundsWidth || (uint)(ny - minY) >= boundsHeight)
            {
                continue;
            }

            var nIdx = (ny * Width) + nx;
            if (nextDist >= _distances[nIdx] || !isPassable(nx, ny))
            {
                continue;
            }

            if (_dialCellBucket![nIdx] != -1)
            {
                DialRemove(nIdx);
                queuedCount--;
            }

            // _distances[nIdx] <= UnreachableDistance == int.MaxValue，因此此处 nextDist 严格落在 [0, int.MaxValue)。
            var distInt = (int)nextDist;
            _distances[nIdx] = distInt;
            DialPush(nIdx, distInt, bucketCount);
            queuedCount++;
        }

        return queuedCount;
    }

    private void DialPush(int cell, int distance, int bucketCount)
    {
        var bucket = distance % bucketCount;
        var head = _dialBucketHeads![bucket];
        _dialPrev![cell] = -1;
        _dialNext![cell] = head;
        if (head != -1)
        {
            _dialPrev[head] = cell;
        }

        _dialBucketHeads[bucket] = cell;
        _dialCellBucket![cell] = bucket;
    }

    private void DialRemove(int cell)
    {
        var bucket = _dialCellBucket![cell];
        var prev = _dialPrev![cell];
        var next = _dialNext![cell];
        if (prev != -1)
        {
            _dialNext[prev] = next;
        }
        else
        {
            _dialBucketHeads![bucket] = next;
        }

        if (next != -1)
        {
            _dialPrev[next] = prev;
        }

        _dialCellBucket[cell] = -1;
    }

    private int DialPop(int bucket)
    {
        var cell = _dialBucketHeads![bucket];
        var next = _dialNext![cell];
        _dialBucketHeads[bucket] = next;
        if (next != -1)
        {
            _dialPrev![next] = -1;
        }

        _dialCellBucket![cell] = -1;
        return cell;
    }
}
