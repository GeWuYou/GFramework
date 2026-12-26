// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace GFramework.Core.Tests.Diagnostics;

/// <summary>
///     验证 <see cref="RuntimePerformanceMonitor" /> 的复合告警独立计数与订阅方异常隔离行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class RuntimePerformanceMonitorHardeningTests
{
    /// <summary>
    ///     验证同帧同时触发严重帧尖刺与阶段超预算时，两类告警及计数器均被完整记录而非被早退吞掉。
    /// </summary>
    [Test]
    public void RecordFrame_WhenSevereSpikeAndScopeBudgetOccurTogether_ShouldRecordBothAlertKinds()
    {
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            DetailedScopesEnabled = true,
            GcTrackingEnabled = false,
            StartupWarmupFrames = 0,
            SpikeFrameMs = 30.0,
            SevereSpikeFrameMs = 50.0,
            ScopeBudgetMs = 10.0,
        });

        var raisedKinds = new List<PerformanceAlertKind>();
        monitor.AlertRaised += (_, e) => raisedKinds.Add(e.Alert.Kind);

        var twentyMsTicks = (long)(Stopwatch.Frequency * 0.020);
        monitor.RecordScope("simulation.step", twentyMsTicks);
        monitor.RecordFrame(0.060);

        var snapshot = monitor.CaptureSnapshot();
        Assert.Multiple(() =>
        {
            Assert.That(raisedKinds, Does.Contain(PerformanceAlertKind.SevereFrameSpike));
            Assert.That(raisedKinds, Does.Contain(PerformanceAlertKind.ScopeBudgetExceeded));
            Assert.That(snapshot.Gauges["alerts.severe_frame_spike"], Is.EqualTo(1));
            Assert.That(snapshot.Gauges["alerts.scope_budget_exceeded"], Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证单个 <see cref="RuntimePerformanceMonitor.AlertRaised" /> 订阅方抛异常不会中断帧监控或阻断其他订阅方。
    /// </summary>
    [Test]
    public void AlertRaised_WhenFirstSubscriberThrows_ShouldStillNotifySecondSubscriber()
    {
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            StartupWarmupFrames = 0,
            SpikeFrameMs = 20.0,
            SevereSpikeFrameMs = 40.0,
        });

        var secondNotified = 0;
        monitor.AlertRaised += (_, _) => throw new InvalidOperationException("listener failure");
        monitor.AlertRaised += (_, _) => secondNotified++;

        Assert.DoesNotThrow(() => monitor.RecordFrame(0.050));
        Assert.That(secondNotified, Is.EqualTo(1));
    }

    /// <summary>
    ///     验证自动警告日志器仅在首次写入抛异常时，当前告警及同帧其余复合告警仍正常触发 <see cref="RuntimePerformanceMonitor.AlertRaised" />。
    /// </summary>
    [Test]
    public void RecordFrame_WhenAutoWarningLoggerThrowsOnFirstWrite_ShouldStillNotifyAllAlerts()
    {
        var logger = new ThrowOnceWarningLogger();
        var monitor = new RuntimePerformanceMonitor(
            new RuntimePerformanceOptions
            {
                Enabled = true,
                DetailedScopesEnabled = true,
                GcTrackingEnabled = false,
                AutoLogWarnings = true,
                StartupWarmupFrames = 0,
                SpikeFrameMs = 30.0,
                SevereSpikeFrameMs = 50.0,
                ScopeBudgetMs = 10.0,
            },
            logger);

        var raisedKinds = new List<PerformanceAlertKind>();
        monitor.AlertRaised += (_, e) => raisedKinds.Add(e.Alert.Kind);

        var twentyMsTicks = (long)(Stopwatch.Frequency * 0.020);
        monitor.RecordScope("simulation.step", twentyMsTicks);

        Assert.DoesNotThrow(() => monitor.RecordFrame(0.060));
        Assert.Multiple(() =>
        {
            Assert.That(raisedKinds, Does.Contain(PerformanceAlertKind.SevereFrameSpike));
            Assert.That(raisedKinds, Does.Contain(PerformanceAlertKind.ScopeBudgetExceeded));
            Assert.That(logger.WarningCalls, Is.EqualTo(2));
        });
    }

    /// <summary>
    ///     验证外层作用域乱序提前释放时，不会清空仍在活动的内层嵌套作用域帧，
    ///     内层作用域仍能准确扣除其子作用域耗时。
    /// </summary>
    [Test]
    public void EndScope_WhenOuterScopePopsOutOfOrder_ShouldPreserveInnerNestedFrameAccounting()
    {
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            DetailedScopesEnabled = true,
            GcTrackingEnabled = false,
            StartupWarmupFrames = 0,
        });

        var outer = monitor.BeginScope("outer");
        var inner = monitor.BeginScope("inner");
        var leaf = monitor.BeginScope("leaf");

        // 确保 outer 至少经历 1 个高精度计时器刻度，避免极快 CPU 上 elapsed == 0 被跳过记录。
        var startTick = Stopwatch.GetTimestamp();
        while (Stopwatch.GetTimestamp() == startTick)
        {
            Thread.SpinWait(16);
        }

        // 乱序先释放外层作用域，内层 inner 与 leaf 帧必须保持在栈上。
        outer.Dispose();

        var spinUntil = Stopwatch.GetTimestamp() + Math.Max(1L, Stopwatch.Frequency / 200);
        while (Stopwatch.GetTimestamp() < spinUntil)
        {
            Thread.SpinWait(64);
        }

        leaf.Dispose();
        inner.Dispose();
        monitor.RecordFrame(0.016);

        var snapshot = monitor.CaptureSnapshot();
        var outerStats = snapshot.Scopes.FirstOrDefault(s => string.Equals(s.Name, "outer", StringComparison.Ordinal));
        var innerStats = snapshot.Scopes.FirstOrDefault(s => string.Equals(s.Name, "inner", StringComparison.Ordinal));
        var leafStats = snapshot.Scopes.FirstOrDefault(s => string.Equals(s.Name, "leaf", StringComparison.Ordinal));

        Assert.Multiple(() =>
        {
            Assert.That(outerStats.Name, Is.EqualTo("outer"));
            Assert.That(innerStats.Name, Is.EqualTo("inner"));
            Assert.That(leafStats.Name, Is.EqualTo("leaf"));
            Assert.That(leafStats.LastMs, Is.GreaterThan(0.0));
            Assert.That(innerStats.ExclusiveLastMs, Is.LessThan(innerStats.LastMs),
                "外层乱序弹出不应抹除 inner/leaf 帧，inner 独占耗时应扣除 leaf 耗时。");
        });
    }

    /// <summary>
    ///     验证短生命周期工作线程退出后，其线程作用域栈仅被弱引用持有并在快照阶段被清理，避免长期运行累积泄漏。
    /// </summary>
    [Test]
    [NonParallelizable]
    public void RegisteredThreadStacks_WhenWorkerThreadsExit_ShouldBeWeaklyHeldAndPrunedOnSnapshot()
    {
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            DetailedScopesEnabled = true,
            StartupWarmupFrames = 0,
        });

        RunShortLivedScopeWorkers(monitor, workerCount: 4);

        for (var i = 0; i < 10; i++)
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
        }

        _ = monitor.CaptureSnapshot();

        var field = typeof(RuntimePerformanceMonitor).GetField(
            "_registeredThreadStacks",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null);

        var registeredStacks = (IList)field!.GetValue(monitor)!;
        Assert.That(registeredStacks.Count, Is.EqualTo(0));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RunShortLivedScopeWorkers(RuntimePerformanceMonitor monitor, int workerCount)
    {
        for (var i = 0; i < workerCount; i++)
        {
            var thread = new Thread(() =>
            {
                using (monitor.BeginScope("transient.worker"))
                {
                    Thread.SpinWait(16);
                }
            });
            thread.Start();
            thread.Join();
        }
    }

    /// <summary>
    ///     验证多个监控器共享同一线程栈时按各自帧归属独立维护活跃栈强引用：
    ///     监控器 A 先于监控器 B 关闭后应立即释放强引用，且线程退出后两者均不残留泄漏。
    /// </summary>
    [Test]
    [NonParallelizable]
    public void ActiveThreadStacks_WhenMultipleMonitorsShareThread_ShouldReleasePerMonitorOwnership()
    {
        var options = new RuntimePerformanceOptions
        {
            Enabled = true,
            DetailedScopesEnabled = true,
            StartupWarmupFrames = 0,
        };
        var monitorA = new RuntimePerformanceMonitor(options);
        var monitorB = new RuntimePerformanceMonitor(options);
        var activeField = typeof(RuntimePerformanceMonitor).GetField(
            "_activeThreadStacks",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        var activeA = activeField.GetValue(monitorA)!;
        var activeB = activeField.GetValue(monitorB)!;
        var countProperty = activeField.FieldType.GetProperty("Count")!;
        int ReadCount(object set) => (int)countProperty.GetValue(set)!;

        var countsAfterAClosed = (A: -1, B: -1);
        var worker = new Thread(() =>
        {
            var tokenA = monitorA.BeginScope("scope.a");
            var tokenB = monitorB.BeginScope("scope.b");
            tokenA.Dispose();
            countsAfterAClosed = (ReadCount(activeA), ReadCount(activeB));
            tokenB.Dispose();
        });
        worker.Start();
        worker.Join();

        Assert.Multiple(() =>
        {
            Assert.That(countsAfterAClosed.A, Is.EqualTo(0));
            Assert.That(countsAfterAClosed.B, Is.EqualTo(1));
            Assert.That(ReadCount(activeA), Is.EqualTo(0));
            Assert.That(ReadCount(activeB), Is.EqualTo(0));
        });
    }

    /// <summary>
    ///     验证本地作用域结束与跨线程作用域释放并发执行时严格遵循统一锁顺序，不发生死锁。
    /// </summary>
    [Test]
    public async Task EndScope_ConcurrentLocalAndCrossThreadDispose_ShouldNotDeadlock()
    {
        var monitor = new RuntimePerformanceMonitor(new RuntimePerformanceOptions
        {
            Enabled = true,
            DetailedScopesEnabled = true,
            StartupWarmupFrames = 0,
        });

        var stressTask = RunConcurrentLocalAndCrossThreadDisposeAsync(monitor);
        await stressTask.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
    }

    private static async Task RunConcurrentLocalAndCrossThreadDisposeAsync(RuntimePerformanceMonitor monitor)
    {
        var pendingCrossThread = new System.Collections.Concurrent.ConcurrentQueue<PerformanceScopeToken>();
        var producersCompleted = 0;

        var disposer = Task.Run(() =>
        {
            while (Volatile.Read(ref producersCompleted) == 0 || !pendingCrossThread.IsEmpty)
            {
                if (pendingCrossThread.TryDequeue(out var token))
                {
                    token.Dispose();
                }
                else
                {
                    Thread.Yield();
                }
            }
        });

        var producers = new Task[4];
        for (var p = 0; p < producers.Length; p++)
        {
            producers[p] = Task.Run(() =>
            {
                for (var i = 0; i < 200; i++)
                {
                    var remote = monitor.BeginScope("remote.scope");
                    using (monitor.BeginScope("local.scope"))
                    {
                        pendingCrossThread.Enqueue(remote);
                    }
                }
            });
        }

        await Task.WhenAll(producers).ConfigureAwait(false);
        Volatile.Write(ref producersCompleted, 1);
        await disposer.ConfigureAwait(false);
    }

    private sealed class ThrowOnceWarningLogger : ILogger
    {
        /// <summary>获取已记录的 Warning 日志调用次数。</summary>
        public int WarningCalls
        {
            get;
            private set;
        }

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => true;

        /// <inheritdoc />
        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
            {
                WarningCalls++;
                if (WarningCalls == 1)
                {
                    throw new InvalidOperationException("transient logger failure");
                }
            }
        }
    }
}
