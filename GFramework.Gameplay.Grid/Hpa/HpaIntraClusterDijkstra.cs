// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Grid.Hpa;

/// <summary>
///     复用扁平数组与代际时间戳的簇内四方向 Dijkstra 求解器，
///     既用于建图时计算入口间有向最短路，也用于查询时将起终点接入所属簇入口。
/// </summary>
/// <remarks>
///     实例非线程安全；建图器与每个查询工作区各持有一个独立实例，预热后稳态运行零托管堆分配。
/// </remarks>
internal sealed class HpaIntraClusterDijkstra
{
    private static readonly int[] NeighborDx = [1, -1, 0, 0];
    private static readonly int[] NeighborDy = [0, 0, 1, -1];

    private readonly int _maxClusterSize;
    private readonly int[] _dist;
    private readonly uint[] _seenGen;
    private readonly uint[] _closedGen;
    private ulong[] _heap;
    private int _heapCount;
    private uint _generation;

    /// <summary>
    ///     为给定最大簇边长分配可复用局部 Dijkstra 工作区。
    /// </summary>
    /// <param name="maxClusterSize">簇最大边长（至少为 1）。</param>
    public HpaIntraClusterDijkstra(int maxClusterSize)
    {
        _maxClusterSize = maxClusterSize;
        var capacity = checked(maxClusterSize * maxClusterSize);
        _dist = new int[capacity];
        _seenGen = new uint[capacity];
        _closedGen = new uint[capacity];
        _heap = new ulong[Math.Max(64, capacity)];
    }

    /// <summary>
    ///     获取最近一次运行所对应的代际戳，供 <see cref="TryGetDistance" /> 判定可达性。
    /// </summary>
    public uint CurrentGeneration => _generation;

    /// <summary>
    ///     在指定簇矩形内从源格执行正向 Dijkstra，计算从源格离开并进入各格的最小累积代价。
    /// </summary>
    /// <param name="costs">行优先网格代价数组。</param>
    /// <param name="gridWidth">整张网格宽度。</param>
    /// <param name="clusterRect">簇世界矩形。</param>
    /// <param name="sourceWorldX">源格世界横坐标（须位于 <paramref name="clusterRect" /> 内）。</param>
    /// <param name="sourceWorldY">源格世界纵坐标（须位于 <paramref name="clusterRect" /> 内）。</param>
    public void ComputeForward(
        byte[] costs,
        int gridWidth,
        GridRect clusterRect,
        int sourceWorldX,
        int sourceWorldY)
    {
        RunCore(costs, gridWidth, clusterRect, sourceWorldX, sourceWorldY, reverse: false);
    }

    /// <summary>
    ///     在指定簇矩形内从目标格执行反向 Dijkstra，计算从各格出发最终进入目标格的最小累积代价。
    /// </summary>
    /// <param name="costs">行优先网格代价数组。</param>
    /// <param name="gridWidth">整张网格宽度。</param>
    /// <param name="clusterRect">簇世界矩形。</param>
    /// <param name="goalWorldX">目标格世界横坐标（须位于 <paramref name="clusterRect" /> 内）。</param>
    /// <param name="goalWorldY">目标格世界纵坐标（须位于 <paramref name="clusterRect" /> 内）。</param>
    public void ComputeReverse(
        byte[] costs,
        int gridWidth,
        GridRect clusterRect,
        int goalWorldX,
        int goalWorldY)
    {
        RunCore(costs, gridWidth, clusterRect, goalWorldX, goalWorldY, reverse: true);
    }

    /// <summary>
    ///     尝试读取最近一次计算中某个簇内世界坐标的最短距离。
    /// </summary>
    /// <param name="clusterRect">最近一次计算使用的簇矩形。</param>
    /// <param name="worldX">目标世界横坐标。</param>
    /// <param name="worldY">目标世界纵坐标。</param>
    /// <param name="distance">成功时输出最短代价。</param>
    /// <returns>若该格可达则返回 <see langword="true" />。</returns>
    public bool TryGetDistance(GridRect clusterRect, int worldX, int worldY, out int distance)
    {
        var lx = worldX - clusterRect.X;
        var ly = worldY - clusterRect.Y;
        var idx = (ly * _maxClusterSize) + lx;
        if (_seenGen[idx] != _generation)
        {
            distance = 0;
            return false;
        }

        distance = _dist[idx];
        return true;
    }

    private void RunCore(
        byte[] costs,
        int gridWidth,
        GridRect clusterRect,
        int rootWorldX,
        int rootWorldY,
        bool reverse)
    {
        var gen = NextGeneration();
        _heapCount = 0;

        var originX = clusterRect.X;
        var originY = clusterRect.Y;
        var width = clusterRect.Width;
        var height = clusterRect.Height;
        var stride = _maxClusterSize;

        var rootLocalIdx = ((rootWorldY - originY) * stride) + (rootWorldX - originX);
        if (costs[(rootWorldY * gridWidth) + rootWorldX] == 0)
        {
            return;
        }

        _seenGen[rootLocalIdx] = gen;
        _dist[rootLocalIdx] = 0;
        HpaMinHeap.Push(ref _heap, ref _heapCount, 0, rootLocalIdx);

        while (_heapCount > 0)
        {
            var current = HpaMinHeap.Pop(_heap, ref _heapCount);
            if (_closedGen[current] == gen)
            {
                continue;
            }

            _closedGen[current] = gen;
            ExpandNeighbors(costs, gridWidth, originX, originY, width, height, current, reverse, gen);
        }
    }

    private void ExpandNeighbors(
        byte[] costs,
        int gridWidth,
        int originX,
        int originY,
        int width,
        int height,
        int current,
        bool reverse,
        uint gen)
    {
        var stride = _maxClusterSize;
        var currentDist = _dist[current];
        var lx = current % stride;
        var ly = current / stride;
        var currentCost = reverse ? costs[((originY + ly) * gridWidth) + originX + lx] : 0;

        for (var dir = 0; dir < 4; dir++)
        {
            var nlx = lx + NeighborDx[dir];
            var nly = ly + NeighborDy[dir];
            if ((uint)nlx >= (uint)width || (uint)nly >= (uint)height)
            {
                continue;
            }

            var nLocalIdx = (nly * stride) + nlx;
            if (_closedGen[nLocalIdx] == gen)
            {
                continue;
            }

            var nCost = costs[((originY + nly) * gridWidth) + originX + nlx];
            if (nCost == 0)
            {
                continue;
            }

            // 正向步进支付目标格进入代价；反向松弛 (neighbor -> current) 支付 current 格进入代价。
            var candidate = currentDist + (reverse ? currentCost : nCost);
            if (_seenGen[nLocalIdx] == gen && candidate >= _dist[nLocalIdx])
            {
                continue;
            }

            _seenGen[nLocalIdx] = gen;
            _dist[nLocalIdx] = candidate;
            HpaMinHeap.Push(ref _heap, ref _heapCount, candidate, nLocalIdx);
        }
    }

    private uint NextGeneration()
    {
        var next = unchecked(_generation + 1);
        if (next == 0)
        {
            Array.Clear(_seenGen);
            Array.Clear(_closedGen);
            next = 1;
        }

        _generation = next;
        return next;
    }
}
