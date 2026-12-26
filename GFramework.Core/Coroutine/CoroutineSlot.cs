// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Coroutine;

namespace GFramework.Core.Coroutine;

/// <summary>One live generation; detached from indexes before user cleanup executes and recycled through a bounded pool.</summary>
/// <remarks>热路径遍历与推进字段集中排布在对象前部，冷字段与诊断元数据置于后部以改善缓存行利用率。</remarks>
internal sealed class CoroutineSlot
{
    /// <summary>The identity checked after callbacks and snapshot traversal.</summary>
    internal CoroutineHandle Handle;
    /// <summary>Intrusive active-queue next node.</summary>
    internal CoroutineSlot? Next;
    /// <summary>Intrusive active-queue previous node.</summary>
    internal CoroutineSlot? Prev;
    /// <summary>The current owned wait instruction.</summary>
    internal IYieldInstruction? Waiting;
    /// <summary>The owned iterator, released exactly once.</summary>
    internal IEnumerator<IYieldInstruction>? Enumerator;
    /// <summary>The direct owning flow, if any.</summary>
    internal CoroutineHandle Parent;
    /// <summary>The scheduler update tick during which this slot was last advanced, preventing unbounded same-tick re-entry.</summary>
    internal ulong LastAdvancedTickId;
    /// <summary>Packed boolean state bits to keep hot-path slot memory compact.</summary>
    private CoroutineSlotFlags _flags;
    /// <summary>Current host phase.</summary>
    internal CoroutineExecutionStage Stage;
    /// <summary>Order within the phase.</summary>
    internal CoroutinePriority Priority;

    /// <summary>The common lifetime container.</summary>
    internal CoroutineScope Scope = null!;
    /// <summary>Children joined before successful completion; allocated lazily when the first child starts.</summary>
    internal HashSet<CoroutineHandle>? Children;
    /// <summary>Non-owning observers waiting for this task; allocated lazily when the first waiter attaches.</summary>
    internal HashSet<CoroutineHandle>? Waiters;
    /// <summary>The dependency installed by the current wait.</summary>
    internal CoroutineHandle WaitTarget;
    /// <summary>Lazily created cancellation source for task factories.</summary>
    internal CancellationTokenSource? CancellationSource;
    /// <summary>External registration; its callback only enqueues an identity.</summary>
    internal CancellationTokenRegistration CancellationRegistration;
    /// <summary>Additional factory-provided lifetimes; allocated only when requested.</summary>
    internal List<CancellationTokenRegistration>? AdditionalCancellationRegistrations;
    /// <summary>Intrinsic and additional lifetimes checked on the driver thread before any continuation advances.</summary>
    internal List<CancellationToken>? AdditionalCancellationTokens;
    /// <summary>Token visible to task factories and descendants.</summary>
    internal CancellationToken CancellationToken;
    /// <summary>Monotonic token invalidated whenever a parked timer is suspended, cancelled, or woken.</summary>
    internal int TimerVersion;
    /// <summary>The stage whose clock owns the parked timer.</summary>
    internal CoroutineExecutionStage TimerStage;
    /// <summary>The target monotonic wake time when <see cref="HasParkedTimer" /> is true and <see cref="TimerSuspended" /> is false.</summary>
    internal double TimerWakeTime;
    /// <summary>Remaining seconds saved while a parked timer is suspended.</summary>
    internal double TimerRemainingSeconds;
    /// <summary>Monotonic token invalidated whenever a push-mode wait is cancelled, replaced, or woken.</summary>
    internal int PushWakeVersion;
    /// <summary>The stage counter that owns the current parked push wait.</summary>
    internal CoroutineExecutionStage PushWaitStage;
    /// <summary>Optional race group notified immediately upon child finalization to cancel siblings.</summary>
    internal CoroutineRaceGroup? RaceGroup;
    /// <summary>Termination deferred until executing code unwinds.</summary>
    internal CoroutineResult? PendingResult;
    /// <summary>Child failure behavior, independent of the container's peer policy.</summary>
    internal CoroutineFailurePolicy ChildFailurePolicy = CoroutineFailurePolicy.FailFast;
    /// <summary>Diagnostic label without lifetime semantics.</summary>
    internal string? Tag;
    /// <summary>Batch-management label without lifetime semantics.</summary>
    internal string? Group;
    /// <summary>Monotonic wall-clock lifetime origin.</summary>
    internal long StartedTimestamp;
    /// <summary>Cumulative time spent inside iterator and instruction code.</summary>
    internal double ExecutionTimeMs;

    /// <summary>Whether this slot currently belongs to its phase/priority active queue.</summary>
    internal bool InActiveQueue
    {
        get => GetFlag(CoroutineSlotFlags.InActiveQueue);
        set => SetFlag(CoroutineSlotFlags.InActiveQueue, value);
    }

    /// <summary>Whether this slot is currently parked on a live coroutine wait target instead of sitting in an active queue.</summary>
    internal bool ParkedOnWaiter
    {
        get => GetFlag(CoroutineSlotFlags.ParkedOnWaiter);
        set => SetFlag(CoroutineSlotFlags.ParkedOnWaiter, value);
    }

    /// <summary>Whether this slot owns a parked timer wait (either scheduled in a heap or suspended while paused).</summary>
    internal bool HasParkedTimer
    {
        get => GetFlag(CoroutineSlotFlags.HasParkedTimer);
        set => SetFlag(CoroutineSlotFlags.HasParkedTimer, value);
    }

    /// <summary>Whether the parked timer is currently suspended due to this slot or an ancestor being paused.</summary>
    internal bool TimerSuspended
    {
        get => GetFlag(CoroutineSlotFlags.TimerSuspended);
        set => SetFlag(CoroutineSlotFlags.TimerSuspended, value);
    }

    /// <summary>Whether a live heap entry for the current <see cref="TimerVersion" /> is counted in the scheduler's stage counter.</summary>
    internal bool TimerQueued
    {
        get => GetFlag(CoroutineSlotFlags.TimerQueued);
        set => SetFlag(CoroutineSlotFlags.TimerQueued, value);
    }

    /// <summary>Whether the parked timer uses the unscaled realtime clock.</summary>
    internal bool TimerRealtime
    {
        get => GetFlag(CoroutineSlotFlags.TimerRealtime);
        set => SetFlag(CoroutineSlotFlags.TimerRealtime, value);
    }

    /// <summary>Whether the parked timer uses the pause-ignoring clock.</summary>
    internal bool TimerIgnorePause
    {
        get => GetFlag(CoroutineSlotFlags.TimerIgnorePause);
        set => SetFlag(CoroutineSlotFlags.TimerIgnorePause, value);
    }

    /// <summary>Whether host pause leaves this task running.</summary>
    internal bool IgnorePause
    {
        get => GetFlag(CoroutineSlotFlags.IgnorePause);
        set => SetFlag(CoroutineSlotFlags.IgnorePause, value);
    }

    /// <summary>Independent pause request, preserved when an ancestor resumes.</summary>
    internal bool Paused
    {
        get => GetFlag(CoroutineSlotFlags.Paused);
        set => SetFlag(CoroutineSlotFlags.Paused, value);
    }

    /// <summary>Whether user code is currently on the stack.</summary>
    internal bool Executing
    {
        get => GetFlag(CoroutineSlotFlags.Executing);
        set => SetFlag(CoroutineSlotFlags.Executing, value);
    }

    /// <summary>Whether the iterator has ended and is joining children.</summary>
    internal bool BodyCompleted
    {
        get => GetFlag(CoroutineSlotFlags.BodyCompleted);
        set => SetFlag(CoroutineSlotFlags.BodyCompleted, value);
    }

    /// <summary>Whether descendants have received the terminal cancellation request.</summary>
    internal bool ChildrenCancellationRequested
    {
        get => GetFlag(CoroutineSlotFlags.ChildrenCancellationRequested);
        set => SetFlag(CoroutineSlotFlags.ChildrenCancellationRequested, value);
    }

    /// <summary>Whether the flow's asynchronous operation token has been cancelled.</summary>
    internal bool CancellationRequested
    {
        get => GetFlag(CoroutineSlotFlags.CancellationRequested);
        set => SetFlag(CoroutineSlotFlags.CancellationRequested, value);
    }

    /// <summary>Whether this slot is currently parked on a push-mode wait instruction.</summary>
    internal bool ParkedOnPushWait
    {
        get => GetFlag(CoroutineSlotFlags.ParkedOnPushWait);
        set => SetFlag(CoroutineSlotFlags.ParkedOnPushWait, value);
    }

    /// <summary>Whether this slot is effectively paused via its own <see cref="Paused" /> flag or a paused ancestor.</summary>
    internal bool EffectivePaused
    {
        get => GetFlag(CoroutineSlotFlags.EffectivePaused);
        set => SetFlag(CoroutineSlotFlags.EffectivePaused, value);
    }

    /// <summary>
    ///     重置所有字段并清空全部引用，避免池化槽位泄露枚举器、委托、作用域或集合引用。
    /// </summary>
    internal void Reset()
    {
        Handle = default;
        Next = null;
        Prev = null;
        Waiting = null;
        Enumerator = null;
        Parent = default;
        LastAdvancedTickId = 0;
        _flags = CoroutineSlotFlags.None;
        Stage = default;
        Priority = default;
        Scope = null!;
        ResetCollections();
        WaitTarget = default;
        CancellationSource = null;
        CancellationRegistration = default;
        CancellationToken = default;
        TimerVersion = unchecked(TimerVersion + 1);
        TimerStage = default;
        TimerWakeTime = 0;
        TimerRemainingSeconds = 0;
        PushWakeVersion = unchecked(PushWakeVersion + 1);
        PushWaitStage = default;
        RaceGroup = null;
        PendingResult = null;
        ChildFailurePolicy = CoroutineFailurePolicy.FailFast;
        Tag = null;
        Group = null;
        StartedTimestamp = 0;
        ExecutionTimeMs = 0;
    }

    private bool GetFlag(CoroutineSlotFlags flag) => (_flags & flag) != CoroutineSlotFlags.None;

    private void SetFlag(CoroutineSlotFlags flag, bool value)
    {
        if (value)
        {
            _flags |= flag;
        }
        else
        {
            _flags &= ~flag;
        }
    }

    private void ResetCollections()
    {
        // Both sets store CoroutineHandle value types (no managed references) and are empty after finalization;
        // clearing preserves small allocations across pooled reuse for nested coroutines.
        Children?.Clear();
        Waiters?.Clear();
        AdditionalCancellationRegistrations = null;
        AdditionalCancellationTokens = null;
    }
}
