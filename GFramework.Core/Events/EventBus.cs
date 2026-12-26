// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using GFramework.Core.Abstractions.Events;

namespace GFramework.Core.Events;

/// <summary>An instance-local bus with one priority-ordered channel per notification type.</summary>
/// <remarks>Registry locking does not serialize callbacks or marshal them to a host thread.
/// Each publication owns its snapshot and handled flag, including nested publications.</remarks>
/// <param name="enableStatistics">Whether to collect per-instance delivery statistics.</param>
public sealed class EventBus(bool enableStatistics = false) : IEventBus
{
    private readonly ConcurrentDictionary<Type, object> _channels = new();
    private readonly EventStatistics? _statistics = enableStatistics ? new EventStatistics() : null;

    /// <summary>Optional per-instance notification statistics.</summary>
    public IEventStatistics? Statistics => _statistics;

    /// <summary>Number of event-type channels currently retained in the bus (used for diagnostics and pruning verification).</summary>
    internal int ActiveChannelCount => _channels.Count;

    /// <inheritdoc />
    public void Publish<T>(T value, EventPropagation propagation = EventPropagation.All)
    {
        if (propagation is not (EventPropagation.All or EventPropagation.UntilHandled or EventPropagation.Highest))
            throw new ArgumentOutOfRangeException(nameof(propagation));
        _statistics?.RecordPublish(typeof(T).FullName ?? typeof(T).Name);
        if (!_channels.TryGetValue(typeof(T), out var channel))
            return;
        var snapshot = ((Channel<T>)channel).Snapshot();
        if (snapshot.Length == 0)
            return;
        var highestPriority = snapshot[0].Priority;
        EventContext<T>? context = null;
        for (var i = 0; i < snapshot.Length; i++)
        {
            var registration = snapshot[i];
            if (propagation == EventPropagation.Highest && registration.Priority != highestPriority)
                break;
            try
            {
                if (registration.DirectHandler is not null)
                {
                    registration.DirectHandler(value);
                }
                else
                {
                    context ??= new EventContext<T>(value);
                    registration.ContextHandler!(context);
                }

                _statistics?.RecordHandle();
            }
            catch
            {
                _statistics?.RecordFailure();
                throw;
            }
            if (propagation == EventPropagation.UntilHandled && context is { IsHandled: true })
                break;
        }
    }

    /// <inheritdoc />
    public IDisposable Subscribe<T>(Action<T> handler, int priority = 0)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return SubscribeRegistration(new Registration<T>(handler, contextHandler: null, priority));
    }

    /// <inheritdoc />
    public IDisposable SubscribeWithContext<T>(Action<EventContext<T>> handler, int priority = 0)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return SubscribeRegistration(new Registration<T>(directHandler: null, handler, priority));
    }

    private Subscription SubscribeRegistration<T>(Registration<T> registration)
    {
        while (true)
        {
            var channel = (Channel<T>)_channels.GetOrAdd(
                typeof(T),
                static (_, owner) => new Channel<T>(count => owner._statistics?.UpdateListenerCount(typeof(T).FullName ?? typeof(T).Name, count)),
                this);
            if (channel.TryAdd(registration))
            {
                return new Subscription(() =>
                {
                    channel.Remove(registration, _channels);
                });
            }
        }
    }

    /// <summary>Reference identity allows independently detaching duplicate delegates.</summary>
    private sealed class Registration<T>(Action<T>? directHandler, Action<EventContext<T>>? contextHandler, int priority)
    {
        /// <summary>Direct value callback registered via <see cref="Subscribe{T}(Action{T}, int)" />.</summary>
        public Action<T>? DirectHandler { get; } = directHandler;

        /// <summary>Context-aware callback registered via <see cref="SubscribeWithContext{T}(Action{EventContext{T}}, int)" />.</summary>
        public Action<EventContext<T>>? ContextHandler { get; } = contextHandler;

        /// <summary>Higher values run earlier; equal priorities preserve registration order.</summary>
        public int Priority { get; } = priority;
    }

    /// <summary>Locks protect mutations only; publish reads an immutable sorted snapshot lock-free.</summary>
    private sealed class Channel<T>(Action<int> countChanged)
    {
#if NET9_0_OR_GREATER
        private readonly System.Threading.Lock _gate = new();
#else
        private readonly object _gate = new();
#endif
        private readonly List<Registration<T>> _registrations = [];
        private volatile Registration<T>[] _snapshot = [];
        private bool _removed;

        /// <summary>Number of active registrations.</summary>
        public int Count => _snapshot.Length;

        /// <summary>
        ///     Insert a registration in stable descending priority order and publish a new snapshot.
        ///     Returns <see langword="false" /> if this channel has already been pruned so the caller can retry against a fresh channel.
        /// </summary>
        public bool TryAdd(Registration<T> registration)
        {
            lock (_gate)
            {
                if (_removed)
                {
                    return false;
                }

                var insertIndex = _registrations.Count;
                while (insertIndex > 0 && _registrations[insertIndex - 1].Priority < registration.Priority)
                    insertIndex--;
                _registrations.Insert(insertIndex, registration);
                _snapshot = [.. _registrations];
                countChanged(_registrations.Count);
                return true;
            }
        }

        /// <summary>Detach this exact registration, publish a new snapshot, and prune the channel from <paramref name="channels" /> when empty.</summary>
        public void Remove(Registration<T> registration, ConcurrentDictionary<Type, object> channels)
        {
            lock (_gate)
            {
                var index = _registrations.FindIndex(item => ReferenceEquals(item, registration));
                if (index >= 0)
                {
                    _registrations.RemoveAt(index);
                    _snapshot = _registrations.Count == 0 ? [] : [.. _registrations];
                    countChanged(_registrations.Count);

                    if (_registrations.Count == 0 && !_removed)
                    {
                        // Mark removed before detaching from the dictionary so concurrent subscribers retry on a fresh channel.
                        _removed = true;
                        channels.TryRemove(new KeyValuePair<Type, object>(typeof(T), this));
                    }
                }
            }
        }

        /// <summary>Return the current immutable priority-ordered snapshot without locking or allocating.</summary>
        public Registration<T>[] Snapshot() => _snapshot;
    }
}
