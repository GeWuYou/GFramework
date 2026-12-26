// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Logging;

namespace GFramework.Cqrs.Cqrs.Behaviors;

/// <summary>
///     为 CQRS 管道内置日志与性能监控行为提供零装箱 <see cref="LoggerMessageAttribute" /> 静态日志方法。
/// </summary>
internal static partial class CqrsBehaviorLog
{
    [LoggerMessage(Level = LogLevel.Debug, Message = "Handling {RequestName}")]
    internal static partial void HandlingRequest(ILogger logger, string requestName);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Handled {RequestName} successfully in {ElapsedMilliseconds} ms")]
    internal static partial void HandledRequest(ILogger logger, string requestName, double elapsedMilliseconds);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Handling {RequestName} was cancelled")]
    internal static partial void RequestCancelled(ILogger logger, string requestName);

    [LoggerMessage(Level = LogLevel.Error, Message = "Error handling {RequestName} after {ElapsedMilliseconds} ms")]
    internal static partial void RequestFailed(ILogger logger, Exception exception, string requestName, double elapsedMilliseconds);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Long Running Request: {RequestName} ({ElapsedMilliseconds:F2} ms)")]
    internal static partial void LongRunningRequest(ILogger logger, string requestName, double elapsedMilliseconds);
}
