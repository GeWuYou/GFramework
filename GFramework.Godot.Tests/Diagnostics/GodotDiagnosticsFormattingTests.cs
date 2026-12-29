// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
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

        using var snapshotJson = JsonDocument.Parse(entries[1].Content);
        Assert.Multiple(() =>
        {
            Assert.That(snapshotJson.RootElement.GetProperty("SampledFrames").GetInt32(), Is.EqualTo(snapshot.SampledFrames));
            Assert.That(snapshotJson.RootElement.GetProperty("TotalFrames").GetInt64(), Is.EqualTo(snapshot.TotalFrames));
            Assert.That(entries[1].Content, Does.Contain('\n'));
        });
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

            var (missingCurrent, missingPrevious) = GodotEngineLogCollector.CollectFromDirectory(Path.Combine(tempDir, "missing"));
            Assert.That(missingCurrent, Is.Null);
            Assert.That(missingPrevious, Is.Null);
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

    /// <summary>
    ///     验证自定义非时间序 <c>SessionId</c> 场景下，日志轮转按文件时间而非文件名字典序淘汰最旧日志。
    /// </summary>
    [Test]
    [Category("Integration")]
    public void AppendSessionLogLineToDirectory_ShouldPruneOldestByTimestampRegardlessOfSessionIdOrder()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"gframework_perf_prune_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var startUtc = new DateTime(2026, 4, 2, 12, 0, 0, DateTimeKind.Utc);
            var oldestPath = GodotPerformanceMonitorNode.AppendSessionLogLineToDirectory(
                tempDir,
                existingFilePath: null,
                sessionId: "z_old",
                processStartUtc: startUtc,
                headerProvider: null,
                maxRetainedLogFiles: 2,
                line: "old-line");
            var recentPath = GodotPerformanceMonitorNode.AppendSessionLogLineToDirectory(
                tempDir,
                existingFilePath: null,
                sessionId: "a_recent",
                processStartUtc: startUtc.AddMinutes(1),
                headerProvider: null,
                maxRetainedLogFiles: 2,
                line: "recent-line");

            File.SetLastWriteTimeUtc(oldestPath, startUtc);
            File.SetLastWriteTimeUtc(recentPath, startUtc.AddMinutes(1));

            var newestPath = GodotPerformanceMonitorNode.AppendSessionLogLineToDirectory(
                tempDir,
                existingFilePath: null,
                sessionId: "m_newest",
                processStartUtc: startUtc.AddMinutes(2),
                headerProvider: null,
                maxRetainedLogFiles: 2,
                line: "newest-line");

            Assert.Multiple(() =>
            {
                Assert.That(File.Exists(oldestPath), Is.False);
                Assert.That(File.Exists(recentPath), Is.True);
                Assert.That(File.Exists(newestPath), Is.True);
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

    /// <summary>
    ///     验证 <see cref="AsyncSessionLogWriter.Flush" /> 不会淘汰满载队列中的日志行，且刷盘后后台写入器仍可持续接收新日志。
    /// </summary>
    [Test]
    [Category("Unit")]
    public void AsyncSessionLogWriter_FlushOnFullQueue_ShouldNotDropQueuedLinesAndRemainUsable()
    {
        var written = new List<string>();
        using var gate = new ManualResetEventSlim(initialState: false);
        using var firstStarted = new ManualResetEventSlim(initialState: false);
        var writer = new AsyncSessionLogWriter(
            (_, line) =>
            {
                if (string.Equals(line, "line-1", StringComparison.Ordinal))
                {
                    firstStarted.Set();
                    gate.Wait(TimeSpan.FromSeconds(5));
                }

                lock (written)
                {
                    written.Add(line);
                }
            },
            capacity: 2);

        try
        {
            writer.Enqueue("dir", "line-1");
            Assert.That(firstStarted.Wait(TimeSpan.FromSeconds(5)), Is.True);

            // 此时队列容量为 2，继续写入 2 条使其满载；随后调用 Flush 不应向数据通道塞入屏障而淘汰 line-2。
            writer.Enqueue("dir", "line-2");
            writer.Enqueue("dir", "line-3");

            var flushTask = Task.Run(() => writer.Flush(timeoutMs: 5000));
            Thread.Sleep(50);
            gate.Set();

            Assert.That(flushTask.Wait(TimeSpan.FromSeconds(5)), Is.True);
            Assert.That(flushTask.Result, Is.True);
            Assert.That(written, Is.EqualTo(["line-1", "line-2", "line-3"]));

            // 验证刷盘后写入器仍然保持打开并可继续落盘。
            writer.Enqueue("dir", "line-4");
            Assert.That(writer.Flush(timeoutMs: 5000), Is.True);
            Assert.That(written, Is.EqualTo(["line-1", "line-2", "line-3", "line-4"]));
        }
        finally
        {
            gate.Set();
            writer.FlushAndStop();
        }
    }

    /// <summary>
    ///     验证慢写入超出 <see cref="AsyncSessionLogWriter.FlushAndStop" /> 等待时间且写入器被重启后，
    ///     旧写入器退出时不会提前完成新写入器的刷盘等待请求。
    /// </summary>
    [Test]
    [Category("Unit")]
    public void AsyncSessionLogWriter_SlowOldWriterExitAfterRestart_ShouldNotCompleteNewWriterFlush()
    {
        var written = new List<string>();
        using var gate1 = new ManualResetEventSlim(initialState: false);
        using var gate2 = new ManualResetEventSlim(initialState: false);
        using var started1 = new ManualResetEventSlim(initialState: false);
        using var started2 = new ManualResetEventSlim(initialState: false);
        var writer = new AsyncSessionLogWriter(
            (_, line) =>
            {
                if (string.Equals(line, "old-slow", StringComparison.Ordinal))
                {
                    started1.Set();
                    gate1.Wait(TimeSpan.FromSeconds(5));
                }
                else if (string.Equals(line, "new-slow", StringComparison.Ordinal))
                {
                    started2.Set();
                    gate2.Wait(TimeSpan.FromSeconds(5));
                }

                lock (written)
                {
                    written.Add(line);
                }
            },
            capacity: 4);

        try
        {
            writer.Enqueue("dir", "old-slow");
            Assert.That(started1.Wait(TimeSpan.FromSeconds(5)), Is.True);

            // 超时返回后旧写入器仍在阻塞执行，随后立即重启新一轮写入器。
            writer.FlushAndStop(timeoutMs: 20);
            writer.Enqueue("dir", "new-slow");
            Assert.That(started2.Wait(TimeSpan.FromSeconds(5)), Is.True);

            var newFlushTask = Task.Run(() => writer.Flush(timeoutMs: 5000));
            gate1.Set();
            Thread.Sleep(100);
            Assert.That(newFlushTask.IsCompleted, Is.False);

            gate2.Set();
            Assert.That(newFlushTask.Wait(TimeSpan.FromSeconds(5)), Is.True);
            Assert.That(newFlushTask.Result, Is.True);
            Assert.That(written, Does.Contain("new-slow"));
        }
        finally
        {
            gate1.Set();
            gate2.Set();
            writer.FlushAndStop();
        }
    }

    /// <summary>
    ///     验证 <see cref="AsyncSessionLogWriter.FlushAsync" /> 与 <see cref="AsyncSessionLogWriter.RequestStop" />
    ///     均可在不阻塞调用线程的情况下完成刷盘与后台停止。
    /// </summary>
    [Test]
    [Category("Unit")]
    public async Task AsyncSessionLogWriter_FlushAsyncAndRequestStop_ShouldNotBlockCallerAsync()
    {
        var written = new List<string>();
        using var gate = new ManualResetEventSlim(initialState: false);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var writer = new AsyncSessionLogWriter(
            (_, line) =>
            {
                if (string.Equals(line, "blocked-stop", StringComparison.Ordinal))
                {
                    started.TrySetResult();
                    gate.Wait(TimeSpan.FromSeconds(5));
                }

                lock (written)
                {
                    written.Add(line);
                }
            },
            capacity: 4);

        try
        {
            writer.Enqueue("dir", "async-1");
            writer.Enqueue("dir", "async-2");
            var flushed = await writer.FlushAsync(timeoutMs: 5000).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(flushed, Is.True);
                Assert.That(written, Is.EqualTo(["async-1", "async-2"]));
            });

            writer.Enqueue("dir", "blocked-stop");
            await started.Task.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ConfigureAwait(false);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            writer.RequestStop(timeoutMs: 2000);
            sw.Stop();
            Assert.That(sw.ElapsedMilliseconds, Is.LessThan(500));
        }
        finally
        {
            gate.Set();
            writer.FlushAndStop();
        }
    }
}
