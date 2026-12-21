// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Grid.Hpa;

/// <summary>
///     不可变的分层寻路抽象图快照，使用紧凑 CSR（压缩稀疏行）邻接表保存跨簇与簇内有向边。
/// </summary>
/// <remarks>
///     每次全量构建或增量重建都会发布新的快照实例并通过易失引用原子替换，
///     使多线程并发只读查询在无锁条件下始终观察到拓扑与代价一致的数据视图。
/// </remarks>
/// <param name="version">快照递增版本号。</param>
/// <param name="width">网格宽度。</param>
/// <param name="height">网格高度。</param>
/// <param name="clusterSize">簇边长。</param>
/// <param name="clusterColumns">横向簇数量。</param>
/// <param name="clusterRows">纵向簇数量。</param>
/// <param name="costs">与本拓扑对应的只读代价快照（长度等于 <c>width * height</c>）。</param>
/// <param name="nodeX">各抽象节点的世界横坐标。</param>
/// <param name="nodeY">各抽象节点的世界纵坐标。</param>
/// <param name="nodeCluster">各抽象节点所属簇索引。</param>
/// <param name="clusterNodeOffsets">按簇分组的节点 CSR 偏移数组（长度为 <c>ClusterCount + 1</c>）。</param>
/// <param name="clusterNodes">按簇分组的抽象节点索引数组。</param>
/// <param name="edgeOffsets">抽象图邻接边 CSR 偏移数组（长度为 <c>NodeCount + 1</c>）。</param>
/// <param name="edgeTargets">有向边目标节点索引数组。</param>
/// <param name="edgeWeights">有向边权重数组（严格等于离开起点格并进入目标格的累积步进代价）。</param>
internal sealed class HpaAbstractGraph(
    long version,
    int width,
    int height,
    int clusterSize,
    int clusterColumns,
    int clusterRows,
    byte[] costs,
    int[] nodeX,
    int[] nodeY,
    int[] nodeCluster,
    int[] clusterNodeOffsets,
    int[] clusterNodes,
    int[] edgeOffsets,
    int[] edgeTargets,
    int[] edgeWeights)
{
    /// <summary>获取快照版本号。</summary>
    public long Version
    {
        get;
    } = version;

    /// <summary>获取网格宽度。</summary>
    public int Width
    {
        get;
    } = width;

    /// <summary>获取网格高度。</summary>
    public int Height
    {
        get;
    } = height;

    /// <summary>获取簇边长。</summary>
    public int ClusterSize
    {
        get;
    } = clusterSize;

    /// <summary>获取横向簇数量。</summary>
    public int ClusterColumns
    {
        get;
    } = clusterColumns;

    /// <summary>获取纵向簇数量。</summary>
    public int ClusterRows
    {
        get;
    } = clusterRows;

    /// <summary>获取抽象节点总数。</summary>
    public int NodeCount => NodeX.Length;

    /// <summary>获取与本抽象图拓扑一致的网格代价快照。</summary>
    public byte[] Costs
    {
        get;
    } = costs;

    /// <summary>获取各抽象节点的世界横坐标数组。</summary>
    public int[] NodeX
    {
        get;
    } = nodeX;

    /// <summary>获取各抽象节点的世界纵坐标数组。</summary>
    public int[] NodeY
    {
        get;
    } = nodeY;

    /// <summary>获取各抽象节点所属簇索引数组。</summary>
    public int[] NodeCluster
    {
        get;
    } = nodeCluster;

    /// <summary>获取簇到抽象节点的 CSR 起始偏移数组。</summary>
    public int[] ClusterNodeOffsets
    {
        get;
    } = clusterNodeOffsets;

    /// <summary>获取按簇连续排列的抽象节点索引数组。</summary>
    public int[] ClusterNodes
    {
        get;
    } = clusterNodes;

    /// <summary>获取抽象节点邻接边的 CSR 起始偏移数组。</summary>
    public int[] EdgeOffsets
    {
        get;
    } = edgeOffsets;

    /// <summary>获取有向边目标节点索引数组。</summary>
    public int[] EdgeTargets
    {
        get;
    } = edgeTargets;

    /// <summary>获取有向边权数组。</summary>
    public int[] EdgeWeights
    {
        get;
    } = edgeWeights;

    /// <summary>计算指定世界坐标所在的簇索引。</summary>
    /// <param name="x">已校验范围内的横坐标。</param>
    /// <param name="y">已校验范围内的纵坐标。</param>
    /// <returns>簇索引。</returns>
    public int GetClusterIndex(int x, int y)
    {
        var cx = x / ClusterSize;
        var cy = y / ClusterSize;
        return (cy * ClusterColumns) + cx;
    }

    /// <summary>获取指定簇的世界矩形边界（已裁剪至网格范围）。</summary>
    /// <param name="clusterIndex">簇索引。</param>
    /// <returns>簇的世界矩形。</returns>
    public GridRect GetClusterRect(int clusterIndex)
    {
        var cx = clusterIndex % ClusterColumns;
        var cy = clusterIndex / ClusterColumns;
        var originX = cx * ClusterSize;
        var originY = cy * ClusterSize;
        var clusterWidth = Math.Min(ClusterSize, Width - originX);
        var clusterHeight = Math.Min(ClusterSize, Height - originY);
        return new GridRect(originX, originY, clusterWidth, clusterHeight);
    }

    /// <summary>读取指定世界坐标的步进代价。</summary>
    /// <param name="x">横坐标。</param>
    /// <param name="y">纵坐标。</param>
    /// <returns>代价字节值（0 表示阻挡）。</returns>
    public byte GetCost(int x, int y) => Costs[(y * Width) + x];
}
