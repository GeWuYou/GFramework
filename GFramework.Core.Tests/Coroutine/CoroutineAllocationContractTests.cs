// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine;
using GFramework.Core.Coroutine.Instructions;

namespace GFramework.Core.Tests.Coroutine;

/// <summary>
///     协程调度器稳态分配与池化复用回归门禁。
/// </summary>
[TestFixture]
[Category("PerformanceContract")]
[NonParallelizable]
public sealed class CoroutineAllocationContractTests
{
    private static readonly IYieldInstruction WaitingInstruction = new NeverDoneInstruction();

    /// <summary>验证 1,000 个处于 <see cref="Delay" /> 最小堆停泊态的协程在稳态单帧更新下零托管分配。</summary>
    [Test]
    public void Update_DelayWaiting_Should_Be_Zero_Allocation_In_Steady_State()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource(), initialCapacity: 1_000);
        for (var i = 0; i < 1_000; i++)
        {
            scheduler.Run(WaitDelay());
        }

        // 充分预热以完成分层 JIT 与覆盖率探针初始化，避免冷启动一次性分配干扰稳态门禁。
        for (var i = 0; i < 16; i++)
        {
            scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 10; i++)
        {
            scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, $"Expected zero steady-state allocation for parked timers, got {allocated} bytes.");

        static IEnumerator<IYieldInstruction> WaitDelay()
        {
            yield return new Delay(10.0);
        }
    }

    /// <summary>验证 1,000 个常规等待态协程在稳态单帧更新下零托管分配。</summary>
    [Test]
    public void Update_Waiting_Should_Be_Zero_Allocation_In_Steady_State()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource(), initialCapacity: 1_000);
        for (var i = 0; i < 1_000; i++)
        {
            scheduler.Run(WaitForever(), priority: (CoroutinePriority)(i % 5));
        }

        // 充分预热以完成分层 JIT 与覆盖率探针初始化，避免冷启动一次性分配干扰稳态门禁。
        for (var i = 0; i < 16; i++)
        {
            scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 10; i++)
        {
            scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, $"Expected zero steady-state allocation for waiting slots, got {allocated} bytes.");

        static IEnumerator<IYieldInstruction> WaitForever()
        {
            while (true)
            {
                yield return WaitingInstruction;
            }
        }
    }

    /// <summary>验证池化 <see cref="ValueTask" /> 帧与延迟等待在稳态循环消费下实现零托管分配。</summary>
    [Test]
    [SuppressMessage("Reliability", "CA2012:Use ValueTasks correctly",
        Justification = "Deterministic single-driver synchronous consumption verifies zero steady-state allocation without introducing an async state machine.")]
    public void AsyncFrameAndDelayWaiters_Should_Allocate_Zero_Bytes_In_Steady_State()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        static bool AlwaysTrue() => true;

        // 预热池化等待源与静态本地函数委托缓存。
        var warmupFrame = scheduler.WaitNextFrameAsync();
        var warmupDelay = scheduler.DelayAsync(0.01);
        var warmupUntil = scheduler.WaitUntilAsync(AlwaysTrue);
        scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        warmupFrame.GetAwaiter().GetResult();
        warmupDelay.GetAwaiter().GetResult();
        warmupUntil.GetAwaiter().GetResult();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 64; i++)
        {
            var frameTask = scheduler.WaitNextFrameAsync();
            var delayTask = scheduler.DelayAsync(0.01);
            var untilTask = scheduler.WaitUntilAsync(AlwaysTrue);
            scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
            frameTask.GetAwaiter().GetResult();
            delayTask.GetAwaiter().GetResult();
            untilTask.GetAwaiter().GetResult();
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, $"Expected zero steady-state allocation for pooled ValueTask waiters, got {allocated} bytes.");
    }

    /// <summary>验证在 <c>Update</c> 期间创建的 <c>DelayAsync(0)</c> 复用延迟重入队缓冲，在稳态循环下零托管分配。</summary>
    [Test]
    [SuppressMessage("Reliability", "CA2012:Use ValueTasks correctly",
        Justification = "Deterministic single-driver synchronous consumption verifies buffer reuse without an async state machine.")]
    public void Update_SameTickDelayAsyncZero_Should_Allocate_Zero_Bytes_In_Steady_State()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        ValueTask pending = default;
        var hasPending = false;

        IEnumerator<IYieldInstruction> Loop()
        {
            while (true)
            {
                if (hasPending)
                {
                    pending.GetAwaiter().GetResult();
                    hasPending = false;
                }

                pending = scheduler.DelayAsync(0.0);
                hasPending = true;
                yield return CoroutineYield.NextFrame;
            }
        }

        scheduler.Run(Loop());

        // 预热延迟重入队缓冲与池化等待源。
        for (var i = 0; i < 4; i++)
        {
            scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 64; i++)
        {
            scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, $"Expected zero steady-state allocation for same-tick DelayAsync(0), got {allocated} bytes.");

        // 消耗最后一个尚未读取的池化等待源。
        if (hasPending)
        {
            scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
            pending.GetAwaiter().GetResult();
        }
    }

    /// <summary>验证 <see cref="CoroutineScheduler.PauseGroup" /> 与 <see cref="CoroutineScheduler.ResumeGroup" /> 在稳态下零托管分配。</summary>
    [Test]
    public void PauseGroup_And_ResumeGroup_Should_Allocate_Zero_Bytes_In_Steady_State()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource(), initialCapacity: 64);
        for (var i = 0; i < 16; i++)
        {
            scheduler.Run(WaitDelay(), group: "fx");
        }

        static IEnumerator<IYieldInstruction> WaitDelay()
        {
            yield return new Delay(10.0);
        }

        // 预热 ArrayPool 与栈遍历缓冲。
        scheduler.PauseGroup("fx");
        scheduler.ResumeGroup("fx");

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 32; i++)
        {
            scheduler.PauseGroup("fx");
            scheduler.ResumeGroup("fx");
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, $"Expected zero steady-state allocation for group pause/resume, got {allocated} bytes.");
    }

    /// <summary>验证 <see cref="WaitForAllCoroutines.IsDone" /> 在稳态轮询下零托管分配。</summary>
    [Test]
    public void WaitForAllCoroutines_IsDone_Should_Allocate_Zero_Bytes_In_Steady_State()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        var handles = new CoroutineHandle[8];
        for (var i = 0; i < handles.Length; i++)
        {
            handles[i] = scheduler.Run(WaitDelay());
        }

        var wait = new WaitForAllCoroutines(scheduler, handles);
        Assert.That(wait.IsDone, Is.False);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 64; i++)
        {
            _ = wait.IsDone;
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, $"Expected zero steady-state allocation for WaitForAllCoroutines.IsDone, got {allocated} bytes.");

        static IEnumerator<IYieldInstruction> WaitDelay()
        {
            yield return new Delay(10.0);
        }
    }

    /// <summary>验证短生命周期嵌套协程批次反复启动与排空时槽位容量稳定不膨胀。</summary>
    [Test]
    public void Churn_ShortLivedNestedBatch_Should_Keep_Slot_Capacity_Bounded()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource(), initialCapacity: 128);
        for (var round = 0; round < 5; round++)
        {
            for (var i = 0; i < 32; i++)
            {
                scheduler.Run(ParentFlow());
            }

            while (scheduler.ActiveCoroutineCount > 0)
            {
                scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
            }
        }

        Assert.That(scheduler.AllocatedSlotCount, Is.LessThanOrEqualTo(64));

        static IEnumerator<IYieldInstruction> ParentFlow()
        {
            yield return new WaitForCoroutine(ChildFlow());
        }

        static IEnumerator<IYieldInstruction> ChildFlow()
        {
            yield return CoroutineYield.NextFrame;
        }
    }

    private sealed class NeverDoneInstruction : IYieldInstruction
    {
        public bool IsDone => false;

        public void Update(double deltaTime)
        {
        }
    }
}
