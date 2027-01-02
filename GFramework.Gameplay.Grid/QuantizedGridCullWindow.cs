// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     分块对齐且带滞回余量的二维网格可视裁剪窗口：
///     将连续平滑平移/缩放下的世界视口矩形量化为 <c>ChunkSize × ChunkSize</c> 对齐的半开 <see cref="GridRect" />，
///     消除逐像素视口变动造成的静态网格/投影/批量缓冲频繁重建，同时对极小探针视口保留精确格级裁剪。
/// </summary>
[StructLayout(LayoutKind.Auto)]
public struct QuantizedGridCullWindow
{
    /// <summary>默认分块边长（单元格数）。</summary>
    public const int DefaultChunkSize = 16;

    /// <summary>默认向四边预留的滞回缓冲分块数。</summary>
    public const int DefaultHysteresisMarginChunks = 1;

    /// <summary>默认允许缓存窗口超出当前视口的最大冗余分块数。</summary>
    public const int DefaultMaxSlackChunks = 2;

    /// <summary>默认启用分块量化的最小视口跨度（单元格数）；小于该跨度时返回精确格级区间。</summary>
    public const int DefaultMinQuantizeViewportCells = 8;

    private readonly int _chunkSize;
    private readonly int _hysteresisMarginChunks;
    private readonly int _maxSlackChunks;
    private readonly int _minQuantizeViewportCells;
    private readonly bool _configured;

    private bool _hasCached;
    private int _cachedGridWidth;
    private int _cachedGridHeight;
    private GridRect _cachedCells;

    /// <summary>
    ///     使用自定义分块与滞回参数初始化量化网格裁剪窗口。
    /// </summary>
    /// <param name="chunkSize">量化分块边长（单元格数，必须大于等于 <c>1</c>，默认 <c>16</c>）。</param>
    /// <param name="hysteresisMarginChunks">每次重建窗口时向四边扩张的缓冲分块数（必须大于等于 <c>0</c>，默认 <c>1</c>）。</param>
    /// <param name="maxSlackChunks">放大镜头时允许缓存窗口保留的最大冗余分块数（必须大于等于 <paramref name="hysteresisMarginChunks" />，默认 <c>2</c>）。</param>
    /// <param name="minQuantizeViewportCells">启用分块量化的最小视口宽高（单元格数，必须大于等于 <c>0</c>，默认 <c>8</c>）。</param>
    /// <exception cref="ArgumentOutOfRangeException">任一参数不合法时抛出。</exception>
    public QuantizedGridCullWindow(
        int chunkSize = DefaultChunkSize,
        int hysteresisMarginChunks = DefaultHysteresisMarginChunks,
        int maxSlackChunks = DefaultMaxSlackChunks,
        int minQuantizeViewportCells = DefaultMinQuantizeViewportCells)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(chunkSize, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(hysteresisMarginChunks);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxSlackChunks, hysteresisMarginChunks);
        ArgumentOutOfRangeException.ThrowIfNegative(minQuantizeViewportCells);

        _chunkSize = chunkSize;
        _hysteresisMarginChunks = hysteresisMarginChunks;
        _maxSlackChunks = maxSlackChunks;
        _minQuantizeViewportCells = minQuantizeViewportCells;
        _configured = true;
    }

    /// <summary>获取生效的分块边长（单元格数）。</summary>
    public readonly int ChunkSize => _configured ? _chunkSize : DefaultChunkSize;

    /// <summary>获取生效的滞回扩张分块数。</summary>
    public readonly int HysteresisMarginChunks => _configured ? _hysteresisMarginChunks : DefaultHysteresisMarginChunks;

    /// <summary>获取生效的最大冗余分块数。</summary>
    public readonly int MaxSlackChunks => _configured ? _maxSlackChunks : DefaultMaxSlackChunks;

    /// <summary>获取启用分块量化的最小视口跨度（单元格数）。</summary>
    public readonly int MinQuantizeViewportCells => _configured ? _minQuantizeViewportCells : DefaultMinQuantizeViewportCells;

    /// <summary>获取当前是否持有已缓存的分块裁剪窗口。</summary>
    public readonly bool HasCachedWindow => _hasCached;

    /// <summary>获取当前缓存的半开网格裁剪矩形；未缓存时返回 <see cref="GridRect.Empty" />。</summary>
    public readonly GridRect CachedCells => _hasCached ? _cachedCells : GridRect.Empty;

    /// <summary>清空当前滞回缓存（切换地图或重置场景时调用）。</summary>
    public void Reset()
    {
        _hasCached = false;
        _cachedGridWidth = 0;
        _cachedGridHeight = 0;
        _cachedCells = GridRect.Empty;
    }

    /// <summary>返回覆盖整张网格的半开矩形（无视口裁剪时使用）。</summary>
    /// <param name="gridWidth">网格总宽（单元格数）。</param>
    /// <param name="gridHeight">网格总高（单元格数）。</param>
    /// <returns>完整网格矩形；尺寸非正时返回 <see cref="GridRect.Empty" />。</returns>
    public static GridRect ResolveAll(int gridWidth, int gridHeight) =>
        gridWidth > 0 && gridHeight > 0
            ? new GridRect(0, 0, gridWidth, gridHeight)
            : GridRect.Empty;

    /// <summary>
    ///     将世界空间视口矩形解析为半开网格区间；真实视口自动对齐至分块网格并维持滞回窗口，
    ///     极小探针视口（宽或高小于 <see cref="MinQuantizeViewportCells" />）直接返回保守覆盖边界瓦片的格级区间
    ///     <c>[Floor(left / cellSize), Ceiling(right / cellSize)]</c> 且不污染缓存，完全离图或非法参数返回 <see cref="GridRect.Empty" />。
    /// </summary>
    /// <param name="gridWidth">网格总宽（单元格数）。</param>
    /// <param name="gridHeight">网格总高（单元格数）。</param>
    /// <param name="cellSize">单个单元格的世界尺寸（必须为正有限数）。</param>
    /// <param name="viewLeft">视口世界左边界。</param>
    /// <param name="viewTop">视口世界上边界。</param>
    /// <param name="viewWidth">视口世界宽度。</param>
    /// <param name="viewHeight">视口世界高度。</param>
    /// <returns>当前帧应参与绘制或更新的半开网格矩形。</returns>
    public GridRect Resolve(
        int gridWidth,
        int gridHeight,
        float cellSize,
        float viewLeft,
        float viewTop,
        float viewWidth,
        float viewHeight)
    {
        if (!TryComputeRawBounds(
                gridWidth,
                gridHeight,
                cellSize,
                viewLeft,
                viewTop,
                viewWidth,
                viewHeight,
                out var rawMinX,
                out var rawMaxX,
                out var rawMinY,
                out var rawMaxY))
        {
            return GridRect.Empty;
        }

        var minSpan = cellSize * MinQuantizeViewportCells;
        if (viewWidth < minSpan || viewHeight < minSpan)
        {
            return new GridRect(rawMinX, rawMinY, rawMaxX - rawMinX + 1, rawMaxY - rawMinY + 1);
        }

        var chunkSize = ChunkSize;
        var rawC0X = rawMinX / chunkSize;
        var rawC1X = rawMaxX / chunkSize;
        var rawC0Y = rawMinY / chunkSize;
        var rawC1Y = rawMaxY / chunkSize;

        if (_hasCached &&
            _cachedGridWidth == gridWidth &&
            _cachedGridHeight == gridHeight &&
            IsWithinHysteresis(_cachedCells, chunkSize, MaxSlackChunks, rawMinX, rawMaxX, rawMinY, rawMaxY, rawC0X, rawC1X, rawC0Y, rawC1Y))
        {
            return _cachedCells;
        }

        _cachedCells = BuildQuantizedRect(gridWidth, gridHeight, chunkSize, HysteresisMarginChunks, rawC0X, rawC1X, rawC0Y, rawC1Y);
        _cachedGridWidth = gridWidth;
        _cachedGridHeight = gridHeight;
        _hasCached = true;
        return _cachedCells;
    }

    private static bool TryComputeRawBounds(
        int gridWidth,
        int gridHeight,
        float cellSize,
        float viewLeft,
        float viewTop,
        float viewWidth,
        float viewHeight,
        out int rawMinX,
        out int rawMaxX,
        out int rawMinY,
        out int rawMaxY)
    {
        rawMinX = rawMaxX = rawMinY = rawMaxY = 0;
        if (gridWidth <= 0 || gridHeight <= 0 ||
            !float.IsFinite(cellSize) || cellSize <= 0f ||
            !float.IsFinite(viewLeft) || !float.IsFinite(viewTop) ||
            !float.IsFinite(viewWidth) || !float.IsFinite(viewHeight) ||
            viewWidth <= 0f || viewHeight <= 0f)
        {
            return false;
        }

        var viewRight = viewLeft + viewWidth;
        var viewBottom = viewTop + viewHeight;
        var worldW = gridWidth * cellSize;
        var worldH = gridHeight * cellSize;
        if (viewRight < 0f || viewBottom < 0f || viewLeft > worldW || viewTop > worldH)
        {
            return false;
        }

        rawMinX = Math.Clamp((int)MathF.Floor(viewLeft / cellSize), 0, gridWidth - 1);
        rawMaxX = Math.Clamp((int)MathF.Ceiling(viewRight / cellSize), 0, gridWidth - 1);
        rawMinY = Math.Clamp((int)MathF.Floor(viewTop / cellSize), 0, gridHeight - 1);
        rawMaxY = Math.Clamp((int)MathF.Ceiling(viewBottom / cellSize), 0, gridHeight - 1);
        return rawMaxX >= rawMinX && rawMaxY >= rawMinY;
    }

    private static GridRect BuildQuantizedRect(
        int gridWidth,
        int gridHeight,
        int chunkSize,
        int margin,
        int rawC0X,
        int rawC1X,
        int rawC0Y,
        int rawC1Y)
    {
        var maxChunkX = (long)((gridWidth - 1) / chunkSize);
        var maxChunkY = (long)((gridHeight - 1) / chunkSize);
        var minChunkX = Math.Max(0L, (long)rawC0X - margin);
        var minChunkY = Math.Max(0L, (long)rawC0Y - margin);
        var maxBoundChunkX = Math.Min(maxChunkX, (long)rawC1X + margin);
        var maxBoundChunkY = Math.Min(maxChunkY, (long)rawC1Y + margin);
        var minX = (int)Math.Min(gridWidth, minChunkX * chunkSize);
        var minY = (int)Math.Min(gridHeight, minChunkY * chunkSize);
        var endX = (int)Math.Min(gridWidth, (maxBoundChunkX + 1L) * chunkSize);
        var endY = (int)Math.Min(gridHeight, (maxBoundChunkY + 1L) * chunkSize);
        return new GridRect(minX, minY, Math.Max(0, endX - minX), Math.Max(0, endY - minY));
    }

    /// <summary>将半开网格区间转换回世界坐标边界四元组 <c>(X, Y, Width, Height)</c>，供对象级相交剔除复用。</summary>
    /// <param name="cells">半开网格矩形。</param>
    /// <param name="cellSize">单元格世界尺寸。</param>
    /// <returns>世界空间边界；输入为空或尺寸非法时返回全零。</returns>
    public static (float X, float Y, float Width, float Height) ToWorldBounds(GridRect cells, float cellSize)
    {
        if (cells.IsEmpty || !float.IsFinite(cellSize) || cellSize <= 0f)
        {
            return (0f, 0f, 0f, 0f);
        }

        return (cells.X * cellSize, cells.Y * cellSize, cells.Width * cellSize, cells.Height * cellSize);
    }

    private static bool IsWithinHysteresis(
        GridRect cached,
        int chunkSize,
        int maxSlackChunks,
        int rawMinX,
        int rawMaxX,
        int rawMinY,
        int rawMaxY,
        int rawC0X,
        int rawC1X,
        int rawC0Y,
        int rawC1Y)
    {
        if (cached.IsEmpty)
        {
            return false;
        }

        if (rawMinX < cached.X || rawMaxX >= cached.Right || rawMinY < cached.Y || rawMaxY >= cached.Bottom)
        {
            return false;
        }

        var cachedC0X = (long)(cached.X / chunkSize);
        var cachedC1X = (long)((cached.Right - 1) / chunkSize);
        var cachedC0Y = (long)(cached.Y / chunkSize);
        var cachedC1Y = (long)((cached.Bottom - 1) / chunkSize);
        return cachedC0X >= (long)rawC0X - maxSlackChunks &&
               cachedC1X <= (long)rawC1X + maxSlackChunks &&
               cachedC0Y >= (long)rawC0Y - maxSlackChunks &&
               cachedC1Y <= (long)rawC1Y + maxSlackChunks;
    }
}
