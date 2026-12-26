// Copyright (c) 2026 GeWuYou
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Cqrs.Abstractions.Cqrs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Cqrs.Cqrs.Behaviors;

/// <summary>
///     在 CQRS 请求管道中监控处理耗时，并对达到或超过配置阈值的慢请求发出警告日志与可选回调通知。
/// </summary>
/// <typeparam name="TRequest">请求类型。</typeparam>
/// <typeparam name="TResponse">响应类型。</typeparam>
/// <remarks>
///     <para>该行为保留现有公开命名空间以维持消费端兼容性，实现位于 <c>GFramework.Cqrs</c> 程序集。</para>
///     <para>日志基于标准 <see cref="Microsoft.Extensions.Logging.ILogger" />：DI 激活时通过构造函数注入
///     <see cref="Microsoft.Extensions.Logging.ILogger{TCategoryName}" />；未注册日志基础设施时回退到空实现。</para>
///     <para>可通过 <see cref="PerformanceBehaviorOptions" /> 配置启用开关、慢请求阈值与
///     <see cref="PerformanceBehaviorOptions.OnSlowRequest" /> 回调；未提供选项时默认启用且阈值为 500 ms。</para>
/// </remarks>
/// <remarks>
///     初始化耗时监控行为。
/// </remarks>
/// <param name="logger">
///     当前行为使用的日志器；为 <see langword="null" /> 时回退到
///     <see cref="NullLogger{TCategoryName}.Instance" />，避免要求宿主必须注册日志基础设施。
/// </param>
/// <param name="options">
///     可选的性能监控配置；为 <see langword="null" /> 时使用默认配置（启用且阈值 500 ms）。
/// </param>
public sealed class PerformanceBehavior<TRequest, TResponse>(
    ILogger<PerformanceBehavior<TRequest, TResponse>>? logger = null,
    PerformanceBehaviorOptions? options = null) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private static readonly PerformanceBehaviorOptions DefaultOptions = new();
    private static readonly string RequestName = typeof(TRequest).Name;

    private readonly ILogger _logger = logger ?? NullLogger<PerformanceBehavior<TRequest, TResponse>>.Instance;
    private readonly PerformanceBehaviorOptions _options = options ?? DefaultOptions;

    /// <summary>
    ///     统计当前请求处理耗时，并在达到或超过阈值时记录警告日志与触发慢请求回调。
    /// </summary>
    /// <param name="message">当前请求消息。</param>
    /// <param name="next">后续处理委托。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>请求处理结果。</returns>
    public ValueTask<TResponse> Handle(
        TRequest message,
        MessageHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            return next(message, cancellationToken);
        }

        var warningEnabled = _logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Warning);
        var onSlowRequest = _options.OnSlowRequest;
        if (!warningEnabled && onSlowRequest is null)
        {
            return next(message, cancellationToken);
        }

        var start = Stopwatch.GetTimestamp();
        ValueTask<TResponse> nextTask;
        try
        {
            nextTask = next(message, cancellationToken);
        }
        catch (Exception exception)
        {
            ReportIfSlow(start, warningEnabled, onSlowRequest, exception);
            throw;
        }

        if (nextTask.IsCompletedSuccessfully)
        {
            ReportIfSlow(start, warningEnabled, onSlowRequest, exception: null);
            return nextTask;
        }

        return AwaitAndMeasureAsync(nextTask, start, warningEnabled, onSlowRequest);
    }

    private async ValueTask<TResponse> AwaitAndMeasureAsync(
        ValueTask<TResponse> nextTask,
        long start,
        bool warningEnabled,
        Action<PerformanceBehaviorSlowRequestContext>? onSlowRequest)
    {
        Exception? capturedException = null;
        try
        {
            return await nextTask.ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            capturedException = exception;
            throw;
        }
        finally
        {
            ReportIfSlow(start, warningEnabled, onSlowRequest, capturedException);
        }
    }

    private void ReportIfSlow(
        long start,
        bool warningEnabled,
        Action<PerformanceBehaviorSlowRequestContext>? onSlowRequest,
        Exception? exception)
    {
        var elapsed = Stopwatch.GetElapsedTime(start);
        var threshold = _options.WarningThreshold;
        if (elapsed < threshold)
        {
            return;
        }

        if (warningEnabled)
        {
            CqrsBehaviorLog.LongRunningRequest(_logger, RequestName, elapsed.TotalMilliseconds);
        }

        if (onSlowRequest is null)
        {
            return;
        }

        try
        {
            onSlowRequest(new PerformanceBehaviorSlowRequestContext(
                RequestName,
                typeof(TRequest),
                typeof(TResponse),
                elapsed,
                threshold,
                exception));
        }
        catch (Exception callbackException)
        {
            if (warningEnabled)
            {
                CqrsBehaviorLog.SlowRequestCallbackFailed(_logger, callbackException, RequestName);
            }
        }
    }
}
