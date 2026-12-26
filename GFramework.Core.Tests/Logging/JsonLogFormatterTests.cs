// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Logging.Formatters;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace GFramework.Core.Tests.Logging;

/// <summary>
///     测试 JsonLogFormatter 的功能和行为
/// </summary>
[TestFixture]
[Category("Unit")]
public class JsonLogFormatterTests
{
    [SetUp]
    public void SetUp()
    {
        _formatter = new JsonLogFormatter();
    }

    private JsonLogFormatter _formatter = null!;

    [Test]
    public void Format_WithBasicEntry_ShouldProduceValidJson()
    {
        var timestamp = new DateTime(2026, 2, 26, 10, 30, 45, 123, DateTimeKind.Utc);
        var entry = new LogEntry(timestamp, LogLevel.Information, "TestLogger", "Test message", Exception: null, Properties: null);

        var result = _formatter.Format(entry);

        Assert.That(() => JsonDocument.Parse(result), Throws.Nothing);

        var doc = JsonDocument.Parse(result);
        Assert.That(doc.RootElement.GetProperty("level").GetString(), Is.EqualTo("INFORMATION"));
        Assert.That(doc.RootElement.GetProperty("logger").GetString(), Is.EqualTo("TestLogger"));
        Assert.That(doc.RootElement.GetProperty("message").GetString(), Is.EqualTo("Test message"));
    }

    [Test]
    public void Format_WithException_ShouldIncludeExceptionDetails()
    {
        var exception = new InvalidOperationException("Test exception");
        var entry = new LogEntry(DateTime.UtcNow, LogLevel.Error, "TestLogger", "Error occurred", exception, Properties: null);

        var result = _formatter.Format(entry);

        var doc = JsonDocument.Parse(result);
        var exceptionObj = doc.RootElement.GetProperty("exception");

        Assert.That(exceptionObj.GetProperty("type").GetString(), Does.Contain("InvalidOperationException"));
        Assert.That(exceptionObj.GetProperty("message").GetString(), Is.EqualTo("Test exception"));
        Assert.That(exceptionObj.TryGetProperty("stackTrace", out _), Is.True);
    }

    [Test]
    public void Format_WithProperties_ShouldIncludePropertiesObject()
    {
        var properties = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["UserId"] = 12345,
            ["UserName"] = "TestUser",
            ["IsActive"] = true,
        };
        var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "User action", Exception: null, properties);

        var result = _formatter.Format(entry);

        var doc = JsonDocument.Parse(result);
        if (doc.RootElement.TryGetProperty("properties", out var propsObj))
        {
            // 使用 TryGetProperty 来安全访问属性
            Assert.That(
                propsObj.TryGetProperty("userId", out var userIdProp) ||
                propsObj.TryGetProperty("UserId", out userIdProp), Is.True,
                $"userId/UserId not found. Available properties: {string.Join(", ", propsObj.EnumerateObject().Select(p => p.Name))}");
            Assert.That(userIdProp.GetInt32(), Is.EqualTo(12345));

            Assert.That(
                propsObj.TryGetProperty("userName", out var userNameProp) ||
                propsObj.TryGetProperty("UserName", out userNameProp), Is.True);
            Assert.That(userNameProp.GetString(), Is.EqualTo("TestUser"));

            Assert.That(
                propsObj.TryGetProperty("isActive", out var isActiveProp) ||
                propsObj.TryGetProperty("IsActive", out isActiveProp), Is.True);
            Assert.That(isActiveProp.GetBoolean(), Is.True);
        }
        else
        {
            Assert.Fail($"Properties object should be present when properties are provided. JSON: {result}");
        }
    }

    [Test]
    public void Format_WithNullProperty_ShouldHandleNull()
    {
        var properties = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["Key1"] = null,
            ["Key2"] = "value",
        };
        var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Test message", Exception: null, properties);

        var result = _formatter.Format(entry);

        var doc = JsonDocument.Parse(result);
        if (doc.RootElement.TryGetProperty("properties", out var propsObj))
        {
            // 使用 TryGetProperty 来安全访问属性
            Assert.That(
                propsObj.TryGetProperty("key1", out var key1Prop) || propsObj.TryGetProperty("Key1", out key1Prop),
                Is.True,
                $"key1/Key1 not found. Available properties: {string.Join(", ", propsObj.EnumerateObject().Select(p => p.Name))}");
            Assert.That(key1Prop.ValueKind, Is.EqualTo(JsonValueKind.Null));

            Assert.That(
                propsObj.TryGetProperty("key2", out var key2Prop) || propsObj.TryGetProperty("Key2", out key2Prop),
                Is.True);
            Assert.That(key2Prop.GetString(), Is.EqualTo("value"));
        }
        else
        {
            Assert.Fail($"Properties object should be present when properties are provided. JSON: {result}");
        }
    }

    [Test]
    public void Format_WithAllLogLevels_ShouldFormatCorrectly()
    {
        var levels = new[]
            { LogLevel.Trace, LogLevel.Debug, LogLevel.Information, LogLevel.Warning, LogLevel.Error, LogLevel.Critical };
        var expectedStrings = new[] { "TRACE", "DEBUG", "INFORMATION", "WARNING", "ERROR", "CRITICAL" };

        for (int i = 0; i < levels.Length; i++)
        {
            var entry = new LogEntry(DateTime.UtcNow, levels[i], "TestLogger", "Test", Exception: null, Properties: null);
            var result = _formatter.Format(entry);

            var doc = JsonDocument.Parse(result);
            Assert.That(doc.RootElement.GetProperty("level").GetString(), Is.EqualTo(expectedStrings[i]));
        }
    }

    [Test]
    public void Format_WithSpecialCharacters_ShouldEscapeCorrectly()
    {
        var message = "Test \"quoted\" and \n newline";
        var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", message, Exception: null, Properties: null);

        var result = _formatter.Format(entry);

        var doc = JsonDocument.Parse(result);
        Assert.That(doc.RootElement.GetProperty("message").GetString(), Is.EqualTo(message));
    }

    [Test]
    public void Format_ShouldUseIso8601Timestamp()
    {
        var timestamp = new DateTime(2026, 2, 26, 10, 30, 45, 123, DateTimeKind.Utc);
        var entry = new LogEntry(timestamp, LogLevel.Information, "TestLogger", "Test", Exception: null, Properties: null);

        var result = _formatter.Format(entry);

        var doc = JsonDocument.Parse(result);
        var timestampStr = doc.RootElement.GetProperty("timestamp").GetString();

        Assert.That(timestampStr, Does.Contain("2026-02-26"));
        Assert.That(timestampStr, Does.Contain("T"));
    }

    [Test]
    public void Format_WithComplexProperties_ShouldSerializeCorrectly()
    {
        var properties = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["Number"] = 123,
            ["String"] = "test",
            ["Boolean"] = true,
            ["Null"] = null,
            ["Array"] = new[] { 1, 2, 3 },
        };
        var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "TestLogger", "Test", Exception: null, properties);

        var result = _formatter.Format(entry);

        Assert.That(() => JsonDocument.Parse(result), Throws.Nothing);
    }

    /// <summary>
    ///     验证 <see cref="JsonLogFormatter" /> 的 <see cref="Utf8JsonWriter" /> 路径能够无反射输出
    ///     嵌套字典、数组、时间/GUID/枚举、非有限浮点数与超深嵌套回退值。
    /// </summary>
    [Test]
    public void Format_WithRichStructuredValuesAndNonFiniteNumbers_ShouldProduceValidJson()
    {
        var guid = new Guid(0x11111111, 0x2222, 0x3333, 0x44, 0x44, 0x55, 0x55, 0x55, 0x55, 0x55, 0x55) /* 11111111-2222-3333-4444-555555555555 */;
        var nested = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["InnerKey"] = "inner-value",
            ["InnerCount"] = 7L,
        };
        var nonGeneric = new System.Collections.Hashtable
        {
            ["TableKey"] = 42,
        };
        var properties = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["Guid"] = guid,
            ["Span"] = TimeSpan.FromSeconds(12.5),
            ["EnumLevel"] = LogLevel.Warning,
            ["NaN"] = double.NaN,
            ["PosInf"] = float.PositiveInfinity,
            ["Nested"] = nested,
            ["Hashtable"] = nonGeneric,
            ["Items"] = new object?[] { 1, "two", null, true },
        };
        var entry = new LogEntry(
            new DateTime(2026, 5, 1, 8, 0, 0, DateTimeKind.Utc),
            LogLevel.Warning,
            "AotLogger",
            "Structured event",
            Exception: null,
            properties);

        var result = _formatter.Format(entry);

        using var doc = JsonDocument.Parse(result);
        var props = doc.RootElement.GetProperty("properties");
        Assert.Multiple(() =>
        {
            Assert.That(props.GetProperty("Guid").GetGuid(), Is.EqualTo(guid));
            Assert.That(props.GetProperty("Span").GetString(), Is.EqualTo("00:00:12.5000000"));
            Assert.That(props.GetProperty("EnumLevel").GetString(), Is.EqualTo("Warning"));
            Assert.That(props.GetProperty("NaN").GetString(), Is.EqualTo("NaN"));
            Assert.That(props.GetProperty("PosInf").GetString(), Is.EqualTo("Infinity"));
            Assert.That(props.GetProperty("Nested").GetProperty("InnerKey").GetString(), Is.EqualTo("inner-value"));
            Assert.That(props.GetProperty("Nested").GetProperty("InnerCount").GetInt64(), Is.EqualTo(7L));
            Assert.That(props.GetProperty("Hashtable").GetProperty("TableKey").GetInt32(), Is.EqualTo(42));
            Assert.That(props.GetProperty("Items").GetArrayLength(), Is.EqualTo(4));
        });
    }

    /// <summary>
    ///     验证传入 <see langword="null" /> 日志条目时抛出 <see cref="ArgumentNullException" />。
    /// </summary>
    [Test]
    public void Format_WithNullEntry_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _formatter.Format(null!));
    }
}
