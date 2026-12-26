// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     零稳态分配的扁平数组 A* 网格寻路工作区：使用一维数组、代际时间戳重置以及 64 位打包最小二叉堆，
///     支持 4/8 方向移动、防穿角检测、自定义整数步进代价、节点评估预算与活动矩形裁剪。
/// </summary>
/// <remarks>
///     本类型仅依赖纯 C# 且无反射或动态代码生成，适用于 AOT 运行时。
///     实例不是线程安全的；并发寻路请为每个线程或工作单元保留独立工作区。
/// </remarks>
public sealed class FlatAStarWorkspace
{
    /// <summary>正交单步的基础代价缩放值。</summary>
    public const int StraightCost = 10;

    /// <summary>对角单步的基础代价缩放值。</summary>
    public const int DiagonalCost = 14;

    private static readonly int[] NeighborDx = [1, -1, 0, 0, 1, 1, -1, -1];
    private static readonly int[] NeighborDy = [0, 0, 1, -1, 1, -1, 1, -1];
    private static readonly Func<int, int, AStarDelegates, bool> InvokeAStarPassable = static (x, y, d) => d.IsPassable(x, y);
    private static readonly Func<int, int, AStarDelegates, int> InvokeAStarStepCost = static (x, y, d) => d.GetStepCost!(x, y);

    private readonly int[] _gScore;
    private readonly int[] _parent;
    private readonly uint[] _seenGen;
    private readonly uint[] _closedGen;
    private readonly uint[] _goalGen;
    private GridPoint[] _activeGoalsScratch = new GridPoint[8];
    private ulong[] _heap;
    private int _heapCount;
    private uint _generation;
    private uint _goalGeneration;

    /// <summary>
    ///     为给定尺寸的二维网格分配扁平 A* 寻路工作区。
    /// </summary>
    /// <param name="width">网格宽度（至少为 1）。</param>
    /// <param name="height">网格高度（至少为 1）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width" /> 或 <paramref name="height" /> 小于 1 时抛出。</exception>
    public FlatAStarWorkspace(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);

        Width = width;
        Height = height;
        var total = checked(width * height);
        _gScore = new int[total];
        _parent = new int[total];
        _seenGen = new uint[total];
        _closedGen = new uint[total];
        _goalGen = new uint[total];
        _heap = new ulong[Math.Max(64, total)];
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

    /// <summary>获取最近一次寻路实际弹出并评估的未闭合节点数量。</summary>
    public int LastEvaluatedNodeCount
    {
        get;
        private set;
    }

    /// <summary>
    ///     查找从 <paramref name="start" /> 到 <paramref name="goal" /> 的最短路径并写入调用方列表。
    ///     当 <paramref name="path" /> 容量充足且委托为非捕获委托时，稳态查询不产生托管堆分配。
    /// </summary>
    /// <param name="start">起点坐标。</param>
    /// <param name="goal">终点坐标。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的谓词。</param>
    /// <param name="path">接收路径结果（包含起点与终点）的调用方列表；每次调用开始时会先清空。</param>
    /// <param name="allowDiagonal">是否允许 8 方向对角移动。</param>
    /// <param name="preventCornerCutting">允许对角移动时，若相邻两个正交格任一不可通行则禁止斜穿。</param>
    /// <param name="getStepCost">
    ///     可选的单元代价倍率回调（返回进入目标格的整数倍率，必须 <c>&gt;= 1</c>）。
    ///     实际边代价为正交 <c>10 * cost</c>、对角 <c>14 * cost</c>；为 <see langword="null" /> 时视为 1。
    /// </param>
    /// <param name="maxEvaluatedNodes">最大允许评估节点数；为 0 表示不限制。</param>
    /// <param name="activeBounds">可选活动矩形范围；未指定时覆盖整张网格。</param>
    /// <returns>若找到合法路径则返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="isPassable" /> 或 <paramref name="path" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="maxEvaluatedNodes" /> 小于 0，或 <paramref name="getStepCost" /> 返回值小于 1 时抛出。
    /// </exception>
#pragma warning disable MA0016 // Concrete List<GridPoint> avoids interface dispatch and enables zero-allocation in-place Reverse().
    public bool TryFindPath(
        GridPoint start,
        GridPoint goal,
        Func<int, int, bool> isPassable,
        List<GridPoint> path,
        bool allowDiagonal = false,
        bool preventCornerCutting = true,
        Func<int, int, int>? getStepCost = null,
        int maxEvaluatedNodes = 0,
        GridRect? activeBounds = null)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        return TryFindPath(
            start,
            goal,
            InvokeAStarPassable,
            new AStarDelegates(isPassable, getStepCost),
            path,
            allowDiagonal,
            preventCornerCutting,
            getStepCost is null ? null : InvokeAStarStepCost,
            maxEvaluatedNodes,
            activeBounds);
    }

    /// <summary>
    ///     使用显式状态上下文查找最短路径并写入调用方列表，避免闭包分配。
    /// </summary>
    /// <typeparam name="TState">调用方上下文状态类型。</typeparam>
    /// <param name="start">起点坐标。</param>
    /// <param name="goal">终点坐标。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的无状态回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <param name="path">接收路径结果的调用方列表。</param>
    /// <param name="allowDiagonal">是否允许 8 方向对角移动。</param>
    /// <param name="preventCornerCutting">允许对角移动时是否禁止斜穿墙角。</param>
    /// <param name="getStepCost">可选的无状态单元代价倍率回调（返回值必须 <c>&gt;= 1</c>）。</param>
    /// <param name="maxEvaluatedNodes">最大允许评估节点数；为 0 表示不限制。</param>
    /// <param name="activeBounds">可选活动矩形范围；未指定时覆盖整张网格。</param>
    /// <returns>若找到合法路径则返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="isPassable" /> 或 <paramref name="path" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="maxEvaluatedNodes" /> 小于 0，或 <paramref name="getStepCost" /> 返回值小于 1 时抛出。
    /// </exception>
    public bool TryFindPath<TState>(
        GridPoint start,
        GridPoint goal,
        Func<int, int, TState, bool> isPassable,
        TState state,
        List<GridPoint> path,
        bool allowDiagonal = false,
        bool preventCornerCutting = true,
        Func<int, int, TState, int>? getStepCost = null,
        int maxEvaluatedNodes = 0,
        GridRect? activeBounds = null)
#pragma warning restore MA0016
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        ArgumentNullException.ThrowIfNull(path);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxEvaluatedNodes, 0);

        path.Clear();
        LastEvaluatedNodeCount = 0;

        if (!TryValidateEndpoints(start, goal, state, isPassable, activeBounds, out var bounds))
        {
            return false;
        }

        if (start == goal)
        {
            path.Add(start);
            return true;
        }

        if (!SearchCore(start, goal, state, isPassable, bounds, allowDiagonal, preventCornerCutting, getStepCost, maxEvaluatedNodes))
        {
            return false;
        }

        ReconstructPath(ToIndex(goal), path);
        return true;
    }

    /// <summary>
    ///     查找从 <paramref name="start" /> 到 <paramref name="goal" /> 的最短路径并写入调用方 <see cref="Span{T}" /> 缓冲区。
    ///     若路径长度超出 <paramref name="buffer" /> 容量，返回 <see langword="false" /> 并将 <paramref name="pathLength" /> 置为 0。
    /// </summary>
    /// <param name="start">起点坐标。</param>
    /// <param name="goal">终点坐标。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的谓词。</param>
    /// <param name="buffer">接收路径结果（包含起点与终点）的目标缓冲区。</param>
    /// <param name="pathLength">成功时输出写入的坐标数量；失败时为 0。</param>
    /// <param name="allowDiagonal">是否允许 8 方向对角移动。</param>
    /// <param name="preventCornerCutting">允许对角移动时，若相邻两个正交格任一不可通行则禁止斜穿。</param>
    /// <param name="getStepCost">可选的单元代价倍率回调（返回值必须 <c>&gt;= 1</c>）。</param>
    /// <param name="maxEvaluatedNodes">最大允许评估节点数；为 0 表示不限制。</param>
    /// <param name="activeBounds">可选活动矩形范围；未指定时覆盖整张网格。</param>
    /// <returns>若找到合法路径且缓冲区足以容纳则返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="isPassable" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="maxEvaluatedNodes" /> 小于 0，或 <paramref name="getStepCost" /> 返回值小于 1 时抛出。
    /// </exception>
    public bool TryFindPath(
        GridPoint start,
        GridPoint goal,
        Func<int, int, bool> isPassable,
        Span<GridPoint> buffer,
        out int pathLength,
        bool allowDiagonal = false,
        bool preventCornerCutting = true,
        Func<int, int, int>? getStepCost = null,
        int maxEvaluatedNodes = 0,
        GridRect? activeBounds = null)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        return TryFindPath(
            start,
            goal,
            InvokeAStarPassable,
            new AStarDelegates(isPassable, getStepCost),
            buffer,
            out pathLength,
            allowDiagonal,
            preventCornerCutting,
            getStepCost is null ? null : InvokeAStarStepCost,
            maxEvaluatedNodes,
            activeBounds);
    }

    /// <summary>
    ///     使用显式状态上下文查找最短路径并写入调用方 <see cref="Span{T}" /> 缓冲区，避免闭包分配。
    /// </summary>
    /// <typeparam name="TState">调用方上下文状态类型。</typeparam>
    /// <param name="start">起点坐标。</param>
    /// <param name="goal">终点坐标。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的无状态回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <param name="buffer">接收路径结果的目标缓冲区。</param>
    /// <param name="pathLength">成功时输出写入的坐标数量；失败时为 0。</param>
    /// <param name="allowDiagonal">是否允许 8 方向对角移动。</param>
    /// <param name="preventCornerCutting">允许对角移动时是否禁止斜穿墙角。</param>
    /// <param name="getStepCost">可选的无状态单元代价倍率回调（返回值必须 <c>&gt;= 1</c>）。</param>
    /// <param name="maxEvaluatedNodes">最大允许评估节点数；为 0 表示不限制。</param>
    /// <param name="activeBounds">可选活动矩形范围；未指定时覆盖整张网格。</param>
    /// <returns>若找到合法路径且缓冲区足以容纳则返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="isPassable" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="maxEvaluatedNodes" /> 小于 0，或 <paramref name="getStepCost" /> 返回值小于 1 时抛出。
    /// </exception>
    public bool TryFindPath<TState>(
        GridPoint start,
        GridPoint goal,
        Func<int, int, TState, bool> isPassable,
        TState state,
        Span<GridPoint> buffer,
        out int pathLength,
        bool allowDiagonal = false,
        bool preventCornerCutting = true,
        Func<int, int, TState, int>? getStepCost = null,
        int maxEvaluatedNodes = 0,
        GridRect? activeBounds = null)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxEvaluatedNodes, 0);

        pathLength = 0;
        LastEvaluatedNodeCount = 0;

        if (!TryValidateEndpoints(start, goal, state, isPassable, activeBounds, out var bounds))
        {
            return false;
        }

        if (start == goal)
        {
            if (buffer.IsEmpty)
            {
                return false;
            }

            buffer[0] = start;
            pathLength = 1;
            return true;
        }

        if (!SearchCore(start, goal, state, isPassable, bounds, allowDiagonal, preventCornerCutting, getStepCost, maxEvaluatedNodes))
        {
            return false;
        }

        return TryReconstructPath(ToIndex(goal), buffer, out pathLength);
    }

    /// <summary>
    ///     多目标 A* 寻路：查找从 <paramref name="start" /> 到 <paramref name="goals" /> 中任一可通行目标的最短路径并写入列表。
    /// </summary>
    /// <param name="start">起点坐标。</param>
    /// <param name="goals">候选终点集合（自动忽略越界或不可通行目标）。</param>
    /// <param name="isPassable">通行性谓词。</param>
    /// <param name="path">接收路径结果（包含起点与命中的最近终点）的列表。</param>
    /// <param name="allowDiagonal">是否允许 8 方向对角移动。</param>
    /// <param name="preventCornerCutting">是否禁止对角穿角。</param>
    /// <param name="getStepCost">可选单元代价倍率回调。</param>
    /// <param name="maxEvaluatedNodes">最大允许评估节点数；0 表示不限制。</param>
    /// <param name="activeBounds">可选活动矩形范围。</param>
    /// <returns>找到抵达任一目标的最短路径返回 <see langword="true" />。</returns>
#pragma warning disable MA0016
    public bool TryFindPathToAny(
        GridPoint start,
        ReadOnlySpan<GridPoint> goals,
        Func<int, int, bool> isPassable,
        List<GridPoint> path,
        bool allowDiagonal = false,
        bool preventCornerCutting = true,
        Func<int, int, int>? getStepCost = null,
        int maxEvaluatedNodes = 0,
        GridRect? activeBounds = null)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        return TryFindPathToAny(
            start,
            goals,
            InvokeAStarPassable,
            new AStarDelegates(isPassable, getStepCost),
            path,
            allowDiagonal,
            preventCornerCutting,
            getStepCost is null ? null : InvokeAStarStepCost,
            maxEvaluatedNodes,
            activeBounds);
    }

    /// <summary>
    ///     使用显式状态上下文执行多目标 A* 寻路并写入列表，避免闭包分配。
    /// </summary>
    /// <typeparam name="TState">透传给回调的状态上下文类型。</typeparam>
    /// <param name="start">起点坐标。</param>
    /// <param name="goals">候选目标集合（为空或全部越界/不可通行时返回 <see langword="false" />）。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的无状态回调。</param>
    /// <param name="state">透传给回调的状态上下文。</param>
    /// <param name="path">用于接收路径点序列（含起点与首个抵达的目标点）的输出列表；方法开始时会清空该列表。</param>
    /// <param name="allowDiagonal">是否允许八方向对角移动，默认 <see langword="false" />。</param>
    /// <param name="preventCornerCutting">启用对角移动时是否禁止擦墙角穿行，默认 <see langword="true" />。</param>
    /// <param name="getStepCost">可选地形代价倍率回调（返回正整数倍率，默认全格代价倍率为 1）。</param>
    /// <param name="maxEvaluatedNodes">最大允许展开节点数；<c>0</c> 表示不限制。</param>
    /// <param name="activeBounds">可选搜索边界矩形，超出边界的单元格视为不可通行。</param>
    /// <returns>成功找到抵达任一有效目标的最短路径时返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="isPassable" /> 或 <paramref name="path" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxEvaluatedNodes" /> 为负数或 <paramref name="getStepCost" /> 返回非正倍率时抛出。</exception>
    public bool TryFindPathToAny<TState>(
        GridPoint start,
        ReadOnlySpan<GridPoint> goals,
        Func<int, int, TState, bool> isPassable,
        TState state,
        List<GridPoint> path,
        bool allowDiagonal = false,
        bool preventCornerCutting = true,
        Func<int, int, TState, int>? getStepCost = null,
        int maxEvaluatedNodes = 0,
        GridRect? activeBounds = null)
#pragma warning restore MA0016
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        ArgumentNullException.ThrowIfNull(path);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxEvaluatedNodes, 0);

        path.Clear();
        LastEvaluatedNodeCount = 0;

        if (!TrySearchMultiGoal(
                start,
                goals,
                state,
                isPassable,
                allowDiagonal,
                preventCornerCutting,
                getStepCost,
                maxEvaluatedNodes,
                activeBounds,
                out var reachedGoalIdx))
        {
            return false;
        }

        ReconstructPath(reachedGoalIdx, path);
        return true;
    }

    /// <summary>
    ///     多目标 A* 寻路并将结果写入调用方 <see cref="Span{T}" /> 缓冲区。
    ///     当目标不可达或输出缓冲区容量不足以容纳整条路径时返回 <see langword="false" /> 并将 <paramref name="pathLength" /> 置为 <c>0</c>。
    /// </summary>
    /// <param name="start">起点坐标。</param>
    /// <param name="goals">候选目标集合（为空或全部越界/不可通行时返回 <see langword="false" />）。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的回调。</param>
    /// <param name="buffer">接收路径点序列的输出缓冲区；容量不足时返回 <see langword="false" /> 且 <paramref name="pathLength" /> 为 <c>0</c>。</param>
    /// <param name="pathLength">成功时输出写入的路径点数；失败或缓冲区不足时输出 <c>0</c>。</param>
    /// <param name="allowDiagonal">是否允许八方向对角移动，默认 <see langword="false" />。</param>
    /// <param name="preventCornerCutting">启用对角移动时是否禁止擦墙角穿行，默认 <see langword="true" />。</param>
    /// <param name="getStepCost">可选地形代价倍率回调（返回正整数倍率，默认全格代价倍率为 1）。</param>
    /// <param name="maxEvaluatedNodes">最大允许展开节点数；<c>0</c> 表示不限制。</param>
    /// <param name="activeBounds">可选搜索边界矩形，超出边界的单元格视为不可通行。</param>
    /// <returns>找到最短路径且完整写入 <paramref name="buffer" /> 时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="isPassable" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxEvaluatedNodes" /> 为负数或 <paramref name="getStepCost" /> 返回非正倍率时抛出。</exception>
    public bool TryFindPathToAny(
        GridPoint start,
        ReadOnlySpan<GridPoint> goals,
        Func<int, int, bool> isPassable,
        Span<GridPoint> buffer,
        out int pathLength,
        bool allowDiagonal = false,
        bool preventCornerCutting = true,
        Func<int, int, int>? getStepCost = null,
        int maxEvaluatedNodes = 0,
        GridRect? activeBounds = null)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        return TryFindPathToAny(
            start,
            goals,
            InvokeAStarPassable,
            new AStarDelegates(isPassable, getStepCost),
            buffer,
            out pathLength,
            allowDiagonal,
            preventCornerCutting,
            getStepCost is null ? null : InvokeAStarStepCost,
            maxEvaluatedNodes,
            activeBounds);
    }

    /// <summary>
    ///     使用显式状态上下文执行多目标 A* 寻路并写入 <see cref="Span{T}" /> 缓冲区，避免闭包分配。
    ///     当目标不可达或输出缓冲区容量不足以容纳整条路径时返回 <see langword="false" /> 并将 <paramref name="pathLength" /> 置为 <c>0</c>。
    /// </summary>
    /// <typeparam name="TState">透传给回调的状态上下文类型。</typeparam>
    /// <param name="start">起点坐标。</param>
    /// <param name="goals">候选目标集合（为空或全部越界/不可通行时返回 <see langword="false" />）。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的无状态回调。</param>
    /// <param name="state">透传给回调的状态上下文。</param>
    /// <param name="buffer">接收路径点序列的输出缓冲区；容量不足时返回 <see langword="false" /> 且 <paramref name="pathLength" /> 为 <c>0</c>。</param>
    /// <param name="pathLength">成功时输出写入的路径点数；失败或缓冲区不足时输出 <c>0</c>。</param>
    /// <param name="allowDiagonal">是否允许八方向对角移动，默认 <see langword="false" />。</param>
    /// <param name="preventCornerCutting">启用对角移动时是否禁止擦墙角穿行，默认 <see langword="true" />。</param>
    /// <param name="getStepCost">可选地形代价倍率回调（返回正整数倍率，默认全格代价倍率为 1）。</param>
    /// <param name="maxEvaluatedNodes">最大允许展开节点数；<c>0</c> 表示不限制。</param>
    /// <param name="activeBounds">可选搜索边界矩形，超出边界的单元格视为不可通行。</param>
    /// <returns>找到最短路径且完整写入 <paramref name="buffer" /> 时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="isPassable" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxEvaluatedNodes" /> 为负数或 <paramref name="getStepCost" /> 返回非正倍率时抛出。</exception>
    public bool TryFindPathToAny<TState>(
        GridPoint start,
        ReadOnlySpan<GridPoint> goals,
        Func<int, int, TState, bool> isPassable,
        TState state,
        Span<GridPoint> buffer,
        out int pathLength,
        bool allowDiagonal = false,
        bool preventCornerCutting = true,
        Func<int, int, TState, int>? getStepCost = null,
        int maxEvaluatedNodes = 0,
        GridRect? activeBounds = null)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxEvaluatedNodes, 0);

        pathLength = 0;
        LastEvaluatedNodeCount = 0;

        if (!TrySearchMultiGoal(
                start,
                goals,
                state,
                isPassable,
                allowDiagonal,
                preventCornerCutting,
                getStepCost,
                maxEvaluatedNodes,
                activeBounds,
                out var reachedGoalIdx))
        {
            return false;
        }

        return TryReconstructPath(reachedGoalIdx, buffer, out pathLength);
    }

    private bool TrySearchMultiGoal<TState>(
        GridPoint start,
        ReadOnlySpan<GridPoint> goals,
        TState state,
        Func<int, int, TState, bool> isPassable,
        bool allowDiagonal,
        bool preventCornerCutting,
        Func<int, int, TState, int>? getStepCost,
        int maxEvaluatedNodes,
        GridRect? activeBounds,
        out int reachedGoalIdx)
    {
        reachedGoalIdx = -1;
        var fullBounds = new GridRect(0, 0, Width, Height);
        var bounds = activeBounds.HasValue ? activeBounds.Value.Intersect(fullBounds) : fullBounds;
        if (bounds.IsEmpty || !bounds.Contains(start) || !isPassable(start.X, start.Y, state) || goals.IsEmpty)
        {
            return false;
        }

        var goalGen = NextGoalGeneration();
        var validGoalCount = CollectValidGoals(goals, bounds, state, isPassable, goalGen);
        if (validGoalCount == 0)
        {
            return false;
        }

        var startIdx = ToIndex(start);
        if (_goalGen[startIdx] == goalGen)
        {
            _parent[startIdx] = -1;
            reachedGoalIdx = startIdx;
            return true;
        }

        return SearchMultiGoalCore(
            start,
            startIdx,
            validGoalCount,
            goalGen,
            state,
            isPassable,
            bounds,
            allowDiagonal,
            preventCornerCutting,
            getStepCost,
            maxEvaluatedNodes,
            out reachedGoalIdx);
    }

    private int CollectValidGoals<TState>(
        ReadOnlySpan<GridPoint> goals,
        GridRect bounds,
        TState state,
        Func<int, int, TState, bool> isPassable,
        uint goalGen)
    {
        var count = 0;
        for (var i = 0; i < goals.Length; i++)
        {
            var g = goals[i];
            if (!bounds.Contains(g) || !isPassable(g.X, g.Y, state))
            {
                continue;
            }

            var idx = ToIndex(g);
            if (_goalGen[idx] == goalGen)
            {
                continue;
            }

            _goalGen[idx] = goalGen;
            if (count == _activeGoalsScratch.Length)
            {
                Array.Resize(ref _activeGoalsScratch, checked(_activeGoalsScratch.Length * 2));
            }

            _activeGoalsScratch[count++] = g;
        }

        return count;
    }

    private bool SearchMultiGoalCore<TState>(
        GridPoint start,
        int startIdx,
        int validGoalCount,
        uint goalGen,
        TState state,
        Func<int, int, TState, bool> isPassable,
        GridRect bounds,
        bool allowDiagonal,
        bool preventCornerCutting,
        Func<int, int, TState, int>? getStepCost,
        int maxEvaluatedNodes,
        out int reachedGoalIdx)
    {
        reachedGoalIdx = -1;
        var gen = NextGeneration();
        _heapCount = 0;
        var dirCount = allowDiagonal ? 8 : 4;

        _seenGen[startIdx] = gen;
        _gScore[startIdx] = 0;
        _parent[startIdx] = -1;
        HeapPush(ComputeMultiGoalHeuristic(start.X, start.Y, validGoalCount, allowDiagonal), startIdx);

        while (_heapCount > 0)
        {
            var current = HeapPop();
            if (_closedGen[current] == gen)
            {
                continue;
            }

            _closedGen[current] = gen;
            LastEvaluatedNodeCount++;
            if (_goalGen[current] == goalGen)
            {
                reachedGoalIdx = current;
                return true;
            }

            if (maxEvaluatedNodes > 0 && LastEvaluatedNodeCount >= maxEvaluatedNodes)
            {
                return false;
            }

            ExpandNeighborsMultiGoal(
                current,
                validGoalCount,
                state,
                isPassable,
                bounds,
                dirCount,
                allowDiagonal,
                preventCornerCutting,
                getStepCost,
                gen);
        }

        return false;
    }

    private void ExpandNeighborsMultiGoal<TState>(
        int current,
        int validGoalCount,
        TState state,
        Func<int, int, TState, bool> isPassable,
        GridRect bounds,
        int dirCount,
        bool allowDiagonal,
        bool preventCornerCutting,
        Func<int, int, TState, int>? getStepCost,
        uint gen)
    {
        var x = current % Width;
        var y = current / Width;
        var currentG = _gScore[current];
        var minX = bounds.X;
        var minY = bounds.Y;
        var boundsWidth = (uint)bounds.Width;
        var boundsHeight = (uint)bounds.Height;

        for (var dir = 0; dir < dirCount; dir++)
        {
            var dx = NeighborDx[dir];
            var dy = NeighborDy[dir];
            var nx = x + dx;
            var ny = y + dy;
            if ((uint)(nx - minX) >= boundsWidth || (uint)(ny - minY) >= boundsHeight)
            {
                continue;
            }

            var nIdx = (ny * Width) + nx;
            if (_closedGen[nIdx] == gen || !isPassable(nx, ny, state))
            {
                continue;
            }

            if (dir >= 4 && preventCornerCutting && (!isPassable(x + dx, y, state) || !isPassable(x, y + dy, state)))
            {
                continue;
            }

            var stepCost = ComputeStepCost(dir, nx, ny, state, getStepCost);
            var tentativeG = checked(currentG + stepCost);
            if (_seenGen[nIdx] == gen && tentativeG >= _gScore[nIdx])
            {
                continue;
            }

            _seenGen[nIdx] = gen;
            _gScore[nIdx] = tentativeG;
            _parent[nIdx] = current;

            var fScore = checked(tentativeG + ComputeMultiGoalHeuristic(nx, ny, validGoalCount, allowDiagonal));
            HeapPush(fScore, nIdx);
        }
    }

    private int ComputeMultiGoalHeuristic(int x, int y, int validGoalCount, bool allowDiagonal)
    {
        var best = int.MaxValue;
        for (var i = 0; i < validGoalCount; i++)
        {
            var g = _activeGoalsScratch[i];
            var h = ComputeHeuristic(x, y, g.X, g.Y, allowDiagonal);
            if (h < best)
            {
                best = h;
            }
        }

        return best;
    }

    private uint NextGoalGeneration()
    {
        var next = unchecked(_goalGeneration + 1);
        if (next == 0)
        {
            Array.Clear(_goalGen);
            next = 1;
        }

        _goalGeneration = next;
        return next;
    }

    private bool TryValidateEndpoints<TState>(
        GridPoint start,
        GridPoint goal,
        TState state,
        Func<int, int, TState, bool> isPassable,
        GridRect? activeBounds,
        out GridRect bounds)
    {
        var fullBounds = new GridRect(0, 0, Width, Height);
        bounds = activeBounds.HasValue ? activeBounds.Value.Intersect(fullBounds) : fullBounds;
        if (bounds.IsEmpty || !bounds.Contains(start) || !bounds.Contains(goal))
        {
            return false;
        }

        return isPassable(start.X, start.Y, state) && isPassable(goal.X, goal.Y, state);
    }

    private bool SearchCore<TState>(
        GridPoint start,
        GridPoint goal,
        TState state,
        Func<int, int, TState, bool> isPassable,
        GridRect bounds,
        bool allowDiagonal,
        bool preventCornerCutting,
        Func<int, int, TState, int>? getStepCost,
        int maxEvaluatedNodes)
    {
        var gen = NextGeneration();
        _heapCount = 0;

        var startIdx = ToIndex(start);
        var goalIdx = ToIndex(goal);
        var dirCount = allowDiagonal ? 8 : 4;

        _seenGen[startIdx] = gen;
        _gScore[startIdx] = 0;
        _parent[startIdx] = -1;
        HeapPush(ComputeHeuristic(start.X, start.Y, goal.X, goal.Y, allowDiagonal), startIdx);

        while (_heapCount > 0)
        {
            var current = HeapPop();
            if (_closedGen[current] == gen)
            {
                continue;
            }

            _closedGen[current] = gen;
            LastEvaluatedNodeCount++;
            if (current == goalIdx)
            {
                return true;
            }

            if (maxEvaluatedNodes > 0 && LastEvaluatedNodeCount >= maxEvaluatedNodes)
            {
                return false;
            }

            ExpandNeighbors(
                current,
                goal,
                state,
                isPassable,
                bounds,
                dirCount,
                allowDiagonal,
                preventCornerCutting,
                getStepCost,
                gen);
        }

        return false;
    }

    private void ExpandNeighbors<TState>(
        int current,
        GridPoint goal,
        TState state,
        Func<int, int, TState, bool> isPassable,
        GridRect bounds,
        int dirCount,
        bool allowDiagonal,
        bool preventCornerCutting,
        Func<int, int, TState, int>? getStepCost,
        uint gen)
    {
        var x = current % Width;
        var y = current / Width;
        var currentG = _gScore[current];
        var minX = bounds.X;
        var minY = bounds.Y;
        var boundsWidth = (uint)bounds.Width;
        var boundsHeight = (uint)bounds.Height;

        for (var dir = 0; dir < dirCount; dir++)
        {
            var dx = NeighborDx[dir];
            var dy = NeighborDy[dir];
            var nx = x + dx;
            var ny = y + dy;
            if ((uint)(nx - minX) >= boundsWidth || (uint)(ny - minY) >= boundsHeight)
            {
                continue;
            }

            var nIdx = (ny * Width) + nx;
            if (_closedGen[nIdx] == gen || !isPassable(nx, ny, state))
            {
                continue;
            }

            // 防穿角：对角移动前检查两侧正交邻格，避免实体穿过对角墙缝。
            if (dir >= 4 && preventCornerCutting && (!isPassable(x + dx, y, state) || !isPassable(x, y + dy, state)))
            {
                continue;
            }

            var stepCost = ComputeStepCost(dir, nx, ny, state, getStepCost);
            var tentativeG = checked(currentG + stepCost);
            if (_seenGen[nIdx] == gen && tentativeG >= _gScore[nIdx])
            {
                continue;
            }

            _seenGen[nIdx] = gen;
            _gScore[nIdx] = tentativeG;
            _parent[nIdx] = current;

            var fScore = checked(tentativeG + ComputeHeuristic(nx, ny, goal.X, goal.Y, allowDiagonal));
            HeapPush(fScore, nIdx);
        }
    }

    private static int ComputeStepCost<TState>(int dir, int nx, int ny, TState state, Func<int, int, TState, int>? getStepCost)
    {
        var baseCost = dir >= 4 ? DiagonalCost : StraightCost;
        if (getStepCost is null)
        {
            return baseCost;
        }

        var multiplier = getStepCost(nx, ny, state);
        if (multiplier < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(getStepCost),
                multiplier,
                "Step cost multiplier must be at least 1.");
        }

        return checked(baseCost * multiplier);
    }

    /// <summary>
    ///     封装非泛型 <c>TryFindPath</c> 调用方委托的值类型状态适配器，避免闭包分配。
    /// </summary>
    private readonly record struct AStarDelegates(Func<int, int, bool> IsPassable, Func<int, int, int>? GetStepCost);

    private void ReconstructPath(int goalIdx, List<GridPoint> path)
    {
        var current = goalIdx;
        while (current != -1)
        {
            path.Add(new GridPoint(current % Width, current / Width));
            current = _parent[current];
        }

        path.Reverse();
    }

    private bool TryReconstructPath(int goalIdx, Span<GridPoint> buffer, out int pathLength)
    {
        var length = 0;
        var current = goalIdx;
        while (current != -1)
        {
            length++;
            current = _parent[current];
        }

        if (length > buffer.Length)
        {
            pathLength = 0;
            return false;
        }

        current = goalIdx;
        for (var i = length - 1; i >= 0; i--)
        {
            buffer[i] = new GridPoint(current % Width, current / Width);
            current = _parent[current];
        }

        pathLength = length;
        return true;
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

    private int ToIndex(GridPoint point) => (point.Y * Width) + point.X;

    private static int ComputeHeuristic(int x, int y, int goalX, int goalY, bool allowDiagonal)
    {
        var dx = Math.Abs(x - goalX);
        var dy = Math.Abs(y - goalY);
        if (!allowDiagonal)
        {
            return checked(StraightCost * (dx + dy));
        }

        var minDelta = dx < dy ? dx : dy;
        return checked((StraightCost * (dx + dy)) + ((DiagonalCost - (2 * StraightCost)) * minDelta));
    }

    private void HeapPush(int fScore, int cellIndex)
    {
        if (_heapCount == _heap.Length)
        {
            Array.Resize(ref _heap, checked(_heap.Length * 2));
        }

        // 高 32 位存 fScore，低 32 位存单元索引；无符号整数比较即可保持最小堆序且零装箱。
        var entry = ((ulong)(uint)fScore << 32) | (uint)cellIndex;
        var child = _heapCount++;
        while (child > 0)
        {
            var parent = (child - 1) >> 1;
            var parentEntry = _heap[parent];
            if (parentEntry <= entry)
            {
                break;
            }

            _heap[child] = parentEntry;
            child = parent;
        }

        _heap[child] = entry;
    }

    private int HeapPop()
    {
        var result = (int)(_heap[0] & 0xFFFFFFFFUL);
        var last = _heap[--_heapCount];
        if (_heapCount == 0)
        {
            return result;
        }

        var parent = 0;
        var half = _heapCount >> 1;
        while (parent < half)
        {
            var left = (parent << 1) + 1;
            var smallest = left;
            var smallestEntry = _heap[left];

            var right = left + 1;
            if (right < _heapCount && _heap[right] < smallestEntry)
            {
                smallest = right;
                smallestEntry = _heap[right];
            }

            if (last <= smallestEntry)
            {
                break;
            }

            _heap[parent] = smallestEntry;
            parent = smallest;
        }

        _heap[parent] = last;
        return result;
    }
}
