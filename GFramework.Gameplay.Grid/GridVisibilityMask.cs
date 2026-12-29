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

    /// <summary>基于遮挡谓词以精确浮点欧氏半径投射阴影视野，将可见格标记为 <see cref="VisibilityCellState.Visible" />。</summary>
    /// <param name="origin">观察者坐标。</param>
    /// <param name="radius">非负有限浮点视野半径。</param>
    /// <param name="isOpaque">遮挡谓词。</param>
    public void RevealFieldOfView(GridPoint origin, float radius, Func<int, int, bool> isOpaque)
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

    /// <summary>直接揭示以连续浮点坐标 <c>(cx, cy)</c> 为圆心、精确浮点欧氏半径为 <paramref name="radius" /> 的无遮挡圆盘区域。</summary>
    /// <param name="cx">圆心横坐标（有限浮点数）。</param>
    /// <param name="cy">圆心纵坐标（有限浮点数）。</param>
    /// <param name="radius">非负有限浮点视野半径。</param>
    /// <exception cref="ArgumentOutOfRangeException">坐标或半径非有限，或半径为负数时抛出。</exception>
    public void RevealCircle(float cx, float cy, float radius)
    {
        if (!float.IsFinite(cx))
        {
            throw new ArgumentOutOfRangeException(nameof(cx), cx, "Center X must be finite.");
        }

        if (!float.IsFinite(cy))
        {
            throw new ArgumentOutOfRangeException(nameof(cy), cy, "Center Y must be finite.");
        }

        if (!float.IsFinite(radius) || radius < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), radius, "Radius must be finite and non-negative.");
        }

        var dcx = (double)cx;
        var dcy = (double)cy;
        var r = (double)radius;
        var radiusSq = r * r;
        var minYDouble = Math.Max(0.0, Math.Floor(dcy - r));
        var maxYDouble = Math.Min(Height - 1.0, Math.Ceiling(dcy + r));
        if (minYDouble > maxYDouble)
        {
            return;
        }

        var minY = (int)minYDouble;
        var maxY = (int)maxYDouble;

        for (var y = minY; y <= maxY; y++)
        {
            var dy = y - dcy;
            var dySq = dy * dy;
            if (dySq > radiusSq)
            {
                continue;
            }

            var halfWidth = Math.Sqrt(radiusSq - dySq);
            var minXDouble = Math.Max(0.0, Math.Floor(dcx - halfWidth));
            var maxXDouble = Math.Min(Width - 1.0, Math.Ceiling(dcx + halfWidth));
            if (minXDouble > maxXDouble)
            {
                continue;
            }

            var minX = (int)minXDouble;
            var maxX = (int)maxXDouble;
            for (var x = minX; x <= maxX; x++)
            {
                var dx = x - dcx;
                if ((dx * dx) + dySq <= radiusSq)
                {
                    MarkVisible(x, y);
                }
            }
        }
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

    /// <summary>
    ///     导出当前全部单元格的三态可见性快照以便序列化存档。
    ///     导出结果与内部代际计数器无关，后续修改遮罩不会影响已捕获的快照副本。
    /// </summary>
    /// <returns>包含尺寸与行主序单元格状态副本的可序列化快照。</returns>
    public GridVisibilityMaskState CaptureState()
    {
        var cells = new byte[_explored.Length];
        for (var i = 0; i < cells.Length; i++)
        {
            if (_visibleGen[i] == _generation)
            {
                cells[i] = (byte)VisibilityCellState.Visible;
            }
            else if (_explored[i])
            {
                cells[i] = (byte)VisibilityCellState.Explored;
            }
            else
            {
                cells[i] = (byte)VisibilityCellState.Unexplored;
            }
        }

        return new GridVisibilityMaskState(Width, Height, cells);
    }

    /// <summary>
    ///     从先前导出的状态快照恢复全部单元格的可见与已探索状态。
    ///     在修改任何内部状态前会完整校验快照尺寸、数组长度与枚举值合法性。
    /// </summary>
    /// <param name="state">待恢复的视野遮罩快照。</param>
    /// <exception cref="ArgumentException">快照单元格数组为 <see langword="null" />，或尺寸与长度不匹配当前遮罩时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">快照包含未定义的 <see cref="VisibilityCellState" /> 字节值时抛出。</exception>
    public void RestoreState(GridVisibilityMaskState state)
    {
        ValidateRestoreState(state);

        _generation = 1;
        for (var i = 0; i < state.Cells.Length; i++)
        {
            switch ((VisibilityCellState)state.Cells[i])
            {
                case VisibilityCellState.Visible:
                    _visibleGen[i] = 1;
                    _explored[i] = true;
                    break;
                case VisibilityCellState.Explored:
                    _visibleGen[i] = 0;
                    _explored[i] = true;
                    break;
                default:
                    _visibleGen[i] = 0;
                    _explored[i] = false;
                    break;
            }
        }
    }

    private void ValidateRestoreState(GridVisibilityMaskState state)
    {
        if (state.Cells is null)
        {
            throw new ArgumentException("Visibility state cells array cannot be null.", nameof(state));
        }

        if (state.Width != Width || state.Height != Height)
        {
            throw new ArgumentException("Visibility state dimensions do not match the mask dimensions.", nameof(state));
        }

        if (state.Cells.Length != _explored.Length)
        {
            throw new ArgumentException("Visibility state cell count does not match width * height.", nameof(state));
        }

        for (var i = 0; i < state.Cells.Length; i++)
        {
            if (state.Cells[i] > (byte)VisibilityCellState.Visible)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(state),
                    state.Cells[i],
                    "Visibility state contains an invalid VisibilityCellState value.");
            }
        }
    }

    /// <summary>重置全部单元格为未探索状态。</summary>
    public void Reset()
    {
        Array.Clear(_visibleGen);
        Array.Clear(_explored);
        _generation = 1;
    }
}
