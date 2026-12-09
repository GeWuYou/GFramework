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
        using var asyncAppender = new AsyncLogAppender(innerAppender, bufferSize: 10000);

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
}
