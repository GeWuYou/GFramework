// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Grid.Hpa;

/// <summary>
///     负责将抽象节点序列精细化为连续的四方向逐格路径，并复用缓存委托与
///     <see cref="FlatAStarWorkspace" /> 以避免稳态查询分配闭包或临时集合。
/// </summary>
/// <remarks>
///     本类型仅由单个 <see cref="HierarchicalPathQueryWorkspace" /> 持有，非线程安全。
/// </remarks>
internal sealed class HpaPathRefiner
{
    private readonly FlatAStarWorkspace _localAStar;
    private readonly List<GridPoint> _localSegmentPath;
    private readonly Func<int, int, bool> _localIsPassable;
    private readonly Func<int, int, int> _localGetStepCost;

    private byte[]? _currentCosts;
    private int _currentGridWidth;
    private int _currentOriginX;
    private int _currentOriginY;

    /// <summary>
    ///     为给定簇边长分配局部精细化工作区并缓存实例回调委托。
    /// </summary>
    /// <param name="clusterSize">簇边长。</param>
    public HpaPathRefiner(int clusterSize)
    {
        _localAStar = new FlatAStarWorkspace(clusterSize, clusterSize);
        _localSegmentPath = new List<GridPoint>(clusterSize * 4);
        // 预先缓存实例委托，避免精细化阶段每次调用捕获查询状态产生闭包分配。
        _localIsPassable = IsLocalCellPassable;
        _localGetStepCost = GetLocalCellStepCost;
    }

    /// <summary>
    ///     将抽象路径精细化为逐格四方向路径并写入 <paramref name="destination" />。
    /// </summary>
    /// <param name="graph">不可变抽象图快照。</param>
    /// <param name="abstractPath">前向顺序的抽象节点序列。</param>
    /// <param name="abstractPathLength">抽象路径节点数量。</param>
    /// <param name="start">起点坐标。</param>
    /// <param name="goal">终点坐标。</param>
    /// <param name="destination">输出列表（调用前已被清空）。</param>
    /// <returns>所有同簇段均精细化成功时返回 <see langword="true" />。</returns>
    public bool RefineToList(
        HpaAbstractGraph graph,
        int[] abstractPath,
        int abstractPathLength,
        GridPoint start,
        GridPoint goal,
        List<GridPoint> destination)
    {
        var nodeCount = graph.NodeCount;
        var startCluster = graph.GetClusterIndex(start.X, start.Y);
        var goalCluster = graph.GetClusterIndex(goal.X, goal.Y);

        for (var i = 0; i < abstractPathLength - 1; i++)
        {
            var fromId = abstractPath[i];
            var toId = abstractPath[i + 1];

            var fromPoint = GetNodePoint(graph, fromId, nodeCount, start, goal);
            var toPoint = GetNodePoint(graph, toId, nodeCount, start, goal);
            var fromCluster = GetNodeCluster(graph, fromId, nodeCount, startCluster, goalCluster);
            var toCluster = GetNodeCluster(graph, toId, nodeCount, startCluster, goalCluster);

            if (fromCluster != toCluster)
            {
                destination.Add(toPoint);
                continue;
            }

            if (!RunLocalRefinement(graph, fromCluster, fromPoint, toPoint))
            {
                destination.Clear();
                return false;
            }

            var originX = _currentOriginX;
            var originY = _currentOriginY;
            var startIndex = i == 0 ? 0 : 1;
            for (var k = startIndex; k < _localSegmentPath.Count; k++)
            {
                var lp = _localSegmentPath[k];
                destination.Add(new GridPoint(originX + lp.X, originY + lp.Y));
            }
        }

        return true;
    }

    /// <summary>
    ///     将抽象路径精细化为逐格四方向路径并写入 <paramref name="destination" />；
    ///     若容量不足则返回 <see langword="false" /> 并将 <paramref name="writtenLength" /> 置为 0。
    /// </summary>
    /// <param name="graph">不可变抽象图快照。</param>
    /// <param name="abstractPath">前向顺序的抽象节点序列。</param>
    /// <param name="abstractPathLength">抽象路径节点数量。</param>
    /// <param name="start">起点坐标。</param>
    /// <param name="goal">终点坐标。</param>
    /// <param name="destination">目标跨度缓冲区。</param>
    /// <param name="writtenLength">成功时输出写入坐标数，失败时为 0。</param>
    /// <returns>精细化成功且容量充足时返回 <see langword="true" />。</returns>
    public bool RefineToSpan(
        HpaAbstractGraph graph,
        int[] abstractPath,
        int abstractPathLength,
        GridPoint start,
        GridPoint goal,
        Span<GridPoint> destination,
        out int writtenLength)
    {
        var nodeCount = graph.NodeCount;
        var startCluster = graph.GetClusterIndex(start.X, start.Y);
        var goalCluster = graph.GetClusterIndex(goal.X, goal.Y);
        var written = 0;

        for (var i = 0; i < abstractPathLength - 1; i++)
        {
            var fromId = abstractPath[i];
            var toId = abstractPath[i + 1];

            var fromPoint = GetNodePoint(graph, fromId, nodeCount, start, goal);
            var toPoint = GetNodePoint(graph, toId, nodeCount, start, goal);
            var fromCluster = GetNodeCluster(graph, fromId, nodeCount, startCluster, goalCluster);
            var toCluster = GetNodeCluster(graph, toId, nodeCount, startCluster, goalCluster);

            if (fromCluster != toCluster)
            {
                if (written >= destination.Length)
                {
                    writtenLength = 0;
                    return false;
                }

                destination[written++] = toPoint;
                continue;
            }

            if (!RunLocalRefinement(graph, fromCluster, fromPoint, toPoint))
            {
                writtenLength = 0;
                return false;
            }

            var originX = _currentOriginX;
            var originY = _currentOriginY;
            var startIndex = i == 0 ? 0 : 1;
            var countToWrite = _localSegmentPath.Count - startIndex;
            if (written + countToWrite > destination.Length)
            {
                writtenLength = 0;
                return false;
            }

            for (var k = startIndex; k < _localSegmentPath.Count; k++)
            {
                var lp = _localSegmentPath[k];
                destination[written++] = new GridPoint(originX + lp.X, originY + lp.Y);
            }
        }

        writtenLength = written;
        return true;
    }

    private bool RunLocalRefinement(
        HpaAbstractGraph graph,
        int clusterIndex,
        GridPoint fromWorld,
        GridPoint toWorld)
    {
        var rect = graph.GetClusterRect(clusterIndex);
        _currentCosts = graph.Costs;
        _currentGridWidth = graph.Width;
        _currentOriginX = rect.X;
        _currentOriginY = rect.Y;

        var localStart = new GridPoint(fromWorld.X - rect.X, fromWorld.Y - rect.Y);
        var localGoal = new GridPoint(toWorld.X - rect.X, toWorld.Y - rect.Y);
        var localBounds = new GridRect(0, 0, rect.Width, rect.Height);

        try
        {
            return _localAStar.TryFindPath(
                localStart,
                localGoal,
                _localIsPassable,
                _localSegmentPath,
                allowDiagonal: false,
                preventCornerCutting: true,
                getStepCost: _localGetStepCost,
                maxEvaluatedNodes: 0,
                activeBounds: localBounds);
        }
        finally
        {
            // 查询结束后立即释放对代价快照数组的引用，避免空闲工作区钉住旧版地图内存。
            _currentCosts = null;
        }
    }

    private bool IsLocalCellPassable(int lx, int ly)
    {
        var gx = _currentOriginX + lx;
        var gy = _currentOriginY + ly;
        return _currentCosts![(gy * _currentGridWidth) + gx] > 0;
    }

    private int GetLocalCellStepCost(int lx, int ly)
    {
        var gx = _currentOriginX + lx;
        var gy = _currentOriginY + ly;
        return _currentCosts![(gy * _currentGridWidth) + gx];
    }

    private static GridPoint GetNodePoint(
        HpaAbstractGraph graph,
        int nodeId,
        int nodeCount,
        GridPoint start,
        GridPoint goal)
    {
        if (nodeId == nodeCount)
        {
            return start;
        }

        if (nodeId == nodeCount + 1)
        {
            return goal;
        }

        return new GridPoint(graph.NodeX[nodeId], graph.NodeY[nodeId]);
    }

    private static int GetNodeCluster(
        HpaAbstractGraph graph,
        int nodeId,
        int nodeCount,
        int startCluster,
        int goalCluster)
    {
        if (nodeId == nodeCount)
        {
            return startCluster;
        }

        if (nodeId == nodeCount + 1)
        {
            return goalCluster;
        }

        return graph.NodeCluster[nodeId];
    }
}
