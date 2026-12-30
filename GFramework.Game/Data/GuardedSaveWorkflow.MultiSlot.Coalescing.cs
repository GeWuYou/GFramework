// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Data;

namespace GFramework.Game.Data;

/// <summary>
///     为非泛型多槽位 <see cref="GuardedSaveWorkflow" /> 提供按槽位维度的最新优先后台合并写入、
///     确定性防抖节流、写前门控谓词、批量加载恢复决策回调与优雅异步排空释放。
/// </summary>
public sealed partial class GuardedSaveWorkflow
{
    private readonly Dictionary<string, CoalescingSlotState> _coalescers = new(StringComparer.Ordinal);
    private Func<string, bool>? _canSaveSlotPredicate;
    private Func<string, DocumentLoadStatus, CancellationToken, Task<GuardedDocumentRecoveryAction>>? _recoveryResolver;

    /// <summary>
    ///     获取或设置可选的按槽位写前门控谓词；返回 <see langword="false" /> 时阻止对应槽位的保存与合并刷盘写入。
    /// </summary>
    public Func<string, bool>? CanSaveSlotPredicate
    {
        get => Volatile.Read(ref _canSaveSlotPredicate);
        set => Volatile.Write(ref _canSaveSlotPredicate, value);
    }

    /// <summary>
    ///     获取或设置可选的按槽位恢复决策回调，供 <see cref="LoadAllWithRecoveryAsync" /> 在遇到损坏、不兼容或读取失败时决定处置方式。
    /// </summary>
    public Func<string, DocumentLoadStatus, CancellationToken, Task<GuardedDocumentRecoveryAction>>? RecoveryResolver
    {
        get => Volatile.Read(ref _recoveryResolver);
        set => Volatile.Write(ref _recoveryResolver, value);
    }

    /// <summary>
    ///     按注册顺序加载全部已注册槽位，并对状态为损坏、不兼容版本或读取失败的槽位依次执行恢复决策回调
    ///     （支持保留、重试与确认删除损坏主文档）。
    /// </summary>
    /// <param name="recoveryResolver">可选的本次调用恢复决策回调；为空时回退至 <see cref="RecoveryResolver" />。</param>
    /// <param name="maxRecoveryAttempts">单个槽位允许的最大加载与重试轮次（至少为 <c>1</c>，默认 <c>8</c>）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>各槽位完成恢复处置后的最终加载状态映射。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxRecoveryAttempts" /> 小于 <c>1</c> 时抛出。</exception>
    /// <exception cref="NotSupportedException">
    ///     在非泛型批量入口中返回 <see cref="GuardedDocumentRecoveryAction.OverwriteWithReplacement" /> 时抛出
    ///     （请对强类型槽位调用 <see cref="GuardedDocumentSlot{T}.LoadWithRecoveryAsync" /> 或直接 <see cref="SaveSlotAsync{T}" />）。
    /// </exception>
    public async Task<IReadOnlyDictionary<string, DocumentLoadStatus>> LoadAllWithRecoveryAsync(
        Func<string, DocumentLoadStatus, CancellationToken, Task<GuardedDocumentRecoveryAction>>? recoveryResolver = null,
        int maxRecoveryAttempts = 8,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxRecoveryAttempts, 1);
        cancellationToken.ThrowIfCancellationRequested();

        var resolver = recoveryResolver ?? RecoveryResolver;
        (string Id, SlotRegistration Registration)[] snapshot;
        lock (_syncRoot)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            snapshot = new (string, SlotRegistration)[_slotOrder.Count];
            for (var i = 0; i < _slotOrder.Count; i++)
            {
                var id = _slotOrder[i];
                snapshot[i] = (id, _slots[id]);
            }
        }

        var results = new Dictionary<string, DocumentLoadStatus>(snapshot.Length, StringComparer.Ordinal);
        for (var i = 0; i < snapshot.Length; i++)
        {
            var (slotId, registration) = snapshot[i];
            results[slotId] = await LoadSingleSlotWithRecoveryAsync(
                slotId,
                registration,
                resolver,
                maxRecoveryAttempts,
                cancellationToken).ConfigureAwait(false);
        }

        return results;
    }

    /// <summary>
    ///     为指定命名槽位配置自动合并刷盘防抖与节流窗口参数；传入 <see langword="null" /> 表示无延迟立即刷盘。
    /// </summary>
    /// <param name="slotId">已注册槽位标识。</param>
    /// <param name="options">可选防抖参数。</param>
    /// <returns>当前工作流实例，支持链式调用。</returns>
    public GuardedSaveWorkflow ConfigureSlotDebounce(string slotId, AutoSaveDebounceOptions? options)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        options?.Validate(nameof(options));
        _ = GetRegistrationOrThrow(slotId);
        var state = GetOrCreateCoalescer(slotId);
        state.SetDebounceOptions(options);
        return this;
    }

    /// <summary>
    ///     使用显式单调修订号标记指定槽位已变脏；若不高于该槽位最近已落盘修订号则短路跳过。
    /// </summary>
    /// <param name="slotId">已注册槽位标识。</param>
    /// <param name="revision">业务状态单调修订号。</param>
    /// <param name="highPriority">是否为高优先级刷盘请求（绕过防抖等待窗）。</param>
    public void MarkSlotDirty(string slotId, long revision, bool highPriority = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _ = GetRegistrationOrThrow(slotId);
        GetOrCreateCoalescer(slotId).MarkDirty(revision, highPriority);
    }

    /// <summary>
    ///     使用内部递增修订号标记指定槽位已变脏并返回新分配的修订号。
    /// </summary>
    /// <param name="slotId">已注册槽位标识。</param>
    /// <param name="highPriority">是否为高优先级刷盘请求。</param>
    /// <returns>新分配的单调修订号。</returns>
    public long MarkSlotDirty(string slotId, bool highPriority = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _ = GetRegistrationOrThrow(slotId);
        return GetOrCreateCoalescer(slotId).MarkDirty(highPriority);
    }

    /// <summary>获取指定槽位当前是否存在尚未入队落盘的脏标记。</summary>
    /// <param name="slotId">已注册槽位标识。</param>
    /// <returns>处于脏态返回 <see langword="true" />。</returns>
    public bool IsSlotDirty(string slotId)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _ = GetRegistrationOrThrow(slotId);
        return TryGetCoalescer(slotId, out var state) && state.IsDirty;
    }

    /// <summary>
    ///     按确定性时间步长推进指定槽位的防抖计时器并无副作用地判断是否满足刷盘条件（含 <see cref="CanSaveSlotPredicate" /> 门控）。
    /// </summary>
    /// <param name="slotId">已注册槽位标识。</param>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>满足刷盘条件返回 <see langword="true" />。</returns>
    public bool ShouldFlushSlot(string slotId, double deltaSeconds = 0.0)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _ = GetRegistrationOrThrow(slotId);
        return TryGetCoalescer(slotId, out var state) &&
               state.ShouldFlush(deltaSeconds) &&
               CanSaveSlot(slotId);
    }

    /// <summary>
    ///     将指定命名槽位的文档快照非阻塞入队至最新优先后台合并写入通道（受 <see cref="CanSaveSlotPredicate" /> 约束）。
    /// </summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <param name="slotId">已注册槽位标识。</param>
    /// <param name="data">待持久化的文档快照。</param>
    /// <param name="confirmRecovery">是否确认覆盖损坏或不兼容旧档。</param>
    /// <param name="onCompleted">可选的每次保存结果回调。</param>
    /// <param name="onError">可选的写入异常回调。</param>
    /// <returns>成功入队返回 <see langword="true" />；被 <see cref="CanSaveSlotPredicate" /> 拒绝返回 <see langword="false" />。</returns>
    public bool TryEnqueueCoalescedSave<T>(
        string slotId,
        T data,
        bool confirmRecovery = false,
        Action<DocumentSaveResult>? onCompleted = null,
        Action<Exception>? onError = null)
        where T : class
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(data);
        var registration = GetRegistrationOrThrow(slotId);
        _ = RequireTypedAdapter<T>(slotId, registration);
        if (!CanSaveSlot(slotId))
        {
            return false;
        }

        var state = GetOrCreateCoalescer(slotId);
        state.Enqueue(new CoalescedSlotWrite(
            ExecuteAsync: ct => SaveSlotAsync(slotId, data, confirmRecovery, ct),
            Revision: null,
            DispatchId: 0,
            onCompleted,
            onError));
        return true;
    }

    /// <summary>
    ///     将指定命名槽位的文档快照非阻塞入队至最新优先后台合并写入通道。
    /// </summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <param name="slotId">已注册槽位标识。</param>
    /// <param name="data">待持久化的文档快照。</param>
    /// <param name="confirmRecovery">是否确认覆盖损坏或不兼容旧档。</param>
    /// <param name="onCompleted">可选保存结果回调。</param>
    /// <param name="onError">可选写入异常回调。</param>
    public void EnqueueCoalescedSave<T>(
        string slotId,
        T data,
        bool confirmRecovery = false,
        Action<DocumentSaveResult>? onCompleted = null,
        Action<Exception>? onError = null)
        where T : class
    {
        _ = TryEnqueueCoalescedSave(slotId, data, confirmRecovery, onCompleted, onError);
    }

    /// <summary>
    ///     按确定性时间步长推进指定槽位的防抖策略并在满足条件时构造快照入队至最新优先后台合并写入通道；
    ///     落盘失败或冲突时自动恢复该槽位脏态以便后续安全重试。
    /// </summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <param name="slotId">已注册槽位标识。</param>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <param name="snapshotFactory">仅在确定需要刷盘时调用的快照构造委托。</param>
    /// <param name="confirmRecovery">是否确认覆盖损坏或不兼容旧档。</param>
    /// <param name="onCompleted">可选保存结果回调。</param>
    /// <param name="onError">可选写入异常回调。</param>
    /// <returns>成功入队返回 <see langword="true" />；未触发或被门控阻止返回 <see langword="false" />。</returns>
    public bool TryStepCoalescedSave<T>(
        string slotId,
        double deltaSeconds,
        Func<T> snapshotFactory,
        bool confirmRecovery = false,
        Action<DocumentSaveResult>? onCompleted = null,
        Action<Exception>? onError = null)
        where T : class
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(snapshotFactory);
        var registration = GetRegistrationOrThrow(slotId);
        _ = RequireTypedAdapter<T>(slotId, registration);

        if (!TryGetCoalescer(slotId, out var state) || !state.ShouldFlush(deltaSeconds) || !CanSaveSlot(slotId))
        {
            return false;
        }

        var snapshot = snapshotFactory()
                       ?? throw new InvalidOperationException($"Auto-save snapshot factory for slot '{slotId}' returned null.");
        if (!state.TryReserveFlush(out var revision, out var dispatchId))
        {
            return false;
        }

        state.Enqueue(new CoalescedSlotWrite(
            ExecuteAsync: ct => SaveSlotAsync(slotId, snapshot, confirmRecovery, ct),
            Revision: revision,
            DispatchId: dispatchId,
            onCompleted,
            onError));
        return true;
    }

    /// <summary>异步等待指定槽位当前已入队的全部后台合并写入完成落盘。</summary>
    /// <param name="slotId">已注册槽位标识。</param>
    /// <param name="cancellationToken">仅取消当前等待者的取消令牌。</param>
    /// <returns>等待完成的异步任务。</returns>
    public Task FlushSlotCoalescedWritesAsync(string slotId, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _ = GetRegistrationOrThrow(slotId);
        return TryGetCoalescer(slotId, out var state)
            ? state.FlushAsync(cancellationToken)
            : Task.CompletedTask;
    }

    /// <summary>异步等待全部已注册槽位当前已入队的后台合并写入完成落盘。</summary>
    /// <param name="cancellationToken">仅取消当前等待者的取消令牌。</param>
    /// <returns>所有槽位排空后完成的异步任务。</returns>
    public async Task FlushAllCoalescedWritesAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        CoalescingSlotState[] snapshot;
        lock (_syncRoot)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            snapshot = [.. _coalescers.Values];
        }

        for (var i = 0; i < snapshot.Length; i++)
        {
            await snapshot[i].FlushAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    ///     优雅排空全部槽位的后台合并写入队列，再关闭并按所有权释放所有已注册槽位。
    /// </summary>
    /// <returns>排空并释放完成后结束的异步释放任务。</returns>
    public async ValueTask DisposeAsync()
    {
        CoalescingSlotState[] coalescers;
        lock (_syncRoot)
        {
            if (_disposed)
            {
                return;
            }

            coalescers = [.. _coalescers.Values];
            _coalescers.Clear();
        }

        try
        {
            for (var i = 0; i < coalescers.Length; i++)
            {
                await coalescers[i].DisposeAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            Dispose();
        }
    }

    private bool CanSaveSlot(string slotId)
    {
        var predicate = Volatile.Read(ref _canSaveSlotPredicate);
        return predicate is null || predicate(slotId);
    }

    private async Task<DocumentLoadStatus> LoadSingleSlotWithRecoveryAsync(
        string slotId,
        SlotRegistration registration,
        Func<string, DocumentLoadStatus, CancellationToken, Task<GuardedDocumentRecoveryAction>>? resolver,
        int maxRecoveryAttempts,
        CancellationToken cancellationToken)
    {
        var status = DocumentLoadStatus.ReadFailed;
        for (var attempt = 0; attempt < maxRecoveryAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            status = await registration.LoadAsync(cancellationToken).ConfigureAwait(false);
            if (status is DocumentLoadStatus.Valid or DocumentLoadStatus.Missing || resolver is null)
            {
                return status;
            }

            var action = await resolver(slotId, status, cancellationToken).ConfigureAwait(false);
            switch (action)
            {
                case GuardedDocumentRecoveryAction.Preserve:
                    return status;
                case GuardedDocumentRecoveryAction.Retry:
                    continue;
                case GuardedDocumentRecoveryAction.DeleteCorrupt:
                    var deleted = await DeleteSlotAsync(slotId, confirmRecovery: true, cancellationToken)
                        .ConfigureAwait(false);
                    return deleted.Succeeded ? DocumentLoadStatus.Missing : status;
                case GuardedDocumentRecoveryAction.OverwriteWithReplacement:
                    throw new NotSupportedException(
                        $"Slot '{slotId}' requested OverwriteWithReplacement in untyped LoadAllWithRecoveryAsync; use GuardedDocumentSlot<T>.LoadWithRecoveryAsync or SaveSlotAsync<T> instead.");
                default:
                    throw new ArgumentOutOfRangeException(nameof(resolver), action, "Unknown recovery action.");
            }
        }

        return status;
    }

    private CoalescingSlotState GetOrCreateCoalescer(string slotId)
    {
        lock (_syncRoot)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!_coalescers.TryGetValue(slotId, out var state))
            {
                state = new CoalescingSlotState();
                _coalescers.Add(slotId, state);
            }

            return state;
        }
    }

    private bool TryGetCoalescer(string slotId, out CoalescingSlotState state)
    {
        lock (_syncRoot)
        {
            return _coalescers.TryGetValue(slotId, out state!);
        }
    }

    private readonly record struct CoalescedSlotWrite(
        Func<CancellationToken, Task<DocumentSaveResult>> ExecuteAsync,
        long? Revision,
        long DispatchId,
        Action<DocumentSaveResult>? OnCompleted,
        Action<Exception>? OnError);

    private sealed class CoalescingSlotState
    {
        private readonly Lock _lock = new();
        private CoalescingDocumentWriter<CoalescedSlotWrite>? _writer;
        private AutoSaveDebounceOptions? _debounceOptions;
        private bool _isDirty;
        private bool _pendingHighPriority;
        private bool _hasFlushedRevision;
        private bool _hasInFlightRevision;
        private long _dirtyRevision;
        private long _lastFlushedRevision;
        private long _inFlightRevision;
        private long _dispatchSequence;
        private long _lastFlushedDispatchId;
        private long _autoRevisionCounter;
        private double _idleElapsed;
        private double _dirtyAge;
        private double _sinceLastFlush = double.PositiveInfinity;

        public bool IsDirty
        {
            get
            {
                lock (_lock)
                {
                    return _isDirty;
                }
            }
        }

        public void SetDebounceOptions(AutoSaveDebounceOptions? options)
        {
            lock (_lock)
            {
                _debounceOptions = options;
            }
        }

        public void MarkDirty(long revision, bool highPriority)
        {
            lock (_lock)
            {
                if (revision > _autoRevisionCounter)
                {
                    _autoRevisionCounter = revision;
                }

                if (_hasFlushedRevision && revision <= _lastFlushedRevision)
                {
                    return;
                }

                MarkDirtyCoreLocked(revision, highPriority);
            }
        }

        public long MarkDirty(bool highPriority)
        {
            lock (_lock)
            {
                var floor = _autoRevisionCounter;
                if (_hasFlushedRevision && _lastFlushedRevision > floor)
                {
                    floor = _lastFlushedRevision;
                }

                if (_isDirty && _dirtyRevision > floor)
                {
                    floor = _dirtyRevision;
                }

                _autoRevisionCounter = floor + 1;
                MarkDirtyCoreLocked(_autoRevisionCounter, highPriority);
                return _autoRevisionCounter;
            }
        }

        public bool ShouldFlush(double deltaSeconds)
        {
            var dt = double.IsFinite(deltaSeconds) && deltaSeconds > 0.0 ? deltaSeconds : 0.0;
            lock (_lock)
            {
                if (dt > 0.0)
                {
                    if (double.IsFinite(_sinceLastFlush))
                    {
                        _sinceLastFlush += dt;
                    }

                    if (_isDirty)
                    {
                        _idleElapsed += dt;
                        _dirtyAge += dt;
                    }
                }

                return EvaluateReadyLocked();
            }
        }

        public bool TryReserveFlush(out long revision, out long dispatchId)
        {
            lock (_lock)
            {
                if (!EvaluateReadyLocked())
                {
                    revision = 0;
                    dispatchId = 0;
                    return false;
                }

                revision = _dirtyRevision;
                _isDirty = false;
                _pendingHighPriority = false;
                _idleElapsed = 0.0;
                _dirtyAge = 0.0;
                dispatchId = ++_dispatchSequence;
                _inFlightRevision = revision;
                _hasInFlightRevision = true;
                _sinceLastFlush = 0.0;
                return true;
            }
        }

        public void Enqueue(CoalescedSlotWrite write)
        {
            CoalescingDocumentWriter<CoalescedSlotWrite> writer;
            lock (_lock)
            {
                writer = _writer ??= new CoalescingDocumentWriter<CoalescedSlotWrite>(ExecuteItemAsync);
            }

            writer.Enqueue(write);
        }

        public Task FlushAsync(CancellationToken cancellationToken)
        {
            CoalescingDocumentWriter<CoalescedSlotWrite>? writer;
            lock (_lock)
            {
                writer = _writer;
            }

            return writer is null ? Task.CompletedTask : writer.FlushPendingWritesAsync(cancellationToken);
        }

        public void DisposeSync()
        {
            CoalescingDocumentWriter<CoalescedSlotWrite>? writer;
            lock (_lock)
            {
                writer = _writer;
                _writer = null;
            }

            writer?.Dispose();
        }

        public ValueTask DisposeAsync()
        {
            CoalescingDocumentWriter<CoalescedSlotWrite>? writer;
            lock (_lock)
            {
                writer = _writer;
                _writer = null;
            }

            return writer is null ? ValueTask.CompletedTask : writer.DisposeAsync();
        }

        private async Task ExecuteItemAsync(CoalescedSlotWrite item, CancellationToken cancellationToken)
        {
            DocumentSaveResult result;
            try
            {
                result = await item.ExecuteAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                CompleteRevision(item, succeeded: false);
                item.OnError?.Invoke(ex);
                return;
            }

            CompleteRevision(item, result.Succeeded);
            item.OnCompleted?.Invoke(result);
        }

        private void CompleteRevision(CoalescedSlotWrite item, bool succeeded)
        {
            if (item.Revision is not { } revision)
            {
                return;
            }

            lock (_lock)
            {
                if (_hasInFlightRevision && _inFlightRevision == revision && item.DispatchId == _dispatchSequence)
                {
                    _hasInFlightRevision = false;
                }

                if (succeeded)
                {
                    if (item.DispatchId >= _lastFlushedDispatchId &&
                        (!_hasFlushedRevision || revision >= _lastFlushedRevision))
                    {
                        _lastFlushedDispatchId = item.DispatchId;
                        _lastFlushedRevision = revision;
                        _hasFlushedRevision = true;
                        if (revision > _autoRevisionCounter)
                        {
                            _autoRevisionCounter = revision;
                        }
                    }

                    if (_isDirty && _dirtyRevision <= _lastFlushedRevision)
                    {
                        _isDirty = false;
                        _pendingHighPriority = false;
                        _idleElapsed = 0.0;
                        _dirtyAge = 0.0;
                    }
                }
                else if (!_isDirty &&
                         item.DispatchId == _dispatchSequence &&
                         item.DispatchId > _lastFlushedDispatchId)
                {
                    _isDirty = true;
                    _dirtyRevision = revision;
                    _idleElapsed = 0.0;
                    _dirtyAge = 0.0;
                }
            }
        }

        private void MarkDirtyCoreLocked(long revision, bool highPriority)
        {
            if (!_isDirty)
            {
                _isDirty = true;
                _dirtyAge = 0.0;
            }

            _dirtyRevision = revision;
            _idleElapsed = 0.0;
            if (highPriority)
            {
                _pendingHighPriority = true;
            }
        }

        private bool EvaluateReadyLocked()
        {
            if (!_isDirty)
            {
                return false;
            }

            if (_hasFlushedRevision && _dirtyRevision <= _lastFlushedRevision)
            {
                _isDirty = false;
                _pendingHighPriority = false;
                return false;
            }

            if (_hasInFlightRevision && _dirtyRevision <= _inFlightRevision)
            {
                return false;
            }

            if (_pendingHighPriority || _debounceOptions is null)
            {
                return true;
            }

            if (_debounceOptions.MaxDirtyAgeSeconds > 0.0 && _dirtyAge >= _debounceOptions.MaxDirtyAgeSeconds)
            {
                return true;
            }

            return _idleElapsed >= _debounceOptions.IdleSeconds &&
                   _sinceLastFlush >= _debounceOptions.MinIntervalSeconds;
        }
    }
}
