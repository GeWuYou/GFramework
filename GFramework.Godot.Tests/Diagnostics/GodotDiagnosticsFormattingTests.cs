// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;
using GFramework.Godot.Diagnostics;
using GFramework.Godot.UI;

namespace GFramework.Godot.Tests.Diagnostics;

/// <summary>
///     验证 Godot 性能诊断纯托管格式化、脱敏环境摘要装配与 <see cref="GodotFpsOverlay" /> 扩展显示行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotDiagnosticsFormattingTests
{
    private static readonly string[] ExpectedBundleEntryPaths =
    [
        "summary.txt",
        "performance_snapshot.json",
        "perf_warnings.log",
        "settings_sanitized.json",
    ];

    /// <summary>
    ///     验证 <see cref="GodotFpsOverlay.FormatDiagnosticFps" /> 在开关详细指标时的输出格式。
    /// </summary>
    [Test]
    public void FormatDiagnosticFps_ShouldPreserveBaseFormatWhenDetailsDisabledAndAppendMetricsWhenEnabled()
    {
        var monitor = new RuntimePerformanceMonitor();
        monitor.RecordFrame(0.016);
        var snapshot = monitor.CaptureSnapshot();

        Assert.That(GodotFpsOverlay.FormatDiagnosticFps(60.0, snapshot, showDetails: false), Is.EqualTo("FPS 60"));
        Assert.That(GodotFpsOverlay.FormatDiagnosticFps(60.0, snapshot: null, showDetails: true), Is.EqualTo("FPS 60"));

        var detailed = GodotFpsOverlay.FormatDiagnosticFps(60.0, snapshot, showDetails: true);
        Assert.That(detailed, Does.StartWith("FPS 60 | avg "));
        Assert.That(detailed, Does.Contain("p95 "));
        Assert.That(detailed, Does.Contain("W:0"));
    }

    /// <summary>
    ///     验证 <see cref="GodotDiagnosticEnvironmentCollector.BuildBundleEntries" /> 正确脱敏并装配默认与扩展条目。
    /// </summary>
    [Test]
    public void BuildBundleEntries_ShouldSanitizeEnvironmentAndIncludeCustomEntries()
    {
        var monitor = new RuntimePerformanceMonitor();
        monitor.RecordFrame(0.016);
        var snapshot = monitor.CaptureSnapshot();
        var env = new GodotEnvironmentSummary(
            ApplicationVersion: "1.2.3\npatched",
            BuildConfiguration: "Release",
            GodotVersion: "4.8.stable",
            PlatformName: "Linux",
            ProcessorCount: 8,
            RenderingMethod: "gl_compatibility",
            VideoAdapterName: "Test GPU\r\nAdapter");

        var entries = GodotDiagnosticEnvironmentCollector.BuildBundleEntries(
            env,
            snapshot,
            warningLines: ["[PerfWatchdog] FrameSpike frame=40.0ms"],
            extraEntries: [new DiagnosticBundleEntry("settings_sanitized.json", "{}")]);

        Assert.That(entries.Select(e => e.EntryPath), Is.EqualTo(ExpectedBundleEntryPaths));

        var summary = entries[0].Content;
        Assert.That(summary, Does.Contain("1.2.3 patched"));
        Assert.That(summary, Does.Contain("Test GPU  Adapter"));
        Assert.That(summary, Does.Contain("Performance Summary"));
    }

    /// <summary>
    ///     验证 <see cref="GodotPerformanceMonitorNode.RecordManagedMemoryGauges" /> 写入始终有效的托管堆与进程工作集内存指标。
    /// </summary>
    [Test]
    public void RecordManagedMemoryGauges_ShouldPopulateManagedAndWorkingSetMemoryGauges()
    {
        var monitor = new RuntimePerformanceMonitor();
        GodotPerformanceMonitorNode.RecordManagedMemoryGauges(monitor);
        var snapshot = monitor.CaptureSnapshot();

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.Gauges.ContainsKey("memory.managed_bytes"), Is.True);
            Assert.That(snapshot.Gauges.ContainsKey("memory.working_set_bytes"), Is.True);
            Assert.That(snapshot.Gauges["memory.managed_bytes"], Is.GreaterThan(0.0));
            Assert.That(snapshot.Gauges["memory.working_set_bytes"], Is.GreaterThan(0.0));
        });
    }
}
