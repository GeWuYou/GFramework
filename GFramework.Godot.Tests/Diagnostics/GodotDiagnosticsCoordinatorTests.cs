// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.IO.Compression;
using System.Text;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Godot.Diagnostics;
using GFramework.Godot.Setting;
using GFramework.Godot.UI;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Diagnostics;

/// <summary>
///     验证 <see cref="GodotEngineLogCollector.ReadSliceSince" />、<see cref="GodotDiagnosticsCoordinator" />
///     与 <see cref="GodotAccessibilitySettings" /> 全局减少动态同步行为。
/// </summary>
[TestFixture]
[Category("Unit")]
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

    /// <summary>验证无障碍设置应用器将 ReducedMotion 同步到全局 GodotUiMotion 并支持重置。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task GodotAccessibilitySettings_Should_SyncGlobalReducedMotionAndCallback()
    {
        var previousGlobal = GodotUiMotion.GlobalReducedMotion;
        try
        {
            var data = new AccessibilitySettings { ReducedMotion = true };
            AccessibilitySettings? observed = null;
            var applicator = GodotAccessibilitySettings.ForData(data, applied => observed = applied);

            await applicator.ApplyAsync().ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(GodotUiMotion.GlobalReducedMotion, Is.True);
                Assert.That(observed, Is.SameAs(data));
            });

            await applicator.ResetAndApplyAsync().ConfigureAwait(false);
            Assert.That(GodotUiMotion.GlobalReducedMotion, Is.False);
        }
        finally
        {
            GodotUiMotion.GlobalReducedMotion = previousGlobal;
        }
    }
}
