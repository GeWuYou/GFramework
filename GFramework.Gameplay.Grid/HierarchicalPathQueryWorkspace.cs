// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Gameplay.Grid.Hpa;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     调用方独立持有的分层寻路查询工作区，预分配抽象图 A* 缓冲、代际数组、
///     起终点临时邻接映射以及局部精细化 <see cref="FlatAStarWorkspace" />。
/// </summary>
/// <remarks>
///     本类型仅依赖纯 C#，适用于 AOT 运行时。
///     工作区实例不是线程安全的；并发查询请为每个线程或工作单元通过
///     <see cref="HierarchicalGridPathfinder.CreateQueryWorkspace" /> 创建独立实例。
///     当抽象图版本未发生变化且输出缓冲区容量充足时，稳态查询不产生托管堆分配。
/// </remarks>
public sealed class HierarchicalPathQueryWorkspace
{
    private readonly HpaIntraClusterDijkstra _localDijkstra;
    private readonly HpaPathRefiner _pathRefiner;

    private int[] _gScore;
    private int[] _parent;
    private uint[] _seenGen;
    private uint[] _closedGen;
    private uint[] _goalLinkGen;
    private int[] _goalLinkWeight;
    private int[] _abstractPath;
    private ulong[] _heap;
    private int _heapCount;
    private uint _generation;

    /// <summary>
    ///     构造与指定网格尺寸与簇边长匹配的查询工作区。
    /// </summary>
    /// <param name="gridWidth">网格宽度。</param>
    /// <param name="gridHeight">网格高度。</param>
    /// <param name="clusterSize">簇边长。</param>
    /// <param name="initialNodeCapacity">初始抽象节点缓冲容量。</param>
    internal HierarchicalPathQueryWorkspace(int gridWidth, int gridHeight, int clusterSize, int initialNodeCapacity)
    {
        GridWidth = gridWidth;
        GridHeight = gridHeight;
        ClusterSize = clusterSize;

        var capacity = Math.Max(64, initialNodeCapacity + 2);
        _localDijkstra = new HpaIntraClusterDijkstra(clusterSize);
        _pathRefiner = new HpaPathRefiner(clusterSize);

        _gScore = new int[capacity];
        _parent = new int[capacity];
        _seenGen = new uint[capacity];
        _closedGen = new uint[capacity];
        _goalLinkGen = new uint[capacity];
        _goalLinkWeight = new int[capacity];
        _abstractPath = new int[capacity];
        _heap = new ulong[capacity];
    }

    /// <summary>获取工作区绑定的网格宽度。</summary>
    public int GridWidth
    {
        get;
    }

    /// <summary>获取工作区绑定的网格高度。</summary>
    public int GridHeight
    {
        get;
    }

    /// <summary>获取工作区绑定的簇边长。</summary>
    public int ClusterSize
    {
        get;
    }

    /// <summary>获取最近一次查询在抽象图上弹出并评估的节点数量。</summary>
    public int LastEvaluatedAbstractNodeCount
    {
        get;
        internal set;
    }

    /// <summary>
    ///     确保抽象图搜索缓冲足以容纳本次查询（含虚拟起点与虚拟终点两个节点）。
    /// </summary>
    /// <param name="graph">当前查询锁定的不可变抽象图快照。</param>
    internal void EnsureCapacityFor(HpaAbstractGraph graph)
    {
        var required = checked(graph.NodeCount + 2);
        if (required <= _gScore.Length)
        {
            return;
        }

        var nextCapacity = Math.Max(required, _gScore.Length * 2);
        _gScore = new int[nextCapacity];
        _parent = new int[nextCapacity];
        _seenGen = new uint[nextCapacity];
        _closedGen = new uint[nextCapacity];
        _goalLinkGen = new uint[nextCapacity];
        _goalLinkWeight = new int[nextCapacity];
        _abstractPath = new int[nextCapacity];
        _heap = new ulong[nextCapacity];
        _generation = 0;
    }

    /// <summary>
    ///     执行从 <paramref name="start" /> 到 <paramref name="goal" /> 的抽象图 A* 搜索，
    ///     并将前向顺序的抽象节点序列写入内部 <see cref="_abstractPath" /> 缓冲。
    /// </summary>
    /// <param name="graph">不可变抽象图快照。</param>
    /// <param name="start">已校验可通行的起点。</param>
    /// <param name="goal">已校验可通行的终点（且不同于起点）。</param>
    /// <param name="maxAbstractNodes">抽象层最大允许弹出评估的节点预算。</param>
    /// <param name="abstractPathLength">成功时输出抽象路径节点数量。</param>
    /// <returns>若找到抽象路径则返回 <see langword="true" />。</returns>
    internal bool TrySearchAbstract(
        HpaAbstractGraph graph,
        GridPoint start,
        GridPoint goal,
        int maxAbstractNodes,
        out int abstractPathLength)
    {
        EnsureCapacityFor(graph);
        LastEvaluatedAbstractNodeCount = 0;
        abstractPathLength = 0;

        var gen = NextGeneration();
        _heapCount = 0;

        var nodeCount = graph.NodeCount;
        var startNode = nodeCount;
        var goalNode = nodeCount + 1;

        var startCluster = graph.GetClusterIndex(start.X, start.Y);
        var goalCluster = graph.GetClusterIndex(goal.X, goal.Y);
        var startRect = graph.GetClusterRect(startCluster);
        var goalRect = graph.GetClusterRect(goalCluster);

        // 先从终点执行反向局部 Dijkstra，生成 O(1) 可查询的入口到终点边表。
        PopulateGoalLinks(graph, goal, goalCluster, goalRect, gen);

        // 从起点执行正向局部 Dijkstra，将起点接入本簇入口；同簇时同时注入直连边竞争绕行方案。
        _seenGen[startNode] = gen;
        _gScore[startNode] = 0;
        _parent[startNode] = -1;
        SeedStartEdges(graph, start, goal, startCluster, goalCluster, startRect, startNode, goalNode, gen);

        return RunAbstractSearchLoop(graph, goal, startNode, goalNode, maxAbstractNodes, gen, out abstractPathLength);
    }

    /// <summary>
    ///     将最近一次抽象路径写入调用方列表（依次包含起点、穿越的入口节点与终点，去除相邻重复点）。
    /// </summary>
    /// <param name="graph">不可变抽象图快照。</param>
    /// <param name="start">起点坐标。</param>
    /// <param name="goal">终点坐标。</param>
    /// <param name="abstractPathLength">抽象路径节点数量。</param>
    /// <param name="portalDestination">输出列表（调用前已被清空）。</param>
    internal void WriteAbstractWaypoints(
        HpaAbstractGraph graph,
        GridPoint start,
        GridPoint goal,
        int abstractPathLength,
        List<GridPoint> portalDestination)
    {
        var nodeCount = graph.NodeCount;
        var hasLast = false;
        var lastPoint = default(GridPoint);

        for (var i = 0; i < abstractPathLength; i++)
        {
            var nodeId = _abstractPath[i];
            GridPoint point;
            if (nodeId == nodeCount)
            {
                point = start;
            }
            else if (nodeId == nodeCount + 1)
            {
                point = goal;
            }
            else
            {
                point = new GridPoint(graph.NodeX[nodeId], graph.NodeY[nodeId]);
            }

            if (!hasLast || point != lastPoint)
            {
                portalDestination.Add(point);
                lastPoint = point;
                hasLast = true;
            }
        }
    }

    /// <summary>
    ///     将最近一次抽象路径精细化为逐格四方向路径并写入 <paramref name="destination" />。
    /// </summary>
    /// <param name="graph">不可变抽象图快照。</param>
    /// <param name="start">起点坐标。</param>
    /// <param name="goal">终点坐标。</param>
    /// <param name="abstractPathLength">抽象路径节点数量。</param>
    /// <param name="destination">输出列表（调用前已被清空）。</param>
    /// <returns>所有同簇段均精细化成功时返回 <see langword="true" />。</returns>
    internal bool RefineToList(
        HpaAbstractGraph graph,
        GridPoint start,
        GridPoint goal,
        int abstractPathLength,
        List<GridPoint> destination) =>
        _pathRefiner.RefineToList(graph, _abstractPath, abstractPathLength, start, goal, destination);

    /// <summary>
    ///     将最近一次抽象路径精细化为逐格四方向路径并写入 <paramref name="destination" />；
    ///     若缓冲区容量不足则返回 <see langword="false" /> 并将 <paramref name="writtenLength" /> 置为 0。
    /// </summary>
    /// <param name="graph">不可变抽象图快照。</param>
    /// <param name="start">起点坐标。</param>
    /// <param name="goal">终点坐标。</param>
    /// <param name="abstractPathLength">抽象路径节点数量。</param>
    /// <param name="destination">目标跨度缓冲区。</param>
    /// <param name="writtenLength">成功时输出写入坐标数，失败时为 0。</param>
    /// <returns>精细化成功且容量充足时返回 <see langword="true" />。</returns>
    internal bool RefineToSpan(
        HpaAbstractGraph graph,
        GridPoint start,
        GridPoint goal,
        int abstractPathLength,
        Span<GridPoint> destination,
        out int writtenLength) =>
        _pathRefiner.RefineToSpan(graph, _abstractPath, abstractPathLength, start, goal, destination, out writtenLength);

    private bool RunAbstractSearchLoop(
        HpaAbstractGraph graph,
        GridPoint goal,
        int startNode,
        int goalNode,
        int maxAbstractNodes,
        uint gen,
        out int abstractPathLength)
    {
        var evaluated = 0;
        while (_heapCount > 0)
        {
            var current = HpaMinHeap.Pop(_heap, ref _heapCount);
            if (_closedGen[current] == gen)
            {
                continue;
            }

            _closedGen[current] = gen;
            evaluated++;

            if (current == goalNode)
            {
                LastEvaluatedAbstractNodeCount = evaluated;
                abstractPathLength = ReconstructAbstractPath(goalNode);
                return true;
            }

            if (evaluated >= maxAbstractNodes)
            {
                LastEvaluatedAbstractNodeCount = evaluated;
                abstractPathLength = 0;
                return false;
            }

            // 虚拟起点已在 SeedStartEdges 中完成所有出边松弛，不再查 CSR 数组。
            if (current != startNode)
            {
                ExpandAbstractNode(graph, current, goal, goalNode, gen);
            }
        }

        LastEvaluatedAbstractNodeCount = evaluated;
        abstractPathLength = 0;
        return false;
    }

    private void PopulateGoalLinks(
        HpaAbstractGraph graph,
        GridPoint goal,
        int goalCluster,
        GridRect goalRect,
        uint gen)
    {
        _localDijkstra.ComputeReverse(graph.Costs, graph.Width, goalRect, goal.X, goal.Y);

        var offset = graph.ClusterNodeOffsets[goalCluster];
        var end = graph.ClusterNodeOffsets[goalCluster + 1];
        for (var i = offset; i < end; i++)
        {
            var nodeId = graph.ClusterNodes[i];
            if (_localDijkstra.TryGetDistance(goalRect, graph.NodeX[nodeId], graph.NodeY[nodeId], out var dist))
            {
                _goalLinkGen[nodeId] = gen;
                _goalLinkWeight[nodeId] = dist;
            }
        }
    }

    private void SeedStartEdges(
        HpaAbstractGraph graph,
        GridPoint start,
        GridPoint goal,
        int startCluster,
        int goalCluster,
        GridRect startRect,
        int startNode,
        int goalNode,
        uint gen)
    {
        _localDijkstra.ComputeForward(graph.Costs, graph.Width, startRect, start.X, start.Y);

        // 先将虚拟起点本身标记为已闭合，直接把起点可达边压入开放堆以减少一次多余弹出。
        _closedGen[startNode] = gen;

        if (startCluster == goalCluster &&
            _localDijkstra.TryGetDistance(startRect, goal.X, goal.Y, out var directDist))
        {
            RelaxEdge(startNode, goalNode, directDist, 0, gen);
        }

        var offset = graph.ClusterNodeOffsets[startCluster];
        var end = graph.ClusterNodeOffsets[startCluster + 1];
        for (var i = offset; i < end; i++)
        {
            var portalId = graph.ClusterNodes[i];
            if (_localDijkstra.TryGetDistance(startRect, graph.NodeX[portalId], graph.NodeY[portalId], out var dist))
            {
                var h = Math.Abs(graph.NodeX[portalId] - goal.X) + Math.Abs(graph.NodeY[portalId] - goal.Y);
                RelaxEdge(startNode, portalId, dist, h, gen);
            }
        }
    }

    private void ExpandAbstractNode(
        HpaAbstractGraph graph,
        int current,
        GridPoint goal,
        int goalNode,
        uint gen)
    {
        var currentG = _gScore[current];

        if (_goalLinkGen[current] == gen && _closedGen[goalNode] != gen)
        {
            var tentativeGoalG = currentG + _goalLinkWeight[current];
            if (_seenGen[goalNode] != gen || tentativeGoalG < _gScore[goalNode])
            {
                _seenGen[goalNode] = gen;
                _gScore[goalNode] = tentativeGoalG;
                _parent[goalNode] = current;
                HpaMinHeap.Push(ref _heap, ref _heapCount, tentativeGoalG, goalNode);
            }
        }

        var edgeStart = graph.EdgeOffsets[current];
        var edgeEnd = graph.EdgeOffsets[current + 1];
        for (var e = edgeStart; e < edgeEnd; e++)
        {
            var target = graph.EdgeTargets[e];
            if (_closedGen[target] == gen)
            {
                continue;
            }

            var tentativeG = currentG + graph.EdgeWeights[e];
            if (_seenGen[target] == gen && tentativeG >= _gScore[target])
            {
                continue;
            }

            _seenGen[target] = gen;
            _gScore[target] = tentativeG;
            _parent[target] = current;

            var h = Math.Abs(graph.NodeX[target] - goal.X) + Math.Abs(graph.NodeY[target] - goal.Y);
            HpaMinHeap.Push(ref _heap, ref _heapCount, tentativeG + h, target);
        }
    }

    private void RelaxEdge(int fromNode, int toNode, int tentativeG, int heuristic, uint gen)
    {
        if (_seenGen[toNode] == gen && tentativeG >= _gScore[toNode])
        {
            return;
        }

        _seenGen[toNode] = gen;
        _gScore[toNode] = tentativeG;
        _parent[toNode] = fromNode;
        HpaMinHeap.Push(ref _heap, ref _heapCount, tentativeG + heuristic, toNode);
    }

    private int ReconstructAbstractPath(int goalNode)
    {
        var length = 0;
        var current = goalNode;
        while (current != -1)
        {
            _abstractPath[length++] = current;
            current = _parent[current];
        }

        Array.Reverse(_abstractPath, 0, length);
        return length;
    }

    private uint NextGeneration()
    {
        var next = unchecked(_generation + 1);
        if (next == 0)
        {
            Array.Clear(_seenGen);
            Array.Clear(_closedGen);
            Array.Clear(_goalLinkGen);
            next = 1;
        }

        _generation = next;
        return next;
    }
}
