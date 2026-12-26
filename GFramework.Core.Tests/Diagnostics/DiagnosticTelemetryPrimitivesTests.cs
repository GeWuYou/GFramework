// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;
using NUnit.Framework;

namespace GFramework.Core.Tests.Diagnostics;

/// <summary>
///     验证帧耗时直方图、卡顿环形缓冲、命名延迟追踪器、结构化事件缓冲、单调导出水位、
///     预算裁剪 ZIP 写入以及性能监控器独占耗时栈与常驻 GC 增量行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class DiagnosticTelemetryPrimitivesTests
{
    /// <summary>验证 8 桶帧耗时直方图正确分桶、计算分位数并在重置后清空。</summary>
    [Test]
    public void FrameTimeHistogram_Should_ClassifyBucketsComputePercentilesAndReset()
    {
        var histogram = new FrameTimeHistogram(percentileWindowSize: 32);
        double[] samples = [4.0, 10.0, 14.0, 20.0, 30.0, 40.0, 75.0, 120.0];
        foreach (var sample in samples)
        {
            histogram.Record(sample);
        }

        histogram.Record(-1.0);
        histogram.Record(double.NaN);

        var snapshot = histogram.CaptureSnapshot();
        Assert.Multiple(() =>
        {
            Assert.That(snapshot.TotalFrames, Is.EqualTo(8));
            Assert.That(snapshot.BucketLabels, Has.Count.EqualTo(8));
            Assert.That(snapshot.BucketCounts, Is.EqualTo((long[])[1, 1, 1, 1, 1, 1, 1, 1]));
            Assert.That(snapshot.MaxMs, Is.EqualTo(120.0));
            Assert.That(snapshot.P50Ms, Is.EqualTo(20.0));
            Assert.That(snapshot.P95Ms, Is.EqualTo(120.0));
            Assert.That(snapshot.P99Ms, Is.EqualTo(120.0));
        });

        histogram.Reset();
        var reset = histogram.CaptureSnapshot();
        Assert.That(reset.TotalFrames, Is.Zero);
        Assert.That(reset.MaxMs, Is.Zero);
    }

    /// <summary>验证卡顿环形缓冲在溢出时保留最新样本并支持按水位序列号切片查询。</summary>
    [Test]
    public void HitchRingBuffer_Should_WrapCapacityAndFilterSinceSequence()
    {
        var buffer = new HitchRingBuffer<(long Seq, double Ms)>(capacity: 3);
        _ = buffer.Record(seq => (seq, 40.0));
        _ = buffer.Record(seq => (seq, 50.0));
        _ = buffer.Record(seq => (seq, 60.0));
        var (Seq, Ms) = buffer.Record(seq => (seq, 70.0));

        var all = buffer.Snapshot();
        var delta = buffer.GetSince(sinceSequence: 2);

        Assert.Multiple(() =>
        {
            Assert.That(Seq, Is.EqualTo(4));
            Assert.That(buffer.TotalRecordedCount, Is.EqualTo(4));
            Assert.That(all.Select(static x => x.Seq), Is.EqualTo((long[])[2, 3, 4]));
            Assert.That(delta.Select(static x => x.Seq), Is.EqualTo((long[])[3, 4]));
        });

        buffer.Clear();
        Assert.Multiple(() =>
        {
            Assert.That(buffer.Snapshot(), Is.Empty);
            Assert.That(buffer.LatestSequence, Is.EqualTo(4));
        });
    }

    /// <summary>验证命名延迟追踪器按操作名称计算均值、P95 与峰值并支持作用域令牌。</summary>
    [Test]
    public void NamedLatencyTracker_Should_RecordAndSortSnapshots()
    {
        var tracker = new NamedLatencyTracker(windowSizePerOperation: 16);
        tracker.Record("save.serialize", 10.0);
        tracker.Record("save.serialize", 20.0);
        tracker.Record("save.serialize", 30.0);
        using (tracker.BeginOperation("asset.prewarm"))
        {
            Thread.SpinWait(50);
        }

        var snapshots = tracker.CaptureSnapshots();
        Assert.Multiple(() =>
        {
            Assert.That(snapshots, Has.Length.EqualTo(2));
            Assert.That(snapshots[0].Name, Is.EqualTo("asset.prewarm"));
            Assert.That(snapshots[0].Count, Is.EqualTo(1));
            Assert.That(snapshots[1].Name, Is.EqualTo("save.serialize"));
            Assert.That(snapshots[1].Count, Is.EqualTo(3));
            Assert.That(snapshots[1].AverageMs, Is.EqualTo(20.0));
            Assert.That(snapshots[1].MaxMs, Is.EqualTo(30.0));
        });
    }

    /// <summary>验证结构化诊断事件缓冲脱敏用户主目录路径、按容量淘汰旧项并支持增量查询。</summary>
    [Test]
    public void DiagnosticEventRingBuffer_Should_SanitizeWrapAndQuerySince()
    {
        var buffer = new DiagnosticEventRingBuffer(capacity: 2);
        var ignored = buffer.Record("Storage", "Warning", "   ");
        var e1 = buffer.Record("Storage", "Error", "Failed reading /home/alice/project/save.json");
        var e2 = buffer.Record("Settings", "Warning", "corrupt settings");
        var e3 = buffer.Record("Crash", "Fatal", "boom");

        var all = buffer.Snapshot();
        var sinceTwo = buffer.GetSince(sinceSequence: 2);

        Assert.Multiple(() =>
        {
            Assert.That(ignored, Is.Null);
            Assert.That(e1, Is.Not.Null);
            Assert.That(e1!.Message, Does.Not.Contain("/home/alice"));
            Assert.That(e1.Message, Does.Contain("<USER_DIR>/project/save.json"));
            Assert.That(e2!.Sequence, Is.EqualTo(2));
            Assert.That(e3!.Sequence, Is.EqualTo(3));
            Assert.That(all.Select(static x => x.Sequence), Is.EqualTo((long[])[2, 3]));
            Assert.That(sinceTwo.Select(static x => x.Sequence), Is.EqualTo((long[])[3]));
        });
    }

    /// <summary>验证单调导出水位预分配序号并忽略乱序过期提交。</summary>
    [Test]
    public void DiagnosticExportWatermark_Should_AdvanceMonotonicallyAndIgnoreStaleCommit()
    {
        var watermark = new DiagnosticExportWatermark();
        var (firstIdx, prev1) = watermark.ReserveNextExport();
        var (secondIdx, _) = watermark.ReserveNextExport();

        var now = DateTime.UtcNow;
        Assert.Multiple(() =>
        {
            Assert.That(firstIdx, Is.EqualTo(1));
            Assert.That(secondIdx, Is.EqualTo(2));
            Assert.That(prev1.ExportIndex, Is.Zero);
            Assert.That(watermark.Commit(secondIdx, now, 10, 20, 30, 4096), Is.True);
            Assert.That(watermark.Commit(firstIdx, now.AddSeconds(-10), 1, 2, 3, 128), Is.False);
        });

        var captured = watermark.Capture();
        Assert.Multiple(() =>
        {
            Assert.That(captured.ExportIndex, Is.EqualTo(2));
            Assert.That(captured.LastExportedAlertSequence, Is.EqualTo(10));
            Assert.That(captured.LastExportedHitchSequence, Is.EqualTo(20));
            Assert.That(captured.LastExportedEventSequence, Is.EqualTo(30));
            Assert.That(captured.LastEngineLogByteOffset, Is.EqualTo(4096));
        });
    }

    /// <summary>验证预算 ZIP 写入在超限时先裁掉历史会话前缀，再截断大日志尾部。</summary>
    [Test]
    public void ZipDiagnosticBundleWriter_WriteZipWithBudget_Should_DropPrefixesAndTrimTail()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "gf-zip-budget-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var zipPath = Path.Combine(tempDir, "bundle.zip");
            var randomLog = BuildHighEntropyText(60_000, seed: 7);
            var historyBlob = BuildHighEntropyText(60_000, seed: 13);
            var entries = new[]
            {
                new DiagnosticBundleEntry("summary.txt", "core summary"),
                new DiagnosticBundleEntry("recent_sessions/s1/perf.log", historyBlob),
                new DiagnosticBundleEntry("godot_engine.log", randomLog),
            };

            var writer = new ZipDiagnosticBundleWriter();
            var bytes = writer.WriteZipWithBudget(
                zipPath,
                entries,
                new DiagnosticBundleBudgetOptions
                {
                    MaxBundleBytes = 12_000,
                    FallbackTailMaxChars = 4_096,
                });

            using var archive = ZipFile.OpenRead(zipPath);
            var names = archive.Entries.Select(static e => e.FullName).ToArray();
            var engineEntry = archive.GetEntry("godot_engine.log");
            using var reader = new StreamReader(engineEntry!.Open());
            var trimmedText = reader.ReadToEnd();

            Assert.Multiple(() =>
            {
                Assert.That(bytes, Is.GreaterThan(0));
                Assert.That(names, Does.Contain("summary.txt"));
                Assert.That(names, Does.Not.Contain("recent_sessions/s1/perf.log"));
                Assert.That(trimmedText.Length, Is.EqualTo(4_096));
            });
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    /// <summary>验证嵌套性能作用域正确扣除子作用域耗时以计算独占耗时。</summary>
    [Test]
    public void RuntimePerformanceMonitor_NestedScopes_Should_ComputeExclusiveDurations()
    {
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            DetailedScopesEnabled = true,
            SpikeFrameMs = 500.0,
            SevereSpikeFrameMs = 1000.0,
            ScopeBudgetMs = 500.0,
        });

        using (monitor.BeginScope("outer"))
        {
            BusyWaitMs(1.0);
            using (monitor.BeginScope("inner"))
            {
                BusyWaitMs(4.0);
            }
        }

        monitor.RecordFrame(0.016);
        var snapshot = monitor.CaptureSnapshot();
        var outer = snapshot.Scopes.Single(static s => string.Equals(s.Name, "outer", StringComparison.Ordinal));
        var inner = snapshot.Scopes.Single(static s => string.Equals(s.Name, "inner", StringComparison.Ordinal));

        Assert.Multiple(() =>
        {
            Assert.That(outer.LastMs, Is.GreaterThan(inner.LastMs));
            Assert.That(outer.ExclusiveLastMs, Is.LessThan(outer.LastMs));
            Assert.That(inner.ExclusiveLastMs, Is.EqualTo(inner.LastMs).Within(0.01));
            Assert.That(outer.ExclusiveAverageMs, Is.GreaterThan(0.0));
        });
    }

    /// <summary>验证开启 <see cref="RuntimePerformanceOptions.AlwaysTrackGcDeltas" /> 后动态打开内存分配追踪不会产生全进程历史分配尖刺。</summary>
    [Test]
    public void RuntimePerformanceMonitor_EnablingGcTrackingDynamically_Should_ResetAllocationBaseline()
    {
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            AlwaysTrackGcDeltas = true,
            GcTrackingEnabled = false,
            SpikeFrameMs = 500.0,
            SevereSpikeFrameMs = 1000.0,
        });

        monitor.RecordFrame(0.016);
        monitor.RecordFrame(0.016);
        monitor.Configure(static o => o.GcTrackingEnabled = true);
        monitor.RecordFrame(0.016);

        var snapshot = monitor.CaptureSnapshot();
        Assert.That(snapshot.AllocatedBytesLastFrame, Is.EqualTo(0));
    }

    /// <summary>验证内层作用域被遗漏释放时，外层作用域结束可安全退栈清理而不破坏后续作用域的独占耗时统计。</summary>
    [Test]
    public void RuntimePerformanceMonitor_AbandonedInnerScope_Should_UnwindWithoutCorruptingSubsequentScopes()
    {
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            DetailedScopesEnabled = true,
            SpikeFrameMs = 500.0,
            SevereSpikeFrameMs = 1000.0,
            ScopeBudgetMs = 500.0,
        });

        using (monitor.BeginScope("outer"))
        {
            _ = monitor.BeginScope("abandoned_inner");
            BusyWaitMs(1.0);
        }

        using (monitor.BeginScope("clean_outer"))
        {
            BusyWaitMs(1.0);
            using (monitor.BeginScope("clean_inner"))
            {
                BusyWaitMs(3.0);
            }
        }

        monitor.RecordFrame(0.016);
        var snapshot = monitor.CaptureSnapshot();
        var cleanOuter = snapshot.Scopes.Single(static s => string.Equals(s.Name, "clean_outer", StringComparison.Ordinal));
        var cleanInner = snapshot.Scopes.Single(static s => string.Equals(s.Name, "clean_inner", StringComparison.Ordinal));

        Assert.Multiple(() =>
        {
            Assert.That(cleanOuter.LastMs, Is.GreaterThan(cleanInner.LastMs));
            Assert.That(cleanOuter.ExclusiveLastMs, Is.LessThan(cleanOuter.LastMs));
        });
    }

    private static string BuildHighEntropyText(int length, int seed)
    {
        var rng = new Random(seed);
        var chars = new char[length];
        for (var i = 0; i < length; i++)
        {
            chars[i] = (char)('!' + rng.Next(90));
        }

        return new string(chars);
    }

    private static void BusyWaitMs(double ms)
    {
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalMilliseconds < ms)
        {
            Thread.SpinWait(64);
        }
    }
}
