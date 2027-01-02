// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Gameplay.Grid.Hpa;

namespace GFramework.Gameplay.Grid;

public sealed partial class FlowFieldWorkspace
{
    private const float InvSqrt2 = 0.7071067811865475f;
    private static readonly int[] EightWayDx = [1, -1, 0, 0, 1, 1, -1, -1];
    private static readonly int[] EightWayDy = [0, 0, 1, -1, 1, -1, 1, -1];

    /// <summary>
    ///     按指定邻域模式（4 向或 8 向）全量重算多源无权距离场。
    /// </summary>
    /// <param name="goals">目标源单元格列表（距离为 0）。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的谓词。</param>
    /// <param name="allowDiagonal">是否启用 8 向对角邻域传播（正交代价 10、对角代价 14）。</param>
    /// <param name="preventCornerCutting">启用 8 向模式时是否禁止斜穿障碍物拐角（默认 <see langword="true" />）。</param>
    public void Compute(
        ReadOnlySpan<GridPoint> goals,
        Func<int, int, bool> isPassable,
        bool allowDiagonal,
        bool preventCornerCutting = true)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        ComputeCore(
            goals,
            InvokePassable,
            isPassable,
            new GridRect(0, 0, Width, Height),
            allowDiagonal,
            preventCornerCutting);
    }

    /// <summary>
    ///     在指定活动矩形边界内按指定邻域模式（4 向或 8 向）重算多源无权距离场。
    /// </summary>
    /// <param name="goals">目标源单元格列表（距离为 0）。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的谓词。</param>
    /// <param name="activeBounds">允许传播的活动矩形范围，将与网格边界求交。</param>
    /// <param name="allowDiagonal">是否启用 8 向对角邻域传播（正交代价 10、对角代价 14）。</param>
    /// <param name="preventCornerCutting">启用 8 向模式时是否禁止斜穿障碍物拐角（默认 <see langword="true" />）。</param>
    public void Compute(
        ReadOnlySpan<GridPoint> goals,
        Func<int, int, bool> isPassable,
        GridRect activeBounds,
        bool allowDiagonal,
        bool preventCornerCutting = true)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        ComputeCore(goals, InvokePassable, isPassable, activeBounds, allowDiagonal, preventCornerCutting);
    }

    /// <summary>
    ///     使用显式状态上下文按指定邻域模式（4 向或 8 向）重算多源无权距离场，避免闭包分配。
    /// </summary>
    /// <typeparam name="TState">调用方上下文状态类型。</typeparam>
    /// <param name="goals">目标源单元格列表（距离为 0）。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的无状态回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <param name="allowDiagonal">是否启用 8 向对角邻域传播（正交代价 10、对角代价 14）。</param>
    /// <param name="preventCornerCutting">启用 8 向模式时是否禁止斜穿障碍物拐角（默认 <see langword="true" />）。</param>
    public void Compute<TState>(
        ReadOnlySpan<GridPoint> goals,
        Func<int, int, TState, bool> isPassable,
        TState state,
        bool allowDiagonal,
        bool preventCornerCutting = true)
    {
        ComputeCore(
            goals,
            isPassable,
            state,
            new GridRect(0, 0, Width, Height),
            allowDiagonal,
            preventCornerCutting);
    }

    /// <summary>
    ///     使用显式状态上下文在指定活动矩形边界内按指定邻域模式（4 向或 8 向）重算多源无权距离场。
    /// </summary>
    /// <typeparam name="TState">调用方上下文状态类型。</typeparam>
    /// <param name="goals">目标源单元格列表（距离为 0）。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的无状态回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <param name="activeBounds">允许传播的活动矩形范围，将与网格边界求交。</param>
    /// <param name="allowDiagonal">是否启用 8 向对角邻域传播（正交代价 10、对角代价 14）。</param>
    /// <param name="preventCornerCutting">启用 8 向模式时是否禁止斜穿障碍物拐角（默认 <see langword="true" />）。</param>
    public void Compute<TState>(
        ReadOnlySpan<GridPoint> goals,
        Func<int, int, TState, bool> isPassable,
        TState state,
        GridRect activeBounds,
        bool allowDiagonal,
        bool preventCornerCutting = true)
    {
        ComputeCore(goals, isPassable, state, activeBounds, allowDiagonal, preventCornerCutting);
    }

    /// <summary>
    ///     按指定邻域模式（4 向或 8 向）计算带正整数步进代价的多源最小剩余代价距离场。
    ///     在 8 向模式下，进入正交格代价为 <c>cost * 10</c>，进入对角格代价为 <c>cost * 14</c>。
    /// </summary>
    /// <param name="goals">目标源单元格列表（距离为 0）。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的谓词。</param>
    /// <param name="getStepCost">返回进入单元格 <c>(x, y)</c> 所需整数代价的回调，返回值位于 <c>[1, maxStepCost]</c>。</param>
    /// <param name="allowDiagonal">是否启用 8 向对角邻域传播。</param>
    /// <param name="preventCornerCutting">启用 8 向模式时是否禁止斜穿障碍物拐角（默认 <see langword="true" />）。</param>
    /// <param name="maxStepCost">允许的最大单步代价（位于 <c>[1, 1048576]</c>，默认 31）。</param>
    /// <param name="activeBounds">可选活动矩形边界；未指定时覆盖整张网格。</param>
    public void ComputeWeighted(
        ReadOnlySpan<GridPoint> goals,
        Func<int, int, bool> isPassable,
        Func<int, int, int> getStepCost,
        bool allowDiagonal,
        bool preventCornerCutting = true,
        int maxStepCost = 31,
        GridRect? activeBounds = null)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        ArgumentNullException.ThrowIfNull(getStepCost);
        ComputeWeightedCore(
            goals,
            InvokeWeightedPassable,
            InvokeWeightedStepCost,
            new WeightedDelegates(isPassable, getStepCost),
            maxStepCost,
            activeBounds,
            allowDiagonal,
            preventCornerCutting);
    }

    /// <summary>
    ///     使用显式状态上下文按指定邻域模式（4 向或 8 向）计算带正整数步进代价的多源最小剩余代价距离场。
    /// </summary>
    /// <typeparam name="TState">调用方上下文状态类型。</typeparam>
    /// <param name="goals">目标源单元格列表（距离为 0）。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的无状态回调。</param>
    /// <param name="getStepCost">返回进入单元格 <c>(x, y)</c> 所需整数代价的无状态回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <param name="allowDiagonal">是否启用 8 向对角邻域传播。</param>
    /// <param name="preventCornerCutting">启用 8 向模式时是否禁止斜穿障碍物拐角（默认 <see langword="true" />）。</param>
    /// <param name="maxStepCost">允许的最大单步代价（位于 <c>[1, 1048576]</c>，默认 31）。</param>
    /// <param name="activeBounds">可选活动矩形边界；未指定时覆盖整张网格。</param>
    public void ComputeWeighted<TState>(
        ReadOnlySpan<GridPoint> goals,
        Func<int, int, TState, bool> isPassable,
        Func<int, int, TState, int> getStepCost,
        TState state,
        bool allowDiagonal,
        bool preventCornerCutting = true,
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
            allowDiagonal,
            preventCornerCutting);
    }

    private void ComputeEightWayUnweightedWithDial<TState>(
        ReadOnlySpan<GridPoint> goals,
        GridRect clipped,
        TState state,
        Func<int, int, TState, bool> isPassable,
        bool preventCornerCutting)
    {
        const int bucketCount = DiagonalStepCost + 1;
        EnsureDialBuffers(bucketCount);

        var queuedCount = 0;
        for (var i = 0; i < goals.Length; i++)
        {
            queuedCount += TryPushDialGoal(goals[i], clipped, state, isPassable, bucketCount);
        }

        RunEightWayUnweightedDialPropagation(clipped, state, isPassable, preventCornerCutting, bucketCount, queuedCount);
    }

    private void ComputeEightWayEnumerable(
        IEnumerable<GridPoint> goals,
        GridRect fullBounds,
        Func<int, int, bool> isPassable,
        bool preventCornerCutting)
    {
        const int bucketCount = DiagonalStepCost + 1;
        EnsureDialBuffers(bucketCount);

        var queuedCount = 0;
        foreach (var goal in goals)
        {
            queuedCount += TryPushDialGoal(goal, fullBounds, isPassable, InvokePassable, bucketCount);
        }

        RunEightWayUnweightedDialPropagation(
            fullBounds,
            isPassable,
            InvokePassable,
            preventCornerCutting,
            bucketCount,
            queuedCount);
    }

    private int TryPushDialGoal<TState>(
        GridPoint goal,
        GridRect bounds,
        TState state,
        Func<int, int, TState, bool> isPassable,
        int bucketCount)
    {
        if (!bounds.Contains(goal.X, goal.Y) || !isPassable(goal.X, goal.Y, state))
        {
            return 0;
        }

        var index = (goal.Y * Width) + goal.X;
        if (_distances[index] == 0)
        {
            return 0;
        }

        _distances[index] = 0;
        DialPush(index, 0, bucketCount);
        return 1;
    }

    private void RunEightWayUnweightedDialPropagation<TState>(
        GridRect bounds,
        TState state,
        Func<int, int, TState, bool> isPassable,
        bool preventCornerCutting,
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
            queuedCount = RelaxEightWayDialNeighbors(
                x,
                y,
                _distances[index],
                entryCost: 1,
                bounds,
                state,
                isPassable,
                preventCornerCutting,
                bucketCount,
                queuedCount);
        }
    }

    private void ComputeEightWayWeighted<TState>(
        ReadOnlySpan<GridPoint> goals,
        GridRect clipped,
        TState state,
        Func<int, int, TState, bool> isPassable,
        Func<int, int, TState, int> getStepCost,
        int maxStepCost,
        bool preventCornerCutting)
    {
        var maxEdgeCost = (long)maxStepCost * DiagonalStepCost;
        if (maxEdgeCost > DialMaxStepCostThreshold)
        {
            ComputeEightWayWeightedWithHeap(goals, clipped, state, isPassable, getStepCost, maxStepCost, preventCornerCutting);
            return;
        }

        var bucketCount = (int)maxEdgeCost + 1;
        EnsureDialBuffers(bucketCount);

        var queuedCount = 0;
        for (var i = 0; i < goals.Length; i++)
        {
            queuedCount += TryPushDialGoal(goals[i], clipped, state, isPassable, bucketCount);
        }

        RunEightWayWeightedDialPropagation(
            clipped,
            state,
            isPassable,
            getStepCost,
            maxStepCost,
            preventCornerCutting,
            bucketCount,
            queuedCount);
    }

    private void RunEightWayWeightedDialPropagation<TState>(
        GridRect bounds,
        TState state,
        Func<int, int, TState, bool> isPassable,
        Func<int, int, TState, int> getStepCost,
        int maxStepCost,
        bool preventCornerCutting,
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
            var entryCost = ValidateAndStoreEntryCost(index, x, y, state, getStepCost, maxStepCost);
            queuedCount = RelaxEightWayDialNeighbors(
                x,
                y,
                _distances[index],
                entryCost,
                bounds,
                state,
                isPassable,
                preventCornerCutting,
                bucketCount,
                queuedCount);
        }
    }

    private int RelaxEightWayDialNeighbors<TState>(
        int x,
        int y,
        int baseDistance,
        int entryCost,
        GridRect bounds,
        TState state,
        Func<int, int, TState, bool> isPassable,
        bool preventCornerCutting,
        int bucketCount,
        int queuedCount)
    {
        var minX = bounds.X;
        var minY = bounds.Y;
        var boundsWidth = (uint)bounds.Width;
        var boundsHeight = (uint)bounds.Height;

        for (var dir = 0; dir < 8; dir++)
        {
            var dx = EightWayDx[dir];
            var dy = EightWayDy[dir];
            var nx = x + dx;
            var ny = y + dy;
            if ((uint)(nx - minX) >= boundsWidth || (uint)(ny - minY) >= boundsHeight)
            {
                continue;
            }

            var stepScale = dir < 4 ? StraightStepCost : DiagonalStepCost;
            var nextDist = (long)baseDistance + ((long)entryCost * stepScale);
            var nIdx = (ny * Width) + nx;
            if (nextDist >= _distances[nIdx] || !isPassable(nx, ny, state))
            {
                continue;
            }

            if (dir >= 4 && preventCornerCutting && !CanTraverseDiagonal(x, y, dx, dy, bounds, state, isPassable))
            {
                continue;
            }

            if (_dialCellBucket![nIdx] != -1)
            {
                DialRemove(nIdx);
                queuedCount--;
            }

            var distInt = (int)nextDist;
            _distances[nIdx] = distInt;
            DialPush(nIdx, distInt, bucketCount);
            queuedCount++;
        }

        return queuedCount;
    }

    private void ComputeEightWayWeightedWithHeap<TState>(
        ReadOnlySpan<GridPoint> goals,
        GridRect clipped,
        TState state,
        Func<int, int, TState, bool> isPassable,
        Func<int, int, TState, int> getStepCost,
        int maxStepCost,
        bool preventCornerCutting)
    {
        var total = _distances.Length;
        _cellEntryCosts ??= new int[total];
        var heap = _dijkstraHeap ??= new ulong[Math.Max(64, total)];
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
            HpaMinHeap.Push(ref heap, ref heapCount, 0, index);
        }

        _dijkstraHeap = heap;
        RunEightWayHeapPropagation(clipped, state, isPassable, getStepCost, maxStepCost, preventCornerCutting, heapCount);
    }

    private void RunEightWayHeapPropagation<TState>(
        GridRect bounds,
        TState state,
        Func<int, int, TState, bool> isPassable,
        Func<int, int, TState, int> getStepCost,
        int maxStepCost,
        bool preventCornerCutting,
        int heapCount)
    {
        var heap = _dijkstraHeap!;
        try
        {
            while (heapCount > 0)
            {
                var poppedDist = (int)(heap[0] >> 32);
                var index = HpaMinHeap.Pop(heap, ref heapCount);
                if (poppedDist != _distances[index])
                {
                    continue;
                }

                var x = index % Width;
                var y = index / Width;
                var entryCost = ValidateAndStoreEntryCost(index, x, y, state, getStepCost, maxStepCost);
                _ = RelaxEightWayHeapNeighbors(
                    x,
                    y,
                    poppedDist,
                    entryCost,
                    bounds,
                    state,
                    isPassable,
                    preventCornerCutting,
                    invalidateOnFirstUpdate: false,
                    ref heap,
                    ref heapCount);
            }
        }
        finally
        {
            _dijkstraHeap = heap;
        }
    }

    private int RunEightWayUnweightedRelaxation<TState>(
        TState state,
        Func<int, int, TState, bool> isPassable,
        GridRect bounds,
        bool preventCornerCutting,
        int seedCount)
    {
        var total = _distances.Length;
        var heap = _dijkstraHeap ??= new ulong[Math.Max(64, total)];
        var heapCount = 0;
        var updated = 0;
        try
        {
            for (var i = 0; i < seedCount; i++)
            {
                var packed = _seedBuffer[i];
                HpaMinHeap.Push(ref heap, ref heapCount, (int)(packed >> 32), (int)(packed & 0xFFFFFFFFUL));
            }

            while (heapCount > 0)
            {
                var poppedDist = (int)(heap[0] >> 32);
                var index = HpaMinHeap.Pop(heap, ref heapCount);
                if (poppedDist != _distances[index])
                {
                    continue;
                }

                updated += RelaxEightWayHeapNeighbors(
                    index % Width,
                    index / Width,
                    poppedDist,
                    entryCost: 1,
                    bounds,
                    state,
                    isPassable,
                    preventCornerCutting,
                    invalidateOnFirstUpdate: updated == 0,
                    ref heap,
                    ref heapCount);
            }

            return updated;
        }
        finally
        {
            _dijkstraHeap = heap;
        }
    }

    private int RunEightWayWeightedRelaxation<TState>(
        GridRect bounds,
        TState state,
        Func<int, int, TState, bool> isPassable,
        Func<int, int, TState, int> getStepCost,
        int maxStepCost,
        bool preventCornerCutting,
        int heapCount)
    {
        var heap = _dijkstraHeap!;
        var updated = 0;
        try
        {
            while (heapCount > 0)
            {
                var poppedDist = (int)(heap[0] >> 32);
                var index = HpaMinHeap.Pop(heap, ref heapCount);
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

                updated += RelaxEightWayHeapNeighbors(
                    x,
                    y,
                    poppedDist,
                    entryCost,
                    bounds,
                    state,
                    isPassable,
                    preventCornerCutting,
                    invalidateOnFirstUpdate: updated == 0,
                    ref heap,
                    ref heapCount);
            }

            return updated;
        }
        finally
        {
            _dijkstraHeap = heap;
        }
    }

    private int RelaxEightWayHeapNeighbors<TState>(
        int x,
        int y,
        int baseDistance,
        int entryCost,
        GridRect bounds,
        TState state,
        Func<int, int, TState, bool> isPassable,
        bool preventCornerCutting,
        bool invalidateOnFirstUpdate,
        ref ulong[] heap,
        ref int heapCount)
    {
        var minX = bounds.X;
        var minY = bounds.Y;
        var boundsWidth = (uint)bounds.Width;
        var boundsHeight = (uint)bounds.Height;
        var updated = 0;

        for (var dir = 0; dir < 8; dir++)
        {
            var dx = EightWayDx[dir];
            var dy = EightWayDy[dir];
            var nx = x + dx;
            var ny = y + dy;
            if ((uint)(nx - minX) >= boundsWidth || (uint)(ny - minY) >= boundsHeight)
            {
                continue;
            }

            var stepScale = dir < 4 ? StraightStepCost : DiagonalStepCost;
            var nextDist = (long)baseDistance + ((long)entryCost * stepScale);
            var nIdx = (ny * Width) + nx;
            if (nextDist >= _distances[nIdx] || !isPassable(nx, ny, state))
            {
                continue;
            }

            if (dir >= 4 && preventCornerCutting && !CanTraverseDiagonal(x, y, dx, dy, bounds, state, isPassable))
            {
                continue;
            }

            if (invalidateOnFirstUpdate && updated == 0)
            {
                InvalidateBakedDirections();
            }

            var distInt = (int)nextDist;
            _distances[nIdx] = distInt;
            updated++;
            HpaMinHeap.Push(ref heap, ref heapCount, distInt, nIdx);
        }

        return updated;
    }

    private static bool CanTraverseDiagonal<TState>(
        int x,
        int y,
        int dx,
        int dy,
        GridRect bounds,
        TState state,
        Func<int, int, TState, bool> isPassable)
    {
        var ax = x + dx;
        var by = y + dy;
        return bounds.Contains(ax, y) &&
            bounds.Contains(x, by) &&
            isPassable(ax, y, state) &&
            isPassable(x, by, state);
    }

    private (float DirX, float DirY) ComputeEightWayCellDirection(int x, int y, int current)
    {
        var bestCost = long.MaxValue;
        var bestDx = 0;
        var bestDy = 0;

        for (var dir = 0; dir < 8; dir++)
        {
            var dx = EightWayDx[dir];
            var dy = EightWayDy[dir];
            var nx = x + dx;
            var ny = y + dy;
            if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height)
            {
                continue;
            }

            var nIdx = (ny * Width) + nx;
            var nd = _distances[nIdx];
            if (nd == UnreachableDistance || (!_isWeightedField && nd >= current))
            {
                continue;
            }

            if (dir >= 4 && _preventCornerCuttingField &&
                (GetDistance(x + dx, y) == UnreachableDistance || GetDistance(x, y + dy) == UnreachableDistance))
            {
                continue;
            }

            var stepScale = dir < 4 ? StraightStepCost : DiagonalStepCost;
            var totalCost = _isWeightedField
                ? ((long)_cellEntryCosts![nIdx] * stepScale) + nd
                : (long)stepScale + nd;

            if (totalCost < bestCost)
            {
                bestCost = totalCost;
                bestDx = dx;
                bestDy = dy;
            }
        }

        if (bestDx != 0 && bestDy != 0)
        {
            return (bestDx * InvSqrt2, bestDy * InvSqrt2);
        }

        return (bestDx, bestDy);
    }
}
