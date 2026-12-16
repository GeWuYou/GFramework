// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Numerics;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     图层静态参考网格，保存归一化顶点位置、对应 UV 坐标与三角形索引拓扑。
/// </summary>
public sealed class PortraitRestGrid
{
    /// <summary>
    ///     使用预构建的顶点、UV 与三角形索引初始化静态网格实例。
    /// </summary>
    /// <param name="restPositions">归一化静态顶点数组。</param>
    /// <param name="uvs">归一化纹理 UV 数组。</param>
    /// <param name="indices">三角形顶点索引数组（每 3 个索引组成一个正向绕序三角形）。</param>
    /// <param name="cols">网格列数。</param>
    /// <param name="rows">网格行数。</param>
    /// <exception cref="ArgumentNullException">任意数组参数为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">行列数非正时抛出。</exception>
    public PortraitRestGrid(Vector2[] restPositions, Vector2[] uvs, int[] indices, int cols, int rows)
    {
        ArgumentNullException.ThrowIfNull(restPositions);
        ArgumentNullException.ThrowIfNull(uvs);
        ArgumentNullException.ThrowIfNull(indices);
        if (cols < 1 || rows < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(cols), "PortraitRestGrid requires cols >= 1 and rows >= 1.");
        }

        RestPositions = restPositions;
        Uvs = uvs;
        Indices = indices;
        Cols = cols;
        Rows = rows;
    }

    /// <summary>
    ///     获取归一化静态顶点坐标数组。
    /// </summary>
    public Vector2[] RestPositions
    {
        get;
    }

    /// <summary>
    ///     获取归一化纹理坐标数组。
    /// </summary>
    public Vector2[] Uvs
    {
        get;
    }

    /// <summary>
    ///     获取三角形拓扑索引数组（长度为 <c>Cols * Rows * 6</c>）。
    /// </summary>
    public int[] Indices
    {
        get;
    }

    /// <summary>
    ///     获取网格列数。
    /// </summary>
    public int Cols
    {
        get;
    }

    /// <summary>
    ///     获取网格行数。
    /// </summary>
    public int Rows
    {
        get;
    }
}
