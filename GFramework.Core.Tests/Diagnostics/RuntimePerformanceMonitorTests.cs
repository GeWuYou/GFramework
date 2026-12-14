// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;
using Microsoft.Extensions.Logging;

namespace GFramework.Core.Tests.Diagnostics;

/// <summary>
///     验证 <see cref="RuntimePerformanceMonitor" /> 的滚动统计、告警看门狗、冷却抑制、DI 注册与零稳态分配契约。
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
        Assert.That(snap.TotalFrames, Is.Zero);
        Assert.That(snap.TotalAlertCount, Is.Zero);
    }

    /// <summary>
    ///     验证标准依赖注入扩展注册单例监控器与诊断包写入器。
    /// </summary>
    [Test]
    public void ServiceCollectionExtensions_ShouldRegisterMonitorAndBundleWriter()
    {
        var services = new ServiceCollection();
        services.AddRuntimePerformanceMonitor(opt => opt.DetailedScopesEnabled = true);
        services.AddDiagnosticBundleWriter();

        using var provider = services.BuildServiceProvider();
        var monitor = provider.GetRequiredService<IRuntimePerformanceMonitor>();
        var writer = provider.GetRequiredService<IDiagnosticBundleWriter>();

        Assert.That(monitor.Options.DetailedScopesEnabled, Is.True);
        Assert.That(writer, Is.InstanceOf<ZipDiagnosticBundleWriter>());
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
