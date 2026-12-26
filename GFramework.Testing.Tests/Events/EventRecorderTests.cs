// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Core.Events;
using GFramework.Testing.Events;
using NUnit.Framework;

namespace GFramework.Testing.Tests.Events;

/// <summary>
///     Unit tests verifying <see cref="EventRecorder{TEvent}" /> capture, ordering, assertions, and disposal behavior.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class EventRecorderTests
{
    /// <summary>
    ///     Verifies subscribing to <see cref="EventBus" /> captures ordered payloads, respects priority, and detaches on dispose.
    /// </summary>
    [Test]
    public void EventBusConstructor_Should_CaptureOrderedEventsRespectPriorityAndUnsubscribeOnDispose()
    {
        var bus = new EventBus();
        var order = new List<string>();
        using var highPriority = new EventRecorder<string>(bus, priority: 10);
        using var observer = bus.Subscribe<string>(value => order.Add($"obs:{value}:{highPriority.Count}"), priority: 0);

        bus.Publish("first");
        bus.Publish("second");

        Assert.Multiple(() =>
        {
            Assert.That(highPriority.Count, Is.EqualTo(2));
            Assert.That(highPriority.HasEvents, Is.True);
            Assert.That(highPriority.Events, Is.EqualTo((string[])["first", "second"]));
            Assert.That(highPriority.Last, Is.EqualTo("second"));
            Assert.That(order, Is.EqualTo((string[])["obs:first:1", "obs:second:2"]));
        });

        highPriority.Dispose();
        bus.Publish("third");

        Assert.Multiple(() =>
        {
            Assert.That(highPriority.IsDisposed, Is.True);
            Assert.That(highPriority.Count, Is.EqualTo(2));
        });
    }

    /// <summary>
    ///     Verifies subscribing to a standalone <see cref="Event{T}" /> captures triggered payloads and detaches cleanly.
    /// </summary>
    [Test]
    public void EventConstructor_Should_CaptureStandaloneEventPayloads()
    {
        var source = new Event<int>();
        using var recorder = new EventRecorder<int>(source);

        source.Trigger(10);
        source.Trigger(20);

        Assert.Multiple(() =>
        {
            Assert.That(recorder.Events, Is.EqualTo((int[])[10, 20]));
            Assert.That(source.GetListenerCount(), Is.EqualTo(1));
        });

        recorder.Dispose();
        Assert.That(source.GetListenerCount(), Is.Zero);
    }

    /// <summary>
    ///     Verifies subscribing to <see cref="PriorityEvent{T}" /> and <see cref="FilterableEvent{T}" /> works cleanly.
    /// </summary>
    [Test]
    public void PriorityAndFilterableEventConstructors_Should_CaptureEvents()
    {
        var priorityEvent = new PriorityEvent<string>();
        var filterableEvent = new FilterableEvent<int>();

        using var priorityRecorder = new EventRecorder<string>(priorityEvent, priority: 5);
        using var filterableRecorder = new EventRecorder<int>(filterableEvent);

        priorityEvent.Trigger("ping");
        filterableEvent.Trigger(7);

        Assert.Multiple(() =>
        {
            Assert.That(priorityRecorder.Single(), Is.EqualTo("ping"));
            Assert.That(filterableRecorder.Single(), Is.EqualTo(7));
        });
    }

    /// <summary>
    ///     Verifies the custom subscription delegate constructor captures events and rejects a null handle.
    /// </summary>
    [Test]
    public void CustomSubscribeConstructor_Should_CaptureAndRejectNullReturn()
    {
        Action<string>? sink = null;
        var disposed = false;

        using var recorder = new EventRecorder<string>(handler =>
        {
            sink += handler;
            return new ActionDisposable(() =>
            {
                disposed = true;
                sink -= handler;
            });
        });

        sink?.Invoke("custom");
        Assert.That(recorder.Single(), Is.EqualTo("custom"));

        recorder.Dispose();
        Assert.That(disposed, Is.True);

        Assert.Throws<InvalidOperationException>(() => _ = new EventRecorder<string>(_ => null!));
    }

    /// <summary>
    ///     Verifies <see cref="EventRecorder{TEvent}.Last" />, <see cref="EventRecorder{TEvent}.TryGetLast" />,
    ///     <see cref="EventRecorder{TEvent}.Single" />, and <see cref="EventRecorder{TEvent}.Clear" /> edge cases.
    /// </summary>
    [Test]
    public void LastTryGetLastSingleAndClear_Should_EnforceExpectedContracts()
    {
        var bus = new EventBus();
        using var recorder = new EventRecorder<int>(bus);

        Assert.Multiple(() =>
        {
            Assert.That(recorder.HasEvents, Is.False);
            Assert.That(recorder.TryGetLast(out _), Is.False);
            Assert.Throws<InvalidOperationException>(() => _ = recorder.Last);
            Assert.Throws<InvalidOperationException>(() => _ = recorder.Single());
        });

        bus.Publish(42);
        Assert.Multiple(() =>
        {
            Assert.That(recorder.TryGetLast(out var last), Is.True);
            Assert.That(last, Is.EqualTo(42));
            Assert.That(recorder.Single(), Is.EqualTo(42));
        });

        bus.Publish(99);
        Assert.Throws<InvalidOperationException>(() => _ = recorder.Single());

        recorder.Clear();
        Assert.Multiple(() =>
        {
            Assert.That(recorder.Count, Is.Zero);
            Assert.That(recorder.HasEvents, Is.False);
        });

        // Subscription remains active after Clear().
        bus.Publish(100);
        Assert.That(recorder.Single(), Is.EqualTo(100));
    }

    /// <summary>
    ///     Verifies repeated disposal is idempotent and preserves previously captured events.
    /// </summary>
    [Test]
    public void Dispose_Should_BeIdempotentAndKeepRecordedEventsReadable()
    {
        var disposeCalls = 0;
        var recorder = new EventRecorder<int>(handler =>
        {
            handler(5);
            return new ActionDisposable(() => disposeCalls++);
        });

        recorder.Dispose();
        recorder.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(disposeCalls, Is.EqualTo(1));
            Assert.That(recorder.Single(), Is.EqualTo(5));
        });
    }

    /// <summary>
    ///     Verifies null constructor inputs throw <see cref="ArgumentNullException" />.
    /// </summary>
    [Test]
    public void NullArguments_Should_ThrowArgumentNullException()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => _ = new EventRecorder<int>((GFramework.Core.Abstractions.Events.IEventBus)null!));
            Assert.Throws<ArgumentNullException>(() => _ = new EventRecorder<int>((Event<int>)null!));
            Assert.Throws<ArgumentNullException>(() => _ = new EventRecorder<int>((PriorityEvent<int>)null!));
            Assert.Throws<ArgumentNullException>(() => _ = new EventRecorder<int>((FilterableEvent<int>)null!));
            Assert.Throws<ArgumentNullException>(() => _ = new EventRecorder<int>((Func<Action<int>, IDisposable>)null!));
        });
    }

    /// <summary>
    ///     Minimal disposable helper used to verify unsubscribe invocation counts.
    /// </summary>
    /// <param name="onDispose">Callback executed on disposal.</param>
    private sealed class ActionDisposable(Action onDispose) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose() => onDispose();
    }
}
