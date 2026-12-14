// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Gameplay.Common.Feedback;

namespace GFramework.Core.Tests.Time;

/// <summary>
///     验证 <see cref="FeedbackDensityGovernor" /> 的滑动窗口计数、非对称平滑、缩放插值与参数校验行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class FeedbackDensityGovernorTests
{
    /// <summary>
    ///     验证稀疏状态下密度保持为 0，高密状态下按 RiseSeconds 快速爬升并在静默后按 FallSeconds 缓慢回落。
    /// </summary>
    [Test]
    public void Step_Should_ApplyAsymmetricRiseAndFallSmoothing()
    {
        var governor = new FeedbackDensityGovernor(new FeedbackDensityOptions
        {
            SparseEntityThreshold = 5,
            DenseEntityThreshold = 25,
            SparseEventsPerWindow = 10,
            DenseEventsPerWindow = 50,
            RiseSeconds = 0.25f,
            FallSeconds = 1.0f,
            WindowSeconds = 1.0,
        });

        Assert.That(governor.Step(0.1, activeEntityCount: 3), Is.EqualTo(0f));

        governor.RecordEvents(50);
        var risen = governor.Step(0.125, activeEntityCount: 25);
        Assert.That(risen, Is.EqualTo(0.5f).Within(1e-4f));

        governor.RecordEvents(50);
        var full = governor.Step(0.125, activeEntityCount: 25);
        Assert.That(full, Is.EqualTo(1f).Within(1e-4f));

        // 窗口过期后，按 FallSeconds = 1.0 缓慢下降。
        governor.Step(1.0, activeEntityCount: 0);
        Assert.That(governor.RecentEventCount, Is.EqualTo(0));
        Assert.That(governor.Density, Is.EqualTo(0f).Within(1e-4f));
    }

    /// <summary>
    ///     验证插值缩放、音频冷却拉长、增益压低、重置与非正增量时间的幂等语义。
    /// </summary>
    [Test]
    public void ScalingHelpers_AndReset_Should_BehaveDeterministically()
    {
        var governor = new FeedbackDensityGovernor();
        governor.Step(0.15, activeEntityCount: 24);
        Assert.That(governor.Density, Is.EqualTo(0.5f).Within(1e-4f));

        Assert.Multiple(() =>
        {
            Assert.That(governor.ScaleBetween(1.0f, 0.3f), Is.EqualTo(0.65f).Within(1e-4f));
            Assert.That(governor.ComputeAudioIntervalMsec(50, 140), Is.EqualTo(120UL));
            Assert.That(governor.ComputeGainAttenuationDb(6f), Is.EqualTo(-3f).Within(1e-4f));
            Assert.That(governor.Step(0.0, activeEntityCount: 100), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(governor.Step(-0.2, activeEntityCount: 100), Is.EqualTo(0.5f).Within(1e-4f));
        });

        governor.Reset();
        Assert.Multiple(() =>
        {
            Assert.That(governor.Density, Is.EqualTo(0f));
            Assert.That(governor.RecentEventCount, Is.EqualTo(0));
        });
    }

    /// <summary>
    ///     验证非法配置阈值或平滑时长被构造函数拒绝。
    /// </summary>
    [Test]
    public void Constructor_Should_RejectInvalidOptions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new FeedbackDensityGovernor(new FeedbackDensityOptions
            {
                SparseEntityThreshold = 10,
                DenseEntityThreshold = 10,
            }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new FeedbackDensityGovernor(new FeedbackDensityOptions
            {
                RiseSeconds = 0f,
            }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new FeedbackDensityGovernor(new FeedbackDensityOptions
            {
                WindowSeconds = double.NaN,
            }));
    }

    /// <summary>
    ///     验证跨帧超大事件累计与音频间隔拉长在边界值下饱和而不发生整数溢出回绕。
    /// </summary>
    [Test]
    public void OverflowBoundaries_Should_SaturateWithoutWraparound()
    {
        var governor = new FeedbackDensityGovernor(new FeedbackDensityOptions
        {
            SparseEventsPerWindow = 100,
            DenseEventsPerWindow = 1_500_000_000,
            WindowSeconds = 1.0,
            RiseSeconds = 0.05f,
            FallSeconds = 0.05f,
        });

        governor.RecordEvents(1_500_000_000);
        governor.Step(0.1, activeEntityCount: 0);
        governor.RecordEvents(1_500_000_000);
        governor.Step(0.1, activeEntityCount: 0);

        Assert.Multiple(() =>
        {
            Assert.That(governor.RecentEventCount, Is.EqualTo(int.MaxValue));
            Assert.That(governor.Density, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(governor.ComputeAudioIntervalMsec(ulong.MaxValue, 1UL), Is.EqualTo(ulong.MaxValue));
        });

        governor.Step(2.0, activeEntityCount: 0);
        Assert.Multiple(() =>
        {
            Assert.That(governor.RecentEventCount, Is.EqualTo(0));
            Assert.That(governor.Density, Is.EqualTo(0f).Within(1e-4f));
        });
    }
}
