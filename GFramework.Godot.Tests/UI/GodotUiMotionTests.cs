// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.UI;
using Godot;

namespace GFramework.Godot.Tests.UI;

/// <summary>
///     验证 <see cref="GodotUiMotion" /> 与 <see cref="GodotUiMotionOptions" /> 的减少动态时间解析、
///     交错延迟计算、参数规范化与空引用守卫。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotUiMotionTests
{
    /// <summary>
    ///     验证 <see cref="GodotUiMotion.ResolveEffectiveDuration" /> 与 <see cref="GodotUiMotion.ComputeStaggerDelay" />
    ///     在减少动态模式或非法输入下归零，正常输入下按比例计算。
    /// </summary>
    [Test]
    public void DurationAndStaggerHelpers_Should_RespectReducedMotionAndGuardInvalidInputs()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotUiMotion.ResolveEffectiveDuration(0.22, reducedMotion: false), Is.EqualTo(0.22));
            Assert.That(GodotUiMotion.ResolveEffectiveDuration(0.22, reducedMotion: true), Is.Zero);
            Assert.That(GodotUiMotion.ResolveEffectiveDuration(-0.1, reducedMotion: false), Is.Zero);
            Assert.That(GodotUiMotion.ResolveEffectiveDuration(double.NaN, reducedMotion: false), Is.Zero);
            Assert.That(GodotUiMotion.ResolveEffectiveDuration(double.PositiveInfinity, reducedMotion: false), Is.Zero);

            Assert.That(GodotUiMotion.ComputeStaggerDelay(0, 0.035, reducedMotion: false), Is.Zero);
            Assert.That(GodotUiMotion.ComputeStaggerDelay(3, 0.035, reducedMotion: false), Is.EqualTo(0.105).Within(0.0001));
            Assert.That(GodotUiMotion.ComputeStaggerDelay(3, 0.035, reducedMotion: true), Is.Zero);
            Assert.That(GodotUiMotion.ComputeStaggerDelay(-1, 0.035, reducedMotion: false), Is.Zero);
            Assert.That(GodotUiMotion.ComputeStaggerDelay(2, double.NaN, reducedMotion: false), Is.Zero);
        });
    }

    /// <summary>
    ///     验证透明度钳制、缩放规范化、终态调制色保色与 <see cref="GodotUiMotionOptions" /> 默认配置。
    /// </summary>
    [Test]
    public void NormalizationHelpersAndOptionsDefaults_Should_ProduceSafeValues()
    {
        var options = new GodotUiMotionOptions();
        var transparentTint = new Color(0.2f, 0.6f, 0.9f, 0f);
        var translucentTint = new Color(0.2f, 0.6f, 0.9f, 0.75f);

        Assert.Multiple(() =>
        {
            Assert.That(GodotUiMotion.ClampAlpha(-0.5f), Is.Zero);
            Assert.That(GodotUiMotion.ClampAlpha(1.5f), Is.EqualTo(1f));
            Assert.That(GodotUiMotion.ClampAlpha(float.NaN), Is.Zero);
            Assert.That(GodotUiMotion.NormalizeScale(0f), Is.EqualTo(1f));
            Assert.That(GodotUiMotion.NormalizeScale(-0.5f), Is.EqualTo(1f));
            Assert.That(GodotUiMotion.NormalizeScale(float.NaN), Is.EqualTo(1f));
            Assert.That(GodotUiMotion.NormalizeScale(0.95f), Is.EqualTo(0.95f));

            Assert.That(GodotUiMotion.ComputeRestingModulate(transparentTint), Is.EqualTo(new Color(0.2f, 0.6f, 0.9f, 1f)));
            Assert.That(GodotUiMotion.ComputeRestingModulate(translucentTint), Is.EqualTo(translucentTint));

            Assert.That(options.ReducedMotion, Is.False);
            Assert.That(options.DurationSeconds, Is.EqualTo(0.20));
            Assert.That(options.OffsetY, Is.EqualTo(14f));
            Assert.That(options.InitialAlpha, Is.Zero);
            Assert.That(options.InitialScale, Is.EqualTo(0.94f));
            Assert.That(options.StaggerStepSeconds, Is.EqualTo(0.035));
            Assert.That(options.Transition, Is.EqualTo(Tween.TransitionType.Cubic));
            Assert.That(options.Ease, Is.EqualTo(Tween.EaseType.Out));
        });
    }

    /// <summary>
    ///     验证传入 <see langword="null" /> 控件、选项或序列时立即抛出 <see cref="ArgumentNullException" />。
    /// </summary>
    [Test]
    public void MotionEntryPoints_WhenArgumentsNull_Should_ThrowArgumentNullException()
    {
        var options = new GodotUiMotionOptions();
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => GodotUiMotion.AnimateEntrance(null!));
            Assert.Throws<ArgumentNullException>(() => GodotUiMotion.AnimateEntrance(null!, options));
            Assert.Throws<ArgumentNullException>(() => GodotUiMotion.AnimatePopup(null!));
            Assert.Throws<ArgumentNullException>(() => GodotUiMotion.AnimatePopup(null!, options));
            Assert.Throws<ArgumentNullException>(() => GodotUiMotion.StaggerReveal(null!));
            Assert.Throws<ArgumentNullException>(() => GodotUiMotion.PulseHighlight(null!, Colors.White, Colors.White));
        });
    }
}
