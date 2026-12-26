// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine.Async;

namespace GFramework.Core.Coroutine;

public sealed partial class CoroutineScheduler
{
    private const int AsyncWaiterPoolLimit = 512;
    private const int TimerHeapCompactionThreshold = 64;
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
    private readonly int[,] _liveAsyncTimerHeapCounts = new int[3, 4];
    private readonly ConcurrentQueue<PendingAsyncCancel> _pendingAsyncCancels = new();
    private readonly List<PooledFrameValueTaskSource> _asyncReadySnapshot = [];
    private readonly List<PooledFrameValueTaskSource> _asyncCanceledSnapshot = [];
    private readonly List<(PooledFrameValueTaskSource Source, Exception Error)> _asyncFaultedSnapshot = [];
    private readonly List<(PooledFrameValueTaskSource Source, int Generation)> _asyncPredicateEvalSnapshot = [];
    private List<(AsyncTimerEntry Entry, double WakeTime)>? _asyncTimerCompactionBuffer;
    private List<(AsyncTimerEntry Entry, double WakeTime)>? _asyncTimerDeferredBuffer;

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
        waiter.EnrolledTickId = GetEnrollmentTickId(actualStage);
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
        waiter.EnrolledTickId = GetEnrollmentTickId(actualStage);
        RegisterAsyncCancellation(waiter, cancellationToken);
        waiter.TimerQueued = true;
        _liveAsyncTimerCounts[stageIndex]++;
        _liveAsyncTimerHeapCounts[stageIndex, clockIndex]++;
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

        if (IsDisposed)
        {
            return cancellationToken.IsCancellationRequested
                ? ValueTask.FromCanceled(cancellationToken)
                : ValueTask.FromCanceled(new CancellationToken(canceled: true));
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
        waiter.EnrolledTickId = GetEnrollmentTickId(actualStage);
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

        waiter.CancellationRegistration = cancellationToken.UnsafeRegister(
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

        Exception? firstError = null;
        List<Exception>? extraErrors = null;
        try
        {
            SettleCanceledSnapshot(ref firstError, ref extraErrors);
            SettleFaultedSnapshot(ref firstError, ref extraErrors);
            SettleReadySnapshot(ref firstError, ref extraErrors);
        }
        finally
        {
            _asyncCanceledSnapshot.Clear();
            _asyncFaultedSnapshot.Clear();
            _asyncReadySnapshot.Clear();
        }

        if (extraErrors is not null)
        {
            throw new AggregateException(extraErrors);
        }

        if (firstError is not null)
        {
            ExceptionDispatchInfo.Capture(firstError).Throw();
        }
    }

    private void SettleCanceledSnapshot(ref Exception? firstError, ref List<Exception>? extraErrors)
    {
        for (var i = 0; i < _asyncCanceledSnapshot.Count; i++)
        {
            var waiter = _asyncCanceledSnapshot[i];
            try
            {
                waiter.TrySetCanceled(waiter.CancellationToken);
            }
            catch (Exception ex)
            {
                RecordSettlementError(ex, ref firstError, ref extraErrors);
            }
        }
    }

    private void SettleFaultedSnapshot(ref Exception? firstError, ref List<Exception>? extraErrors)
    {
        for (var i = 0; i < _asyncFaultedSnapshot.Count; i++)
        {
            var (waiter, error) = _asyncFaultedSnapshot[i];
            try
            {
                if (IsDisposed)
                {
                    waiter.TrySetCanceled(waiter.CancellationToken);
                }
                else
                {
                    waiter.TrySetException(error);
                }
            }
            catch (Exception ex)
            {
                RecordSettlementError(ex, ref firstError, ref extraErrors);
            }
        }
    }

    private void SettleReadySnapshot(ref Exception? firstError, ref List<Exception>? extraErrors)
    {
        for (var i = 0; i < _asyncReadySnapshot.Count; i++)
        {
            var waiter = _asyncReadySnapshot[i];
            try
            {
                if (IsDisposed || waiter.CancellationToken.IsCancellationRequested)
                {
                    waiter.TrySetCanceled(waiter.CancellationToken);
                }
                else
                {
                    waiter.TrySetCompleted();
                }
            }
            catch (Exception ex)
            {
                RecordSettlementError(ex, ref firstError, ref extraErrors);
            }
        }
    }

    private static void RecordSettlementError(Exception error, ref Exception? firstError, ref List<Exception>? extraErrors)
    {
        if (firstError is null)
        {
            firstError = error;
            return;
        }

        extraErrors ??= [firstError];
        extraErrors.Add(error);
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

    private ulong GetEnrollmentTickId(CoroutineExecutionStage stage)
        => _updating && stage == _currentUpdateStage ? _updateTickId : 0;

    private bool IsEnrolledInCurrentTick(PooledFrameValueTaskSource waiter)
        => _updating && waiter.Stage == _currentUpdateStage && waiter.EnrolledTickId == _updateTickId;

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

            if (IsEnrolledInCurrentTick(waiter))
            {
                // Preserve waiters created during this same update tick so DelayAsync(0) does not complete on enrollment tick.
                (_asyncTimerDeferredBuffer ??= []).Add((entry, wakeTime));
                continue;
            }

            waiter.Detached = true;
            if (waiter.TimerQueued)
            {
                waiter.TimerQueued = false;
                _liveAsyncTimerCounts[stageIndex]--;
                _liveAsyncTimerHeapCounts[stageIndex, clockIndex]--;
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

        if (_asyncTimerDeferredBuffer is { Count: > 0 } deferred)
        {
            try
            {
                heap.EnqueueRange(deferred);
            }
            finally
            {
                deferred.Clear();
            }
        }

        CompactAsyncTimerHeapIfNeeded(stageIndex, clockIndex);
    }

    private void CollectReadyAsyncFrames(int stageIndex, bool isPaused)
    {
        ref var queue = ref _asyncFrameQueues[stageIndex];
        var node = queue.Head;
        while (node != null)
        {
            var next = node.Next;
            if (IsEnrolledInCurrentTick(node))
            {
                node = next;
                continue;
            }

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
        if (queue.Count == 0)
        {
            return;
        }

        _asyncPredicateEvalSnapshot.Clear();
        for (var node = queue.Head; node != null; node = node.Next)
        {
            _asyncPredicateEvalSnapshot.Add((node, node.Generation));
        }

        try
        {
            for (var i = 0; i < _asyncPredicateEvalSnapshot.Count; i++)
            {
                if (IsDisposed)
                {
                    break;
                }

                var (node, generation) = _asyncPredicateEvalSnapshot[i];
                EvaluateAsyncPredicateNode(ref queue, node, generation, isPaused);
            }
        }
        finally
        {
            _asyncPredicateEvalSnapshot.Clear();
        }
    }

    private void EvaluateAsyncPredicateNode(
        ref AsyncWaiterQueue queue,
        PooledFrameValueTaskSource node,
        int generation,
        bool isPaused)
    {
        if (node.Detached || node.Completed || node.Generation != generation || IsEnrolledInCurrentTick(node))
        {
            return;
        }

        if (node.CancellationToken.IsCancellationRequested)
        {
            queue.Remove(node);
            node.Detached = true;
            _asyncCanceledSnapshot.Add(node);
            return;
        }

        if (isPaused && !node.IgnorePause)
        {
            return;
        }

        var predicate = node.Predicate;
        if (predicate is null)
        {
            return;
        }

        bool matched;
        try
        {
            matched = predicate();
        }
        catch (Exception exception)
        {
            if (!node.Detached && !node.Completed && node.Generation == generation)
            {
                queue.Remove(node);
                node.Detached = true;
                _asyncFaultedSnapshot.Add((node, exception));
            }

            return;
        }

        if (matched && !IsDisposed && !node.Detached && !node.Completed && node.Generation == generation)
        {
            queue.Remove(node);
            node.Detached = true;
            _asyncReadySnapshot.Add(node);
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
            var clockIndex = GetClockIndex(waiter.Realtime, waiter.IgnorePause);
            waiter.TimerQueued = false;
            _liveAsyncTimerCounts[stageIndex]--;
            _liveAsyncTimerHeapCounts[stageIndex, clockIndex]--;
            CompactAsyncTimerHeapIfNeeded(stageIndex, clockIndex);
        }

        waiter.Detached = true;
    }

    private void CompactAsyncTimerHeapIfNeeded(int stageIndex, int clockIndex)
    {
        var heap = _asyncTimerQueues[stageIndex, clockIndex];
        var liveCount = _liveAsyncTimerHeapCounts[stageIndex, clockIndex];
        if (liveCount == 0)
        {
            if (heap.Count > 0)
            {
                heap.Clear();
            }

            return;
        }

        if (heap.Count < TimerHeapCompactionThreshold || heap.Count <= liveCount * 4)
        {
            return;
        }

        var compacted = _asyncTimerCompactionBuffer ??= [];
        compacted.Clear();
        while (heap.TryDequeue(out var entry, out var wakeTime))
        {
            var waiter = entry.Source;
            if (!waiter.Completed && !waiter.Detached && waiter.TimerQueued && waiter.Generation == entry.Generation)
            {
                compacted.Add((entry, wakeTime));
            }
        }

        heap.EnqueueRange(compacted);
        compacted.Clear();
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
                            _liveAsyncTimerHeapCounts[stage, clock]--;
                        }
                        waiter.TrySetCanceled(waiter.CancellationToken);
                    }
                }
            }
        }

        while (_pendingAsyncCancels.TryDequeue(out _))
        {
        }

        _asyncTimerDeferredBuffer?.Clear();
        _asyncTimerCompactionBuffer?.Clear();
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

    /// <summary>异步定时器最小堆条目，以代际隔离已取消或已复用的等待源。</summary>
    /// <param name="Source">关联的池化等待源。</param>
    /// <param name="Generation">入堆时的等待源代际编号。</param>
    private readonly record struct AsyncTimerEntry(PooledFrameValueTaskSource Source, int Generation);

    /// <summary>跨线程排队至驱动线程的异步等待取消请求。</summary>
    /// <param name="Source">目标池化等待源。</param>
    /// <param name="Generation">注册取消回调时的代际编号。</param>
    private readonly record struct PendingAsyncCancel(PooledFrameValueTaskSource Source, int Generation);

    /// <summary>
    ///     不可变的跨线程异步取消回调状态，避免为每次 <c>CancellationToken.Register</c> 分配闭包。
    /// </summary>
    /// <param name="queue">目标驱动线程取消队列。</param>
    /// <param name="source">目标池化等待源。</param>
    /// <param name="generation">注册时的等待源代际。</param>
    private sealed class PendingAsyncCancelState(
        ConcurrentQueue<PendingAsyncCancel> queue,
        PooledFrameValueTaskSource source,
        int generation)
    {
        /// <summary>接收跨线程取消请求的调度器队列。</summary>
        internal readonly ConcurrentQueue<PendingAsyncCancel> Queue = queue;

        /// <summary>关联的池化等待源实例；在驱动线程消费前须校验 <see cref="Generation" />。</summary>
        internal readonly PooledFrameValueTaskSource Source = source;

        /// <summary>防止回调误取消已回池复用等待源的代际编号。</summary>
        internal readonly int Generation = generation;
    }

    /// <summary>
    ///     面向异步帧与谓词等待源的侵入式双向链表队列；仅允许在调度器驱动线程访问。
    /// </summary>
    private struct AsyncWaiterQueue
    {
        /// <summary>获取队列头节点。</summary>
        internal PooledFrameValueTaskSource? Head;

        /// <summary>获取队列尾节点。</summary>
        internal PooledFrameValueTaskSource? Tail;

        /// <summary>获取当前位于队列中的等待源数量。</summary>
        internal int Count;

        /// <summary>
        ///     幂等地将等待源追加至队尾。
        /// </summary>
        /// <param name="waiter">要加入队列的等待源。</param>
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

        /// <summary>
        ///     幂等地将等待源从队列中移除。
        /// </summary>
        /// <param name="waiter">要移除的等待源。</param>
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
