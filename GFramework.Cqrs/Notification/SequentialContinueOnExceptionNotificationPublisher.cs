// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Cqrs.Abstractions.Cqrs;

namespace GFramework.Cqrs.Notification;

/// <summary>
///     以顺序方式逐个执行全部通知处理器，并在单个或多个处理器抛出异常后继续执行剩余处理器。
/// </summary>
/// <remarks>
///     <para>与 <see cref="SequentialNotificationPublisher" /> 不同，该实现不会在首个处理器异常处中止后续处理器，
///     而是在全部处理器按既定顺序执行结束后将所有收集到的异常聚合为 <see cref="AggregateException" /> 抛出（即便仅有一个处理器失败）。</para>
///     <para>取消语义：当处理器抛出 <see cref="OperationCanceledException" /> 且调用方传入的 <c>cancellationToken</c>
///     已请求取消时，发布器会立即停止调用剩余处理器；若此前尚无其他处理器异常则保留原取消异常直接传播，
///     若此前已收集到其他处理器异常则会连同该取消异常一起聚合为 <see cref="AggregateException" /> 以避免丢失早期失败。
///     若调用方令牌未被取消而处理器因内部令牌抛出 <see cref="OperationCanceledException" />，该异常会作为普通处理器失败收集并继续执行后续处理器。</para>
/// </remarks>
public sealed class SequentialContinueOnExceptionNotificationPublisher : INotificationPublisher
{
    /// <summary>
    ///     按既定顺序依次执行当前通知的所有处理器，并在全部完成后聚合抛出所有异常。
    /// </summary>
    /// <typeparam name="TNotification">通知类型。</typeparam>
    /// <param name="context">当前发布调用的执行上下文。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示所有处理器都已按顺序执行完成的值任务。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context" /> 为 <see langword="null" />。</exception>
    /// <exception cref="AggregateException">至少有一个处理器抛出非调用方取消异常，或在已有异常后遭遇调用方取消。</exception>
    /// <exception cref="OperationCanceledException">调用方 <paramref name="cancellationToken" /> 被取消且此前无其他处理器异常。</exception>
    public ValueTask PublishAsync<TNotification>(
        NotificationPublishContext<TNotification> context,
        CancellationToken cancellationToken = default)
        where TNotification : INotification
    {
        ArgumentNullException.ThrowIfNull(context);

        var handlers = context.Handlers;
        if (handlers.Count == 0)
        {
            return ValueTask.CompletedTask;
        }

        return handlers is object[] handlerArray
            ? PublishArrayAsync(context, handlerArray, cancellationToken)
            : PublishListAsync(context, handlers, cancellationToken);
    }

    /// <summary>
    ///     针对数组存储的处理器集合执行同步零分配快路径；遇到异步挂起时无缝切换到异步顺序续传。
    /// </summary>
    private static ValueTask PublishArrayAsync<TNotification>(
        NotificationPublishContext<TNotification> context,
        object[] handlers,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        List<Exception>? exceptions = null;

        for (var index = 0; index < handlers.Length; index++)
        {
            if (!TryInvokeHandlerSynchronously(
                    context,
                    handlers[index],
                    cancellationToken,
                    ref exceptions,
                    out var pendingTask,
                    out var callerCancellation))
            {
                return ContinuePublishAsync(pendingTask, context, handlers, index + 1, exceptions, cancellationToken);
            }

            if (callerCancellation is not null)
            {
                return CompleteCallerCancellation(callerCancellation, exceptions);
            }
        }

        return exceptions is not null
            ? ValueTask.FromException(new AggregateException(exceptions))
            : ValueTask.CompletedTask;
    }

    /// <summary>
    ///     针对一般只读列表执行同步零分配快路径；遇到异步挂起时无缝切换到异步顺序续传。
    /// </summary>
    private static ValueTask PublishListAsync<TNotification>(
        NotificationPublishContext<TNotification> context,
        IReadOnlyList<object> handlers,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        List<Exception>? exceptions = null;

        for (var index = 0; index < handlers.Count; index++)
        {
            if (!TryInvokeHandlerSynchronously(
                    context,
                    handlers[index],
                    cancellationToken,
                    ref exceptions,
                    out var pendingTask,
                    out var callerCancellation))
            {
                return ContinuePublishAsync(pendingTask, context, handlers, index + 1, exceptions, cancellationToken);
            }

            if (callerCancellation is not null)
            {
                return CompleteCallerCancellation(callerCancellation, exceptions);
            }
        }

        return exceptions is not null
            ? ValueTask.FromException(new AggregateException(exceptions))
            : ValueTask.CompletedTask;
    }

    private static bool TryInvokeHandlerSynchronously<TNotification>(
        NotificationPublishContext<TNotification> context,
        object handler,
        CancellationToken cancellationToken,
        ref List<Exception>? exceptions,
        out ValueTask pendingTask,
        out OperationCanceledException? callerCancellation)
        where TNotification : INotification
    {
        callerCancellation = null;
        ValueTask task;

        try
        {
            task = context.InvokeHandlerAsync(handler, cancellationToken);
        }
        catch (Exception exception)
        {
            pendingTask = default;
            _ = HandleException(exception, cancellationToken, ref exceptions, out callerCancellation);
            return true;
        }

        if (task.IsCompletedSuccessfully)
        {
#pragma warning disable MA0042 // Verified IsCompletedSuccessfully above; consumes synchronous IValueTaskSource without async state machine.
            task.GetAwaiter().GetResult();
#pragma warning restore MA0042
            pendingTask = default;
            return true;
        }

        if (task.IsCompleted)
        {
            try
            {
#pragma warning disable MA0042 // Verified IsCompleted above; consumes faulted/canceled IValueTaskSource synchronously without async state machine.
                task.GetAwaiter().GetResult();
#pragma warning restore MA0042
            }
            catch (Exception exception)
            {
                _ = HandleException(exception, cancellationToken, ref exceptions, out callerCancellation);
            }

            pendingTask = default;
            return true;
        }

        pendingTask = task;
        return false;
    }

    private static async ValueTask ContinuePublishAsync<TNotification>(
        ValueTask pendingTask,
        NotificationPublishContext<TNotification> context,
        IReadOnlyList<object> handlers,
        int nextIndex,
        List<Exception>? exceptions,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        try
        {
            await pendingTask.ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            if (HandleException(exception, cancellationToken, ref exceptions, out var callerCancellation))
            {
                ThrowCallerCancellation(callerCancellation, exceptions);
            }
        }

        for (var index = nextIndex; index < handlers.Count; index++)
        {
            try
            {
                await context.InvokeHandlerAsync(handlers[index], cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                if (HandleException(exception, cancellationToken, ref exceptions, out var callerCancellation))
                {
                    ThrowCallerCancellation(callerCancellation, exceptions);
                }
            }
        }

        if (exceptions is not null)
        {
            throw new AggregateException(exceptions);
        }
    }

    private static bool HandleException(
        Exception exception,
        CancellationToken cancellationToken,
        ref List<Exception>? exceptions,
        [NotNullWhen(true)] out OperationCanceledException? callerCancellation)
    {
        if (exception is OperationCanceledException canceledException &&
            cancellationToken.IsCancellationRequested)
        {
            callerCancellation = canceledException;
            return true;
        }

        callerCancellation = null;
        (exceptions ??= []).Add(exception);
        return false;
    }

    private static ValueTask CompleteCallerCancellation(
        OperationCanceledException callerCancellation,
        List<Exception>? exceptions)
    {
        if (exceptions is not null)
        {
            exceptions.Add(callerCancellation);
            return ValueTask.FromException(new AggregateException(exceptions));
        }

        return ThrowCanceledAsync(callerCancellation);
    }

    private static void ThrowCallerCancellation(
        OperationCanceledException callerCancellation,
        List<Exception>? exceptions)
    {
        if (exceptions is not null)
        {
            exceptions.Add(callerCancellation);
            throw new AggregateException(exceptions);
        }

        ExceptionDispatchInfo.Capture(callerCancellation).Throw();
    }

    /// <summary>
    ///     保留原始 <see cref="OperationCanceledException" /> 实例及其关联令牌并以已取消状态结束返回值任务。
    /// </summary>
    private static async ValueTask ThrowCanceledAsync(OperationCanceledException exception)
    {
        await Task.CompletedTask.ConfigureAwait(false);
        ExceptionDispatchInfo.Capture(exception).Throw();
    }
}
