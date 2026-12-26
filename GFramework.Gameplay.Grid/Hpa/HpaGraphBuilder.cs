// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Grid.Hpa;

/// <summary>
///     维护分层寻路网格的实时步进代价、脏簇状态与增量边界缓存，
///     负责执行全量构建与仅限脏簇的局部增量重建并输出不可变 <see cref="HpaAbstractGraph" /> 快照。
/// </summary>
/// <remarks>
///     本类型仅由 <see cref="HierarchicalGridPathfinder" /> 的写侧持有，非线程安全；
///     每次构建产出的 <see cref="HpaAbstractGraph" /> 为不可变快照，可被多个查询线程无锁并发读取。
/// </remarks>
internal sealed class HpaGraphBuilder
{
    private readonly int _width;
    private readonly int _height;
    private readonly int _clusterSize;
    private readonly int _maxEntranceWidth;
    private readonly int _clusterCols;
    private readonly int _clusterRows;
    private readonly int _clusterCount;
    private readonly byte[] _costs;
    private readonly bool[] _dirtyCluster;
    private readonly bool[] _needsRebuild;
    private readonly List<HpaPortalPair>[] _verticalBorders;
    private readonly List<HpaPortalPair>[] _horizontalBorders;
    private readonly List<HpaPortalPair> _borderScratch = new(8);
    private readonly HpaClusterCache[] _clusters;
    private readonly HpaIntraClusterDijkstra _dijkstra;
    private int _dirtyClusterCount;
    private long _version;

    /// <summary>
    ///     构造分层图增量构建器，并将所有单元格初始化为可通行代价 <c>1</c>。
    /// </summary>
    /// <param name="width">网格宽度。</param>
    /// <param name="height">网格高度。</param>
    /// <param name="clusterSize">簇边长。</param>
    /// <param name="maxEntranceWidth">连续共享边开口切分的最大宽度。</param>
    public HpaGraphBuilder(int width, int height, int clusterSize, int maxEntranceWidth)
    {
        _width = width;
        _height = height;
        _clusterSize = clusterSize;
        _maxEntranceWidth = maxEntranceWidth;
        _clusterCols = (width + clusterSize - 1) / clusterSize;
        _clusterRows = (height + clusterSize - 1) / clusterSize;
        _clusterCount = checked(_clusterCols * _clusterRows);

        _costs = new byte[checked(width * height)];
        Array.Fill(_costs, (byte)1);

        _dirtyCluster = new bool[_clusterCount];
        Array.Fill(_dirtyCluster, value: true);
        _dirtyClusterCount = _clusterCount;
        _needsRebuild = new bool[_clusterCount];

        var verticalCount = Math.Max(0, (_clusterCols - 1) * _clusterRows);
        _verticalBorders = CreateBorderLists(verticalCount);

        var horizontalCount = Math.Max(0, _clusterCols * (_clusterRows - 1));
        _horizontalBorders = CreateBorderLists(horizontalCount);

        _clusters = new HpaClusterCache[_clusterCount];
        for (var i = 0; i < _clusterCount; i++)
        {
            _clusters[i] = new HpaClusterCache();
        }

        _dijkstra = new HpaIntraClusterDijkstra(clusterSize);
    }

    /// <summary>获取横向簇数量。</summary>
    public int ClusterColumns => _clusterCols;

    /// <summary>获取纵向簇数量。</summary>
    public int ClusterRows => _clusterRows;

    /// <summary>获取当前待重建的脏簇数量。</summary>
    public int DirtyClusterCount => _dirtyClusterCount;

    /// <summary>获取指定坐标的实时步进代价。</summary>
    /// <param name="x">已校验横坐标。</param>
    /// <param name="y">已校验纵坐标。</param>
    /// <returns>步进代价字节值（0 表示阻挡）。</returns>
    public byte GetCellCost(int x, int y) => _costs[(y * _width) + x];

    /// <summary>
    ///     更新指定坐标的步进代价；若值发生变化则标记所属簇，位于簇边界时同步标记对应相邻簇。
    /// </summary>
    /// <param name="x">已校验横坐标。</param>
    /// <param name="y">已校验纵坐标。</param>
    /// <param name="cost">新步进代价（0 表示阻挡）。</param>
    public void SetCellCost(int x, int y, byte cost)
    {
        var idx = (y * _width) + x;
        if (_costs[idx] == cost)
        {
            return;
        }

        _costs[idx] = cost;
        MarkCellDirty(x, y);
    }

    /// <summary>
    ///     从外部只读字节跨度整体覆盖代价数据，并将所有簇标记为脏。
    /// </summary>
    /// <param name="costs">长度严格等于 <c>width * height</c> 的代价数组。</param>
    public void LoadCosts(ReadOnlySpan<byte> costs)
    {
        costs.CopyTo(_costs);
        MarkAllDirty();
    }

    /// <summary>
    ///     通过可通行与代价回调整体填充网格代价数据，并将所有簇标记为脏。
    /// </summary>
    /// <param name="isPassable">判定单元格是否可通行的回调。</param>
    /// <param name="getCost">可选代价回调（仅在可通行格上调用；返回值 0 会被视为阻挡）。</param>
    public void LoadPassability(Func<int, int, bool> isPassable, Func<int, int, byte>? getCost)
    {
        // 在首次写入前先全量标脏，确保回调中途抛异常时不会出现已改代价但脏计数仍为 0 的不一致状态。
        MarkAllDirty();

        for (var y = 0; y < _height; y++)
        {
            var rowOffset = y * _width;
            for (var x = 0; x < _width; x++)
            {
                _costs[rowOffset + x] = isPassable(x, y)
                    ? (getCost is null ? (byte)1 : getCost(x, y))
                    : (byte)0;
            }
        }
    }

    /// <summary>
    ///     全量重建所有簇边界入口与簇内有向最短边，返回新版本的不可变抽象图快照。
    /// </summary>
    /// <returns>新的抽象图快照。</returns>
    public HpaAbstractGraph BuildAll()
    {
        MarkAllDirty();
        ClearBorderCaches();
        return RebuildMarkedClusters(out _);
    }

    /// <summary>
    ///     仅针对脏簇及其关联共享边执行增量入口重提取与簇内 Dijkstra 重算。
    ///     若当前无任何脏簇，则返回 <see langword="null" /> 且 <paramref name="rebuiltClusters" /> 为 0。
    /// </summary>
    /// <param name="rebuiltClusters">实际重算簇内最短边的簇数量。</param>
    /// <returns>新发布的不可变快照；无脏簇时返回 <see langword="null" />。</returns>
    public HpaAbstractGraph? RebuildDirty(out int rebuiltClusters)
    {
        if (_dirtyClusterCount == 0)
        {
            rebuiltClusters = 0;
            return null;
        }

        return RebuildMarkedClusters(out rebuiltClusters);
    }

    private HpaAbstractGraph RebuildMarkedClusters(out int rebuiltClusters)
    {
        Array.Copy(_dirtyCluster, _needsRebuild, _clusterCount);

        RefreshDirtyBorders();

        rebuiltClusters = 0;
        for (var clusterIndex = 0; clusterIndex < _clusterCount; clusterIndex++)
        {
            if (!_needsRebuild[clusterIndex])
            {
                continue;
            }

            RebuildCluster(clusterIndex);
            rebuiltClusters++;
        }

        Array.Clear(_dirtyCluster);
        _dirtyClusterCount = 0;
        Array.Clear(_needsRebuild);

        _version++;
        return PackSnapshot(_version);
    }

    private void RefreshDirtyBorders()
    {
        RefreshDirtyVerticalBorders();
        RefreshDirtyHorizontalBorders();
    }

    private void RefreshDirtyVerticalBorders()
    {
        for (var cy = 0; cy < _clusterRows; cy++)
        {
            for (var cx = 0; cx < _clusterCols - 1; cx++)
            {
                var left = (cy * _clusterCols) + cx;
                var right = left + 1;
                if (!_dirtyCluster[left] && !_dirtyCluster[right])
                {
                    continue;
                }

                var borderIdx = (cy * (_clusterCols - 1)) + cx;
                var changed = HpaBorderPortalExtractor.ExtractVerticalBorder(
                    _costs,
                    _width,
                    _height,
                    _clusterSize,
                    _maxEntranceWidth,
                    cx,
                    cy,
                    _verticalBorders[borderIdx],
                    _borderScratch);

                if (changed)
                {
                    _needsRebuild[left] = true;
                    _needsRebuild[right] = true;
                }
            }
        }
    }

    private void RefreshDirtyHorizontalBorders()
    {
        for (var cy = 0; cy < _clusterRows - 1; cy++)
        {
            for (var cx = 0; cx < _clusterCols; cx++)
            {
                var top = (cy * _clusterCols) + cx;
                var bottom = top + _clusterCols;
                if (!_dirtyCluster[top] && !_dirtyCluster[bottom])
                {
                    continue;
                }

                var borderIdx = (cy * _clusterCols) + cx;
                var changed = HpaBorderPortalExtractor.ExtractHorizontalBorder(
                    _costs,
                    _width,
                    _clusterSize,
                    _maxEntranceWidth,
                    cx,
                    cy,
                    _horizontalBorders[borderIdx],
                    _borderScratch);

                if (changed)
                {
                    _needsRebuild[top] = true;
                    _needsRebuild[bottom] = true;
                }
            }
        }
    }

    private void RebuildCluster(int clusterIndex)
    {
        var cache = _clusters[clusterIndex];
        cache.Clear();

        CollectClusterNodes(clusterIndex, cache);
        ComputeIntraClusterEdges(clusterIndex, cache);
    }

    private void CollectClusterNodes(int clusterIndex, HpaClusterCache cache)
    {
        var cx = clusterIndex % _clusterCols;
        var cy = clusterIndex / _clusterCols;

        // 固定顺序收集四侧边界入口，并按单元坐标去重（处理簇角格同时充当相邻两侧入口的情形）。
        if (cx > 0)
        {
            var west = _verticalBorders[(cy * (_clusterCols - 1)) + (cx - 1)];
            for (var i = 0; i < west.Count; i++)
            {
                cache.AddNode(west[i].XB, west[i].YB, _width);
            }
        }

        if (cx + 1 < _clusterCols)
        {
            var east = _verticalBorders[(cy * (_clusterCols - 1)) + cx];
            for (var i = 0; i < east.Count; i++)
            {
                cache.AddNode(east[i].XA, east[i].YA, _width);
            }
        }

        if (cy > 0)
        {
            var north = _horizontalBorders[((cy - 1) * _clusterCols) + cx];
            for (var i = 0; i < north.Count; i++)
            {
                cache.AddNode(north[i].XB, north[i].YB, _width);
            }
        }

        if (cy + 1 < _clusterRows)
        {
            var south = _horizontalBorders[(cy * _clusterCols) + cx];
            for (var i = 0; i < south.Count; i++)
            {
                cache.AddNode(south[i].XA, south[i].YA, _width);
            }
        }
    }

    private void ComputeIntraClusterEdges(int clusterIndex, HpaClusterCache cache)
    {
        var rect = GetClusterRect(clusterIndex);
        var nodeCount = cache.Nodes.Count;
        for (var from = 0; from < nodeCount; from++)
        {
            var src = cache.Nodes[from];
            _dijkstra.ComputeForward(_costs, _width, rect, src.X, src.Y);

            for (var to = 0; to < nodeCount; to++)
            {
                if (from == to)
                {
                    continue;
                }

                var dst = cache.Nodes[to];
                if (_dijkstra.TryGetDistance(rect, dst.X, dst.Y, out var dist))
                {
                    cache.IntraEdges.Add(new HpaIntraEdgeRecord(from, to, dist));
                }
            }
        }
    }

    private HpaAbstractGraph PackSnapshot(long version)
    {
        var clusterNodeOffsets = new int[_clusterCount + 1];
        var totalNodes = 0;
        for (var c = 0; c < _clusterCount; c++)
        {
            clusterNodeOffsets[c] = totalNodes;
            totalNodes += _clusters[c].Nodes.Count;
        }

        clusterNodeOffsets[_clusterCount] = totalNodes;

        var nodeX = new int[totalNodes];
        var nodeY = new int[totalNodes];
        var nodeCluster = new int[totalNodes];
        var clusterNodes = new int[totalNodes];

        for (var c = 0; c < _clusterCount; c++)
        {
            var offset = clusterNodeOffsets[c];
            var nodes = _clusters[c].Nodes;
            for (var i = 0; i < nodes.Count; i++)
            {
                var global = offset + i;
                nodeX[global] = nodes[i].X;
                nodeY[global] = nodes[i].Y;
                nodeCluster[global] = c;
                clusterNodes[global] = global;
            }
        }

        var (edgeOffsets, edgeTargets, edgeWeights) = PackEdges(clusterNodeOffsets, totalNodes);
        var costSnapshot = new byte[_costs.Length];
        Array.Copy(_costs, costSnapshot, _costs.Length);

        return new HpaAbstractGraph(
            version,
            _width,
            _height,
            _clusterSize,
            _clusterCols,
            _clusterRows,
            costSnapshot,
            nodeX,
            nodeY,
            nodeCluster,
            clusterNodeOffsets,
            clusterNodes,
            edgeOffsets,
            edgeTargets,
            edgeWeights);
    }

    private (int[] Offsets, int[] Targets, int[] Weights) PackEdges(int[] clusterNodeOffsets, int totalNodes)
    {
        var edgeOffsets = new int[totalNodes + 1];
        var degree = new int[totalNodes];

        AccumulateCrossEdgeDegrees(clusterNodeOffsets, degree);
        for (var c = 0; c < _clusterCount; c++)
        {
            var baseNode = clusterNodeOffsets[c];
            var intra = _clusters[c].IntraEdges;
            for (var i = 0; i < intra.Count; i++)
            {
                degree[baseNode + intra[i].LocalFrom]++;
            }
        }

        var totalEdges = 0;
        for (var u = 0; u < totalNodes; u++)
        {
            edgeOffsets[u] = totalEdges;
            totalEdges += degree[u];
        }

        edgeOffsets[totalNodes] = totalEdges;
        var edgeTargets = new int[totalEdges];
        var edgeWeights = new int[totalEdges];
        var cursor = new int[totalNodes];
        Array.Copy(edgeOffsets, cursor, totalNodes);

        WriteCrossEdges(clusterNodeOffsets, cursor, edgeTargets, edgeWeights);
        for (var c = 0; c < _clusterCount; c++)
        {
            var baseNode = clusterNodeOffsets[c];
            var intra = _clusters[c].IntraEdges;
            for (var i = 0; i < intra.Count; i++)
            {
                var edge = intra[i];
                var slot = cursor[baseNode + edge.LocalFrom]++;
                edgeTargets[slot] = baseNode + edge.LocalTo;
                edgeWeights[slot] = edge.Weight;
            }
        }

        return (edgeOffsets, edgeTargets, edgeWeights);
    }

    private void AccumulateCrossEdgeDegrees(int[] clusterNodeOffsets, int[] degree)
    {
        for (var cy = 0; cy < _clusterRows; cy++)
        {
            for (var cx = 0; cx < _clusterCols - 1; cx++)
            {
                var left = (cy * _clusterCols) + cx;
                CountBorderDegrees(left, left + 1, _verticalBorders[(cy * (_clusterCols - 1)) + cx], clusterNodeOffsets, degree);
            }
        }

        for (var cy = 0; cy < _clusterRows - 1; cy++)
        {
            for (var cx = 0; cx < _clusterCols; cx++)
            {
                var top = (cy * _clusterCols) + cx;
                CountBorderDegrees(top, top + _clusterCols, _horizontalBorders[(cy * _clusterCols) + cx], clusterNodeOffsets, degree);
            }
        }
    }

    private void CountBorderDegrees(
        int clusterA,
        int clusterB,
        List<HpaPortalPair> pairs,
        int[] clusterNodeOffsets,
        int[] degree)
    {
        var cacheA = _clusters[clusterA];
        var cacheB = _clusters[clusterB];
        var offsetA = clusterNodeOffsets[clusterA];
        var offsetB = clusterNodeOffsets[clusterB];

        for (var i = 0; i < pairs.Count; i++)
        {
            var pair = pairs[i];
            degree[offsetA + cacheA.LocalByCell[(pair.YA * _width) + pair.XA]]++;
            degree[offsetB + cacheB.LocalByCell[(pair.YB * _width) + pair.XB]]++;
        }
    }

    private void WriteCrossEdges(int[] clusterNodeOffsets, int[] cursor, int[] edgeTargets, int[] edgeWeights)
    {
        for (var cy = 0; cy < _clusterRows; cy++)
        {
            for (var cx = 0; cx < _clusterCols - 1; cx++)
            {
                var left = (cy * _clusterCols) + cx;
                WriteBorderEdges(left, left + 1, _verticalBorders[(cy * (_clusterCols - 1)) + cx], clusterNodeOffsets, cursor, edgeTargets, edgeWeights);
            }
        }

        for (var cy = 0; cy < _clusterRows - 1; cy++)
        {
            for (var cx = 0; cx < _clusterCols; cx++)
            {
                var top = (cy * _clusterCols) + cx;
                WriteBorderEdges(top, top + _clusterCols, _horizontalBorders[(cy * _clusterCols) + cx], clusterNodeOffsets, cursor, edgeTargets, edgeWeights);
            }
        }
    }

    private void WriteBorderEdges(
        int clusterA,
        int clusterB,
        List<HpaPortalPair> pairs,
        int[] clusterNodeOffsets,
        int[] cursor,
        int[] edgeTargets,
        int[] edgeWeights)
    {
        var cacheA = _clusters[clusterA];
        var cacheB = _clusters[clusterB];
        var offsetA = clusterNodeOffsets[clusterA];
        var offsetB = clusterNodeOffsets[clusterB];

        for (var i = 0; i < pairs.Count; i++)
        {
            var pair = pairs[i];
            var cellA = (pair.YA * _width) + pair.XA;
            var cellB = (pair.YB * _width) + pair.XB;
            var globalA = offsetA + cacheA.LocalByCell[cellA];
            var globalB = offsetB + cacheB.LocalByCell[cellB];

            var slotA = cursor[globalA]++;
            edgeTargets[slotA] = globalB;
            edgeWeights[slotA] = _costs[cellB];

            var slotB = cursor[globalB]++;
            edgeTargets[slotB] = globalA;
            edgeWeights[slotB] = _costs[cellA];
        }
    }

    private void MarkCellDirty(int x, int y)
    {
        var cx = x / _clusterSize;
        var cy = y / _clusterSize;
        MarkClusterDirty(cx, cy);

        var lx = x - (cx * _clusterSize);
        var ly = y - (cy * _clusterSize);

        // 边界格同时影响相邻簇的共享入口与跨簇边权，因此需同步标脏。
        if (lx == 0 && cx > 0)
        {
            MarkClusterDirty(cx - 1, cy);
        }

        if (lx == _clusterSize - 1 && cx + 1 < _clusterCols)
        {
            MarkClusterDirty(cx + 1, cy);
        }

        if (ly == 0 && cy > 0)
        {
            MarkClusterDirty(cx, cy - 1);
        }

        if (ly == _clusterSize - 1 && cy + 1 < _clusterRows)
        {
            MarkClusterDirty(cx, cy + 1);
        }
    }

    private void MarkClusterDirty(int cx, int cy)
    {
        var idx = (cy * _clusterCols) + cx;
        if (!_dirtyCluster[idx])
        {
            _dirtyCluster[idx] = true;
            _dirtyClusterCount++;
        }
    }

    private void MarkAllDirty()
    {
        Array.Fill(_dirtyCluster, value: true);
        _dirtyClusterCount = _clusterCount;
    }

    private void ClearBorderCaches()
    {
        for (var i = 0; i < _verticalBorders.Length; i++)
        {
            _verticalBorders[i].Clear();
        }

        for (var i = 0; i < _horizontalBorders.Length; i++)
        {
            _horizontalBorders[i].Clear();
        }
    }

    private GridRect GetClusterRect(int clusterIndex)
    {
        var cx = clusterIndex % _clusterCols;
        var cy = clusterIndex / _clusterCols;
        var originX = cx * _clusterSize;
        var originY = cy * _clusterSize;
        var w = Math.Min(_clusterSize, _width - originX);
        var h = Math.Min(_clusterSize, _height - originY);
        return new GridRect(originX, originY, w, h);
    }

    private static List<HpaPortalPair>[] CreateBorderLists(int count)
    {
        var lists = new List<HpaPortalPair>[count];
        for (var i = 0; i < count; i++)
        {
            lists[i] = new List<HpaPortalPair>(4);
        }

        return lists;
    }
}
