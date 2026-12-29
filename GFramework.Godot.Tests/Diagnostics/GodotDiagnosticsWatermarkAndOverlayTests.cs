// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.IO.Compression;
using System.Text;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Godot.Diagnostics;
using GFramework.Godot.UI;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Diagnostics;

/// <summary>
///     验证 <see cref="GodotDiagnosticsCoordinator.ExportBundleWithWatermark(string, IEnumerable{DiagnosticBundleEntry}?, GodotPerformanceMonitorNode?, string?, DiagnosticBundleBudgetOptions?, string?, DateTime?)" />、
///     <see cref="GodotDiagnosticsCoordinator.ExportBundleWithWatermarkAsync(string, IEnumerable{DiagnosticBundleEntry}?, GodotPerformanceMonitorNode?, string?, DiagnosticBundleBudgetOptions?, string?, CancellationToken)" />
///     以及 <see cref="GodotFpsOverlay.FormatOverlayText" /> 附加行组合逻辑。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class GodotDiagnosticsWatermarkAndOverlayTests
{
    /// <summary>验证一站式水位导出自动预留序号、采集增量引擎日志并提交水位，第二次导出仅包含新增日志切片。</summary>
    [Test]
    public async Task ExportBundleWithWatermark_SyncAndAsync_Should_AdvanceWatermarkAndCaptureLogDeltaAsync()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "gf-diag-wm-" + Guid.NewGuid().ToString("N"));
        var logsDir = Path.Combine(tempDir, "logs");
        Directory.CreateDirectory(logsDir);
        try
        {
            var utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            var logPath = Path.Combine(logsDir, "godot.log");
            await File.WriteAllTextAsync(logPath, "boot-line-1\n", utf8NoBom).ConfigureAwait(false);

            using var coordinator = new GodotDiagnosticsCoordinator(
                tempDir,
                "1.0.0",
                skipEngineLogCollection: true,
                sessionId: "20260401_100000_0001");
            coordinator.RecordEvent("Save", "Info", "first-event");

            var first = coordinator.ExportBundleWithWatermark(
                "auto_diag",
                [new DiagnosticBundleEntry("summary.txt", "first-bundle")],
                logsDirectoryOverride: logsDir);
            var afterFirst = coordinator.Watermark.Capture();

            await File.AppendAllTextAsync(logPath, "delta-line-2\n", utf8NoBom).ConfigureAwait(false);
            coordinator.RecordEvent("Save", "Warning", "second-event");

            DiagnosticExportWatermarkSnapshot? observedPrevious = null;
            var second = await coordinator.ExportBundleWithWatermarkAsync(
                "auto_diag",
                prev =>
                {
                    observedPrevious = prev;
                    return [new DiagnosticBundleEntry("summary.txt", string.Create(CultureInfo.InvariantCulture, $"prev={prev.ExportIndex}"))];
                },
                logsDirectoryOverride: logsDir).ConfigureAwait(false);
            var afterSecond = coordinator.Watermark.Capture();
            AssertWatermarkProgression(first, afterFirst, second, observedPrevious, afterSecond);

            var deltaContent = await ReadArchiveEntryAsync(second.FilePath, "godot_engine_delta.log").ConfigureAwait(false);
            var eventsContent = await ReadArchiveEntryAsync(second.FilePath, "diagnostic_events.log").ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(deltaContent, Does.Contain("delta-line-2"));
                Assert.That(deltaContent, Does.Not.Contain("boot-line-1"));
                Assert.That(eventsContent, Does.Contain("second-event"));
                Assert.That(eventsContent, Does.Not.Contain("first-event"));
            });
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    private static void AssertWatermarkProgression(
        GodotDiagnosticExportResult first,
        DiagnosticExportWatermarkSnapshot afterFirst,
        GodotDiagnosticExportResult second,
        DiagnosticExportWatermarkSnapshot? observedPrevious,
        DiagnosticExportWatermarkSnapshot afterSecond)
    {
        Assert.Multiple(() =>
        {
            Assert.That(first.Succeeded, Is.True);
            Assert.That(first.ExportIndex, Is.EqualTo(1));
            Assert.That(afterFirst.ExportIndex, Is.EqualTo(1));
            Assert.That(afterFirst.LastExportedEventSequence, Is.EqualTo(1));
            Assert.That(afterFirst.LastEngineLogByteOffset, Is.GreaterThan(0));

            Assert.That(second.Succeeded, Is.True);
            Assert.That(second.ExportIndex, Is.EqualTo(2));
            Assert.That(observedPrevious, Is.Not.Null);
            Assert.That(observedPrevious!.ExportIndex, Is.EqualTo(1));
            Assert.That(afterSecond.ExportIndex, Is.EqualTo(2));
            Assert.That(afterSecond.LastExportedEventSequence, Is.EqualTo(2));
            Assert.That(afterSecond.LastEngineLogByteOffset, Is.GreaterThan(afterFirst.LastEngineLogByteOffset));
        });
    }

    private static async Task<string> ReadArchiveEntryAsync(string zipPath, string entryPath)
    {
        var archive = await ZipFile.OpenReadAsync(zipPath).ConfigureAwait(false);
        await using (archive.ConfigureAwait(false))
        {
            var entry = archive.GetEntry(entryPath);
            Assert.That(entry, Is.Not.Null);
            var entryStream = await entry!.OpenAsync().ConfigureAwait(false);
            await using (entryStream.ConfigureAwait(false))
            {
                using var reader = new StreamReader(entryStream, Encoding.UTF8);
                return await reader.ReadToEndAsync().ConfigureAwait(false);
            }
        }
    }

    /// <summary>验证 GodotFpsOverlay.FormatOverlayText 正确附加 ExtraLinesProvider 多行文本并忽略空白行。</summary>
    [Test]
    public void GodotFpsOverlay_FormatOverlayText_Should_AppendNonEmptyExtraLines()
    {
        var baseOnly = GodotFpsOverlay.FormatOverlayText(60.0, snapshot: null, showDetails: false, extraLines: "   ");
        var withExtra = GodotFpsOverlay.FormatOverlayText(60.0, snapshot: null, showDetails: false, extraLines: "Entities: 42\nMem: 128MB\n");
        var withCustom = GodotFpsOverlay.FormatOverlayText(
            59.6,
            snapshot: null,
            showDetails: false,
            customFormatter: static (fps, _, _) => string.Create(CultureInfo.InvariantCulture, $"Frame {fps:0}"),
            extraLines: "Extra: OK");

        Assert.Multiple(() =>
        {
            Assert.That(baseOnly, Is.EqualTo("FPS 60"));
            Assert.That(withExtra, Is.EqualTo("FPS 60\nEntities: 42\nMem: 128MB"));
            Assert.That(withCustom, Is.EqualTo("Frame 60\nExtra: OK"));
        });
    }

    /// <summary>验证预算丢弃增量条目时不推进对应水位游标，且带空白的等价条目路径不会导致重复条目失败。</summary>
    [Test]
    public void ExportBundleWithWatermark_BudgetDroppedDeltaAndPaddedEntryPath_Should_HoldWatermarkAndNormalize()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "gf-diag-budget-" + Guid.NewGuid().ToString("N"));
        var logsDir = Path.Combine(tempDir, "logs");
        Directory.CreateDirectory(logsDir);
        try
        {
            using var coordinator = new GodotDiagnosticsCoordinator(
                tempDir,
                "1.0.0",
                skipEngineLogCollection: true,
                sessionId: "20260401_100000_0002");

            // 写入多条不可压缩伪随机事件，确保触发 MaxBundleBytes 预算丢弃 diagnostic_events.log。
            var rng = new Random(42);
            var noise = new byte[48];
            for (var i = 0; i < 10; i++)
            {
                rng.NextBytes(noise);
                coordinator.RecordEvent("Net", "Warning", Convert.ToHexString(noise));
            }

            var budget = new DiagnosticBundleBudgetOptions
            {
                MaxBundleBytes = 360,
                DroppablePrefixes = ["diagnostic_events.log"],
            };

            var droppedExport = coordinator.ExportBundleWithWatermark(
                "diag_budget",
                extraEntries: [new DiagnosticBundleEntry("keep.txt", "ok")],
                logsDirectoryOverride: logsDir,
                budgetOptions: budget);
            var watermarkAfterDrop = coordinator.Watermark.Capture();

            var normalizedExport = coordinator.ExportBundleWithWatermark(
                "diag_norm",
                extraEntries: [new DiagnosticBundleEntry(" diagnostic_events.log ", "custom-events")],
                logsDirectoryOverride: logsDir);

            Assert.Multiple(() =>
            {
                Assert.That(droppedExport.Succeeded, Is.True);
                Assert.That(watermarkAfterDrop.LastExportedEventSequence, Is.Zero);
                Assert.That(normalizedExport.Succeeded, Is.True);
                Assert.That(coordinator.Watermark.Capture().LastExportedEventSequence, Is.EqualTo(10));
            });
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
