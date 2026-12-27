// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Logging;

namespace GFramework.Cqrs.Cqrs.Behaviors;

/// <summary>
///     为 CQRS 管道内置日志与性能监控行为提供零装箱 <see cref="LoggerMessageAttribute" /> 静态日志方法。
/// </summary>
internal static partial class CqrsBehaviorLog
{
    /// <summary>
    ///     记录请求开始处理的调试日志。
    /// </summary>
    /// <param name="logger">目标日志记录器。</param>
    /// <param name="requestName">请求类型名。</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "Handling {RequestName}")]
    internal static partial void HandlingRequest(ILogger logger, string requestName);

    /// <summary>
    ///     记录请求成功处理完成与耗时的调试日志。
    /// </summary>
    /// <param name="logger">目标日志记录器。</param>
    /// <param name="requestName">请求类型名。</param>
    /// <param name="elapsedMilliseconds">处理耗时（毫秒）。</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "Handled {RequestName} successfully in {ElapsedMilliseconds} ms")]
    internal static partial void HandledRequest(ILogger logger, string requestName, double elapsedMilliseconds);

    /// <summary>
    ///     记录请求被取消的警告日志。
    /// </summary>
    /// <param name="logger">目标日志记录器。</param>
    /// <param name="requestName">请求类型名。</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "Handling {RequestName} was cancelled")]
    internal static partial void RequestCancelled(ILogger logger, string requestName);

    /// <summary>
    ///     记录请求处理抛出异常与耗时的错误日志。
    /// </summary>
    /// <param name="logger">目标日志记录器。</param>
    /// <param name="exception">捕获的异常实例。</param>
    /// <param name="requestName">请求类型名。</param>
    /// <param name="elapsedMilliseconds">失败前经过的耗时（毫秒）。</param>
    [LoggerMessage(Level = LogLevel.Error, Message = "Error handling {RequestName} after {ElapsedMilliseconds} ms")]
    internal static partial void RequestFailed(ILogger logger, Exception exception, string requestName, double elapsedMilliseconds);

    /// <summary>
    ///     记录超过耗时阈值的慢请求警告日志。
    /// </summary>
    /// <param name="logger">目标日志记录器。</param>
    /// <param name="requestName">请求类型名。</param>
    /// <param name="elapsedMilliseconds">实际耗时（毫秒）。</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "Long Running Request: {RequestName} ({ElapsedMilliseconds:F2} ms)")]
    internal static partial void LongRunningRequest(ILogger logger, string requestName, double elapsedMilliseconds);

    /// <summary>
    ///     记录慢请求自定义回调执行失败的警告日志。
    /// </summary>
    /// <param name="logger">目标日志记录器。</param>
    /// <param name="exception">回调抛出的异常实例。</param>
    /// <param name="requestName">请求类型名。</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "Slow request callback failed for {RequestName}")]
    internal static partial void SlowRequestCallbackFailed(ILogger logger, Exception exception, string requestName);

    /// <summary>
    ///     记录自定义观测回调执行失败的警告日志。
    /// </summary>
    /// <param name="logger">目标日志记录器。</param>
    /// <param name="exception">观察者抛出的异常实例。</param>
    /// <param name="requestName">请求类型名。</param>
    /// <param name="callbackName">发生异常的观察者回调名称。</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "CQRS observer callback {CallbackName} failed for {RequestName}")]
    internal static partial void ObserverCallbackFailed(
        ILogger logger,
        Exception exception,
        string requestName,
        string callbackName);
}
