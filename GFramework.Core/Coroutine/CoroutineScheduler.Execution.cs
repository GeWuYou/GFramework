// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Diagnostics;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine.Instructions;

namespace GFramework.Core.Coroutine;

public sealed partial class CoroutineScheduler
{
    private static readonly Action<object?> PendingKillCallback = static state =>
    {
        var pending = (PendingKillState)state!;
        pending.Queue.Enqueue(pending.Handle);
    };
    /// <summary>Advances the configured default time sources and default phase.</summary>
    public void Update()
    {
        AssertDriverThread();
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        if (_updating || _prewarming)
        {
            throw new InvalidOperationException("Coroutine updates are not reentrant.");
        }
        _timeSource.Update();
        if (!ReferenceEquals(_timeSource, _realtimeTimeSource))
        {
            _realtimeTimeSource.Update();
        }
        Update(ExecutionStage, _timeSource.DeltaTime, _realtimeTimeSource.DeltaTime);
    }

    /// <summary>Advances one actual host phase. Cancellation cleanup runs even when the host is paused.</summary>
    /// <param name="stage">The phase being driven by the host.</param>
    /// <param name="deltaTime">Finite nonnegative scaled delta.</param>
    /// <param name="realtimeDeltaTime">Finite nonnegative real delta.</param>
    /// <param name="isPaused">Whether game tasks are frozen; tasks marked ignorePause continue.</param>
    public void Update(CoroutineExecutionStage stage, double deltaTime, double realtimeDeltaTime, bool isPaused = false)
    {
        AssertDriverThread();
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        EnsureSupportedStage(stage);
        if (!double.IsFinite(deltaTime) || deltaTime < 0 || !double.IsFinite(realtimeDeltaTime) || realtimeDeltaTime < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaTime), "Host deltas must be finite and nonnegative.");
        }
        if (_updating || _prewarming)
        {
            throw new InvalidOperationException("Coroutine updates are not reentrant.");
        }
        _updating = true;
        var started = _statistics == null ? 0 : Stopwatch.GetTimestamp();
        try
        {
            _currentUpdateStage = stage;
            _updateTickId = unchecked(_updateTickId + 1);
            if (_updateTickId == 0)
            {
                _updateTickId = 1;
            }
            DeltaTime = deltaTime;
            RealtimeDeltaTime = realtimeDeltaTime;
            _clocks[(int)stage].Advance(deltaTime, realtimeDeltaTime, isPaused);
            while (_pendingKills.TryDequeue(out var handle))
            {
                Kill(handle);
            }
            DrainPendingAsyncCancels();
            DrainPendingPushWakes();
            DrainExpiredTimers(stage, isPaused);
            AdvanceScheduledSnapshot(stage, isPaused);
            AdvanceAsyncWaiters(stage, isPaused);
        }
        finally
        {
            _wokenWaiters.Clear();
            _inUpdateLoop = false;
            _updateSnapshot.Clear();
            _asyncCanceledSnapshot.Clear();
            _asyncFaultedSnapshot.Clear();
            _asyncReadySnapshot.Clear();
            _asyncPredicateEvalSnapshot.Clear();
            _updating = false;
            if (_statistics is { } statistics)
            {
                statistics.LastUpdateElapsedMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            }
            RefreshStatistics();
        }
    }

    private void AdvanceScheduledSnapshot(CoroutineExecutionStage stage, bool isPaused)
    {
        // Snapshot identities rather than intrusive nodes: callbacks can remove/reuse slots or move phases.
        _updateSnapshot.Clear();
        var stageIndex = (int)stage;
        for (var priority = 4; priority >= 0; priority--)
        {
            for (var node = _queues[stageIndex, priority].Head; node != null; node = node.Next)
            {
                _updateSnapshot.Add(node.Handle);
            }
        }

        _wokenWaiters.Clear();
        _inUpdateLoop = true;
        foreach (var handle in _updateSnapshot)
        {
            AdvanceHandleIfRunnable(handle, stage, isPaused);
        }

        for (var i = 0; i < _wokenWaiters.Count; i++)
        {
            AdvanceHandleIfRunnable(_wokenWaiters[i], stage, isPaused);
        }

        _wokenWaiters.Clear();
        _inUpdateLoop = false;
    }

    private void AdvanceHandleIfRunnable(CoroutineHandle handle, CoroutineExecutionStage stage, bool isPaused)
    {
        if (!TryGetSlot(handle, out var slot) || !slot.InActiveQueue || slot.Stage != stage || IsPaused(slot)
            || (isPaused && !slot.IgnorePause) || slot.LastAdvancedTickId == _updateTickId)
        {
            return;
        }

        slot.LastAdvancedTickId = _updateTickId;
        AdvanceSlot(slot, initial: false);
    }

    /// <summary>Creates and registers a generation before running factory or iterator code.</summary>
    internal CoroutineHandle Start(CoroutineScope scope, CoroutineHandle parent,
        IEnumerator<IYieldInstruction>? coroutine, Func<CoroutineContext, IEnumerator<IYieldInstruction>>? factory,
        string? tag, CoroutinePriority priority, string? group,
        CoroutineExecutionStage? stage, bool ignorePause, CoroutineFailurePolicy childFailurePolicy,
        TaskCompletionSource<CoroutineResult>? resultSource = null, CoroutineRaceGroup? raceGroup = null,
        CancellationToken cancellationToken = default)
    {
        AssertDriverThread();
        if (IsDisposed || _clearing || scope.IsDisposed)
        {
            throw new ObjectDisposedException(nameof(CoroutineScope), "The owner is closed or being cleared.");
        }
        if (RejectInput(coroutine, factory, cancellationToken))
        {
            resultSource?.TrySetResult(default);
            return default;
        }
        var actualStage = ValidateStartOptions(priority, stage, childFailurePolicy);
        var index = AllocateSlot();
        var handle = new CoroutineHandle(SchedulerId, index, _generations[index]);
        var slot = RentSlot(handle, scope, parent, coroutine, actualStage, priority, ignorePause, tag, group,
            childFailurePolicy, cancellationToken);
        slot.RaceGroup = raceGroup;
        try
        {
            scope.Register(handle);
        }
        catch
        {
            ReturnSlotToPool(slot);
            _freeSlots.Push(index);
            throw;
        }
        RegisterActiveSlot(slot, resultSource);
        // 在任何工厂、取消绑定或预热逻辑执行前登记到竞速组，保证同步终结可立即定位索引。
        raceGroup?.Register(handle);
        if (cancellationToken.CanBeCanceled)
        {
            slot.CancellationRegistration = cancellationToken.UnsafeRegister(
                PendingKillCallback,
                new PendingKillState(_pendingKills, handle));
        }
        InitializeFactory(slot, factory);
        BindCoroutineCancellation(slot);
        if (slot.PendingResult is { } pending)
        {
            RequestTermination(slot, pending);
        }
        else
        {
            _prewarm.Enqueue(handle);
            DrainPrewarm();
        }
        RefreshStatistics();
        return handle;
    }

    private CoroutineSlot RentSlot(CoroutineHandle handle, CoroutineScope scope, CoroutineHandle parent,
        IEnumerator<IYieldInstruction>? coroutine, CoroutineExecutionStage stage, CoroutinePriority priority,
        bool ignorePause, string? tag, string? group, CoroutineFailurePolicy childFailurePolicy,
        CancellationToken cancellationToken)
    {
        var slot = _slotPool.TryPop(out var pooled) ? pooled : new CoroutineSlot();
        slot.Handle = handle;
        slot.Scope = scope;
        slot.Parent = parent;
        slot.Enumerator = coroutine;
        slot.Stage = stage;
        slot.Priority = priority;
        slot.IgnorePause = ignorePause;
        slot.Tag = tag;
        slot.Group = group;
        slot.CancellationToken = cancellationToken;
        slot.StartedTimestamp = Stopwatch.GetTimestamp();
        slot.ChildFailurePolicy = childFailurePolicy;
        return slot;
    }

    private void ReturnSlotToPool(CoroutineSlot slot)
    {
        slot.Reset();
        if (_slotPool.Count < SlotPoolLimit)
        {
            _slotPool.Push(slot);
        }
    }

    /// <summary>Validates launch options before reserving any task identity or ownership.</summary>
    private CoroutineExecutionStage ValidateStartOptions(CoroutinePriority priority,
        CoroutineExecutionStage? stage, CoroutineFailurePolicy childFailurePolicy)
    {
        if (priority is < CoroutinePriority.Lowest or > CoroutinePriority.Highest)
        {
            throw new ArgumentOutOfRangeException(nameof(priority));
        }
        ValidateFailurePolicy(childFailurePolicy);
        var actualStage = stage ?? ExecutionStage;
        EnsureSupportedStage(actualStage);
        return actualStage;
    }

    private void RegisterActiveSlot(CoroutineSlot slot, TaskCompletionSource<CoroutineResult>? resultSource)
    {
        _slots[slot.Handle.SlotIndex] = slot;
        _active.Add(slot.Handle, slot);
        if (resultSource != null)
        {
            // Explicit observers must exist before any user factory, intrinsic cancellation or completion callback can run.
            _resultSources.Add(slot.Handle, resultSource);
        }
        if (TryGetSlot(slot.Parent, out var parentSlot))
        {
            (parentSlot.Children ??= []).Add(slot.Handle);
            if (parentSlot.EffectivePaused)
            {
                slot.EffectivePaused = true;
                _effectivePausedCount++;
            }
        }
        var stageIndex = (int)slot.Stage;
        _stageCounts[stageIndex]++;
        _stagePauseCounts[stageIndex, slot.IgnorePause ? 1 : 0]++;
        AddToIndex(ref _tagIndex, slot.Tag, slot.Handle);
        AddToIndex(ref _groupIndex, slot.Group, slot.Handle);
        _queues[stageIndex, (int)slot.Priority].AddLast(slot);
        _statistics?.RecordStart(slot.Priority, slot.Tag);
    }

    private bool RejectInput(IEnumerator<IYieldInstruction>? coroutine,
        Func<CoroutineContext, IEnumerator<IYieldInstruction>>? factory, CancellationToken cancellationToken)
    {
        if ((coroutine != null || factory != null) && !cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        try
        {
            coroutine?.Dispose();
        }
        catch (Exception exception)
        {
            LogSafely(exception, "Rejected coroutine cleanup failed.", default);
        }
        return true;
    }

    private static void ValidateFailurePolicy(CoroutineFailurePolicy policy)
    {
        if (policy is not (CoroutineFailurePolicy.FailFast or CoroutineFailurePolicy.Supervisor))
        {
            throw new ArgumentOutOfRangeException(nameof(policy));
        }
    }

    private void InitializeFactory(CoroutineSlot slot, Func<CoroutineContext, IEnumerator<IYieldInstruction>>? factory)
    {
        if (factory == null)
        {
            return;
        }
        slot.Executing = true;
        _executingCount++;
        try
        {
            slot.Enumerator = factory(new CoroutineContext(this, slot.Handle, slot.Scope))
                ?? throw new InvalidOperationException("A coroutine factory returned null.");
        }
        catch (Exception exception)
        {
            slot.PendingResult = CombineResults(slot.PendingResult, FailureResult(exception));
        }
        finally
        {
            slot.Executing = false;
            _executingCount--;
        }
    }

    /// <summary>
    ///     在用户枚举器取得执行机会前绑定其宿主生命周期；令牌访问失败也保留枚举器清理责任。
    /// </summary>
    private void BindCoroutineCancellation(CoroutineSlot slot)
    {
        if (slot.PendingResult != null || slot.Enumerator is not ICoroutineCancellationSource source)
        {
            return;
        }

        slot.Executing = true;
        _executingCount++;
        try
        {
            RegisterContextCancellation(slot.Handle, source.CancellationToken);
        }
        catch (Exception exception)
        {
            slot.PendingResult = CombineResults(slot.PendingResult,
                new CoroutineResult(CoroutineCompletionStatus.Faulted, exception));
        }
        finally
        {
            slot.Executing = false;
            _executingCount--;
        }
    }

    /// <summary>Starts a child after checking that its parent is still accepting owned work.</summary>
    internal CoroutineHandle StartChild(CoroutineHandle parent, IEnumerator<IYieldInstruction>? coroutine,
        Func<CoroutineContext, IEnumerator<IYieldInstruction>>? factory, string? tag, CoroutinePriority priority,
        string? group, CoroutineExecutionStage? stage, bool? ignorePause,
        CoroutineFailurePolicy childFailurePolicy, TaskCompletionSource<CoroutineResult>? resultSource = null,
        CoroutineRaceGroup? raceGroup = null, CancellationToken cancellationToken = default)
    {
        AssertDriverThread();
        if (!TryGetSlot(parent, out var slot) || slot.PendingResult != null || slot.BodyCompleted)
        {
            throw new InvalidOperationException("The parent flow no longer accepts child tasks.");
        }
        return Start(slot.Scope, parent, coroutine, factory, tag, priority, group,
            stage ?? slot.Stage, ignorePause ?? slot.IgnorePause, childFailurePolicy, resultSource, raceGroup,
            cancellationToken);
    }

    /// <summary>Creates cancellation infrastructure only when user code requests a token for an asynchronous operation.</summary>
    internal CancellationToken GetContextCancellationToken(CoroutineHandle handle)
    {
        AssertDriverThread();
        if (!TryGetSlot(handle, out var slot))
        {
            return new CancellationToken(canceled: true);
        }
        slot.CancellationSource ??= slot.CancellationToken.CanBeCanceled
            ? CancellationTokenSource.CreateLinkedTokenSource(slot.CancellationToken)
            : new CancellationTokenSource();
        return slot.CancellationSource.Token;
    }

    /// <summary>Registers an additional external lifetime without permitting cross-thread state mutation.</summary>
    internal void RegisterContextCancellation(CoroutineHandle handle, CancellationToken cancellationToken)
    {
        AssertDriverThread();
        if (!TryGetSlot(handle, out var slot))
        {
            throw new InvalidOperationException("The flow has already completed.");
        }
        if (!cancellationToken.CanBeCanceled)
        {
            return;
        }
        var registration = cancellationToken.UnsafeRegister(
            PendingKillCallback,
            new PendingKillState(_pendingKills, handle));
        (slot.AdditionalCancellationRegistrations ??= []).Add(registration);
        (slot.AdditionalCancellationTokens ??= []).Add(cancellationToken);
        if (cancellationToken.IsCancellationRequested)
        {
            RequestTermination(slot, new CoroutineResult(CoroutineCompletionStatus.Cancelled));
        }
    }

    private int AllocateSlot()
    {
        if (_freeSlots.TryPop(out var index))
        {
            _generations[index] = checked(_generations[index] + 1);
            return index;
        }
        index = _slots.Count;
        _slots.Add(null);
        _generations.Add(1);
        return index;
    }

    private void DrainPrewarm()
    {
        if (_prewarming || _executingCount != 0)
        {
            return;
        }
        _prewarming = true;
        try
        {
            // Yielding a child appends work rather than recursively advancing an unbounded iterator chain.
            while (_prewarm.TryDequeue(out var handle))
            {
                if (TryGetSlot(handle, out var slot))
                {
                    AdvanceSlot(slot, initial: true);
                }
            }
        }
        finally
        {
            _prewarming = false;
        }
    }

    private void AdvanceSlot(CoroutineSlot slot, bool initial)
    {
        if (slot.PendingResult != null || CancelIfRequested(slot) || slot.BodyCompleted)
        {
            return;
        }
        slot.Executing = true;
        _executingCount++;
        var started = _statistics == null ? 0 : Stopwatch.GetTimestamp();
        try
        {
            if ((!initial && !AdvanceWait(slot)) || slot.PendingResult != null || CancelIfRequested(slot))
            {
                return;
            }
            AdvanceIterator(slot);
        }
        catch (Exception ex)
        {
            slot.PendingResult = CombineResults(slot.PendingResult, FailureResult(ex, slot));
        }
        finally
        {
            if (_statistics != null)
            {
                slot.ExecutionTimeMs += Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            }
            slot.Executing = false;
            _executingCount--;
            if (slot.PendingResult is { } result)
            {
                RequestTermination(slot, result);
            }
            DrainPrewarm();
        }
    }

    private void AdvanceIterator(CoroutineSlot slot)
    {
        if (!slot.Enumerator!.MoveNext())
        {
            CancelIfRequested(slot);
            slot.BodyCompleted = true;
            if ((slot.Children == null || slot.Children.Count == 0) && slot.PendingResult == null)
            {
                slot.PendingResult = new CoroutineResult(CoroutineCompletionStatus.Completed);
            }
            return;
        }
        var instruction = slot.Enumerator.Current;
        CancelIfRequested(slot);
        AcquireYieldedInstruction(slot, instruction);
    }

    private bool CancelIfRequested(CoroutineSlot slot)
    {
        var requested = slot.CancellationToken.IsCancellationRequested;
        if (!requested && slot.AdditionalCancellationTokens != null)
        {
            foreach (var token in slot.AdditionalCancellationTokens)
            {
                if (token.IsCancellationRequested)
                {
                    requested = true;
                    break;
                }
            }
        }
        if (!requested)
        {
            return false;
        }
        // The queue was drained at tick start, but an earlier slot may have cancelled this lifetime during this same tick.
        RequestTermination(slot, new CoroutineResult(CoroutineCompletionStatus.Cancelled));
        return true;
    }

    /// <summary>
    ///     接收已经由 MoveNext 创建的等待资源；任务在同一步终止时只取得清理责任，不再启动工作。
    /// </summary>
    private void AcquireYieldedInstruction(CoroutineSlot slot, IYieldInstruction? instruction)
    {
        if (slot.PendingResult == null)
        {
            InstallInstruction(slot, instruction);
            return;
        }

        slot.Waiting = instruction;
        if (instruction is WaitForCoroutine child)
        {
            // 该子枚举器从未启动，仍须履行已经交出的资源所有权。
            slot.PendingResult = TryDisposeEnumerator(slot.PendingResult.Value, child.Coroutine);
        }
    }

    private bool AdvanceWait(CoroutineSlot slot)
    {
        var waiting = slot.Waiting;
        if (waiting == null)
        {
            return true;
        }
        var delta = waiting is WaitForSecondsRealtime
            ? RealtimeDeltaTime
            : DeltaTime * GetEffectiveTimeScale(slot);
        waiting.Update(delta);
        if (slot.PendingResult != null || CancelIfRequested(slot))
        {
            return false;
        }
        var isDone = waiting.IsDone;
        if (CancelIfRequested(slot) || !isDone)
        {
            return false;
        }
        if (waiting is ICoroutineCompletionConsumer completion)
        {
            // 完成可发生在上面的 Update 与 IsDone 之间；先消费最终结果再释放等待。
            completion.ConsumeCompletion();
        }
        if (waiting is JoinCoroutine { PropagateFailure: true } join)
        {
            join.Result.ThrowIfFailed();
        }
        if (waiting is WaitForCoroutine owned)
        {
            owned.Result.ThrowIfFailed();
        }
        try
        {
            ReleaseWait(slot);
        }
        catch (Exception exception)
        {
            // Disposal is a failure boundary, even if a resource reports its failure using an OCE.
            slot.PendingResult = CombineResults(slot.PendingResult,
                new CoroutineResult(CoroutineCompletionStatus.Faulted, exception));
            return false;
        }
        return slot.PendingResult == null;
    }

    private void InstallInstruction(CoroutineSlot slot, IYieldInstruction? instruction)
    {
        slot.Waiting = instruction;
        switch (instruction)
        {
            case SwitchTo phase:
                EnsureSupportedStage(phase.Stage);
                if (slot.Stage != phase.Stage)
                {
                    var oldStage = (int)slot.Stage;
                    var newStage = (int)phase.Stage;
                    var pauseIndex = slot.IgnorePause ? 1 : 0;
                    _queues[oldStage, (int)slot.Priority].Remove(slot);
                    _stageCounts[oldStage]--;
                    _stagePauseCounts[oldStage, pauseIndex]--;
                    slot.Stage = phase.Stage;
                    _stageCounts[newStage]++;
                    _stagePauseCounts[newStage, pauseIndex]++;
                    _queues[newStage, (int)slot.Priority].AddLast(slot);
                }
                break;
            case Delay delay:
                ParkTimer(slot, delay.RemainingSeconds, realtime: false);
                break;
            case WaitForSecondsScaled scaledWait:
                ParkTimer(slot, scaledWait.RemainingSeconds, realtime: false);
                break;
            case WaitForSecondsRealtime realtimeWait:
                ParkTimer(slot, realtimeWait.RemainingSeconds, realtime: true);
                break;
            case IPushWakeYieldInstruction pushWait when !pushWait.IsDone:
                ParkPushWait(slot, pushWait);
                break;
            case WaitForCoroutine child:
                // The parent owns the child before child prewarming, including immediate completion/failure.
                var handle = StartChild(slot.Handle, child.Coroutine, factory: null, tag: null, slot.Priority, group: null,
                    slot.Stage, slot.IgnorePause, slot.ChildFailurePolicy, cancellationToken: slot.CancellationToken);
                if (TryGetSlot(handle, out var target))
                {
                    slot.WaitTarget = handle;
                    (target.Waiters ??= []).Add(slot.Handle);
                    slot.ParkedOnWaiter = true;
                    _queues[(int)slot.Stage, (int)slot.Priority].Remove(slot);
                }
                else
                {
                    child.Complete(_results.GetValueOrDefault(handle));
                }
                break;
            case JoinCoroutine join:
                InstallJoin(slot, join);
                break;
        }
    }

    private void ParkTimer(CoroutineSlot slot, double remainingSeconds, bool realtime)
    {
        if (double.IsNaN(remainingSeconds))
        {
            throw new ArgumentOutOfRangeException(nameof(remainingSeconds), "Delay duration cannot be NaN.");
        }

        if (!realtime && HasCustomGroupTimeScale(slot))
        {
            // 非默认分组时间倍率下不入最小堆，保留在活跃队列按组倍率推进。
            return;
        }

        var remaining = Math.Max(0, remainingSeconds);
        var stage = slot.Stage;
        var ignorePause = slot.IgnorePause;
        slot.TimerVersion = unchecked(slot.TimerVersion + 1);
        slot.HasParkedTimer = true;
        slot.TimerStage = stage;
        slot.TimerRealtime = realtime;
        slot.TimerIgnorePause = ignorePause;
        slot.TimerRemainingSeconds = remaining;
        _queues[(int)stage, (int)slot.Priority].Remove(slot);

        if (IsPaused(slot))
        {
            slot.TimerSuspended = true;
            slot.TimerWakeTime = 0;
            return;
        }

        if (double.IsPositiveInfinity(remaining))
        {
            // Infinite waits stay parked without polluting the min-heap until cancelled or replaced.
            slot.TimerSuspended = false;
            slot.TimerQueued = false;
            slot.TimerWakeTime = double.PositiveInfinity;
            return;
        }

        slot.TimerSuspended = false;
        slot.TimerQueued = true;
        var stageIndex = (int)stage;
        var clockIndex = GetClockIndex(realtime, ignorePause);
        var wakeTime = _clocks[stageIndex].GetClock(realtime, ignorePause) + remaining;
        slot.TimerWakeTime = wakeTime;
        _liveParkedTimerCounts[stageIndex]++;
        _liveParkedTimerHeapCounts[stageIndex, clockIndex]++;
        _timerQueues[stageIndex, clockIndex].Enqueue(new TimerEntry(slot.Handle, slot.TimerVersion), wakeTime);
    }

    private void DrainExpiredTimers(CoroutineExecutionStage stage, bool isPaused)
    {
        var stageIndex = (int)stage;
        var clocks = _clocks[stageIndex];
        DrainTimerHeap(stage, stageIndex, clockIndex: 1, clocks.ScaledIgnorePauseTime, isPaused);
        DrainTimerHeap(stage, stageIndex, clockIndex: 3, clocks.RealtimeIgnorePauseTime, isPaused);
        if (!isPaused)
        {
            DrainTimerHeap(stage, stageIndex, clockIndex: 0, clocks.ScaledGameTime, isPaused: false);
            DrainTimerHeap(stage, stageIndex, clockIndex: 2, clocks.RealtimeGameTime, isPaused: false);
        }
    }

    private void DrainTimerHeap(CoroutineExecutionStage stage, int stageIndex, int clockIndex, double now, bool isPaused)
    {
        var heap = _timerQueues[stageIndex, clockIndex];
        while (heap.TryPeek(out var entry, out var wakeTime) && wakeTime <= now)
        {
            heap.Dequeue();
            if (!TryGetSlot(entry.Handle, out var slot)
                || !slot.HasParkedTimer
                || slot.TimerSuspended
                || slot.TimerVersion != entry.TimerVersion
                || slot.Stage != stage
                || IsPaused(slot)
                || (isPaused && !slot.IgnorePause))
            {
                continue;
            }

            if (slot.TimerQueued)
            {
                slot.TimerQueued = false;
                _liveParkedTimerCounts[stageIndex]--;
                _liveParkedTimerHeapCounts[stageIndex, clockIndex]--;
            }
            slot.HasParkedTimer = false;
            slot.TimerVersion = unchecked(slot.TimerVersion + 1);
            switch (slot.Waiting)
            {
                case Delay delay:
                    delay.CompleteTimer();
                    break;
                case WaitForSecondsScaled scaledWait:
                    scaledWait.CompleteTimer();
                    break;
                case WaitForSecondsRealtime realtimeWait:
                    realtimeWait.CompleteTimer();
                    break;
            }

            _queues[(int)slot.Stage, (int)slot.Priority].AddLast(slot);
        }

        CompactTimerHeapIfNeeded(stageIndex, clockIndex);
    }

    private void ParkPushWait(CoroutineSlot slot, IPushWakeYieldInstruction pushWait)
    {
        slot.PushWakeVersion = unchecked(slot.PushWakeVersion + 1);
        var state = new PendingPushWakeState(_pendingPushWakes, slot.Handle, slot.PushWakeVersion);
        if (!pushWait.TryRegisterWake(PendingPushWakeCallback, state))
        {
            // 若事件已完成或已释放，保留在活跃队列由下一帧收尾。
            return;
        }

        slot.ParkedOnPushWait = true;
        slot.PushWaitStage = slot.Stage;
        _liveParkedPushWaitCounts[(int)slot.Stage]++;
        _queues[(int)slot.Stage, (int)slot.Priority].Remove(slot);
    }

    private void DrainPendingPushWakes()
    {
        while (_pendingPushWakes.TryDequeue(out var pending))
        {
            if (!TryGetSlot(pending.Handle, out var slot)
                || !slot.ParkedOnPushWait
                || slot.PushWakeVersion != pending.PushWakeVersion)
            {
                continue;
            }

            slot.ParkedOnPushWait = false;
            slot.PushWakeVersion = unchecked(slot.PushWakeVersion + 1);
            _liveParkedPushWaitCounts[(int)slot.PushWaitStage]--;
            // 即使槽位当前处于暂停态仍放回活跃队列，待恢复后即可立刻消费已完成事件而不丢失唤醒。
            _queues[(int)slot.Stage, (int)slot.Priority].AddLast(slot);
        }
    }

    private void CompactTimerHeapIfNeeded(int stageIndex, int clockIndex)
    {
        var heap = _timerQueues[stageIndex, clockIndex];
        var liveCount = _liveParkedTimerHeapCounts[stageIndex, clockIndex];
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

        var compacted = _timerCompactionBuffer ??= [];
        compacted.Clear();
        while (heap.TryDequeue(out var entry, out var wakeTime))
        {
            if (TryGetSlot(entry.Handle, out var slot)
                && slot.HasParkedTimer
                && !slot.TimerSuspended
                && slot.TimerQueued
                && slot.TimerVersion == entry.TimerVersion
                && (int)slot.TimerStage == stageIndex
                && GetClockIndex(slot.TimerRealtime, slot.TimerIgnorePause) == clockIndex)
            {
                compacted.Add((entry, wakeTime));
            }
        }

        heap.EnqueueRange(compacted);
        compacted.Clear();
    }

    private void SuspendDescendantTimers(CoroutineSlot root)
    {
        if (root.EffectivePaused)
        {
            // 已受暂停祖先影响时，当前槽位与其子树均已计入有效暂停并挂起定时器。
            return;
        }

        root.EffectivePaused = true;
        _effectivePausedCount++;
        SuspendSingleTimer(root);
        if (root.Children is not { Count: > 0 })
        {
            return;
        }

        var stack = _pauseTraversalStack ??= new Stack<CoroutineHandle>();
        stack.Clear();
        foreach (var child in root.Children)
        {
            stack.Push(child);
        }

        try
        {
            while (stack.TryPop(out var handle))
            {
                if (!TryGetSlot(handle, out var descendant) || descendant.EffectivePaused)
                {
                    continue;
                }

                descendant.EffectivePaused = true;
                _effectivePausedCount++;
                SuspendSingleTimer(descendant);
                if (descendant.Children is { Count: > 0 } children)
                {
                    foreach (var child in children)
                    {
                        stack.Push(child);
                    }
                }
            }
        }
        finally
        {
            stack.Clear();
        }
    }

    private void SuspendSingleTimer(CoroutineSlot slot)
    {
        if (!slot.HasParkedTimer || slot.TimerSuspended)
        {
            return;
        }

        var now = _clocks[(int)slot.TimerStage].GetClock(slot.TimerRealtime, slot.TimerIgnorePause);
        slot.TimerRemainingSeconds = Math.Max(0, slot.TimerWakeTime - now);
        if (slot.TimerQueued)
        {
            var stageIndex = (int)slot.TimerStage;
            var clockIndex = GetClockIndex(slot.TimerRealtime, slot.TimerIgnorePause);
            slot.TimerQueued = false;
            _liveParkedTimerCounts[stageIndex]--;
            _liveParkedTimerHeapCounts[stageIndex, clockIndex]--;
            CompactTimerHeapIfNeeded(stageIndex, clockIndex);
        }
        slot.TimerSuspended = true;
        slot.TimerVersion = unchecked(slot.TimerVersion + 1);
    }

    private void ResumeDescendantTimers(CoroutineSlot root)
    {
        if (TryGetSlot(root.Parent, out var parent) && parent.EffectivePaused)
        {
            // 祖先仍处于暂停态，解除当前槽位自身暂停标记后有效暂停态与子树保持不变。
            return;
        }

        if (root.EffectivePaused)
        {
            root.EffectivePaused = false;
            _effectivePausedCount--;
        }

        ResumeSingleTimer(root);
        if (root.Children is not { Count: > 0 })
        {
            return;
        }

        var stack = _pauseTraversalStack ??= new Stack<CoroutineHandle>();
        stack.Clear();
        foreach (var child in root.Children)
        {
            stack.Push(child);
        }

        try
        {
            while (stack.TryPop(out var handle))
            {
                if (!TryGetSlot(handle, out var descendant) || descendant.Paused)
                {
                    continue;
                }

                if (descendant.EffectivePaused)
                {
                    descendant.EffectivePaused = false;
                    _effectivePausedCount--;
                }

                ResumeSingleTimer(descendant);
                if (descendant.Children is { Count: > 0 } children)
                {
                    foreach (var child in children)
                    {
                        stack.Push(child);
                    }
                }
            }
        }
        finally
        {
            stack.Clear();
        }
    }

    private void ResumeSingleTimer(CoroutineSlot slot)
    {
        if (!slot.HasParkedTimer || !slot.TimerSuspended || IsPaused(slot))
        {
            return;
        }

        if (double.IsPositiveInfinity(slot.TimerRemainingSeconds))
        {
            slot.TimerWakeTime = double.PositiveInfinity;
            slot.TimerSuspended = false;
            slot.TimerQueued = false;
            slot.TimerVersion = unchecked(slot.TimerVersion + 1);
            return;
        }

        var stageIndex = (int)slot.TimerStage;
        var clockIndex = GetClockIndex(slot.TimerRealtime, slot.TimerIgnorePause);
        var wakeTime = _clocks[stageIndex].GetClock(slot.TimerRealtime, slot.TimerIgnorePause) + slot.TimerRemainingSeconds;
        slot.TimerWakeTime = wakeTime;
        slot.TimerSuspended = false;
        slot.TimerQueued = true;
        slot.TimerVersion = unchecked(slot.TimerVersion + 1);
        _liveParkedTimerCounts[stageIndex]++;
        _liveParkedTimerHeapCounts[stageIndex, clockIndex]++;
        _timerQueues[stageIndex, clockIndex].Enqueue(new TimerEntry(slot.Handle, slot.TimerVersion), wakeTime);
    }

    private void InstallJoin(CoroutineSlot slot, JoinCoroutine join)
    {
        ValidateJoin(slot, join);
        if (join.IsDone)
        {
            return;
        }
        if (TryGetSlot(join.Handle, out var target))
        {
            slot.WaitTarget = join.Handle;
            (target.Waiters ??= []).Add(slot.Handle);
            slot.ParkedOnWaiter = true;
            _queues[(int)slot.Stage, (int)slot.Priority].Remove(slot);
        }
        else
        {
            join.Complete(_results.GetValueOrDefault(join.Handle));
        }
    }

    /// <summary>
    ///     不可变的跨线程取消回调状态，携带代际句柄以确保旧令牌不会误取消已复用的槽位。
    /// </summary>
    /// <param name="queue">调度器的跨线程待取消队列。</param>
    /// <param name="handle">注册时的代际协程句柄。</param>
    private sealed class PendingKillState(ConcurrentQueue<CoroutineHandle> queue, CoroutineHandle handle)
    {
        /// <summary>接收跨线程取消请求的调度器队列。</summary>
        internal readonly ConcurrentQueue<CoroutineHandle> Queue = queue;

        /// <summary>带代际标识的目标协程句柄，由驱动线程在下一次 <c>Update</c> 中校验并终止。</summary>
        internal readonly CoroutineHandle Handle = handle;
    }

    private void ValidateJoin(CoroutineSlot slot, JoinCoroutine join)
    {
        if (!ReferenceEquals(join.Scheduler, this) || (join.Handle.IsValid && join.Handle.SchedulerId != SchedulerId))
        {
            throw new InvalidOperationException("Coroutine dependencies must use their owning scheduler.");
        }
        if (join.IsDone)
        {
            return;
        }
        if (DependsOn(join.Handle, slot.Handle, []))
        {
            throw new InvalidOperationException("Coroutine wait would create an ownership/dependency cycle.");
        }
    }

    private bool DependsOn(CoroutineHandle handle, CoroutineHandle sought, HashSet<CoroutineHandle> visited)
    {
        if (handle == sought)
        {
            return true;
        }
        if (!visited.Add(handle) || !TryGetSlot(handle, out var slot))
        {
            return false;
        }
        if (slot.WaitTarget.IsValid && DependsOn(slot.WaitTarget, sought, visited))
        {
            return true;
        }
        if (slot.Children != null)
        {
            foreach (var child in slot.Children)
            {
                if (DependsOn(child, sought, visited))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private void EnsureSupportedStage(CoroutineExecutionStage stage)
    {
        ValidateStage(stage);
        if (!_supportedStages.Contains(stage))
        {
            throw new InvalidOperationException($"The host does not drive coroutine phase {stage}.");
        }
    }
}
