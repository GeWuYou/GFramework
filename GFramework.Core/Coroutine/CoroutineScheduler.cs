// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine.Instructions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Core.Coroutine;

/// <summary>
/// Single-driver coroutine runtime with explicit flow ownership and host phases. Control and update APIs belong to the construction thread;
/// only cancellation-token callbacks may enter from other threads, and they merely enqueue identities for the next host update.
/// </summary>
/// <remarks>Iteration snapshots contain generation-bearing handles, so callbacks may start, stop, or clear tasks safely. Update itself is never reentrant.</remarks>
public sealed partial class CoroutineScheduler : IDisposable
{
    private const int CompletionHistoryLimit = 1024;
    private const int SlotPoolLimit = 1024;
    private static long _nextSchedulerId;
    private readonly ITimeSource _timeSource;
    private readonly ITimeSource _realtimeTimeSource;
    private readonly ILogger _logger;
    private readonly int _driverThreadId = System.Environment.CurrentManagedThreadId;
    private readonly HashSet<CoroutineExecutionStage> _supportedStages;
    private readonly List<CoroutineSlot?> _slots;
    private readonly List<ulong> _generations;
    private readonly Stack<int> _freeSlots = new();
    private readonly Stack<CoroutineSlot> _slotPool = new();
    private readonly Dictionary<CoroutineHandle, CoroutineSlot> _active = [];
    private readonly CoroutineSlotQueue[,] _queues = new CoroutineSlotQueue[3, 5];
    private readonly PriorityQueue<TimerEntry, double>[,] _timerQueues = new PriorityQueue<TimerEntry, double>[3, 4];
    private readonly StageClocks[] _clocks = new StageClocks[3];
    private readonly int[] _stageCounts = new int[3];
    private readonly int[,] _stagePauseCounts = new int[3, 2];
    private static readonly Action<object?> PendingPushWakeCallback = static state =>
    {
        var pending = (PendingPushWakeState)state!;
        pending.Queue.Enqueue(new PendingPushWake(pending.Handle, pending.PushWakeVersion));
    };
    private readonly int[] _liveParkedTimerCounts = new int[3];
    private readonly int[,] _liveParkedTimerHeapCounts = new int[3, 4];
    private readonly int[] _liveParkedPushWaitCounts = new int[3];
    private List<(TimerEntry Entry, double WakeTime)>? _timerCompactionBuffer;
    private readonly List<CoroutineHandle> _updateSnapshot;
    private readonly List<CoroutineHandle> _wokenWaiters = [];
    private readonly Queue<CoroutineHandle> _prewarm = new();
    private readonly Queue<CoroutineHandle> _terminations = new();
    private readonly ConcurrentQueue<CoroutineHandle> _pendingKills = new();
    private readonly ConcurrentQueue<PendingPushWake> _pendingPushWakes = new();
    private readonly Dictionary<CoroutineHandle, CoroutineResult> _results = [];
    private readonly Queue<CoroutineHandle> _resultOrder = new();
    private readonly Dictionary<CoroutineHandle, TaskCompletionSource<CoroutineResult>> _resultSources = [];
    private readonly Dictionary<CoroutineHandle, TaskCompletionSource<CoroutineCompletionStatus>> _statusSources = [];
    private readonly CoroutineStatistics? _statistics;
    private Dictionary<string, HashSet<CoroutineHandle>>? _tagIndex;
    private Dictionary<string, HashSet<CoroutineHandle>>? _groupIndex;
    private Dictionary<string, double>? _groupTimeScales;
    private bool _updating;
    private bool _inUpdateLoop;
    private CoroutineExecutionStage _currentUpdateStage;
    private ulong _updateTickId;
    private Stack<CoroutineHandle>? _pauseTraversalStack;
    private bool _prewarming;
    private bool _clearing;
    private int _executingCount;
    private bool _processingTerminations;

    /// <summary>Creates a runtime. The default host supports only its default phase; multi-phase hosts explicitly declare all phases they drive.</summary>
    /// <param name="timeSource">Scaled source used by the parameterless update API.</param>
    /// <param name="initialCapacity">Initial retained slot capacity, including zero.</param>
    /// <param name="enableStatistics">Enables timing and counter diagnostics.</param>
    /// <param name="realtimeTimeSource">Unscaled source; omitted sources reuse the scaled source.</param>
    /// <param name="executionStage">Default initial phase and parameterless update phase.</param>
    /// <param name="logger">Failure logger; omitted loggers discard output.</param>
    /// <param name="supportedStages">The nonempty host phase set, including the default phase.</param>
    public CoroutineScheduler(ITimeSource timeSource, int initialCapacity = 256, bool enableStatistics = false,
        ITimeSource? realtimeTimeSource = null, CoroutineExecutionStage executionStage = CoroutineExecutionStage.Update,
        ILogger? logger = null, IReadOnlyCollection<CoroutineExecutionStage>? supportedStages = null)
    {
        ArgumentNullException.ThrowIfNull(timeSource);
        ArgumentOutOfRangeException.ThrowIfNegative(initialCapacity);
        ValidateStage(executionStage);
        _timeSource = timeSource;
        _realtimeTimeSource = realtimeTimeSource ?? timeSource;
        _logger = logger ?? NullLogger.Instance;
        ExecutionStage = executionStage;
        _supportedStages = supportedStages == null ? [executionStage]
            : [.. supportedStages];
        if (!_supportedStages.Contains(executionStage))
        {
            throw new ArgumentException("The default phase must be supported.", nameof(supportedStages));
        }
        foreach (var stage in _supportedStages)
        {
            ValidateStage(stage);
        }
        _slots = new List<CoroutineSlot?>(initialCapacity);
        _generations = new List<ulong>(initialCapacity);
        _updateSnapshot = new List<CoroutineHandle>(initialCapacity);
        for (var phase = 0; phase < 3; phase++)
        {
            for (var clock = 0; clock < 4; clock++)
            {
                _timerQueues[phase, clock] = new PriorityQueue<TimerEntry, double>();
            }
        }
        InitializeAsyncTimerQueues();
        SchedulerId = Interlocked.Increment(ref _nextSchedulerId);
        _statistics = enableStatistics ? new CoroutineStatistics() : null;
        RootScope = new CoroutineScope(this, CoroutineFailurePolicy.Supervisor);
    }

    /// <summary>Stable owner identity used by host-side handle routing.</summary>
    public long SchedulerId
    {
        get;
    }
    /// <summary>Whether the runtime is closed to new work and host advancement; retained outcomes remain readable.</summary>
    public bool IsDisposed
    {
        get; private set;
    }
    /// <summary>Default initial and parameterless-update phase.</summary>
    public CoroutineExecutionStage ExecutionStage
    {
        get;
    }
    /// <summary>Scaled delta from the most recent host advancement.</summary>
    public double DeltaTime
    {
        get; private set;
    }
    /// <summary>Unscaled delta from the most recent host advancement.</summary>
    public double RealtimeDeltaTime
    {
        get; private set;
    }
    /// <summary>Independent task container; one root failure never cancels other roots.</summary>
    public CoroutineScope RootScope
    {
        get;
    }
    /// <summary>Number of live tasks, including parents joining their children.</summary>
    public int ActiveCoroutineCount => _active.Count;
    /// <summary>Retained slot storage capacity, governed by concurrent peak demand rather than lifetime starts.</summary>
    public int SlotCapacity => _slots.Capacity;
    /// <summary>High-water number of allocated slots, including currently free reusable slots.</summary>
    public int AllocatedSlotCount => _slots.Count;
    /// <summary>Optional diagnostics. Snapshot queries themselves are not allocation-free operations.</summary>
    public ICoroutineStatistics? Statistics => _statistics;
    /// <summary>Raised on the driver thread after a failure has been retained; each subscriber is isolated.</summary>
    public event EventHandler<CoroutineExceptionEventArgs>? OnCoroutineException;
    /// <summary>Raised on the driver thread after terminal cleanup and result publication; subscriber failures are logged.</summary>
    public event EventHandler<CoroutineFinishedEventArgs>? OnCoroutineFinished;

    /// <summary>Creates an independent lifetime container. Use Supervisor for node/scene containers and FailFast for one operation.</summary>
    /// <param name="policy">Immutable peer failure behavior.</param>
    /// <returns>An empty container owned by this scheduler.</returns>
    public CoroutineScope CreateScope(CoroutineFailurePolicy policy = CoroutineFailurePolicy.FailFast)
    {
        AssertDriverThread();
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        if (policy is not (CoroutineFailurePolicy.FailFast or CoroutineFailurePolicy.Supervisor))
        {
            throw new ArgumentOutOfRangeException(nameof(policy));
        }
        return new CoroutineScope(this, policy);
    }

    /// <summary>Runs an independently owned iterator, advancing synchronously to its first wait.</summary>
    /// <param name="coroutine">Iterator transferred to the runtime.</param>
    /// <param name="tag">Diagnostic label.</param>
    /// <param name="priority">FIFO priority within its phase.</param>
    /// <param name="group">Batch-management label.</param>
    /// <param name="cancellationToken">External lifetime cancellation.</param>
    /// <param name="stage">Initial phase, or the default phase.</param>
    /// <param name="ignorePause">Whether host pause leaves this task running.</param>
    /// <param name="childFailurePolicy">Failure behavior for the task's owned children.</param>
    /// <returns>A generation-bearing identity, or default for null/already-cancelled input.</returns>
    [SuppressMessage("Design", "CA1068:CancellationToken parameters must come last",
        Justification = "Preserve the published positional parameter order; reordering would break source and binary consumers.")]
    public CoroutineHandle Run(IEnumerator<IYieldInstruction>? coroutine, string? tag = null,
        CoroutinePriority priority = CoroutinePriority.Normal, string? group = null,
        CancellationToken cancellationToken = default, CoroutineExecutionStage? stage = null,
        bool ignorePause = false, CoroutineFailurePolicy childFailurePolicy = CoroutineFailurePolicy.FailFast)
        => RootScope.Run(coroutine, tag, priority, group, cancellationToken, stage, ignorePause, childFailurePolicy);

    /// <summary>Runs a flow factory with explicit access to child ownership.</summary>
    /// <param name="factory">Factory invoked on the driver thread.</param>
    /// <param name="tag">Diagnostic label.</param>
    /// <param name="priority">FIFO priority.</param>
    /// <param name="group">Batch-management label.</param>
    /// <param name="cancellationToken">External lifetime cancellation.</param>
    /// <param name="stage">Initial phase.</param>
    /// <param name="ignorePause">Whether host pause leaves this task running.</param>
    /// <param name="childFailurePolicy">Failure behavior for owned children.</param>
    /// <returns>The new flow's identity, including synchronous failures.</returns>
    [SuppressMessage("Design", "CA1068:CancellationToken parameters must come last",
        Justification = "Preserve the published positional parameter order; reordering would break source and binary consumers.")]
    public CoroutineHandle Run(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, string? tag = null,
        CoroutinePriority priority = CoroutinePriority.Normal, string? group = null,
        CancellationToken cancellationToken = default, CoroutineExecutionStage? stage = null,
        bool ignorePause = false, CoroutineFailurePolicy childFailurePolicy = CoroutineFailurePolicy.FailFast)
        => RootScope.Run(factory, tag, priority, group, cancellationToken, stage, ignorePause, childFailurePolicy);

    /// <summary>Whether the exact generation remains owned by this runtime.</summary>
    public bool IsCoroutineAlive(CoroutineHandle handle) => TryGetSlot(handle, out _);

    /// <summary>Reads a retained immutable outcome; terminal history is bounded to 1024 entries.</summary>
    public bool TryGetResult(CoroutineHandle handle, out CoroutineResult result) => _results.TryGetValue(handle, out result);

    /// <summary>Reads a retained terminal status.</summary>
    public bool TryGetCompletionStatus(CoroutineHandle handle, out CoroutineCompletionStatus status)
    {
        var found = TryGetResult(handle, out var result);
        status = result.Status;
        return found;
    }

    /// <summary>Obtains a lazily allocated completion task; a task obtained while alive survives history eviction.</summary>
    public Task<CoroutineResult> WaitForResultAsync(CoroutineHandle handle)
    {
        AssertDriverThread();
        if (_resultSources.TryGetValue(handle, out var source))
        {
            return source.Task;
        }
        if (!IsCoroutineAlive(handle))
        {
            return Task.FromResult(_results.GetValueOrDefault(handle));
        }
        source = new TaskCompletionSource<CoroutineResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        _resultSources.Add(handle, source);
        return source.Task;
    }

    /// <summary>Obtains the terminal-status task without allocating task objects for unobserved coroutines.</summary>
    public Task<CoroutineCompletionStatus> WaitForCompletionAsync(CoroutineHandle handle)
    {
        AssertDriverThread();
        if (_statusSources.TryGetValue(handle, out var source))
        {
            return source.Task;
        }
        if (!IsCoroutineAlive(handle))
        {
            return Task.FromResult(_results.GetValueOrDefault(handle).Status);
        }
        source = new TaskCompletionSource<CoroutineCompletionStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        _statusSources.Add(handle, source);
        return source.Task;
    }

    /// <summary>Creates a non-owning wait which exposes an outcome without propagating it.</summary>
    public JoinCoroutine Join(CoroutineHandle handle)
    {
        var join = new JoinCoroutine(this, handle);
        CaptureCompletedJoin(join, handle);
        return join;
    }
    /// <summary>Creates a non-owning wait which propagates failure and cancellation to its awaiting flow.</summary>
    public AwaitCoroutine Await(CoroutineHandle handle)
    {
        var join = new AwaitCoroutine(this, handle);
        CaptureCompletedJoin(join, handle);
        return join;
    }

    private void CaptureCompletedJoin(JoinCoroutine join, CoroutineHandle handle)
    {
        if (!IsCoroutineAlive(handle) && (!handle.IsValid || handle.SchedulerId == SchedulerId))
        {
            join.Complete(_results.GetValueOrDefault(handle));
        }
    }

    /// <summary>Returns an allocating diagnostic snapshot of all active tasks.</summary>
    public IReadOnlyList<CoroutineSnapshot> GetActiveSnapshots() => [.. _active.Values.Select(CreateSnapshot)];

    /// <summary>
    ///     以零分配方式判断指定宿主阶段当前是否存在待推进的活跃协程、定时等待或异步帧等待。
    /// </summary>
    /// <param name="stage">要检查的宿主阶段。</param>
    /// <returns>若该阶段至少存在一项活跃、定时或异步等待工作则返回 <see langword="true" />。</returns>
    public bool HasStageWork(CoroutineExecutionStage stage)
    {
        ValidateStage(stage);
        var stageIndex = (int)stage;
        for (var priority = 0; priority < 5; priority++)
        {
            if (_queues[stageIndex, priority].Count > 0)
            {
                return true;
            }
        }

        if (_liveParkedTimerCounts[stageIndex] > 0
            || (_liveParkedPushWaitCounts[stageIndex] > 0 && !_pendingPushWakes.IsEmpty)
            || !_pendingKills.IsEmpty
            || !_pendingAsyncCancels.IsEmpty)
        {
            return true;
        }

        return HasAsyncStageWork(stageIndex);
    }

    /// <summary>
    ///     以零分配 O(1) 方式统计指定宿主阶段中的活跃协程数量。
    /// </summary>
    /// <param name="stage">要统计的宿主阶段。</param>
    /// <param name="ignorePause">可选暂停策略过滤条件；为 <see langword="null" /> 时统计全部协程。</param>
    /// <returns>匹配的活跃协程数量。</returns>
    public int CountCoroutines(CoroutineExecutionStage stage, bool? ignorePause = null)
    {
        ValidateStage(stage);
        var stageIndex = (int)stage;
        return ignorePause switch
        {
            null => _stageCounts[stageIndex],
            false => _stagePauseCounts[stageIndex, 0],
            true => _stagePauseCounts[stageIndex, 1],
        };
    }

    /// <summary>Reads an exact live generation's current phase, ownership and wait state.</summary>
    public bool TryGetSnapshot(CoroutineHandle handle, out CoroutineSnapshot snapshot)
    {
        if (TryGetSlot(handle, out var slot))
        {
            snapshot = CreateSnapshot(slot);
            return true;
        }
        snapshot = default;
        return false;
    }

    /// <summary>Sets the task's own pause request; descendants inherit it without losing their independent requests.</summary>
    public bool Pause(CoroutineHandle handle) => SetPaused(handle, paused: true);
    /// <summary>Clears only the task's own pause request.</summary>
    public bool Resume(CoroutineHandle handle) => SetPaused(handle, paused: false);

    /// <summary>Cancels a task and its owned descendants; executing user code unwinds before disposal.</summary>
    public bool Kill(CoroutineHandle handle)
    {
        AssertDriverThread();
        if (!TryGetSlot(handle, out var slot))
        {
            return false;
        }
        RequestTermination(slot, new CoroutineResult(CoroutineCompletionStatus.Cancelled));
        RefreshStatistics();
        return true;
    }

    /// <summary>Pauses independently labelled group members.</summary>
    public int PauseGroup(string group) => ChangeIndexed(_groupIndex, group, isGroup: true, BulkSlotAction.Pause);
    /// <summary>Resumes independently labelled group members.</summary>
    public int ResumeGroup(string group) => ChangeIndexed(_groupIndex, group, isGroup: true, BulkSlotAction.Resume);
    /// <summary>Cancels group members and their descendants.</summary>
    public int KillGroup(string group) => ChangeIndexed(_groupIndex, group, isGroup: true, BulkSlotAction.Kill);
    /// <summary>Counts live group members without assigning ownership semantics to the label.</summary>
    public int GetGroupCount(string group)
    {
        if (group == null)
        {
            var count = 0;
            foreach (var slot in _active.Values)
            {
                if (slot.Group == null)
                {
                    count++;
                }
            }

            return count;
        }

        return _groupIndex != null && _groupIndex.TryGetValue(group, out var handles) ? handles.Count : 0;
    }
    /// <summary>Cancels tagged tasks and their descendants.</summary>
    public int KillByTag(string tag) => ChangeIndexed(_tagIndex, tag, isGroup: false, BulkSlotAction.Kill);

    /// <summary>
    ///     设置指定分组的时间缩放倍率；倍率为 <c>1.0</c> 时恢复默认最小堆定时停泊，非 <c>1.0</c> 时将缩放定时等待迁出最小堆按组倍率推进。
    /// </summary>
    /// <param name="group">非空分组名称。</param>
    /// <param name="timeScale">有限且非负的时间倍率。</param>
    /// <exception cref="ArgumentNullException"><paramref name="group" /> 为 <see langword="null" />。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeScale" /> 为负数、无穷大或 <see cref="double.NaN" />。</exception>
    /// <remarks>仅影响非 <see cref="WaitForSecondsRealtime" /> 的等待指令；必须在调度器驱动线程调用。</remarks>
    public void SetGroupTimeScale(string group, double timeScale)
    {
        AssertDriverThread();
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        ArgumentNullException.ThrowIfNull(group);
        if (!double.IsFinite(timeScale) || timeScale < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(timeScale),
                "Group time scale must be finite and nonnegative.");
        }

        var previousScale = GetGroupTimeScaleCore(group);
        if (timeScale == 1.0)
        {
            if (_groupTimeScales != null)
            {
                _groupTimeScales.Remove(group);
                if (_groupTimeScales.Count == 0)
                {
                    _groupTimeScales = null;
                }
            }
        }
        else
        {
            (_groupTimeScales ??= new Dictionary<string, double>(StringComparer.Ordinal))[group] = timeScale;
        }

        if (previousScale == 1.0 && timeScale != 1.0)
        {
            TransitionGroupTimersToActive(group);
        }
        else if (previousScale != 1.0 && timeScale == 1.0)
        {
            TransitionGroupTimersToHeap(group);
        }
    }

    /// <summary>
    ///     获取指定分组当前配置的时间缩放倍率；未单独配置时返回 <c>1.0</c>。
    /// </summary>
    /// <param name="group">非空分组名称。</param>
    /// <returns>分组时间缩放倍率。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="group" /> 为 <see langword="null" />。</exception>
    public double GetGroupTimeScale(string group)
    {
        AssertDriverThread();
        ArgumentNullException.ThrowIfNull(group);
        return GetGroupTimeScaleCore(group);
    }

    /// <summary>
    ///     将指定分组的时间缩放倍率重置为默认 <c>1.0</c>，并将该分组下受缩放影响的活动定时等待重新停泊回最小堆。
    /// </summary>
    /// <param name="group">非空分组名称。</param>
    /// <exception cref="ArgumentNullException"><paramref name="group" /> 为 <see langword="null" />。</exception>
    public void ResetGroupTimeScale(string group) => SetGroupTimeScale(group, 1.0);

    /// <summary>Installs a real non-owning dependency. Self, cyclic and cross-runtime dependencies are rejected.</summary>
    public void WaitForCoroutine(CoroutineHandle current, CoroutineHandle target)
    {
        AssertDriverThread();
        if (current == target)
        {
            throw new InvalidOperationException("A coroutine cannot wait for itself.");
        }
        if (TryGetSlot(current, out var slot))
        {
            if (slot.Executing)
            {
                throw new InvalidOperationException("An executing task cannot have its wait externally replaced.");
            }
            var join = Join(target);
            ValidateJoin(slot, join);
            try
            {
                ReleaseWait(slot);
                if (TryGetSlot(current, out var liveSlot))
                {
                    liveSlot.Waiting = join;
                    InstallJoin(liveSlot, join);
                    if (!liveSlot.ParkedOnWaiter && !liveSlot.HasParkedTimer && !liveSlot.ParkedOnPushWait)
                    {
                        _queues[(int)liveSlot.Stage, (int)liveSlot.Priority].AddLast(liveSlot);
                    }
                }
            }
            catch (Exception exception)
            {
                // Re-resolve by handle: a custom wait's Dispose may have killed and recycled this slot before throwing.
                if (TryGetSlot(current, out var liveSlot))
                {
                    RequestTermination(liveSlot, new CoroutineResult(CoroutineCompletionStatus.Faulted, exception));
                }
                throw;
            }
        }
    }

    /// <summary>Cancels the current task set; cleanup callbacks cannot add work while the clear operation is active.</summary>
    public int Clear()
    {
        AssertDriverThread();
        if (_clearing)
        {
            return 0;
        }

        var count = _active.Count;
        if (count == 0)
        {
            return 0;
        }

        var handles = ArrayPool<CoroutineHandle>.Shared.Rent(count);
        _clearing = true;
        try
        {
            var index = 0;
            foreach (var handle in _active.Keys)
            {
                handles[index++] = handle;
            }

            for (var i = 0; i < count; i++)
            {
                Kill(handles[i]);
            }
        }
        finally
        {
            _clearing = false;
            ArrayPool<CoroutineHandle>.Shared.Return(handles);
        }

        RefreshStatistics();
        return count;
    }

    /// <summary>Closes the runtime before cancelling tasks, preventing cleanup callbacks from launching replacement work in any scope.</summary>
    public void Dispose()
    {
        AssertDriverThread();
        if (IsDisposed)
        {
            return;
        }
        IsDisposed = true;
        RootScope.Dispose();
        Clear();
        CancelAllAsyncWaiters();
        while (_pendingPushWakes.TryDequeue(out _))
        {
        }
    }

    /// <summary>Enforces the single-driver contract before state-changing operations.</summary>
    internal void AssertDriverThread()
    {
        if (System.Environment.CurrentManagedThreadId != _driverThreadId)
        {
            throw new InvalidOperationException("Coroutine control APIs must run on the scheduler's driver thread.");
        }
    }

    private static void ValidateStage(CoroutineExecutionStage stage)
    {
        if (stage is < CoroutineExecutionStage.Update or > CoroutineExecutionStage.Deferred)
        {
            throw new ArgumentOutOfRangeException(nameof(stage));
        }
    }

    private bool TryGetSlot(CoroutineHandle handle, out CoroutineSlot slot)
    {
        if (handle.SchedulerId == SchedulerId && handle.Generation != 0 && handle.SlotIndex >= 0 && handle.SlotIndex < _slots.Count
            && _slots[handle.SlotIndex] is { } candidate && candidate.Handle == handle)
        {
            slot = candidate;
            return true;
        }
        slot = null!;
        return false;
    }

    private bool SetPaused(CoroutineHandle handle, bool paused)
    {
        AssertDriverThread();
        if (!TryGetSlot(handle, out var slot) || slot.Paused == paused)
        {
            return false;
        }
        slot.Paused = paused;
        if (paused)
        {
            SuspendDescendantTimers(slot);
        }
        else
        {
            ResumeDescendantTimers(slot);
        }
        RefreshStatistics();
        return true;
    }

    private int ChangeIndexed(Dictionary<string, HashSet<CoroutineHandle>>? index, string? key,
        bool isGroup, BulkSlotAction action)
    {
        AssertDriverThread();
        if (key == null)
        {
            return ChangeMatching(isGroup, action);
        }

        if (index == null || !index.TryGetValue(key, out var set) || set.Count == 0)
        {
            return 0;
        }

        var count = set.Count;
        var handles = ArrayPool<CoroutineHandle>.Shared.Rent(count);
        try
        {
            set.CopyTo(handles);
            var changed = 0;
            for (var i = 0; i < count; i++)
            {
                if (ApplyBulkAction(handles[i], action))
                {
                    changed++;
                }
            }

            return changed;
        }
        finally
        {
            ArrayPool<CoroutineHandle>.Shared.Return(handles);
        }
    }

    private bool ApplyBulkAction(CoroutineHandle handle, BulkSlotAction action) => action switch
    {
        BulkSlotAction.Pause => Pause(handle),
        BulkSlotAction.Resume => Resume(handle),
        BulkSlotAction.Kill => Kill(handle),
        _ => false,
    };

    private bool HasCustomGroupTimeScale(CoroutineSlot slot)
        => _groupTimeScales != null && slot.Group != null && _groupTimeScales.ContainsKey(slot.Group);

    private double GetEffectiveTimeScale(CoroutineSlot slot)
        => _groupTimeScales != null && slot.Group != null && _groupTimeScales.TryGetValue(slot.Group, out var scale)
            ? scale
            : 1.0;

    private double GetGroupTimeScaleCore(string group)
        => _groupTimeScales != null && _groupTimeScales.TryGetValue(group, out var scale) ? scale : 1.0;

    private void TransitionGroupTimersToActive(string group)
    {
        if (_groupIndex == null || !_groupIndex.TryGetValue(group, out var set))
        {
            return;
        }

        foreach (var handle in set)
        {
            if (!TryGetSlot(handle, out var slot) || !slot.HasParkedTimer || slot.TimerRealtime || slot.Executing)
            {
                continue;
            }

            var remaining = slot.TimerSuspended
                ? slot.TimerRemainingSeconds
                : Math.Max(0, slot.TimerWakeTime - _clocks[(int)slot.TimerStage].GetClock(realtime: false, slot.TimerIgnorePause));
            CancelParkedTimer(slot);
            switch (slot.Waiting)
            {
                case Delay delay:
                    delay.SetRemainingSeconds(remaining);
                    break;
                case WaitForSecondsScaled scaledWait:
                    scaledWait.SetRemainingSeconds(remaining);
                    break;
            }

            if (!slot.ParkedOnWaiter && !slot.ParkedOnPushWait)
            {
                _queues[(int)slot.Stage, (int)slot.Priority].AddLast(slot);
            }
        }
    }

    private void TransitionGroupTimersToHeap(string group)
    {
        if (_groupIndex == null || !_groupIndex.TryGetValue(group, out var set))
        {
            return;
        }

        foreach (var handle in set)
        {
            if (!TryGetSlot(handle, out var slot)
                || slot.Executing
                || slot.PendingResult != null
                || slot.HasParkedTimer
                || slot.ParkedOnWaiter
                || slot.ParkedOnPushWait)
            {
                continue;
            }

            switch (slot.Waiting)
            {
                case Delay delay:
                    ParkTimer(slot, delay.RemainingSeconds, realtime: false);
                    break;
                case WaitForSecondsScaled scaledWait:
                    ParkTimer(slot, scaledWait.RemainingSeconds, realtime: false);
                    break;
            }
        }
    }

    private static void AddToIndex(ref Dictionary<string, HashSet<CoroutineHandle>>? index, string? key, CoroutineHandle handle)
    {
        if (key == null)
        {
            return;
        }

        index ??= new Dictionary<string, HashSet<CoroutineHandle>>(StringComparer.Ordinal);
        if (!index.TryGetValue(key, out var set))
        {
            set = [];
            index.Add(key, set);
        }

        set.Add(handle);
    }

    private static void RemoveFromIndex(Dictionary<string, HashSet<CoroutineHandle>>? index, string? key, CoroutineHandle handle)
    {
        if (key == null || index == null || !index.TryGetValue(key, out var set))
        {
            return;
        }

        set.Remove(handle);
        if (set.Count == 0)
        {
            index.Remove(key);
        }
    }

    private static int GetClockIndex(bool realtime, bool ignorePause) => (realtime ? 2 : 0) | (ignorePause ? 1 : 0);

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct TimerEntry(CoroutineHandle Handle, int TimerVersion);

    [StructLayout(LayoutKind.Auto)]
    private struct StageClocks
    {
        internal double ScaledGameTime;
        internal double ScaledIgnorePauseTime;
        internal double RealtimeGameTime;
        internal double RealtimeIgnorePauseTime;

        internal readonly double GetClock(bool realtime, bool ignorePause) => realtime
            ? (ignorePause ? RealtimeIgnorePauseTime : RealtimeGameTime)
            : (ignorePause ? ScaledIgnorePauseTime : ScaledGameTime);

        internal void Advance(double deltaTime, double realtimeDeltaTime, bool isPaused)
        {
            ScaledIgnorePauseTime += deltaTime;
            RealtimeIgnorePauseTime += realtimeDeltaTime;
            if (!isPaused)
            {
                ScaledGameTime += deltaTime;
                RealtimeGameTime += realtimeDeltaTime;
            }
        }
    }

    /// <summary>分组与标签批量操作类型，避免为每次批量操作分配委托闭包。</summary>
    private enum BulkSlotAction
    {
        /// <summary>暂停匹配槽位。</summary>
        Pause,
        /// <summary>恢复匹配槽位。</summary>
        Resume,
        /// <summary>终止匹配槽位。</summary>
        Kill,
    }

    /// <summary>跨线程排队至驱动线程的推模式等待唤醒请求。</summary>
    /// <param name="Handle">注册时的代际协程句柄。</param>
    /// <param name="PushWakeVersion">注册时的推模式等待版本号。</param>
    [StructLayout(LayoutKind.Auto)]
    private readonly record struct PendingPushWake(CoroutineHandle Handle, int PushWakeVersion);

    /// <summary>不可变的推模式唤醒回调状态，避免为事件唤醒分配闭包。</summary>
    /// <param name="queue">目标驱动线程唤醒队列。</param>
    /// <param name="handle">注册时的代际协程句柄。</param>
    /// <param name="pushWakeVersion">注册时的推模式等待版本号。</param>
    private sealed class PendingPushWakeState(
        ConcurrentQueue<PendingPushWake> queue,
        CoroutineHandle handle,
        int pushWakeVersion)
    {
        /// <summary>接收推模式唤醒请求的调度器队列。</summary>
        internal readonly ConcurrentQueue<PendingPushWake> Queue = queue;

        /// <summary>目标代际协程句柄。</summary>
        internal readonly CoroutineHandle Handle = handle;

        /// <summary>防止旧回调误唤醒已替换或已复用等待槽位的版本号。</summary>
        internal readonly int PushWakeVersion = pushWakeVersion;
    }

    private int ChangeMatching(bool isGroup, BulkSlotAction action)
    {
        AssertDriverThread();
        var total = _active.Count;
        if (total == 0)
        {
            return 0;
        }

        var handles = ArrayPool<CoroutineHandle>.Shared.Rent(total);
        try
        {
            var count = 0;
            foreach (var slot in _active.Values)
            {
                var matched = isGroup ? slot.Group == null : slot.Tag == null;
                if (matched)
                {
                    handles[count++] = slot.Handle;
                }
            }

            var changed = 0;
            for (var i = 0; i < count; i++)
            {
                if (ApplyBulkAction(handles[i], action))
                {
                    changed++;
                }
            }

            return changed;
        }
        finally
        {
            ArrayPool<CoroutineHandle>.Shared.Return(handles);
        }
    }

    private bool IsPaused(CoroutineSlot slot)
    {
        if (slot.Paused)
        {
            return true;
        }
        while (TryGetSlot(slot.Parent, out var parent))
        {
            if (parent.Paused)
            {
                return true;
            }
            slot = parent;
        }
        return false;
    }

    private CoroutineSnapshot CreateSnapshot(CoroutineSlot slot)
    {
        var lifetime = Stopwatch.GetElapsedTime(slot.StartedTimestamp).TotalMilliseconds;
        return new CoroutineSnapshot(slot.Handle, IsPaused(slot) ? CoroutineState.Paused : CoroutineState.Running,
            slot.Priority, slot.Tag, slot.Group, slot.StartedTimestamp * 1000.0 / Stopwatch.Frequency,
            slot.Waiting != null || slot.BodyCompleted, slot.Waiting?.GetType(), slot.Stage, slot.IgnorePause,
            slot.Parent, lifetime, slot.ExecutionTimeMs);
    }

    private void RefreshStatistics()
    {
        if (_statistics == null)
        {
            return;
        }
        var paused = 0;
        foreach (var slot in _active.Values)
        {
            if (IsPaused(slot))
            {
                paused++;
            }
        }
        _statistics.ActiveCount = ActiveCoroutineCount;
        _statistics.PausedCount = paused;
    }
}
