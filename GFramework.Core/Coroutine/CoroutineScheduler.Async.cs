// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine.Async;

namespace GFramework.Core.Coroutine;

public sealed partial class CoroutineScheduler
{
    private const int AsyncWaiterPoolLimit = 512;
    private static readonly Action<object?> PendingAsyncCancelCallback = static state =>
    {
        var pending = (PendingAsyncCancelState)state!;
        pending.Queue.Enqueue(new PendingAsyncCancel(pending.Source, pending.Generation));
    };

    private readonly Stack<PooledFrameValueTaskSource> _asyncWaiterPool = new();
    private readonly AsyncWaiterQueue[] _asyncFrameQueues = new AsyncWaiterQueue[3];
    private readonly AsyncWaiterQueue[] _asyncPredicateQueues = new AsyncWaiterQueue[3];
    private readonly PriorityQueue<AsyncTimerEntry, double>[,] _asyncTimerQueues = new PriorityQueue<AsyncTimerEntry, double>[3, 4];
    private readonly int[] _liveAsyncTimerCounts = new int[3];
    private readonly ConcurrentQueue<PendingAsyncCancel> _pendingAsyncCancels = new();
    private readonly List<PooledFrameValueTaskSource> _asyncReadySnapshot = [];
    private readonly List<PooledFrameValueTaskSource> _asyncCanceledSnapshot = [];

    /// <summary>
    ///     异步等待当前或指定宿主阶段的下一帧，稳态复用池化 <see cref="System.Threading.Tasks.Sources.IValueTaskSource" />。
    /// </summary>
    /// <param name="stage">目标宿主阶段；为空时使用调度器默认阶段。</param>
    /// <param name="ignorePause">宿主暂停时是否继续推进该等待。</param>
    /// <param name="cancellationToken">可选取消令牌；跨线程触发时会安全排队至下次宿主推进。</param>
    /// <returns>在目标阶段下一帧完成的 <see cref="ValueTask" />。</returns>
    public ValueTask WaitNextFrameAsync(
        CoroutineExecutionStage? stage = null,
        bool ignorePause = false,
        CancellationToken cancellationToken = default)
        => WaitFramesAsync(1, stage, ignorePause, cancellationToken);

    /// <summary>
    ///     异步等待指定数量的宿主阶段帧。
    /// </summary>
    /// <param name="frames">需要等待的帧数；为 0 时立即完成。</param>
    /// <param name="stage">目标宿主阶段；为空时使用调度器默认阶段。</param>
    /// <param name="ignorePause">宿主暂停时是否继续推进该等待。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>在指定帧数推进完成后完成的 <see cref="ValueTask" />。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="frames" /> 小于 0。</exception>
    public ValueTask WaitFramesAsync(
        int frames,
        CoroutineExecutionStage? stage = null,
        bool ignorePause = false,
        CancellationToken cancellationToken = default)
    {
        AssertDriverThread();
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        ArgumentOutOfRangeException.ThrowIfNegative(frames);
        var actualStage = stage ?? ExecutionStage;
        EnsureSupportedStage(actualStage);
        if (cancellationToken.IsCancellationRequested)
        {
            return ValueTask.FromCanceled(cancellationToken);
        }

        if (frames == 0)
        {
            return ValueTask.CompletedTask;
        }

        var waiter = RentAsyncWaiter();
        waiter.Initialize(
            this,
            actualStage,
            ignorePause,
            realtime: false,
            PooledFrameValueTaskSource.WaitKind.Frames,
            frames,
            wakeTime: 0,
            predicate: null,
            cancellationToken);
        RegisterAsyncCancellation(waiter, cancellationToken);
        _asyncFrameQueues[(int)actualStage].AddLast(waiter);
        return new ValueTask(waiter, waiter.Token);
    }

    /// <summary>
    ///     异步等待指定的缩放时间或真实时间秒数，由调度器四时钟最小堆驱动。
    /// </summary>
    /// <param name="seconds">需要等待的秒数；小于或等于 0 时仍在下一次阶段推进中完成。</param>
    /// <param name="stage">目标宿主阶段；为空时使用调度器默认阶段。</param>
    /// <param name="ignorePause">宿主暂停时是否继续计时。</param>
    /// <param name="realtime">为 <see langword="true" /> 时使用真实时间增量，否则使用缩放时间增量。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>在对应单调时钟到达目标时刻后完成的 <see cref="ValueTask" />。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="seconds" /> 为 <see cref="double.NaN" /> 或无穷大。</exception>
    public ValueTask DelayAsync(
        double seconds,
        CoroutineExecutionStage? stage = null,
        bool ignorePause = false,
        bool realtime = false,
        CancellationToken cancellationToken = default)
    {
        AssertDriverThread();
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        if (!double.IsFinite(seconds))
        {
            throw new ArgumentOutOfRangeException(nameof(seconds), "Delay duration must be finite.");
        }

        var actualStage = stage ?? ExecutionStage;
        EnsureSupportedStage(actualStage);
        if (cancellationToken.IsCancellationRequested)
        {
            return ValueTask.FromCanceled(cancellationToken);
        }

        var duration = Math.Max(0, seconds);
        var stageIndex = (int)actualStage;
        var clockIndex = GetClockIndex(realtime, ignorePause);
        var wakeTime = _clocks[stageIndex].GetClock(realtime, ignorePause) + duration;

        var waiter = RentAsyncWaiter();
        waiter.Initialize(
            this,
            actualStage,
            ignorePause,
            realtime,
            PooledFrameValueTaskSource.WaitKind.Delay,
            remainingFrames: 0,
            wakeTime,
            predicate: null,
            cancellationToken);
        RegisterAsyncCancellation(waiter, cancellationToken);
        waiter.TimerQueued = true;
        _liveAsyncTimerCounts[stageIndex]++;
        _asyncTimerQueues[stageIndex, clockIndex].Enqueue(new AsyncTimerEntry(waiter, waiter.Generation), wakeTime);
        return new ValueTask(waiter, waiter.Token);
    }

    /// <summary>
    ///     异步等待给定谓词在驱动线程上返回 <see langword="true" />。
    /// </summary>
    /// <param name="predicate">在驱动线程上轮询的条件；若当前已为 <see langword="true" /> 则立即返回。</param>
    /// <param name="stage">目标宿主阶段；为空时使用调度器默认阶段。</param>
    /// <param name="ignorePause">宿主暂停时是否继续轮询谓词。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>在条件成立时完成的 <see cref="ValueTask" />。</returns>
    public ValueTask WaitUntilAsync(
        Func<bool> predicate,
        CoroutineExecutionStage? stage = null,
        bool ignorePause = false,
        CancellationToken cancellationToken = default)
    {
        AssertDriverThread();
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        ArgumentNullException.ThrowIfNull(predicate);
        var actualStage = stage ?? ExecutionStage;
        EnsureSupportedStage(actualStage);
        if (cancellationToken.IsCancellationRequested)
        {
            return ValueTask.FromCanceled(cancellationToken);
        }

        try
        {
            if (predicate())
            {
                return ValueTask.CompletedTask;
            }
        }
        catch (Exception exception)
        {
            return ValueTask.FromException(exception);
        }

        var waiter = RentAsyncWaiter();
        waiter.Initialize(
            this,
            actualStage,
            ignorePause,
            realtime: false,
            PooledFrameValueTaskSource.WaitKind.Predicate,
            remainingFrames: 0,
            wakeTime: 0,
            predicate,
            cancellationToken);
        RegisterAsyncCancellation(waiter, cancellationToken);
        _asyncPredicateQueues[(int)actualStage].AddLast(waiter);
        return new ValueTask(waiter, waiter.Token);
    }

    /// <summary>
    ///     将消费完毕的池化异步等待器归还至当前调度器池；非驱动线程或已释放宿主直接丢弃。
    /// </summary>
    /// <param name="waiter">已重置的等待器实例。</param>
    internal void ReturnAsyncWaiter(PooledFrameValueTaskSource waiter)
    {
        if (IsDisposed || System.Environment.CurrentManagedThreadId != _driverThreadId)
        {
            return;
        }

        if (_asyncWaiterPool.Count < AsyncWaiterPoolLimit)
        {
            _asyncWaiterPool.Push(waiter);
        }
    }

    private void InitializeAsyncTimerQueues()
    {
        for (var stage = 0; stage < 3; stage++)
        {
            for (var clock = 0; clock < 4; clock++)
            {
                _asyncTimerQueues[stage, clock] = new PriorityQueue<AsyncTimerEntry, double>();
            }
        }
    }

    private bool HasAsyncStageWork(int stageIndex)
    {
        if (_asyncFrameQueues[stageIndex].Count > 0 || _asyncPredicateQueues[stageIndex].Count > 0)
        {
            return true;
        }

        return _liveAsyncTimerCounts[stageIndex] > 0;
    }

    private PooledFrameValueTaskSource RentAsyncWaiter()
        => _asyncWaiterPool.TryPop(out var waiter) ? waiter : new PooledFrameValueTaskSource();

    private void RegisterAsyncCancellation(PooledFrameValueTaskSource waiter, CancellationToken cancellationToken)
    {
        if (!cancellationToken.CanBeCanceled)
        {
            return;
        }

        waiter.CancellationRegistration = cancellationToken.Register(
            PendingAsyncCancelCallback,
            new PendingAsyncCancelState(_pendingAsyncCancels, waiter, waiter.Generation));
    }

    private void DrainPendingAsyncCancels()
    {
        while (_pendingAsyncCancels.TryDequeue(out var pending))
        {
            var waiter = pending.Source;
            if (waiter.Completed || waiter.Detached || waiter.Generation != pending.Generation)
            {
                continue;
            }

            DetachAsyncWaiter(waiter);
            waiter.TrySetCanceled(waiter.CancellationToken);
        }
    }

    private void AdvanceAsyncWaiters(CoroutineExecutionStage stage, bool isPaused)
    {
        var stageIndex = (int)stage;
        if (!HasAsyncStageWork(stageIndex))
        {
            return;
        }

        CollectExpiredAsyncTimers(stageIndex, isPaused);
        CollectReadyAsyncFrames(stageIndex, isPaused);
        CollectReadyAsyncPredicates(stageIndex, isPaused);

        for (var i = 0; i < _asyncCanceledSnapshot.Count; i++)
        {
            var waiter = _asyncCanceledSnapshot[i];
            waiter.TrySetCanceled(waiter.CancellationToken);
        }

        _asyncCanceledSnapshot.Clear();

        for (var i = 0; i < _asyncReadySnapshot.Count; i++)
        {
            var waiter = _asyncReadySnapshot[i];
            if (waiter.CancellationToken.IsCancellationRequested)
            {
                waiter.TrySetCanceled(waiter.CancellationToken);
            }
            else
            {
                waiter.TrySetCompleted();
            }
        }

        _asyncReadySnapshot.Clear();
    }

    private void CollectExpiredAsyncTimers(int stageIndex, bool isPaused)
    {
        var clocks = _clocks[stageIndex];
        DrainAsyncTimerHeap(stageIndex, clockIndex: 1, clocks.ScaledIgnorePauseTime);
        DrainAsyncTimerHeap(stageIndex, clockIndex: 3, clocks.RealtimeIgnorePauseTime);
        if (!isPaused)
        {
            DrainAsyncTimerHeap(stageIndex, clockIndex: 0, clocks.ScaledGameTime);
            DrainAsyncTimerHeap(stageIndex, clockIndex: 2, clocks.RealtimeGameTime);
        }
    }

    private void DrainAsyncTimerHeap(int stageIndex, int clockIndex, double now)
    {
        var heap = _asyncTimerQueues[stageIndex, clockIndex];
        while (heap.TryPeek(out var entry, out var wakeTime) && wakeTime <= now)
        {
            heap.Dequeue();
            var waiter = entry.Source;
            if (waiter.Completed || waiter.Detached || waiter.Generation != entry.Generation)
            {
                continue;
            }

            waiter.Detached = true;
            if (waiter.TimerQueued)
            {
                waiter.TimerQueued = false;
                _liveAsyncTimerCounts[stageIndex]--;
            }
            if (waiter.CancellationToken.IsCancellationRequested)
            {
                _asyncCanceledSnapshot.Add(waiter);
            }
            else
            {
                _asyncReadySnapshot.Add(waiter);
            }
        }
    }

    private void CollectReadyAsyncFrames(int stageIndex, bool isPaused)
    {
        ref var queue = ref _asyncFrameQueues[stageIndex];
        var node = queue.Head;
        while (node != null)
        {
            var next = node.Next;
            if (node.CancellationToken.IsCancellationRequested)
            {
                queue.Remove(node);
                node.Detached = true;
                _asyncCanceledSnapshot.Add(node);
            }
            else if (!isPaused || node.IgnorePause)
            {
                node.RemainingFrames--;
                if (node.RemainingFrames <= 0)
                {
                    queue.Remove(node);
                    node.Detached = true;
                    _asyncReadySnapshot.Add(node);
                }
            }

            node = next;
        }
    }

    private void CollectReadyAsyncPredicates(int stageIndex, bool isPaused)
    {
        ref var queue = ref _asyncPredicateQueues[stageIndex];
        var node = queue.Head;
        while (node != null)
        {
            var next = node.Next;
            if (node.CancellationToken.IsCancellationRequested)
            {
                queue.Remove(node);
                node.Detached = true;
                _asyncCanceledSnapshot.Add(node);
            }
            else if (!isPaused || node.IgnorePause)
            {
                bool matched;
                try
                {
                    matched = node.Predicate!();
                }
                catch (Exception exception)
                {
                    queue.Remove(node);
                    node.Detached = true;
                    node.TrySetException(exception);
                    node = next;
                    continue;
                }

                if (matched)
                {
                    queue.Remove(node);
                    node.Detached = true;
                    _asyncReadySnapshot.Add(node);
                }
            }

            node = next;
        }
    }

    private void DetachAsyncWaiter(PooledFrameValueTaskSource waiter)
    {
        if (waiter.Detached)
        {
            return;
        }

        var stageIndex = (int)waiter.Stage;
        if (waiter.Kind == PooledFrameValueTaskSource.WaitKind.Frames)
        {
            _asyncFrameQueues[stageIndex].Remove(waiter);
        }
        else if (waiter.Kind == PooledFrameValueTaskSource.WaitKind.Predicate)
        {
            _asyncPredicateQueues[stageIndex].Remove(waiter);
        }
        else if (waiter.TimerQueued)
        {
            waiter.TimerQueued = false;
            _liveAsyncTimerCounts[stageIndex]--;
        }

        waiter.Detached = true;
    }

    private void CancelAllAsyncWaiters()
    {
        for (var stage = 0; stage < 3; stage++)
        {
            CancelQueueWaiters(ref _asyncFrameQueues[stage]);
            CancelQueueWaiters(ref _asyncPredicateQueues[stage]);
            for (var clock = 0; clock < 4; clock++)
            {
                var heap = _asyncTimerQueues[stage, clock];
                while (heap.TryDequeue(out var entry, out _))
                {
                    var waiter = entry.Source;
                    if (!waiter.Completed && !waiter.Detached && waiter.Generation == entry.Generation)
                    {
                        waiter.Detached = true;
                        if (waiter.TimerQueued)
                        {
                            waiter.TimerQueued = false;
                            _liveAsyncTimerCounts[stage]--;
                        }
                        waiter.TrySetCanceled(waiter.CancellationToken);
                    }
                }
            }
        }

        while (_pendingAsyncCancels.TryDequeue(out _))
        {
        }

        _asyncWaiterPool.Clear();
    }

    private static void CancelQueueWaiters(ref AsyncWaiterQueue queue)
    {
        var node = queue.Head;
        while (node != null)
        {
            var next = node.Next;
            queue.Remove(node);
            node.Detached = true;
            node.TrySetCanceled(node.CancellationToken);
            node = next;
        }
    }

    private readonly record struct AsyncTimerEntry(PooledFrameValueTaskSource Source, int Generation);

    private readonly record struct PendingAsyncCancel(PooledFrameValueTaskSource Source, int Generation);

    private sealed class PendingAsyncCancelState(
        ConcurrentQueue<PendingAsyncCancel> queue,
        PooledFrameValueTaskSource source,
        int generation)
    {
        internal readonly ConcurrentQueue<PendingAsyncCancel> Queue = queue;
        internal readonly PooledFrameValueTaskSource Source = source;
        internal readonly int Generation = generation;
    }

    private struct AsyncWaiterQueue
    {
        internal PooledFrameValueTaskSource? Head;
        internal PooledFrameValueTaskSource? Tail;
        internal int Count;

        internal void AddLast(PooledFrameValueTaskSource waiter)
        {
            if (waiter.InQueue)
            {
                return;
            }

            waiter.Prev = Tail;
            waiter.Next = null;
            if (Tail != null)
            {
                Tail.Next = waiter;
            }
            else
            {
                Head = waiter;
            }

            Tail = waiter;
            waiter.InQueue = true;
            Count++;
        }

        internal void Remove(PooledFrameValueTaskSource waiter)
        {
            if (!waiter.InQueue)
            {
                return;
            }

            var prev = waiter.Prev;
            var next = waiter.Next;
            if (prev != null)
            {
                prev.Next = next;
            }
            else
            {
                Head = next;
            }

            if (next != null)
            {
                next.Prev = prev;
            }
            else
            {
                Tail = prev;
            }

            waiter.Prev = null;
            waiter.Next = null;
            waiter.InQueue = false;
            Count--;
        }
    }
}
