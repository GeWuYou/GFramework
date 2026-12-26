// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.IO.Compression;
using System.Text;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Godot.Diagnostics;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Diagnostics;

/// <summary>
///     验证 <see cref="GodotEngineLogCollector.ReadSliceSince" /> 与 <see cref="GodotDiagnosticsCoordinator" />
///     在真实临时目录上的跨会话日志切片与诊断包导出行为。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class GodotDiagnosticsCoordinatorTests
{
    /// <summary>验证引擎日志增量切片支持偏移推进、轮转截断归零与 UTF-8 续字节对齐。</summary>
    [Test]
    public void GodotEngineLogCollector_ReadSliceSince_Should_AdvanceOffsetAndHandleTruncation()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "gf-log-slice-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var logPath = Path.Combine(tempDir, "godot.log");
            File.WriteAllText(logPath, "line1\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            var slice1 = GodotEngineLogCollector.ReadSliceSince(tempDir, 0, out var offset1);
            File.AppendAllText(logPath, "line2 /home/alice/game/crash.log\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            var slice2 = GodotEngineLogCollector.ReadSliceSince(tempDir, offset1, out var offset2);

            // 模拟日志轮转截断：文件变短后自动从头读取。
            File.WriteAllText(logPath, "fresh\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            var slice3 = GodotEngineLogCollector.ReadSliceSince(tempDir, offset2, out var offset3);

            Assert.Multiple(() =>
            {
                Assert.That(slice1, Is.EqualTo("line1\n"));
                Assert.That(slice2, Does.Contain("line2"));
                Assert.That(slice2, Does.Not.Contain("/home/alice"));
                Assert.That(slice2, Does.Contain("<USER_DIR>/game/crash.log"));
                Assert.That(offset2, Is.GreaterThan(offset1));
                Assert.That(slice3, Is.EqualTo("fresh\n"));
                Assert.That(offset3, Is.LessThan(offset2));
            });
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    /// <summary>验证诊断协调器跨会话检测异常退出、采集引擎日志增量并按预算导出压缩包。</summary>
    [Test]
    public void GodotDiagnosticsCoordinator_Should_DetectUncleanSessionCollectLogsAndExportBundle()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "gf-diag-coord-" + Guid.NewGuid().ToString("N"));
        var logsDir = Path.Combine(tempDir, "logs");
        Directory.CreateDirectory(logsDir);
        try
        {
            File.WriteAllText(Path.Combine(logsDir, "godot.log"), "engine boot ok\n");
            using (var crashedSession = new GodotDiagnosticsCoordinator(tempDir, "1.0.0", skipEngineLogCollection: true, sessionId: "20260101_000001_aaaa"))
            {
                crashedSession.TryWriteArtifact("session_summary.json", "{\"ok\":false}");
                crashedSession.WriteCrashReport(new InvalidOperationException("simulated crash"), "test");
            }

            using var current = new GodotDiagnosticsCoordinator(tempDir, "1.0.0", skipEngineLogCollection: true, sessionId: "20260101_000002_bbbb");
            current.RecordEvent("Storage", "Warning", "retrying write");
            var entries = new List<DiagnosticBundleEntry>
            {
                new("summary.txt", current.FormatPreviousUncleanSummaryLine() ?? "none"),
            };

            current.AppendEngineAndRecentSessionEntries(
                entries,
                monitorNode: null,
                logsDirectoryOverride: logsDir,
                previousLogByteOffset: 0,
                out var logLen,
                out var deltaSlice);

            var (exportIdx, _) = current.Watermark.ReserveNextExport();
            var result = current.ExportBundle("test_diag", entries, exportIdx, DateTime.UtcNow);
            current.MarkCleanShutdown();

            Assert.Multiple(() =>
            {
                Assert.That(current.PreviousUncleanSession, Is.Not.Null);
                Assert.That(current.FormatPreviousUncleanSummaryLine(), Does.Contain("20260101_000001_aaaa"));
                Assert.That(logLen, Is.GreaterThan(0));
                Assert.That(deltaSlice, Does.Contain("engine boot ok"));
                Assert.That(result.Succeeded, Is.True);
                Assert.That(File.Exists(result.FilePath), Is.True);
            });

            using var archive = ZipFile.OpenRead(result.FilePath);
            var names = archive.Entries.Select(static e => e.FullName).ToArray();
            Assert.Multiple(() =>
            {
                Assert.That(names, Does.Contain("summary.txt"));
                Assert.That(names, Does.Contain("godot_engine.log"));
                Assert.That(names.Any(static n => n.Contains("20260101_000001_aaaa", StringComparison.Ordinal)), Is.True);
            });
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    /// <summary>验证尾部未写完的多字节 UTF-8 序列不会被提前消费，并在字节补齐后完整解码；空文件截断时偏移归零。</summary>
    [Test]
    public void GodotEngineLogCollector_ReadSliceSince_Should_DeferIncompleteTrailingUtf8AndResetOnEmptyFile()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "gf-log-utf8-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var logPath = Path.Combine(tempDir, "godot.log");
            // "中" 的 UTF-8 编码为 E4 B8 AD，先仅写入前两字节。
            File.WriteAllBytes(logPath, [0x41, 0xE4, 0xB8]);
            var part1 = GodotEngineLogCollector.ReadSliceSince(tempDir, 0, out var offset1);

            using (var fs = new FileStream(logPath, FileMode.Append, System.IO.FileAccess.Write, FileShare.ReadWrite))
            {
                fs.WriteByte(0xAD);
            }

            var part2 = GodotEngineLogCollector.ReadSliceSince(tempDir, offset1, out var offset2);

            // 截断为 0 字节时，偏移应同步重置为 0。
            File.WriteAllBytes(logPath, []);
            var part3 = GodotEngineLogCollector.ReadSliceSince(tempDir, offset2, out var offset3);

            Assert.Multiple(() =>
            {
                Assert.That(part1, Is.EqualTo("A"));
                Assert.That(offset1, Is.EqualTo(1));
                Assert.That(part2, Is.EqualTo("中"));
                Assert.That(offset2, Is.EqualTo(4));
                Assert.That(part3, Is.Empty);
                Assert.That(offset3, Is.Zero);
            });
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    /// <summary>验证诊断协调器释放后全部写盘、标记与采集入口均安全守卫且正确对齐性能日志目录。</summary>
    [Test]
    public async Task GodotDiagnosticsCoordinator_ShouldGuardAfterDisposeAndAlignLogDirectoriesAsync()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "gf-diag-dispose-" + Guid.NewGuid().ToString("N"));
        var logsDir = Path.Combine(tempDir, "logs");
        Directory.CreateDirectory(logsDir);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(logsDir, "godot.log"), "async boot ok\n", CancellationToken.None)
                .ConfigureAwait(false);
            var coordinator = new GodotDiagnosticsCoordinator(tempDir, "1.0.0", skipEngineLogCollection: true, sessionId: "20260101_000010_cccc");

            var customPerfDir = Path.Combine(tempDir, "custom_perf");
            Assert.Multiple(() =>
            {
                Assert.That(coordinator.PerfLogsDirectory, Is.EqualTo(Path.Combine(coordinator.RootDirectory, "perf_logs")));
                Assert.That(coordinator.ResolvePerfLogsDirectory(perfLogsDirectoryOverride: null), Is.EqualTo(coordinator.PerfLogsDirectory));
                Assert.That(coordinator.ResolvePerfLogsDirectory(customPerfDir), Is.EqualTo(Path.GetFullPath(customPerfDir)));
                Assert.That(GodotDiagnosticsCoordinator.ResolveLogsDirectory(logsDir, skipDefaultEngineLogs: true), Is.EqualTo(Path.GetFullPath(logsDir)));
                Assert.That(GodotDiagnosticsCoordinator.ResolveLogsDirectory(logsDirectoryOverride: null, skipDefaultEngineLogs: true), Is.Null);
            });

            var asyncEntries = new List<DiagnosticBundleEntry>();
            var (len, delta) = await coordinator.AppendEngineAndRecentSessionEntriesAsync(
                asyncEntries,
                monitorNode: null,
                logsDirectoryOverride: logsDir,
                previousLogByteOffset: 0).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(len, Is.GreaterThan(0));
                Assert.That(delta, Does.Contain("async boot ok"));
            });

            coordinator.Dispose();
            var disposedExport = coordinator.ExportBundle("after_dispose", asyncEntries, 1, DateTime.UtcNow);
            Assert.Multiple(() =>
            {
                Assert.That(coordinator.TryWriteArtifact("x.txt", "data"), Is.False);
                Assert.That(coordinator.WriteCrashReport(new InvalidOperationException("after"), "test"), Is.False);
                Assert.That(() => coordinator.MarkCleanShutdown(), Throws.Nothing);
                Assert.That(disposedExport.Succeeded, Is.False);
                Assert.That(
                    () => coordinator.AppendEngineAndRecentSessionEntries(asyncEntries, monitorNode: null, logsDir, 0, out _, out _),
                    Throws.TypeOf<ObjectDisposedException>());
                Assert.That(
                    async () => await coordinator.AppendEngineAndRecentSessionEntriesAsync(asyncEntries, monitorNode: null, logsDir, 0).ConfigureAwait(false),
                    Throws.TypeOf<ObjectDisposedException>());
            });
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
