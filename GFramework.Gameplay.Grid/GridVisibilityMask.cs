// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     可复用的三态网格视野/迷雾遮罩（<see cref="VisibilityCellState.Unexplored" /> /
///     <see cref="VisibilityCellState.Explored" /> / <see cref="VisibilityCellState.Visible" />），
///     使用单帧代际标记实现 <c>O(1)</c> 帧切换降级（无需每帧全图扫描将 Visible 降为 Explored）。
/// </summary>
public sealed class GridVisibilityMask
{
    private readonly uint[] _visibleGen;
    private readonly bool[] _explored;
    private uint _generation = 1;

    /// <summary>
    ///     创建指定尺寸的三态视野遮罩。
    /// </summary>
    /// <param name="width">网格宽度（至少为 1）。</param>
    /// <param name="height">网格高度（至少为 1）。</param>
    public GridVisibilityMask(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);

        Width = width;
        Height = height;
        var total = checked(width * height);
        _visibleGen = new uint[total];
        _explored = new bool[total];
    }

    /// <summary>获取遮罩宽度。</summary>
    public int Width
    {
        get;
    }

    /// <summary>获取遮罩高度。</summary>
    public int Height
    {
        get;
    }

    /// <summary>获取遮罩矩形边界。</summary>
    public GridRect Bounds => new(0, 0, Width, Height);

    /// <summary>开启新一帧视野计算：将上一帧所有 <see cref="VisibilityCellState.Visible" /> 格以 <c>O(1)</c> 语义降级为 <see cref="VisibilityCellState.Explored" />。</summary>
    public void BeginFrame()
    {
        var next = unchecked(_generation + 1);
        if (next == 0)
        {
            Array.Clear(_visibleGen);
            next = 1;
        }

        _generation = next;
    }

    /// <summary>标记单个坐标在当前帧可见（并永久记录为已探索）。</summary>
    /// <param name="x">横坐标。</param>
    /// <param name="y">纵坐标。</param>
    public void MarkVisible(int x, int y)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
        {
            return;
        }

        var idx = (y * Width) + x;
        _visibleGen[idx] = _generation;
        _explored[idx] = true;
    }

    /// <summary>基于遮挡谓词投射阴影视野，将可见格标记为 <see cref="VisibilityCellState.Visible" />。</summary>
    /// <param name="origin">观察者坐标。</param>
    /// <param name="radius">视野半径。</param>
    /// <param name="isOpaque">遮挡谓词。</param>
    public void RevealFieldOfView(GridPoint origin, int radius, Func<int, int, bool> isOpaque)
    {
        GridLineOfSight.ComputeFieldOfView(origin, radius, Bounds, isOpaque, MarkVisible);
    }

    /// <summary>直接揭示以 <paramref name="origin" /> 为圆心的无遮挡欧氏圆盘区域。</summary>
    /// <param name="origin">圆心坐标。</param>
    /// <param name="radius">视野半径。</param>
    public void RevealCircle(GridPoint origin, int radius)
    {
        CircleSpanCache.ForEachCell(origin, radius, Bounds, MarkVisible);
    }

    /// <summary>获取指定坐标当前的三态可见性；越界返回 <see cref="VisibilityCellState.Unexplored" />。</summary>
    /// <param name="x">横坐标。</param>
    /// <param name="y">纵坐标。</param>
    /// <returns>三态可见性枚举。</returns>
    public VisibilityCellState GetState(int x, int y)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
        {
            return VisibilityCellState.Unexplored;
        }

        var idx = (y * Width) + x;
        if (_visibleGen[idx] == _generation)
        {
            return VisibilityCellState.Visible;
        }

        return _explored[idx] ? VisibilityCellState.Explored : VisibilityCellState.Unexplored;
    }

    /// <summary>判断指定坐标在当前帧是否实时可见。</summary>
    /// <param name="x">横坐标。</param>
    /// <param name="y">纵坐标。</param>
    /// <returns>当前可见返回 <see langword="true" />。</returns>
    public bool IsVisible(int x, int y) => GetState(x, y) == VisibilityCellState.Visible;

    /// <summary>判断指定坐标是否曾经探索过（含当前可见）。</summary>
    /// <param name="x">横坐标。</param>
    /// <param name="y">纵坐标。</param>
    /// <returns>已探索或当前可见返回 <see langword="true" />。</returns>
    public bool IsExplored(int x, int y) => GetState(x, y) != VisibilityCellState.Unexplored;

    /// <summary>重置全部单元格为未探索状态。</summary>
    public void Reset()
    {
        Array.Clear(_visibleGen);
        Array.Clear(_explored);
        _generation = 1;
    }
}
