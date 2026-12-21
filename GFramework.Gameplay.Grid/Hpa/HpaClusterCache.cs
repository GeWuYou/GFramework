// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Gameplay.Grid.Hpa;

/// <summary>
///     维护单个簇已提取并按格坐标去重的入口节点列表及其簇内有向最短边缓存。
/// </summary>
internal sealed class HpaClusterCache
{
    /// <summary>获取簇内入口节点坐标列表。</summary>
    public List<HpaClusterNodeRecord> Nodes { get; } = [];

    /// <summary>获取由全局格索引到簇内局部节点索引的映射表。</summary>
    public Dictionary<int, int> LocalByCell { get; } = [];

    /// <summary>获取簇内入口间有向最短边列表。</summary>
    public List<HpaIntraEdgeRecord> IntraEdges { get; } = [];

    /// <summary>清空当前簇的全部缓存节点与边。</summary>
    public void Clear()
    {
        Nodes.Clear();
        LocalByCell.Clear();
        IntraEdges.Clear();
    }

    /// <summary>按世界坐标向本簇添加一个入口节点；若该格已注册则忽略重复。</summary>
    /// <param name="x">入口格世界横坐标。</param>
    /// <param name="y">入口格世界纵坐标。</param>
    /// <param name="gridWidth">整张网格宽度。</param>
    public void AddNode(int x, int y, int gridWidth)
    {
        var key = (y * gridWidth) + x;
        if (LocalByCell.ContainsKey(key))
        {
            return;
        }

        LocalByCell[key] = Nodes.Count;
        Nodes.Add(new HpaClusterNodeRecord(x, y));
    }
}
