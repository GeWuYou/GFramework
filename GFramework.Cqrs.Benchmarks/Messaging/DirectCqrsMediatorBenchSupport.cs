// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Cqrs.Abstractions.Cqrs;

namespace GFramework.Cqrs.Benchmarks.Messaging;

/// <summary>
///     Shared inline notification dispatch helpers used by <see cref="DirectNotificationMediatorBenchHelper{TNotification}" />.
/// </summary>
internal static class DirectCqrsMediatorBenchSupport
{
    /// <summary>
    ///     Resolves the cancellation token to attach to a canceled <see cref="ValueTask" />.
    /// </summary>
    /// <param name="exception">The captured cancellation exception.</param>
    /// <param name="cancellationToken">The caller-supplied cancellation token.</param>
    /// <returns>A canceled token.</returns>
    public static CancellationToken ResolveCanceledToken(OperationCanceledException exception, CancellationToken cancellationToken)
    {
        return exception.CancellationToken.IsCancellationRequested
            ? exception.CancellationToken
            : cancellationToken.IsCancellationRequested
                ? cancellationToken
                : new CancellationToken(canceled: true);
    }

    /// <summary>
    ///     Dispatches a cached notification handler array using the resolved built-in strategy.
    /// </summary>
    /// <typeparam name="TNotification">The notification type.</typeparam>
    /// <param name="notification">The notification instance.</param>
    /// <param name="handlers">The cached handler array.</param>
    /// <param name="mode">The resolved built-in notification strategy.</param>
    /// <param name="cancellationToken">The operation cancellation token.</param>
    /// <returns>A task representing publish completion.</returns>
    public static ValueTask DispatchCachedNotification<TNotification>(
        TNotification notification,
        INotificationHandler<TNotification>[] handlers,
        CqrsDirectNotificationMode mode,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        if (handlers.Length == 0)
            return ValueTask.CompletedTask;

        return mode == CqrsDirectNotificationMode.TaskWhenAll
            ? DispatchTaskWhenAll(notification, handlers, cancellationToken)
            : DispatchSequential(notification, handlers, cancellationToken);
    }

    private static ValueTask DispatchSequential<TNotification>(
        TNotification notification,
        INotificationHandler<TNotification>[] handlers,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        try
        {
            for (var i = 0; i < handlers.Length; i++)
            {
                var task = handlers[i].Handle(notification, cancellationToken);
                if (!task.IsCompletedSuccessfully)
                    return ContinueSequentialAsync(task, notification, handlers, i + 1, cancellationToken);

#pragma warning disable MA0042 // Verified IsCompletedSuccessfully above.
                task.GetAwaiter().GetResult();
#pragma warning restore MA0042
            }

            return ValueTask.CompletedTask;
        }
        catch (OperationCanceledException exception)
        {
            return ValueTask.FromCanceled(ResolveCanceledToken(exception, cancellationToken));
        }
        catch (Exception exception)
        {
            return ValueTask.FromException(exception);
        }
    }

    private static async ValueTask ContinueSequentialAsync<TNotification>(
        ValueTask pendingTask,
        TNotification notification,
        INotificationHandler<TNotification>[] handlers,
        int nextIndex,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        await pendingTask.ConfigureAwait(false);

        for (var i = nextIndex; i < handlers.Length; i++)
        {
            await handlers[i].Handle(notification, cancellationToken).ConfigureAwait(false);
        }
    }

    private static ValueTask DispatchTaskWhenAll<TNotification>(
        TNotification notification,
        INotificationHandler<TNotification>[] handlers,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        Exception? firstException = null;
        List<Exception>? exceptions = null;
        OperationCanceledException? firstCancellation = null;

        for (var i = 0; i < handlers.Length; i++)
        {
            ValueTask task;
            try
            {
                task = handlers[i].Handle(notification, cancellationToken);
            }
            catch (Exception exception)
            {
                RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                continue;
            }

            if (task.IsCompletedSuccessfully)
            {
#pragma warning disable MA0042 // Verified IsCompletedSuccessfully above.
                task.GetAwaiter().GetResult();
#pragma warning restore MA0042
                continue;
            }

            if (task.IsCompleted)
            {
                try
                {
#pragma warning disable MA0042 // Verified IsCompleted above.
                    task.GetAwaiter().GetResult();
#pragma warning restore MA0042
                }
                catch (Exception exception)
                {
                    RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                }

                continue;
            }

            var pendingTasks = StartRemainingHandlers(notification, handlers, i + 1, ref firstException, ref exceptions, ref firstCancellation, cancellationToken);
            return AwaitPendingHandlersAsync(task, pendingTasks, exceptions, firstException, firstCancellation);
        }

        return CompleteSynchronousWhenAll(firstException, exceptions, firstCancellation, cancellationToken);
    }

    private static List<ValueTask>? StartRemainingHandlers<TNotification>(
        TNotification notification,
        INotificationHandler<TNotification>[] handlers,
        int nextIndex,
        ref Exception? firstException,
        ref List<Exception>? exceptions,
        ref OperationCanceledException? firstCancellation,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        List<ValueTask>? pendingTasks = null;

        for (var i = nextIndex; i < handlers.Length; i++)
        {
            ValueTask task;
            try
            {
                task = handlers[i].Handle(notification, cancellationToken);
            }
            catch (Exception exception)
            {
                RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                continue;
            }

            if (task.IsCompletedSuccessfully)
            {
#pragma warning disable MA0042 // Verified IsCompletedSuccessfully above.
                task.GetAwaiter().GetResult();
#pragma warning restore MA0042
                continue;
            }

            if (task.IsCompleted)
            {
                try
                {
#pragma warning disable MA0042 // Verified IsCompleted above.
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
            for (var i = 0; i < pendingTasks.Count; i++)
            {
                try
                {
                    await pendingTasks[i].ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                }
            }
        }

        if (exceptions is not null)
            throw new AggregateException(exceptions);

        if (firstException is not null)
            ExceptionDispatchInfo.Capture(firstException).Throw();

        if (firstCancellation is not null)
            ExceptionDispatchInfo.Capture(firstCancellation).Throw();
    }

    private static ValueTask CompleteSynchronousWhenAll(
        Exception? firstException,
        List<Exception>? exceptions,
        OperationCanceledException? firstCancellation,
        CancellationToken cancellationToken)
    {
        if (exceptions is not null)
            return ValueTask.FromException(new AggregateException(exceptions));

        if (firstException is not null)
            return ValueTask.FromException(firstException);

        if (firstCancellation is not null)
            return ValueTask.FromCanceled(ResolveCanceledToken(firstCancellation, cancellationToken));

        return ValueTask.CompletedTask;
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
