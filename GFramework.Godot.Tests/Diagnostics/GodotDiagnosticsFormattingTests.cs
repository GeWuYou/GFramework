// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text;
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

    /// <summary>
    ///     验证 <see cref="GodotEngineLogCollector.CollectFromDirectory" /> 能定位当前 <c>godot.log</c> 与最新轮转日志，
    ///     并执行 UTF-8 BOM 剥离与用户目录脱敏。
    /// </summary>
    [Test]
    [Category("Integration")]
    public void CollectFromDirectory_ShouldCollectCurrentAndMostRecentRotatedLogsWithSanitization()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"gframework_godot_logs_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var utf8WithBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
            var currentPath = Path.Combine(tempDir, "godot.log");
            var olderRotatedPath = Path.Combine(tempDir, "godot2026-04-01T09.00.00.log");
            var newerRotatedPath = Path.Combine(tempDir, "godot2026-04-02T10.00.00.log");

            File.WriteAllText(olderRotatedPath, "old-log-entry", utf8WithBom);
            File.WriteAllText(newerRotatedPath, "prev-log from /home/player/game/err.log", utf8WithBom);
            File.WriteAllText(currentPath, "curr-log from C:\\Users\\Player\\AppData\\log.txt", utf8WithBom);

            File.SetLastWriteTimeUtc(olderRotatedPath, new DateTime(2026, 4, 1, 9, 0, 0, DateTimeKind.Utc));
            File.SetLastWriteTimeUtc(newerRotatedPath, new DateTime(2026, 4, 2, 10, 0, 0, DateTimeKind.Utc));
            File.SetLastWriteTimeUtc(currentPath, new DateTime(2026, 4, 2, 11, 0, 0, DateTimeKind.Utc));

            var (currentLog, previousLog) = GodotEngineLogCollector.CollectFromDirectory(tempDir);
            Assert.Multiple(() =>
            {
                Assert.That(currentLog, Is.Not.Null);
                Assert.That(currentLog!.FileName, Is.EqualTo("godot.log"));
                Assert.That(currentLog.Content.StartsWith('\uFEFF'), Is.False);
                Assert.That(currentLog.Content, Is.EqualTo("curr-log from <USER_DIR>\\AppData\\log.txt"));

                Assert.That(previousLog, Is.Not.Null);
                Assert.That(previousLog!.FileName, Is.EqualTo("godot2026-04-02T10.00.00.log"));
                Assert.That(previousLog.Content.StartsWith('\uFEFF'), Is.False);
                Assert.That(previousLog.Content, Is.EqualTo("prev-log from <USER_DIR>/game/err.log"));
            });

            var missing = GodotEngineLogCollector.CollectFromDirectory(Path.Combine(tempDir, "missing"));
            Assert.That(missing.CurrentLog, Is.Null);
            Assert.That(missing.PreviousLog, Is.Null);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    /// <summary>
    ///     验证 <see cref="GodotPerformanceMonitorNode.AppendSessionLogLineToDirectory" /> 以无 BOM UTF-8 落盘，
    ///     并在首次创建会话日志文件时写入 <c>SessionId</c>、启动时间与自定义日志头。
    /// </summary>
    [Test]
    [Category("Integration")]
    public void AppendSessionLogLineToDirectory_ShouldWriteBomFreeUtf8WithSessionHeaders()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"gframework_perf_log_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var startUtc = new DateTime(2026, 4, 2, 12, 30, 0, DateTimeKind.Utc);
            var logPath = GodotPerformanceMonitorNode.AppendSessionLogLineToDirectory(
                tempDir,
                existingFilePath: null,
                sessionId: "20260402_123000_cafe",
                processStartUtc: startUtc,
                headerProvider: static () => "# Build=Release Renderer=gl_compatibility",
                maxRetainedLogFiles: 5,
                line: "[PerfWatchdog] FrameSpike frame=42.0ms");

            var secondPath = GodotPerformanceMonitorNode.AppendSessionLogLineToDirectory(
                tempDir,
                existingFilePath: logPath,
                sessionId: "20260402_123000_cafe",
                processStartUtc: startUtc,
                headerProvider: static () => "# Build=Release Renderer=gl_compatibility",
                maxRetainedLogFiles: 5,
                line: "[PerfWatchdog] SevereFrameSpike frame=61.0ms");

            Assert.That(secondPath, Is.EqualTo(logPath));
            Assert.That(Path.GetFileName(logPath), Is.EqualTo("perf_session_20260402_123000_cafe.log"));

            var rawBytes = File.ReadAllBytes(logPath);
            var hasUtf8Bom = rawBytes.Length >= 3 && rawBytes[0] == 0xEF && rawBytes[1] == 0xBB && rawBytes[2] == 0xBF;
            Assert.That(hasUtf8Bom, Is.False, "Performance session log must be written without UTF-8 BOM.");

            var content = Encoding.UTF8.GetString(rawBytes);
            Assert.Multiple(() =>
            {
                Assert.That(content, Does.StartWith("# SessionId=20260402_123000_cafe StartedUtc=2026-04-02T12:30:00.0000000Z"));
                Assert.That(content, Does.Contain("# Build=Release Renderer=gl_compatibility"));
                Assert.That(content, Does.Contain("[PerfWatchdog] FrameSpike frame=42.0ms"));
                Assert.That(content, Does.Contain("[PerfWatchdog] SevereFrameSpike frame=61.0ms"));
            });
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
