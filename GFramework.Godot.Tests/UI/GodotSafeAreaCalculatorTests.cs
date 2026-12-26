// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.UI;
using Godot;

namespace GFramework.Godot.Tests.UI;

/// <summary>
///     验证 <see cref="GodotSafeAreaCalculator" /> 与 <see cref="SafeAreaInsets" /> 的四边边距、自定义内边距叠加及视口缩放计算。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotSafeAreaCalculatorTests
{
    /// <summary>验证典型刘海屏安全矩形的四边计算、单边开关与自定义内边距叠加。</summary>
    [Test]
    public void CalculateInsets_ShouldComputeEdgesApplyTogglesAndAddExtraPadding()
    {
        var display = new Vector2I(1170, 2532);
        var safeRect = new Rect2I(0, 141, 1170, 2289);

        var full = GodotSafeAreaCalculator.CalculateInsets(safeRect, display, SafeAreaInsets.Uniform(12));
        var topOnly = GodotSafeAreaCalculator.CalculateInsets(
            safeRect,
            display,
            new SafeAreaInsets(4, 8, 4, 8),
            applyLeft: false,
            applyTop: true,
            applyRight: false,
            applyBottom: false);

        Assert.Multiple(() =>
        {
            Assert.That(full, Is.EqualTo(new SafeAreaInsets(12, 153, 12, 114)));
            Assert.That(topOnly, Is.EqualTo(new SafeAreaInsets(4, 149, 4, 8)));
        });
    }

    /// <summary>验证物理像素安全区在不同逻辑视口尺寸下按比例缩放并四舍五入，以及无效尺寸下的安全退化。</summary>
    [Test]
    public void CalculateScaledInsets_ShouldScaleProportionallyAndHandleDegenerateDimensions()
    {
        var display = new Vector2I(2400, 1080);
        var safeRect = new Rect2I(120, 40, 2160, 1000);
        var viewport = new Vector2(1200f, 540f);

        var scaled = GodotSafeAreaCalculator.CalculateScaledInsets(safeRect, display, viewport, new SafeAreaInsets(10, 0, 10, 0));
        var invalid = GodotSafeAreaCalculator.CalculateInsets(new Rect2I(0, 0, 0, 0), new Vector2I(0, 0), new SafeAreaInsets(5, 6, 7, 8));

        Assert.Multiple(() =>
        {
            Assert.That(scaled, Is.EqualTo(new SafeAreaInsets(70, 20, 70, 20)));
            Assert.That(invalid, Is.EqualTo(new SafeAreaInsets(5, 6, 7, 8)));
        });
    }
}
