// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using GFramework.Cqrs.Abstractions.Cqrs;

namespace GFramework.Cqrs.Notification;

/// <summary>
///     以内置 <c>Task.WhenAll(...)</c> 策略并行分发通知处理器。
/// </summary>
/// <remarks>
///     <para>该实现会先为当前发布调用中的每个处理器创建独立执行任务，再等待全部任务完成。</para>
///     <para>它不会保留默认顺序发布器的“首个异常立即停止”语义；如果多个处理器失败，返回任务会聚合这些异常。</para>
///     <para>适合处理器之间互不依赖，且调用方更关心总耗时而不是处理顺序的场景。</para>
/// </remarks>
public sealed class TaskWhenAllNotificationPublisher : INotificationPublisher
{
    /// <summary>
    ///     并行启动当前通知的所有处理器，并等待它们全部结束。
    /// </summary>
    /// <typeparam name="TNotification">通知类型。</typeparam>
    /// <param name="context">当前发布调用的执行上下文。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示所有处理器都已完成的值任务。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context" /> 为 <see langword="null" />。</exception>
    public ValueTask PublishAsync<TNotification>(
        NotificationPublishContext<TNotification> context,
        CancellationToken cancellationToken = default)
        where TNotification : INotification
    {
        ArgumentNullException.ThrowIfNull(context);

        var handlers = context.Handlers;
        return handlers.Count switch
        {
            0 => ValueTask.CompletedTask,
            1 => context.InvokeHandlerAsync(handlers[0], cancellationToken),
            _ => handlers is object[] handlerArray
                ? PublishArrayAsync(context, handlerArray, cancellationToken)
                : PublishListAsync(context, handlers, cancellationToken),
        };
    }

    /// <summary>
    ///     针对数组存储的处理器集合执行零分配同步快路径；出现异步挂起时再切换至并发续传状态机。
    /// </summary>
    private static ValueTask PublishArrayAsync<TNotification>(
        NotificationPublishContext<TNotification> context,
        object[] handlers,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        Exception? firstException = null;
        List<Exception>? exceptions = null;
        OperationCanceledException? firstCancellation = null;

        for (var index = 0; index < handlers.Length; index++)
        {
            ValueTask task;
            try
            {
                task = context.InvokeHandlerAsync(handlers[index], cancellationToken);
            }
            catch (Exception exception)
            {
                RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                continue;
            }

            if (task.IsCompletedSuccessfully)
            {
#pragma warning disable MA0042 // Verified IsCompletedSuccessfully above; consumes synchronous IValueTaskSource without async state machine.
                task.GetAwaiter().GetResult();
#pragma warning restore MA0042
                continue;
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
                    RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                }

                continue;
            }

            return ContinuePublishAsync(
                context,
                handlers,
                index + 1,
                task,
                firstException,
                exceptions,
                firstCancellation,
                cancellationToken);
        }

        return CompleteSynchronous(firstException, exceptions, firstCancellation);
    }

    /// <summary>
    ///     针对一般只读列表执行零分配同步快路径；出现异步挂起时再切换至并发续传状态机。
    /// </summary>
    private static ValueTask PublishListAsync<TNotification>(
        NotificationPublishContext<TNotification> context,
        IReadOnlyList<object> handlers,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        Exception? firstException = null;
        List<Exception>? exceptions = null;
        OperationCanceledException? firstCancellation = null;

        for (var index = 0; index < handlers.Count; index++)
        {
            ValueTask task;
            try
            {
                task = context.InvokeHandlerAsync(handlers[index], cancellationToken);
            }
            catch (Exception exception)
            {
                RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                continue;
            }

            if (task.IsCompletedSuccessfully)
            {
#pragma warning disable MA0042 // Verified IsCompletedSuccessfully above; consumes synchronous IValueTaskSource without async state machine.
                task.GetAwaiter().GetResult();
#pragma warning restore MA0042
                continue;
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
                    RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                }

                continue;
            }

            return ContinuePublishAsync(
                context,
                handlers,
                index + 1,
                task,
                firstException,
                exceptions,
                firstCancellation,
                cancellationToken);
        }

        return CompleteSynchronous(firstException, exceptions, firstCancellation);
    }

    /// <summary>
    ///     先并发启动全部剩余处理器，再等待首个及后续挂起任务并按原契约聚合异常。
    /// </summary>
    private static ValueTask ContinuePublishAsync<TNotification>(
        NotificationPublishContext<TNotification> context,
        IReadOnlyList<object> handlers,
        int nextIndex,
        ValueTask firstPending,
        Exception? firstException,
        List<Exception>? exceptions,
        OperationCanceledException? firstCancellation,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        var pendingTasks = StartRemainingHandlers(
            context,
            handlers,
            nextIndex,
            ref firstException,
            ref exceptions,
            ref firstCancellation,
            cancellationToken);

        return AwaitPendingHandlersAsync(firstPending, pendingTasks, exceptions, firstException, firstCancellation);
    }

    private static List<ValueTask>? StartRemainingHandlers<TNotification>(
        NotificationPublishContext<TNotification> context,
        IReadOnlyList<object> handlers,
        int nextIndex,
        ref Exception? firstException,
        ref List<Exception>? exceptions,
        ref OperationCanceledException? firstCancellation,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        List<ValueTask>? pendingTasks = null;

        for (var index = nextIndex; index < handlers.Count; index++)
        {
            ValueTask task;
            try
            {
                task = context.InvokeHandlerAsync(handlers[index], cancellationToken);
            }
            catch (Exception exception)
            {
                RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                continue;
            }

            if (task.IsCompletedSuccessfully)
            {
#pragma warning disable MA0042 // Verified IsCompletedSuccessfully above; consumes synchronous IValueTaskSource without blocking.
                task.GetAwaiter().GetResult();
#pragma warning restore MA0042
                continue;
            }

            if (task.IsCompleted)
            {
                try
                {
#pragma warning disable MA0042 // Verified IsCompleted above; consumes faulted/canceled IValueTaskSource without blocking.
                    task.GetAwaiter().GetResult();
#pragma warning restore MA0042
                }
                catch (Exception exception)
                {
                    RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                }

                continue;
            }

            (pendingTasks ??= []).Add(task);
        }

        return pendingTasks;
    }

    private static async ValueTask AwaitPendingHandlersAsync(
        ValueTask firstPending,
        List<ValueTask>? pendingTasks,
        List<Exception>? exceptions,
        Exception? firstException,
        OperationCanceledException? firstCancellation)
    {
        try
        {
            await firstPending.ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
        }

        if (pendingTasks is not null)
        {
            for (var index = 0; index < pendingTasks.Count; index++)
            {
                try
                {
                    await pendingTasks[index].ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                }
            }
        }

        if (exceptions is not null)
        {
            throw new AggregateException(exceptions);
        }

        if (firstException is not null)
        {
            ExceptionDispatchInfo.Capture(firstException).Throw();
        }

        if (firstCancellation is not null)
        {
            ExceptionDispatchInfo.Capture(firstCancellation).Throw();
        }
    }

    private static ValueTask CompleteSynchronous(
        Exception? firstException,
        List<Exception>? exceptions,
        OperationCanceledException? firstCancellation)
    {
        if (exceptions is not null)
        {
            return ValueTask.FromException(new AggregateException(exceptions));
        }

        if (firstException is not null)
        {
            return ValueTask.FromException(firstException);
        }

        if (firstCancellation is not null)
        {
            return ThrowCanceledAsync(firstCancellation);
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    ///     Preserves the exact <see cref="OperationCanceledException" /> instance and original
    ///     <see cref="OperationCanceledException.CancellationToken" /> (even when uncanceled) while yielding a canceled <see cref="ValueTask" />.
    /// </summary>
    private static async ValueTask ThrowCanceledAsync(OperationCanceledException exception)
    {
        await Task.CompletedTask.ConfigureAwait(false);
        ExceptionDispatchInfo.Capture(exception).Throw();
    }

    private static void RecordOutcome(
        Exception exception,
        ref Exception? firstException,
        ref List<Exception>? exceptions,
        ref OperationCanceledException? firstCancellation)
    {
        if (exception is OperationCanceledException canceledException)
        {
            firstCancellation ??= canceledException;
            return;
        }

        if (exceptions is not null)
        {
            exceptions.Add(exception);
            return;
        }

        if (firstException is null)
        {
            firstException = exception;
            return;
        }

        exceptions = [firstException, exception];
        firstException = null;
    }
}
