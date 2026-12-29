// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Gameplay.Timing;

namespace GFramework.Core.Tests.Time;

/// <summary>
///     验证 <see cref="FixedTimestepClock" /> 的步长累计、追帧上限、倍速、暂停、中途暂停与重置语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class FixedTimestepClockTests
{
    /// <summary>
    ///     验证非法构造参数与非法属性设置会被明确拒绝。
    /// </summary>
    [Test]
    public void Constructor_And_Properties_Should_RejectInvalidArguments()
    {
        var clock = new FixedTimestepClock();

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new FixedTimestepClock(0.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new FixedTimestepClock(-0.05));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new FixedTimestepClock(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new FixedTimestepClock(0.05, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.TimeScale = -1.0);
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.TimeScale = double.PositiveInfinity);
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(double.NaN));
            Assert.Throws<ArgumentNullException>(() => clock.Advance(0.05, null!));
        });
    }

    /// <summary>
    ///     验证跨帧累计、插值因子与总步数统计保持精确。
    /// </summary>
    [Test]
    public void Advance_Should_AccumulateAcrossFramesAndComputeInterpolationAlpha()
    {
        var clock = new FixedTimestepClock(stepSeconds: 0.05, maxStepsPerAdvance: 5);

        var first = clock.Advance(0.025);
        var alphaAfterFirst = clock.InterpolationAlpha;
        var second = clock.Advance(0.05);

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(0));
            Assert.That(alphaAfterFirst, Is.EqualTo(0.5).Within(1e-9));
            Assert.That(second, Is.EqualTo(1));
            Assert.That(clock.TotalSteps, Is.EqualTo(1));
            Assert.That(clock.ElapsedSimulationSeconds, Is.EqualTo(0.05).Within(1e-9));
            Assert.That(clock.InterpolationAlpha, Is.EqualTo(0.5).Within(1e-9));
        });
    }

    /// <summary>
    ///     验证大帧卡顿时受 <see cref="FixedTimestepClock.MaxStepsPerAdvance" /> 限制，并丢弃剩余溢出时间防止死亡螺旋。
    /// </summary>
    [Test]
    public void Advance_WhenFrameSpikes_Should_CapStepsAndDropOverflow()
    {
        var clock = new FixedTimestepClock(stepSeconds: 0.05, maxStepsPerAdvance: 3);

        var steps = clock.Advance(1.0);

        Assert.Multiple(() =>
        {
            Assert.That(steps, Is.EqualTo(3));
            Assert.That(clock.TotalSteps, Is.EqualTo(3));
            Assert.That(clock.Accumulator, Is.EqualTo(0.0));
            Assert.That(clock.InterpolationAlpha, Is.EqualTo(0.0));
        });
    }

    /// <summary>
    ///     验证时间倍率与暂停控制生效，且暂停或倍率为 0 时不修改累加器。
    /// </summary>
    [Test]
    public void Advance_Should_RespectTimeScaleAndPause()
    {
        var clock = new FixedTimestepClock(stepSeconds: 0.05, maxStepsPerAdvance: 5)
        {
            TimeScale = 2.0,
        };

        var doubledSteps = clock.Advance(0.05);
        clock.IsPaused = true;
        var pausedSteps = clock.Advance(0.1);
        clock.IsPaused = false;
        clock.TimeScale = 0.0;
        var zeroScaleSteps = clock.Advance(0.1);

        Assert.Multiple(() =>
        {
            Assert.That(doubledSteps, Is.EqualTo(2));
            Assert.That(pausedSteps, Is.EqualTo(0));
            Assert.That(zeroScaleSteps, Is.EqualTo(0));
            Assert.That(clock.TotalSteps, Is.EqualTo(2));
            Assert.That(clock.Accumulator, Is.EqualTo(0.0));
        });
    }

    /// <summary>
    ///     验证在回调版 <see cref="FixedTimestepClock.Advance(double, Action{double})" /> 中暂停时钟会立即中止同帧剩余步数。
    /// </summary>
    [Test]
    public void AdvanceWithCallback_WhenPausedMidFrame_Should_StopImmediately()
    {
        var clock = new FixedTimestepClock(stepSeconds: 0.05, maxStepsPerAdvance: 5);
        var executedDeltas = new List<double>();

        var steps = clock.Advance(0.25, dt =>
        {
            executedDeltas.Add(dt);
            if (executedDeltas.Count == 2)
            {
                clock.IsPaused = true;
            }
        });

        Assert.Multiple(() =>
        {
            Assert.That(steps, Is.EqualTo(2));
            Assert.That(executedDeltas, Has.Count.EqualTo(2));
            Assert.That(clock.TotalSteps, Is.EqualTo(2));
            Assert.That(clock.IsPaused, Is.True);
        });
    }

    /// <summary>
    ///     验证 <see cref="FixedTimestepClock.Reset" /> 可恢复存档步数与余量，并拒绝越界余量。
    /// </summary>
    [Test]
    public void Reset_Should_RestoreStateAndValidateBounds()
    {
        var clock = new FixedTimestepClock(stepSeconds: 0.05);
        clock.Reset(totalSteps: 120, accumulator: 0.02);

        Assert.Multiple(() =>
        {
            Assert.That(clock.TotalSteps, Is.EqualTo(120));
            Assert.That(clock.Accumulator, Is.EqualTo(0.02).Within(1e-9));
            Assert.That(clock.ElapsedSimulationSeconds, Is.EqualTo(6.0).Within(1e-9));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Reset(totalSteps: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Reset(totalSteps: 0, accumulator: 0.05));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Reset(totalSteps: 0, accumulator: -0.01));
        });
    }
}
