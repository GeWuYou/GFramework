// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO.Compression;
using GFramework.Core.Diagnostics;
using GFramework.Godot.Diagnostics;

namespace GFramework.Godot.Tests.Diagnostics;

/// <summary>
///     验证 Wave 2C 诊断协调器文件系统与 ZIP 压缩包集成契约：外部 <c>hitchSequenceProvider</c> 水印提交、
///     版本号覆盖解析与标准脱敏 <c>summary.txt</c> 构建输出。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class GodotDiagnosticsCoordinatorWave2CIntegrationTests
{
    /// <summary>验证诊断协调器 <c>hitchSequenceProvider</c> 同步与异步水印同步，以及版本号覆盖解析。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task DiagnosticsCoordinator_HitchSequenceProvider_Should_AdvanceWatermarkSyncAndAsync()
    {
        long hitchSeq = 1L;
        var tempRoot = Path.Combine(Path.GetTempPath(), $"gf_diag_2c_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            using var coordinator = new GodotDiagnosticsCoordinator(tempRoot, appVersion: "5.4.0", skipEngineLogCollection: true);
            var syncResult = coordinator.ExportBundleWithWatermark("diag", hitchSequenceProvider: () => hitchSeq);
            var afterSync = coordinator.Watermark.Capture();

            hitchSeq = 2L;
            var asyncResult = await coordinator.ExportBundleWithWatermarkAsync("diag", hitchSequenceProvider: () => hitchSeq)
                .ConfigureAwait(false);
            var afterAsync = coordinator.Watermark.Capture();

            var resolvedOverride = GodotDiagnosticEnvironmentCollector.ResolveApplicationVersion("5.4.0-rc1\n", "1.0.0");
            var resolvedFallback = GodotDiagnosticEnvironmentCollector.ResolveApplicationVersion("   ", "1.2.3");

            Assert.Multiple(() =>
            {
                Assert.That(syncResult.Succeeded, Is.True);
                Assert.That(afterSync.LastExportedHitchSequence, Is.EqualTo(1L));
                Assert.That(asyncResult.Succeeded, Is.True);
                Assert.That(afterAsync.LastExportedHitchSequence, Is.EqualTo(2L));
                Assert.That(resolvedOverride, Is.EqualTo("5.4.0-rc1"));
                Assert.That(resolvedFallback, Is.EqualTo("1.2.3"));
            });
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    /// <summary>验证标准脱敏 <c>summary.txt</c> 构建器正确融合会话、引擎峰值、卡顿统计、水印计数与脱敏扩展段落。</summary>
    [Test]
    public void DiagnosticsCoordinator_StandardSummaryBuilder_Should_IncludePeaksHitchesCountersAndSanitize()
    {
        var monitor = new RuntimePerformanceMonitor();
        monitor.RecordFrame(0.016);
        var perfSnapshot = monitor.CaptureSnapshot();
        var peaks = new GodotEngineGaugePeaksSnapshot(2, 12.5, 2.0, 280, 9500, 2048, 650, 180, 90, 3, 24_000_000, 72_000_000);
        var env = new GodotEnvironmentSummary("5.4.0-rc1", "Release", "4.8.0", "Linux", 8, "gl_compatibility", "MockGPU");

        var tempRoot = Path.Combine(Path.GetTempPath(), $"gf_diag_sum_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            using var coordinator = new GodotDiagnosticsCoordinator(tempRoot, appVersion: "5.4.0", skipEngineLogCollection: true);
            coordinator.SetWatermarkCounter("entities", 42);
            var summaryEntry = coordinator.CreateStandardSummaryEntry(
                env,
                perfSnapshot,
                new DiagnosticSummaryOptions
                {
                    EnginePeaks = peaks,
                    TotalHitchCount = 1L,
                    LatestHitchSequence = 1L,
                    ExtraMetadata = new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        ["save_path"] = "/home/alice/secret/save.json",
                    },
                    ExtraSections = ["Custom Section\nLine 2"],
                });

            var result = coordinator.ExportBundleWithWatermark("diag", extraEntries: [summaryEntry]);
            var extracted = ReadZipEntryText(result.FilePath, "summary.txt");

            Assert.Multiple(() =>
            {
                Assert.That(result.Succeeded, Is.True);
                Assert.That(extracted, Is.Not.Null);
                Assert.That(extracted, Does.Contain("SessionId"));
                Assert.That(extracted, Does.Contain("Engine Peaks (2 samples)"));
                Assert.That(extracted, Does.Contain("Hitches      : total=1 latestSeq=1"));
                Assert.That(extracted, Does.Contain("entities: 42"));
                Assert.That(extracted, Does.Contain("<USER_DIR>/secret/save.json"));
                Assert.That(extracted, Does.Not.Contain("/home/alice"));
                Assert.That(extracted, Does.Contain("Custom Section"));
            });
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    private static string? ReadZipEntryText(string zipPath, string entryName)
    {
        using var zip = ZipFile.OpenRead(zipPath);
        var entry = zip.GetEntry(entryName);
        if (entry is null)
        {
            return null;
        }

        using var reader = new StreamReader(entry.Open());
        return reader.ReadToEnd();
    }
}
