// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Coroutine;
using GFramework.Core.Events;
using GFramework.Core.Pool;
using GFramework.Core.Time;

namespace GFramework.Core.Tests.Performance;

/// <summary>
///     以确定性线程分配测量验证核心热路径在预热后的稳态零托管分配契约。
/// </summary>
[TestFixture]
[Category("PerformanceContract")]
[NonParallelizable]
public sealed class CoreAllocationContractTests
{
    private static readonly IYieldInstruction ReadyInstruction = new StatelessInstruction(done: true);
    private static readonly IYieldInstruction WaitingInstruction = new StatelessInstruction(done: false);

    /// <summary>
    ///     验证 <see cref="StringBuilderPool" /> 在同线程预热后的借还循环不产生托管堆分配。
    /// </summary>
    [Test]
    public void StringBuilderPool_SteadyStateRentAndReturn_ShouldAllocateZeroBytes()
    {
        var warmup = StringBuilderPool.Rent(256);
        warmup.Append("tick");
        StringBuilderPool.Return(warmup);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            var builder = StringBuilderPool.Rent(256);
            builder.Append("tick");
            StringBuilderPool.Return(builder);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, "StringBuilderPool steady-state Rent/Return must allocate 0 bytes.");
    }

    /// <summary>
    ///     验证 <see cref="StringBuilderPool.RentScoped" /> 零分配值类型作用域在稳态循环下不产生托管堆分配。
    /// </summary>
    [Test]
    public void StringBuilderPool_SteadyStateRentScoped_ShouldAllocateZeroBytes()
    {
        using (var warmup = StringBuilderPool.RentScoped(256))
        {
            warmup.Value.Append("tick");
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            using var scope = StringBuilderPool.RentScoped(256);
            scope.Value.Append("tick");
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, "StringBuilderPool steady-state RentScoped must allocate 0 bytes.");
    }

    /// <summary>
    ///     验证 <see cref="ActionClock{TActorId}" /> 稳态推进与前瞻预览不产生托管堆分配。
    /// </summary>
    [Test]
    public void ActionClock_SteadyStateAdvanceAndPeek_ShouldAllocateZeroBytes()
    {
        var clock = new ActionClock<int>();
        clock.Register(1, speed: 50.0);
        clock.Register(2, speed: 35.0);
        clock.Register(3, speed: 20.0);
        Span<int> preview = stackalloc int[4];

        // 预热前瞻缓冲与分层 JIT。
        for (var i = 0; i < 16; i++)
        {
            _ = clock.PeekTurnOrder(preview);
            _ = clock.AdvanceToNextActor(out _, out _);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 128; i++)
        {
            _ = clock.PeekTurnOrder(preview);
            _ = clock.AdvanceToNextActor(out _, out _);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, "ActionClock steady-state PeekTurnOrder/AdvanceToNextActor must allocate 0 bytes.");
    }

    /// <summary>
    ///     验证 <see cref="TimedEffectTracker{TKey}" /> 在稳态周期步进下不产生托管堆分配。
    /// </summary>
    [Test]
    public void TimedEffectTracker_SteadyStateTick_ShouldAllocateZeroBytes()
    {
        var tracker = new TimedEffectTracker<int>();
        tracker.Apply(1, durationSeconds: 1_000.0, intervalSeconds: 1.0);
        tracker.Apply(2, durationSeconds: 1_000.0, intervalSeconds: 0.5);
        var periodicTicks = 0;
        void RecordPeriodicTick(int _1, int _2) => periodicTicks++;
        Action<int, int> onTick = RecordPeriodicTick;

        // 预热内部键快照缓冲与委托调用路径。
        for (var i = 0; i < 16; i++)
        {
            _ = tracker.Tick(0.1, onPeriodicTick: onTick);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 128; i++)
        {
            _ = tracker.Tick(0.1, onPeriodicTick: onTick);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Multiple(() =>
        {
            Assert.That(periodicTicks, Is.GreaterThan(0));
            Assert.That(allocated, Is.Zero, "TimedEffectTracker steady-state Tick must allocate 0 bytes.");
        });
    }

    /// <summary>
    ///     验证启用统计的 <see cref="CoroutineScheduler" /> 在稳态帧更新下以 O(1) 增量统计保持零托管堆分配。
    /// </summary>
    [Test]
    public void CoroutineScheduler_WithStatisticsEnabled_SteadyStateUpdate_ShouldAllocateZeroBytes()
    {
        using var scheduler = new CoroutineScheduler(new FixedStepTimeSource(), initialCapacity: 64, enableStatistics: true);
        for (var i = 0; i < 32; i++)
        {
            var handle = scheduler.Run(Repeat(WaitingInstruction), priority: (CoroutinePriority)(i % 5));
            if ((i & 1) == 0)
            {
                scheduler.Pause(handle);
            }
        }

        for (var tick = 0; tick < 32; tick++)
        {
            scheduler.Update();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var tick = 0; tick < 256; tick++)
        {
            scheduler.Update();
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Multiple(() =>
        {
            Assert.That(scheduler.Statistics!.ActiveCount, Is.EqualTo(32));
            Assert.That(scheduler.Statistics!.PausedCount, Is.EqualTo(16));
            Assert.That(allocated, Is.Zero, "CoroutineScheduler steady-state Update with statistics must allocate 0 bytes.");
        });
    }

    /// <summary>
    ///     验证 <see cref="CoroutineScheduler.Update" /> 在等待态与就绪推进态稳态帧更新中不产生托管堆分配。
    /// </summary>
    [Test]
    public void CoroutineScheduler_SteadyStateUpdate_ShouldAllocateZeroBytes()
    {
        using var scheduler = new CoroutineScheduler(new FixedStepTimeSource(), initialCapacity: 64);
        for (var i = 0; i < 32; i++)
        {
            scheduler.Run(Repeat(WaitingInstruction), priority: (CoroutinePriority)(i % 5));
            scheduler.Run(Repeat(ReadyInstruction), priority: (CoroutinePriority)(i % 5));
        }

        for (var tick = 0; tick < 100; tick++)
        {
            scheduler.Update();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var tick = 0; tick < 500; tick++)
        {
            scheduler.Update();
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, "CoroutineScheduler steady-state Update must allocate 0 bytes.");
    }

    /// <summary>
    ///     验证 <see cref="EasyEvent.Trigger" /> 在稳态广播调用下不产生托管堆分配。
    /// </summary>
    [Test]
    public void EasyEvent_SteadyStateTrigger_ShouldAllocateZeroBytes()
    {
        var easyEvent = new EasyEvent();
        var counter = 0;
        using var subscription = easyEvent.Register(() => counter++);

        easyEvent.Trigger();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            easyEvent.Trigger();
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Multiple(() =>
        {
            Assert.That(counter, Is.EqualTo(1_001));
            Assert.That(allocated, Is.Zero, "EasyEvent steady-state Trigger must allocate 0 bytes.");
        });
    }

    /// <summary>
    ///     验证 <see cref="BindableProperty{T}" /> 写入相同引用值时短路退出且不产生托管堆分配。
    /// </summary>
    [Test]
    public void BindableProperty_UnchangedReferenceValueSet_ShouldAllocateZeroBytes()
    {
        var steadyValue = new SteadyToken();
        var property = new BindableProperty<SteadyToken>(steadyValue);
        var notifications = 0;
        using var subscription = property.Register(_ => notifications++);

        property.Value = steadyValue;

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            property.Value = steadyValue;
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Multiple(() =>
        {
            Assert.That(notifications, Is.Zero);
            Assert.That(allocated, Is.Zero, "BindableProperty unchanged reference set must allocate 0 bytes.");
        });
    }

    /// <summary>
    ///     验证 <see cref="EventBus.Publish{T}" /> 在仅存在直接回调订阅者时走无锁快照与惰性上下文路径且不产生托管堆分配。
    /// </summary>
    [Test]
    public void EventBus_SteadyStatePublishDirectHandlers_ShouldAllocateZeroBytes()
    {
        var eventBus = new EventBus(enableStatistics: false);
        var counter = 0;
        var subscriptions = new IDisposable[10];
        try
        {
            for (var i = 0; i < subscriptions.Length; i++)
            {
                subscriptions[i] = eventBus.Subscribe<int>(value => counter += value, priority: i % 4);
            }

            eventBus.Publish(1, EventPropagation.All);

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1_000; i++)
            {
                eventBus.Publish(1, EventPropagation.All);
            }

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Multiple(() =>
            {
                Assert.That(counter, Is.EqualTo(10_010));
                Assert.That(allocated, Is.Zero, "EventBus steady-state direct Publish must allocate 0 bytes.");
            });
        }
        finally
        {
            for (var i = 0; i < subscriptions.Length; i++)
            {
                subscriptions[i]?.Dispose();
            }
        }
    }

    /// <summary>
    ///     验证 <see cref="BindableProperty{T}" /> 值变化通知多订阅者在 .NET 9+ 上通过零分配委托枚举不产生托管堆分配。
    /// </summary>
    [Test]
    public void BindableProperty_ChangedValueNotification_ShouldAllocateZeroBytesOnNet9Plus()
    {
        var first = new SteadyToken();
        var second = new SteadyToken();
        var property = new BindableProperty<SteadyToken>(first);
        var notifications = 0;
        var subscriptions = new IDisposable[10];
        try
        {
            for (var i = 0; i < subscriptions.Length; i++)
            {
                subscriptions[i] = property.Register(_ => notifications++);
            }

            property.Value = second;
            property.Value = first;

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 500; i++)
            {
                property.Value = second;
                property.Value = first;
            }

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Multiple(() =>
            {
                Assert.That(notifications, Is.EqualTo(10_020));
#if NET9_0_OR_GREATER
                Assert.That(allocated, Is.Zero, "BindableProperty changed notification must allocate 0 bytes on .NET 9+.");
#else
                Assert.That(allocated, Is.GreaterThanOrEqualTo(0));
#endif
            });
        }
        finally
        {
            for (var i = 0; i < subscriptions.Length; i++)
            {
                subscriptions[i]?.Dispose();
            }
        }
    }

    private static IEnumerator<IYieldInstruction> Repeat(IYieldInstruction instruction)
    {
        while (true)
        {
            yield return instruction;
        }
    }

    /// <summary>
    ///     零分配测试专用的固定步长时间源。
    /// </summary>
    private sealed class FixedStepTimeSource : ITimeSource
    {
        /// <inheritdoc />
        public double CurrentTime
        {
            get; private set;
        }

        /// <inheritdoc />
        public double DeltaTime => 1.0 / 60.0;

        /// <inheritdoc />
        public void Update()
        {
            CurrentTime += DeltaTime;
        }
    }

    /// <summary>
    ///     零分配测试专用的无状态协程指令。
    /// </summary>
    /// <param name="done">指示当前指令是否已就绪。</param>
    private sealed class StatelessInstruction(bool done) : IYieldInstruction
    {
        /// <inheritdoc />
        public bool IsDone => done;

        /// <inheritdoc />
        public void Update(double deltaTime)
        {
        }
    }

    /// <summary>
    ///     仅用于本测试夹具的私有引用令牌，避免与其他测试修改 <see cref="BindableProperty{T}.Comparer" /> 的静态状态耦合。
    /// </summary>
    private sealed class SteadyToken;
}
