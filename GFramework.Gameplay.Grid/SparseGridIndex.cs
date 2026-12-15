// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace GFramework.Gameplay.Grid;

/// <summary>
///     支持单格与多格矩形占地的稀疏网格空间索引，提供 <c>O(1)</c> 单元格反查与按矩形区域去重枚举。
/// </summary>
/// <typeparam name="T">被索引的实体或句柄类型（每个单元格最多对应一个实体）。</typeparam>
/// <param name="comparer">实体相等比较器；为空时使用默认比较器。</param>
public sealed class SparseGridIndex<T>(IEqualityComparer<T>? comparer = null)
    where T : notnull
{
    private readonly Dictionary<GridPoint, T> _cells = [];
    private readonly Dictionary<T, GridRect> _footprints = new(comparer);

    /// <summary>获取当前已注册的实体数量。</summary>
    public int EntityCount => _footprints.Count;

    /// <summary>获取当前已被占用的单元格总数。</summary>
    public int OccupiedCellCount => _cells.Count;

    /// <summary>尝试将实体注册到指定单格坐标；若实体已存在或目标格已被占用则返回 <see langword="false" />。</summary>
    /// <param name="entity">待注册实体。</param>
    /// <param name="cell">目标坐标。</param>
    /// <returns>注册成功返回 <see langword="true" />。</returns>
    public bool TryAdd(T entity, GridPoint cell) => TryAdd(entity, new GridRect(cell.X, cell.Y, 1, 1));

    /// <summary>尝试将实体按给定占地尺寸注册到锚点；若存在冲突则不修改索引并返回 <see langword="false" />。</summary>
    /// <param name="entity">待注册实体。</param>
    /// <param name="origin">左上角锚点。</param>
    /// <param name="footprint">占地尺寸。</param>
    /// <returns>注册成功返回 <see langword="true" />。</returns>
    public bool TryAdd(T entity, GridPoint origin, GridFootprint footprint) =>
        TryAdd(entity, footprint.ToRect(origin));

    /// <summary>尝试将实体注册到给定非空矩形区域；若实体已存在或区域内任一格已被占用则不修改索引并返回 <see langword="false" />。</summary>
    /// <param name="entity">待注册实体。</param>
    /// <param name="rect">非空占用矩形。</param>
    /// <returns>注册成功返回 <see langword="true" />。</returns>
    public bool TryAdd(T entity, GridRect rect)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (rect.IsEmpty || _footprints.ContainsKey(entity))
        {
            return false;
        }

        if (!IsAreaFree(rect))
        {
            return false;
        }

        _footprints.Add(entity, rect);
        for (var y = rect.Y; y < rect.Bottom; y++)
        {
            for (var x = rect.X; x < rect.Right; x++)
            {
                _cells.Add(new GridPoint(x, y), entity);
            }
        }

        return true;
    }

    /// <summary>移除已注册的实体及其全部占用格。</summary>
    /// <param name="entity">待移除实体。</param>
    /// <returns>实体存在并成功移除返回 <see langword="true" />。</returns>
    public bool Remove(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (!_footprints.Remove(entity, out var rect))
        {
            return false;
        }

        for (var y = rect.Y; y < rect.Bottom; y++)
        {
            for (var x = rect.X; x < rect.Right; x++)
            {
                _cells.Remove(new GridPoint(x, y));
            }
        }

        return true;
    }

    /// <summary>检查指定坐标是否被任何实体占用。</summary>
    /// <param name="cell">目标坐标。</param>
    /// <returns>被占用返回 <see langword="true" />。</returns>
    public bool IsOccupied(GridPoint cell) => _cells.ContainsKey(cell);

    /// <summary>检查给定非空矩形区域内的所有单元格是否均空闲。</summary>
    /// <param name="rect">待检查区域。</param>
    /// <returns>全部空闲返回 <see langword="true" />。</returns>
    public bool IsAreaFree(GridRect rect) => IsAreaFreeCore(rect, hasIgnore: false, ignoreEntity: default);

    /// <summary>检查给定非空矩形区域内的所有单元格是否均空闲（允许与指定已有实体重叠）。</summary>
    /// <param name="rect">待检查区域。</param>
    /// <param name="ignoreEntity">允许重叠的已有实体。</param>
    /// <returns>全部空闲（或仅被 <paramref name="ignoreEntity" /> 占用）返回 <see langword="true" />。</returns>
    public bool IsAreaFree(GridRect rect, T ignoreEntity)
    {
        ArgumentNullException.ThrowIfNull(ignoreEntity);
        return IsAreaFreeCore(rect, hasIgnore: true, ignoreEntity);
    }

    private bool IsAreaFreeCore(GridRect rect, bool hasIgnore, T? ignoreEntity)
    {
        if (rect.IsEmpty)
        {
            return false;
        }

        var entityComparer = _footprints.Comparer;
        for (var y = rect.Y; y < rect.Bottom; y++)
        {
            for (var x = rect.X; x < rect.Right; x++)
            {
                if (_cells.TryGetValue(new GridPoint(x, y), out var existing) &&
                    (!hasIgnore || !entityComparer.Equals(existing, ignoreEntity!)))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>按单元格坐标反查占用实体。</summary>
    /// <param name="cell">目标坐标。</param>
    /// <param name="entity">命中时输出对应实体。</param>
    /// <returns>存在实体返回 <see langword="true" />。</returns>
    public bool TryGetAt(GridPoint cell, [MaybeNullWhen(false)] out T entity) =>
        _cells.TryGetValue(cell, out entity);

    /// <summary>查询已注册实体当前占用的矩形区域。</summary>
    /// <param name="entity">目标实体。</param>
    /// <param name="rect">命中时输出占用矩形。</param>
    /// <returns>实体已注册返回 <see langword="true" />。</returns>
    public bool TryGetRect(T entity, out GridRect rect)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return _footprints.TryGetValue(entity, out rect);
    }

    /// <summary>将矩形区域内命中的所有不重复实体写入结果集合。</summary>
    /// <param name="region">查询矩形。</param>
    /// <param name="results">目标去重集合。</param>
    public void QueryRegion(GridRect region, ISet<T> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        if (region.IsEmpty || _cells.Count == 0)
        {
            return;
        }

        for (var y = region.Y; y < region.Bottom; y++)
        {
            for (var x = region.X; x < region.Right; x++)
            {
                if (_cells.TryGetValue(new GridPoint(x, y), out var entity))
                {
                    results.Add(entity);
                }
            }
        }
    }

    /// <summary>清空所有实体与单元格占用记录。</summary>
    public void Clear()
    {
        _cells.Clear();
        _footprints.Clear();
    }
}
