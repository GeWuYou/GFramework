// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Rendering;
using Godot;

namespace GFramework.Godot.Tests.Rendering;

/// <summary>验证嵌入式子视口的逻辑和物理分辨率契约，无需构造原生节点。</summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotSubViewportResolutionTests
{
    /// <summary>验证缩放仅改变物理像素，同时保留逻辑尺寸并应用逐轴限制。</summary>
    [TestCase(321, 180, 1f, 1f, 321, 180)]
    [TestCase(321, 180, 1.25f, 1.5f, 401, 270)]
    [TestCase(321, 180, -0.25f, -2f, 160, 360)]
    [TestCase(20, 3000, 1f, 2f, 64, 4096)]
    public void CalculateSizes_Should_PreserveLogicalSizeAndLimitRenderedPixels(
        int logicalWidth, int logicalHeight, float scaleX, float scaleY, int expectedWidth, int expectedHeight)
    {
        var sizes = GodotSubViewportResolution.CalculateSizes(
            new Vector2(logicalWidth, logicalHeight), new Vector2(scaleX, scaleY), 64, 4096);

        Assert.That(sizes, Is.EqualTo(
            (new Vector2I(logicalWidth, logicalHeight), new Vector2I(expectedWidth, expectedHeight))));
    }

    /// <summary>验证未完成布局或比例不可用时不会生成尺寸更新。</summary>
    [TestCase(0f, 200f, 1f)]
    [TestCase(200f, 2f, 1f)]
    [TestCase(float.NaN, 200f, 1f)]
    [TestCase(200f, 120f, float.PositiveInfinity)]
    public void CalculateSizes_Should_IgnoreUnusableLayoutOrScale(float width, float height, float scale)
    {
        var sizes = GodotSubViewportResolution.CalculateSizes(new Vector2(width, height), new Vector2(scale, 1), 64, 4096);

        Assert.That(sizes, Is.Null);
    }

    /// <summary>验证超出整数范围的物理分辨率仍受像素上限约束。</summary>
    [Test]
    public void CalculateSizes_Should_ClampBeforeConvertingPhysicalSizeToInteger()
    {
        var sizes = GodotSubViewportResolution.CalculateSizes(new Vector2(320, 180), new Vector2(float.MaxValue, 1), 64, 4096);

        Assert.That(sizes, Is.EqualTo((new Vector2I(320, 180), new Vector2I(4096, 180))));
    }

    /// <summary>验证同步入口会拒绝 Godot 无法显示的像素下限和倒置的区间。</summary>
    [TestCase(1, 4096, "minPixels")]
    [TestCase(64, 63, "maxPixels")]
    public void Sync_Should_RejectInvalidPixelBounds(int minPixels, int maxPixels, string parameter)
    {
        Assert.That(() => GodotSubViewportResolution.Sync(host: null!, viewport: null, minPixels, maxPixels),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property(nameof(ArgumentOutOfRangeException.ParamName))
                .EqualTo(parameter));
    }

    /// <summary>验证缺少目标节点时同步不会触及原生运行时。</summary>
    [Test]
    public void Sync_Should_IgnoreMissingViewport()
    {
        Assert.That(() => GodotSubViewportResolution.Sync(host: null!, viewport: null), Throws.Nothing);
    }
}
