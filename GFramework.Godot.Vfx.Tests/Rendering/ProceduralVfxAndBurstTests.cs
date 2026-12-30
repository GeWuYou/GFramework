// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Godot.Vfx.Rendering;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Rendering;

/// <summary>
///     验证 <see cref="ProceduralVfxMeshBuilder.BuildHollowRingGeometry" /> 与
///     <see cref="DualLayerBurstOverlay.EvaluateBurstSample" /> 的纯托管几何与动画曲线契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ProceduralVfxAndBurstTests
{
    /// <summary>验证空心圆环网格生成的顶点数、内外半径、连续 UV 接缝与三角形索引合法性。</summary>
    [Test]
    public void BuildHollowRingGeometry_Should_GenerateValidVerticesUvsAndTriangleIndices()
    {
        var ring = ProceduralVfxMeshBuilder.BuildHollowRingGeometry(innerRadius: 20f, outerRadius: 50f, segments: 16);

        Assert.Multiple(() =>
        {
            Assert.That(ring.Vertices.Length, Is.EqualTo((16 + 1) * 2));
            Assert.That(ring.Uvs.Length, Is.EqualTo(ring.Vertices.Length));
            Assert.That(ring.Indices.Length, Is.EqualTo(16 * 6));

            // 校验所有内环/外环顶点半径精确匹配且 UV V 坐标分别为 0 与 1。
            for (var i = 0; i <= 16; i++)
            {
                var inner = ring.Vertices[i * 2];
                var outer = ring.Vertices[(i * 2) + 1];
                Assert.That(inner.Length(), Is.EqualTo(20f).Within(1e-3f));
                Assert.That(outer.Length(), Is.EqualTo(50f).Within(1e-3f));
                Assert.That(ring.Uvs[i * 2].Y, Is.Zero);
                Assert.That(ring.Uvs[(i * 2) + 1].Y, Is.EqualTo(1f));
            }

            // 校验首尾 UV 接缝从 0 到 1 完整闭合。
            Assert.That(ring.Uvs[0].X, Is.Zero);
            Assert.That(ring.Uvs[^1].X, Is.EqualTo(1f));

            // 校验全部三角形索引都在合法顶点范围内。
            foreach (var index in ring.Indices)
            {
                Assert.That(index, Is.GreaterThanOrEqualTo(0).And.LessThan(ring.Vertices.Length));
            }

            Assert.That(() => ProceduralVfxMeshBuilder.BuildHollowRingGeometry(-1f, 10f), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => ProceduralVfxMeshBuilder.BuildHollowRingGeometry(10f, 10f), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => ProceduralVfxMeshBuilder.BuildHollowRingGeometry(5f, 10f, segments: 2), Throws.TypeOf<ArgumentOutOfRangeException>());
        });
    }

    /// <summary>验证双层爆发特效采样曲线在起始、中段、过期及减少动态模式下的缩放与不透明度衰减。</summary>
    [Test]
    public void DualLayerBurstOverlay_EvaluateBurstSample_Should_ExpandAndFadeCorrectly()
    {
        var start = DualLayerBurstOverlay.EvaluateBurstSample(0.0, 0.4, 0.5f, 1.5f, additiveScaleMultiplier: 1.2f);
        var mid = DualLayerBurstOverlay.EvaluateBurstSample(0.2, 0.4, 0.5f, 1.5f, additiveScaleMultiplier: 1.2f);
        var expired = DualLayerBurstOverlay.EvaluateBurstSample(0.4, 0.4, 0.5f, 1.5f, additiveScaleMultiplier: 1.2f);
        var reduced = DualLayerBurstOverlay.EvaluateBurstSample(0.2, 0.4, 0.5f, 1.5f, additiveScaleMultiplier: 1.2f, reducedMotion: true);

        Assert.Multiple(() =>
        {
            Assert.That(start.AlphaScale, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(start.AdditiveScale, Is.EqualTo(0.6f).Within(1e-4f));
            Assert.That(start.AlphaOpacity, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(start.AdditiveOpacity, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(start.IsExpired, Is.False);

            Assert.That(mid.AlphaScale, Is.GreaterThan(1.0f));
            Assert.That(mid.AdditiveOpacity, Is.LessThan(mid.AlphaOpacity));
            Assert.That(mid.IsExpired, Is.False);

            Assert.That(expired.IsExpired, Is.True);
            Assert.That(expired.AlphaOpacity, Is.Zero);
            Assert.That(expired.AdditiveOpacity, Is.Zero);

            Assert.That(reduced.AlphaScale, Is.LessThan(mid.AlphaScale));
            Assert.That(reduced.AdditiveOpacity, Is.LessThan(mid.AdditiveOpacity));
        });
    }
}
