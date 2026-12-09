// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine;
using GFramework.Core.Events;
using GFramework.Core.Pool;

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
