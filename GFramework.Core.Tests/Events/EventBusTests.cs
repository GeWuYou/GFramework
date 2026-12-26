// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Events;
using NUnit.Framework;

namespace GFramework.Core.Tests.Events;

/// <summary>
///     EventBus测试类，用于验证事件总线的各种功能
/// </summary>
[TestFixture]
[Category("Unit")]
public class EventBusTests
{
    /// <summary>
    ///     测试设置方法，在每个测试方法执行前初始化EventBus实例
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        _eventBus = new EventBus();
    }

    private EventBus _eventBus = null!;

    /// <summary>
    ///     测试注册事件处理器的功能
    ///     验证注册的处理器能够在发送对应事件时被正确调用
    /// </summary>
    [Test]
    public void Register_Should_Add_Handler()
    {
        var called = false;
        _eventBus.Subscribe<EventBusTestsEvent>(@event => { called = true; });

        _eventBus.Publish(new EventBusTestsEvent());

        Assert.That(called, Is.True);
    }

    /// <summary>
    ///     测试注销事件处理器的功能
    ///     验证已注册的处理器在注销后不会再被调用
    /// </summary>
    [Test]
    public void UnRegister_Should_Remove_Handler()
    {
        var count = 0;

        void handler(EventBusTestsEvent @event)
        {
            count++;
        }
        var subscription = _eventBus.Subscribe((Action<EventBusTestsEvent>)handler);
        _eventBus.Publish(new EventBusTestsEvent());
        // 验证处理器被调用一次
        Assert.That(count, Is.EqualTo(1));

        subscription.Dispose();
        _eventBus.Publish(new EventBusTestsEvent());
        // 验证处理器在注销后不再被调用
        Assert.That(count, Is.EqualTo(1));
    }

    /// <summary>
    ///     测试发送事件时调用所有处理器的功能
    ///     验证同一事件类型的多个处理器都能被正确调用
    /// </summary>
    [Test]
    public void SendEvent_Should_Invoke_All_Handlers()
    {
        var count1 = 0;
        var count2 = 0;

        _eventBus.Subscribe<EventBusTestsEvent>(@event => { count1++; });
        _eventBus.Subscribe<EventBusTestsEvent>(@event => { count2++; });

        _eventBus.Publish(new EventBusTestsEvent());

        // 验证所有处理器都被调用一次
        Assert.That(count1, Is.EqualTo(1));
        Assert.That(count2, Is.EqualTo(1));
    }

    /// <summary>
    ///     验证当某事件类型的最后一个订阅者注销时，总线会裁剪空通道条目以避免临时事件类型泄露字典项。
    /// </summary>
    [Test]
    public void UnRegister_LastSubscriber_Should_PruneEmptyChannelEntry()
    {
        var received = 0;
        var sub1 = _eventBus.Subscribe<EventBusTestsEvent>(_ => received++);
        var sub2 = _eventBus.Subscribe<EventBusTestsEvent>(_ => received++);

        Assert.That(_eventBus.ActiveChannelCount, Is.EqualTo(1));

        sub1.Dispose();
        Assert.That(_eventBus.ActiveChannelCount, Is.EqualTo(1));

        sub2.Dispose();
        Assert.That(_eventBus.ActiveChannelCount, Is.Zero);

        // 裁剪后重新订阅应自动重建通道并正常接收事件。
        using (var sub3 = _eventBus.Subscribe<EventBusTestsEvent>(_ => received++))
        {
            Assert.That(_eventBus.ActiveChannelCount, Is.EqualTo(1));
            _eventBus.Publish(new EventBusTestsEvent());
            Assert.That(received, Is.EqualTo(1));
        }

        Assert.That(_eventBus.ActiveChannelCount, Is.Zero);
    }

    /// <summary>
    ///     验证并发订阅与注销通道裁剪竞态下不会丢失存活订阅者，且全部注销后通道完全回收。
    /// </summary>
    [Test]
    public async Task SubscribeAndUnsubscribe_Concurrently_Should_NotLoseSubscriptionsOrLeakChannels()
    {
        var bus = new EventBus();
        var tasks = new Task[8];

        for (var t = 0; t < tasks.Length; t++)
        {
            tasks[t] = Task.Run(() =>
            {
                for (var i = 0; i < 200; i++)
                {
                    var localHit = 0;
                    using (bus.Subscribe<EventBusTestsEvent>(_ => Interlocked.Increment(ref localHit)))
                    {
                        bus.Publish(new EventBusTestsEvent());
                        Assert.That(Volatile.Read(ref localHit), Is.GreaterThanOrEqualTo(1));
                    }
                }
            });
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);
        Assert.That(bus.ActiveChannelCount, Is.Zero);
    }
}
