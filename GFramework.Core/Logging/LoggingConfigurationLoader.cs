// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Logging.Appenders;
using GFramework.Core.Logging.Filters;
using GFramework.Core.Logging.Formatters;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Core.Logging;

/// <summary>
///     日志配置加载器
/// </summary>
public static class LoggingConfigurationLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: true) },
    };

    /// <summary>
    ///     从 JSON 文件加载配置
    /// </summary>
    /// <param name="filePath">配置文件路径</param>
    /// <returns>日志配置对象</returns>
    public static LoggingConfiguration LoadFromJson(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Configuration file not found: {filePath}");

        var json = File.ReadAllText(filePath);
        var config = JsonSerializer.Deserialize<LoggingConfiguration>(json, JsonOptions);

        return config ?? throw new InvalidOperationException("Failed to deserialize configuration.");
    }

    /// <summary>
    ///     从 JSON 字符串加载配置
    /// </summary>
    /// <param name="json">JSON 字符串</param>
    /// <returns>日志配置对象</returns>
    public static LoggingConfiguration LoadFromJsonString(string json)
    {
        var config = JsonSerializer.Deserialize<LoggingConfiguration>(json, JsonOptions);
        return config ?? throw new InvalidOperationException("Failed to deserialize configuration.");
    }

    /// <summary>
    ///     根据配置创建标准 <see cref="ILoggerFactory"/>。
    ///     工厂内置一个把输出转发到配置 appender 的 <see cref="AppenderLoggerProvider"/>，
    ///     配置的全局最小级别与分类级别映射为标准 filter 规则。
    /// </summary>
    /// <param name="config">日志配置</param>
    /// <returns>标准 Logger 工厂；调用方拥有释放责任。</returns>
    public static Microsoft.Extensions.Logging.ILoggerFactory CreateFactory(LoggingConfiguration config)
    {
        ArgumentNullException.ThrowIfNull(config);
        // 缺省与显式空/null 配置都沿用控制台默认输出；不修改调用方的配置集合。
        var appenderConfigurations = config.Appenders is { Count: > 0 }
            ? config.Appenders
            : [new() { Type = "Console" }];
        var appenders = new List<ILogAppender>(appenderConfigurations.Count);
        try
        {
            foreach (var appenderConfiguration in appenderConfigurations)
            {
                if (appenderConfiguration is null)
                {
                    throw new InvalidOperationException("Appender configuration entry cannot be null.");
                }

                appenders.Add(CreateAppender(appenderConfiguration));
            }

            return Microsoft.Extensions.Logging.LoggerFactory.Create(builder =>
            {
                builder.SetMinimumLevel(config.MinLevel);
                foreach (var pair in config.LoggerLevels ?? new Dictionary<string, LogLevel>(StringComparer.Ordinal))
                {
                    var category = pair.Key;
                    var level = pair.Value;
                    builder.AddFilter(category, level);
                }
                builder.AddProvider(new AppenderLoggerProvider(appenders));
            });
        }
        catch
        {
            foreach (var appender in appenders)
            {
                try
                {
                    appender.Dispose();
                }
                catch
                {
                    // 保留原始异常，避免清理失败掩盖配置错误。
                }
            }

            throw;
        }
    }

    /// <summary>
    ///     根据配置创建 Appender
    /// </summary>
    internal static ILogAppender CreateAppender(AppenderConfiguration config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (string.IsNullOrWhiteSpace(config.Type))
        {
            throw new InvalidOperationException("Appender type is required.");
        }

        var formatter = CreateFormatter(config.Formatter);
        var filter = config.Filter != null ? CreateFilter(config.Filter) : null;

        return config.Type.ToLowerInvariant() switch
        {
            "console" => new ConsoleAppender(formatter, useColors: config.UseColors, filter: filter),

            "file" => new FileAppender(
                config.FilePath ?? throw new InvalidOperationException("FilePath is required for File appender."),
                formatter,
                filter),

            "rollingfile" => new RollingFileAppender(
                config.FilePath ??
                throw new InvalidOperationException("FilePath is required for RollingFile appender."),
                config.MaxFileSize,
                config.MaxFileCount,
                formatter,
                filter),

            "async" => CreateAsyncAppender(config),

            _ => throw new NotSupportedException($"Appender type '{config.Type}' is not supported."),
        };
    }

    /// <summary>
    ///     根据配置创建异步 Appender，并在外层初始化失败时及时释放已创建的内部 Appender。
    /// </summary>
    /// <param name="config">异步输出器配置。</param>
    /// <returns>创建的 <see cref="AsyncLogAppender" /> 实例。</returns>
    private static AsyncLogAppender CreateAsyncAppender(AppenderConfiguration config)
    {
        var innerAppender = CreateAppender(config.InnerAppender ??
                                           throw new InvalidOperationException("InnerAppender is required for Async appender."));
        try
        {
            return new AsyncLogAppender(innerAppender, config.BufferSize);
        }
        catch
        {
            innerAppender.Dispose();
            throw;
        }
    }

    /// <summary>
    ///     根据配置创建格式化器
    /// </summary>
    internal static ILogFormatter CreateFormatter(string? formatterType)
    {
        if (string.IsNullOrWhiteSpace(formatterType))
        {
            throw new InvalidOperationException("Formatter type is required.");
        }

        return formatterType.ToLowerInvariant() switch
        {
            "default" => new DefaultLogFormatter(),
            "json" => new JsonLogFormatter(),
            _ => throw new NotSupportedException($"Formatter type '{formatterType}' is not supported."),
        };
    }

    /// <summary>
    ///     根据配置创建过滤器
    /// </summary>
    internal static ILogFilter CreateFilter(FilterConfiguration config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (string.IsNullOrWhiteSpace(config.Type))
        {
            throw new InvalidOperationException("Filter type is required.");
        }

        return config.Type.ToLowerInvariant() switch
        {
            "loglevel" => new LogLevelFilter(
                config.MinLevel ?? throw new InvalidOperationException("MinLevel is required for LogLevel filter.")),

            "namespace" => new NamespaceFilter(
                config.Namespaces?.ToArray() ??
                throw new InvalidOperationException("Namespaces is required for Namespace filter.")),

            "composite" => new CompositeFilter(
                config.Filters?.Select(CreateFilter).ToArray() ??
                throw new InvalidOperationException("Filters is required for Composite filter.")),

            _ => throw new NotSupportedException($"Filter type '{config.Type}' is not supported."),
        };
    }
}
