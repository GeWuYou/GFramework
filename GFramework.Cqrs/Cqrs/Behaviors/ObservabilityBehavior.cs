// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Cqrs.Cqrs.Behaviors;

/// <summary>
///     在 CQRS 请求管道中集成零外部依赖的追踪（<see cref="Activity" />）、指标（<see cref="CqrsDiagnostics" />）
///     与自定义 <see cref="ICqrsObserver" /> 生命周期回调。
/// </summary>
/// <typeparam name="TRequest">请求类型。</typeparam>
/// <typeparam name="TResponse">响应类型。</typeparam>
/// <remarks>
///     <para>当没有注册任何 <see cref="ICqrsObserver" />，且当前进程没有附着追踪或指标监听器时，
///     <see cref="Handle" /> 会直接调用下游委托并保持零额外分配。</para>
///     <para>单个 <see cref="ICqrsObserver" /> 回调内部抛出的异常会被安全隔离并记录到日志，
///     不会中断其余观察者或影响业务请求的返回结果与原始异常传播。</para>
/// </remarks>
/// <remarks>
///     初始化请求可观测性管道行为。
/// </remarks>
/// <param name="observers">
///     可选的自定义观察者集合；为 <see langword="null" /> 或空集合时不触发观察者回调。
/// </param>
/// <param name="logger">
///     用于记录观察者回调异常的可选日志器；为 <see langword="null" /> 时回退到
///     <see cref="NullLogger{TCategoryName}.Instance" />。
/// </param>
public sealed class ObservabilityBehavior<TRequest, TResponse>(
    IEnumerable<ICqrsObserver>? observers = null,
    ILogger<ObservabilityBehavior<TRequest, TResponse>>? logger = null) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private static readonly string RequestName = typeof(TRequest).Name;
    private static readonly string RequestTypeName = typeof(TRequest).FullName ?? typeof(TRequest).Name;
    private static readonly string ResponseTypeName = typeof(TResponse).FullName ?? typeof(TResponse).Name;
    private static readonly string ActivityOperationName = $"CQRS {RequestName}";
    private static readonly CqrsExecutionContext DefaultExecutionContext =
        new(RequestName, typeof(TRequest), typeof(TResponse));

    private readonly ICqrsObserver[] _observers = MaterializeObservers(observers);
    private readonly ILogger _logger = logger ?? NullLogger<ObservabilityBehavior<TRequest, TResponse>>.Instance;

    /// <summary>
    ///     执行带有追踪、指标记录与观察者回调包装的下游请求处理逻辑。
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
        var hasObservers = _observers.Length > 0;
        var hasActivityListeners = CqrsDiagnostics.HasActivityListeners;
        var hasMetricListeners = CqrsDiagnostics.HasMetricListeners;

        if (!hasObservers && !hasActivityListeners && !hasMetricListeners)
        {
            return next(message, cancellationToken);
        }

        var activity = hasActivityListeners ? StartActivity() : null;
        var start = Stopwatch.GetTimestamp();

        if (hasObservers)
        {
            NotifyStarted();
        }

        ValueTask<TResponse> nextTask;
        try
        {
            nextTask = next(message, cancellationToken);
        }
        catch (Exception exception)
        {
            RecordFailure(activity, start, hasMetricListeners, hasObservers, exception);
            throw;
        }

        if (nextTask.IsCompletedSuccessfully)
        {
            RecordSuccess(activity, start, hasMetricListeners, hasObservers);
            return nextTask;
        }

        return AwaitAndObserveAsync(nextTask, activity, start, hasMetricListeners, hasObservers);
    }

    private async ValueTask<TResponse> AwaitAndObserveAsync(
        ValueTask<TResponse> nextTask,
        Activity? activity,
        long start,
        bool hasMetricListeners,
        bool hasObservers)
    {
        try
        {
            var response = await nextTask.ConfigureAwait(false);
            RecordSuccess(activity, start, hasMetricListeners, hasObservers);
            return response;
        }
        catch (Exception exception)
        {
            RecordFailure(activity, start, hasMetricListeners, hasObservers, exception);
            throw;
        }
    }

    private static Activity? StartActivity()
    {
        var activity = CqrsDiagnostics.ActivitySource.StartActivity(ActivityOperationName, ActivityKind.Internal);
        if (activity is { IsAllDataRequested: true })
        {
            activity.SetTag(CqrsDiagnostics.RequestTypeTag, RequestTypeName);
            activity.SetTag(CqrsDiagnostics.ResponseTypeTag, ResponseTypeName);
        }

        return activity;
    }

    private void RecordSuccess(
        Activity? activity,
        long start,
        bool hasMetricListeners,
        bool hasObservers)
    {
        var elapsed = Stopwatch.GetElapsedTime(start);

        if (activity is not null)
        {
            if (activity.IsAllDataRequested)
            {
                activity.SetTag(CqrsDiagnostics.OutcomeTag, CqrsDiagnostics.OutcomeSuccess);
            }

            activity.SetStatus(ActivityStatusCode.Ok);
            activity.Dispose();
        }

        if (hasMetricListeners)
        {
            RecordSuccessMetrics(elapsed);
        }

        if (hasObservers)
        {
            NotifyCompleted(elapsed);
        }
    }

    private void RecordFailure(
        Activity? activity,
        long start,
        bool hasMetricListeners,
        bool hasObservers,
        Exception exception)
    {
        var elapsed = Stopwatch.GetElapsedTime(start);
        var outcome = exception is OperationCanceledException
            ? CqrsDiagnostics.OutcomeCancelled
            : CqrsDiagnostics.OutcomeError;
        var exceptionTypeName = exception.GetType().FullName ?? exception.GetType().Name;

        if (activity is not null)
        {
            if (activity.IsAllDataRequested)
            {
                activity.SetTag(CqrsDiagnostics.OutcomeTag, outcome);
                activity.SetTag(CqrsDiagnostics.ExceptionTypeTag, exceptionTypeName);
            }

            activity.SetStatus(ActivityStatusCode.Error, exception.Message);
            activity.Dispose();
        }

        if (hasMetricListeners)
        {
            RecordFailureMetrics(elapsed, outcome, exceptionTypeName);
        }

        if (hasObservers)
        {
            NotifyFailed(elapsed, exception);
        }
    }

    private static void RecordSuccessMetrics(TimeSpan elapsed)
    {
        var tags = new TagList
        {
            { CqrsDiagnostics.RequestTypeTag, RequestTypeName },
            { CqrsDiagnostics.ResponseTypeTag, ResponseTypeName },
            { CqrsDiagnostics.OutcomeTag, CqrsDiagnostics.OutcomeSuccess },
        };

        if (CqrsDiagnostics.RequestCount.Enabled)
        {
            CqrsDiagnostics.RequestCount.Add(1, tags);
        }

        if (CqrsDiagnostics.RequestDurationMilliseconds.Enabled)
        {
            CqrsDiagnostics.RequestDurationMilliseconds.Record(elapsed.TotalMilliseconds, tags);
        }
    }

    private static void RecordFailureMetrics(TimeSpan elapsed, string outcome, string exceptionTypeName)
    {
        var tags = new TagList
        {
            { CqrsDiagnostics.RequestTypeTag, RequestTypeName },
            { CqrsDiagnostics.ResponseTypeTag, ResponseTypeName },
            { CqrsDiagnostics.OutcomeTag, outcome },
            { CqrsDiagnostics.ExceptionTypeTag, exceptionTypeName },
        };

        if (CqrsDiagnostics.RequestCount.Enabled)
        {
            CqrsDiagnostics.RequestCount.Add(1, tags);
        }

        if (CqrsDiagnostics.RequestErrorCount.Enabled)
        {
            CqrsDiagnostics.RequestErrorCount.Add(1, tags);
        }

        if (CqrsDiagnostics.RequestDurationMilliseconds.Enabled)
        {
            CqrsDiagnostics.RequestDurationMilliseconds.Record(elapsed.TotalMilliseconds, tags);
        }
    }

    private void NotifyStarted()
    {
        for (var i = 0; i < _observers.Length; i++)
        {
            try
            {
                _observers[i].OnRequestStarted(DefaultExecutionContext);
            }
            catch (Exception observerException)
            {
                LogObserverFailure(observerException, nameof(ICqrsObserver.OnRequestStarted));
            }
        }
    }

    private void NotifyCompleted(TimeSpan elapsed)
    {
        for (var i = 0; i < _observers.Length; i++)
        {
            try
            {
                _observers[i].OnRequestCompleted(DefaultExecutionContext, elapsed);
            }
            catch (Exception observerException)
            {
                LogObserverFailure(observerException, nameof(ICqrsObserver.OnRequestCompleted));
            }
        }
    }

    private void NotifyFailed(TimeSpan elapsed, Exception exception)
    {
        for (var i = 0; i < _observers.Length; i++)
        {
            try
            {
                _observers[i].OnRequestFailed(DefaultExecutionContext, elapsed, exception);
            }
            catch (Exception observerException)
            {
                LogObserverFailure(observerException, nameof(ICqrsObserver.OnRequestFailed));
            }
        }
    }

    private void LogObserverFailure(Exception exception, string callbackName)
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            CqrsBehaviorLog.ObserverCallbackFailed(_logger, exception, RequestName, callbackName);
        }
    }

    private static ICqrsObserver[] MaterializeObservers(IEnumerable<ICqrsObserver>? observers)
    {
        if (observers is null)
        {
            return [];
        }

        if (observers is ICqrsObserver[] array)
        {
            if (array.Length == 0)
            {
                return [];
            }

            var hasNull = false;
            for (var i = 0; i < array.Length; i++)
            {
                if (array[i] is null)
                {
                    hasNull = true;
                    break;
                }
            }

            if (!hasNull)
            {
                return array;
            }
        }

        List<ICqrsObserver>? list = null;
        foreach (var observer in observers)
        {
            if (observer is not null)
            {
                (list ??= []).Add(observer);
            }
        }

        return list is null ? [] : [.. list];
    }
}
