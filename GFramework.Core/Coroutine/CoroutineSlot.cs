// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Coroutine;

namespace GFramework.Core.Coroutine;

/// <summary>One live generation; detached from indexes before user cleanup executes and recycled through a bounded pool.</summary>
internal sealed class CoroutineSlot
{
    private const int RetainedHashSetCapacityLimit = 64;

    /// <summary>The identity checked after callbacks and snapshot traversal.</summary>
    internal CoroutineHandle Handle;
    /// <summary>The owned iterator, released exactly once.</summary>
    internal IEnumerator<IYieldInstruction>? Enumerator;
    /// <summary>The current owned wait instruction.</summary>
    internal IYieldInstruction? Waiting;
    /// <summary>The common lifetime container.</summary>
    internal CoroutineScope Scope = null!;
    /// <summary>The direct owning flow, if any.</summary>
    internal CoroutineHandle Parent;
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
    /// <summary>Intrusive active-queue previous node.</summary>
    internal CoroutineSlot? Prev;
    /// <summary>Intrusive active-queue next node.</summary>
    internal CoroutineSlot? Next;
    /// <summary>Whether this slot currently belongs to its phase/priority active queue.</summary>
    internal bool InActiveQueue;
    /// <summary>Whether this slot is currently parked on a live coroutine wait target instead of sitting in an active queue.</summary>
    internal bool ParkedOnWaiter;
    /// <summary>Monotonic token invalidated whenever a parked timer is suspended, cancelled, or woken.</summary>
    internal int TimerVersion;
    /// <summary>Whether this slot owns a parked timer wait (either scheduled in a heap or suspended while paused).</summary>
    internal bool HasParkedTimer;
    /// <summary>Whether the parked timer is currently suspended due to this slot or an ancestor being paused.</summary>
    internal bool TimerSuspended;
    /// <summary>Whether a live heap entry for the current <see cref="TimerVersion" /> is counted in the scheduler's stage counter.</summary>
    internal bool TimerQueued;
    /// <summary>Whether the parked timer uses the unscaled realtime clock.</summary>
    internal bool TimerRealtime;
    /// <summary>Whether the parked timer uses the pause-ignoring clock.</summary>
    internal bool TimerIgnorePause;
    /// <summary>The stage whose clock owns the parked timer.</summary>
    internal CoroutineExecutionStage TimerStage;
    /// <summary>The target monotonic wake time when <see cref="HasParkedTimer" /> is true and <see cref="TimerSuspended" /> is false.</summary>
    internal double TimerWakeTime;
    /// <summary>Remaining seconds saved while a parked timer is suspended.</summary>
    internal double TimerRemainingSeconds;
    /// <summary>Current host phase.</summary>
    internal CoroutineExecutionStage Stage;
    /// <summary>Order within the phase.</summary>
    internal CoroutinePriority Priority;
    /// <summary>Whether host pause leaves this task running.</summary>
    internal bool IgnorePause;
    /// <summary>Independent pause request, preserved when an ancestor resumes.</summary>
    internal bool Paused;
    /// <summary>Whether user code is currently on the stack.</summary>
    internal bool Executing;
    /// <summary>Whether the iterator has ended and is joining children.</summary>
    internal bool BodyCompleted;
    /// <summary>Termination deferred until executing code unwinds.</summary>
    internal CoroutineResult? PendingResult;
    /// <summary>Whether descendants have received the terminal cancellation request.</summary>
    internal bool ChildrenCancellationRequested;
    /// <summary>Whether the flow's asynchronous operation token has been cancelled.</summary>
    internal bool CancellationRequested;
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

    /// <summary>
    ///     重置所有字段并清空全部引用，避免池化槽位泄露枚举器、委托、作用域或集合引用。
    /// </summary>
    internal void Reset()
    {
        Handle = default;
        Enumerator = null;
        Waiting = null;
        Scope = null!;
        Parent = default;
        ResetCollections();
        WaitTarget = default;
        CancellationSource = null;
        CancellationRegistration = default;
        CancellationToken = default;
        Prev = null;
        Next = null;
        InActiveQueue = false;
        ParkedOnWaiter = false;
        TimerVersion = unchecked(TimerVersion + 1);
        HasParkedTimer = false;
        TimerSuspended = false;
        TimerQueued = false;
        TimerRealtime = false;
        TimerIgnorePause = false;
        TimerStage = default;
        TimerWakeTime = 0;
        TimerRemainingSeconds = 0;
        Stage = default;
        Priority = default;
        IgnorePause = false;
        Paused = false;
        Executing = false;
        BodyCompleted = false;
        PendingResult = null;
        ChildrenCancellationRequested = false;
        CancellationRequested = false;
        ChildFailurePolicy = CoroutineFailurePolicy.FailFast;
        Tag = null;
        Group = null;
        StartedTimestamp = 0;
        ExecutionTimeMs = 0;
    }

    private void ResetCollections()
    {
        if (Children is { } children)
        {
            if (children.Count > RetainedHashSetCapacityLimit)
            {
                Children = null;
            }
            else
            {
                children.Clear();
            }
        }

        if (Waiters is { } waiters)
        {
            if (waiters.Count > RetainedHashSetCapacityLimit)
            {
                Waiters = null;
            }
            else
            {
                waiters.Clear();
            }
        }

        AdditionalCancellationRegistrations = null;
        AdditionalCancellationTokens = null;
    }
}
