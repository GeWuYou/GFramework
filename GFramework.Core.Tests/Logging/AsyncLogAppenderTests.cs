// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Logging.Appenders;
using Microsoft.Extensions.Logging;

namespace GFramework.Core.Tests.Logging;

/// <summary>
///     测试 AsyncLogAppender 的功能和行为
/// </summary>
[TestFixture]
[Category("Unit")]
public class AsyncLogAppenderTests
{
    [Test]
    public void Constructor_WithNullInnerAppender_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new AsyncLogAppender(null!));
    }

    [Test]
    public void Constructor_WithInvalidBufferSize_ShouldThrowArgumentException()
    {
        var innerAppender = new TestAppender();
        Assert.Throws<ArgumentException>(() => new AsyncLogAppender(innerAppender, bufferSize: 0));
        Assert.Throws<ArgumentException>(() => new AsyncLogAppender(innerAppender, bufferSize: -1));
    }

    [Test]
    public void Append_ShouldNotBlock()
    {
        using var firstEntryStarted = new ManualResetEventSlim();
        using var releaseProcessing = new ManualResetEventSlim();
        var innerAppender = new BlockingAppender(firstEntryStarted, releaseProcessing);
        using var asyncAppender = new AsyncLogAppender(innerAppender, bufferSize: 1000);

        try
        {
            for (int i = 0; i < 10; i++)
            {
                var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger",
                    string.Create(CultureInfo.InvariantCulture, $"Message {i}"), Exception: null, Properties: null);
                asyncAppender.Append(entry);
            }

            // 后台消费线程仍被阻塞在首条日志上，但所有 Append 调用均已非阻塞返回
            Assert.That(firstEntryStarted.Wait(TimeSpan.FromSeconds(2)), Is.True);
            Assert.That(innerAppender.ProcessedCount, Is.LessThan(10));
        }
        finally
        {
            releaseProcessing.Set();
        }

        Assert.That(asyncAppender.Flush(TimeSpan.FromSeconds(2)), Is.True);
        Assert.That(innerAppender.ProcessedCount, Is.EqualTo(10));
    }

    [Test]
    public void Append_ShouldEventuallyWriteToInnerAppender()
    {
        var innerAppender = new TestAppender();
        using (var asyncAppender = new AsyncLogAppender(innerAppender, bufferSize: 1000))
        {
            for (int i = 0; i < 10; i++)
            {
                var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", string.Create(CultureInfo.InvariantCulture, $"Message {i}"), Exception: null, Properties: null);
                asyncAppender.Append(entry);
            }

            asyncAppender.Flush();
        }

        Assert.That(innerAppender.Entries.Count, Is.EqualTo(10));
    }

    [Test]
    public void Flush_ShouldWaitForAllEntriesToBeProcessed()
    {
        var innerAppender = new TestAppender();
        using var asyncAppender = new AsyncLogAppender(innerAppender, bufferSize: 1000);

        for (int i = 0; i < 100; i++)
        {
            var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", string.Create(CultureInfo.InvariantCulture, $"Message {i}"), Exception: null, Properties: null);
            asyncAppender.Append(entry);
        }

        asyncAppender.Flush();

        Assert.That(innerAppender.Entries.Count, Is.EqualTo(100));
    }

    [Test]
    public void Flush_Should_Raise_OnFlushCompleted_With_Sender_And_Result()
    {
        var innerAppender = new TestAppender();
        using var asyncAppender = new AsyncLogAppender(innerAppender, bufferSize: 10);
        object? observedSender = null;
        AsyncLogFlushCompletedEventArgs? observedArgs = null;

        asyncAppender.Append(new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Flush check", Exception: null, Properties: null));

        asyncAppender.OnFlushCompleted += (sender, eventArgs) =>
        {
            observedSender = sender;
            observedArgs = eventArgs;
        };

        var result = asyncAppender.Flush(TimeSpan.FromSeconds(1));

        Assert.Multiple(() =>
        {
            Assert.That(observedSender, Is.SameAs(asyncAppender));
            Assert.That(observedArgs, Is.Not.Null);
            Assert.That(observedArgs!.Success, Is.EqualTo(result));
        });
    }

    [Test]
    public void ILogAppender_Flush_Should_Raise_OnFlushCompleted_Only_Once()
    {
        var innerAppender = new TestAppender();
        using var asyncAppender = new AsyncLogAppender(innerAppender, bufferSize: 10);
        ILogAppender logAppender = asyncAppender;
        var observedResults = new List<bool>();

        asyncAppender.Append(new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Interface flush check", Exception: null, Properties: null));
        asyncAppender.OnFlushCompleted += (_, eventArgs) => observedResults.Add(eventArgs.Success);

        logAppender.Flush();

        Assert.That(observedResults, Has.Count.EqualTo(1));
        Assert.That(observedResults, Has.All.True);
    }

    [Test]
    public void Flush_WhenEntriesAlreadyProcessed_Should_Still_ReportSuccess()
    {
        using var appendCompleted = new ManualResetEventSlim();
        var innerAppender = new SignalingAppender(appendCompleted);
        using var asyncAppender = new AsyncLogAppender(innerAppender, bufferSize: 10);
        var observedResults = new List<bool>();

        asyncAppender.Append(new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Already processed", Exception: null, Properties: null));
        Assert.That(appendCompleted.Wait(TimeSpan.FromSeconds(1)), Is.True);

        asyncAppender.OnFlushCompleted += (_, eventArgs) => observedResults.Add(eventArgs.Success);

        var result = asyncAppender.Flush(TimeSpan.FromSeconds(1));

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(observedResults, Has.Count.EqualTo(1));
            Assert.That(observedResults, Has.All.True);
            Assert.That(innerAppender.FlushCount, Is.EqualTo(1));
        });
    }

    [Test]
    public void Dispose_ShouldProcessRemainingEntries()
    {
        var innerAppender = new TestAppender();
        using (var asyncAppender = new AsyncLogAppender(innerAppender, bufferSize: 1000))
        {
            for (int i = 0; i < 50; i++)
            {
                var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", string.Create(CultureInfo.InvariantCulture, $"Message {i}"), Exception: null, Properties: null);
                asyncAppender.Append(entry);
            }
        } // Dispose 会等待所有日志处理完成

        Assert.That(innerAppender.Entries.Count, Is.EqualTo(50));
    }

    [Test]
    public void Append_AfterDispose_ShouldThrowObjectDisposedException()
    {
        var innerAppender = new TestAppender();
        var asyncAppender = new AsyncLogAppender(innerAppender);
        asyncAppender.Dispose();

        var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Test", Exception: null, Properties: null);

        Assert.Throws<ObjectDisposedException>(() => asyncAppender.Append(entry));
    }

    [Test]
    public void PendingCount_ShouldReflectQueuedEntries()
    {
        using var firstEntryStarted = new ManualResetEventSlim();
        using var releaseProcessing = new ManualResetEventSlim();
        var innerAppender = new BlockingAppender(firstEntryStarted, releaseProcessing);
        using var asyncAppender = new AsyncLogAppender(innerAppender, bufferSize: 1000);

        try
        {
            asyncAppender.Append(new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Message 0", Exception: null, Properties: null));
            Assert.That(firstEntryStarted.Wait(TimeSpan.FromSeconds(2)), Is.True);

            for (int i = 1; i < 10; i++)
            {
                var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger",
                    string.Create(CultureInfo.InvariantCulture, $"Message {i}"), Exception: null, Properties: null);
                asyncAppender.Append(entry);
            }

            // 首条仍在处理中，其余 9 条应排队滞留在队列中
            Assert.That(asyncAppender.PendingCount, Is.GreaterThan(0));
        }
        finally
        {
            releaseProcessing.Set();
        }

        Assert.That(asyncAppender.Flush(TimeSpan.FromSeconds(2)), Is.True);
        Assert.That(asyncAppender.PendingCount, Is.EqualTo(0));
        Assert.That(innerAppender.ProcessedCount, Is.EqualTo(10));
    }

    [Test]
    public async Task Append_FromMultipleThreads_ShouldHandleConcurrency()
    {
        var innerAppender = new TestAppender();
        await using var asyncAppender = new AsyncLogAppender(innerAppender, bufferSize: 10000);

        var tasks = new Task[10];
        for (int t = 0; t < 10; t++)
        {
            int threadId = t;
            tasks[t] = Task.Run(() =>
            {
                for (int i = 0; i < 100; i++)
                {
                    var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger",
                        string.Create(CultureInfo.InvariantCulture, $"Thread {threadId} Message {i}"), Exception: null, Properties: null);
                    asyncAppender.Append(entry);
                }
            });
        }

        await Task.WhenAll(tasks);
        asyncAppender.Flush();

        Assert.That(innerAppender.Entries.Count, Is.EqualTo(1000));
    }

    [Test]
    public void Append_WhenInnerAppenderThrows_ShouldNotCrash()
    {
        var reportedExceptions = new List<Exception>();
        var innerAppender = new ThrowingAppender();
        using var asyncAppender = new AsyncLogAppender(
            innerAppender,
            bufferSize: 1000,
            processingErrorHandler: reportedExceptions.Add);

        // 即使内部 Appender 抛出异常，也不应该影响调用线程
        Assert.DoesNotThrow(() =>
        {
            for (int i = 0; i < 10; i++)
            {
                var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", string.Create(CultureInfo.InvariantCulture, $"Message {i}"), Exception: null, Properties: null);
                asyncAppender.Append(entry);
            }
        });

        asyncAppender.Flush();

        Assert.That(reportedExceptions, Has.Count.EqualTo(10));
        Assert.That(reportedExceptions, Has.All.TypeOf<InvalidOperationException>());
        Assert.That(reportedExceptions.Select(static exception => exception.Message),
            Has.All.EqualTo("Test exception"));
    }

    [Test]
    public void Append_WhenProcessingErrorHandlerThrows_ShouldStillNotCrash()
    {
        var innerAppender = new ThrowingAppender();
        using var asyncAppender = new AsyncLogAppender(
            innerAppender,
            bufferSize: 1000,
            processingErrorHandler: static _ => throw new InvalidOperationException("Observer failure"));

        Assert.DoesNotThrow(() =>
        {
            for (int i = 0; i < 10; i++)
            {
                var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", string.Create(CultureInfo.InvariantCulture, $"Message {i}"), Exception: null, Properties: null);
                asyncAppender.Append(entry);
            }
        });

        Assert.That(asyncAppender.Flush(), Is.True);
    }

    [Test]
    public void Append_WhenInnerAppenderThrowsOperationCanceledException_ShouldNotReportError()
    {
        var reportedExceptions = new List<Exception>();
        var innerAppender = new CancellationAppender();
        using var asyncAppender = new AsyncLogAppender(
            innerAppender,
            bufferSize: 1000,
            processingErrorHandler: reportedExceptions.Add);

        Assert.DoesNotThrow(() =>
        {
            for (int i = 0; i < 10; i++)
            {
                var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", string.Create(CultureInfo.InvariantCulture, $"Message {i}"), Exception: null, Properties: null);
                asyncAppender.Append(entry);
            }
        });

        Assert.That(asyncAppender.Flush(), Is.True);
        Assert.That(reportedExceptions, Is.Empty);
    }

    [Test]
    public async Task Flush_FromMultipleThreadsConcurrently_ShouldAllSucceedWithoutOverlap()
    {
        var innerAppender = new SingleThreadCheckingAppender();
        await using var asyncAppender = new AsyncLogAppender(innerAppender, bufferSize: 256);

        var tasks = new List<Task<bool>>();
        for (var i = 0; i < 8; i++)
        {
            var workerIndex = i;
            tasks.Add(Task.Run(() =>
            {
                for (var j = 0; j < 10; j++)
                {
                    asyncAppender.Append(new LogEntry(
                        DateTime.UtcNow,
                        LogLevel.Information,
                        "TestLogger",
                        string.Create(CultureInfo.InvariantCulture, $"W{workerIndex}-{j}"),
                        Exception: null,
                        Properties: null));
                }

                return asyncAppender.Flush(TimeSpan.FromSeconds(5));
            }));
        }

        var results = await Task.WhenAll(tasks).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(results, Has.All.True);
            Assert.That(innerAppender.ConcurrentAccessDetected, Is.False);
            Assert.That(innerAppender.AppendCount, Is.EqualTo(80));
            Assert.That(innerAppender.FlushCount, Is.GreaterThanOrEqualTo(8));
        });
    }

    [Test]
    public async Task Dispose_ConcurrentlyFromMultipleThreads_ShouldBeIdempotent()
    {
        var innerAppender = new TestAppender();
        var asyncAppender = new AsyncLogAppender(innerAppender, bufferSize: 128);

        for (var i = 0; i < 20; i++)
        {
            asyncAppender.Append(new LogEntry(
                DateTime.UtcNow,
                LogLevel.Information,
                "TestLogger",
                string.Create(CultureInfo.InvariantCulture, $"Msg {i}"),
                Exception: null,
                Properties: null));
        }

        var disposeTasks = Enumerable.Range(0, 8).Select(_ => Task.Run(async () => await asyncAppender.DisposeAsync().ConfigureAwait(false))).ToArray();
        await Task.WhenAll(disposeTasks).ConfigureAwait(false);

        Assert.That(asyncAppender.Flush(TimeSpan.FromMilliseconds(50)), Is.False);
    }

    [Test]
    public void Append_WhenBufferFull_ShouldIncrementDroppedCount()
    {
        using var firstEntryStarted = new ManualResetEventSlim();
        using var releaseProcessing = new ManualResetEventSlim();
        var innerAppender = new BlockingAppender(firstEntryStarted, releaseProcessing);
        using var asyncAppender = new AsyncLogAppender(innerAppender, bufferSize: 2);

        try
        {
            asyncAppender.Append(new LogEntry(
                DateTime.UtcNow,
                LogLevel.Information,
                "TestLogger",
                "First",
                Exception: null,
                Properties: null));
            Assert.That(firstEntryStarted.Wait(TimeSpan.FromSeconds(2)), Is.True);

            for (var i = 0; i < 20; i++)
            {
                asyncAppender.Append(new LogEntry(
                    DateTime.UtcNow,
                    LogLevel.Information,
                    "TestLogger",
                    string.Create(CultureInfo.InvariantCulture, $"Overflow {i}"),
                    Exception: null,
                    Properties: null));
            }

            Assert.That(asyncAppender.DroppedCount, Is.GreaterThan(0));
        }
        finally
        {
            releaseProcessing.Set();
        }

        Assert.That(asyncAppender.Flush(TimeSpan.FromSeconds(2)), Is.True);
        Assert.That(innerAppender.ProcessedCount + asyncAppender.DroppedCount, Is.EqualTo(21));
    }

    [Test]
    public void Flush_WithNegativeTimeout_ShouldThrowArgumentOutOfRangeException()
    {
        using var asyncAppender = new AsyncLogAppender(new TestAppender());

        Assert.Throws<ArgumentOutOfRangeException>(() => asyncAppender.Flush(TimeSpan.FromMilliseconds(-1)));
    }

    [Test]
    public void Flush_WhenInnerAppenderFlushThrows_ShouldReportFailureAndNotifyErrorHandler()
    {
        var reportedExceptions = new List<Exception>();
        var observedResults = new List<bool>();
        var innerAppender = new ThrowingFlushAppender();
        using var asyncAppender = new AsyncLogAppender(
            innerAppender,
            bufferSize: 16,
            processingErrorHandler: reportedExceptions.Add);
        asyncAppender.OnFlushCompleted += (_, args) => observedResults.Add(args.Success);

        var result = asyncAppender.Flush(TimeSpan.FromSeconds(2));

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(observedResults, Is.EqualTo([false]));
            Assert.That(reportedExceptions, Has.Count.EqualTo(1));
            Assert.That(reportedExceptions[0], Is.TypeOf<InvalidOperationException>());
            Assert.That(reportedExceptions[0].Message, Is.EqualTo("Flush failed"));
        });
    }

    /// <summary>
    ///     验证 <see cref="AsyncLogAppender.DisposeAsync" /> 异步排空所有已入队日志、刷新内部输出器、
    ///     优先调用内部 <see cref="IAsyncDisposable" /> 并与 <see cref="AsyncLogAppender.Dispose" /> 保持幂等。
    /// </summary>
    [Test]
    public async Task DisposeAsync_ShouldDrainQueuedEntriesAndDisposeAsyncInnerAppender()
    {
        var innerAppender = new AsyncDisposableTestAppender();
        var asyncAppender = new AsyncLogAppender(innerAppender, bufferSize: 128);

        for (var i = 0; i < 30; i++)
        {
            asyncAppender.Append(new LogEntry(
                DateTime.UtcNow,
                LogLevel.Information,
                "TestLogger",
                string.Create(CultureInfo.InvariantCulture, $"AsyncDispose {i}"),
                Exception: null,
                Properties: null));
        }

        await asyncAppender.DisposeAsync().ConfigureAwait(false);
        await asyncAppender.DisposeAsync().ConfigureAwait(false);
        DisposeSync(asyncAppender);

        static void DisposeSync(IDisposable disposable) => disposable.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(asyncAppender.IsCompleted, Is.True);
            Assert.That(asyncAppender.PendingCount, Is.Zero);
            Assert.That(innerAppender.Entries, Has.Count.EqualTo(30));
            Assert.That(innerAppender.FlushCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(innerAppender.AsyncDisposeCount, Is.EqualTo(1));
            Assert.That(innerAppender.SyncDisposeCount, Is.Zero);
            Assert.Throws<ObjectDisposedException>(() => asyncAppender.Append(new LogEntry(
                DateTime.UtcNow,
                LogLevel.Information,
                "TestLogger",
                "AfterDisposeAsync",
                Exception: null,
                Properties: null)));
        });
    }

    /// <summary>
    ///     实现 <see cref="IAsyncDisposable" /> 的测试输出器，用于验证异步释放路径优先释放内部异步资源。
    /// </summary>
    private sealed class AsyncDisposableTestAppender : ILogAppender, IAsyncDisposable
    {
        private int _asyncDisposeCount;
        private int _flushCount;
        private int _syncDisposeCount;

        /// <summary>获取已接收的日志条目列表。</summary>
        public List<LogEntry> Entries { get; } = [];

        /// <summary>获取内部 <see cref="Flush" /> 被调用的次数。</summary>
        public int FlushCount => Volatile.Read(ref _flushCount);

        /// <summary>获取 <see cref="DisposeAsync" /> 被调用的次数。</summary>
        public int AsyncDisposeCount => Volatile.Read(ref _asyncDisposeCount);

        /// <summary>获取 <see cref="Dispose" /> 被调用的次数。</summary>
        public int SyncDisposeCount => Volatile.Read(ref _syncDisposeCount);

        /// <inheritdoc />
        public void Append(LogEntry entry)
        {
            lock (Entries)
            {
                Entries.Add(entry);
            }
        }

        /// <inheritdoc />
        public void Flush()
        {
            Interlocked.Increment(ref _flushCount);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Interlocked.Increment(ref _syncDisposeCount);
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            Interlocked.Increment(ref _asyncDisposeCount);
            return ValueTask.CompletedTask;
        }
    }

    // 辅助测试类
    private sealed class TestAppender : ILogAppender
    {
        public List<LogEntry> Entries { get; } = [];

        public void Append(LogEntry entry)
        {
            lock (Entries)
            {
                Entries.Add(entry);
            }
        }

        public void Flush()
        {
        }

        public void Dispose()
        {
        }
    }

    /// <summary>
    ///     使用同步信号阻塞后台消费线程的测试用 Appender。
    /// </summary>
    private sealed class BlockingAppender(
        ManualResetEventSlim firstEntryStarted,
        ManualResetEventSlim releaseProcessing) : ILogAppender
    {
        private readonly ManualResetEventSlim _firstEntryStarted = firstEntryStarted;
        private readonly ManualResetEventSlim _releaseProcessing = releaseProcessing;
        private int _processedCount;

        /// <summary>
        ///     获取已完成处理的日志条目数。
        /// </summary>
        public int ProcessedCount => Volatile.Read(ref _processedCount);

        /// <inheritdoc />
        public void Append(LogEntry entry)
        {
            _firstEntryStarted.Set();
            _releaseProcessing.Wait(TimeSpan.FromSeconds(5));
            Interlocked.Increment(ref _processedCount);
        }

        /// <inheritdoc />
        public void Flush()
        {
        }

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }

    private sealed class SignalingAppender(ManualResetEventSlim appendCompleted) : ILogAppender
    {
        private readonly ManualResetEventSlim _appendCompleted = appendCompleted;

        public int FlushCount
        {
            get; private set;
        }

        public void Append(LogEntry entry)
        {
            _appendCompleted.Set();
        }

        public void Flush()
        {
            FlushCount++;
        }

        public void Dispose()
        {
        }
    }

    private sealed class ThrowingAppender : ILogAppender
    {
        public void Append(LogEntry entry)
        {
            throw new InvalidOperationException("Test exception");
        }

        public void Flush()
        {
        }

        public void Dispose()
        {
        }
    }

    private sealed class CancellationAppender : ILogAppender
    {
        public void Append(LogEntry entry)
        {
            throw new OperationCanceledException("Simulated cancellation");
        }

        public void Flush()
        {
        }

        public void Dispose()
        {
        }
    }

    /// <summary>
    ///     验证内部 Appender 的 Append 与 Flush 不会出现跨线程并发重入。
    /// </summary>
    private sealed class SingleThreadCheckingAppender : ILogAppender
    {
        private int _activeCalls;
        private int _appendCount;
        private int _concurrentAccessDetected;
        private int _flushCount;

        public int AppendCount => Volatile.Read(ref _appendCount);

        public int FlushCount => Volatile.Read(ref _flushCount);

        public bool ConcurrentAccessDetected => Volatile.Read(ref _concurrentAccessDetected) != 0;

        public void Append(LogEntry entry)
        {
            Enter();
            try
            {
                Interlocked.Increment(ref _appendCount);
            }
            finally
            {
                Exit();
            }
        }

        public void Flush()
        {
            Enter();
            try
            {
                Interlocked.Increment(ref _flushCount);
            }
            finally
            {
                Exit();
            }
        }

        public void Dispose()
        {
        }

        private void Enter()
        {
            if (Interlocked.Increment(ref _activeCalls) > 1)
            {
                Interlocked.Exchange(ref _concurrentAccessDetected, 1);
            }
        }

        private void Exit()
        {
            Interlocked.Decrement(ref _activeCalls);
        }
    }

    /// <summary>
    ///     在 Flush 时抛出异常的测试用 Appender，用于验证失败状态能准确传播到调用方与事件观察者。
    /// </summary>
    private sealed class ThrowingFlushAppender : ILogAppender
    {
        public void Append(LogEntry entry)
        {
        }

        public void Flush()
        {
            throw new InvalidOperationException("Flush failed");
        }

        public void Dispose()
        {
        }
    }
}
