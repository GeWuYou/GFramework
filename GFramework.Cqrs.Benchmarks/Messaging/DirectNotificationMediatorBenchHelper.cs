// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Cqrs.Abstractions.Cqrs;

namespace GFramework.Cqrs.Benchmarks.Messaging;

/// <summary>
///     Mirrors the generated monomorphized notification publish path over <see cref="ICqrsDirectDispatchRuntime" />.
/// </summary>
/// <typeparam name="TNotification">The concrete sealed notification type.</typeparam>
/// <param name="runtime">The configured CQRS runtime.</param>
internal sealed class DirectNotificationMediatorBenchHelper<TNotification>(ICqrsRuntime runtime)
    where TNotification : class, INotification
{
    private readonly ICqrsRuntime _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
    private readonly ICqrsDirectDispatchRuntime? _direct = runtime as ICqrsDirectDispatchRuntime;
    private INotificationHandler<TNotification>? _singleHandler;
    private INotificationHandler<TNotification>[]? _handlers;
    private CqrsDirectNotificationMode _mode;

    /// <summary>
    ///     Publishes a concrete notification through cached handler references when available.
    /// </summary>
    /// <param name="notification">The concrete notification instance.</param>
    /// <param name="cancellationToken">The operation cancellation token.</param>
    /// <returns>A task representing publish completion.</returns>
    public ValueTask PublishAsync(TNotification notification, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);

        var direct = _direct;
        if (direct is not null && !direct.IsDisposed)
        {
            var single = _singleHandler;
            if (single is not null)
            {
                return InvokeSingle(single, notification, cancellationToken);
            }

            var handlers = Volatile.Read(ref _handlers);
            if (handlers is not null)
            {
                return DirectCqrsMediatorBenchSupport.DispatchCachedNotification(notification, handlers, _mode, cancellationToken);
            }

            return PublishSlow(direct, notification, cancellationToken);
        }

        return _runtime.PublishAsync(notification, cancellationToken);
    }

    private ValueTask PublishSlow(
        ICqrsDirectDispatchRuntime direct,
        TNotification notification,
        CancellationToken cancellationToken)
    {
        try
        {
            if (direct.TryGetDirectNotificationHandlers<TNotification>(out var handlers, out var mode) &&
                handlers is not null && !direct.IsDisposed)
            {
                if (handlers.Length == 0)
                {
                    _mode = mode;
                    Volatile.Write(ref _handlers, handlers);
                    return ValueTask.CompletedTask;
                }

                if (handlers.Length == 1)
                {
                    var only = handlers[0];
                    Volatile.Write(ref _singleHandler, only);
                    return only.Handle(notification, cancellationToken);
                }

                _mode = mode;
                Volatile.Write(ref _handlers, handlers);
                return DirectCqrsMediatorBenchSupport.DispatchCachedNotification(notification, handlers, mode, cancellationToken);
            }
        }
        catch (OperationCanceledException exception)
        {
            return ValueTask.FromCanceled(DirectCqrsMediatorBenchSupport.ResolveCanceledToken(exception, cancellationToken));
        }
        catch (Exception exception)
        {
            return ValueTask.FromException(exception);
        }

        return _runtime.PublishAsync(notification, cancellationToken);
    }

    private static ValueTask InvokeSingle(
        INotificationHandler<TNotification> single,
        TNotification notification,
        CancellationToken cancellationToken)
    {
        try
        {
            return single.Handle(notification, cancellationToken);
        }
        catch (OperationCanceledException exception)
        {
            return ValueTask.FromCanceled(DirectCqrsMediatorBenchSupport.ResolveCanceledToken(exception, cancellationToken));
        }
        catch (Exception exception)
        {
            return ValueTask.FromException(exception);
        }
    }
}
