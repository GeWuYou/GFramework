// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     可复用的正交网格流场工作区：支持多源 BFS 积分距离场计算、双线性平滑方向采样，
///     以及在障碍物移除后对开放区域的增量距离传播（<see cref="OpenRegion" />），避免每次寻路重复分配数组。
/// </summary>
public sealed class FlowFieldWorkspace
{
    /// <summary>表示不可达单元格的哨兵距离值。</summary>
    public const int UnreachableDistance = int.MaxValue;

    private static readonly int[] NeighborDx = [1, -1, 0, 0];
    private static readonly int[] NeighborDy = [0, 0, 1, -1];

    private readonly int[] _distances;
    private readonly int[] _queue;
    private int _queueHead;
    private int _queueTail;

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

    /// <summary>获取指定单元格到最近目标源的步数距离；越界或不可达返回 <see cref="UnreachableDistance" />。</summary>
    /// <param name="x">横坐标。</param>
    /// <param name="y">纵坐标。</param>
    /// <returns>步数距离或 <see cref="UnreachableDistance" />。</returns>
    public int GetDistance(int x, int y)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
        {
            return UnreachableDistance;
        }

        return _distances[(y * Width) + x];
    }

    /// <summary>获取指定单元格到最近目标源的步数距离。</summary>
    /// <param name="point">单元格坐标。</param>
    /// <returns>步数距离或 <see cref="UnreachableDistance" />。</returns>
    public int GetDistance(GridPoint point) => GetDistance(point.X, point.Y);

    /// <summary>
    ///     从一组目标源单元格全量重算多源正交 BFS 距离场。
    /// </summary>
    /// <param name="goals">目标源单元格列表（距离为 0）。</param>
    /// <param name="isPassable">判定单元格 <c>(x, y)</c> 是否可通行的谓词。</param>
    public void Compute(ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable)
    {
        ArgumentNullException.ThrowIfNull(isPassable);

        Array.Fill(_distances, UnreachableDistance);
        _queueHead = 0;
        _queueTail = 0;

        for (var i = 0; i < goals.Length; i++)
        {
            var goal = goals[i];
            if ((uint)goal.X >= (uint)Width || (uint)goal.Y >= (uint)Height)
            {
                continue;
            }

            if (!isPassable(goal.X, goal.Y))
            {
                continue;
            }

            var index = (goal.Y * Width) + goal.X;
            if (_distances[index] == 0)
            {
                continue;
            }

            _distances[index] = 0;
            _queue[_queueTail++] = index;
        }

        RunPropagation(isPassable);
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
        _queueHead = 0;
        _queueTail = 0;

        foreach (var goal in goals)
        {
            if ((uint)goal.X >= (uint)Width || (uint)goal.Y >= (uint)Height)
            {
                continue;
            }

            if (!isPassable(goal.X, goal.Y))
            {
                continue;
            }

            var index = (goal.Y * Width) + goal.X;
            if (_distances[index] == 0)
            {
                continue;
            }

            _distances[index] = 0;
            _queue[_queueTail++] = index;
        }

        RunPropagation(isPassable);
    }

    /// <summary>
    ///     当某个矩形区域内的障碍被移除、通行性单调放宽时，从该区域外围已有可达边界向内增量松弛距离场，
    ///     无需全图重算。
    /// </summary>
    /// <param name="openedRegion">新开放的矩形区域。</param>
    /// <param name="isPassable">最新的通行性谓词。</param>
    /// <returns>本次增量传播中被改善距离的单元格数量。</returns>
    public int OpenRegion(GridRect openedRegion, Func<int, int, bool> isPassable)
    {
        ArgumentNullException.ThrowIfNull(isPassable);
        var clipped = openedRegion.Intersect(new GridRect(0, 0, Width, Height));
        if (clipped.IsEmpty)
        {
            return 0;
        }

        _queueHead = 0;
        _queueTail = 0;

        // 收集紧邻开放区外围且已有有效距离的边界格作为松弛种子，按距离升序入队以保持最优松弛效率。
        var border = clipped.Inflate(1).Intersect(new GridRect(0, 0, Width, Height));
        var seeds = new List<(int Dist, int Index)>();
        for (var y = border.Y; y < border.Bottom; y++)
        {
            for (var x = border.X; x < border.Right; x++)
            {
                if (clipped.Contains(x, y))
                {
                    continue;
                }

                var idx = (y * Width) + x;
                var dist = _distances[idx];
                if (dist != UnreachableDistance)
                {
                    seeds.Add((dist, idx));
                }
            }
        }

        if (seeds.Count == 0)
        {
            return 0;
        }

        seeds.Sort(static (a, b) => a.Dist.CompareTo(b.Dist));
        for (var i = 0; i < seeds.Count; i++)
        {
            _queue[_queueTail++] = seeds[i].Index;
        }

        return RunRelaxation(isPassable);
    }

    /// <summary>
    ///     获取指定单元格指向最低距离邻居的离散单位方向向量；若不可达或已处于目标格返回 <c>(0, 0)</c>。
    /// </summary>
    /// <param name="x">横坐标。</param>
    /// <param name="y">纵坐标。</param>
    /// <returns>归一化方向分量 <c>(DirX, DirY)</c>。</returns>
    public (float DirX, float DirY) GetCellDirection(int x, int y)
    {
        var current = GetDistance(x, y);
        if (current is 0 or UnreachableDistance)
        {
            return (0f, 0f);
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

    private void RunPropagation(Func<int, int, bool> isPassable)
    {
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
                if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height)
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

    private int RunRelaxation(Func<int, int, bool> isPassable)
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

                _distances[nIdx] = nextDist;
                updated++;
                if (count < capacity)
                {
                    _queue[tail] = nIdx;
                    tail = (tail + 1) % capacity;
                    count++;
                }
            }
        }

        return updated;
    }
}
