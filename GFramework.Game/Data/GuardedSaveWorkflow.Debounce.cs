// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Data;

namespace GFramework.Game.Data;

/// <summary>
///     承载 <see cref="GuardedSaveWorkflow{TProfile, TCheckpoint}" /> 的自动存档防抖、修订号短路、
///     高优先级直通刷盘与保存门控谓词逻辑。
/// </summary>
public sealed partial class GuardedSaveWorkflow<TProfile, TCheckpoint>
{
    private AutoSaveDebounceOptions? _autoSaveDebounce;
    private Func<bool>? _canSavePredicate;
    private bool _isAutoSaveDirty;
    private bool _pendingHighPriorityFlush;
    private bool _hasFlushedRevision;
    private bool _hasInFlightRevision;
    private long _dirtyRevision;
    private long _lastFlushedRevision;
    private long _inFlightRevision;
    private long _autoSaveDispatchSequence;
    private long _lastFlushedDispatchId;
    private long _autoRevisionCounter;
    private double _idleElapsedSeconds;
    private double _dirtyAgeSeconds;
    private double _sinceLastFlushSeconds = double.PositiveInfinity;

    /// <summary>
    ///     获取或设置可选的自动存档防抖与节流参数；为 <see langword="null" /> 时禁用防抖延迟。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">设置的参数包含负数或非有限值时抛出。</exception>
    public AutoSaveDebounceOptions? AutoSaveDebounce
    {
        get
        {
            lock (_autoSaveSync)
            {
                return _autoSaveDebounce;
            }
        }
        set
        {
            value?.Validate(nameof(value));
            lock (_autoSaveSync)
            {
                _autoSaveDebounce = value;
            }
        }
    }

    /// <summary>
    ///     获取或设置可选的保存允许谓词；返回 <see langword="false" /> 时阻止自动存档刷盘并保留脏标记等待条件恢复。
    /// </summary>
    public Func<bool>? CanSavePredicate
    {
        get => Volatile.Read(ref _canSavePredicate);
        set => Volatile.Write(ref _canSavePredicate, value);
    }

    /// <summary>
    ///     获取当前是否存在尚未刷盘的自动存档脏标记。
    /// </summary>
    public bool IsAutoSaveDirty
    {
        get
        {
            lock (_autoSaveSync)
            {
                return _isAutoSaveDirty;
            }
        }
    }

    /// <summary>
    ///     获取最近一次已成功落盘的自动存档修订号；尚未成功落盘时为 <c>0</c>。
    /// </summary>
    public long LastFlushedAutoSaveRevision
    {
        get
        {
            lock (_autoSaveSync)
            {
                return _lastFlushedRevision;
            }
        }
    }

    /// <summary>
    ///     使用显式状态修订号标记局内断点已变更；若修订号与最近一次已成功落盘修订号一致则自动短路，不触发重复写盘。
    /// </summary>
    /// <param name="revision">业务状态单调修订号或版本号。</param>
    /// <param name="highPriority">
    ///     为 <see langword="true" /> 时标记为高优先级刷盘，在下次步进或立即刷盘时绕过
    ///     <see cref="AutoSaveDebounceOptions.IdleSeconds" /> 与 <see cref="AutoSaveDebounceOptions.MinIntervalSeconds" />。
    /// </param>
    public void MarkAutoSaveDirty(long revision, bool highPriority = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        lock (_autoSaveSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            AdvanceAutoRevisionFloorLocked(revision);
            if (_hasFlushedRevision && revision <= _lastFlushedRevision)
            {
                return;
            }

            if (!_isAutoSaveDirty)
            {
                _isAutoSaveDirty = true;
                _dirtyAgeSeconds = 0.0;
            }

            _dirtyRevision = revision;
            _idleElapsedSeconds = 0.0;
            if (highPriority)
            {
                _pendingHighPriorityFlush = true;
            }
        }
    }

    /// <summary>
    ///     使用内部递增修订号标记局内断点已变更。
    /// </summary>
    /// <param name="highPriority">是否为高优先级立即刷盘请求。</param>
    public void MarkAutoSaveDirty(bool highPriority = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        lock (_autoSaveSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var nextRevision = NextAutoRevisionLocked();
            if (!_isAutoSaveDirty)
            {
                _isAutoSaveDirty = true;
                _dirtyAgeSeconds = 0.0;
            }

            _dirtyRevision = nextRevision;
            _idleElapsedSeconds = 0.0;
            if (highPriority)
            {
                _pendingHighPriorityFlush = true;
            }
        }
    }

    /// <summary>
    ///     按确定性时间步长推进防抖计时器并判断是否满足自动存档刷盘条件（不消耗脏标记，便于纯判定与测试）。
    /// </summary>
    /// <param name="deltaSeconds">帧时间增量（秒，非正或非有限值不推进计时但仍评估当前状态）。</param>
    /// <returns>满足刷盘条件返回 <see langword="true" />。</returns>
    public bool ShouldFlushAutoSave(double deltaSeconds)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var dt = double.IsFinite(deltaSeconds) && deltaSeconds > 0.0 ? deltaSeconds : 0.0;

        bool canAttempt;
        lock (_autoSaveSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            AdvanceDebounceTimersLocked(dt);
            canAttempt = EvaluateDebounceReadyLocked();
        }

        return canAttempt && CanExecuteAutoSave();
    }

    /// <summary>
    ///     按确定性时间步长推进防抖策略并在满足条件时构造快照并入队自动存档；
    ///     若修订号未变化、尚在防抖窗口内、快照构造期间会话代际发生切换或 <see cref="CanSavePredicate" /> 返回 <see langword="false" />，
    ///     则不触发写盘并将 <paramref name="autoSaveTask" /> 置为 <see cref="Task.CompletedTask" />。
    /// </summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <param name="snapshotFactory">仅在确定需要刷盘时调用的断点快照构造委托。</param>
    /// <param name="autoSaveTask">输出触发刷盘后的后台排空任务（未触发时为 <see cref="Task.CompletedTask" />）。</param>
    /// <param name="onCompleted">可选完成回调。</param>
    /// <returns>成功触发刷盘返回 <see langword="true" />；未触发返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="snapshotFactory" /> 为 <see langword="null" /> 时抛出。</exception>
    public bool TryStepAutoSave(
        double deltaSeconds,
        Func<TCheckpoint> snapshotFactory,
        out Task autoSaveTask,
        Action<DocumentSaveResult>? onCompleted = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(snapshotFactory);

        if (!ShouldFlushAutoSave(deltaSeconds))
        {
            autoSaveTask = Task.CompletedTask;
            return false;
        }

        long targetRevision;
        long capturedGeneration;
        lock (_autoSaveSync)
        {
            if (!_isAutoSaveDirty)
            {
                autoSaveTask = Task.CompletedTask;
                return false;
            }

            targetRevision = _dirtyRevision;
            capturedGeneration = Volatile.Read(ref _checkpointGeneration);
        }

        var checkpoint = snapshotFactory()
                         ?? throw new InvalidOperationException("Auto-save snapshot factory returned null.");

        return DispatchTrackedAutoSave(capturedGeneration, targetRevision, checkpoint, onCompleted, out autoSaveTask);
    }

    /// <summary>
    ///     尝试以显式修订号与优先级策略入队自动存档：
    ///     修订号与最近已成功落盘版本一致时短路跳过；<paramref name="highPriority" /> 为 <see langword="true" /> 时绕过全部防抖时间窗立即刷盘；
    ///     常规请求受 <see cref="AutoSaveDebounce" /> 最小间隔约束且统一受 <see cref="CanSavePredicate" /> 门控。
    /// </summary>
    /// <param name="checkpoint">待自动保存的局内断点对象。</param>
    /// <param name="revision">对应的业务状态修订号。</param>
    /// <param name="autoSaveTask">输出成功入队后的排空任务（未入队时为 <see cref="Task.CompletedTask" />）。</param>
    /// <param name="highPriority">是否作为高优先级关键节点立即绕过防抖刷盘。</param>
    /// <param name="onCompleted">可选完成回调。</param>
    /// <returns>成功入队返回 <see langword="true" />；被短路、节流或谓词门控阻止时返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="checkpoint" /> 为 <see langword="null" /> 时抛出。</exception>
    public bool TryEnqueueAutoSave(
        TCheckpoint checkpoint,
        long revision,
        out Task autoSaveTask,
        bool highPriority = false,
        Action<DocumentSaveResult>? onCompleted = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(checkpoint);
        if (!CanExecuteAutoSave())
        {
            autoSaveTask = Task.CompletedTask;
            return false;
        }

        long capturedGeneration;
        lock (_autoSaveSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            AdvanceAutoRevisionFloorLocked(revision);
            if (_hasFlushedRevision && revision <= _lastFlushedRevision)
            {
                autoSaveTask = Task.CompletedTask;
                return false;
            }

            if (!highPriority && _autoSaveDebounce is { } options && _sinceLastFlushSeconds < options.MinIntervalSeconds)
            {
                if (!_isAutoSaveDirty)
                {
                    _isAutoSaveDirty = true;
                    _dirtyAgeSeconds = 0.0;
                }

                _dirtyRevision = revision;
                _idleElapsedSeconds = 0.0;
                autoSaveTask = Task.CompletedTask;
                return false;
            }

            capturedGeneration = Volatile.Read(ref _checkpointGeneration);
        }

        return DispatchTrackedAutoSave(capturedGeneration, revision, checkpoint, onCompleted, out autoSaveTask);
    }

    /// <summary>
    ///     执行高优先级立即刷盘：绕过防抖空闲与最小间隔限制，但仍遵循修订号短路、会话代际隔离与 <see cref="CanSavePredicate" /> 门控。
    /// </summary>
    /// <param name="snapshotFactory">断点快照构造委托。</param>
    /// <param name="autoSaveTask">输出成功入队后的排空任务（未入队时为 <see cref="Task.CompletedTask" />）。</param>
    /// <param name="revision">可选显式修订号；为空时使用当前脏修订号或自动递增修订号。</param>
    /// <param name="onCompleted">可选完成回调。</param>
    /// <returns>成功入队返回 <see langword="true" />；被修订号短路、代际切换或谓词门控阻止时返回 <see langword="false" />。</returns>
    public bool TryFlushAutoSaveImmediate(
        Func<TCheckpoint> snapshotFactory,
        out Task autoSaveTask,
        long? revision = null,
        Action<DocumentSaveResult>? onCompleted = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(snapshotFactory);
        if (!CanExecuteAutoSave())
        {
            autoSaveTask = Task.CompletedTask;
            return false;
        }

        long resolvedRevision;
        long capturedGeneration;
        lock (_autoSaveSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (revision is { } explicitRevision)
            {
                AdvanceAutoRevisionFloorLocked(explicitRevision);
                resolvedRevision = explicitRevision;
            }
            else
            {
                resolvedRevision = _isAutoSaveDirty ? _dirtyRevision : NextAutoRevisionLocked();
            }

            if (_hasFlushedRevision && resolvedRevision <= _lastFlushedRevision)
            {
                if (_isAutoSaveDirty && _dirtyRevision == resolvedRevision)
                {
                    _isAutoSaveDirty = false;
                    _pendingHighPriorityFlush = false;
                }

                autoSaveTask = Task.CompletedTask;
                return false;
            }

            capturedGeneration = Volatile.Read(ref _checkpointGeneration);
        }

        var checkpoint = snapshotFactory()
                         ?? throw new InvalidOperationException("Auto-save snapshot factory returned null.");
        return DispatchTrackedAutoSave(capturedGeneration, resolvedRevision, checkpoint, onCompleted, out autoSaveTask);
    }

    private bool DispatchTrackedAutoSave(
        long capturedGeneration,
        long targetRevision,
        TCheckpoint checkpoint,
        Action<DocumentSaveResult>? onCompleted,
        out Task autoSaveTask)
    {
        if (!CanExecuteAutoSave())
        {
            autoSaveTask = Task.CompletedTask;
            return false;
        }

        bool shouldStartDrain;
        long batchId;
        TaskCompletionSource? batchTcs;
        Action<DocumentSaveResult> trackedCallback;
        Action trackedExceptionCallback;
        lock (_autoSaveSync)
        {
            if (!TryReserveTrackedDispatchLocked(capturedGeneration, targetRevision, out var dispatchId))
            {
                autoSaveTask = Task.CompletedTask;
                return false;
            }

            // 在同一把 _autoSaveSync 锁内原子分配 dispatchId 并写入队列或启动批次，
            // 保证排队槽位中的快照始终与最新 _autoSaveDispatchSequence 严格对应，
            // 防止并发调用交错导致旧 dispatchId 覆盖新 dispatchId 后失败无法恢复脏标记。
            trackedCallback = CreateTrackedAutoSaveCallback(capturedGeneration, targetRevision, dispatchId, onCompleted);
            trackedExceptionCallback = CreateTrackedAutoSaveExceptionCallback(capturedGeneration, targetRevision, dispatchId);
            autoSaveTask = EnqueueAutoSaveLocked(
                capturedGeneration,
                checkpoint,
                trackedCallback,
                trackedExceptionCallback,
                out shouldStartDrain,
                out batchId,
                out batchTcs);
        }

        if (shouldStartDrain && batchTcs is not null)
        {
            _ = DrainAutoSaveAsync(
                batchId,
                batchTcs,
                capturedGeneration,
                checkpoint,
                trackedCallback,
                trackedExceptionCallback);
        }

        return true;
    }

    private bool TryReserveTrackedDispatchLocked(long capturedGeneration, long targetRevision, out long dispatchId)
    {
        if (_disposed || Volatile.Read(ref _checkpointGeneration) != capturedGeneration)
        {
            dispatchId = 0;
            return false;
        }

        AdvanceAutoRevisionFloorLocked(targetRevision);
        if (_hasFlushedRevision && targetRevision <= _lastFlushedRevision)
        {
            if (_dirtyRevision == targetRevision)
            {
                _isAutoSaveDirty = false;
                _pendingHighPriorityFlush = false;
            }

            dispatchId = 0;
            return false;
        }

        if ((_hasInFlightRevision && targetRevision < _inFlightRevision) ||
            (_isAutoSaveDirty && targetRevision < _dirtyRevision))
        {
            dispatchId = 0;
            return false;
        }

        // 仅清除当前修订号的待派发脏标记，真正的“已成功落盘修订号”延迟到 SaveAsync 返回 Saved 时再提交，
        // 以确保 WriteFailed、Conflict 或异常结果可自动恢复脏态并允许后续安全重试。
        if (_dirtyRevision == targetRevision)
        {
            _isAutoSaveDirty = false;
            _pendingHighPriorityFlush = false;
            _idleElapsedSeconds = 0.0;
            _dirtyAgeSeconds = 0.0;
        }

        dispatchId = ++_autoSaveDispatchSequence;
        _inFlightRevision = targetRevision;
        _hasInFlightRevision = true;
        _sinceLastFlushSeconds = 0.0;
        return true;
    }

    private Action<DocumentSaveResult> CreateTrackedAutoSaveCallback(
        long capturedGeneration,
        long targetRevision,
        long dispatchId,
        Action<DocumentSaveResult>? userCallback)
    {
        return result =>
        {
            lock (_autoSaveSync)
            {
                if (!_disposed && Volatile.Read(ref _checkpointGeneration) == capturedGeneration)
                {
                    if (_hasInFlightRevision && _inFlightRevision == targetRevision && dispatchId == _autoSaveDispatchSequence)
                    {
                        _hasInFlightRevision = false;
                    }

                    if (result.Status == DocumentSaveStatus.Saved)
                    {
                        if (dispatchId >= _lastFlushedDispatchId &&
                            (!_hasFlushedRevision || targetRevision >= _lastFlushedRevision))
                        {
                            _lastFlushedDispatchId = dispatchId;
                            _lastFlushedRevision = targetRevision;
                            _hasFlushedRevision = true;
                            AdvanceAutoRevisionFloorLocked(targetRevision);
                        }
                    }
                    else
                    {
                        RestoreDirtyAfterFailedDispatchLocked(targetRevision, dispatchId);
                    }
                }
            }

            userCallback?.Invoke(result);
        };
    }

    private Action CreateTrackedAutoSaveExceptionCallback(
        long capturedGeneration,
        long targetRevision,
        long dispatchId)
    {
        return () =>
        {
            lock (_autoSaveSync)
            {
                if (_disposed || Volatile.Read(ref _checkpointGeneration) != capturedGeneration)
                {
                    return;
                }

                if (_hasInFlightRevision && _inFlightRevision == targetRevision && dispatchId == _autoSaveDispatchSequence)
                {
                    _hasInFlightRevision = false;
                }

                RestoreDirtyAfterFailedDispatchLocked(targetRevision, dispatchId);
            }
        };
    }

    private void RestoreDirtyAfterFailedDispatchLocked(long targetRevision, long dispatchId)
    {
        if (!_isAutoSaveDirty &&
            dispatchId == _autoSaveDispatchSequence &&
            dispatchId > _lastFlushedDispatchId)
        {
            // 仅当没有更新的自动存档派发覆盖本次请求时恢复脏标记，防止旧修订失败回退或污染已入队的新修订。
            _isAutoSaveDirty = true;
            _dirtyRevision = targetRevision;
            _idleElapsedSeconds = 0.0;
        }
    }

    private void OnUntrackedAutoSaveReplacedQueuedLocked()
    {
        _hasInFlightRevision = false;
    }

    private void AdvanceAutoRevisionFloorLocked(long revision)
    {
        if (revision > _autoRevisionCounter)
        {
            _autoRevisionCounter = revision;
        }
    }

    private long NextAutoRevisionLocked()
    {
        var floor = _autoRevisionCounter;
        if (_hasFlushedRevision && _lastFlushedRevision > floor)
        {
            floor = _lastFlushedRevision;
        }

        if (_isAutoSaveDirty && _dirtyRevision > floor)
        {
            floor = _dirtyRevision;
        }

        _autoRevisionCounter = floor + 1;
        return _autoRevisionCounter;
    }

    private bool CanExecuteAutoSave()
    {
        var predicate = Volatile.Read(ref _canSavePredicate);
        return predicate is null || predicate();
    }

    private void AdvanceDebounceTimersLocked(double dt)
    {
        if (dt <= 0.0)
        {
            return;
        }

        if (!double.IsPositiveInfinity(_sinceLastFlushSeconds))
        {
            _sinceLastFlushSeconds += dt;
        }

        if (_isAutoSaveDirty)
        {
            _idleElapsedSeconds += dt;
            _dirtyAgeSeconds += dt;
        }
    }

    private bool EvaluateDebounceReadyLocked()
    {
        if (!_isAutoSaveDirty)
        {
            return false;
        }

        if (_hasFlushedRevision && _dirtyRevision <= _lastFlushedRevision)
        {
            _isAutoSaveDirty = false;
            _pendingHighPriorityFlush = false;
            return false;
        }

        if (_hasInFlightRevision && _dirtyRevision == _inFlightRevision)
        {
            return false;
        }

        if (_pendingHighPriorityFlush || _autoSaveDebounce is null)
        {
            return true;
        }

        var options = _autoSaveDebounce;
        if (options.MaxDirtyAgeSeconds > 0.0 && _dirtyAgeSeconds >= options.MaxDirtyAgeSeconds)
        {
            return true;
        }

        return _idleElapsedSeconds >= options.IdleSeconds &&
               _sinceLastFlushSeconds >= options.MinIntervalSeconds;
    }

    private void ResetDebounceStateLocked()
    {
        _isAutoSaveDirty = false;
        _pendingHighPriorityFlush = false;
        _hasFlushedRevision = false;
        _hasInFlightRevision = false;
        _dirtyRevision = 0;
        _lastFlushedRevision = 0;
        _inFlightRevision = 0;
        _autoSaveDispatchSequence = 0;
        _lastFlushedDispatchId = 0;
        _idleElapsedSeconds = 0.0;
        _dirtyAgeSeconds = 0.0;
        _sinceLastFlushSeconds = double.PositiveInfinity;
    }
}
