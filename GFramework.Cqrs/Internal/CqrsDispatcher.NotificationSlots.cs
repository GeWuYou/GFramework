// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Notification;

namespace GFramework.Cqrs.Internal;

/// <summary>
///     Provides notification slot population and strongly typed sequential/parallel notification
///     publishing fast paths for <see cref="CqrsDispatcher" />.
/// </summary>
internal sealed partial class CqrsDispatcher
{
    /// <summary>
    ///     在通知类型无法缓存到 dense slot 时，沿编译期强类型路径解析并发布通知，避免反射构造泛型。
    /// </summary>
    private ValueTask PublishTypedUncachedAsync<TNotification>(
        TNotification notification,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        _ = GetTypedNotificationDispatchBinding<TNotification>();
        var handlers = ResolveTypedServices<INotificationHandler<TNotification>>(provider);
        if (handlers.Length == 0)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
            {
                logger.LogDebug("No CQRS notification handler registered for {NotificationType}.", typeof(TNotification).FullName);
            }

            return ValueTask.CompletedTask;
        }

        var publisher = ResolveNotificationPublisher();
        var customInvoker = ResolveCustomNotificationInvoker(typeof(TNotification));
        if (customInvoker is not null)
        {
            return publisher is SequentialNotificationPublisher
                ? PublishSequentialAsync(notification, handlers, customInvoker, cancellationToken)
                : publisher.PublishAsync(CreateNotificationPublishContext(notification, handlers, customInvoker), cancellationToken);
        }

        return publisher switch
        {
            SequentialNotificationPublisher => PublishTypedSequentialAsync(notification, handlers, cancellationToken),
            TaskWhenAllNotificationPublisher => PublishTypedTaskWhenAllAsync(notification, handlers, cancellationToken),
            _ => publisher.PublishAsync(CreateTypedNotificationPublishContext(notification, handlers), cancellationToken),
        };
    }

    private bool TryPopulateNotificationSlot<TNotification>(
        int slotId,
        [NotNullWhen(true)] out NotificationSlotEntry<TNotification>? entry)
        where TNotification : INotification
    {
        var registry = _lifetimeRegistry;
        if (registry is null)
        {
            entry = null;
            return false;
        }

        var handlerType = typeof(INotificationHandler<TNotification>);
        if (!registry.CanCacheEnumerableService(handlerType, typeof(INotificationHandler<>), registry.DispatcherLifetime) ||
            !CanCacheNotificationPublisher())
        {
            entry = null;
            return false;
        }

        var publisher = ResolveNotificationPublisher();
        var mode = publisher switch
        {
            SequentialNotificationPublisher => CqrsDirectNotificationMode.Sequential,
            TaskWhenAllNotificationPublisher => CqrsDirectNotificationMode.TaskWhenAll,
            _ => CqrsDirectNotificationMode.None,
        };
        // Never pin a custom notification publisher loaded from a collectible assembly in a slot array.
        if (mode == CqrsDirectNotificationMode.None && IsCollectibleType(publisher.GetType()))
        {
            entry = null;
            return false;
        }

        var storedPublisher = mode == CqrsDirectNotificationMode.Sequential ? null : publisher;
        _ = GetTypedNotificationDispatchBinding<TNotification>();

        if (!registry.HasAnyRegistration(handlerType, typeof(INotificationHandler<>)))
        {
            entry = new NotificationSlotEntry<TNotification>(
                mode,
                [],
                storedPublisher);
            StoreSlot(ref _notificationSlots, slotId, entry);
            return true;
        }

        var handlers = ResolveTypedServices<INotificationHandler<TNotification>>(provider);
        if (HasCollectibleItem(handlers))
        {
            entry = null;
            return false;
        }

        var customInvoker = ResolveCustomNotificationInvoker(typeof(TNotification));
        entry = new NotificationSlotEntry<TNotification>(mode, handlers, storedPublisher, customInvoker);
        StoreSlot(ref _notificationSlots, slotId, entry);
        return true;
    }

    private static NotificationInvoker? ResolveCustomNotificationInvoker(Type notificationType)
    {
        var descriptor = TryGetGeneratedNotificationInvokerDescriptor(notificationType);
        return descriptor is { IsDirectHandlerInvocation: false } customDescriptor
            ? customDescriptor.Invoker
            : null;
    }

    private ValueTask PublishFromNotificationSlot<TNotification>(
        NotificationSlotEntry<TNotification> entry,
        TNotification notification,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        var handlers = entry.Handlers;
        if (handlers.Length == 0)
        {
            if (logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
            {
                logger.LogDebug("No CQRS notification handler registered for {NotificationType}.", typeof(TNotification).FullName);
            }

            return ValueTask.CompletedTask;
        }

        if (entry.Invoker is { } customInvoker)
        {
            if (entry.Mode == CqrsDirectNotificationMode.Sequential)
            {
                return PublishSequentialAsync(notification, handlers, customInvoker, cancellationToken);
            }

            var customContext = CreateNotificationPublishContext(notification, handlers, customInvoker);
            return entry.Publisher!.PublishAsync(customContext, cancellationToken);
        }

        return entry.Mode switch
        {
            CqrsDirectNotificationMode.Sequential => PublishTypedSequentialAsync(notification, handlers, cancellationToken),
            CqrsDirectNotificationMode.TaskWhenAll => PublishTypedTaskWhenAllAsync(notification, handlers, cancellationToken),
            _ => entry.Publisher!.PublishAsync(CreateTypedNotificationPublishContext(notification, handlers), cancellationToken),
        };
    }

    private static ValueTask PublishTypedTaskWhenAllAsync<TNotification>(
        TNotification notification,
        INotificationHandler<TNotification>[] handlers,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        if (handlers.Length == 1)
        {
            return handlers[0].Handle(notification, cancellationToken);
        }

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
                RecordNotificationOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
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
                    RecordNotificationOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                }

                continue;
            }

            return ContinuePublishTypedTaskWhenAllAsync(
                notification,
                handlers,
                i + 1,
                task,
                firstException,
                exceptions,
                firstCancellation,
                cancellationToken);
        }

        return CompleteSynchronousWhenAll(firstException, exceptions, firstCancellation);
    }

    private static ValueTask ContinuePublishTypedTaskWhenAllAsync<TNotification>(
        TNotification notification,
        INotificationHandler<TNotification>[] handlers,
        int nextIndex,
        ValueTask firstPending,
        Exception? firstException,
        List<Exception>? exceptions,
        OperationCanceledException? firstCancellation,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        var pendingTasks = StartRemainingTypedHandlers(
            notification,
            handlers,
            nextIndex,
            ref firstException,
            ref exceptions,
            ref firstCancellation,
            cancellationToken);

        return AwaitPendingTypedHandlersAsync(firstPending, pendingTasks, exceptions, firstException, firstCancellation);
    }

    private static List<ValueTask>? StartRemainingTypedHandlers<TNotification>(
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
                RecordNotificationOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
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
                    RecordNotificationOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                }

                continue;
            }

            (pendingTasks ??= []).Add(task);
        }

        return pendingTasks;
    }

    private static async ValueTask AwaitPendingTypedHandlersAsync(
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
            RecordNotificationOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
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
                    RecordNotificationOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                }
            }
        }

        if (exceptions is not null)
        {
            throw new AggregateException(exceptions);
        }

        if (firstException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(firstException).Throw();
        }

        if (firstCancellation is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(firstCancellation).Throw();
        }
    }

    private static ValueTask CompleteSynchronousWhenAll(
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
    ///     Preserves the exact <see cref="OperationCanceledException" /> instance and original token
    ///     (including uncanceled tokens) while transitioning the returned <see cref="ValueTask" /> to canceled.
    /// </summary>
    private static async ValueTask ThrowCanceledAsync(OperationCanceledException exception)
    {
        await Task.CompletedTask.ConfigureAwait(false);
        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception).Throw();
    }

    private static void RecordNotificationOutcome(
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

    private static ValueTask PublishTypedSequentialAsync<TNotification>(
        TNotification notification,
        INotificationHandler<TNotification>[] handlers,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        for (var i = 0; i < handlers.Length; i++)
        {
            var task = handlers[i].Handle(notification, cancellationToken);
            if (!task.IsCompletedSuccessfully)
            {
                return ContinuePublishTypedSequentialAsync(task, notification, handlers, i + 1, cancellationToken);
            }

#pragma warning disable MA0042 // Verified IsCompletedSuccessfully above; consumes synchronous IValueTaskSource without async state machine.
            task.GetAwaiter().GetResult();
#pragma warning restore MA0042
        }

        return ValueTask.CompletedTask;
    }

    private static async ValueTask ContinuePublishTypedSequentialAsync<TNotification>(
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

    private static NotificationPublishContext<TNotification> CreateTypedNotificationPublishContext<TNotification>(
        TNotification notification,
        INotificationHandler<TNotification>[] handlers)
        where TNotification : INotification
    {
        return new DelegatingNotificationPublishContext<TNotification, object?>(
            notification,
            handlers,
            state: null,
            static (handler, currentNotification, _, currentCancellationToken) =>
                ((INotificationHandler<TNotification>)handler).Handle(currentNotification, currentCancellationToken));
    }
}
