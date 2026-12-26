// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Globalization;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;
using NUnit.Framework;

namespace GFramework.Core.Tests.Diagnostics;

/// <summary>
///     验证帧耗时直方图、卡顿环形缓冲、命名延迟追踪器、结构化事件缓冲、单调导出水位
///     以及性能监控器独占耗时栈与常驻 GC 增量行为。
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

    /// <summary>验证 HitchRingBuffer 工厂回调内重入修改同一缓冲区会被拒绝且不破坏单调序列号。</summary>
    [Test]
    public void HitchRingBuffer_ReentrantFactory_Should_ThrowWithoutCorruptingSequence()
    {
        var ring = new HitchRingBuffer<string>(capacity: 4);
        Assert.Throws<InvalidOperationException>(() =>
            ring.Record(seq =>
            {
                _ = ring.Record("reentrant");
                return string.Create(CultureInfo.InvariantCulture, $"outer-{seq}");
            }));

        var nextSeq = ring.Record("after");
        Assert.Multiple(() =>
        {
            Assert.That(nextSeq, Is.EqualTo(1));
            Assert.That(ring.LatestSequence, Is.EqualTo(1));
        });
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

    /// <summary>验证跨越线程池释放子作用域、遗留旧令牌同名不误弹以及 TimingSink 桥接均能准确计算独占耗时。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task RuntimePerformanceMonitor_CrossThreadDisposeAndTimingSink_Should_ComputeExclusiveDurations()
    {
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            DetailedScopesEnabled = true,
            SpikeFrameMs = 500.0,
            SevereSpikeFrameMs = 1000.0,
            ScopeBudgetMs = 500.0,
        });

        using (monitor.BeginScope("async_outer"))
        {
            var innerToken = monitor.BeginScope("async_inner");
            await Task.Run(() =>
            {
                BusyWaitMs(4.0);
                innerToken.Dispose();
            }).ConfigureAwait(false);
            BusyWaitMs(1.0);
        }

        var sink = new RuntimePerformanceMonitorTimingSink(monitor);
        using (sink.BeginScope("sink_outer"))
        {
            BusyWaitMs(1.0);
            using (sink.BeginScope("sink_inner"))
            {
                BusyWaitMs(4.0);
            }
        }

        monitor.RecordFrame(0.016);
        var snapshot = monitor.CaptureSnapshot();
        var asyncOuter = snapshot.Scopes.Single(static s => string.Equals(s.Name, "async_outer", StringComparison.Ordinal));
        var asyncInner = snapshot.Scopes.Single(static s => string.Equals(s.Name, "async_inner", StringComparison.Ordinal));
        var sinkOuter = snapshot.Scopes.Single(static s => string.Equals(s.Name, "sink_outer", StringComparison.Ordinal));
        var sinkInner = snapshot.Scopes.Single(static s => string.Equals(s.Name, "sink_inner", StringComparison.Ordinal));

        Assert.Multiple(() =>
        {
            Assert.That(asyncOuter.LastMs, Is.GreaterThan(asyncInner.LastMs));
            Assert.That(asyncOuter.ExclusiveLastMs, Is.LessThan(asyncOuter.LastMs));
            Assert.That(sinkOuter.LastMs, Is.GreaterThan(sinkInner.LastMs));
            Assert.That(sinkOuter.ExclusiveLastMs, Is.LessThan(sinkOuter.LastMs));
        });
    }

    /// <summary>验证 TimingSink 在作用域期间被禁用或抑制时仍会弹出栈帧，不污染后续作用域独占耗时。</summary>
    [Test]
    public void RuntimePerformanceMonitorTimingSink_DisabledMidScope_Should_UnwindStackCleanly()
    {
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            DetailedScopesEnabled = true,
            SpikeFrameMs = 500.0,
            SevereSpikeFrameMs = 1000.0,
            ScopeBudgetMs = 500.0,
        });
        var sink = new RuntimePerformanceMonitorTimingSink(monitor);

        for (var i = 0; i < 40; i++)
        {
            var scope = sink.BeginScope("transient");
            monitor.Suppress("focus_loss");
            scope.Dispose();
            monitor.Resume("focus_loss");
        }

        // 消耗恢复后的 2 帧宽限期，再验证作用域栈未被泄漏帧占满。
        monitor.RecordFrame(0.016);
        monitor.RecordFrame(0.016);

        using (sink.BeginScope("clean_outer"))
        {
            BusyWaitMs(1.0);
            using (sink.BeginScope("clean_inner"))
            {
                BusyWaitMs(4.0);
            }
        }

        monitor.RecordFrame(0.016);
        var snapshot = monitor.CaptureSnapshot();
        var outer = snapshot.Scopes.Single(static s => string.Equals(s.Name, "clean_outer", StringComparison.Ordinal));
        var inner = snapshot.Scopes.Single(static s => string.Equals(s.Name, "clean_inner", StringComparison.Ordinal));

        Assert.Multiple(() =>
        {
            Assert.That(outer.LastMs, Is.GreaterThan(inner.LastMs));
            Assert.That(outer.ExclusiveLastMs, Is.LessThan(outer.LastMs));
        });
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
