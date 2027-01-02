// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Data;

namespace GFramework.Game.Data;

/// <summary>
///     为 <see cref="GuardedDocumentSlot{T}" /> 提供内置的最新优先后台合并写入、确定性防抖节流、
///     写前门控谓词与交互式恢复决策回调能力，无需在业务侧额外堆叠包装类。
/// </summary>
public sealed partial class GuardedDocumentSlot<T>
    where T : class
{
    private readonly Lock _coalesceSync = new();
    private CoalescingDocumentWriter<CoalescedWriteItem>? _coalescingWriter;
    private AutoSaveDebounceOptions? _coalesceDebounceOptions;
    private Func<T, bool>? _canWritePredicate;
    private Func<DocumentLoadResult<T>, CancellationToken, Task<GuardedDocumentRecoveryDecision<T>>>? _recoveryResolver;
    private bool _isCoalescedDirty;
    private bool _pendingHighPriorityFlush;
    private bool _hasFlushedRevision;
    private bool _hasInFlightRevision;
    private bool _hasQueuedTrackedRevision;
    private long _dirtyRevision;
    private long _lastFlushedRevision;
    private long _inFlightRevision;
    private long _dispatchSequence;
    private long _lastFlushedDispatchId;
    private long _debounceGeneration;
    private long _autoRevisionCounter;
    private double _idleElapsedSeconds;
    private double _dirtyAgeSeconds;
    private double _sinceLastFlushSeconds = double.PositiveInfinity;
    private volatile bool _disposed;

    /// <summary>
    ///     获取或设置可选的写前门控谓词；返回 <see langword="false" /> 时阻止 <see cref="SaveAsync" /> 与合并刷盘写入。
    /// </summary>
    public Func<T, bool>? CanWritePredicate
    {
        get => Volatile.Read(ref _canWritePredicate);
        set => Volatile.Write(ref _canWritePredicate, value);
    }

    /// <summary>
    ///     获取或设置可选的恢复决策回调，供 <see cref="LoadWithRecoveryAsync" /> 在遇到损坏、不兼容或读盘失败时交互决定处置方式。
    /// </summary>
    public Func<DocumentLoadResult<T>, CancellationToken, Task<GuardedDocumentRecoveryDecision<T>>>? RecoveryResolver
    {
        get => Volatile.Read(ref _recoveryResolver);
        set => Volatile.Write(ref _recoveryResolver, value);
    }

    /// <summary>
    ///     获取或设置可选的确定性防抖与节流参数（配合 <see cref="MarkDirty(long, bool)" /> 与 <see cref="TryStepCoalescedSave" /> 使用）；
    ///     为 <see langword="null" /> 时表示无延迟立即刷盘。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">设置的参数包含非有限或负时间窗时抛出。</exception>
    public AutoSaveDebounceOptions? CoalesceDebounceOptions
    {
        get
        {
            lock (_coalesceSync)
            {
                return _coalesceDebounceOptions;
            }
        }
        set
        {
            value?.Validate(nameof(value));
            lock (_coalesceSync)
            {
                _coalesceDebounceOptions = value;
            }
        }
    }

    /// <summary>获取当前是否存在尚未入队落盘的脏标记。</summary>
    public bool IsCoalescedDirty
    {
        get
        {
            lock (_coalesceSync)
            {
                return _isCoalescedDirty;
            }
        }
    }

    /// <summary>获取最近一次通过合并写盘通道成功提交的修订号；尚未成功落盘时为 <c>0</c>。</summary>
    public long LastFlushedRevision
    {
        get
        {
            lock (_coalesceSync)
            {
                return _lastFlushedRevision;
            }
        }
    }

    /// <summary>获取后台最新优先合并写入器当前是否存在尚未完成的待写快照。</summary>
    public bool HasPendingCoalescedWrites
    {
        get
        {
            lock (_coalesceSync)
            {
                return _coalescingWriter?.HasPendingWrites == true;
            }
        }
    }

    /// <summary>
    ///     异步加载文档并在遇到损坏、不兼容或读取失败时通过恢复决策回调驱动重试、保留、覆写替代文档或删除损坏文件。
    /// </summary>
    /// <param name="recoveryResolver">可选的本次调用恢复决策回调；为空时回退使用 <see cref="RecoveryResolver" />。</param>
    /// <param name="maxRecoveryAttempts">允许的最大加载与重试轮次（至少为 <c>1</c>，默认 <c>8</c>）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>恢复处置完成后的最新文档加载结果。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxRecoveryAttempts" /> 小于 <c>1</c> 时抛出。</exception>
    /// <exception cref="InvalidOperationException">回调选择 <see cref="GuardedDocumentRecoveryAction.OverwriteWithReplacement" /> 但未提供替代文档时抛出。</exception>
    public async Task<DocumentLoadResult<T>> LoadWithRecoveryAsync(
        Func<DocumentLoadResult<T>, CancellationToken, Task<GuardedDocumentRecoveryDecision<T>>>? recoveryResolver = null,
        int maxRecoveryAttempts = 8,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxRecoveryAttempts, 1);

        var resolver = recoveryResolver ?? RecoveryResolver;
        DocumentLoadResult<T> lastResult = default!;

        for (var attempt = 0; attempt < maxRecoveryAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lastResult = await LoadAsync(cancellationToken).ConfigureAwait(false);
            var (expectedObserved, expectedGeneration) = CaptureObservedState();
            if (lastResult.IsValid || lastResult.Status == DocumentLoadStatus.Missing || resolver is null)
            {
                return lastResult;
            }

            var targetObserved = ReferenceEquals(expectedObserved, lastResult) ? expectedObserved : lastResult;
            var decision = await resolver(lastResult, cancellationToken).ConfigureAwait(false);
            switch (decision.Action)
            {
                case GuardedDocumentRecoveryAction.Preserve:
                    return GetObservedSnapshot() ?? lastResult;
                case GuardedDocumentRecoveryAction.Retry:
                    continue;
                case GuardedDocumentRecoveryAction.OverwriteWithReplacement:
                    return await ApplyRecoveryOverwriteAsync(
                        decision.Replacement,
                        targetObserved,
                        expectedGeneration,
                        cancellationToken).ConfigureAwait(false);
                case GuardedDocumentRecoveryAction.DeleteCorrupt:
                    return await ApplyRecoveryDeleteAsync(
                        targetObserved,
                        expectedGeneration,
                        cancellationToken).ConfigureAwait(false);
                default:
                    throw new ArgumentOutOfRangeException(nameof(recoveryResolver), decision.Action, "Unknown recovery action.");
            }
        }

        return lastResult;
    }

    private async Task<DocumentLoadResult<T>> ApplyRecoveryOverwriteAsync(
        T? replacement,
        DocumentLoadResult<T> expectedObserved,
        long expectedGeneration,
        CancellationToken cancellationToken)
    {
        if (replacement is null)
        {
            throw new InvalidOperationException(
                "Recovery decision OverwriteWithReplacement requires a non-null replacement document.");
        }

        if (!IsObservedUnchanged(expectedObserved, expectedGeneration, out var currentObserved))
        {
            return currentObserved ?? expectedObserved;
        }

        if (!CanWriteDocument(replacement) || !expectedObserved.RequiresRecoveryConfirmation)
        {
            return expectedObserved;
        }

        var saved = await _store.SaveGuardedAsync(replacement, expectedObserved, confirmRecovery: true, cancellationToken)
            .ConfigureAwait(false);
        if (!saved.Succeeded)
        {
            return GetObservedSnapshot() ?? expectedObserved;
        }

        var next = new DocumentLoadResult<T>(DocumentLoadStatus.Valid, replacement, saved.Fingerprint);
        return TryCommitObservedIfUnchanged(expectedObserved, expectedGeneration, next)
            ? next
            : (GetObservedSnapshot() ?? next);
    }

    private async Task<DocumentLoadResult<T>> ApplyRecoveryDeleteAsync(
        DocumentLoadResult<T> expectedObserved,
        long expectedGeneration,
        CancellationToken cancellationToken)
    {
        if (!IsObservedUnchanged(expectedObserved, expectedGeneration, out var currentObserved))
        {
            return currentObserved ?? expectedObserved;
        }

        if (expectedObserved is not { Fingerprint.Length: > 0 } || !expectedObserved.RequiresRecoveryConfirmation)
        {
            return expectedObserved;
        }

        var deleted = await _store.DeleteGuardedAsync(expectedObserved, cancellationToken).ConfigureAwait(false);
        if (!deleted.Succeeded)
        {
            return GetObservedSnapshot() ?? expectedObserved;
        }

        var next = new DocumentLoadResult<T>(DocumentLoadStatus.Missing, default);
        return TryCommitObservedIfUnchanged(expectedObserved, expectedGeneration, next)
            ? next
            : (GetObservedSnapshot() ?? next);
    }

    /// <summary>
    ///     使用显式单调修订号标记当前槽位已变脏；若修订号不高于已落盘修订号则短路跳过。
    /// </summary>
    /// <param name="revision">调用方维护的单调修订号。</param>
    /// <param name="highPriority">是否为高优先级刷盘请求（绕过防抖静默与最小间隔限制）。</param>
    public void MarkDirty(long revision, bool highPriority = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        lock (_coalesceSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            AdvanceAutoRevisionFloorLocked(revision);
            if (_hasFlushedRevision && revision <= _lastFlushedRevision)
            {
                return;
            }

            MarkDirtyCoreLocked(revision, highPriority);
        }
    }

    /// <summary>
    ///     使用槽位内部递增修订号标记当前槽位已变脏并返回新分配的修订号。
    /// </summary>
    /// <param name="highPriority">是否为高优先级刷盘请求。</param>
    /// <returns>本次分配的新修订号。</returns>
    public long MarkDirty(bool highPriority = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        lock (_coalesceSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var revision = NextAutoRevisionLocked();
            MarkDirtyCoreLocked(revision, highPriority);
            return revision;
        }
    }

    /// <summary>
    ///     将当前已存在的脏状态提升为高优先级刷盘，绕过防抖静默与最小间隔计时且不改变现有修订号。
    /// </summary>
    internal void PromoteDirtyToHighPriority()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        lock (_coalesceSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_isCoalescedDirty)
            {
                _pendingHighPriorityFlush = true;
            }
        }
    }

    /// <summary>
    ///     按确定性时间步长推进防抖计时器并无副作用地判断是否满足合并刷盘条件。
    /// </summary>
    /// <param name="deltaSeconds">帧时间增量（秒，非正或非有限值不推进计时）。</param>
    /// <returns>满足刷盘条件返回 <see langword="true" />。</returns>
    public bool ShouldFlushDirty(double deltaSeconds = 0.0)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var dt = double.IsFinite(deltaSeconds) && deltaSeconds > 0.0 ? deltaSeconds : 0.0;
        lock (_coalesceSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            AdvanceDebounceTimersLocked(dt);
            return EvaluateDebounceReadyLocked();
        }
    }

    /// <summary>
    ///     将不可变或独立文档快照非阻塞入队至内置最新优先合并写入器；若 <see cref="CanWritePredicate" /> 拒绝则跳过不写入。
    /// </summary>
    /// <param name="data">待持久化的文档快照。</param>
    /// <param name="confirmRecovery">是否确认覆盖损坏或不兼容旧档。</param>
    /// <param name="onCompleted">可选的每次保存结果回调。</param>
    /// <param name="onError">可选的写入异常回调。</param>
    /// <returns>成功入队返回 <see langword="true" />；被 <see cref="CanWritePredicate" /> 阻止时返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="data" /> 为 <see langword="null" /> 时抛出。</exception>
    public bool TryEnqueueCoalescedSave(
        T data,
        bool confirmRecovery = false,
        Action<DocumentSaveResult>? onCompleted = null,
        Action<Exception>? onError = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(data);
        if (!CanWriteDocument(data))
        {
            return false;
        }

        lock (_coalesceSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            long? adoptedRevision = null;
            long adoptedDispatchId = 0;
            if (_hasQueuedTrackedRevision && _hasInFlightRevision)
            {
                // 即将覆盖待写槽或捕获中的受跟踪修订；递增派发序号以淘汰陈旧快照，并由本次最新写入接管修订结算责任。
                adoptedRevision = _inFlightRevision;
                adoptedDispatchId = ++_dispatchSequence;
            }

            var writer = EnsureCoalescingWriterLocked();
            writer.Enqueue(new CoalescedWriteItem(
                data,
                confirmRecovery,
                Revision: adoptedRevision,
                DispatchId: adoptedDispatchId,
                DebounceGeneration: _debounceGeneration,
                onCompleted,
                onError));
        }

        return true;
    }

    /// <summary>
    ///     将文档快照非阻塞入队至内置最新优先合并写入器（受 <see cref="CanWritePredicate" /> 约束）。
    /// </summary>
    /// <param name="data">待持久化的文档快照。</param>
    /// <param name="confirmRecovery">是否确认覆盖损坏或不兼容旧档。</param>
    /// <param name="onCompleted">可选的保存结果回调。</param>
    /// <param name="onError">可选的写入异常回调。</param>
    public void EnqueueCoalescedSave(
        T data,
        bool confirmRecovery = false,
        Action<DocumentSaveResult>? onCompleted = null,
        Action<Exception>? onError = null)
    {
        _ = TryEnqueueCoalescedSave(data, confirmRecovery, onCompleted, onError);
    }

    /// <summary>
    ///     按确定性时间步长推进防抖策略并在满足条件时构造快照入队至最新优先合并写入器；
    ///     若落盘失败、冲突或被写前谓词拒绝，将自动恢复脏标记以便后续安全重试。
    /// </summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <param name="snapshotFactory">仅在确定需要刷盘时调用的快照构造委托。</param>
    /// <param name="confirmRecovery">是否确认覆盖损坏或不兼容旧档。</param>
    /// <param name="onCompleted">可选的保存结果回调。</param>
    /// <param name="onError">可选的写入异常回调。</param>
    /// <returns>成功入队返回 <see langword="true" />；未触发或被门控阻止返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="snapshotFactory" /> 为 <see langword="null" /> 时抛出。</exception>
    public bool TryStepCoalescedSave(
        double deltaSeconds,
        Func<T> snapshotFactory,
        bool confirmRecovery = false,
        Action<DocumentSaveResult>? onCompleted = null,
        Action<Exception>? onError = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(snapshotFactory);

        var dt = double.IsFinite(deltaSeconds) && deltaSeconds > 0.0 ? deltaSeconds : 0.0;
        long targetRevision;
        long dispatchId;
        long debounceGeneration;
        DebounceRollbackState rollback;
        lock (_coalesceSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            AdvanceDebounceTimersLocked(dt);
            if (!TryReserveDirtyFlushLocked(out targetRevision, out dispatchId, out debounceGeneration, out rollback))
            {
                return false;
            }
        }

        try
        {
            var snapshot = snapshotFactory()
                           ?? throw new InvalidOperationException("Coalesced save snapshot factory returned null.");
            if (!CanWriteDocument(snapshot))
            {
                AbortReservedFlush(targetRevision, dispatchId, debounceGeneration, rollback);
                return false;
            }

            return TryEnqueueReservedSnapshot(
                snapshot,
                confirmRecovery,
                targetRevision,
                dispatchId,
                debounceGeneration,
                onCompleted,
                onError);
        }
        catch
        {
            AbortReservedFlush(targetRevision, dispatchId, debounceGeneration, rollback);
            throw;
        }
    }

    private bool TryEnqueueReservedSnapshot(
        T snapshot,
        bool confirmRecovery,
        long targetRevision,
        long dispatchId,
        long debounceGeneration,
        Action<DocumentSaveResult>? onCompleted,
        Action<Exception>? onError)
    {
        lock (_coalesceSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (debounceGeneration != _debounceGeneration || dispatchId != _dispatchSequence)
            {
                // 捕获快照期间发生防抖代次重置或更新修订抢先入队，放弃陈旧快照防止倒序覆盖较新进度。
                return false;
            }

            var writer = EnsureCoalescingWriterLocked();
            writer.Enqueue(new CoalescedWriteItem(
                snapshot,
                confirmRecovery,
                targetRevision,
                dispatchId,
                debounceGeneration,
                onCompleted,
                onError));
            return true;
        }
    }

    /// <summary>
    ///     异步等待截至调用时刻全部已入队的合并写入操作完成落盘。
    /// </summary>
    /// <param name="cancellationToken">仅取消当前等待者的取消令牌。</param>
    /// <returns>在待写快照完成落盘后完成的异步任务。</returns>
    public Task FlushCoalescedWritesAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        CoalescingDocumentWriter<CoalescedWriteItem>? writer;
        lock (_coalesceSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            writer = _coalescingWriter;
        }

        return writer is null ? Task.CompletedTask : writer.FlushPendingWritesAsync(cancellationToken);
    }

    /// <summary>
    ///     重置防抖脏态与计时器（保留当前 <see cref="CoalesceDebounceOptions" /> 配置）。
    ///     递增防抖代次以隔离重置前仍在途的旧写入完成回调，防止旧修订号覆盖新基线。
    /// </summary>
    public void ResetDebounceState()
    {
        lock (_coalesceSync)
        {
            _debounceGeneration++;
            _dispatchSequence++;
            _lastFlushedDispatchId = _dispatchSequence;
            _isCoalescedDirty = false;
            _pendingHighPriorityFlush = false;
            _hasFlushedRevision = false;
            _hasInFlightRevision = false;
            _hasQueuedTrackedRevision = false;
            _dirtyRevision = 0;
            _lastFlushedRevision = 0;
            _inFlightRevision = 0;
            _idleElapsedSeconds = 0.0;
            _dirtyAgeSeconds = 0.0;
            _sinceLastFlushSeconds = double.PositiveInfinity;
        }
    }

    /// <summary>
    ///     优雅排空后台合并写入队列的最后一份快照并释放底层版本化文档存储器。
    /// </summary>
    /// <returns>在队列排空且资源释放完成后完成的异步释放任务。</returns>
    public async ValueTask DisposeAsync()
    {
        CoalescingDocumentWriter<CoalescedWriteItem>? writer;
        lock (_coalesceSync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            writer = _coalescingWriter;
            _coalescingWriter = null;
        }

        try
        {
            if (writer is not null)
            {
                await writer.DisposeAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            _store.Dispose();
        }
    }

    private void DisposeCoalescingSync()
    {
        CoalescingDocumentWriter<CoalescedWriteItem>? writer;
        lock (_coalesceSync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            writer = _coalescingWriter;
            _coalescingWriter = null;
        }

        writer?.Dispose();
    }

    private bool CanWriteDocument(T data)
    {
        var predicate = Volatile.Read(ref _canWritePredicate);
        return predicate is null || predicate(data);
    }

    private CoalescingDocumentWriter<CoalescedWriteItem> EnsureCoalescingWriterLocked()
    {
        return _coalescingWriter ??= new CoalescingDocumentWriter<CoalescedWriteItem>(ExecuteCoalescedItemAsync);
    }

    private async Task ExecuteCoalescedItemAsync(CoalescedWriteItem item, CancellationToken cancellationToken)
    {
        MarkTrackedRevisionExecutionStarted(item);
        DocumentSaveResult result;
        try
        {
            if (GetObservedSnapshot() is null)
            {
                _ = await LoadAsync(cancellationToken).ConfigureAwait(false);
            }

            result = await SaveAsync(item.Data, item.ConfirmRecovery, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            CompleteTrackedRevision(item, succeeded: false);
            throw;
        }
        catch (Exception ex)
        {
            CompleteTrackedRevision(item, succeeded: false);
            item.OnError?.Invoke(ex);
            throw;
        }

        CompleteTrackedRevision(item, result.Succeeded);
        item.OnCompleted?.Invoke(result);
        if (!result.Succeeded)
        {
            var failure = result.Error ?? new IOException(
                $"Coalesced guarded document save did not succeed (status: {result.Status}).");
            item.OnError?.Invoke(failure);
            throw failure;
        }
    }

    private void MarkTrackedRevisionExecutionStarted(CoalescedWriteItem item)
    {
        if (!item.Revision.HasValue)
        {
            return;
        }

        lock (_coalesceSync)
        {
            if (item.DebounceGeneration == _debounceGeneration &&
                _hasQueuedTrackedRevision &&
                item.DispatchId == _dispatchSequence)
            {
                _hasQueuedTrackedRevision = false;
            }
        }
    }

    private void CompleteTrackedRevision(CoalescedWriteItem item, bool succeeded)
    {
        if (item.Revision is not { } revision)
        {
            return;
        }

        lock (_coalesceSync)
        {
            if (item.DebounceGeneration != _debounceGeneration)
            {
                // 属于 ResetDebounceState 之前的旧代次写入，忽略其完成或失败结算以免污染新基线。
                return;
            }

            if (_hasInFlightRevision && _inFlightRevision == revision && item.DispatchId == _dispatchSequence)
            {
                _hasInFlightRevision = false;
                _hasQueuedTrackedRevision = false;
            }

            if (succeeded)
            {
                if (item.DispatchId >= _lastFlushedDispatchId &&
                    (!_hasFlushedRevision || revision >= _lastFlushedRevision))
                {
                    _lastFlushedDispatchId = item.DispatchId;
                    _lastFlushedRevision = revision;
                    _hasFlushedRevision = true;
                    AdvanceAutoRevisionFloorLocked(revision);
                }

                if (_isCoalescedDirty && _dirtyRevision <= _lastFlushedRevision)
                {
                    _isCoalescedDirty = false;
                    _pendingHighPriorityFlush = false;
                    _idleElapsedSeconds = 0.0;
                    _dirtyAgeSeconds = 0.0;
                }
            }
            else if (!_isCoalescedDirty &&
                     item.DispatchId == _dispatchSequence &&
                     item.DispatchId > _lastFlushedDispatchId)
            {
                _isCoalescedDirty = true;
                _dirtyRevision = revision;
                _idleElapsedSeconds = 0.0;
                _dirtyAgeSeconds = 0.0;
            }
        }
    }

    private bool TryReserveDirtyFlushLocked(
        out long targetRevision,
        out long dispatchId,
        out long debounceGeneration,
        out DebounceRollbackState rollback)
    {
        if (!EvaluateDebounceReadyLocked())
        {
            targetRevision = 0;
            dispatchId = 0;
            debounceGeneration = 0;
            rollback = default;
            return false;
        }

        rollback = new DebounceRollbackState(
            _pendingHighPriorityFlush,
            _idleElapsedSeconds,
            _dirtyAgeSeconds,
            _sinceLastFlushSeconds);
        targetRevision = _dirtyRevision;
        debounceGeneration = _debounceGeneration;
        _isCoalescedDirty = false;
        _pendingHighPriorityFlush = false;
        _idleElapsedSeconds = 0.0;
        _dirtyAgeSeconds = 0.0;
        dispatchId = ++_dispatchSequence;
        _inFlightRevision = targetRevision;
        _hasInFlightRevision = true;
        _hasQueuedTrackedRevision = true;
        _sinceLastFlushSeconds = 0.0;
        return true;
    }

    private void AbortReservedFlush(
        long targetRevision,
        long dispatchId,
        long debounceGeneration,
        DebounceRollbackState rollback)
    {
        lock (_coalesceSync)
        {
            if (debounceGeneration != _debounceGeneration)
            {
                return;
            }

            if (_hasInFlightRevision && _inFlightRevision == targetRevision && dispatchId == _dispatchSequence)
            {
                _hasInFlightRevision = false;
                _hasQueuedTrackedRevision = false;
            }

            if (dispatchId == _dispatchSequence && dispatchId > _lastFlushedDispatchId)
            {
                _sinceLastFlushSeconds = rollback.SinceLastFlush;
                if (!_isCoalescedDirty)
                {
                    _isCoalescedDirty = true;
                    _dirtyRevision = targetRevision;
                    _pendingHighPriorityFlush = rollback.PendingHighPriority;
                    _idleElapsedSeconds = rollback.IdleElapsed;
                    _dirtyAgeSeconds = rollback.DirtyAge;
                }
            }
        }
    }

    private void MarkDirtyCoreLocked(long revision, bool highPriority)
    {
        if (!_isCoalescedDirty)
        {
            _isCoalescedDirty = true;
            _dirtyAgeSeconds = 0.0;
        }

        _dirtyRevision = revision;
        _idleElapsedSeconds = 0.0;
        if (highPriority)
        {
            _pendingHighPriorityFlush = true;
        }
    }

    private void AdvanceDebounceTimersLocked(double dt)
    {
        if (dt <= 0.0)
        {
            return;
        }

        if (double.IsFinite(_sinceLastFlushSeconds))
        {
            _sinceLastFlushSeconds += dt;
        }

        if (_isCoalescedDirty)
        {
            _idleElapsedSeconds += dt;
            _dirtyAgeSeconds += dt;
        }
    }

    private bool EvaluateDebounceReadyLocked()
    {
        if (!_isCoalescedDirty)
        {
            return false;
        }

        if (_hasFlushedRevision && _dirtyRevision <= _lastFlushedRevision)
        {
            _isCoalescedDirty = false;
            _pendingHighPriorityFlush = false;
            return false;
        }

        if (_hasInFlightRevision && _dirtyRevision <= _inFlightRevision)
        {
            return false;
        }

        if (_pendingHighPriorityFlush || _coalesceDebounceOptions is null)
        {
            return true;
        }

        if (_coalesceDebounceOptions.MaxDirtyAgeSeconds > 0.0 &&
            _dirtyAgeSeconds >= _coalesceDebounceOptions.MaxDirtyAgeSeconds)
        {
            return true;
        }

        return _idleElapsedSeconds >= _coalesceDebounceOptions.IdleSeconds &&
               _sinceLastFlushSeconds >= _coalesceDebounceOptions.MinIntervalSeconds;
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

        if (_isCoalescedDirty && _dirtyRevision > floor)
        {
            floor = _dirtyRevision;
        }

        _autoRevisionCounter = floor + 1;
        return _autoRevisionCounter;
    }

    private readonly record struct DebounceRollbackState(
        bool PendingHighPriority,
        double IdleElapsed,
        double DirtyAge,
        double SinceLastFlush);

    private readonly record struct CoalescedWriteItem(
        T Data,
        bool ConfirmRecovery,
        long? Revision,
        long DispatchId,
        long DebounceGeneration,
        Action<DocumentSaveResult>? OnCompleted,
        Action<Exception>? OnError);
}
