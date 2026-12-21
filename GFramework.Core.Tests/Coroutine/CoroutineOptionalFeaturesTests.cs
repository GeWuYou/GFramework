// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Coroutine;
using GFramework.Core.Coroutine.Instructions;

namespace GFramework.Core.Tests.Coroutine;

/// <summary>
///     覆盖 <see cref="WaitForSecondsScaled" /> 最小堆停泊、<see cref="WaitForEvent{TEvent}" /> 推模式唤醒、
///     分组时间倍率、结构化 <c>WhenAny</c>/<c>WithTimeout</c>/<c>TryWithTimeout</c> 与 <see cref="CoroutineYield" /> 单例契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class CoroutineOptionalFeaturesTests
{
    /// <summary>验证 <see cref="WaitForSecondsScaled" /> 接入四时钟最小堆后按精确时刻唤醒并支持暂停恢复。</summary>
    [Test]
    public void WaitForSecondsScaled_Should_Park_In_MinHeap_And_Preserve_Remaining_Across_Pause()
    {
        var time = new FakeTimeSource();
        using var scheduler = new CoroutineScheduler(time);
        var done = false;

        IEnumerator<IYieldInstruction> Flow()
        {
            yield return new WaitForSecondsScaled(1.0);
            done = true;
        }

        var handle = scheduler.Run(Flow());

        time.Advance(0.4);
        scheduler.Update();
        Assert.That(done, Is.False);

        Assert.That(scheduler.Pause(handle), Is.True);
        time.Advance(5.0);
        scheduler.Update();
        Assert.That(done, Is.False);

        Assert.That(scheduler.Resume(handle), Is.True);
        time.Advance(0.5);
        scheduler.Update();
        Assert.That(done, Is.False);

        time.Advance(0.1);
        scheduler.Update();
        Assert.That(done, Is.True);
        Assert.That(scheduler.ActiveCoroutineCount, Is.Zero);
    }

    /// <summary>验证 <see cref="WaitForSecondsScaled" /> 传入 <see cref="double.NaN" /> 时仅使自身故障。</summary>
    [Test]
    public void WaitForSecondsScaled_NaN_Should_Fault_Without_Blocking_Other_Timers()
    {
        var time = new FakeTimeSource();
        using var scheduler = new CoroutineScheduler(time);
        var goodDone = false;

        static IEnumerator<IYieldInstruction> BadFlow()
        {
            yield return new WaitForSecondsScaled(double.NaN);
        }

        IEnumerator<IYieldInstruction> GoodFlow()
        {
            yield return new WaitForSecondsScaled(0.2);
            goodDone = true;
        }

        var bad = scheduler.Run(BadFlow());
        scheduler.Run(GoodFlow());

        Assert.That(scheduler.TryGetCompletionStatus(bad, out var badStatus), Is.True);
        Assert.That(badStatus, Is.EqualTo(CoroutineCompletionStatus.Faulted));

        time.Advance(0.2);
        scheduler.Update();
        Assert.That(goodDone, Is.True);
    }

    /// <summary>验证 <see cref="WaitForEvent{TEvent}" /> 推模式停泊在未触发时不占活跃队列，跨线程触发后唤醒且不吞掉 Deferred 阶段工作。</summary>
    [Test]
    public void WaitForEvent_Should_Park_Out_Of_Active_Queue_And_Wake_On_Deferred_Stage()
    {
        var bus = new ManualEventBus();
        using var scheduler = new CoroutineScheduler(
            new FakeTimeSource(),
            supportedStages: [CoroutineExecutionStage.Update, CoroutineExecutionStage.Deferred]);
        string? received = null;

        IEnumerator<IYieldInstruction> Flow()
        {
            yield return CoroutineYield.SwitchToDeferred;
            var wait = new WaitForEvent<string>(bus);
            yield return wait;
            received = wait.EventData;
        }

        var handle = scheduler.Run(Flow());
        scheduler.Update(CoroutineExecutionStage.Deferred, 0.016, 0.016);
        Assert.That(scheduler.IsCoroutineAlive(handle), Is.True);
        Assert.That(scheduler.HasStageWork(CoroutineExecutionStage.Deferred), Is.False);
        Assert.That(received, Is.Null);

        // 在后台线程触发事件，同时保持调度器 Dispose 仍在驱动线程执行。
        Task.Run(() => bus.Publish("hello")).GetAwaiter().GetResult();
        Assert.That(scheduler.HasStageWork(CoroutineExecutionStage.Deferred), Is.True);

        scheduler.Update(CoroutineExecutionStage.Deferred, 0.016, 0.016);
        Assert.That(received, Is.EqualTo("hello"));
        Assert.That(scheduler.IsCoroutineAlive(handle), Is.False);
        Assert.That(bus.SubscriberCount, Is.Zero);
    }

    /// <summary>验证事件在协程暂停期间触发不会丢失唤醒，恢复后立即完成。</summary>
    [Test]
    public void WaitForEvent_Triggered_While_Paused_Should_Not_Lose_Wake()
    {
        var bus = new ManualEventBus();
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        var received = 0;

        IEnumerator<IYieldInstruction> Flow()
        {
            var wait = new WaitForEvent<int>(bus);
            yield return wait;
            received = wait.EventData;
        }

        var handle = scheduler.Run(Flow());
        Assert.That(scheduler.Pause(handle), Is.True);

        bus.Publish(42);
        scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        Assert.That(received, Is.Zero);
        Assert.That(scheduler.IsCoroutineAlive(handle), Is.True);

        Assert.That(scheduler.Resume(handle), Is.True);
        scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        Assert.That(received, Is.EqualTo(42));
        Assert.That(scheduler.IsCoroutineAlive(handle), Is.False);
    }

    /// <summary>验证在挂载前已完成或已释放的 <see cref="WaitForEvent{TEvent}" /> 仍留在活跃队列并按原语义收尾。</summary>
    [Test]
    public void WaitForEvent_AlreadyTriggered_Should_Complete_Next_Tick_Without_Parking()
    {
        var bus = new ManualEventBus();
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        var wait = new WaitForEvent<int>(bus);
        bus.Publish(99);
        var received = 0;

        IEnumerator<IYieldInstruction> Flow()
        {
            yield return wait;
            received = wait.EventData;
        }

        scheduler.Run(Flow());
        Assert.That(scheduler.HasStageWork(CoroutineExecutionStage.Update), Is.True);

        scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        Assert.That(received, Is.EqualTo(99));
        Assert.That(scheduler.ActiveCoroutineCount, Is.Zero);
    }

    /// <summary>验证 <see cref="WaitForEventWithTimeout{TEvent}" /> 未实现推模式停泊，仍按帧推进并正常触发超时。</summary>
    [Test]
    public void WaitForEventWithTimeout_Should_Still_Time_Out_Normally()
    {
        var bus = new ManualEventBus();
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        var timedOut = false;

        IEnumerator<IYieldInstruction> Flow()
        {
            var wait = new WaitForEventWithTimeout<int>(new WaitForEvent<int>(bus), 0.1f);
            yield return wait;
            timedOut = wait.IsTimeout;
        }

        scheduler.Run(Flow());
        scheduler.Update(CoroutineExecutionStage.Update, 0.05, 0.05);
        Assert.That(timedOut, Is.False);

        scheduler.Update(CoroutineExecutionStage.Update, 0.06, 0.06);
        Assert.That(timedOut, Is.True);
        Assert.That(bus.SubscriberCount, Is.Zero);
    }

    /// <summary>验证分组时间倍率的参数校验、冻结/倍速推进、实时豁免及 <c>1.0 ↔ != 1.0</c> 动态切换。</summary>
    [Test]
    public void GroupTimeScale_Should_Validate_Scale_Dynamically_And_Exempt_Realtime()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => scheduler.SetGroupTimeScale(null!, 1.0));
            Assert.Throws<ArgumentNullException>(() => scheduler.GetGroupTimeScale(null!));
            Assert.Throws<ArgumentNullException>(() => scheduler.ResetGroupTimeScale(null!));
            Assert.Throws<ArgumentOutOfRangeException>(() => scheduler.SetGroupTimeScale("g", -0.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => scheduler.SetGroupTimeScale("g", double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => scheduler.SetGroupTimeScale("g", double.PositiveInfinity));
            Assert.That(scheduler.GetGroupTimeScale("g"), Is.EqualTo(1.0));
        });

        var scaledDone = false;
        var waitScaledDone = false;
        var realtimeDone = false;
        var otherDone = false;

        scheduler.Run(WaitDelay(1.0, () => scaledDone = true), group: "slow");
        scheduler.Run(WaitScaled(1.0, () => waitScaledDone = true), group: "slow");
        scheduler.Run(WaitRealtime(0.5, () => realtimeDone = true), group: "slow");
        scheduler.Run(WaitDelay(1.0, () => otherDone = true), group: "normal");

        // 从 1.0 推进 0.2 秒后切换到 0.5 倍速（剩余 0.8 秒）。
        scheduler.Update(CoroutineExecutionStage.Update, 0.2, 0.2);
        scheduler.SetGroupTimeScale("slow", 0.5);
        Assert.That(scheduler.GetGroupTimeScale("slow"), Is.EqualTo(0.5));

        // 推进 0.8 秒：normal 完成，slow 的 realtime 完成，slow 的 scaled 仅推进 0.4 秒（仍剩 0.4 秒）。
        scheduler.Update(CoroutineExecutionStage.Update, 0.8, 0.8);
        Assert.Multiple(() =>
        {
            Assert.That(otherDone, Is.True);
            Assert.That(realtimeDone, Is.True);
            Assert.That(scaledDone, Is.False);
            Assert.That(waitScaledDone, Is.False);
        });

        // 切到 0.0 冻结 10 秒。
        scheduler.SetGroupTimeScale("slow", 0.0);
        scheduler.Update(CoroutineExecutionStage.Update, 10.0, 10.0);
        Assert.That(scaledDone, Is.False);
        Assert.That(waitScaledDone, Is.False);

        // 重置回 1.0 重新入堆：再推进 0.39 秒仍未完成，再推进 0.02 秒准时完成。
        scheduler.ResetGroupTimeScale("slow");
        Assert.That(scheduler.GetGroupTimeScale("slow"), Is.EqualTo(1.0));
        scheduler.Update(CoroutineExecutionStage.Update, 0.39, 0.39);
        Assert.That(scaledDone, Is.False);
        Assert.That(waitScaledDone, Is.False);

        scheduler.Update(CoroutineExecutionStage.Update, 0.02, 0.02);
        Assert.That(scaledDone, Is.True);
        Assert.That(waitScaledDone, Is.True);
        Assert.That(scheduler.ActiveCoroutineCount, Is.Zero);
    }

    /// <summary>验证在暂停态切换分组时间倍率仍保留精确剩余时间。</summary>
    [Test]
    public void GroupTimeScale_Should_Preserve_Remaining_When_Toggled_While_Paused()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        var done = false;
        var handle = scheduler.Run(WaitDelay(1.0, () => done = true), group: "p");

        scheduler.Update(CoroutineExecutionStage.Update, 0.3, 0.3);
        Assert.That(scheduler.Pause(handle), Is.True);

        scheduler.SetGroupTimeScale("p", 2.0);
        scheduler.Update(CoroutineExecutionStage.Update, 5.0, 5.0);
        Assert.That(done, Is.False);

        Assert.That(scheduler.Resume(handle), Is.True);
        scheduler.Update(CoroutineExecutionStage.Update, 0.3, 0.3);
        Assert.That(done, Is.False);

        scheduler.Update(CoroutineExecutionStage.Update, 0.1, 0.1);
        Assert.That(done, Is.True);
    }

    /// <summary>验证 <see cref="WaitForAnyCoroutine" /> 的参数校验以及首个完成索引与句柄记录。</summary>
    [Test]
    public void WaitForAnyCoroutine_Should_Validate_And_Expose_Winner()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => _ = new WaitForAnyCoroutine(null!, [default]));
            Assert.Throws<ArgumentNullException>(() => _ = new WaitForAnyCoroutine(scheduler, null!));
            Assert.Throws<ArgumentException>(() => _ = new WaitForAnyCoroutine(scheduler, []));
        });

        var slow = scheduler.Run(WaitDelay(5.0, static () => { }));
        var fast = scheduler.Run(WaitDelay(0.1, static () => { }));
        var wait = new WaitForAnyCoroutine(scheduler, [slow, fast]);

        Assert.That(wait.IsDone, Is.False);
        Assert.That(wait.CompletedIndex, Is.EqualTo(-1));

        scheduler.Update(CoroutineExecutionStage.Update, 0.1, 0.1);
        Assert.That(wait.IsDone, Is.True);
        Assert.That(wait.CompletedIndex, Is.EqualTo(1));
        Assert.That(wait.CompletedHandle, Is.EqualTo(fast));
    }

    /// <summary>验证 <see cref="CoroutineContext.WhenAny(IEnumerator{IYieldInstruction}[])" /> 在胜者完成后取消败者并支持同步胜出与未启动释放。</summary>
    [Test]
    public void WhenAny_Should_Cancel_Losers_Handle_Sync_Win_And_Dispose_Unstarted()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        var loserDisposed = false;
        var winnerDone = false;

        var parent = scheduler.Run(ctx =>
        {
            Assert.Throws<ArgumentNullException>(() => ctx.WhenAny((IEnumerable<IEnumerator<IYieldInstruction>>)null!));
            Assert.Throws<ArgumentNullException>(() => ctx.WhenAny((IEnumerator<IYieldInstruction>[])null!));
            Assert.Throws<ArgumentException>(() => ctx.WhenAny());
            Assert.Throws<ArgumentNullException>(() => ctx.WhenAny((IEnumerator<IYieldInstruction>[])null!));
            Assert.Throws<ArgumentException>(() => ctx.WhenAny([null!]));

            // 未推进直接 Dispose 也必须释放所有传入枚举器。
            var unstarted = new TrackingEnumerator();
            ctx.WhenAny(unstarted).Dispose();
            Assert.That(unstarted.Disposed, Is.True);

            return ctx.WhenAny(
                LongWaitWithFinally(() => loserDisposed = true),
                WaitDelay(0.1, () => winnerDone = true));
        });

        scheduler.Update(CoroutineExecutionStage.Update, 0.1, 0.1);
        Assert.That(winnerDone, Is.True);
        // 轮询型 WaitForAnyCoroutine 在胜者于同一帧稍后完成时，于下一拍观察到终态并取消败者。
        scheduler.Update(CoroutineExecutionStage.Update, 0.0, 0.0);
        Assert.That(loserDisposed, Is.True);
        Assert.That(scheduler.TryGetCompletionStatus(parent, out var status), Is.True);
        Assert.That(status, Is.EqualTo(CoroutineCompletionStatus.Completed));

        // 预热即完成的子协程在下一拍立即胜出，并取消仍存活的败者。
        var startedLoserDisposed = false;
        var immediateChild = new TrackingEnumerator();
        var syncParent = scheduler.Run(ctx => ctx.WhenAny(
            LongWaitWithFinally(() => startedLoserDisposed = true),
            ImmediateComplete(),
            immediateChild));

        scheduler.Update(CoroutineExecutionStage.Update, 0.0, 0.0);
        Assert.That(startedLoserDisposed, Is.True);
        Assert.That(immediateChild.Disposed, Is.True);
        Assert.That(scheduler.TryGetCompletionStatus(syncParent, out var syncStatus), Is.True);
        Assert.That(syncStatus, Is.EqualTo(CoroutineCompletionStatus.Completed));
    }

    /// <summary>验证 <see cref="CoroutineContext.WhenAny(IEnumerator{IYieldInstruction}[])" /> 传播胜者故障与取消。</summary>
    [Test]
    public void WhenAny_Should_Propagate_Winner_Fault_And_Cancellation()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        var loserDisposed = false;

        var faultParent = scheduler.Run(ctx => ctx.WhenAny(
            LongWaitWithFinally(() => loserDisposed = true),
            FaultAfter(0.1)));

        scheduler.Update(CoroutineExecutionStage.Update, 0.1, 0.1);
        scheduler.Update(CoroutineExecutionStage.Update, 0.0, 0.0);
        Assert.That(loserDisposed, Is.True);
        Assert.That(scheduler.TryGetResult(faultParent, out var faultResult), Is.True);
        Assert.That(faultResult.Status, Is.EqualTo(CoroutineCompletionStatus.Faulted));
        Assert.That(faultResult.Exception, Is.InstanceOf<InvalidOperationException>());
    }

    /// <summary>验证 <see cref="CoroutineContext.WithTimeout" /> 与 <see cref="CoroutineContext.TryWithTimeout" /> 契约。</summary>
    [Test]
    public void WithTimeout_And_TryWithTimeout_Should_Cover_Success_Timeout_Sync_And_Realtime()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());

        var unstarted = new TrackingEnumerator();
        scheduler.Run(ctx =>
        {
            Assert.Throws<ArgumentNullException>(() => ctx.WithTimeout(null!, 1.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ctx.WithTimeout(ImmediateComplete(), -1.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ctx.WithTimeout(ImmediateComplete(), double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => ctx.TryWithTimeout(ImmediateComplete(), double.PositiveInfinity));
            ctx.WithTimeout(unstarted, 1.0).Dispose();
            return ImmediateComplete();
        });
        Assert.That(unstarted.Disposed, Is.True);

        // 1. 预热即完成的目标优先于超时（即使 timeoutSeconds = 0）。
        var syncParent = scheduler.Run(ctx => ctx.WithTimeout(ImmediateComplete(), 0.0));
        scheduler.Update(CoroutineExecutionStage.Update, 0.0, 0.0);
        Assert.That(scheduler.TryGetCompletionStatus(syncParent, out var syncStatus), Is.True);
        Assert.That(syncStatus, Is.EqualTo(CoroutineCompletionStatus.Completed));

        // 2. WithTimeout 超时：取消目标并抛出 TimeoutException。
        var targetDisposed = false;
        var timeoutParent = scheduler.Run(ctx => ctx.WithTimeout(LongWaitWithFinally(() => targetDisposed = true), 0.2));
        scheduler.Update(CoroutineExecutionStage.Update, 0.2, 0.2);
        scheduler.Update(CoroutineExecutionStage.Update, 0.0, 0.0);
        Assert.That(targetDisposed, Is.True);
        Assert.That(scheduler.TryGetResult(timeoutParent, out var timeoutResult), Is.True);
        Assert.That(timeoutResult.Status, Is.EqualTo(CoroutineCompletionStatus.Faulted));
        Assert.That(timeoutResult.Exception, Is.InstanceOf<TimeoutException>());

        // 3. TryWithTimeout 超时（realtime: true）：缩放时间为 0 仍超时，触发回调且父流程正常完成。
        var tryDisposed = false;
        var callbackInvoked = false;
        var tryParent = scheduler.Run(ctx => ctx.TryWithTimeout(
            LongWaitWithFinally(() => tryDisposed = true),
            0.2,
            onTimeout: () => callbackInvoked = true,
            realtime: true));
        scheduler.Update(CoroutineExecutionStage.Update, deltaTime: 0.0, realtimeDeltaTime: 0.2);
        scheduler.Update(CoroutineExecutionStage.Update, deltaTime: 0.0, realtimeDeltaTime: 0.0);
        Assert.That(tryDisposed, Is.True);
        Assert.That(callbackInvoked, Is.True);
        Assert.That(scheduler.TryGetCompletionStatus(tryParent, out var tryStatus), Is.True);
        Assert.That(tryStatus, Is.EqualTo(CoroutineCompletionStatus.Completed));
    }

    /// <summary>验证 <see cref="CoroutineYield" /> 阶段切换单例返回同一实例并拒绝非法阶段。</summary>
    [Test]
    public void CoroutineYield_SwitchTo_Singletons_Should_Be_Cached_And_Functional()
    {
        Assert.Multiple(() =>
        {
            Assert.That(CoroutineYield.SwitchTo(CoroutineExecutionStage.Update), Is.SameAs(CoroutineYield.SwitchToUpdate));
            Assert.That(CoroutineYield.SwitchTo(CoroutineExecutionStage.FixedUpdate), Is.SameAs(CoroutineYield.SwitchToFixedUpdate));
            Assert.That(CoroutineYield.SwitchTo(CoroutineExecutionStage.Deferred), Is.SameAs(CoroutineYield.SwitchToDeferred));
            Assert.Throws<ArgumentOutOfRangeException>(() => CoroutineYield.SwitchTo((CoroutineExecutionStage)99));
        });

        using var scheduler = new CoroutineScheduler(
            new FakeTimeSource(),
            supportedStages: [CoroutineExecutionStage.Update, CoroutineExecutionStage.FixedUpdate, CoroutineExecutionStage.Deferred]);
        var trace = new List<string>();

        IEnumerator<IYieldInstruction> Flow()
        {
            yield return CoroutineYield.SwitchToFixedUpdate;
            trace.Add("fixed");
            yield return CoroutineYield.SwitchToDeferred;
            trace.Add("deferred");
            yield return CoroutineYield.SwitchToUpdate;
            trace.Add("update");
        }

        scheduler.Run(Flow());
        scheduler.Update(CoroutineExecutionStage.FixedUpdate, 0.016, 0.016);
        scheduler.Update(CoroutineExecutionStage.Deferred, 0.016, 0.016);
        scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        Assert.That(trace, Is.EqualTo(["fixed", "deferred", "update"]));
    }

    private static IEnumerator<IYieldInstruction> ImmediateComplete()
    {
        yield break;
    }

    private static IEnumerator<IYieldInstruction> WaitDelay(double seconds, Action onDone)
    {
        yield return new Delay(seconds);
        onDone();
    }

    private static IEnumerator<IYieldInstruction> WaitScaled(double seconds, Action onDone)
    {
        yield return new WaitForSecondsScaled(seconds);
        onDone();
    }

    private static IEnumerator<IYieldInstruction> WaitRealtime(double seconds, Action onDone)
    {
        yield return new WaitForSecondsRealtime(seconds);
        onDone();
    }

    private static IEnumerator<IYieldInstruction> LongWaitWithFinally(Action onDispose)
    {
        try
        {
            yield return new Delay(100.0);
        }
        finally
        {
            onDispose();
        }
    }

    private static IEnumerator<IYieldInstruction> FaultAfter(double seconds)
    {
        yield return new Delay(seconds);
        throw new InvalidOperationException("race winner fault");
    }

    private sealed class TrackingEnumerator : IEnumerator<IYieldInstruction>
    {
        public bool Disposed
        {
            get; private set;
        }

        public IYieldInstruction Current => null!;

        object IEnumerator.Current => Current;

        public bool MoveNext() => false;

        public void Reset()
        {
        }

        public void Dispose() => Disposed = true;
    }

    private sealed class ManualEventBus : IEventBus
    {
#if NET9_0_OR_GREATER
        private readonly Lock _sync = new();
#else
        private readonly object _sync = new();
#endif
        private readonly List<Delegate> _handlers = [];

        public int SubscriberCount
        {
            get
            {
                lock (_sync)
                {
                    return _handlers.Count;
                }
            }
        }

        public void Publish<T>(T value, EventPropagation propagation = EventPropagation.All)
        {
            Delegate[] snapshot;
            lock (_sync)
            {
                snapshot = [.. _handlers];
            }

            foreach (var handler in snapshot)
            {
                if (handler is Action<T> typed)
                {
                    typed(value);
                }
            }
        }

        public IDisposable Subscribe<T>(Action<T> handler, int priority = 0)
        {
            lock (_sync)
            {
                _handlers.Add(handler);
            }

            return new Unregister(() =>
            {
                lock (_sync)
                {
                    _handlers.Remove(handler);
                }
            });
        }

        public IDisposable SubscribeWithContext<T>(Action<EventContext<T>> handler, int priority = 0)
            => throw new NotSupportedException();

        private sealed class Unregister(Action dispose) : IDisposable
        {
            private Action? _dispose = dispose;

            public void Dispose() => Interlocked.Exchange(ref _dispose, value: null)?.Invoke();
        }
    }
}
