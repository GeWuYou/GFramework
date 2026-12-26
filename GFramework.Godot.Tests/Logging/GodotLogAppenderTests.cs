// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Core.Abstractions.Logging;
using GFramework.Godot.Logging;
using Microsoft.Extensions.Logging;

namespace GFramework.Godot.Tests.Logging;

/// <summary>
///     Verifies the Godot appender edge that adapts Core log entries to Godot output rendering.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotLogAppenderTests
{
    /// <summary>
    ///     Verifies that the appender renders Core log entry data and entry-provided structured properties.
    /// </summary>
    [Test]
    public void Render_Should_Use_Core_LogEntry_And_Entry_Properties()
    {
        var appender = new GodotLogAppender(new GodotLoggerOptions
        {
            Mode = GodotLoggerMode.Release,
            ReleaseOutputTemplate = "{timestamp:yyyyMMdd}|{level:u3}|{category}|{message}{properties}",
        });
        var entry = new LogEntry(
            new DateTime(2026, 5, 3, 4, 5, 6, DateTimeKind.Utc),
            LogLevel.Information,
            "Game.Services.Inventory",
            "Ready",
Exception: null,
            new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["   "] = "ignored",
                ["Scene"] = "Boot",
                ["Score"] = 12.5m,
            });

        var result = appender.Render(entry);

        Assert.Multiple(() =>
        {
            Assert.That(result, Does.StartWith("20260503|INF|Game.Services.Inventory|Ready | "));
            Assert.That(result, Does.Contain("Scene=Boot"));
            Assert.That(result, Does.Contain("Score=12.5"));
        });
    }

    /// <summary>
    ///     Verifies that dynamic option providers are evaluated for each rendered log entry.
    /// </summary>
    [Test]
    public void Render_Should_Use_Latest_Options_From_Provider()
    {
        var options = new GodotLoggerOptions
        {
            Mode = GodotLoggerMode.Release,
            ReleaseOutputTemplate = "[release] {message}",
        };
        var appender = new GodotLogAppender(() => options);
        var entry = new LogEntry(
            DateTime.UtcNow,
            LogLevel.Warning,
            "Game",
            "Reloaded",
Exception: null,
Properties: null);

        var releaseResult = appender.Render(entry);

        options = new GodotLoggerOptions
        {
            Mode = GodotLoggerMode.Debug,
            DebugOutputTemplate = "[debug] {message}",
        };

        var debugResult = appender.Render(entry);

        Assert.Multiple(() =>
        {
            Assert.That(releaseResult, Is.EqualTo("[release] Reloaded"));
            Assert.That(debugResult, Is.EqualTo("[debug] Reloaded"));
        });
    }

    /// <summary>
    ///     Verifies that Debug mode escapes BBCode brackets in untrusted log fields while preserving template tags,
    ///     and that Release mode leaves brackets unescaped for plain-text output.
    /// </summary>
    [Test]
    public void Render_ShouldEscapeBbCodeInDebugModeOnly()
    {
        var debugOptions = new GodotLoggerOptions
        {
            Mode = GodotLoggerMode.Debug,
            DebugOutputTemplate = "[color={color}][{level:u3}][/color] [{category:l8}] {message}{properties}",
        };
        debugOptions.Colors[LogLevel.Warning] = "orange[/color][b]";

        var releaseOptions = new GodotLoggerOptions
        {
            Mode = GodotLoggerMode.Release,
            ReleaseOutputTemplate = "[{level:u3}] [{category}] {message}{properties}",
        };

        var entry = new LogEntry(
            new DateTime(2026, 5, 3, 4, 5, 6, DateTimeKind.Utc),
            LogLevel.Warning,
            "Game.[Inject]Category",
            "Hello [b]world[/b] [/color]",
            Exception: null,
            new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["Tag[0]"] = "[url=bad]click[/url]",
            });

        var debugRendered = new GodotLogAppender(debugOptions).Render(entry);
        var releaseRendered = new GodotLogAppender(releaseOptions).Render(entry);

        Assert.Multiple(() =>
        {
            Assert.That(debugRendered, Does.StartWith("[color=orange/colorb][WRN][/color] "));
            Assert.That(debugRendered, Does.Contain("[lb]b[rb]world[lb]/b[rb] [lb]/color[rb]"));
            Assert.That(debugRendered, Does.Contain("Tag[lb]0[rb]=[lb]url=bad[rb]click[lb]/url[rb]"));
            Assert.That(debugRendered, Does.Not.Contain("[b]world"));
            Assert.That(debugRendered, Does.Not.Contain("[url=bad]"));
            Assert.That(releaseRendered, Does.Contain("Hello [b]world[/b] [/color]"));
            Assert.That(releaseRendered, Does.Contain("Tag[0]=[url=bad]click[/url]"));
        });
    }
}
