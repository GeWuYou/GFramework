// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using Godot;

namespace GFramework.Godot.Vfx.Rendering;

/// <summary>
///     程序化 2D 特效网格构建工具：提供纯托管几何生成与 Godot <see cref="ArrayMesh" /> 封装（如范围指示/冲击波空心圆环网格）。
/// </summary>
public static class ProceduralVfxMeshBuilder
{
    /// <summary>
    ///     生成以原点为圆心的 2D 空心圆环顶点、连续接缝 UV 与三角形索引（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="innerRadius">内半径（必须为有限非负数）。</param>
    /// <param name="outerRadius">外半径（必须为有限正数且严格大于 <paramref name="innerRadius" />）。</param>
    /// <param name="segments">圆周分段数（至少为 <c>3</c>，默认 <c>32</c>）。</param>
    /// <returns>包含顶点、UV 与三角形索引的几何数据包。</returns>
    /// <exception cref="ArgumentOutOfRangeException">半径或分段数非法时抛出。</exception>
    public static HollowRingMeshData BuildHollowRingGeometry(float innerRadius, float outerRadius, int segments = 32)
    {
        if (!float.IsFinite(innerRadius) || innerRadius < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(innerRadius), innerRadius, "Inner radius must be finite and non-negative.");
        }

        if (!float.IsFinite(outerRadius) || outerRadius <= innerRadius)
        {
            throw new ArgumentOutOfRangeException(nameof(outerRadius), outerRadius, "Outer radius must be finite and greater than inner radius.");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(segments, 3);

        var ringColumnCount = segments + 1;
        var vertices = new Vector2[ringColumnCount * 2];
        var uvs = new Vector2[ringColumnCount * 2];
        var indices = new int[segments * 6];

        for (var i = 0; i < ringColumnCount; i++)
        {
            var u = (float)i / segments;
            var angle = u * MathF.Tau;
            var cos = MathF.Cos(angle);
            var sin = MathF.Sin(angle);

            var vBase = i * 2;
            vertices[vBase] = new Vector2(cos * innerRadius, sin * innerRadius);
            uvs[vBase] = new Vector2(u, 0f);

            vertices[vBase + 1] = new Vector2(cos * outerRadius, sin * outerRadius);
            uvs[vBase + 1] = new Vector2(u, 1f);
        }

        for (var i = 0; i < segments; i++)
        {
            var v0 = i * 2;
            var v1 = v0 + 1;
            var v2 = v0 + 2;
            var v3 = v0 + 3;

            var idx = i * 6;
            indices[idx] = v0;
            indices[idx + 1] = v1;
            indices[idx + 2] = v3;
            indices[idx + 3] = v0;
            indices[idx + 4] = v3;
            indices[idx + 5] = v2;
        }

        return new HollowRingMeshData(vertices, uvs, indices, innerRadius, outerRadius, segments);
    }

    /// <summary>
    ///     创建可直接赋值给 <see cref="MeshInstance2D" /> 或 <see cref="MultiMesh" /> 的 2D 空心圆环 <see cref="ArrayMesh" />。
    /// </summary>
    /// <param name="innerRadius">内半径（像素，非负）。</param>
    /// <param name="outerRadius">外半径（像素，严格大于 <paramref name="innerRadius" />）。</param>
    /// <param name="segments">圆周分段数（至少为 <c>3</c>，默认 <c>32</c>）。</param>
    /// <returns>包含 2D 顶点、纹理 UV 与索引缓冲的 <see cref="ArrayMesh" /> 实例。</returns>
    [ExcludeFromCodeCoverage(Justification = "Constructs live Godot ArrayMesh native resource.")]
    public static ArrayMesh CreateHollowRingMesh(float innerRadius, float outerRadius, int segments = 32)
    {
        var geometry = BuildHollowRingGeometry(innerRadius, outerRadius, segments);
        var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = geometry.Vertices;
        arrays[(int)Mesh.ArrayType.TexUV] = geometry.Uvs;
        arrays[(int)Mesh.ArrayType.Index] = geometry.Indices;

        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
