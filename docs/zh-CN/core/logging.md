---
title: "应用日志"
description: "在服务中使用标准 Microsoft.Extensions.Logging（ILogger<T> 与 ILoggerFactory），并按需接入 GFramework 的文件、滚动、异步与 JSON 输出管线。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["ILogger<T>", "ILoggerFactory", "AppenderLoggerProvider", "LoggingConfiguration", "LoggingConfigurationLoader", "ILogAppender"]
difficulty: "beginner"
---

# 应用日志 {#overview}

GFramework 统一采用标准 `Microsoft.Extensions.Logging` 作为应用日志契约。业务服务通过构造函数注入 `ILogger<T>`，组合根负责配置 `ILoggerFactory`——既可以直接使用 .NET 内置或第三方日志提供程序，也可以接入 GFramework 可选的 `AppenderLoggerProvider` 管线（控制台、文件、滚动文件、异步缓冲与 JSON 格式化）。

## 适用场景

- **默认路径**：在组合根中通过 `IServiceCollection.AddLogging(...)` 或 `LoggerFactory.Create(...)` 配置日志工厂，并向服务注入 `ILogger<T>`。
- **内置文件/滚动/异步输出**：希望零额外第三方依赖即获得结构化 JSON/文本日志文件、按大小滚动归档与异步非阻塞写入时，使用 `LoggingConfigurationLoader.CreateFactory(...)` 或 `AppenderLoggerProvider`。
- **引擎控制台输出**：Godot 项目请注册[Godot 日志](../godot/logging.md)提供的引擎日志提供程序。

## 安装

`GeWuYou.GFramework.Core` 引用 `Microsoft.Extensions.Logging`（支持 `net8.0`、`net9.0` 与 `net10.0`），但**不再传递依赖** `Microsoft.Extensions.Logging.Console`。需要使用 `AddConsole()` 或 `AddSimpleConsole()` 的独立宿主应用应显式安装该包：

```bash
dotnet add package GeWuYou.GFramework.Core
# 可选：独立应用使用 AddConsole() / AddSimpleConsole() 时显式添加
dotnet add package Microsoft.Extensions.Logging.Console
```

## 最小可运行示例

### 标准 DI 与结构化日志

在服务构造函数中接收 `ILogger<T>`，使用结构化占位符而非预先插值拼接的字符串：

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

使用 `Architecture` 时（参见 `Samples/MinimalApp`），每个 `Architecture` 实例默认注册 `services.AddLogging()` 并拥有各自的 `ILoggerFactory`，在 `DestroyAsync()` 时自动释放。如需控制台输出或其他提供程序，请在应用项目中显式引用 `Microsoft.Extensions.Logging.Console` 并在 `ConfigureServices` 中调用 `services.AddLogging(builder => builder.AddConsole())`，或向 `Architecture` 传入外部 `ILoggerFactory`。

### 可选 Appender 管线（滚动文件 + JSON）

如需将标准 `ILogger<T>` 调用输出到 `ConsoleAppender`、`FileAppender`、`RollingFileAppender`、`AsyncLogAppender` 或 `StatisticsAppender`，可通过 `LoggingConfigurationLoader.CreateFactory` 创建 `ILoggerFactory`：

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

// 调用方拥有工厂所有权；释放时会刷新并关闭所有已配置的 appender。
using ILoggerFactory loggerFactory = LoggingConfigurationLoader.CreateFactory(config);
ILogger logger = loggerFactory.CreateLogger("MyGame.Session");
logger.LogInformation("Session started for map {MapId}", "arena-01");
```

也可以通过 `LoggingConfigurationLoader.LoadFromJson(filePath)` 或 `LoggingConfigurationLoader.LoadFromJsonString(json)` 从 JSON 文件或字符串加载配置。`LoggingConfigurationLoader`（基于源生成 `System.Text.Json` 上下文）与 `JsonLogFormatter`（直接使用 `Utf8JsonWriter` 输出）均不依赖反射序列化，原生兼容 IL 裁剪与 NativeAOT。

## 核心 API 与契约

| API | 命名空间 | 职责 | 线程模型与所有权 |
| --- | --- | --- | --- |
| `ILogger<T>` / `ILoggerFactory` | `Microsoft.Extensions.Logging` | 标准日志契约，由服务消费并由组合根或 `Architecture` 拥有。 | 线程安全；应用关闭时务必释放拥有的 `ILoggerFactory` 或 `ServiceProvider`。 |
| `AppenderLoggerProvider` | `GFramework.Core.Logging` | 标准 `ILoggerProvider` 适配器，将 `ILogger.Log` 转为 `LogEntry` 并派发给 `ILogAppender` 管线。 | 按类别线程安全缓存；隔离单个 appender 的异常，避免单个输出故障阻断业务或其余输出。 |
| `LoggingConfiguration` / `AppenderConfiguration` / `FilterConfiguration` | `GFramework.Core.Logging` | 可序列化配置模型，支持 `Console`、`File`、`RollingFile`、`Async` 输出器、`Default`/`Json` 格式化器与 `LogLevel`/`Namespace`/`Composite` 过滤器。 | 未配置 `Appenders` 时默认回退为控制台输出器。 |
| `LoggingConfigurationLoader.CreateFactory` | `GFramework.Core.Logging` | 根据配置创建带级别过滤与 `AppenderLoggerProvider` 的 `ILoggerFactory`。 | 调用方负责释放返回工厂；初始化中途出错会自动清理已创建的 appender。 |
| `JsonLogFormatter` | `GFramework.Core.Logging.Formatters` | 基于 `Utf8JsonWriter` 零反射将 `LogEntry` 格式化为紧凑单行 JSON。 | 无状态、线程安全且兼容 NativeAOT / IL 裁剪；对非有限浮点数安全转为字符串并对嵌套属性实施深度上限保护。 |

## 常见陷阱与最佳实践

::: warning 使用结构化模板替代字符串插值
优先写 `logger.LogInformation("Player matched: {PlayerId}", playerId)`，而不是 `logger.LogInformation($"Player matched: {playerId}")`。结构化模板能为 `JsonLogFormatter` 与外部日志平台保留独立字段，且在对应日志级别未启用时避免无谓的字符串分配。
:::

::: warning 停机时务必释放 `ILoggerFactory`
使用 `FileAppender`、`RollingFileAppender` 或 `AsyncLogAppender` 时，若未释放所属的 `ILoggerFactory`（或 `ServiceProvider`），异步缓冲区中尚未落盘的日志条目可能丢失。
:::

::: tip 高频热路径优化
在逐帧循环或高频模拟步中记录调试日志时，应先检查 `logger.IsEnabled(LogLevel.Debug)`，或使用 .NET 编译期 `[LoggerMessage]` 源生成日志方法。
:::

## 相关主题

- [快速开始](../getting-started/quick-start.md) — `MinimalApp` 中的控制台日志与实例级 `Architecture` 日志示例。
- [Godot 日志](../godot/logging.md) — 将 `ILogger<T>` 输出接入 Godot 控制台与编辑器面板。
- [应用配置](./configuration.md) — 从启动配置加载日志级别与输出路径。
