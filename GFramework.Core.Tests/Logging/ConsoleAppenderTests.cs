// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Logging.Appenders;
using GFramework.Core.Logging.Filters;
using GFramework.Core.Logging.Formatters;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace GFramework.Core.Tests.Logging;

/// <summary>
///     测试 ConsoleAppender 的功能和行为
/// </summary>
[TestFixture]
[Category("Unit")]
public class ConsoleAppenderTests
{
    [SetUp]
    public void SetUp()
    {
        _stringWriter = new StringWriter();
        _appender = new ConsoleAppender(new DefaultLogFormatter(), _stringWriter, useColors: false);
    }

    [TearDown]
    public void TearDown()
    {
        _appender?.Dispose();
        _stringWriter?.Dispose();
    }

    private StringWriter _stringWriter = null!;
    private ConsoleAppender _appender = null!;

    [Test]
    public void Constructor_WithNullFormatter_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ConsoleAppender(null!));
    }

    [Test]
    public void Append_ShouldWriteToWriter()
    {
        var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Test message", Exception: null, Properties: null);

        _appender.Append(entry);

        var output = _stringWriter.ToString();
        Assert.That(output, Does.Contain("Test message"));
        Assert.That(output, Does.Contain("INFO"));
    }

    [Test]
    public void Append_WithFilter_ShouldRespectFilter()
    {
        var filter = new LogLevelFilter(LogLevel.Warning);
        var appender = new ConsoleAppender(new DefaultLogFormatter(), _stringWriter, useColors: false, filter: filter);

        var infoEntry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Info message", Exception: null, Properties: null);
        var warningEntry = new LogEntry(DateTime.UtcNow, LogLevel.Warning, "TestLogger", "Warning message", Exception: null, Properties: null);

        appender.Append(infoEntry);
        appender.Append(warningEntry);

        var output = _stringWriter.ToString();
        Assert.That(output, Does.Not.Contain("Info message"));
        Assert.That(output, Does.Contain("Warning message"));

        appender.Dispose();
    }

    [Test]
    public void Flush_ShouldFlushWriter()
    {
        var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Test message", Exception: null, Properties: null);

        _appender.Append(entry);
        _appender.Flush();

        var output = _stringWriter.ToString();
        Assert.That(output, Does.Contain("Test message"));
    }

    [Test]
    public void Dispose_ShouldFlushWriter()
    {
        var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Test message", Exception: null, Properties: null);

        _appender.Append(entry);
        _appender.Dispose();

        var output = _stringWriter.ToString();
        Assert.That(output, Does.Contain("Test message"));
    }

    [Test]
    public void Append_MultipleEntries_ShouldWriteAll()
    {
        for (int i = 0; i < 10; i++)
        {
            var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", string.Create(CultureInfo.InvariantCulture, $"Message {i}"), Exception: null, Properties: null);
            _appender.Append(entry);
        }

        var output = _stringWriter.ToString();
        for (int i = 0; i < 10; i++)
        {
            Assert.That(output, Does.Contain(string.Create(CultureInfo.InvariantCulture, $"Message {i}")));
        }
    }
}
