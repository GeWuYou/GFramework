// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Data;

namespace GFramework.Game.Data;

/// <summary>
///     协调主档案（Profile）与局内断点（Checkpoint）两个 <see cref="GuardedDocumentSlot{T}" /> 的单文件守卫存档工作流，
///     统一管理加载、恢复确认状态、受保护保存、代际自动存档合并、双阶段结算与断点清理，避免游戏侧重复编排双槽状态机。
/// </summary>
/// <typeparam name="TProfile">主档案业务模型类型。</typeparam>
/// <typeparam name="TCheckpoint">局内断点业务模型类型。</typeparam>
/// <param name="profileSlot">主档案守卫槽。</param>
/// <param name="checkpointSlot">局内断点守卫槽。</param>
/// <param name="ownsSlots">释放本工作流时是否同时释放两个底层槽位，默认 <see langword="true" />。</param>
/// <exception cref="ArgumentNullException"><paramref name="profileSlot" /> 或 <paramref name="checkpointSlot" /> 为空时抛出。</exception>
public sealed class GuardedSaveWorkflow<TProfile, TCheckpoint>(
    GuardedDocumentSlot<TProfile> profileSlot,
    GuardedDocumentSlot<TCheckpoint> checkpointSlot,
    bool ownsSlots = true) : IDisposable
    where TProfile : class
    where TCheckpoint : class
{
    private readonly GuardedDocumentSlot<TProfile> _profileSlot = profileSlot ?? throw new ArgumentNullException(nameof(profileSlot));
    private readonly GuardedDocumentSlot<TCheckpoint> _checkpointSlot = checkpointSlot ?? throw new ArgumentNullException(nameof(checkpointSlot));
    private readonly bool _ownsSlots = ownsSlots;
#if NET9_0_OR_GREATER
    private readonly Lock _autoSaveSync = new();
#else
    private readonly object _autoSaveSync = new();
#endif
    private long _checkpointGeneration;
    private long _checkpointWriteVersion;
    private Task _pendingAutoSave = Task.CompletedTask;
    private TaskCompletionSource? _activeBatchTcs;
    private long _activeBatchId;
    private (long Generation, TCheckpoint Checkpoint, Action<DocumentSaveResult>? OnCompleted)? _queuedAutoSave;
    private (long Generation, long WriteVersion, string? ExpectedFingerprint)? _pendingCheckpointCleanup;
    private bool _disposed;

    /// <summary>
    ///     获取底层主档案守卫槽。
    /// </summary>
    public GuardedDocumentSlot<TProfile> ProfileSlot => _profileSlot;

    /// <summary>
    ///     获取底层局内断点守卫槽。
    /// </summary>
    public GuardedDocumentSlot<TCheckpoint> CheckpointSlot => _checkpointSlot;

    /// <summary>
    ///     获取最近一次有效加载或保存的主档案实例。
    /// </summary>
    public TProfile? Profile => _profileSlot.Value;

    /// <summary>
    ///     获取最近一次有效加载或保存的局内断点实例。
    /// </summary>
    public TCheckpoint? Checkpoint => _checkpointSlot.Value;

    /// <summary>
    ///     获取当前局内断点会话代际编号；每次调用 <see cref="BeginSessionAsync" />、<see cref="ClearCheckpointAsync" /> 或
    ///     <see cref="SettleAsync" /> 都会递增，使旧局内仍在队列中的自动存档自动失效。
    /// </summary>
    public long CheckpointGeneration => Volatile.Read(ref _checkpointGeneration);

    /// <summary>
    ///     获取当前在途自动存档队列的异步任务，供切场景或宿主退出前等待落盘完成。
    /// </summary>
    public Task PendingAutoSaveTask
    {
        get
        {
            lock (_autoSaveSync)
            {
                return _pendingAutoSave;
            }
        }
    }

    /// <summary>
    ///     获取上一轮双阶段结算是否因主档案已提交但断点清理未完成而仍存在待重试的断点清理。
    /// </summary>
    public bool HasPendingCheckpointCleanup => _pendingCheckpointCleanup.HasValue;

    /// <summary>
    ///     获取当前是否存在有效的局内断点文档。
    /// </summary>
    public bool HasValidCheckpoint => _checkpointSlot.Observed is { IsValid: true };

    /// <summary>
    ///     获取主档案槽是否处于损坏或不兼容版本、需要玩家确认恢复的状态。
    /// </summary>
    public bool ProfileRequiresRecovery => _profileSlot.Observed is { RequiresRecoveryConfirmation: true };

    /// <summary>
    ///     获取局内断点槽是否处于损坏或不兼容版本、需要玩家确认恢复的状态。
    /// </summary>
    public bool CheckpointRequiresRecovery => _checkpointSlot.Observed is { RequiresRecoveryConfirmation: true };

    /// <summary>
    ///     获取主档案或断点中是否任一项需要玩家确认恢复。
    /// </summary>
    public bool AnyRequiresRecovery => ProfileRequiresRecovery || CheckpointRequiresRecovery;

    /// <summary>
    ///     开启新的一局存档会话：递增断点代际、丢弃尚未执行的旧局自动存档队列并等待在途写入结束。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>新的断点会话代际编号。</returns>
    public async Task<long> BeginSessionAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Task inFlight;
        long generation;
        lock (_autoSaveSync)
        {
            generation = Interlocked.Increment(ref _checkpointGeneration);
            _queuedAutoSave = null;
            inFlight = _pendingAutoSave;
        }

        await inFlight.WaitAsync(cancellationToken).ConfigureAwait(false);
        return generation;
    }

    /// <summary>
    ///     将局内断点加入代际合并自动存档队列；若当前已有在途写入则仅保留最新待写入快照，
    ///     且当会话代际变化（如已开新局或已进入结算）时自动跳过过期快照，不覆盖新局数据。
    /// </summary>
    /// <param name="checkpoint">待自动保存的局内断点对象。</param>
    /// <param name="onCompleted">可选完成回调（无论成功、冲突或失败都会通知结果）。</param>
    /// <returns>表示当前自动存档排空批次的任务。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="checkpoint" /> 为 <see langword="null" /> 时抛出。</exception>
    public Task EnqueueAutoSave(TCheckpoint checkpoint, Action<DocumentSaveResult>? onCompleted = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(checkpoint);

        TaskCompletionSource tcs;
        long batchId;
        long generation;
        lock (_autoSaveSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            generation = Volatile.Read(ref _checkpointGeneration);
            if (_activeBatchTcs is not null)
            {
                _queuedAutoSave = (generation, checkpoint, onCompleted);
                return _pendingAutoSave;
            }

            tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            batchId = ++_activeBatchId;
            _activeBatchTcs = tcs;
            _pendingAutoSave = tcs.Task;
        }

        _ = DrainAutoSaveAsync(batchId, tcs, generation, checkpoint, onCompleted);
        return tcs.Task;
    }

    /// <summary>
    ///     顺序读取并刷新主档案槽与局内断点槽的当前状态与指纹。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>包含两个槽位完整加载结果的快照。</returns>
    public async Task<GuardedSaveLoadSnapshot<TProfile, TCheckpoint>> LoadAllAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var profile = await _profileSlot.LoadAsync(cancellationToken).ConfigureAwait(false);
        var checkpoint = await _checkpointSlot.LoadAsync(cancellationToken).ConfigureAwait(false);
        return new GuardedSaveLoadSnapshot<TProfile, TCheckpoint>(profile, checkpoint);
    }

    /// <summary>
    ///     依据主档案槽最近一次观察到的指纹执行受保护保存。
    /// </summary>
    /// <param name="profile">待写入的主档案对象。</param>
    /// <param name="confirmRecovery">已明确确认覆盖损坏或不兼容旧档时传 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>主档案保存结果。</returns>
    public Task<DocumentSaveResult> SaveProfileAsync(
        TProfile profile,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _profileSlot.SaveAsync(profile, confirmRecovery, cancellationToken);
    }

    /// <summary>
    ///     依据局内断点槽最近一次观察到的指纹执行受保护保存。
    /// </summary>
    /// <param name="checkpoint">待写入的局内断点对象。</param>
    /// <param name="confirmRecovery">已明确确认覆盖损坏或不兼容断点时传 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>断点保存结果。</returns>
    public async Task<DocumentSaveResult> SaveCheckpointAsync(
        TCheckpoint checkpoint,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var result = await _checkpointSlot.SaveAsync(checkpoint, confirmRecovery, cancellationToken)
            .ConfigureAwait(false);
        if (result.Status == DocumentSaveStatus.Saved)
        {
            Interlocked.Increment(ref _checkpointWriteVersion);
        }

        return result;
    }

    /// <summary>
    ///     执行双阶段安全结算：先递增断点代际并等待在途自动存档结束，第一阶段持久化主档案；
    ///     仅在主档案保存成功后，第二阶段再按需清理局内断点。若清理失败则标记 <see cref="HasPendingCheckpointCleanup" /> 供调用方安全重试。
    /// </summary>
    /// <param name="profile">结算后的最新主档案对象。</param>
    /// <param name="clearCheckpoint">主档案保存成功后是否清理局内断点（默认 <see langword="true" />）。</param>
    /// <param name="confirmRecovery">是否确认覆盖损坏或不兼容文档。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>包含主档案保存结果与可选断点清理结果的双阶段结算结果。</returns>
    public async Task<GuardedSettlementResult> SettleAsync(
        TProfile profile,
        bool clearCheckpoint = true,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(profile);

        Task inFlight;
        long settlementGeneration;
        lock (_autoSaveSync)
        {
            settlementGeneration = Interlocked.Increment(ref _checkpointGeneration);
            _queuedAutoSave = null;
            inFlight = _pendingAutoSave;
        }

        await inFlight.WaitAsync(cancellationToken).ConfigureAwait(false);

        var profileResult = await _profileSlot.SaveAsync(profile, confirmRecovery, cancellationToken)
            .ConfigureAwait(false);
        if (profileResult.Status != DocumentSaveStatus.Saved)
        {
            return new GuardedSettlementResult(profileResult);
        }

        if (!clearCheckpoint)
        {
            _pendingCheckpointCleanup = null;
            return new GuardedSettlementResult(profileResult);
        }

        if (Volatile.Read(ref _checkpointGeneration) != settlementGeneration)
        {
            return new GuardedSettlementResult(profileResult, new DocumentDeleteResult(Succeeded: false) { Conflict = true });
        }

        _pendingCheckpointCleanup = (
            settlementGeneration,
            Volatile.Read(ref _checkpointWriteVersion),
            _checkpointSlot.Observed?.Fingerprint);
        var deleteResult = await ClearCheckpointCoreAsync(confirmRecovery, cancellationToken).ConfigureAwait(false);
        if (deleteResult.Succeeded)
        {
            _pendingCheckpointCleanup = null;
        }

        return new GuardedSettlementResult(profileResult, deleteResult);
    }

    /// <summary>
    ///     仅当待清理结算记录绑定的会话代际、断点写入版本与观察指纹仍与当前状态一致时，安全重试该次结算遗留的断点清理；
    ///     若已开启新会话或写入了新断点（即便内容指纹相同），则返回冲突而不删除未结算的新进度。
    /// </summary>
    /// <param name="confirmRecovery">已明确确认清理损坏或不兼容断点时传 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>重试删除结果。</returns>
    public async Task<DocumentDeleteResult> RetryPendingCheckpointCleanupAsync(
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_pendingCheckpointCleanup is not { } pending)
        {
            return new DocumentDeleteResult(Succeeded: true);
        }

        var currentFingerprint = _checkpointSlot.Observed?.Fingerprint;
        if (Volatile.Read(ref _checkpointGeneration) != pending.Generation ||
            Volatile.Read(ref _checkpointWriteVersion) != pending.WriteVersion ||
            !string.Equals(currentFingerprint, pending.ExpectedFingerprint, StringComparison.Ordinal))
        {
            return new DocumentDeleteResult(Succeeded: false) { Conflict = true };
        }

        var result = await ClearCheckpointCoreAsync(confirmRecovery, cancellationToken).ConfigureAwait(false);
        if (result.Succeeded)
        {
            _pendingCheckpointCleanup = null;
        }

        return result;
    }

    /// <summary>
    ///     在确认断点指纹未发生外部变更后安全删除当前局内断点；若断点本身已缺失则视为成功无操作。
    /// </summary>
    /// <param name="confirmRecovery">已明确确认清理损坏或不兼容断点时传 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>删除结果。</returns>
    public async Task<DocumentDeleteResult> ClearCheckpointAsync(
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Task inFlight;
        lock (_autoSaveSync)
        {
            Interlocked.Increment(ref _checkpointGeneration);
            _queuedAutoSave = null;
            inFlight = _pendingAutoSave;
        }

        await inFlight.WaitAsync(cancellationToken).ConfigureAwait(false);
        var result = await ClearCheckpointCoreAsync(confirmRecovery, cancellationToken).ConfigureAwait(false);
        if (result.Succeeded)
        {
            _pendingCheckpointCleanup = null;
        }

        return result;
    }

    private Task<DocumentDeleteResult> ClearCheckpointCoreAsync(bool confirmRecovery, CancellationToken cancellationToken)
    {
        if (_checkpointSlot.Status == DocumentLoadStatus.Missing)
        {
            return Task.FromResult(new DocumentDeleteResult(Succeeded: true));
        }

        return _checkpointSlot.DeleteObservedAsync(confirmRecovery, cancellationToken);
    }

    private async Task DrainAutoSaveAsync(
        long batchId,
        TaskCompletionSource batchTcs,
        long initialGeneration,
        TCheckpoint initialCheckpoint,
        Action<DocumentSaveResult>? initialCompleted)
    {
        var current = (Generation: initialGeneration, Checkpoint: initialCheckpoint, OnCompleted: initialCompleted);
        Exception? batchException = null;
        try
        {
            while (true)
            {
                if (!await ExecuteAutoSaveItemAsync(current).ConfigureAwait(false))
                {
                    break;
                }

                lock (_autoSaveSync)
                {
                    if (_disposed || _queuedAutoSave is not { } next)
                    {
                        ReleaseActiveBatchLocked(batchId);
                        return;
                    }

                    _queuedAutoSave = null;
                    current = next;
                }
            }
        }
        catch (Exception ex)
        {
            batchException = ex;
        }
        finally
        {
            lock (_autoSaveSync)
            {
                ReleaseActiveBatchLocked(batchId);
            }

            if (batchException is not null)
            {
                batchTcs.TrySetException(batchException);
            }
            else
            {
                batchTcs.TrySetResult();
            }
        }
    }

    private async Task<bool> ExecuteAutoSaveItemAsync(
        (long Generation, TCheckpoint Checkpoint, Action<DocumentSaveResult>? OnCompleted) item)
    {
        if (_disposed || Volatile.Read(ref _checkpointGeneration) != item.Generation)
        {
            return !_disposed;
        }

        DocumentSaveResult? result;
        try
        {
            result = await _checkpointSlot.SaveAsync(item.Checkpoint).ConfigureAwait(false);
            if (result.Status == DocumentSaveStatus.Saved)
            {
                Interlocked.Increment(ref _checkpointWriteVersion);
            }
        }
        catch (ObjectDisposedException) when (_disposed)
        {
            return false;
        }

        if (!_disposed && result is not null)
        {
            item.OnCompleted?.Invoke(result);
        }

        return !_disposed;
    }

    private void ReleaseActiveBatchLocked(long batchId)
    {
        if (_activeBatchId != batchId)
        {
            return;
        }

        _activeBatchTcs = null;
        _queuedAutoSave = null;
        _pendingAutoSave = Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_autoSaveSync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _queuedAutoSave = null;
        }

        if (_ownsSlots)
        {
            _profileSlot.Dispose();
            _checkpointSlot.Dispose();
        }
    }
}
