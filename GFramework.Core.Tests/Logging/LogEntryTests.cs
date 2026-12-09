// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Logging;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace GFramework.Core.Tests.Logging;

/// <summary>
///     测试 LogEntry 的功能和行为
/// </summary>
[TestFixture]
[Category("Unit")]
public class LogEntryTests
{
    [Test]
    public void Constructor_WithAllParameters_ShouldCreateEntry()
    {
        var timestamp = DateTime.UtcNow;
        var properties = new Dictionary<string, object?>(StringComparer.Ordinal) { ["Key1"] = "Value1" };
        var exception = new InvalidOperationException("Test");

        var entry = new LogEntry(timestamp, LogLevel.Information, "TestLogger", "Test message", exception, properties);

        Assert.That(entry.Timestamp, Is.EqualTo(timestamp));
        Assert.That(entry.Level, Is.EqualTo(LogLevel.Information));
        Assert.That(entry.LoggerName, Is.EqualTo("TestLogger"));
        Assert.That(entry.Message, Is.EqualTo("Test message"));
        Assert.That(entry.Exception, Is.SameAs(exception));
        Assert.That(entry.Properties, Is.SameAs(properties));
    }

    [Test]
    public void Constructor_WithNullException_ShouldWork()
    {
        var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Test message", Exception: null, Properties: null);

        Assert.That(entry.Exception, Is.Null);
    }

    [Test]
    public void Constructor_WithNullProperties_ShouldWork()
    {
        var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Test message", Exception: null, Properties: null);

        Assert.That(entry.Properties, Is.Null);
    }

    [Test]
    public void GetAllProperties_WithNoProperties_ShouldReturnEmpty()
    {
        var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Test message", Exception: null, Properties: null);

        var allProps = entry.GetAllProperties();

        Assert.That(allProps.Count, Is.EqualTo(0));
    }

    [Test]
    public void GetAllProperties_WithProperties_ShouldReturnOnlyProperties()
    {
        var properties = new Dictionary<string, object?>(StringComparer.Ordinal) { ["PropKey"] = "PropValue" };
        var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Test message", Exception: null, properties);

        var allProps = entry.GetAllProperties();

        Assert.Multiple(() =>
        {
            Assert.That(allProps.Count, Is.EqualTo(1));
            Assert.That(allProps["PropKey"], Is.EqualTo("PropValue"));
        });
    }

    [Test]
    public void GetAllProperties_WithEmptyProperties_ShouldReturnEmpty()
    {
        var properties = new Dictionary<string, object?>(StringComparer.Ordinal);
        var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Test message", Exception: null, properties);

        var allProps = entry.GetAllProperties();

        Assert.That(allProps.Count, Is.EqualTo(0));
    }

    [Test]
    public void RecordEquality_WithSameValues_ShouldBeEqual()
    {
        var timestamp = DateTime.UtcNow;
        var properties = new Dictionary<string, object?>(StringComparer.Ordinal) { ["Key1"] = "Value1" };

        var entry1 = new LogEntry(timestamp, LogLevel.Information, "TestLogger", "Test message", Exception: null, properties);
        var entry2 = new LogEntry(timestamp, LogLevel.Information, "TestLogger", "Test message", Exception: null, properties);

        Assert.That(entry1, Is.EqualTo(entry2));
    }

    [Test]
    public void RecordEquality_WithDifferentValues_ShouldNotBeEqual()
    {
        var timestamp = DateTime.UtcNow;

        var entry1 = new LogEntry(timestamp, LogLevel.Information, "TestLogger", "Test message 1", Exception: null, Properties: null);
        var entry2 = new LogEntry(timestamp, LogLevel.Information, "TestLogger", "Test message 2", Exception: null, Properties: null);

        Assert.That(entry1, Is.Not.EqualTo(entry2));
    }
}
