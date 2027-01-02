// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using GFramework.Gameplay.Grid.Hpa;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     可复用的正交网格流场工作区：支持多源 BFS 与带权 Dial 积分距离场计算、活动矩形裁剪、
///     双线性平滑方向采样、可选向量场烘焙缓存，以及障碍物移除后对开放区域的增量距离传播
///     （<see cref="OpenRegion" /> / <see cref="OpenRegions" />），避免每次寻路重复分配数组。
/// </summary>
/// <remarks>
///     本类型不是线程安全的；并发场景下请为每个线程或工作单元分配独立实例。
/// </remarks>
public sealed partial class FlowFieldWorkspace
{
    /// <summary>表示不可达单元格的哨兵距离值。</summary>
    public const int UnreachableDistance = int.MaxValue;

    /// <summary>8 向邻域模式下的正交单步基础代价缩放值（与 <see cref="FlatAStarWorkspace.StraightCost" /> 对齐）。</summary>
    public const int StraightStepCost = 10;

    /// <summary>8 向邻域模式下的对角单步基础代价缩放值（与 <see cref="FlatAStarWorkspace.DiagonalCost" /> 对齐）。</summary>
    public const int DiagonalStepCost = 14;

    /// <summary>Dial 环形桶支持的最大单步代价上限。</summary>
    private const int MaxSupportedStepCost = 1_048_576;

    /// <summary>超过该阈值时切换至二叉堆 Dijkstra，避免超大步进代价下 Dial 环形桶空扫退化。</summary>
    private const int DialMaxStepCostThreshold = 4096;

    private static readonly int[] NeighborDx = [1, -1, 0, 0];
    private static readonly int[] NeighborDy = [0, 0, 1, -1];
    private static readonly Func<int, int, Func<int, int, bool>, bool> InvokePassable = static (x, y, fn) => fn(x, y);
    private static readonly Func<int, int, WeightedDelegates, bool> InvokeWeightedPassable = static (x, y, d) => d.IsPassable(x, y);
    private static readonly Func<int, int, WeightedDelegates, int> InvokeWeightedStepCost = static (x, y, d) => d.GetStepCost(x, y);

    private readonly int[] _distances;
    private readonly int[] _queue;
    private readonly ulong[] _seedBuffer;
    private readonly uint[] _seedVisited;
    private int _queueHead;
    private int _queueTail;
    private uint _seedGeneration;
    private GridRect _activeBounds;

    private int[]? _dialBucketHeads;
    private int[]? _dialCellBucket;
    private int[]? _dialNext;
    private int[]? _dialPrev;
    private int[]? _cellEntryCosts;
    private ulong[]? _dijkstraHeap;
    private bool _isWeightedField;
    private bool _isEightWayField;
    private bool _preventCornerCuttingField = true;

    private float[]? _bakedDirX;
    private float[]? _bakedDirY;
    private bool _hasBakedDirections;

    /// <summary>
    ///     为给定尺寸的二维网格分配默认 4 向正交邻域流场工作区。
    /// </summary>
    /// <param name="width">网格宽度（至少为 1）。</param>
    /// <param name="height">网格高度（至少为 1）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width" /> 或 <paramref name="height" /> 小于 1 时抛出。</exception>
    public FlowFieldWorkspace(int width, int height)
        : this(width, height, allowDiagonal: false, preventCornerCutting: true)
    {
    }

    /// <summary>
    ///     为给定尺寸的二维网格分配流场工作区，并指定默认邻域模式（4 向正交或 8 向含对角）与防穿角策略。
    /// </summary>
    /// <param name="width">网格宽度（至少为 1）。</param>
    /// <param name="height">网格高度（至少为 1）。</param>
    /// <param name="allowDiagonal">是否默认启用 8 向对角邻域传播（正交代价 10、对角代价 14）。</param>
    /// <param name="preventCornerCutting">启用 8 向模式时，若任一相邻正交格不可通行是否禁止对角斜穿（默认 <see langword="true" />）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width" /> 或 <paramref name="height" /> 小于 1 时抛出。</exception>
    public FlowFieldWorkspace(int width, int height, bool allowDiagonal, bool preventCornerCutting = true)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);

        Width = width;
        Height = height;
        AllowDiagonal = allowDiagonal;
        PreventCornerCutting = preventCornerCutting;
        _isEightWayField = allowDiagonal;
        _preventCornerCuttingField = preventCornerCutting;
        _activeBounds = new GridRect(0, 0, width, height);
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

    /// <summary>获取本工作区默认是否启用 8 向对角邻域传播。</summary>
    public bool AllowDiagonal
    {
        get;
    }

    /// <summary>获取本工作区在 8 向模式下默认是否启用防穿角检查。</summary>
    public bool PreventCornerCutting
    {
        get;
    }

    /// <summary>获取最近一次已计算的距离场是否采用 8 向对角邻域模式。</summary>
    public bool IsEightWay => _isEightWayField;

    /// <summary>获取按行优先排列（索引 <c>y * Width + x</c>）的只读距离场视图（不可达单元为 <see cref="UnreachableDistance" />）。</summary>
    public ReadOnlySpan<int> Distances => _distances;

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
        Compute(goals, InvokePassable, isPassable, activeBounds);
    }

    /// <summary>
    ///     使用显式状态上下文从一组目标源单元格全量重算多源正交 BFS 距离场，避免闭包分配。
    /// </summary>
    /// <typeparam name="TState">调用方上下文状态类型。</typeparam>
    /// <param name="goals">目标源单元格列表（距离为 0）。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的无状态回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <exception cref="ArgumentNullException"><paramref name="isPassable" /> 为空时抛出。</exception>
    public void Compute<TState>(ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, TState state)
    {
        Compute(goals, isPassable, state, new GridRect(0, 0, Width, Height));
    }

    /// <summary>
    ///     使用显式状态上下文在指定活动矩形边界内重算多源正交 BFS 距离场，避免闭包分配。
    /// </summary>
    /// <typeparam name="TState">调用方上下文状态类型。</typeparam>
    /// <param name="goals">目标源单元格列表（距离为 0）。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的无状态回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <param name="activeBounds">允许传播的活动矩形范围，将与网格边界求交。</param>
    /// <exception cref="ArgumentNullException"><paramref name="isPassable" /> 为空时抛出。</exception>
    public void Compute<TState>(
        ReadOnlySpan<GridPoint> goals,
        Func<int, int, TState, bool> isPassable,
        TState state,
        GridRect activeBounds)
    {
        ComputeCore(goals, isPassable, state, activeBounds, AllowDiagonal, PreventCornerCutting);
    }

    private void ComputeCore<TState>(
        ReadOnlySpan<GridPoint> goals,
        Func<int, int, TState, bool> isPassable,
        TState state,
        GridRect activeBounds,
        bool allowDiagonal,
        bool preventCornerCutting)
    {
        ArgumentNullException.ThrowIfNull(isPassable);

        Array.Fill(_distances, UnreachableDistance);
        InvalidateBakedDirections();
        _isWeightedField = false;
        _isEightWayField = allowDiagonal;
        _preventCornerCuttingField = preventCornerCutting;
        _queueHead = 0;
        _queueTail = 0;

        var clipped = activeBounds.Intersect(new GridRect(0, 0, Width, Height));
        _activeBounds = clipped;
        if (clipped.IsEmpty)
        {
            return;
        }

        if (allowDiagonal)
        {
            ComputeEightWayUnweightedWithDial(goals, clipped, state, isPassable, preventCornerCutting);
            return;
        }

        for (var i = 0; i < goals.Length; i++)
        {
            TryEnqueueGoal(goals[i], clipped, state, isPassable);
        }

        RunPropagation(state, isPassable, clipped);
    }

    /// <summary>
    ///     从目标源枚举全量重算多源距离场（遵守工作区默认 4/8 向邻域设置）。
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
        _isEightWayField = AllowDiagonal;
        _preventCornerCuttingField = PreventCornerCutting;
        _queueHead = 0;
        _queueTail = 0;

        var fullBounds = new GridRect(0, 0, Width, Height);
        _activeBounds = fullBounds;
        if (AllowDiagonal)
        {
            ComputeEightWayEnumerable(goals, fullBounds, isPassable, PreventCornerCutting);
            return;
        }

        foreach (var goal in goals)
        {
            TryEnqueueGoal(goal, fullBounds, isPassable, InvokePassable);
        }

        RunPropagation(isPassable, InvokePassable, fullBounds);
    }

    /// <summary>
    ///     使用 Dial 环形桶或二叉堆 Dijkstra 计算带正整数步进代价的多源正交最小剩余代价距离场（向目标反向传播）。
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
        ComputeWeighted(
            goals,
            InvokeWeightedPassable,
            InvokeWeightedStepCost,
            new WeightedDelegates(isPassable, getStepCost),
            maxStepCost,
            activeBounds);
    }

    /// <summary>
    ///     使用显式状态上下文计算带正整数步进代价的多源正交最小剩余代价距离场，避免闭包分配。
    /// </summary>
    /// <typeparam name="TState">调用方上下文状态类型。</typeparam>
    /// <param name="goals">目标源单元格列表（距离为 0）。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的无状态回调。</param>
    /// <param name="getStepCost">返回进入单元格 <c>(x, y)</c> 所需整数代价的无状态回调，返回值必须位于 <c>[1, maxStepCost]</c>。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <param name="maxStepCost">允许的最大单步代价（位于 <c>[1, 1048576]</c>，默认 31）。</param>
    /// <param name="activeBounds">可选活动矩形边界；未指定时覆盖整张网格。</param>
    /// <exception cref="ArgumentNullException"><paramref name="isPassable" /> 或 <paramref name="getStepCost" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="maxStepCost" /> 非法，或 <paramref name="getStepCost" /> 返回值超出 <c>[1, maxStepCost]</c> 时抛出。
    /// </exception>
    public void ComputeWeighted<TState>(
        ReadOnlySpan<GridPoint> goals,
        Func<int, int, TState, bool> isPassable,
        Func<int, int, TState, int> getStepCost,
        TState state,
        int maxStepCost = 31,
        GridRect? activeBounds = null)
    {
        ComputeWeightedCore(
            goals,
            isPassable,
            getStepCost,
            state,
            maxStepCost,
            activeBounds,
            AllowDiagonal,
            PreventCornerCutting);
    }

    private void ComputeWeightedCore<TState>(
        ReadOnlySpan<GridPoint> goals,
        Func<int, int, TState, bool> isPassable,
        Func<int, int, TState, int> getStepCost,
        TState state,
        int maxStepCost,
        GridRect? activeBounds,
        bool allowDiagonal,
        bool preventCornerCutting)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        ArgumentNullException.ThrowIfNull(getStepCost);
        if (maxStepCost < 1 || maxStepCost > MaxSupportedStepCost)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxStepCost),
                maxStepCost,
                string.Create(CultureInfo.InvariantCulture, $"maxStepCost must be between 1 and {MaxSupportedStepCost}."));
        }

        Array.Fill(_distances, UnreachableDistance);
        InvalidateBakedDirections();
        _isWeightedField = true;
        _isEightWayField = allowDiagonal;
        _preventCornerCuttingField = preventCornerCutting;

        var fullBounds = new GridRect(0, 0, Width, Height);
        var clipped = activeBounds.HasValue ? activeBounds.Value.Intersect(fullBounds) : fullBounds;
        _activeBounds = clipped;
        if (clipped.IsEmpty)
        {
            return;
        }

        if (allowDiagonal)
        {
            ComputeEightWayWeighted(goals, clipped, state, isPassable, getStepCost, maxStepCost, preventCornerCutting);
            return;
        }

        if (maxStepCost > DialMaxStepCostThreshold)
        {
            ComputeWeightedWithHeap(goals, clipped, state, isPassable, getStepCost, maxStepCost);
            return;
        }

        ComputeWeightedWithDial(goals, clipped, state, isPassable, getStepCost, maxStepCost);
    }

    /// <summary>
    ///     当某个矩形区域内的障碍被移除、通行性单调放宽时，从该区域外围已有可达边界向内增量松弛距离场，
    ///     无需全图重算。仅适用于通过 <see cref="Compute(ReadOnlySpan{GridPoint}, Func{int, int, bool})" />
    ///     等无权接口生成的距离场，并严格遵守最近一次计算的活动边界。
    ///     预热后稳态调用（配合非捕获委托）不产生托管堆分配。
    /// </summary>
    /// <param name="openedRegion">新开放的矩形区域。</param>
    /// <param name="isPassable">最新的通行性谓词。</param>
    /// <returns>本次增量传播中被改善距离的单元格数量。</returns>
    /// <exception cref="InvalidOperationException">当前距离场为加权流场时抛出。</exception>
    public int OpenRegion(GridRect openedRegion, Func<int, int, bool> isPassable)
    {
        return OpenRegions(MemoryMarshal.CreateReadOnlySpan(ref openedRegion, 1), isPassable);
    }

    /// <summary>
    ///     使用显式状态上下文对单个新开放矩形区域执行增量距离松弛，避免闭包分配。
    /// </summary>
    /// <typeparam name="TState">调用方上下文状态类型。</typeparam>
    /// <param name="openedRegion">新开放的矩形区域。</param>
    /// <param name="isPassable">最新的无状态通行性回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <returns>本次增量传播中被改善距离的单元格数量。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="isPassable" /> 为空时抛出。</exception>
    /// <exception cref="InvalidOperationException">当前距离场为加权流场时抛出。</exception>
    public int OpenRegion<TState>(GridRect openedRegion, Func<int, int, TState, bool> isPassable, TState state)
    {
        return OpenRegions(MemoryMarshal.CreateReadOnlySpan(ref openedRegion, 1), isPassable, state);
    }

    /// <summary>
    ///     批量处理多个新开放的矩形区域，通过代际去重合并重叠边界种子后一次性执行增量松弛。
    ///     仅适用于无权距离场，且严格遵守最近一次计算的活动边界。预热后稳态调用（配合非捕获委托）不产生托管堆分配。
    /// </summary>
    /// <param name="openedRegions">新开放的矩形区域列表。</param>
    /// <param name="isPassable">最新的通行性谓词。</param>
    /// <returns>本次增量传播中被改善距离的单元格数量。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="isPassable" /> 为空时抛出。</exception>
    /// <exception cref="InvalidOperationException">当前距离场为加权流场时抛出。</exception>
    public int OpenRegions(ReadOnlySpan<GridRect> openedRegions, Func<int, int, bool> isPassable)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        return OpenRegions(openedRegions, InvokePassable, isPassable);
    }

    /// <summary>
    ///     使用显式状态上下文批量处理多个新开放矩形区域的增量松弛，避免闭包分配。
    /// </summary>
    /// <typeparam name="TState">调用方上下文状态类型。</typeparam>
    /// <param name="openedRegions">新开放的矩形区域列表。</param>
    /// <param name="isPassable">最新的无状态通行性回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <returns>本次增量传播中被改善距离的单元格数量。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="isPassable" /> 为空时抛出。</exception>
    /// <exception cref="InvalidOperationException">当前距离场为加权流场时抛出。</exception>
    public int OpenRegions<TState>(ReadOnlySpan<GridRect> openedRegions, Func<int, int, TState, bool> isPassable, TState state)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        if (_isWeightedField)
        {
            throw new InvalidOperationException("OpenRegion/OpenRegions is only supported for unweighted flow fields.");
        }

        if (openedRegions.IsEmpty || _activeBounds.IsEmpty)
        {
            return 0;
        }

        var gen = NextSeedGeneration();
        var bounds = _activeBounds;
        var seedCount = 0;

        // 收集所有开放区域及其外扩一格边界内已可达的种子格，借助代际数组在 O(1) 内对重叠边界去重。
        for (var i = 0; i < openedRegions.Length; i++)
        {
            var clipped = openedRegions[i].Intersect(bounds);
            if (clipped.IsEmpty)
            {
                continue;
            }

            var border = clipped.Inflate(1).Intersect(bounds);
            seedCount = CollectRegionSeeds(border, gen, seedCount);
        }

        if (seedCount == 0)
        {
            return 0;
        }

        // 将 (dist, index) 打包为无符号 64 位整数排序，避免分配临时列表或比较器委托。
        Array.Sort(_seedBuffer, 0, seedCount);
        if (_isEightWayField)
        {
            return RunEightWayUnweightedRelaxation(state, isPassable, bounds, _preventCornerCuttingField, seedCount);
        }

        _queueHead = 0;
        _queueTail = seedCount;
        for (var i = 0; i < seedCount; i++)
        {
            _queue[i] = (int)(_seedBuffer[i] & 0xFFFFFFFFUL);
        }

        return RunRelaxation(state, isPassable, bounds, gen);
    }

    /// <summary>
    ///     对加权流场执行单个新开放区域的增量距离松弛（当障碍物移除或局部通行代价单调降低时无需全图重算）。
    /// </summary>
    /// <param name="openedRegion">新开放或代价降低的矩形区域。</param>
    /// <param name="isPassable">最新通行性谓词。</param>
    /// <param name="getStepCost">最新单元进入代价回调。</param>
    /// <param name="maxStepCost">允许的最大单步代价（位于 <c>[1, 1048576]</c>，默认 31）。</param>
    /// <returns>本次增量传播中被改善距离的单元格数量。</returns>
    /// <exception cref="InvalidOperationException">当前距离场为无权流场时抛出。</exception>
    public int OpenRegionWeighted(
        GridRect openedRegion,
        Func<int, int, bool> isPassable,
        Func<int, int, int> getStepCost,
        int maxStepCost = 31)
    {
        return OpenRegionsWeighted(MemoryMarshal.CreateReadOnlySpan(ref openedRegion, 1), isPassable, getStepCost, maxStepCost);
    }

    /// <summary>
    ///     对加权流场批量执行多个新开放区域的增量距离松弛，按边界可达种子通过最小堆精确松弛距离场。
    /// </summary>
    /// <param name="openedRegions">新开放或代价降低的矩形区域集合。</param>
    /// <param name="isPassable">最新通行性谓词。</param>
    /// <param name="getStepCost">最新单元进入代价回调。</param>
    /// <param name="maxStepCost">允许的最大单步代价（位于 <c>[1, 1048576]</c>，默认 31）。</param>
    /// <returns>本次增量传播中被改善距离的单元格数量。</returns>
    public int OpenRegionsWeighted(
        ReadOnlySpan<GridRect> openedRegions,
        Func<int, int, bool> isPassable,
        Func<int, int, int> getStepCost,
        int maxStepCost = 31)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        ArgumentNullException.ThrowIfNull(getStepCost);
        return OpenRegionsWeighted(
            openedRegions,
            InvokeWeightedPassable,
            InvokeWeightedStepCost,
            new WeightedDelegates(isPassable, getStepCost),
            maxStepCost);
    }

    /// <summary>
    ///     使用显式状态上下文对加权流场批量执行新开放区域的增量距离松弛，避免闭包分配。
    /// </summary>
    /// <typeparam name="TState">调用方上下文状态类型。</typeparam>
    /// <param name="openedRegions">新开放或代价降低的矩形区域集合。</param>
    /// <param name="isPassable">最新无状态通行性回调。</param>
    /// <param name="getStepCost">最新无状态进入代价回调。</param>
    /// <param name="state">透传给回调的状态上下文。</param>
    /// <param name="maxStepCost">允许的最大单步代价（位于 <c>[1, 1048576]</c>，默认 31）。</param>
    /// <returns>本次增量传播中被改善距离的单元格数量。</returns>
    public int OpenRegionsWeighted<TState>(
        ReadOnlySpan<GridRect> openedRegions,
        Func<int, int, TState, bool> isPassable,
        Func<int, int, TState, int> getStepCost,
        TState state,
        int maxStepCost = 31)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        ArgumentNullException.ThrowIfNull(getStepCost);
        if (!_isWeightedField)
        {
            throw new InvalidOperationException("OpenRegionWeighted/OpenRegionsWeighted is only supported for weighted flow fields.");
        }

        if (maxStepCost < 1 || maxStepCost > MaxSupportedStepCost)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxStepCost),
                maxStepCost,
                string.Create(CultureInfo.InvariantCulture, $"maxStepCost must be between 1 and {MaxSupportedStepCost}."));
        }

        if (openedRegions.IsEmpty || _activeBounds.IsEmpty)
        {
            return 0;
        }

        var gen = NextSeedGeneration();
        var bounds = _activeBounds;
        var seedCount = 0;
        for (var i = 0; i < openedRegions.Length; i++)
        {
            var clipped = openedRegions[i].Intersect(bounds);
            if (clipped.IsEmpty)
            {
                continue;
            }

            var border = clipped.Inflate(1).Intersect(bounds);
            seedCount = CollectRegionSeeds(border, gen, seedCount);
        }

        if (seedCount == 0)
        {
            return 0;
        }

        var heapCount = SeedWeightedRelaxationHeap(seedCount);
        return _isEightWayField
            ? RunEightWayWeightedRelaxation(bounds, state, isPassable, getStepCost, maxStepCost, _preventCornerCuttingField, heapCount)
            : RunWeightedRelaxation(bounds, state, isPassable, getStepCost, maxStepCost, heapCount);
    }

    private int SeedWeightedRelaxationHeap(int seedCount)
    {
        var total = _distances.Length;
        _cellEntryCosts ??= new int[total];
        _dijkstraHeap ??= new ulong[Math.Max(64, total)];
        var heapCount = 0;
        for (var i = 0; i < seedCount; i++)
        {
            var packed = _seedBuffer[i];
            HpaMinHeap.Push(ref _dijkstraHeap, ref heapCount, (int)(packed >> 32), (int)(packed & 0xFFFFFFFFUL));
        }

        return heapCount;
    }

    /// <summary>
    ///     为整张网格预计算并缓存离散单位方向向量，供后续 O(1) 查表访问。
    ///     向量缓存会在下次距离场重算或发生有效增量更新时自动失效。
    /// </summary>
    public void BakeDirections() => BakeDirections(useCenteredDifference: false);

    /// <summary>
    ///     为整张网格预计算并缓存单位方向向量；支持选择四邻最优离散方向或中心差分平滑梯度方向。
    /// </summary>
    /// <param name="useCenteredDifference">
    ///     为 <see langword="true" /> 时使用四邻中心差分平滑梯度（减少锯齿折线）；为 <see langword="false" /> 时使用离散四向梯度。
    /// </param>
    public void BakeDirections(bool useCenteredDifference)
    {
        var total = _distances.Length;
        _bakedDirX ??= new float[total];
        _bakedDirY ??= new float[total];

        // 必须先标记为未烘焙，确保计算过程中始终读取最新距离场而非旧缓存。
        _hasBakedDirections = false;
        BakeRegionCore(new GridRect(0, 0, Width, Height), useCenteredDifference);
        _hasBakedDirections = true;
    }

    /// <summary>
    ///     仅对指定矩形区域执行局部方向场烘焙更新，避免小范围地形变更后重算整张网格的方向缓存；
    ///     若尚未存在完整方向缓存，则先烘焙整张网格。
    /// </summary>
    /// <param name="region">需要刷新方向向量的矩形区域（将与网格边界求交）。</param>
    /// <param name="useCenteredDifference">是否使用中心差分平滑梯度。</param>
    public void BakeDirections(GridRect region, bool useCenteredDifference = false)
    {
        var fullBounds = new GridRect(0, 0, Width, Height);
        if (!_hasBakedDirections || _bakedDirX is null || _bakedDirY is null)
        {
            BakeDirections(useCenteredDifference);
            return;
        }

        var clipped = region.Intersect(fullBounds);
        if (clipped.IsEmpty)
        {
            return;
        }

        BakeRegionCore(clipped, useCenteredDifference);
    }

    private void BakeRegionCore(GridRect region, bool useCenteredDifference)
    {
        for (var y = region.Y; y < region.Bottom; y++)
        {
            var rowOffset = y * Width;
            for (var x = region.X; x < region.Right; x++)
            {
                var (dx, dy) = useCenteredDifference
                    ? ComputeCenteredDifferenceDirection(x, y)
                    : ComputeCellDirection(x, y);
                var idx = rowOffset + x;
                _bakedDirX![idx] = dx;
                _bakedDirY![idx] = dy;
            }
        }
    }

    private (float DirX, float DirY) ComputeCenteredDifferenceDirection(int x, int y)
    {
        var current = GetDistance(x, y);
        if (current is 0 or UnreachableDistance)
        {
            return (0f, 0f);
        }

        var currentIdx = (y * Width) + x;
        var weightedScale = _isEightWayField ? StraightStepCost : 1L;
        var wallFallback = _isWeightedField ? (long)current + (_cellEntryCosts![currentIdx] * weightedScale) : current;
        var leftPassable = TryGetEffectiveNeighborDistance(x - 1, y, out var left);
        var rightPassable = TryGetEffectiveNeighborDistance(x + 1, y, out var right);
        var upPassable = TryGetEffectiveNeighborDistance(x, y - 1, out var up);
        var downPassable = TryGetEffectiveNeighborDistance(x, y + 1, out var down);

        if (!leftPassable)
        {
            left = wallFallback;
        }

        if (!rightPassable)
        {
            right = wallFallback;
        }

        if (!upPassable)
        {
            up = wallFallback;
        }

        if (!downPassable)
        {
            down = wallFallback;
        }

        var gx = (float)(left - right);
        var gy = (float)(up - down);
        if ((gx > 0f && !rightPassable) || (gx < 0f && !leftPassable))
        {
            gx = 0f;
        }

        if ((gy > 0f && !downPassable) || (gy < 0f && !upPassable))
        {
            gy = 0f;
        }

        var lenSq = (gx * gx) + (gy * gy);
        if (lenSq <= 1e-6f)
        {
            return ComputeCellDirection(x, y);
        }

        var invLen = 1f / MathF.Sqrt(lenSq);
        return (gx * invLen, gy * invLen);
    }

    private bool TryGetEffectiveNeighborDistance(int nx, int ny, out long effectiveDistance)
    {
        if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height)
        {
            effectiveDistance = 0;
            return false;
        }

        var nIdx = (ny * Width) + nx;
        var nd = _distances[nIdx];
        if (nd == UnreachableDistance)
        {
            effectiveDistance = 0;
            return false;
        }

        var weightedScale = _isEightWayField ? StraightStepCost : 1L;
        effectiveDistance = _isWeightedField ? (_cellEntryCosts![nIdx] * weightedScale) + nd : nd;
        return true;
    }

    private int RunWeightedRelaxation<TState>(
        GridRect bounds,
        TState state,
        Func<int, int, TState, bool> isPassable,
        Func<int, int, TState, int> getStepCost,
        int maxStepCost,
        int heapCount)
    {
        var updated = 0;
        var minX = bounds.X;
        var minY = bounds.Y;
        var boundsWidth = (uint)bounds.Width;
        var boundsHeight = (uint)bounds.Height;

        while (heapCount > 0)
        {
            var poppedDist = (int)(_dijkstraHeap![0] >> 32);
            var index = HpaMinHeap.Pop(_dijkstraHeap, ref heapCount);
            if (poppedDist != _distances[index])
            {
                continue;
            }

            var x = index % Width;
            var y = index / Width;
            var previousEntryCost = _cellEntryCosts![index];
            var entryCost = ValidateAndStoreEntryCost(index, x, y, state, getStepCost, maxStepCost);
            if (entryCost != previousEntryCost)
            {
                InvalidateBakedDirections();
            }

            var nextDist = (long)poppedDist + entryCost;

            for (var dir = 0; dir < 4; dir++)
            {
                var nx = x + NeighborDx[dir];
                var ny = y + NeighborDy[dir];
                if ((uint)(nx - minX) >= boundsWidth || (uint)(ny - minY) >= boundsHeight)
                {
                    continue;
                }

                var nIdx = (ny * Width) + nx;
                if (nextDist >= _distances[nIdx] || !isPassable(nx, ny, state))
                {
                    continue;
                }

                if (updated == 0)
                {
                    InvalidateBakedDirections();
                }

                var distInt = (int)nextDist;
                _distances[nIdx] = distInt;
                updated++;
                HpaMinHeap.Push(ref _dijkstraHeap, ref heapCount, distInt, nIdx);
            }
        }

        return updated;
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

        if (_isEightWayField)
        {
            return ComputeEightWayCellDirection(x, y, current);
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

    private void TryEnqueueGoal<TState>(GridPoint goal, GridRect bounds, TState state, Func<int, int, TState, bool> isPassable)
    {
        if (!bounds.Contains(goal.X, goal.Y) || !isPassable(goal.X, goal.Y, state))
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

    private void RunPropagation<TState>(TState state, Func<int, int, TState, bool> isPassable, GridRect bounds)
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
                if (_distances[nIdx] != UnreachableDistance || !isPassable(nx, ny, state))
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

    private int RunRelaxation<TState>(TState state, Func<int, int, TState, bool> isPassable, GridRect bounds, uint inQueueGen)
    {
        var updated = 0;
        var capacity = _queue.Length;
        var count = _queueTail - _queueHead;
        var head = _queueHead;
        var tail = _queueTail % capacity;
        var minX = bounds.X;
        var minY = bounds.Y;
        var boundsWidth = (uint)bounds.Width;
        var boundsHeight = (uint)bounds.Height;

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
                if ((uint)(nx - minX) >= boundsWidth || (uint)(ny - minY) >= boundsHeight)
                {
                    continue;
                }

                var nIdx = (ny * Width) + nx;
                if (_distances[nIdx] <= nextDist || !isPassable(nx, ny, state))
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

    private void ComputeWeightedWithDial<TState>(
        ReadOnlySpan<GridPoint> goals,
        GridRect clipped,
        TState state,
        Func<int, int, TState, bool> isPassable,
        Func<int, int, TState, int> getStepCost,
        int maxStepCost)
    {
        var bucketCount = maxStepCost + 1;
        EnsureDialBuffers(bucketCount);

        var queuedCount = 0;
        for (var i = 0; i < goals.Length; i++)
        {
            var goal = goals[i];
            if (!clipped.Contains(goal.X, goal.Y) || !isPassable(goal.X, goal.Y, state))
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

        RunDialPropagation(clipped, state, isPassable, getStepCost, maxStepCost, bucketCount, queuedCount);
    }

    private void ComputeWeightedWithHeap<TState>(
        ReadOnlySpan<GridPoint> goals,
        GridRect clipped,
        TState state,
        Func<int, int, TState, bool> isPassable,
        Func<int, int, TState, int> getStepCost,
        int maxStepCost)
    {
        var total = _distances.Length;
        _cellEntryCosts ??= new int[total];
        _dijkstraHeap ??= new ulong[Math.Max(64, total)];
        var heapCount = 0;

        for (var i = 0; i < goals.Length; i++)
        {
            var goal = goals[i];
            if (!clipped.Contains(goal.X, goal.Y) || !isPassable(goal.X, goal.Y, state))
            {
                continue;
            }

            var index = (goal.Y * Width) + goal.X;
            if (_distances[index] == 0)
            {
                continue;
            }

            _distances[index] = 0;
            HpaMinHeap.Push(ref _dijkstraHeap, ref heapCount, 0, index);
        }

        RunHeapPropagation(clipped, state, isPassable, getStepCost, maxStepCost, heapCount);
    }

    private void RunHeapPropagation<TState>(
        GridRect bounds,
        TState state,
        Func<int, int, TState, bool> isPassable,
        Func<int, int, TState, int> getStepCost,
        int maxStepCost,
        int heapCount)
    {
        var minX = bounds.X;
        var minY = bounds.Y;
        var boundsWidth = (uint)bounds.Width;
        var boundsHeight = (uint)bounds.Height;

        while (heapCount > 0)
        {
            var poppedDist = (int)(_dijkstraHeap![0] >> 32);
            var index = HpaMinHeap.Pop(_dijkstraHeap, ref heapCount);
            if (poppedDist != _distances[index])
            {
                continue;
            }

            var x = index % Width;
            var y = index / Width;
            var entryCost = ValidateAndStoreEntryCost(index, x, y, state, getStepCost, maxStepCost);
            var nextDist = (long)poppedDist + entryCost;

            for (var dir = 0; dir < 4; dir++)
            {
                var nx = x + NeighborDx[dir];
                var ny = y + NeighborDy[dir];
                if ((uint)(nx - minX) >= boundsWidth || (uint)(ny - minY) >= boundsHeight)
                {
                    continue;
                }

                var nIdx = (ny * Width) + nx;
                if (nextDist >= _distances[nIdx] || !isPassable(nx, ny, state))
                {
                    continue;
                }

                var distInt = (int)nextDist;
                _distances[nIdx] = distInt;
                HpaMinHeap.Push(ref _dijkstraHeap, ref heapCount, distInt, nIdx);
            }
        }
    }

    private int ValidateAndStoreEntryCost<TState>(
        int index,
        int x,
        int y,
        TState state,
        Func<int, int, TState, int> getStepCost,
        int maxStepCost)
    {
        var entryCost = getStepCost(x, y, state);
        if (entryCost < 1 || entryCost > maxStepCost)
        {
            throw new ArgumentOutOfRangeException(
                nameof(getStepCost),
                entryCost,
                string.Create(CultureInfo.InvariantCulture, $"Step cost must be between 1 and {maxStepCost}."));
        }

        _cellEntryCosts![index] = entryCost;
        return entryCost;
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

    private void RunDialPropagation<TState>(
        GridRect bounds,
        TState state,
        Func<int, int, TState, bool> isPassable,
        Func<int, int, TState, int> getStepCost,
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
            var entryCost = ValidateAndStoreEntryCost(index, x, y, state, getStepCost, maxStepCost);
            // 先用 long 累加，避免边界格的候选距离在没有任何可改善邻格时误触 Int32 溢出。
            var nextDist = (long)_distances[index] + entryCost;
            queuedCount = RelaxDialNeighbors(x, y, nextDist, bounds, state, isPassable, bucketCount, queuedCount);
        }
    }

    private int RelaxDialNeighbors<TState>(
        int x,
        int y,
        long nextDist,
        GridRect bounds,
        TState state,
        Func<int, int, TState, bool> isPassable,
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
            if (nextDist >= _distances[nIdx] || !isPassable(nx, ny, state))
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

    /// <summary>
    ///     封装非泛型 <c>ComputeWeighted</c> 调用方委托的值类型状态适配器，避免闭包分配。
    /// </summary>
    private readonly record struct WeightedDelegates(Func<int, int, bool> IsPassable, Func<int, int, int> GetStepCost);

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
