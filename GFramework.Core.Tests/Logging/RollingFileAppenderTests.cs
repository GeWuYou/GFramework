// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Logging.Appenders;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace GFramework.Core.Tests.Logging;

/// <summary>
///     测试 RollingFileAppender 的功能和行为
/// </summary>
[TestFixture]
[Category("Integration")]
public class RollingFileAppenderTests
{
    [SetUp]
    public void SetUp()
    {
        _testDir = Path.Combine(Path.GetTempPath(), $"rolling_test_{Guid.NewGuid()}");
        Directory.CreateDirectory(_testDir);
        _testFilePath = Path.Combine(_testDir, "app.log");
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_testDir))
        {
            try
            {
                Directory.Delete(_testDir, recursive: true);
            }
            catch
            {
            }
        }
    }

    private string _testDir = null!;
    private string _testFilePath = null!;

    [Test]
    public void Constructor_WithInvalidMaxFileSize_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new RollingFileAppender(_testFilePath, maxFileSize: 0));
        Assert.Throws<ArgumentException>(() => new RollingFileAppender(_testFilePath, maxFileSize: -1));
    }

    [Test]
    public void Constructor_WithInvalidMaxFileCount_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new RollingFileAppender(_testFilePath, maxFileCount: 0));
        Assert.Throws<ArgumentException>(() => new RollingFileAppender(_testFilePath, maxFileCount: -1));
    }

    [Test]
    public void Append_WhenFileSizeExceedsLimit_ShouldRollFiles()
    {
        using (var appender = new RollingFileAppender(_testFilePath, maxFileSize: 500, maxFileCount: 3))
        {
            // 写入足够多的日志触发轮转
            for (int i = 0; i < 20; i++)
            {
                var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger",
                    string.Create(CultureInfo.InvariantCulture, $"This is a test message number {i} with some padding to increase size"), Exception: null, Properties: null);
                appender.Append(entry);
            }

            appender.Flush();
        }

        // 检查是否生成了多个文件
        var files = Directory.GetFiles(_testDir, "*.log");
        Assert.That(files.Length, Is.GreaterThan(1));
    }

    [Test]
    public void Append_ShouldNotExceedMaxFileCount()
    {
        const int maxFileCount = 3;
        using (var appender = new RollingFileAppender(_testFilePath, maxFileSize: 300, maxFileCount: maxFileCount))
        {
            // 写入大量日志触发多次轮转
            for (int i = 0; i < 50; i++)
            {
                var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger",
                    string.Create(CultureInfo.InvariantCulture, $"This is a test message number {i} with some padding to increase size significantly"), Exception: null, Properties: null);
                appender.Append(entry);
            }

            appender.Flush();
        }

        var files = Directory.GetFiles(_testDir, "*.log");
        Assert.That(files.Length, Is.LessThanOrEqualTo(maxFileCount));
    }

    [Test]
    public void Append_RolledFiles_ShouldHaveCorrectNaming()
    {
        using (var appender = new RollingFileAppender(_testFilePath, maxFileSize: 400, maxFileCount: 3))
        {
            for (int i = 0; i < 30; i++)
            {
                var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger",
                    string.Create(CultureInfo.InvariantCulture, $"Test message {i} with padding to trigger rolling"), Exception: null, Properties: null);
                appender.Append(entry);
            }

            appender.Flush();
        }

        var files = Directory.GetFiles(_testDir, "*.log")
            .Select(static path => Path.GetFileName(path) ?? string.Empty)
            .Order(System.StringComparer.Ordinal)
            .ToArray();

        // 应该有 app.log, app.1.log, app.2.log 等
        Assert.That(files, Does.Contain("app.log"));
        if (files.Length > 1)
        {
            Assert.That(
                files.Any(f =>
                    f.StartsWith("app.", System.StringComparison.Ordinal) &&
                    f.EndsWith(".log", System.StringComparison.Ordinal) &&
                    !string.Equals(f, "app.log", System.StringComparison.Ordinal)),
                Is.True);
        }
    }

    [Test]
    public void Append_AfterDispose_ShouldThrowObjectDisposedException()
    {
        var appender = new RollingFileAppender(_testFilePath);
        appender.Dispose();

        var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Test message", Exception: null, Properties: null);

        Assert.Throws<ObjectDisposedException>(() => appender.Append(entry));
    }

    [Test]
    public void Append_WithSmallMaxFileSize_ShouldRollFrequently()
    {
        using (var appender = new RollingFileAppender(_testFilePath, maxFileSize: 200, maxFileCount: 5))
        {
            for (int i = 0; i < 10; i++)
            {
                var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger",
                    "This is a longer message to trigger rolling more frequently", Exception: null, Properties: null);
                appender.Append(entry);
            }

            appender.Flush();
        }

        var files = Directory.GetFiles(_testDir, "*.log");
        Assert.That(files.Length, Is.GreaterThan(1));
    }

    [Test]
    public void Flush_ShouldEnsureDataWritten()
    {
        using (var appender = new RollingFileAppender(_testFilePath))
        {
            var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Test message", Exception: null, Properties: null);

            appender.Append(entry);
            appender.Flush();
        }

        Assert.That(File.Exists(_testFilePath), Is.True);
        var content = File.ReadAllText(_testFilePath);
        Assert.That(content, Does.Contain("Test message"));
    }

    [Test]
    public void Append_WithSingleMaxFileCount_ShouldRotateByReplacingBaseFile()
    {
        using (var appender = new RollingFileAppender(_testFilePath, maxFileSize: 200, maxFileCount: 1))
        {
            for (var i = 0; i < 20; i++)
            {
                var entry = new LogEntry(
                    DateTime.UtcNow,
                    LogLevel.Information,
                    "TestLogger",
                    string.Create(CultureInfo.InvariantCulture, $"Single-file rolling message {i} with padding"),
                    Exception: null,
                    Properties: null);
                appender.Append(entry);
            }

            appender.Flush();
        }

        var files = Directory.GetFiles(_testDir, "*.log");
        Assert.Multiple(() =>
        {
            Assert.That(files, Has.Length.EqualTo(1));
            Assert.That(Path.GetFileName(files[0]), Is.EqualTo("app.log"));
            Assert.That(new FileInfo(_testFilePath).Length, Is.LessThanOrEqualTo(250));
        });
    }

    /// <summary>
    ///     验证轮转失败时按有界指数退避抑制高频重试，并在底层错误恢复后重置退避窗口。
    /// </summary>
    [Test]
    public void Append_WhenRollFails_ShouldApplyBoundedExponentialBackoffAndResetOnRecovery()
    {
        var clock = new FakeTimeProvider();
        var shouldFailMove = true;
        var moveAttempts = 0;

        void ControlledMove(string source, string destination)
        {
            moveAttempts++;
            if (shouldFailMove)
            {
                throw new IOException("Simulated disk/permission error during roll.");
            }

            File.Move(source, destination);
        }

        var retryOptions = new RollingFileAppender.RollRetryOptions(
            clock,
            InitialBackoff: TimeSpan.FromSeconds(1),
            MaxBackoff: TimeSpan.FromSeconds(3),
            MoveFile: ControlledMove);
        using var appender = new RollingFileAppender(_testFilePath, 64, 3, formatter: null, filter: null, retryOptions);

        // 首次超限触发轮转失败并进入 1s 退避窗口；窗口内多次追加不得热循环重试。
        appender.Append(CreateEntry(new string('A', 70)));
        appender.Append(CreateEntry("trigger-1"));
        clock.Advance(TimeSpan.FromMilliseconds(900));
        for (var i = 0; i < 5; i++)
        {
            appender.Append(CreateEntry("during-backoff-1"));
        }

        Assert.That(moveAttempts, Is.EqualTo(1));
        Assert.That(appender.ConsecutiveRollFailures, Is.EqualTo(1));

        // 达到 1s 后重试失败（退避倍增至 2s），达到 2s 后再次失败（退避钳制至 MaxBackoff = 3s）。
        clock.Advance(TimeSpan.FromMilliseconds(100));
        appender.Append(CreateEntry("trigger-2"));
        clock.Advance(TimeSpan.FromMilliseconds(1900));
        appender.Append(CreateEntry("during-backoff-2"));
        Assert.That(moveAttempts, Is.EqualTo(2));

        clock.Advance(TimeSpan.FromMilliseconds(100));
        appender.Append(CreateEntry("trigger-3"));
        clock.Advance(TimeSpan.FromMilliseconds(2900));
        appender.Append(CreateEntry("during-backoff-3"));
        Assert.That(moveAttempts, Is.EqualTo(3));

        // 恢复文件移动并跨过 3s 上限后，轮转成功并重置失败计数。
        shouldFailMove = false;
        clock.Advance(TimeSpan.FromMilliseconds(100));
        appender.Append(CreateEntry("trigger-recover"));
        Assert.Multiple(() =>
        {
            Assert.That(moveAttempts, Is.EqualTo(4));
            Assert.That(appender.ConsecutiveRollFailures, Is.Zero);
        });
    }

    private static LogEntry CreateEntry(string text) => new(
        DateTime.UtcNow,
        LogLevel.Information,
        "TestLogger",
        text,
        Exception: null,
        Properties: null);

    /// <summary>
    ///     确定性可推进时间源，用于在无阻塞的情况下精确验证滚动日志退避窗口。
    /// </summary>
    private sealed class FakeTimeProvider : TimeProvider
    {
        private long _timestamp;

        /// <inheritdoc />
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc />
        public override long GetTimestamp() => _timestamp;

        /// <summary>
        ///     将单调时间戳向前推进指定时长。
        /// </summary>
        /// <param name="delta">要推进的时长。</param>
        public void Advance(TimeSpan delta)
        {
            _timestamp += delta.Ticks;
        }
    }
}
