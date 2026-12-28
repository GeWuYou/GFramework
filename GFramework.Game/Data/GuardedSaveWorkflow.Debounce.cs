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
    private long _dirtyRevision;
    private long _lastFlushedRevision;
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
    ///     获取最近一次已通过防抖/修订管线派发刷盘的修订号；尚未刷盘时为 <c>0</c>。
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
    ///     使用显式状态修订号标记局内断点已变更；若修订号与最近一次已刷盘修订号一致则自动短路，不触发重复写盘。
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
            if (_hasFlushedRevision && revision == _lastFlushedRevision)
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
        var nextRevision = Interlocked.Increment(ref _autoRevisionCounter);
        MarkAutoSaveDirty(nextRevision, highPriority);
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
    ///     若修订号未变化、尚在防抖窗口内或 <see cref="CanSavePredicate" /> 返回 <see langword="false" />，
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
        lock (_autoSaveSync)
        {
            if (!_isAutoSaveDirty)
            {
                autoSaveTask = Task.CompletedTask;
                return false;
            }

            targetRevision = _dirtyRevision;
        }

        var checkpoint = snapshotFactory()
                         ?? throw new InvalidOperationException("Auto-save snapshot factory returned null.");

        lock (_autoSaveSync)
        {
            // 若在构造快照期间未出现更新的修订号，则清除脏标记并记录已刷盘修订号。
            if (_dirtyRevision == targetRevision)
            {
                _isAutoSaveDirty = false;
                _pendingHighPriorityFlush = false;
                _idleElapsedSeconds = 0.0;
                _dirtyAgeSeconds = 0.0;
            }

            _lastFlushedRevision = targetRevision;
            _hasFlushedRevision = true;
            _sinceLastFlushSeconds = 0.0;
        }

        autoSaveTask = EnqueueAutoSave(checkpoint, onCompleted);
        return true;
    }

    /// <summary>
    ///     尝试以显式修订号与优先级策略入队自动存档：
    ///     修订号与最近已刷盘版本一致时短路跳过；<paramref name="highPriority" /> 为 <see langword="true" /> 时绕过全部防抖时间窗立即刷盘；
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

        lock (_autoSaveSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_hasFlushedRevision && revision == _lastFlushedRevision)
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

            _isAutoSaveDirty = false;
            _pendingHighPriorityFlush = false;
            _idleElapsedSeconds = 0.0;
            _dirtyAgeSeconds = 0.0;
            _lastFlushedRevision = revision;
            _hasFlushedRevision = true;
            _sinceLastFlushSeconds = 0.0;
        }

        autoSaveTask = EnqueueAutoSave(checkpoint, onCompleted);
        return true;
    }

    /// <summary>
    ///     执行高优先级立即刷盘：绕过防抖空闲与最小间隔限制，但仍遵循修订号短路与 <see cref="CanSavePredicate" /> 门控。
    /// </summary>
    /// <param name="snapshotFactory">断点快照构造委托。</param>
    /// <param name="autoSaveTask">输出成功入队后的排空任务（未入队时为 <see cref="Task.CompletedTask" />）。</param>
    /// <param name="revision">可选显式修订号；为空时使用当前脏修订号或自动递增修订号。</param>
    /// <param name="onCompleted">可选完成回调。</param>
    /// <returns>成功入队返回 <see langword="true" />；被修订号短路或谓词门控阻止时返回 <see langword="false" />。</returns>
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
        lock (_autoSaveSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            resolvedRevision = revision ?? (_isAutoSaveDirty ? _dirtyRevision : Interlocked.Increment(ref _autoRevisionCounter));
            if (_hasFlushedRevision && resolvedRevision == _lastFlushedRevision)
            {
                _isAutoSaveDirty = false;
                _pendingHighPriorityFlush = false;
                autoSaveTask = Task.CompletedTask;
                return false;
            }
        }

        var checkpoint = snapshotFactory()
                         ?? throw new InvalidOperationException("Auto-save snapshot factory returned null.");
        return TryEnqueueAutoSave(checkpoint, resolvedRevision, out autoSaveTask, highPriority: true, onCompleted);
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

        if (_hasFlushedRevision && _dirtyRevision == _lastFlushedRevision)
        {
            _isAutoSaveDirty = false;
            _pendingHighPriorityFlush = false;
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
        _dirtyRevision = 0;
        _lastFlushedRevision = 0;
        _idleElapsedSeconds = 0.0;
        _dirtyAgeSeconds = 0.0;
        _sinceLastFlushSeconds = double.PositiveInfinity;
    }
}
