// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using GFramework.Gameplay.Grid.Hpa;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     基于 HPA*（分层 A*）算法的纯 C# 四方向加权网格寻路器。
///     通过将大地图切分为固定边长的簇、在共享边界提取最优入口并预计算簇内有向最短路，
///     将大规模点对点长距离寻路加速为紧凑 CSR 抽象图搜索与局部精细化拼接。
/// </summary>
/// <remarks>
///     <para>
///         职责与选型建议：大量单位共享少数目标时优先使用 <see cref="FlowFieldWorkspace" />；
///         中小规模地图或要求严格全局最优且可含 8 方向/对角移动时使用 <see cref="FlatAStarWorkspace" />；
///         大尺寸四方向加权网格上的高频长距离点对点查询使用本类型。
///     </para>
///     <para>
///         线程安全与生命周期：每次 <see cref="Build" /> 与 <see cref="RebuildDirtyClusters" /> 均通过原子易失引用
///         发布新的不可变抽象图与代价快照。使用独立 <see cref="HierarchicalPathQueryWorkspace" /> 的并发只读查询
///         完全无锁且线程安全，稳态查询零托管堆分配。写操作（<see cref="SetCellCost" />、<see cref="LoadCosts" />、
///         <see cref="LoadPassability" />、<see cref="Build" />、<see cref="RebuildDirtyClusters" />）之间需由调用方外部同步。
///     </para>
///     <para>
///         本类型无反射、无动态代码生成且零外部依赖，兼容 AOT 运行时。
///     </para>
/// </remarks>
public sealed class HierarchicalGridPathfinder
{
    private const int MinClusterSize = 4;
    private const int MaxClusterSize = 128;

    private readonly HpaGraphBuilder _builder;
    private HpaAbstractGraph? _snapshot;

    /// <summary>
    ///     创建指定尺寸与簇参数的分层寻路器，默认将所有单元格初始化为可通行代价 <c>1</c>。
    ///     在调用任意查询方法前必须先执行 <see cref="Build" />。
    /// </summary>
    /// <param name="width">网格宽度（至少为 1）。</param>
    /// <param name="height">网格高度（至少为 1）。</param>
    /// <param name="clusterSize">簇边长，取值范围 <c>[4, 128]</c>。</param>
    /// <param name="maxEntranceWidth">相邻簇共享边界上单个连续开口切分的最大宽度（至少为 1）。</param>
    /// <exception cref="ArgumentOutOfRangeException">任一参数超出合法范围时抛出。</exception>
    public HierarchicalGridPathfinder(int width, int height, int clusterSize = 32, int maxEntranceWidth = 16)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(clusterSize, MinClusterSize);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(clusterSize, MaxClusterSize);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxEntranceWidth, 1);

        Width = width;
        Height = height;
        ClusterSize = clusterSize;
        MaxEntranceWidth = maxEntranceWidth;
        _builder = new HpaGraphBuilder(width, height, clusterSize, maxEntranceWidth);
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

    /// <summary>获取簇边长。</summary>
    public int ClusterSize
    {
        get;
    }

    /// <summary>获取连续共享边开口切分的最大宽度。</summary>
    public int MaxEntranceWidth
    {
        get;
    }

    /// <summary>获取横向簇数量。</summary>
    public int ClusterColumns => _builder.ClusterColumns;

    /// <summary>获取纵向簇数量。</summary>
    public int ClusterRows => _builder.ClusterRows;

    /// <summary>获取已发布的抽象图快照版本号；尚未调用 <see cref="Build" /> 时为 0。</summary>
    public long GraphVersion => Volatile.Read(ref _snapshot)?.Version ?? 0;

    /// <summary>获取当前已发布抽象图中的入口节点总数；尚未构建时为 0。</summary>
    public int AbstractNodeCount => Volatile.Read(ref _snapshot)?.NodeCount ?? 0;

    /// <summary>获取当前尚未通过 <see cref="Build" /> 或 <see cref="RebuildDirtyClusters" /> 重建的脏簇数量。</summary>
    public int DirtyClusterCount => _builder.DirtyClusterCount;

    /// <summary>
    ///     读取指定坐标的实时步进代价（<c>0</c> 表示阻挡，<c>1..255</c> 表示进入该格的步进代价）。
    /// </summary>
    /// <param name="x">横坐标。</param>
    /// <param name="y">纵坐标。</param>
    /// <returns>步进代价字节值。</returns>
    /// <exception cref="ArgumentOutOfRangeException">坐标越界时抛出。</exception>
    public byte GetCellCost(int x, int y)
    {
        ValidateCellBounds(x, y);
        return _builder.GetCellCost(x, y);
    }

    /// <summary>
    ///     设置指定坐标的步进代价；若代价未改变则跳过脏标记，
    ///     否则标记所属簇，若单元格位于簇边界则同步标记对应相邻簇。
    /// </summary>
    /// <param name="x">横坐标。</param>
    /// <param name="y">纵坐标。</param>
    /// <param name="cost">步进代价（<c>0</c> 表示阻挡，<c>1..255</c> 表示进入代价）。</param>
    /// <exception cref="ArgumentOutOfRangeException">坐标越界时抛出。</exception>
    public void SetCellCost(int x, int y, byte cost)
    {
        ValidateCellBounds(x, y);
        _builder.SetCellCost(x, y, cost);
    }

    /// <summary>
    ///     使用行优先只读代价数据批量覆盖整张网格并标记所有簇为脏。
    /// </summary>
    /// <param name="costs">长度必须严格等于 <c>Width * Height</c> 的代价跨度。</param>
    /// <exception cref="ArgumentException"><paramref name="costs" /> 长度与网格面积不符时抛出。</exception>
    public void LoadCosts(ReadOnlySpan<byte> costs)
    {
        var expected = checked(Width * Height);
        if (costs.Length != expected)
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"Cost span length must equal {expected}."),
                nameof(costs));
        }

        _builder.LoadCosts(costs);
    }

    /// <summary>
    ///     通过可通行谓词与可选代价回调批量填充整张网格并标记所有簇为脏。
    /// </summary>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的回调。</param>
    /// <param name="getCost">可选代价回调；为 <see langword="null" /> 时所有可通行格代价为 <c>1</c>。</param>
    /// <exception cref="ArgumentNullException"><paramref name="isPassable" /> 为空时抛出。</exception>
    public void LoadPassability(Func<int, int, bool> isPassable, Func<int, int, byte>? getCost = null)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        _builder.LoadPassability(isPassable, getCost);
    }

    /// <summary>
    ///     全量构建所有簇边界入口与簇内有向最短边，打包为不可变 CSR 抽象图并递增 <see cref="GraphVersion" />。
    /// </summary>
    public void Build()
    {
        var next = _builder.BuildAll();
        Volatile.Write(ref _snapshot, next);
    }

    /// <summary>
    ///     增量重建当前脏簇关联的共享边界入口与受影响簇的簇内最短边，
    ///     发布新快照并递增 <see cref="GraphVersion" />。
    /// </summary>
    /// <returns>实际重算簇内最短边的簇数量；若无脏簇则返回 <c>0</c> 且不递增版本号。</returns>
    public int RebuildDirtyClusters()
    {
        var next = _builder.RebuildDirty(out var rebuiltClusters);
        if (next is not null)
        {
            Volatile.Write(ref _snapshot, next);
        }

        return rebuiltClusters;
    }

    /// <summary>
    ///     创建一个与本寻路器尺寸及簇参数匹配的独立查询工作区，用于无锁并发与零稳态分配查询。
    /// </summary>
    /// <returns>新的调用方独占查询工作区。</returns>
    public HierarchicalPathQueryWorkspace CreateQueryWorkspace()
    {
        var initialCapacity = Volatile.Read(ref _snapshot)?.NodeCount ?? Math.Max(64, ClusterColumns * ClusterRows * 2);
        return new HierarchicalPathQueryWorkspace(Width, Height, ClusterSize, initialCapacity);
    }

    /// <summary>
    ///     使用调用方独立工作区执行分层寻路，并将完整逐格四方向路径写入 <paramref name="destination" />。
    ///     失败时清空 <paramref name="destination" /> 并返回 <see langword="false" />。
    /// </summary>
    /// <param name="start">起点坐标。</param>
    /// <param name="goal">终点坐标。</param>
    /// <param name="workspace">调用方独占的查询工作区。</param>
    /// <param name="destination">接收完整路径坐标的列表（调用前会被清空）。</param>
    /// <param name="maxAbstractNodes">抽象层最大允许弹出评估的节点数量预算（至少为 1）。</param>
    /// <returns>找到合法路径则返回 <see langword="true" />；越界、阻挡、不可达或超出预算则返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="workspace" /> 或 <paramref name="destination" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="workspace" /> 尺寸或簇边长与当前寻路器不匹配时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxAbstractNodes" /> 小于 1 时抛出。</exception>
    /// <exception cref="InvalidOperationException">尚未调用 <see cref="Build" /> 时抛出。</exception>
#pragma warning disable MA0016 // Concrete List<GridPoint> avoids interface dispatch and keeps steady-state queries allocation-free.
    public bool TryFindPath(
        GridPoint start,
        GridPoint goal,
        HierarchicalPathQueryWorkspace workspace,
        List<GridPoint> destination,
        int maxAbstractNodes = int.MaxValue)
#pragma warning restore MA0016
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAbstractNodes, 1);

        destination.Clear();
        workspace.LastEvaluatedAbstractNodeCount = 0;

        var snapshot = RequireSnapshotAndValidateWorkspace(workspace);
        if (!AreEndpointsPassable(snapshot, start, goal))
        {
            return false;
        }

        if (start == goal)
        {
            destination.Add(start);
            return true;
        }

        if (!workspace.TrySearchAbstract(snapshot, start, goal, maxAbstractNodes, out var abstractLength))
        {
            return false;
        }

        return workspace.RefineToList(snapshot, start, goal, abstractLength, destination);
    }

    /// <summary>
    ///     使用调用方独立工作区执行分层寻路，并将完整逐格四方向路径写入 <paramref name="destination" />。
    ///     若路径长度超出 <paramref name="destination" /> 容量，返回 <see langword="false" /> 并将 <paramref name="writtenLength" /> 置为 <c>0</c>。
    /// </summary>
    /// <param name="start">起点坐标。</param>
    /// <param name="goal">终点坐标。</param>
    /// <param name="workspace">调用方独占的查询工作区。</param>
    /// <param name="destination">接收完整路径坐标的跨度缓冲区。</param>
    /// <param name="writtenLength">成功时输出写入的坐标数，失败时为 <c>0</c>。</param>
    /// <param name="maxAbstractNodes">抽象层最大允许弹出评估的节点数量预算（至少为 1）。</param>
    /// <returns>找到合法路径且缓冲区容量充足时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="workspace" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="workspace" /> 尺寸或簇边长与当前寻路器不匹配时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxAbstractNodes" /> 小于 1 时抛出。</exception>
    /// <exception cref="InvalidOperationException">尚未调用 <see cref="Build" /> 时抛出。</exception>
    public bool TryFindPath(
        GridPoint start,
        GridPoint goal,
        HierarchicalPathQueryWorkspace workspace,
        Span<GridPoint> destination,
        out int writtenLength,
        int maxAbstractNodes = int.MaxValue)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAbstractNodes, 1);

        writtenLength = 0;
        workspace.LastEvaluatedAbstractNodeCount = 0;

        var snapshot = RequireSnapshotAndValidateWorkspace(workspace);
        if (!AreEndpointsPassable(snapshot, start, goal))
        {
            return false;
        }

        if (start == goal)
        {
            if (destination.IsEmpty)
            {
                return false;
            }

            destination[0] = start;
            writtenLength = 1;
            return true;
        }

        if (!workspace.TrySearchAbstract(snapshot, start, goal, maxAbstractNodes, out var abstractLength))
        {
            return false;
        }

        return workspace.RefineToSpan(snapshot, start, goal, abstractLength, destination, out writtenLength);
    }

    /// <summary>
    ///     仅执行抽象图 A* 搜索而不做逐格精细化，将包含起点、途经簇入口与终点的抽象航点序列
    ///     写入 <paramref name="portalDestination" />（去除相邻重复坐标）。
    /// </summary>
    /// <param name="start">起点坐标。</param>
    /// <param name="goal">终点坐标。</param>
    /// <param name="workspace">调用方独占的查询工作区。</param>
    /// <param name="portalDestination">接收抽象航点序列的列表（调用前会被清空）。</param>
    /// <param name="maxAbstractNodes">抽象层最大允许弹出评估的节点数量预算（至少为 1）。</param>
    /// <returns>若抽象图连通且未超出节点预算则返回 <see langword="true" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="workspace" /> 或 <paramref name="portalDestination" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="workspace" /> 尺寸或簇边长与当前寻路器不匹配时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxAbstractNodes" /> 小于 1 时抛出。</exception>
    /// <exception cref="InvalidOperationException">尚未调用 <see cref="Build" /> 时抛出。</exception>
#pragma warning disable MA0016 // Concrete List<GridPoint> keeps steady-state abstract queries allocation-free.
    public bool TryFindAbstractPath(
        GridPoint start,
        GridPoint goal,
        HierarchicalPathQueryWorkspace workspace,
        List<GridPoint> portalDestination,
        int maxAbstractNodes = int.MaxValue)
#pragma warning restore MA0016
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(portalDestination);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAbstractNodes, 1);

        portalDestination.Clear();
        workspace.LastEvaluatedAbstractNodeCount = 0;

        var snapshot = RequireSnapshotAndValidateWorkspace(workspace);
        if (!AreEndpointsPassable(snapshot, start, goal))
        {
            return false;
        }

        if (start == goal)
        {
            portalDestination.Add(start);
            return true;
        }

        if (!workspace.TrySearchAbstract(snapshot, start, goal, maxAbstractNodes, out var abstractLength))
        {
            return false;
        }

        workspace.WriteAbstractWaypoints(snapshot, start, goal, abstractLength, portalDestination);
        return true;
    }

    private HpaAbstractGraph RequireSnapshotAndValidateWorkspace(HierarchicalPathQueryWorkspace workspace)
    {
        var snapshot = Volatile.Read(ref _snapshot)
            ?? throw new InvalidOperationException("Call Build() before querying HierarchicalGridPathfinder.");

        if (workspace.GridWidth != Width || workspace.GridHeight != Height || workspace.ClusterSize != ClusterSize)
        {
            throw new ArgumentException(
                "Query workspace dimensions and cluster size must match the pathfinder.",
                nameof(workspace));
        }

        return snapshot;
    }

    private static bool AreEndpointsPassable(HpaAbstractGraph snapshot, GridPoint start, GridPoint goal)
    {
        if ((uint)start.X >= (uint)snapshot.Width || (uint)start.Y >= (uint)snapshot.Height)
        {
            return false;
        }

        if ((uint)goal.X >= (uint)snapshot.Width || (uint)goal.Y >= (uint)snapshot.Height)
        {
            return false;
        }

        return snapshot.GetCost(start.X, start.Y) > 0 && snapshot.GetCost(goal.X, goal.Y) > 0;
    }

    private void ValidateCellBounds(int x, int y)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(x);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(x, Width);
        ArgumentOutOfRangeException.ThrowIfNegative(y);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(y, Height);
    }
}
