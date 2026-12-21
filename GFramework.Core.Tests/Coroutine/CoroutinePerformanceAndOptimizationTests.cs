// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine;
using GFramework.Core.Coroutine.Instructions;

namespace GFramework.Core.Tests.Coroutine;

/// <summary>
///     验证协程池化、侵入式队列、四时钟最小堆定时、懒索引、停泊等待与 <see cref="ValueTask" /> 帧等待的正确性契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class CoroutinePerformanceAndOptimizationTests
{
    /// <summary>验证 <see cref="CoroutineYield.NextFrame" /> 为可复用的无状态单例且在下一帧唤醒。</summary>
    [Test]
    public void CoroutineYield_NextFrame_Should_Be_Stateless_Singleton_And_Advance_Next_Tick()
    {
        var first = CoroutineYield.NextFrame;
        var second = CoroutineYield.NextFrame;
        Assert.That(first, Is.SameAs(second));
        Assert.That(first.IsDone, Is.True);

        var time = new FakeTimeSource();
        using var scheduler = new CoroutineScheduler(time);
        var ticks = 0;

        IEnumerator<IYieldInstruction> Flow()
        {
            ticks++;
            yield return CoroutineYield.NextFrame;
            ticks++;
            yield return CoroutineYield.NextFrame;
            ticks++;
        }

        var handle = scheduler.Run(Flow());
        Assert.That(ticks, Is.EqualTo(1));
        Assert.That(scheduler.IsCoroutineAlive(handle), Is.True);

        time.Advance(0.016);
        scheduler.Update();
        Assert.That(ticks, Is.EqualTo(2));

        time.Advance(0.016);
        scheduler.Update();
        Assert.That(ticks, Is.EqualTo(3));
        Assert.That(scheduler.IsCoroutineAlive(handle), Is.False);
    }

    /// <summary>验证旧代际句柄在槽位与对象被池化复用后不会误伤新协程。</summary>
    [Test]
    public void SlotPool_Should_Reuse_Slot_Without_Leaking_Old_Generation()
    {
        var time = new FakeTimeSource();
        using var scheduler = new CoroutineScheduler(time);

        static IEnumerator<IYieldInstruction> OneShot()
        {
            yield return CoroutineYield.NextFrame;
        }

        var first = scheduler.Run(OneShot(), tag: "old", group: "old-group");
        time.Advance(0.016);
        scheduler.Update();
        Assert.That(scheduler.IsCoroutineAlive(first), Is.False);
        Assert.That(scheduler.GetGroupCount("old-group"), Is.Zero);

        var second = scheduler.Run(OneShot(), tag: "new", group: "new-group");
        Assert.That(second, Is.Not.EqualTo(first));
        Assert.That(scheduler.AllocatedSlotCount, Is.EqualTo(1));
        Assert.That(scheduler.Kill(first), Is.False);
        Assert.That(scheduler.Pause(first), Is.False);
        Assert.That(scheduler.IsCoroutineAlive(second), Is.True);
        Assert.That(scheduler.GetGroupCount("old-group"), Is.Zero);
        Assert.That(scheduler.GetGroupCount("new-group"), Is.EqualTo(1));
        Assert.That(scheduler.KillByTag("old"), Is.Zero);
        Assert.That(scheduler.IsCoroutineAlive(second), Is.True);
    }

    /// <summary>验证最小堆定时等待在精确时刻唤醒，且 <c>Delay(0)</c> 仍保留一次让出边界。</summary>
    [Test]
    public void Delay_MinHeap_Should_Wake_On_Target_Time_And_Respect_Zero_Delay()
    {
        var time = new FakeTimeSource();
        using var scheduler = new CoroutineScheduler(time);
        var order = new List<string>();

        IEnumerator<IYieldInstruction> Timed(string name, double seconds)
        {
            yield return new Delay(seconds);
            order.Add(name);
        }

        scheduler.Run(Timed("late", 1.0));
        scheduler.Run(Timed("zero", 0.0));
        scheduler.Run(Timed("mid", 0.5));
        scheduler.Run(Timed("early", 0.25));

        Assert.That(order, Is.Empty);

        time.Advance(0.0);
        scheduler.Update();
        Assert.That(order, Is.EqualTo(["zero"]));

        time.Advance(0.25);
        scheduler.Update();
        Assert.That(order, Is.EqualTo(["zero", "early"]));

        time.Advance(0.25);
        scheduler.Update();
        Assert.That(order, Is.EqualTo(["zero", "early", "mid"]));

        time.Advance(0.4);
        scheduler.Update();
        Assert.That(order.Count, Is.EqualTo(3));

        time.Advance(0.1);
        scheduler.Update();
        Assert.That(order, Is.EqualTo(["zero", "early", "mid", "late"]));
        Assert.That(scheduler.ActiveCoroutineCount, Is.Zero);
    }

    /// <summary>验证对处于最小堆定时等待的协程执行暂停与恢复时能精确保存并延续剩余时间。</summary>
    [Test]
    public void Delay_MinHeap_Should_Suspend_And_Resume_Accurately_When_Paused_Directly()
    {
        var time = new FakeTimeSource();
        using var scheduler = new CoroutineScheduler(time);
        var completed = false;

        IEnumerator<IYieldInstruction> Flow()
        {
            yield return new Delay(1.0);
            completed = true;
        }

        var handle = scheduler.Run(Flow());

        time.Advance(0.25);
        scheduler.Update();
        Assert.That(completed, Is.False);

        Assert.That(scheduler.Pause(handle), Is.True);
        time.Advance(5.0);
        scheduler.Update();
        Assert.That(completed, Is.False);

        Assert.That(scheduler.Resume(handle), Is.True);
        time.Advance(0.5);
        scheduler.Update();
        Assert.That(completed, Is.False);

        time.Advance(0.25);
        scheduler.Update();
        Assert.That(completed, Is.True);
    }

    /// <summary>验证暂停父协程时会挂起子协程的最小堆定时器，恢复父协程时保留子协程自身的独立暂停状态。</summary>
    [Test]
    public void Delay_MinHeap_Should_Suspend_And_Resume_Accurately_When_Ancestor_Is_Paused()
    {
        var time = new FakeTimeSource();
        using var scheduler = new CoroutineScheduler(time);
        var childADone = false;
        var childBDone = false;
        CoroutineHandle childA = default;
        CoroutineHandle childB = default;

        IEnumerator<IYieldInstruction> Child(Action onDone)
        {
            yield return new Delay(1.0);
            onDone();
        }

        IEnumerator<IYieldInstruction> Parent(CoroutineContext context)
        {
            childA = context.RunChild(Child(() => childADone = true), cancellationToken: CancellationToken.None);
            childB = context.RunChild(Child(() => childBDone = true), cancellationToken: CancellationToken.None);
            yield return new Delay(10.0);
        }

        var parent = scheduler.Run(Parent);
        time.Advance(0.5);
        scheduler.Update();

        Assert.That(scheduler.Pause(childB), Is.True);
        Assert.That(scheduler.Pause(parent), Is.True);

        time.Advance(10.0);
        scheduler.Update();
        Assert.That(childADone, Is.False);
        Assert.That(childBDone, Is.False);

        Assert.That(scheduler.Resume(parent), Is.True);
        time.Advance(0.25);
        scheduler.Update();
        Assert.That(childADone, Is.False);
        Assert.That(childBDone, Is.False);

        time.Advance(0.25);
        scheduler.Update();
        Assert.That(childADone, Is.True);
        Assert.That(childBDone, Is.False);

        Assert.That(scheduler.Resume(childB), Is.True);
        time.Advance(0.5);
        scheduler.Update();
        Assert.That(childBDone, Is.True);
    }

    /// <summary>验证宿主暂停期间四时钟最小堆严格区分缩放/真实与忽略暂停语义。</summary>
    [Test]
    public void Delay_MinHeap_Should_Respect_IgnorePause_And_Realtime_Clocks_When_Host_Paused()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        var done = new HashSet<string>(StringComparer.Ordinal);

        IEnumerator<IYieldInstruction> ScaledWait(string name)
        {
            yield return new Delay(1.0);
            done.Add(name);
        }

        IEnumerator<IYieldInstruction> RealtimeWait(string name)
        {
            yield return new WaitForSecondsRealtime(1.0);
            done.Add(name);
        }

        scheduler.Run(ScaledWait("scaled-game"), ignorePause: false);
        scheduler.Run(ScaledWait("scaled-ui"), ignorePause: true);
        scheduler.Run(RealtimeWait("realtime-game"), ignorePause: false);
        scheduler.Run(RealtimeWait("realtime-ui"), ignorePause: true);
        scheduler.Run(ScaledWait("zero-game"), ignorePause: false);

        scheduler.Update(CoroutineExecutionStage.Update, deltaTime: 1.0, realtimeDeltaTime: 1.0, isPaused: true);
        Assert.That(done, Is.EquivalentTo(["scaled-ui", "realtime-ui"]));

        scheduler.Update(CoroutineExecutionStage.Update, deltaTime: 1.0, realtimeDeltaTime: 1.0, isPaused: false);
        Assert.That(done, Is.EquivalentTo(["scaled-ui", "realtime-ui", "scaled-game", "realtime-game", "zero-game"]));
    }

    /// <summary>验证停泊在 <see cref="WaitForCoroutine" /> 与 <see cref="JoinCoroutine" /> 上的等待者在目标终结后正常唤醒。</summary>
    [Test]
    public void WaitForCoroutine_And_JoinCoroutine_Should_Park_And_Wake_On_Target_Completion()
    {
        var time = new FakeTimeSource();
        using var scheduler = new CoroutineScheduler(time);
        var events = new List<string>();

        IEnumerator<IYieldInstruction> Target()
        {
            yield return new Delay(0.5);
            events.Add("target");
        }

        IEnumerator<IYieldInstruction> Joiner(CoroutineHandle target)
        {
            yield return scheduler.Join(target);
            events.Add("joiner");
        }

        IEnumerator<IYieldInstruction> NestedParent()
        {
            yield return new WaitForCoroutine(Target());
            events.Add("parent");
        }

        var targetHandle = scheduler.Run(Target());
        scheduler.Run(Joiner(targetHandle));
        scheduler.Run(NestedParent());

        time.Advance(0.25);
        scheduler.Update();
        Assert.That(events, Is.Empty);

        time.Advance(0.25);
        scheduler.Update();
        Assert.That(events.Count, Is.EqualTo(4));
        Assert.That(events, Does.Contain("joiner"));
        Assert.That(events, Does.Contain("parent"));
        Assert.That(scheduler.ActiveCoroutineCount, Is.Zero);
    }

    /// <summary>验证外部调用 <see cref="CoroutineScheduler.WaitForCoroutine" /> 替换停泊中的 <see cref="Delay" /> 时安全接管唤醒。</summary>
    [Test]
    public void External_WaitForCoroutine_Should_Replace_Parked_Delay_Safely()
    {
        var time = new FakeTimeSource();
        using var scheduler = new CoroutineScheduler(time);
        var waiterResumed = false;

        IEnumerator<IYieldInstruction> Blocker()
        {
            yield return new Delay(0.5);
        }

        IEnumerator<IYieldInstruction> Waiter()
        {
            yield return new Delay(10.0);
            waiterResumed = true;
        }

        var blocker = scheduler.Run(Blocker());
        var waiter = scheduler.Run(Waiter());

        scheduler.WaitForCoroutine(waiter, blocker);

        time.Advance(0.5);
        scheduler.Update();
        Assert.That(scheduler.IsCoroutineAlive(blocker), Is.False);
        Assert.That(waiterResumed, Is.True);
        Assert.That(scheduler.ActiveCoroutineCount, Is.Zero);
    }

    /// <summary>验证懒标签与分组索引与原全量扫描语义一致，并在任务终结后清理索引项。</summary>
    [Test]
    public void Tag_And_Group_Indexes_Should_Match_Exact_Parity_And_Clean_Up()
    {
        var time = new FakeTimeSource();
        using var scheduler = new CoroutineScheduler(time);

        static IEnumerator<IYieldInstruction> LongWait()
        {
            yield return new Delay(10.0);
        }

        var a = scheduler.Run(LongWait(), tag: "fx", group: "battle");
        var b = scheduler.Run(LongWait(), tag: "fx", group: "battle");
        var c = scheduler.Run(LongWait(), tag: "ui", group: "menu");

        Assert.That(scheduler.GetGroupCount("battle"), Is.EqualTo(2));
        Assert.That(scheduler.GetGroupCount("menu"), Is.EqualTo(1));
        Assert.That(scheduler.GetGroupCount("missing"), Is.Zero);
        Assert.That(scheduler.PauseGroup("battle"), Is.EqualTo(2));
        Assert.That(scheduler.ResumeGroup("battle"), Is.EqualTo(2));
        Assert.That(scheduler.KillByTag("fx"), Is.EqualTo(2));
        Assert.That(scheduler.IsCoroutineAlive(a), Is.False);
        Assert.That(scheduler.IsCoroutineAlive(b), Is.False);
        Assert.That(scheduler.IsCoroutineAlive(c), Is.True);
        Assert.That(scheduler.GetGroupCount("battle"), Is.Zero);
        Assert.That(scheduler.KillGroup("menu"), Is.EqualTo(1));
        Assert.That(scheduler.ActiveCoroutineCount, Is.Zero);
        Assert.That(scheduler.KillByTag("fx"), Is.Zero);
        Assert.That(scheduler.KillGroup("menu"), Is.Zero);
    }

    /// <summary>验证 <see cref="CoroutineScheduler.HasStageWork" /> 与 <see cref="CoroutineScheduler.CountCoroutines" /> 覆盖活跃、定时停泊及异步等待。</summary>
    [Test]
    public void HasStageWork_And_CountCoroutines_Should_Reflect_Active_Parked_And_Async_Work()
    {
        using var scheduler = new CoroutineScheduler(
            new FakeTimeSource(),
            supportedStages: [CoroutineExecutionStage.Update, CoroutineExecutionStage.FixedUpdate, CoroutineExecutionStage.Deferred]);

        Assert.That(scheduler.HasStageWork(CoroutineExecutionStage.Deferred), Is.False);
        Assert.That(scheduler.CountCoroutines(CoroutineExecutionStage.Update), Is.Zero);

        var ui = scheduler.Run(LongDelay(), stage: CoroutineExecutionStage.Update, ignorePause: true);
        var game = scheduler.Run(LongDelay(), stage: CoroutineExecutionStage.Update, ignorePause: false);

        Assert.That(scheduler.CountCoroutines(CoroutineExecutionStage.Update), Is.EqualTo(2));
        Assert.That(scheduler.CountCoroutines(CoroutineExecutionStage.Update, ignorePause: true), Is.EqualTo(1));
        Assert.That(scheduler.CountCoroutines(CoroutineExecutionStage.Update, ignorePause: false), Is.EqualTo(1));
        Assert.That(scheduler.HasStageWork(CoroutineExecutionStage.Update), Is.True);
        Assert.That(scheduler.HasStageWork(CoroutineExecutionStage.Deferred), Is.False);

        var deferredWait = scheduler.WaitNextFrameAsync(CoroutineExecutionStage.Deferred);
        Assert.That(scheduler.HasStageWork(CoroutineExecutionStage.Deferred), Is.True);
        Assert.That(scheduler.CountCoroutines(CoroutineExecutionStage.Deferred), Is.Zero);

        scheduler.Update(CoroutineExecutionStage.Deferred, 0.016, 0.016);
        Assert.That(deferredWait.IsCompletedSuccessfully, Is.True);
        Assert.That(scheduler.HasStageWork(CoroutineExecutionStage.Deferred), Is.False);

        scheduler.Kill(ui);
        scheduler.Kill(game);
        Assert.That(scheduler.HasStageWork(CoroutineExecutionStage.Update), Is.False);

        static IEnumerator<IYieldInstruction> LongDelay()
        {
            yield return new Delay(10.0);
        }
    }

    /// <summary>验证帧等待、延迟与谓词 <see cref="ValueTask" /> 等待器的完成语义。</summary>
    [Test]
    public async Task AsyncWaiters_Should_Complete_Across_Frames_Delays_And_Predicates()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        var ready = false;

        var nextFrame = scheduler.WaitNextFrameAsync();
        var threeFrames = scheduler.WaitFramesAsync(3);
        var zeroFrames = scheduler.WaitFramesAsync(0);
        var delay = scheduler.DelayAsync(0.5);
        var until = scheduler.WaitUntilAsync(() => ready);

        Assert.That(zeroFrames.IsCompletedSuccessfully, Is.True);
        Assert.That(nextFrame.IsCompleted, Is.False);
        Assert.That(threeFrames.IsCompleted, Is.False);
        Assert.That(delay.IsCompleted, Is.False);
        Assert.That(until.IsCompleted, Is.False);

        scheduler.Update(CoroutineExecutionStage.Update, 0.25, 0.25);
        Assert.That(nextFrame.IsCompletedSuccessfully, Is.True);
        await nextFrame;
        Assert.That(threeFrames.IsCompleted, Is.False);
        Assert.That(delay.IsCompleted, Is.False);
        Assert.That(until.IsCompleted, Is.False);

        ready = true;
        scheduler.Update(CoroutineExecutionStage.Update, 0.25, 0.25);
        Assert.That(delay.IsCompletedSuccessfully, Is.True);
        Assert.That(until.IsCompletedSuccessfully, Is.True);
        await delay;
        await until;
        Assert.That(threeFrames.IsCompleted, Is.False);

        scheduler.Update(CoroutineExecutionStage.Update, 0.25, 0.25);
        Assert.That(threeFrames.IsCompletedSuccessfully, Is.True);
        await threeFrames;
    }

    /// <summary>验证异步等待器支持跨线程取消与调度器释放取消。</summary>
    [Test]
    public void AsyncWaiters_Should_Cancel_On_Token_And_Scheduler_Dispose()
    {
        using var cts = new CancellationTokenSource();
        var scheduler = new CoroutineScheduler(new FakeTimeSource());

        var preCancelled = scheduler.WaitNextFrameAsync(cancellationToken: new CancellationToken(canceled: true));
        Assert.That(preCancelled.IsCanceled, Is.True);

        var frameWait = scheduler.WaitNextFrameAsync(cancellationToken: cts.Token);
        var delayWait = scheduler.DelayAsync(5.0, cancellationToken: cts.Token);
        var disposedWait = scheduler.WaitFramesAsync(10, cancellationToken: CancellationToken.None);

        cts.Cancel();
        scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016, isPaused: true);

        Assert.That(frameWait.IsCanceled, Is.True);
        Assert.That(delayWait.IsCanceled, Is.True);
        Assert.Throws<OperationCanceledException>(() => frameWait.GetAwaiter().GetResult());
        Assert.Throws<OperationCanceledException>(() => delayWait.GetAwaiter().GetResult());

        scheduler.Dispose();
        Assert.That(disposedWait.IsCanceled, Is.True);
        Assert.Throws<OperationCanceledException>(() => disposedWait.GetAwaiter().GetResult());
    }

    /// <summary>验证异步等待器正确遵循宿主暂停、<c>ignorePause</c> 与 <c>realtime</c> 时钟语义。</summary>
    [Test]
    public async Task AsyncWaiters_Should_Respect_Pause_IgnorePause_And_Realtime_Clocks()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());

        var gameFrame = scheduler.WaitNextFrameAsync(ignorePause: false);
        var uiFrame = scheduler.WaitNextFrameAsync(ignorePause: true);
        var gameDelay = scheduler.DelayAsync(1.0, ignorePause: false, realtime: false);
        var uiRealtime = scheduler.DelayAsync(1.0, ignorePause: true, realtime: true);

        scheduler.Update(CoroutineExecutionStage.Update, deltaTime: 0.0, realtimeDeltaTime: 1.0, isPaused: true);
        Assert.That(uiFrame.IsCompletedSuccessfully, Is.True);
        Assert.That(uiRealtime.IsCompletedSuccessfully, Is.True);
        Assert.That(gameFrame.IsCompleted, Is.False);
        Assert.That(gameDelay.IsCompleted, Is.False);
        await uiFrame;
        await uiRealtime;

        scheduler.Update(CoroutineExecutionStage.Update, deltaTime: 1.0, realtimeDeltaTime: 0.0, isPaused: false);
        Assert.That(gameFrame.IsCompletedSuccessfully, Is.True);
        Assert.That(gameDelay.IsCompletedSuccessfully, Is.True);
        await gameFrame;
        await gameDelay;
    }

    /// <summary>验证异步帧等待 API 的非法参数校验。</summary>
    [Test]
    [SuppressMessage("Reliability", "CA2012:Use ValueTasks correctly",
        Justification = "Assertions verify synchronous argument/stage validation before any pooled waiter is created.")]
    public void AsyncWaiters_Should_Validate_Arguments()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = scheduler.WaitFramesAsync(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = scheduler.DelayAsync(double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = scheduler.DelayAsync(double.PositiveInfinity));
        Assert.Throws<ArgumentNullException>(() => _ = scheduler.WaitUntilAsync(null!));
        Assert.Throws<InvalidOperationException>(() => _ = scheduler.WaitNextFrameAsync(CoroutineExecutionStage.FixedUpdate));
    }

    /// <summary>验证循环让出立即完成子协程的父协程每帧仅推进一次，不会在单次 Update 中陷入死循环或 OOM。</summary>
    [Test]
    public void InfiniteLoop_WaitForCoroutine_EmptyChild_Should_Advance_Once_Per_Tick()
    {
        var time = new FakeTimeSource();
        using var scheduler = new CoroutineScheduler(time);
        var iterations = 0;

        IEnumerator<IYieldInstruction> Parent()
        {
            while (true)
            {
                iterations++;
                yield return new WaitForCoroutine(EmptyChild());
            }
        }

        static IEnumerator<IYieldInstruction> EmptyChild()
        {
            yield break;
        }

        var handle = scheduler.Run(Parent());
        Assert.That(iterations, Is.EqualTo(1));

        for (var tick = 2; tick <= 5; tick++)
        {
            time.Advance(0.016);
            scheduler.Update();
            Assert.That(iterations, Is.EqualTo(tick));
            Assert.That(scheduler.IsCoroutineAlive(handle), Is.True);
        }

        Assert.That(scheduler.Kill(handle), Is.True);
        Assert.That(scheduler.ActiveCoroutineCount, Is.Zero);
    }

    /// <summary>验证在 Pending 状态或使用过期令牌调用 <see cref="ValueTask" /> 结果读取会抛出异常且不破坏池化等待器。</summary>
    [Test]
    [SuppressMessage("Reliability", "CA2012:Use ValueTasks correctly",
        Justification = "Intentionally invokes GetResult while Pending and with a stale token to verify pool-corruption guards.")]
    public void PooledFrameValueTaskSource_StaleToken_And_PendingGetResult_Should_Throw_Without_Corrupting_Pool()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());

        var first = scheduler.WaitNextFrameAsync();
        // 在仍为 Pending 时错误读取结果，不得重置或回收正在等待的实例。
        Assert.Throws<InvalidOperationException>(() => first.GetAwaiter().GetResult());

        scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        Assert.That(first.IsCompletedSuccessfully, Is.True);
        first.GetAwaiter().GetResult();

        // 已消费并回池后再次读取旧 ValueTask，不得再次入池或损坏新借出的等待器。
        var second = scheduler.WaitNextFrameAsync();
        Assert.Throws<InvalidOperationException>(() => first.GetAwaiter().GetResult());
        Assert.That(second.IsCompleted, Is.False);

        scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        Assert.That(second.IsCompletedSuccessfully, Is.True);
        second.GetAwaiter().GetResult();
    }

    /// <summary>验证在当前阶段 Update 推进期间注册的异步帧/零延迟等待必须等到后续帧才完成。</summary>
    [Test]
    public async Task WaitNextFrameAsync_Created_During_Update_Should_Wait_For_Next_Tick()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        ValueTask nextFrame = default;
        ValueTask twoFrames = default;
        ValueTask zeroDelay = default;
        var registered = false;

        IEnumerator<IYieldInstruction> Enroller()
        {
            yield return CoroutineYield.NextFrame;
            registered = true;
            nextFrame = scheduler.WaitNextFrameAsync();
            twoFrames = scheduler.WaitFramesAsync(2);
            zeroDelay = scheduler.DelayAsync(0.0);
        }

        scheduler.Run(Enroller());

        scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        Assert.That(registered, Is.True);
        Assert.That(nextFrame.IsCompleted, Is.False);
        Assert.That(twoFrames.IsCompleted, Is.False);
        Assert.That(zeroDelay.IsCompleted, Is.False);

        scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        Assert.That(nextFrame.IsCompletedSuccessfully, Is.True);
        Assert.That(zeroDelay.IsCompletedSuccessfully, Is.True);
        Assert.That(twoFrames.IsCompleted, Is.False);
        await nextFrame;
        await zeroDelay;

        scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        Assert.That(twoFrames.IsCompletedSuccessfully, Is.True);
        await twoFrames;
    }

    /// <summary>验证外部 <see cref="CoroutineScheduler.WaitForCoroutine" /> 清理旧等待时发生杀掉并复用槽位再抛异常，不得污染新协程。</summary>
    [Test]
    public void WaitForCoroutine_CustomWaitDispose_KillAndReplace_Then_Throw_Should_Not_Fault_Replacement()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        CoroutineHandle original = default;
        CoroutineHandle replacement = default;
        CoroutineHandle target = default;

        var customWait = new KillingThrowingWait(() =>
        {
            scheduler.Kill(original);
            replacement = scheduler.Run(LongDelay());
            throw new InvalidOperationException("cleanup boom");
        });

        IEnumerator<IYieldInstruction> OriginalFlow()
        {
            yield return customWait;
        }

        static IEnumerator<IYieldInstruction> LongDelay()
        {
            yield return new Delay(10.0);
        }

        original = scheduler.Run(OriginalFlow());
        target = scheduler.Run(LongDelay());

        Assert.Throws<InvalidOperationException>(() => scheduler.WaitForCoroutine(original, target));
        Assert.That(scheduler.IsCoroutineAlive(original), Is.False);
        Assert.That(replacement.IsValid, Is.True);
        Assert.That(scheduler.IsCoroutineAlive(replacement), Is.True);
        Assert.That(scheduler.TryGetResult(replacement, out _), Is.False);
    }

    /// <summary>验证 <c>Delay(double.NaN)</c> 仅使自身故障而不会堵塞同堆中的其他有限定时协程。</summary>
    [Test]
    public void Delay_NaN_Should_Fault_Offending_Coroutine_Without_Blocking_Finite_Timers()
    {
        var time = new FakeTimeSource();
        using var scheduler = new CoroutineScheduler(time);
        var finiteCompleted = false;

        static IEnumerator<IYieldInstruction> NaNFlow()
        {
            yield return new Delay(double.NaN);
        }

        IEnumerator<IYieldInstruction> FiniteFlow()
        {
            yield return new Delay(0.5);
            finiteCompleted = true;
        }

        var bad = scheduler.Run(NaNFlow());
        var good = scheduler.Run(FiniteFlow());

        Assert.That(scheduler.TryGetCompletionStatus(bad, out var badStatus), Is.True);
        Assert.That(badStatus, Is.EqualTo(CoroutineCompletionStatus.Faulted));
        Assert.That(scheduler.IsCoroutineAlive(good), Is.True);

        time.Advance(0.5);
        scheduler.Update();
        Assert.That(finiteCompleted, Is.True);
        Assert.That(scheduler.IsCoroutineAlive(good), Is.False);
    }

    /// <summary>验证大量取消或挂起定时协程后最小堆能正常压缩清理，且剩余定时器仍准时触发。</summary>
    [Test]
    public void TimerHeap_Should_Compact_Stale_Entries_When_Many_Timers_Are_Cancelled()
    {
        var time = new FakeTimeSource();
        using var scheduler = new CoroutineScheduler(time);
        var survivorWoken = 0;

        IEnumerator<IYieldInstruction> ShortSurvivor()
        {
            yield return new Delay(0.5);
            survivorWoken++;
        }

        IEnumerator<IYieldInstruction> LongCancelled()
        {
            yield return new Delay(100.0);
        }

        var toCancel = new List<CoroutineHandle>(195);
        for (var i = 0; i < 195; i++)
        {
            toCancel.Add(scheduler.Run(LongCancelled()));
        }

        for (var i = 0; i < 5; i++)
        {
            scheduler.Run(ShortSurvivor());
        }

        foreach (var handle in toCancel)
        {
            Assert.That(scheduler.Kill(handle), Is.True);
        }

        time.Advance(0.5);
        scheduler.Update();
        Assert.That(survivorWoken, Is.EqualTo(5));
        Assert.That(scheduler.ActiveCoroutineCount, Is.Zero);
        Assert.That(scheduler.HasStageWork(CoroutineExecutionStage.Update), Is.False);
    }

    private sealed class KillingThrowingWait(Action onDispose) : IYieldInstruction, IDisposable
    {
        public bool IsDone => false;

        public void Update(double deltaTime)
        {
        }

        public void Dispose() => onDispose();
    }
}
