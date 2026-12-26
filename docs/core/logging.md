---
title: "Application Logging"
description: "Use standard Microsoft.Extensions.Logging (ILogger<T> and ILoggerFactory) with optional GFramework file, rolling, async, and JSON appender pipelines."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["ILogger<T>", "ILoggerFactory", "AppenderLoggerProvider", "LoggingConfiguration", "LoggingConfigurationLoader", "ILogAppender"]
difficulty: "beginner"
---

# Application Logging {#overview}

GFramework standardizes application logging on `Microsoft.Extensions.Logging`. Services accept `ILogger<T>` through constructor injection, and the composition root configures `ILoggerFactory`—using built-in .NET providers, third-party sinks, or GFramework's optional `AppenderLoggerProvider` pipeline (console, file, rolling file, async buffering, and JSON formatting).

## When to Use

- **Default path**: Configure `AddLogging(...)` on `IServiceCollection` or `LoggerFactory.Create(...)` in the composition root and inject `ILogger<T>` into every service.
- **Built-in file/rolling/async sinks**: Use `LoggingConfigurationLoader.CreateFactory(...)` or `AppenderLoggerProvider` when you want structured JSON/text log files, rolling log retention, or asynchronous non-blocking file writes without adding extra third-party logging packages.
- **Engine output**: In Godot projects, register the engine logger provider documented in [Godot Logging](../godot/logging.md).

## Setup

`GeWuYou.GFramework.Core` references `Microsoft.Extensions.Logging` (targeting `net8.0`, `net9.0`, and `net10.0`), but does **not** pull `Microsoft.Extensions.Logging.Console` transitively. Standalone apps that use `AddConsole()` or `AddSimpleConsole()` should install `Microsoft.Extensions.Logging.Console` explicitly:

```bash
dotnet add package GeWuYou.GFramework.Core
# Optional: add explicitly when using AddConsole() / AddSimpleConsole() in standalone apps
dotnet add package Microsoft.Extensions.Logging.Console
```

## Minimal Working Example

### Standard DI and Structured Logging

Accept `ILogger<T>` in service constructors and pass structured parameters instead of pre-formatted interpolated strings:

```csharp
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

public sealed class MatchmakingService(ILogger<MatchmakingService> logger)
{
    public void OnPlayerMatched(string playerId, int pingMs)
    {
        logger.LogInformation(
            "Player matched: {PlayerId} ({PingMs} ms)",
            playerId,
            pingMs);
    }
}

public static class LoggingDemo
{
    public static async Task RunAsync()
    {
        var services = new ServiceCollection();
        services.AddLogging(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Information);
            builder.AddSimpleConsole();
        });
        services.AddSingleton<MatchmakingService>();

        await using var provider = services.BuildServiceProvider();
        var service = provider.GetRequiredService<MatchmakingService>();
        service.OnPlayerMatched("player-42", 28);
    }
}
```

When using `Architecture` (as shown in `Samples/MinimalApp`), each `Architecture` instance registers `services.AddLogging()` by default and owns its per-instance `ILoggerFactory`, disposing it during `DestroyAsync()`. Add concrete providers (such as `builder.AddConsole()` after referencing `Microsoft.Extensions.Logging.Console`, or an engine/appender provider) inside `ConfigureServices` or pass an explicit `ILoggerFactory` to `Architecture`.

### Optional Appender Pipeline (Rolling File + JSON)

To route standard `ILogger<T>` calls through GFramework's `ConsoleAppender`, `FileAppender`, `RollingFileAppender`, `AsyncLogAppender`, or `StatisticsAppender`, build an `ILoggerFactory` with `LoggingConfigurationLoader.CreateFactory`:

```csharp
using GFramework.Core.Logging;
using Microsoft.Extensions.Logging;

var config = new LoggingConfiguration
{
    MinLevel = LogLevel.Information,
    LoggerLevels =
    {
        ["MyGame.Physics"] = LogLevel.Warning,
    },
    Appenders =
    [
        new AppenderConfiguration { Type = "Console", Formatter = "Default", UseColors = true },
        new AppenderConfiguration
        {
            Type = "Async",
            BufferSize = 4096,
            InnerAppender = new AppenderConfiguration
            {
                Type = "RollingFile",
                FilePath = "logs/game.jsonl",
                Formatter = "Json",
                MaxFileSize = 10 * 1024 * 1024,
                MaxFileCount = 5,
            },
        },
    ],
};

// Caller owns the factory; disposing flushes and disposes all configured appenders.
using ILoggerFactory loggerFactory = LoggingConfigurationLoader.CreateFactory(config);
ILogger logger = loggerFactory.CreateLogger("MyGame.Session");
logger.LogInformation("Session started for map {MapId}", "arena-01");
```

You can also load `LoggingConfiguration` directly from disk or JSON strings via `LoggingConfigurationLoader.LoadFromJson(filePath)` and `LoggingConfigurationLoader.LoadFromJsonString(json)`. Both `LoggingConfigurationLoader` (backed by a source-generated `System.Text.Json` context) and `JsonLogFormatter` (written directly with `Utf8JsonWriter`) are reflection-free and compatible with IL trimming and NativeAOT.

## Key API & Contract

| API | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `ILogger<T>` / `ILoggerFactory` | `Microsoft.Extensions.Logging` | Standard logging contract consumed by services and owned by the composition root or `Architecture`. | Thread-safe; always dispose the owning `ILoggerFactory` or `ServiceProvider` on shutdown. |
| `AppenderLoggerProvider` | `GFramework.Core.Logging` | Standard `ILoggerProvider` adapting `ILogger.Log` calls into `LogEntry` items for `ILogAppender` sinks. | Thread-safe logger caching; isolates individual appender failures so one failing sink never breaks application code or other sinks. |
| `LoggingConfiguration` / `AppenderConfiguration` / `FilterConfiguration` | `GFramework.Core.Logging` | Serializable configuration model supporting `Console`, `File`, `RollingFile`, `Async` appenders, `Default`/`Json` formatters, and `LogLevel`/`Namespace`/`Composite` filters. | Empty `Appenders` falls back to a default console appender. |
| `LoggingConfigurationLoader.CreateFactory` | `GFramework.Core.Logging` | Builds an `ILoggerFactory` wired with level filters and `AppenderLoggerProvider`. | Caller owns the returned `ILoggerFactory`; on configuration error, already-constructed appenders are disposed cleanly. |
| `JsonLogFormatter` | `GFramework.Core.Logging.Formatters` | Formats `LogEntry` records into compact single-line JSON via `Utf8JsonWriter` without reflection. | Thread-safe, stateless, and NativeAOT/trim-safe; non-finite floating-point values are serialized safely as strings and deeply nested properties are bounded. |

## Pitfalls & Best Practices

::: warning Prefer Structured Message Templates Over String Interpolation
Write `logger.LogInformation("Player matched: {PlayerId}", playerId)` rather than `logger.LogInformation($"Player matched: {playerId}")`. Templates preserve structured properties for `JsonLogFormatter` and external collectors, and avoid allocating strings when the log level is disabled.
:::

::: warning Dispose `ILoggerFactory` on Shutdown
When using `FileAppender`, `RollingFileAppender`, or `AsyncLogAppender`, failing to dispose the owning `ILoggerFactory` (or `ServiceProvider`) can drop buffered log entries before they flush to disk.
:::

::: tip High-Frequency Hot Paths
For per-frame or simulation-tick logs, guard expensive argument construction with `logger.IsEnabled(LogLevel.Debug)` or use .NET compile-time `[LoggerMessage]` source-generated methods.
:::

## Related Topics

- [Quick Start](../getting-started/quick-start.md) — `MinimalApp` demonstrating console logging and per-instance `Architecture` logging.
- [Godot Logging](../godot/logging.md) — Routing `ILogger<T>` output to Godot's console and editor panels.
- [Application Configuration](./configuration.md) — Loading log levels and sink paths from startup configuration.
