// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Godot.Vfx.Choreography;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Choreography;

/// <summary>
///     验证 <see cref="ActChoreography" /> 前后摇校验与时序摘要以及 <see cref="ActTargetDummyState" /> 的阻尼弹簧受击反馈。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ActTimingAndTargetDummyTests
{
    /// <summary>
    ///     验证合法的前摇与后摇窗口（含恰好等于总时长的边界）通过校验，且负数、非有限值及越界总和被拒绝。
    /// </summary>
    [Test]
    public void ActChoreography_Validate_Should_CheckWindupAndRecoveryBounds()
    {
        var validExactBoundary = new ActChoreography
        {
            ActId = "slash",
            DurationSeconds = 0.6d,
            WindupSeconds = 0.25d,
            RecoverySeconds = 0.35d,
        };
        var validDecimalRoundingBoundary = new ActChoreography
        {
            ActId = "quick_slash",
            DurationSeconds = 0.3d,
            WindupSeconds = 0.1d,
            RecoverySeconds = 0.2d,
        };
        Assert.Multiple(() =>
        {
            Assert.DoesNotThrow(() => validExactBoundary.Validate());
            Assert.DoesNotThrow(() => validDecimalRoundingBoundary.Validate());
            Assert.That(validDecimalRoundingBoundary.GetTimingSummary().DurationSeconds, Is.EqualTo(0.3d).Within(1e-9d));
        });

        var negativeWindup = new ActChoreography
        {
            ActId = "slash",
            DurationSeconds = 0.6d,
            WindupSeconds = -0.05d,
        };
        var nanRecovery = new ActChoreography
        {
            ActId = "slash",
            DurationSeconds = 0.6d,
            RecoverySeconds = double.NaN,
        };
        var overflowSum = new ActChoreography
        {
            ActId = "slash",
            DurationSeconds = 0.5d,
            WindupSeconds = 0.3d,
            RecoverySeconds = 0.25d,
        };

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => negativeWindup.Validate());
            Assert.Throws<ArgumentOutOfRangeException>(() => nanRecovery.Validate());
            Assert.Throws<ArgumentOutOfRangeException>(() => overflowSum.Validate());
        });
    }

    /// <summary>
    ///     验证 <see cref="ActChoreography.GetTimingSummary" /> 能对乱序节拍正确统计命中数、总节拍数、首次命中时刻与总顿帧时长。
    /// </summary>
    [Test]
    public void ActChoreography_GetTimingSummary_Should_ComputeMetricsAccurately()
    {
        var act = new ActChoreography
        {
            ActId = "combo_strike",
            DurationSeconds = 0.80d,
            WindupSeconds = 0.15d,
            RecoverySeconds = 0.25d,
            Beats =
            [
                new ActHitBeat(0.50d, VfxCueId: "finisher", HitstopSeconds: 0.06d, Trauma: 0.7f),
                new ActHitBeat(0.05d, VfxCueId: "telegraph", EventTag: "windup"),
                new ActHitBeat(0.22d, AudioCueId: "light_hit", Trauma: 0.3f),
                new ActHitBeat(0.35d, HitstopSeconds: 0.03d),
            ],
        };

        var summary = act.GetTimingSummary();

        Assert.Multiple(() =>
        {
            Assert.That(summary.ActId, Is.EqualTo("combo_strike"));
            Assert.That(summary.DurationSeconds, Is.EqualTo(0.80d).Within(1e-6d));
            Assert.That(summary.WindupSeconds, Is.EqualTo(0.15d).Within(1e-6d));
            Assert.That(summary.RecoverySeconds, Is.EqualTo(0.25d).Within(1e-6d));
            Assert.That(summary.HitCount, Is.EqualTo(3));
            Assert.That(summary.TotalBeatCount, Is.EqualTo(4));
            Assert.That(summary.FirstHitSeconds, Is.EqualTo(0.22d).Within(1e-6d));
            Assert.That(summary.TotalHitstopSeconds, Is.EqualTo(0.09d).Within(1e-6d));
        });

        var nonHitAct = new ActChoreography
        {
            ActId = "taunt",
            DurationSeconds = 0.40d,
            Beats = [new ActHitBeat(0.10d, VfxCueId: "sparkle", EventTag: "pose")],
        };

        var nonHitSummary = nonHitAct.GetTimingSummary();
        Assert.Multiple(() =>
        {
            Assert.That(nonHitSummary.HitCount, Is.EqualTo(0));
            Assert.That(nonHitSummary.TotalBeatCount, Is.EqualTo(1));
            Assert.That(nonHitSummary.FirstHitSeconds, Is.Null);
            Assert.That(nonHitSummary.TotalHitstopSeconds, Is.EqualTo(0d));
        });
    }

    /// <summary>
    ///     验证 <see cref="ActTargetDummyState" /> 的冲量响应、阻尼弹簧衰减、闪白衰减与复位静止行为。
    /// </summary>
    [Test]
    public void ActTargetDummyState_Should_RespondToImpulseDecaySmoothlyAndReset()
    {
        var dummy = new ActTargetDummyState();
        Assert.That(dummy.IsResting, Is.True);

        dummy.ApplyHit(impulse: 1.0f, flashSeconds: 0.10f);
        var initialSway = dummy.SwayRadians;
        var initialKnockback = dummy.KnockbackOffset;
        var initialFlash = dummy.FlashAmount;

        dummy.Step(0.05d);
        var midKnockback = dummy.KnockbackOffset;
        var midFlash = dummy.FlashAmount;

        dummy.Step(0.06d);
        var afterFlash = dummy.FlashAmount;

        // 即使单次步进较大时间间隔，解析阻尼弹簧仍保持稳定并收敛至静止。
        dummy.Step(4.0d);

        Assert.Multiple(() =>
        {
            Assert.That(initialSway, Is.GreaterThan(0f));
            Assert.That(initialKnockback, Is.GreaterThan(0f));
            Assert.That(initialFlash, Is.EqualTo(1.0f).Within(1e-4f));
            Assert.That(midKnockback, Is.GreaterThan(0f).And.LessThan(initialKnockback));
            Assert.That(midFlash, Is.EqualTo(0.5f).Within(1e-3f));
            Assert.That(afterFlash, Is.EqualTo(0f));
            Assert.That(dummy.IsResting, Is.True);
            Assert.That(dummy.SwayRadians, Is.EqualTo(0f));
            Assert.That(dummy.KnockbackOffset, Is.EqualTo(0f));
        });

        dummy.ApplyHit(impulse: -1.5f, flashSeconds: 0.08f);
        Assert.Multiple(() =>
        {
            Assert.That(dummy.IsResting, Is.False);
            Assert.That(dummy.SwayRadians, Is.LessThan(0f));
            Assert.That(dummy.KnockbackOffset, Is.LessThan(0f));
        });

        dummy.Reset();
        Assert.Multiple(() =>
        {
            Assert.That(dummy.IsResting, Is.True);
            Assert.That(dummy.SwayRadians, Is.EqualTo(0f));
            Assert.That(dummy.KnockbackOffset, Is.EqualTo(0f));
            Assert.That(dummy.FlashAmount, Is.EqualTo(0f));
        });
    }

    /// <summary>
    ///     验证无障碍减少动态模式下摆动与击退幅值按 25% 衰减，且受击闪白强度被干净封顶。
    /// </summary>
    [Test]
    public void ActTargetDummyState_Should_DampenMotionTo25PercentAndCapFlashUnderReducedMotion()
    {
        var full = new ActTargetDummyState();
        var reduced = new ActTargetDummyState();

        full.ApplyHit(impulse: 1.0f, flashSeconds: 0.12f, reducedMotion: false);
        reduced.ApplyHit(impulse: 1.0f, flashSeconds: 0.12f, reducedMotion: true);

        var fullFlashPeak = full.FlashAmount;
        var reducedFlashPeak = reduced.FlashAmount;

        full.Step(0.03d);
        reduced.Step(0.03d);

        Assert.Multiple(() =>
        {
            Assert.That(reduced.SwayRadians, Is.EqualTo(full.SwayRadians * 0.25f).Within(1e-4f));
            Assert.That(reduced.KnockbackOffset, Is.EqualTo(full.KnockbackOffset * 0.25f).Within(1e-4f));
            Assert.That(fullFlashPeak, Is.EqualTo(1.0f).Within(1e-4f));
            Assert.That(reducedFlashPeak, Is.GreaterThan(0f).And.LessThanOrEqualTo(0.35f));
        });

        // 减少动态下闪白持续时长被干净封顶，短时间后完全归零。
        reduced.Step(0.04d);
        Assert.That(reduced.FlashAmount, Is.EqualTo(0f));
    }

    /// <summary>
    ///     验证受击靶桩拒绝非有限冲量、非法闪白时长、非法步进增量及非法构造参数。
    /// </summary>
    [Test]
    public void ActTargetDummyState_Should_RejectInvalidInputsAndConfiguration()
    {
        var dummy = new ActTargetDummyState();

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => dummy.ApplyHit(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => dummy.ApplyHit(float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => dummy.ApplyHit(1f, flashSeconds: -0.01f));
            Assert.Throws<ArgumentOutOfRangeException>(() => dummy.ApplyHit(1f, flashSeconds: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => dummy.Step(-0.01d));
            Assert.Throws<ArgumentOutOfRangeException>(() => dummy.Step(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => dummy.Step(double.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new ActTargetDummyState(springStiffness: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new ActTargetDummyState(reducedMotionScale: 1.5f));
        });
    }
}
