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

    /// <summary>
    ///     Executes cached notification handlers sequentially in registration order, stopping at the first failure
    ///     while staying allocation-free when every handler completes synchronously.
    /// </summary>
    /// <typeparam name="TNotification">The notification type.</typeparam>
    /// <param name="notification">The notification instance.</param>
    /// <param name="handlers">The cached non-empty handler snapshot.</param>
    /// <param name="cancellationToken">The operation cancellation token.</param>
    /// <returns>
    ///     <see cref="ValueTask.CompletedTask" /> when all handlers succeed synchronously; otherwise a continuation,
    ///     canceled, or faulted <see cref="ValueTask" /> matching <c>CqrsDispatcher</c> sequential semantics.
    /// </returns>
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

    /// <summary>
    ///     Resumes sequential notification dispatch after a handler yields asynchronously, invoking remaining
    ///     handlers strictly in registration order and stopping on the first failure.
    /// </summary>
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

    /// <summary>
    ///     Dispatches cached notification handlers using <c>Task.WhenAll</c>-equivalent semantics while keeping
    ///     the all-synchronous happy path strictly zero-allocation.
    /// </summary>
    /// <remarks>
    ///     Core design:
    ///     <list type="bullet">
    ///         <item>Runs handlers in order on the calling thread and consumes completed <see cref="ValueTask" /> instances immediately.</item>
    ///         <item>Splits cancellation (<see cref="OperationCanceledException" />) from non-cancellation faults so outcome precedence matches <c>Task.WhenAll</c>.</item>
    ///         <item>As soon as one handler remains genuinely pending, delegates to <see cref="StartRemainingHandlers{TNotification}" /> so every remaining handler starts before any <see langword="await" />, preserving concurrent execution.</item>
    ///     </list>
    /// </remarks>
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

            // Transition to concurrent start+await only once an actually incomplete handler is observed.
            var pendingTasks = StartRemainingHandlers(notification, handlers, i + 1, ref firstException, ref exceptions, ref firstCancellation, cancellationToken);
            return AwaitPendingHandlersAsync(task, pendingTasks, exceptions, firstException, firstCancellation);
        }

        return CompleteSynchronousWhenAll(firstException, exceptions, firstCancellation);
    }

    /// <summary>
    ///     Starts every handler starting at <paramref name="nextIndex" /> without awaiting, recording synchronous
    ///     or already-completed failures/cancellations and collecting only genuinely incomplete tasks.
    /// </summary>
    /// <remarks>
    ///     Separating this eager start loop from <see cref="AwaitPendingHandlersAsync" /> ensures sibling handlers
    ///     still execute concurrently even after an earlier handler yields or fails.
    /// </remarks>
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

    /// <summary>
    ///     Awaits the first and any additional pending handlers after all handlers have been started, then
    ///     completes with <c>Task.WhenAll</c> precedence: multiple faults (<see cref="AggregateException" /> excluding
    ///     cancellations), then single fault, then first cancellation, otherwise normal completion.
    /// </summary>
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

        // Match Task.WhenAll precedence: faults dominate cancellations, and AggregateException excludes cancellations.
        if (exceptions is not null)
            throw new AggregateException(exceptions);

        if (firstException is not null)
            ExceptionDispatchInfo.Capture(firstException).Throw();

        if (firstCancellation is not null)
            ExceptionDispatchInfo.Capture(firstCancellation).Throw();
    }

    /// <summary>
    ///     Produces the final <see cref="ValueTask" /> when every handler completed synchronously, matching
    ///     <c>Task.WhenAll</c> outcome precedence while returning <see cref="ValueTask.CompletedTask" /> with zero allocation
    ///     when no failures or cancellations occurred.
    /// </summary>
    private static ValueTask CompleteSynchronousWhenAll(
        Exception? firstException,
        List<Exception>? exceptions,
        OperationCanceledException? firstCancellation)
    {
        if (exceptions is not null)
            return ValueTask.FromException(new AggregateException(exceptions));

        if (firstException is not null)
            return ValueTask.FromException(firstException);

        if (firstCancellation is not null)
            return ThrowCanceledAsync(firstCancellation);

        return ValueTask.CompletedTask;
    }

    /// <summary>
    ///     Preserves the exact <see cref="OperationCanceledException" /> instance and original token
    ///     (even when uncanceled) while yielding a canceled <see cref="ValueTask" /> consistent with the async continuation path.
    /// </summary>
    private static async ValueTask ThrowCanceledAsync(OperationCanceledException exception)
    {
        await Task.CompletedTask.ConfigureAwait(false);
        ExceptionDispatchInfo.Capture(exception).Throw();
    }

    /// <summary>
    ///     Records a handler failure or cancellation without allocating a <see cref="List{T}" /> unless two or more
    ///     non-cancellation faults are observed.
    /// </summary>
    /// <remarks>
    ///     Cancellations are stored only in <paramref name="firstCancellation" /> so they never pollute
    ///     <see cref="AggregateException" /> or override a non-cancellation business fault.
    /// </remarks>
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
