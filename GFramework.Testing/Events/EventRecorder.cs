// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Events;

namespace GFramework.Testing.Events;

/// <summary>
///     Records published events of type <typeparamref name="TEvent" /> in publication order for deterministic
///     assertions without coupling tests to a specific test framework.
/// </summary>
/// <typeparam name="TEvent">The recorded event payload type.</typeparam>
/// <remarks>
///     All read and mutation operations are thread-safe. Disposing the recorder unsubscribes from the underlying
///     event source idempotently so subsequent publications are ignored.
/// </remarks>
public sealed class EventRecorder<TEvent> : IDisposable
{
#if NET9_0_OR_GREATER
    private readonly System.Threading.Lock _syncRoot = new();
#else
    private readonly object _syncRoot = new();
#endif
    private readonly List<TEvent> _events = [];
    private IDisposable? _subscription;
    private int _disposed;

    /// <summary>
    ///     Subscribes to an <see cref="IEventBus" /> channel for <typeparamref name="TEvent" />.
    /// </summary>
    /// <param name="eventBus">The event bus to observe.</param>
    /// <param name="priority">Subscription priority on the bus; larger values observe events earlier.</param>
    /// <exception cref="ArgumentNullException"><paramref name="eventBus" /> is <see langword="null" />.</exception>
    public EventRecorder(IEventBus eventBus, int priority = 0)
    {
        ArgumentNullException.ThrowIfNull(eventBus);
        _subscription = eventBus.Subscribe<TEvent>(Record, priority);
    }

    /// <summary>
    ///     Subscribes to a standalone <see cref="Event{T}" /> source.
    /// </summary>
    /// <param name="source">The event instance to observe.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source" /> is <see langword="null" />.</exception>
    public EventRecorder(Event<TEvent> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _subscription = source.Register(Record);
    }

    /// <summary>
    ///     Subscribes to a standalone <see cref="PriorityEvent{T}" /> source.
    /// </summary>
    /// <param name="source">The priority event instance to observe.</param>
    /// <param name="priority">Subscription priority; larger values observe events earlier.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source" /> is <see langword="null" />.</exception>
    public EventRecorder(PriorityEvent<TEvent> source, int priority = 0)
    {
        ArgumentNullException.ThrowIfNull(source);
        _subscription = source.Register(Record, priority);
    }

    /// <summary>
    ///     Subscribes to a standalone <see cref="FilterableEvent{T}" /> source.
    /// </summary>
    /// <param name="source">The filterable event instance to observe.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source" /> is <see langword="null" />.</exception>
    public EventRecorder(FilterableEvent<TEvent> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _subscription = source.Register(Record);
    }

    /// <summary>
    ///     Subscribes using a custom registration delegate for any event source that exposes an
    ///     <see cref="IDisposable" /> subscription handle.
    /// </summary>
    /// <param name="subscribe">A delegate that attaches the provided handler and returns an unsubscribe handle.</param>
    /// <exception cref="ArgumentNullException"><paramref name="subscribe" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="subscribe" /> returned <see langword="null" />.</exception>
    public EventRecorder(Func<Action<TEvent>, IDisposable> subscribe)
    {
        ArgumentNullException.ThrowIfNull(subscribe);
        _subscription = subscribe(Record)
                        ?? throw new InvalidOperationException("The subscription delegate returned null.");
    }

    /// <summary>
    ///     Gets an immutable point-in-time snapshot of all recorded events in arrival order.
    /// </summary>
    public IReadOnlyList<TEvent> Events
    {
        get
        {
            lock (_syncRoot)
            {
                return [.. _events];
            }
        }
    }

    /// <summary>
    ///     Gets the number of currently recorded events.
    /// </summary>
    public int Count
    {
        get
        {
            lock (_syncRoot)
            {
                return _events.Count;
            }
        }
    }

    /// <summary>
    ///     Gets a value indicating whether at least one event has been recorded.
    /// </summary>
    public bool HasEvents => Count > 0;

    /// <summary>
    ///     Gets a value indicating whether this recorder has been disposed and detached from its source.
    /// </summary>
    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>
    ///     Gets the most recently recorded event.
    /// </summary>
    /// <exception cref="InvalidOperationException">No events have been recorded.</exception>
    public TEvent Last
    {
        get
        {
            lock (_syncRoot)
            {
                if (_events.Count == 0)
                {
                    throw new InvalidOperationException("No events have been recorded.");
                }

                return _events[^1];
            }
        }
    }

    /// <summary>
    ///     Attempts to retrieve the most recently recorded event without throwing when empty.
    /// </summary>
    /// <param name="value">Receives the last recorded event when available; otherwise the default value.</param>
    /// <returns><see langword="true" /> when at least one event has been recorded; otherwise <see langword="false" />.</returns>
    public bool TryGetLast([MaybeNullWhen(false)] out TEvent value)
    {
        lock (_syncRoot)
        {
            if (_events.Count == 0)
            {
                value = default;
                return false;
            }

            value = _events[^1];
            return true;
        }
    }

    /// <summary>
    ///     Returns the sole recorded event, throwing if zero or more than one event was captured.
    /// </summary>
    /// <returns>The single recorded event.</returns>
    /// <exception cref="InvalidOperationException">The recorder does not contain exactly one event.</exception>
    public TEvent Single()
    {
        lock (_syncRoot)
        {
            if (_events.Count != 1)
            {
                throw new InvalidOperationException(
                    $"Expected exactly one recorded event, but found {_events.Count}.");
            }

            return _events[0];
        }
    }

    /// <summary>
    ///     Clears all recorded events while keeping the underlying subscription active.
    /// </summary>
    public void Clear()
    {
        lock (_syncRoot)
        {
            _events.Clear();
        }
    }

    /// <summary>
    ///     Unsubscribes from the event source idempotently. Previously recorded events remain readable.
    /// </summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        Interlocked.Exchange(ref _subscription, value: null)?.Dispose();
    }

    private void Record(TEvent value)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        lock (_syncRoot)
        {
            if (Volatile.Read(ref _disposed) == 0)
            {
                _events.Add(value);
            }
        }
    }
}
