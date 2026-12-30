// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Vfx.Text;
using Godot;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Text;

/// <summary>
///     验证 <see cref="GodotWorldTextOverlay" /> 世界空间飘字的水平居中偏移计算逻辑。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotWorldTextOverlayTests
{
    /// <summary>
    ///     验证正有限文本宽度会将绘制起点左移半宽以实现以目标点为中心的水平对齐，
    ///     且零值、负值或非有限宽度安全回退为原始中心坐标。
    /// </summary>
    [Test]
    public void ComputeCenteredDrawOrigin_ShouldShiftByHalfWidthForPositiveFiniteWidths()
    {
        var center = new Vector2(120f, 80f);

        Assert.Multiple(() =>
        {
            Assert.That(GodotWorldTextOverlay.ComputeCenteredDrawOrigin(center, 64f), Is.EqualTo(new Vector2(88f, 80f)));
            Assert.That(GodotWorldTextOverlay.ComputeCenteredDrawOrigin(center, 0f), Is.EqualTo(center));
            Assert.That(GodotWorldTextOverlay.ComputeCenteredDrawOrigin(center, -12f), Is.EqualTo(center));
            Assert.That(GodotWorldTextOverlay.ComputeCenteredDrawOrigin(center, float.NaN), Is.EqualTo(center));
            Assert.That(GodotWorldTextOverlay.ComputeCenteredDrawOrigin(center, float.PositiveInfinity), Is.EqualTo(center));
        });
    }

    /// <summary>验证原生 DrawStringOutline 尺寸解析逻辑。</summary>
    [Test]
    public void ResolveStringOutlineSize_Should_HonorExplicitSizeAndToggleFallback()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotWorldTextOverlay.ResolveStringOutlineSize(useStringOutline: false, outlineSizePx: 0, fallbackThicknessPx: 2f), Is.Zero);
            Assert.That(GodotWorldTextOverlay.ResolveStringOutlineSize(useStringOutline: false, outlineSizePx: 3, fallbackThicknessPx: 1f), Is.EqualTo(3));
            Assert.That(GodotWorldTextOverlay.ResolveStringOutlineSize(useStringOutline: true, outlineSizePx: 0, fallbackThicknessPx: 2.4f), Is.EqualTo(2));
            Assert.That(GodotWorldTextOverlay.ResolveStringOutlineSize(useStringOutline: true, outlineSizePx: 64, fallbackThicknessPx: 1f), Is.EqualTo(32));
        });
    }

    /// <summary>验证弹性过冲弹出缩放曲线在起步、过冲峰值、稳定阶段与减少动态模式下的输出。</summary>
    [Test]
    public void EvaluateOvershootPopScale_Should_OvershootThenSettleAndRespectReducedMotion()
    {
        var atStart = GodotWorldTextOverlay.EvaluateOvershootPopScale(0f, startScale: 0.65f, peakScale: 1.35f, popDurationNormalized: 0.22f);
        var atPeak = GodotWorldTextOverlay.EvaluateOvershootPopScale(0.22f * 0.45f, startScale: 0.65f, peakScale: 1.35f, popDurationNormalized: 0.22f);
        var atSettled = GodotWorldTextOverlay.EvaluateOvershootPopScale(0.25f, startScale: 0.65f, peakScale: 1.35f, popDurationNormalized: 0.22f);
        var reduced = GodotWorldTextOverlay.EvaluateOvershootPopScale(0.05f, startScale: 0.65f, peakScale: 1.35f, popDurationNormalized: 0.22f, reducedMotion: true);

        Assert.Multiple(() =>
        {
            Assert.That(atStart, Is.EqualTo(0.65f).Within(1e-4f));
            Assert.That(atPeak, Is.EqualTo(1.35f).Within(1e-4f));
            Assert.That(atSettled, Is.EqualTo(1.0f).Within(1e-4f));
            Assert.That(reduced, Is.EqualTo(1.0f).Within(1e-4f));
        });
    }

    /// <summary>验证 HUD 避让矩形推离与视口边界夹取逻辑。</summary>
    [Test]
    public void NudgeOutsideAvoidRects_Should_EvadeHudRectsAndStayWithinViewport()
    {
        var viewport = new Rect2(0, 0, 1280, 720);
        var topHud = new Rect2(0, 0, 1280, 80);
        var overlappingText = new Rect2(400, 60, 80, 24);

        var nudged = GodotWorldTextOverlay.NudgeOutsideAvoidRects(
            overlappingText,
            [topHud],
            viewport,
            paddingPx: 6f);
        var baselineNudged = GodotWorldTextOverlay.NudgeBaselineOriginOutsideAvoidRects(
            new Vector2(400, 84),
            new Vector2(80, 24),
            [topHud],
            viewport,
            paddingPx: 6f);

        Assert.Multiple(() =>
        {
            Assert.That(nudged.Intersects(topHud.Grow(5.9f)), Is.False);
            Assert.That(nudged.Position.Y, Is.GreaterThanOrEqualTo(86f - 1e-3f));
            Assert.That(nudged.End.Y, Is.LessThanOrEqualTo(viewport.End.Y));
            Assert.That(baselineNudged.Y, Is.GreaterThanOrEqualTo(110f - 1e-3f));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotWorldTextControlLayer.ComputeViewportSpaceDrawTransform" /> 能精确抵消父级 HUD
    ///     平移与非均匀缩放画布变换，并在奇异或非有限变换输入下安全回退为单位矩阵。
    /// </summary>
    [Test]
    public void ComputeViewportSpaceDrawTransform_Should_CancelControlCanvasTransformAndGuardSingularMatrices()
    {
        var translatedAndScaled = new Transform2D(
            new Vector2(2f, 0f),
            new Vector2(0f, 1.5f),
            new Vector2(120f, 48f));
        var drawTransform = GodotWorldTextControlLayer.ComputeViewportSpaceDrawTransform(translatedAndScaled);
        var composed = translatedAndScaled * drawTransform;
        var viewportPoint = new Vector2(360f, 210f);
        var renderedViewportPoint = translatedAndScaled * (drawTransform * viewportPoint);

        var singular = new Transform2D(Vector2.Zero, new Vector2(0f, 1f), new Vector2(10f, 20f));
        var nonFinite = new Transform2D(new Vector2(float.NaN, 0f), new Vector2(0f, 1f), Vector2.Zero);

        Assert.Multiple(() =>
        {
            Assert.That(renderedViewportPoint.X, Is.EqualTo(viewportPoint.X).Within(1e-4f));
            Assert.That(renderedViewportPoint.Y, Is.EqualTo(viewportPoint.Y).Within(1e-4f));
            Assert.That(composed.X.X, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(composed.X.Y, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(composed.Y.X, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(composed.Y.Y, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(composed.Origin.X, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(composed.Origin.Y, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(GodotWorldTextControlLayer.ComputeViewportSpaceDrawTransform(singular), Is.EqualTo(Transform2D.Identity));
            Assert.That(GodotWorldTextControlLayer.ComputeViewportSpaceDrawTransform(nonFinite), Is.EqualTo(Transform2D.Identity));
        });
    }
}
