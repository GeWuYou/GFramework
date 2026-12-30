// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Godot;

namespace GFramework.Godot.Vfx.Rendering;

/// <summary>
///     程序化空心圆环 2D 网格的纯托管顶点、UV 与三角形索引几何数据包。
/// </summary>
/// <param name="Vertices">按内环/外环交替排列的 2D 顶点数组（长度为 <c>(Segments + 1) * 2</c>）。</param>
/// <param name="Uvs">对应的纹理坐标数组（<c>U</c> 沿圆周 <c>[0, 1]</c>，<c>V</c> 内环为 <c>0</c>、外环为 <c>1</c>）。</param>
/// <param name="Indices">三角形列表索引数组（长度为 <c>Segments * 6</c>）。</param>
/// <param name="InnerRadius">圆环内半径（像素）。</param>
/// <param name="OuterRadius">圆环外半径（像素）。</param>
/// <param name="Segments">圆周分段数。</param>
public sealed record HollowRingMeshData(
    Vector2[] Vertices,
    Vector2[] Uvs,
    int[] Indices,
    float InnerRadius,
    float OuterRadius,
    int Segments);
