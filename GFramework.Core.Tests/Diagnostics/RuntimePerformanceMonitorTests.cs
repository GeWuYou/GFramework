// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;
using Microsoft.Extensions.Logging;

namespace GFramework.Core.Tests.Diagnostics;

/// <summary>
///     验证 <see cref="RuntimePerformanceMonitor" /> 的滚动统计、告警看门狗与冷却抑制契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class RuntimePerformanceMonitorTests
{
    /// <summary>
    ///     验证尖峰告警、冷却限流、多源抑制与恢复宽限期行为。
    /// </summary>
    [Test]
    public void RecordFrame_ShouldRaiseAlertsWithCooldownAndRespectSuppressions()
    {
        var alerts = new List<PerformanceAlert>();
        var logger = new RecordingLogger();
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            DetailedScopesEnabled = true,
            GcTrackingEnabled = false,
            AutoLogWarnings = true,
            RollingWindowFrames = 30,
            SpikeFrameMs = 30.0,
            SevereSpikeFrameMs = 50.0,
            SustainedAvgFrameMs = 20.0,
            SustainedDurationSeconds = 0.5,
            SpikeAlertCooldownSeconds = 2.0,
            SustainedAlertCooldownSeconds = 5.0,
        }, logger);
        monitor.AlertRaised += (_, e) => alerts.Add(e.Alert);

        for (var i = 0; i < 20; i++)
        {
            monitor.RecordScope("update", Stopwatch.Frequency / 500);
            monitor.RecordFrame(0.012);
        }

        Assert.That(alerts, Is.Empty);

        monitor.RecordFrame(0.060);
        Assert.That(alerts, Has.Count.EqualTo(1));
        Assert.That(alerts[0].Kind, Is.EqualTo(PerformanceAlertKind.SevereFrameSpike));
        Assert.That(logger.WarningCount, Is.EqualTo(1));

        monitor.RecordFrame(0.060);
        Assert.That(alerts, Has.Count.EqualTo(1));

        monitor.Suppress("scene_transition");
        Assert.That(monitor.IsSuppressed, Is.True);
        Assert.That(monitor.IsDetailedScopeSamplingActive, Is.False);
        for (var i = 0; i < 60; i++)
        {
            monitor.RecordFrame(0.100);
        }

        Assert.That(alerts, Has.Count.EqualTo(1));

        monitor.Resume("scene_transition");
        monitor.RecordFrame(0.080);
        monitor.RecordFrame(0.080);
        Assert.That(alerts, Has.Count.EqualTo(1));

        var snapshot = monitor.CaptureSnapshot();
        Assert.That(snapshot.TotalFrames, Is.EqualTo(22));
        Assert.That(snapshot.P95FrameMs, Is.GreaterThanOrEqualTo(snapshot.AverageFrameMs));
        Assert.That(snapshot.Scopes, Has.Count.EqualTo(1));
        Assert.That(snapshot.Scopes[0].Name, Is.EqualTo("update"));
        Assert.That(RuntimePerformanceMonitor.FormatSummary(snapshot), Does.Contain("Performance Summary"));
    }

    /// <summary>
    ///     验证持续高帧耗时触发持续劣化告警，且 <see cref="RuntimePerformanceMonitor.Reset" /> 清空全部状态。
    /// </summary>
    [Test]
    public void RecordFrame_SustainedHighFrameTime_ShouldRaiseSustainedDegradationAndResetCleanly()
    {
        var alerts = new List<PerformanceAlert>();
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            SpikeFrameMs = 80.0,
            SevereSpikeFrameMs = 100.0,
            SustainedAvgFrameMs = 22.0,
            SustainedDurationSeconds = 0.5,
            SustainedAlertCooldownSeconds = 5.0,
        });
        monitor.AlertRaised += (_, e) => alerts.Add(e.Alert);

        for (var i = 0; i < 40; i++)
        {
            monitor.RecordFrame(0.025);
        }

        Assert.That(alerts.Exists(a => a.Kind == PerformanceAlertKind.SustainedDegradation), Is.True);

        monitor.Reset();
        var afterReset = monitor.CaptureSnapshot();
        Assert.That(afterReset.TotalFrames, Is.Zero);
        Assert.That(afterReset.TotalAlertCount, Is.Zero);
        Assert.That(afterReset.RecentAlerts, Is.Empty);
    }

    /// <summary>
    ///     验证 <see cref="RuntimePerformanceMonitor.Options" /> 返回独立副本，且热更新窗口与告警上限会生效。
    /// </summary>
    [Test]
    public void Options_AndConfigureResize_ShouldReturnDetachedCopyAndResizeBuffers()
    {
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            RollingWindowFrames = 30,
            MaxAlertHistory = 32,
            SpikeFrameMs = 30.0,
            SpikeAlertCooldownSeconds = 0.0,
        });

        var copy = monitor.Options;
        copy.Enabled = false;
        Assert.That(monitor.Options.Enabled, Is.True);

        for (var i = 0; i < 20; i++)
        {
            monitor.RecordFrame(0.016);
        }

        monitor.Configure(o =>
        {
            o.RollingWindowFrames = 60;
            o.MaxAlertHistory = 16;
        });

        Assert.That(monitor.Options.RollingWindowFrames, Is.EqualTo(60));
        Assert.That(monitor.Options.MaxAlertHistory, Is.EqualTo(16));
        Assert.That(monitor.CaptureSnapshot().SampledFrames, Is.EqualTo(20));
    }

    /// <summary>
    ///     验证关闭监控开关后不记录帧且不触发告警。
    /// </summary>
    [Test]
    public void Configure_Disabled_ShouldSkipSampling()
    {
        var monitor = new RuntimePerformanceMonitor();
        monitor.Configure(o => o.Enabled = false);

        using (monitor.BeginScope("step"))
        {
        }

        monitor.RecordFrame(0.100);
        var snap = monitor.CaptureSnapshot();
        Assert.That(monitor.IsEnabled, Is.False);
        Assert.That(snap.TotalFrames, Is.Zero);
        Assert.That(snap.TotalAlertCount, Is.Zero);
    }

    /// <summary>
    ///     验证非法浮点阈值规范化、禁用清除待提交阶段耗时以及多行阶段名在单行告警日志中的清洗行为。
    /// </summary>
    [Test]
    public void Configure_NaNDisableAndMultilineScope_ShouldNormalizeResetAndKeepSingleLineMessage()
    {
        var alerts = new List<PerformanceAlert>();
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            DetailedScopesEnabled = true,
            ScopeBudgetMs = 10.0,
            SpikeAlertCooldownSeconds = 0.2,
        });
        monitor.AlertRaised += (_, e) => alerts.Add(e.Alert);

        monitor.Configure(o =>
        {
            o.SpikeAlertCooldownSeconds = double.NaN;
            o.SpikeFrameMs = double.PositiveInfinity;
        });
        Assert.That(double.IsFinite(monitor.Options.SpikeAlertCooldownSeconds), Is.True);
        Assert.That(double.IsFinite(monitor.Options.SpikeFrameMs), Is.True);

        monitor.RecordScope("stale.scope", Stopwatch.Frequency / 20);
        monitor.Configure(o => o.Enabled = false);
        monitor.Configure(o => o.Enabled = true);
        monitor.RecordFrame(0.016);
        Assert.That(alerts, Is.Empty);

        const string multilineScope = "sim\nstep\r";
        monitor.RecordScope(multilineScope, Stopwatch.Frequency / 20);
        monitor.RecordFrame(0.016);
        Assert.That(alerts, Has.Count.EqualTo(1));
        Assert.That(alerts[0].TopScopeName, Is.EqualTo(multilineScope));
        Assert.That(alerts[0].Message, Does.Not.Contain("\n"));
        Assert.That(alerts[0].Message, Does.Not.Contain("\r"));
    }

    /// <summary>
    ///     验证 GC 分配尖峰告警在消息与格式化告警行中输出托管分配字节，并在快照指标与摘要中累计记录峰值、总计与分类告警计数。
    /// </summary>
    [Test]
    public void GcSpike_ShouldIncludeAllocationDetailsCumulativeGaugesAndResetCleanly()
    {
        var alerts = new List<PerformanceAlert>();
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            GcTrackingEnabled = true,
            GcAllocAlertBytesPerFrame = 32 * 1024,
            SpikeFrameMs = 100.0,
            SevereSpikeFrameMs = 200.0,
            SpikeAlertCooldownSeconds = 0.2,
        });
        monitor.AlertRaised += (_, e) => alerts.Add(e.Alert);

        monitor.RecordFrame(0.016);
        var burst = new byte[96 * 1024];
        GC.KeepAlive(burst);
        monitor.RecordFrame(0.016);

        Assert.That(alerts, Has.Count.EqualTo(1));
        Assert.That(alerts[0].Kind, Is.EqualTo(PerformanceAlertKind.GcSpike));
        Assert.That(alerts[0].Message, Does.Contain("gc="));
        Assert.That(alerts[0].Message, Does.Contain("alloc="));

        var snapshot = monitor.CaptureSnapshot();
        var formattedLine = RuntimePerformanceMonitor.FormatAlertLine(alerts[0], snapshot);
        Assert.That(formattedLine, Does.Contain("alloc="));
        Assert.That(snapshot.Gauges["gc.peak_alloc_bytes"], Is.GreaterThanOrEqualTo(96 * 1024));
        Assert.That(snapshot.Gauges["gc.total_alloc_bytes"], Is.GreaterThanOrEqualTo(96 * 1024));
        Assert.That(snapshot.Gauges["alerts.gc_spike"], Is.EqualTo(1.0));

        var summary = RuntimePerformanceMonitor.FormatSummary(snapshot);
        Assert.That(summary, Does.Contain("alloc_peak="));
        Assert.That(summary, Does.Contain("alloc_total="));
        Assert.That(summary, Does.Contain("Alerts"));
        Assert.That(summary, Does.Contain("gc=1"));

        monitor.Reset();
        var afterReset = monitor.CaptureSnapshot();
        Assert.That(afterReset.Gauges["gc.peak_alloc_bytes"], Is.Zero);
        Assert.That(afterReset.Gauges["gc.total_alloc_bytes"], Is.Zero);
        Assert.That(afterReset.Gauges["alerts.gc_spike"], Is.Zero);
    }

    /// <summary>
    ///     验证 <see cref="RuntimePerformanceOptions.StartupWarmupFrames" /> 在预热期内忽略卡顿样本与阶段耗时，
    ///     并在预热结束后恢复采样且在 <see cref="RuntimePerformanceMonitor.Reset" /> 后重新进入预热。
    /// </summary>
    [Test]
    public void StartupWarmupFrames_ShouldIgnoreWarmupFramesAndRearmOnReset()
    {
        var alerts = new List<PerformanceAlert>();
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            DetailedScopesEnabled = true,
            StartupWarmupFrames = 5,
            SpikeFrameMs = 30.0,
            SevereSpikeFrameMs = 50.0,
            SpikeAlertCooldownSeconds = 0.2,
        });
        monitor.AlertRaised += (_, e) => alerts.Add(e.Alert);

        for (var i = 0; i < 5; i++)
        {
            monitor.RecordScope("cold.boot", Stopwatch.Frequency / 10);
            monitor.RecordFrame(0.120);
        }

        var duringWarmup = monitor.CaptureSnapshot();
        Assert.Multiple(() =>
        {
            Assert.That(duringWarmup.TotalFrames, Is.Zero);
            Assert.That(duringWarmup.SampledFrames, Is.Zero);
            Assert.That(duringWarmup.Scopes, Is.Empty);
            Assert.That(alerts, Is.Empty);
        });

        monitor.RecordFrame(0.120);
        Assert.Multiple(() =>
        {
            Assert.That(monitor.CaptureSnapshot().TotalFrames, Is.EqualTo(1));
            Assert.That(alerts, Has.Count.EqualTo(1));
            Assert.That(alerts[0].Kind, Is.EqualTo(PerformanceAlertKind.SevereFrameSpike));
        });

        monitor.Reset();
        alerts.Clear();
        for (var i = 0; i < 5; i++)
        {
            monitor.RecordFrame(0.120);
        }

        Assert.Multiple(() =>
        {
            Assert.That(monitor.CaptureSnapshot().TotalFrames, Is.Zero);
            Assert.That(alerts, Is.Empty);
        });

        monitor.RecordFrame(0.016);
        Assert.That(monitor.CaptureSnapshot().TotalFrames, Is.EqualTo(1));
    }

    /// <summary>
    ///     验证 <see cref="RuntimePerformanceOptions.StartupWarmupFrames" /> 的范围钳制与
    ///     <see cref="RuntimePerformanceMonitor.Configure" /> 热调整语义（启动前可延展或缩减，已有采样帧后不再重新预热）。
    /// </summary>
    [Test]
    public void StartupWarmupFrames_ConfigureAdjustmentAndClamping_ShouldFollowContract()
    {
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            StartupWarmupFrames = -25,
        });
        Assert.That(monitor.Options.StartupWarmupFrames, Is.Zero);

        monitor.Configure(o => o.StartupWarmupFrames = 9999);
        Assert.That(monitor.Options.StartupWarmupFrames, Is.EqualTo(600));

        // 缩减剩余预热帧数到 3 帧。
        monitor.Configure(o => o.StartupWarmupFrames = 3);
        monitor.RecordFrame(0.100);
        Assert.That(monitor.CaptureSnapshot().TotalFrames, Is.Zero);

        // 尚未产生正式帧时提高预热帧数（3 -> 5），应继续预热 4 帧（总计 5 帧）。
        monitor.Configure(o => o.StartupWarmupFrames = 5);
        for (var i = 0; i < 4; i++)
        {
            monitor.RecordFrame(0.100);
        }

        Assert.That(monitor.CaptureSnapshot().TotalFrames, Is.Zero);

        // 第 6 帧开始计入正式采样。
        monitor.RecordFrame(0.016);
        Assert.That(monitor.CaptureSnapshot().TotalFrames, Is.EqualTo(1));

        // 已有正式采样帧后调高预热帧数，不应中断当前稳态监控。
        monitor.Configure(o => o.StartupWarmupFrames = 20);
        monitor.RecordFrame(0.016);
        Assert.That(monitor.CaptureSnapshot().TotalFrames, Is.EqualTo(2));
    }

    /// <summary>
    ///     验证预热开始后调低 <see cref="RuntimePerformanceOptions.StartupWarmupFrames" /> 会正确扣减已跳过的预热帧数。
    /// </summary>
    [Test]
    public void StartupWarmupFrames_DecreaseMidWarmup_ShouldSubtractAlreadySkippedFrames()
    {
        var endedEarly = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            StartupWarmupFrames = 5,
        });
        endedEarly.RecordFrame(0.100);
        endedEarly.RecordFrame(0.100);
        endedEarly.Configure(o => o.StartupWarmupFrames = 2);
        endedEarly.RecordFrame(0.016);
        Assert.That(endedEarly.CaptureSnapshot().TotalFrames, Is.EqualTo(1));

        var partialDecrease = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            StartupWarmupFrames = 5,
        });
        partialDecrease.RecordFrame(0.100);
        partialDecrease.RecordFrame(0.100);
        partialDecrease.Configure(o => o.StartupWarmupFrames = 4);
        partialDecrease.RecordFrame(0.100);
        partialDecrease.RecordFrame(0.100);
        Assert.That(partialDecrease.CaptureSnapshot().TotalFrames, Is.Zero);

        partialDecrease.RecordFrame(0.016);
        Assert.That(partialDecrease.CaptureSnapshot().TotalFrames, Is.EqualTo(1));
    }

    private sealed class RecordingLogger : ILogger
    {
        public int WarningCount
        {
            get; private set;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
            {
                WarningCount++;
            }
        }
    }
}
