// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;
using NUnit.Framework;

namespace GFramework.Core.Tests.Diagnostics;

/// <summary>
///     验证 <see cref="RuntimePerformanceMonitor" /> 的复合告警独立计数与订阅方异常隔离行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class RuntimePerformanceMonitorHardeningTests
{
    /// <summary>
    ///     验证同帧同时触发严重帧尖刺与阶段超预算时，两类告警及计数器均被完整记录而非被早退吞掉。
    /// </summary>
    [Test]
    public void RecordFrame_WhenSevereSpikeAndScopeBudgetOccurTogether_ShouldRecordBothAlertKinds()
    {
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            DetailedScopesEnabled = true,
            GcTrackingEnabled = false,
            StartupWarmupFrames = 0,
            SpikeFrameMs = 30.0,
            SevereSpikeFrameMs = 50.0,
            ScopeBudgetMs = 10.0,
        });

        var raisedKinds = new List<PerformanceAlertKind>();
        monitor.AlertRaised += (_, e) => raisedKinds.Add(e.Alert.Kind);

        var twentyMsTicks = (long)(Stopwatch.Frequency * 0.020);
        monitor.RecordScope("simulation.step", twentyMsTicks);
        monitor.RecordFrame(0.060);

        var snapshot = monitor.CaptureSnapshot();
        Assert.Multiple(() =>
        {
            Assert.That(raisedKinds, Does.Contain(PerformanceAlertKind.SevereFrameSpike));
            Assert.That(raisedKinds, Does.Contain(PerformanceAlertKind.ScopeBudgetExceeded));
            Assert.That(snapshot.Gauges["alerts.severe_frame_spike"], Is.EqualTo(1));
            Assert.That(snapshot.Gauges["alerts.scope_budget_exceeded"], Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证单个 <see cref="RuntimePerformanceMonitor.AlertRaised" /> 订阅方抛异常不会中断帧监控或阻断其他订阅方。
    /// </summary>
    [Test]
    public void AlertRaised_WhenFirstSubscriberThrows_ShouldStillNotifySecondSubscriber()
    {
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            StartupWarmupFrames = 0,
            SpikeFrameMs = 20.0,
            SevereSpikeFrameMs = 40.0,
        });

        var secondNotified = 0;
        monitor.AlertRaised += (_, _) => throw new InvalidOperationException("listener failure");
        monitor.AlertRaised += (_, _) => secondNotified++;

        Assert.DoesNotThrow(() => monitor.RecordFrame(0.050));
        Assert.That(secondNotified, Is.EqualTo(1));
    }
}
