// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;
using GFramework.Core.Events;

namespace GFramework.Core.Tests.Events;

/// <summary>
///     弱引用事件功能测试
/// </summary>
[TestFixture]
[Category("Unit")]
[NonParallelizable]
public sealed class WeakEventTests
{
    [Test]
    public void WeakEvent_ShouldReceiveEvents()
    {
        // Arrange
        var eventBus = new WeakEvent<TestEvent>();
        var listener = new EventListener();

        eventBus.Register(listener.OnEvent);

        // Act
        eventBus.Trigger(new TestEvent { Message = "Test1" });
        eventBus.Trigger(new TestEvent { Message = "Test2" });

        // Assert
        Assert.That(listener.ReceivedCount, Is.EqualTo(2));
    }

    [Test]
    public void WeakEvent_WhenListenerCollected_ShouldNotReceiveEvents()
    {
        // Arrange
        var eventBus = new WeakEvent<TestEvent>();
        var receivedCount = 0;

        void RegisterAndCollect()
        {
            var listener = new EventListener();
            eventBus.Register(listener.OnEvent);

            // 发送事件，监听器应该接收到
            eventBus.Trigger(new TestEvent { Message = "Test1" });
            receivedCount = listener.ReceivedCount;
        }

        RegisterAndCollect();

        // 强制垃圾回收
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        // Act - 再次发送事件
        eventBus.Trigger(new TestEvent { Message = "Test2" });

        // Assert - 第一次应该接收到，第二次不应该接收到（因为监听器已被回收）
        Assert.That(receivedCount, Is.EqualTo(1));
    }

    [Test]
    public void WeakEvent_Cleanup_ShouldRemoveCollectedReferences()
    {
        // Arrange
        var eventBus = new WeakEvent<TestEvent>(new EventStatistics());

        void RegisterAndCollect()
        {
            var listener = new EventListener();
            eventBus.Register(listener.OnEvent);
        }

        RegisterAndCollect();

        // 强制垃圾回收
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        // Act
        eventBus.Cleanup();

        // Assert - 监听器数量应该为 0
        Assert.That(eventBus.Statistics!.GetListenerCount(nameof(TestEvent)), Is.EqualTo(0));
    }

    [Test]
    public void WeakEvent_UnRegister_ShouldRemoveListener()
    {
        // Arrange
        var eventBus = new WeakEvent<TestEvent>();
        var listener = new EventListener();

        var unregister = eventBus.Register(listener.OnEvent);

        // Act - 发送事件
        eventBus.Trigger(new TestEvent { Message = "Test1" });
        Assert.That(listener.ReceivedCount, Is.EqualTo(1));

        // 注销监听器
        unregister.Dispose();

        // 再次发送事件
        eventBus.Trigger(new TestEvent { Message = "Test2" });

        // Assert - 注销后不应该接收到事件
        Assert.That(listener.ReceivedCount, Is.EqualTo(1));
    }

    [Test]
    public void WeakEvent_MultipleListeners_ShouldAllReceiveEvents()
    {
        // Arrange
        var eventBus = new WeakEvent<TestEvent>();
        var listener1 = new EventListener();
        var listener2 = new EventListener();
        var listener3 = new EventListener();

        eventBus.Register(listener1.OnEvent);
        eventBus.Register(listener2.OnEvent);
        eventBus.Register(listener3.OnEvent);

        // Act
        eventBus.Trigger(new TestEvent { Message = "Test" });

        // Assert
        Assert.That(listener1.ReceivedCount, Is.EqualTo(1));
        Assert.That(listener2.ReceivedCount, Is.EqualTo(1));
        Assert.That(listener3.ReceivedCount, Is.EqualTo(1));
    }

    [Test]
    public void WeakEvent_WithStatistics_ShouldTrackCorrectly()
    {
        // Arrange
        var eventBus = new WeakEvent<TestEvent>(new EventStatistics());
        var listener = new EventListener();

        eventBus.Register(listener.OnEvent);

        // Act
        eventBus.Trigger(new TestEvent { Message = "Test1" });
        eventBus.Trigger(new TestEvent { Message = "Test2" });

        // Assert
        Assert.That(eventBus.Statistics!.TotalPublished, Is.EqualTo(2));
        Assert.That(eventBus.Statistics.TotalHandled, Is.EqualTo(2));
        Assert.That(eventBus.Statistics.GetListenerCount(nameof(TestEvent)), Is.EqualTo(1));
    }

    [Test]
    public void WeakEvent_ExceptionInHandler_ShouldTrackFailure()
    {
        // Arrange
        var eventBus = new WeakEvent<TestEvent>(new EventStatistics());

        eventBus.Register(_ => throw new InvalidOperationException("Test exception"));

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            eventBus.Trigger(new TestEvent { Message = "Test" }));

        Assert.That(eventBus.Statistics!.TotalFailed, Is.EqualTo(1));
    }

    [Test]
    public void WeakEvent_AutoCleanupDuringTrigger_ShouldWork()
    {
        // Arrange
        var eventBus = new WeakEvent<TestEvent>(new EventStatistics());
        var aliveListener = new EventListener();

        void RegisterAndCollect()
        {
            var deadListener = new EventListener();
            eventBus.Register(deadListener.OnEvent);
        }

        RegisterAndCollect();
        eventBus.Register(aliveListener.OnEvent);

        // 强制垃圾回收
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        // Act - 触发事件会自动清理已回收的监听器
        eventBus.Trigger(new TestEvent { Message = "Test" });

        // Assert - 只有存活的监听器接收到事件
        Assert.That(aliveListener.ReceivedCount, Is.EqualTo(1));
        Assert.That(eventBus.Statistics!.GetListenerCount(nameof(TestEvent)), Is.EqualTo(1));
    }

    /// <summary>
    ///     验证无 <c>MakeGenericMethod</c> 的直接委托绑定路径对静态回调与显式注销保持完整契约。
    /// </summary>
    [Test]
    public void WeakEvent_StaticHandler_ShouldDeliverAndUnRegisterCleanly()
    {
        StaticReceivedCount = 0;
        var eventBus = new WeakEvent<TestEvent>();

        eventBus.Register(OnStaticEvent);
        eventBus.Trigger(new TestEvent { Message = "Static1" });
        eventBus.UnRegister(OnStaticEvent);
        eventBus.Trigger(new TestEvent { Message = "Static2" });

        Assert.That(StaticReceivedCount, Is.EqualTo(1));
    }

    /// <summary>
    ///     验证临时委托被 GC 回收后，只要实例目标仍然存活，直接委托绑定路径仍可持续触发。
    /// </summary>
    [Test]
    public void WeakEvent_TransientDelegateWithLiveTarget_ShouldContinueDeliveringAfterGc()
    {
        var eventBus = new WeakEvent<TestEvent>();
        var listener = new EventListener();
        RegisterTransientDelegate(eventBus, listener);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        eventBus.Trigger(new TestEvent { Message = "AfterGc1" });
        eventBus.Trigger(new TestEvent { Message = "AfterGc2" });

        Assert.That(listener.ReceivedCount, Is.EqualTo(2));
        GC.KeepAlive(listener);
    }

    /// <summary>
    ///     验证在支持动态代码的运行时上，稳态 <see cref="WeakEvent{T}.Trigger" /> 对单个与多个存活实例监听器均不产生托管堆分配。
    /// </summary>
    [Test]
    [NonParallelizable]
    public void WeakEvent_SteadyStateTrigger_ShouldAllocateZeroBytes()
    {
        var payload = new TestEvent { Message = "Steady" };

        // Single-listener steady-state path (stack-local snapshot + cached open invoker).
        var singleEvent = new WeakEvent<TestEvent>();
        var singleListener = new EventListener();
        using var singleSubscription = singleEvent.Register(singleListener.OnEvent);
        singleEvent.Trigger(payload);

        var singleBefore = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            singleEvent.Trigger(payload);
        }

        var singleAllocated = GC.GetAllocatedBytesForCurrentThread() - singleBefore;

        // Multi-listener steady-state path (pooled snapshot + cached open invokers).
        var multiEvent = new WeakEvent<TestEvent>();
        var listener1 = new EventListener();
        var listener2 = new EventListener();
        var listener3 = new EventListener();
        using var sub1 = multiEvent.Register(listener1.OnEvent);
        using var sub2 = multiEvent.Register(listener2.OnEvent);
        using var sub3 = multiEvent.Register(listener3.OnEvent);
        multiEvent.Trigger(payload);

        var multiBefore = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            multiEvent.Trigger(payload);
        }

        var multiAllocated = GC.GetAllocatedBytesForCurrentThread() - multiBefore;

        GC.KeepAlive(singleListener);
        GC.KeepAlive(listener1);
        GC.KeepAlive(listener2);
        GC.KeepAlive(listener3);

        Assert.Multiple(() =>
        {
            Assert.That(singleListener.ReceivedCount, Is.EqualTo(1_001));
            Assert.That(listener1.ReceivedCount, Is.EqualTo(1_001));
            Assert.That(listener2.ReceivedCount, Is.EqualTo(1_001));
            Assert.That(listener3.ReceivedCount, Is.EqualTo(1_001));
            if (RuntimeFeature.IsDynamicCodeSupported)
            {
                Assert.That(singleAllocated, Is.Zero, "WeakEvent single-listener steady-state Trigger must allocate 0 bytes.");
                Assert.That(multiAllocated, Is.Zero, "WeakEvent multi-listener steady-state Trigger must allocate 0 bytes.");
            }
        });
    }

    private static int StaticReceivedCount;

    private static void OnStaticEvent(TestEvent e)
    {
        _ = e;
        StaticReceivedCount++;
    }

    private static void RegisterTransientDelegate(WeakEvent<TestEvent> eventBus, EventListener listener)
    {
        eventBus.Register(listener.OnEvent);
    }

    private sealed class TestEvent
    {
        /// <summary>Gets the event payload message.</summary>
        public string Message { get; init; } = string.Empty;
    }

    private sealed class EventListener
    {
        /// <summary>Gets the number of events received by this listener.</summary>
        public int ReceivedCount
        {
            get; private set;
        }

        /// <summary>Handles a received test event.</summary>
        /// <param name="e">The received event payload.</param>
        public void OnEvent(TestEvent e)
        {
            _ = e;
            ReceivedCount++;
        }
    }
}
