// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Data;

namespace GFramework.Game.Data;

/// <summary>
///     协调主档案（Profile）与局内断点（Checkpoint）两个 <see cref="IGuardedDocumentSlot{T}" /> 的单文件守卫存档工作流，
///     统一管理加载、恢复确认状态、受保护保存、代际自动存档合并、防抖节流与高优先级直通刷盘、双阶段结算与断点清理，
///     避免游戏侧重复编排双槽状态机。
/// </summary>
/// <typeparam name="TProfile">主档案业务模型类型。</typeparam>
/// <typeparam name="TCheckpoint">局内断点业务模型类型。</typeparam>
/// <param name="profileSlot">主档案守卫槽。</param>
/// <param name="checkpointSlot">局内断点守卫槽。</param>
/// <param name="ownsSlots">释放本工作流时是否同时释放两个底层槽位，默认 <see langword="true" />。</param>
/// <exception cref="ArgumentNullException"><paramref name="profileSlot" /> 或 <paramref name="checkpointSlot" /> 为空时抛出。</exception>
public sealed partial class GuardedSaveWorkflow<TProfile, TCheckpoint>(
    IGuardedDocumentSlot<TProfile> profileSlot,
    IGuardedDocumentSlot<TCheckpoint> checkpointSlot,
    bool ownsSlots = true) : IDisposable
    where TProfile : class
    where TCheckpoint : class
{
    private readonly IGuardedDocumentSlot<TProfile> _profileSlot = profileSlot ?? throw new ArgumentNullException(nameof(profileSlot));
    private readonly IGuardedDocumentSlot<TCheckpoint> _checkpointSlot = checkpointSlot ?? throw new ArgumentNullException(nameof(checkpointSlot));
    private readonly GuardedSaveWorkflow _auxiliarySlots = new();
    private readonly bool _ownsSlots = ownsSlots;
    private readonly SemaphoreSlim _checkpointGate = new(1, 1);
    private readonly Lock _autoSaveSync = new();
    private long _checkpointGeneration;
    private long _checkpointWriteVersion;
    private Task _pendingAutoSave = Task.CompletedTask;
    private TaskCompletionSource? _activeBatchTcs;
    private long _activeBatchId;
    private (long Generation, TCheckpoint Checkpoint, Action<DocumentSaveResult>? OnCompleted, Action? OnException)? _queuedAutoSave;
    private (long Generation, long WriteVersion, string? ExpectedFingerprint)? _pendingCheckpointCleanup;
    private int _activeCheckpointOps;
    private bool _checkpointGateDisposed;
    private volatile bool _disposed;

    /// <summary>
    ///     使用守卫槽位、可选自动存档防抖配置与可选保存门控谓词初始化单文件守卫存档工作流。
    /// </summary>
    /// <param name="profileSlot">主档案守卫槽。</param>
    /// <param name="checkpointSlot">局内断点守卫槽。</param>
    /// <param name="debounceOptions">可选自动存档防抖与节流参数。</param>
    /// <param name="canSavePredicate">可选保存允许谓词；返回 <see langword="false" /> 时阻止自动存档刷盘。</param>
    /// <param name="ownsSlots">释放本工作流时是否同时释放两个底层槽位，默认 <see langword="true" />。</param>
    public GuardedSaveWorkflow(
        IGuardedDocumentSlot<TProfile> profileSlot,
        IGuardedDocumentSlot<TCheckpoint> checkpointSlot,
        AutoSaveDebounceOptions? debounceOptions,
        Func<bool>? canSavePredicate = null,
        bool ownsSlots = true)
        : this(profileSlot, checkpointSlot, ownsSlots)
    {
        AutoSaveDebounce = debounceOptions;
        CanSavePredicate = canSavePredicate;
    }

    /// <summary>
    ///     获取底层抽象接口类型的主档案守卫槽，支持任意 <see cref="IGuardedDocumentSlot{T}" /> 实现。
    /// </summary>
    public IGuardedDocumentSlot<TProfile> ProfileSlot => _profileSlot;

    /// <summary>
    ///     获取底层抽象接口类型的局内断点守卫槽，支持任意 <see cref="IGuardedDocumentSlot{T}" /> 实现。
    /// </summary>
    public IGuardedDocumentSlot<TCheckpoint> CheckpointSlot => _checkpointSlot;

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
    public bool HasPendingCheckpointCleanup
    {
        get
        {
            lock (_autoSaveSync)
            {
                return _pendingCheckpointCleanup.HasValue;
            }
        }
    }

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
    ///     获取主档案、断点或任意已注册扩展槽位中是否任一项需要玩家确认恢复。
    /// </summary>
    public bool AnyRequiresRecovery => ProfileRequiresRecovery || CheckpointRequiresRecovery || _auxiliarySlots.AnyRequiresRecovery;

    /// <summary>
    ///     获取已注册扩展槽位的只读标识列表。
    /// </summary>
    public IReadOnlyList<string> AuxiliarySlotIds => _auxiliarySlots.SlotIds;

    /// <summary>
    ///     向当前双槽工作流注册额外的命名守卫文档槽位（如 MetaProgress、Campaign、Codex），
    ///     使其参与 <see cref="LoadAllAsync" />、<see cref="AnyRequiresRecovery" /> 与统一释放生命周期。
    /// </summary>
    /// <typeparam name="TSlot">扩展槽位文档业务类型。</typeparam>
    /// <param name="slotId">扩展槽位唯一标识。</param>
    /// <param name="slot">守卫文档槽位实例。</param>
    /// <param name="ownsSlot">工作流释放时是否同时释放该槽位（默认 <see langword="true" />）。</param>
    /// <returns>当前工作流实例，支持链式调用。</returns>
    public GuardedSaveWorkflow<TProfile, TCheckpoint> RegisterSlot<TSlot>(
        string slotId,
        IGuardedDocumentSlot<TSlot> slot,
        bool ownsSlot = true)
        where TSlot : class
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _auxiliarySlots.RegisterSlot(slotId, slot, ownsSlot);
        return this;
    }

    /// <summary>获取已注册的命名扩展守卫槽位。</summary>
    /// <typeparam name="TSlot">扩展槽位文档业务类型。</typeparam>
    /// <param name="slotId">扩展槽位标识。</param>
    /// <returns>对应的强类型守卫槽位实例。</returns>
    public IGuardedDocumentSlot<TSlot> GetSlot<TSlot>(string slotId)
        where TSlot : class =>
        _auxiliarySlots.GetSlot<TSlot>(slotId);

    /// <summary>对已注册的命名扩展槽位执行受保护保存。</summary>
    /// <typeparam name="TSlot">扩展槽位文档业务类型。</typeparam>
    /// <param name="slotId">扩展槽位标识。</param>
    /// <param name="data">待写入的业务文档。</param>
    /// <param name="confirmRecovery">已明确确认覆盖损坏或不兼容旧档时传 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>保存结果。</returns>
    public Task<DocumentSaveResult> SaveSlotAsync<TSlot>(
        string slotId,
        TSlot data,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
        where TSlot : class
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _auxiliarySlots.SaveSlotAsync(slotId, data, confirmRecovery, cancellationToken);
    }

    /// <summary>安全删除已注册的命名扩展槽位。</summary>
    /// <param name="slotId">扩展槽位标识。</param>
    /// <param name="confirmRecovery">已明确确认清理损坏或不兼容文档时传 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>删除结果。</returns>
    public Task<DocumentDeleteResult> DeleteSlotAsync(
        string slotId,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _auxiliarySlots.DeleteSlotAsync(slotId, confirmRecovery, cancellationToken);
    }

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
            ObjectDisposedException.ThrowIf(_disposed, this);
            generation = Interlocked.Increment(ref _checkpointGeneration);
            _queuedAutoSave = null;
            ResetDebounceStateLocked();
            inFlight = _pendingAutoSave;
        }

        await AwaitInFlightAutoSaveAsync(inFlight, cancellationToken).ConfigureAwait(false);
        return generation;
    }

    /// <summary>
    ///     将局内断点加入代际合并自动存档队列；若当前已有在途写入则仅保留最新待写入快照，
    ///     且当会话代际变化（如已开新局或已进入结算）时自动跳过过期快照，不覆盖新局数据。
    /// </summary>
    /// <param name="checkpoint">待自动保存的局内断点对象。</param>
    /// <param name="onCompleted">可选完成回调（无论成功、冲突或失败都会在释放内部锁后通知结果）。</param>
    /// <returns>表示当前自动存档排空批次的任务。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="checkpoint" /> 为 <see langword="null" /> 时抛出。</exception>
    public Task EnqueueAutoSave(TCheckpoint checkpoint, Action<DocumentSaveResult>? onCompleted = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(checkpoint);
        if (!CanExecuteAutoSave())
        {
            return Task.CompletedTask;
        }

        var generation = Volatile.Read(ref _checkpointGeneration);
        return EnqueueAutoSaveForGeneration(generation, checkpoint, onCompleted, out _);
    }

    private Task EnqueueAutoSaveForGeneration(
        long expectedGeneration,
        TCheckpoint checkpoint,
        Action<DocumentSaveResult>? onCompleted,
        out bool enqueued)
    {
        Task batchTask;
        bool shouldStartDrain;
        long batchId;
        TaskCompletionSource? batchTcs;
        lock (_autoSaveSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (Volatile.Read(ref _checkpointGeneration) != expectedGeneration)
            {
                enqueued = false;
                return Task.CompletedTask;
            }

            // 若原始 EnqueueAutoSave 覆盖了此前处于排队状态的带追踪请求，需同步解除失效的在途修订占位。
            if (_queuedAutoSave is { OnException: not null })
            {
                OnUntrackedAutoSaveReplacedQueuedLocked();
            }

            enqueued = true;
            batchTask = EnqueueAutoSaveLocked(
                expectedGeneration,
                checkpoint,
                onCompleted,
                onException: null,
                out shouldStartDrain,
                out batchId,
                out batchTcs);
        }

        if (shouldStartDrain && batchTcs is not null)
        {
            _ = DrainAutoSaveAsync(batchId, batchTcs, expectedGeneration, checkpoint, onCompleted, initialException: null);
        }

        return batchTask;
    }

    private Task EnqueueAutoSaveLocked(
        long expectedGeneration,
        TCheckpoint checkpoint,
        Action<DocumentSaveResult>? onCompleted,
        Action? onException,
        out bool shouldStartDrain,
        out long batchId,
        out TaskCompletionSource? batchTcs)
    {
        if (_activeBatchTcs is not null)
        {
            _queuedAutoSave = (expectedGeneration, checkpoint, onCompleted, onException);
            shouldStartDrain = false;
            batchId = 0;
            batchTcs = null;
            return _pendingAutoSave;
        }

        batchTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        batchId = ++_activeBatchId;
        _activeBatchTcs = batchTcs;
        _pendingAutoSave = batchTcs.Task;
        shouldStartDrain = true;
        return batchTcs.Task;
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
        await EnterCheckpointGateOrThrowAsync(cancellationToken).ConfigureAwait(false);
        DocumentLoadResult<TCheckpoint> checkpoint;
        try
        {
            checkpoint = await _checkpointSlot.LoadAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            ExitCheckpointGate();
        }

        _ = await _auxiliarySlots.LoadAllAsync(cancellationToken).ConfigureAwait(false);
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
    ///     依据局内断点槽最近一次观察到的指纹执行受保护保存，并与后台自动存档队列串行化，避免并发写入交错破坏槽位状态。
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
        ArgumentNullException.ThrowIfNull(checkpoint);
        await EnterCheckpointGateOrThrowAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var result = await _checkpointSlot.SaveAsync(checkpoint, confirmRecovery, cancellationToken)
                .ConfigureAwait(false);
            if (result.Status == DocumentSaveStatus.Saved)
            {
                Interlocked.Increment(ref _checkpointWriteVersion);
            }

            return result;
        }
        finally
        {
            ExitCheckpointGate();
        }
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
            ObjectDisposedException.ThrowIf(_disposed, this);
            settlementGeneration = Interlocked.Increment(ref _checkpointGeneration);
            _queuedAutoSave = null;
            ResetDebounceStateLocked();
            inFlight = _pendingAutoSave;
        }

        await AwaitInFlightAutoSaveAsync(inFlight, cancellationToken).ConfigureAwait(false);

        var profileResult = await _profileSlot.SaveAsync(profile, confirmRecovery, cancellationToken)
            .ConfigureAwait(false);
        if (profileResult.Status != DocumentSaveStatus.Saved)
        {
            return new GuardedSettlementResult(profileResult);
        }

        if (!clearCheckpoint)
        {
            ClearPendingCheckpointCleanup();
            return new GuardedSettlementResult(profileResult);
        }

        var deleteResult = await SettleCheckpointCleanupAsync(
            settlementGeneration,
            confirmRecovery,
            cancellationToken).ConfigureAwait(false);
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
        if (!TryGetPendingCheckpointCleanup().HasValue)
        {
            return new DocumentDeleteResult(Succeeded: true);
        }

        await EnterCheckpointGateOrThrowAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (TryGetPendingCheckpointCleanup() is not { } pending)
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

            var result = await ClearCheckpointCoreLockedAsync(confirmRecovery, cancellationToken).ConfigureAwait(false);
            if (result.Succeeded)
            {
                ClearPendingCheckpointCleanup(pending);
            }

            return result;
        }
        finally
        {
            ExitCheckpointGate();
        }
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
            ObjectDisposedException.ThrowIf(_disposed, this);
            Interlocked.Increment(ref _checkpointGeneration);
            _queuedAutoSave = null;
            ResetDebounceStateLocked();
            inFlight = _pendingAutoSave;
        }

        await AwaitInFlightAutoSaveAsync(inFlight, cancellationToken).ConfigureAwait(false);
        await EnterCheckpointGateOrThrowAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var result = await ClearCheckpointCoreLockedAsync(confirmRecovery, cancellationToken).ConfigureAwait(false);
            if (result.Succeeded)
            {
                ClearPendingCheckpointCleanup();
            }

            return result;
        }
        finally
        {
            ExitCheckpointGate();
        }
    }

    private async Task<DocumentDeleteResult> SettleCheckpointCleanupAsync(
        long settlementGeneration,
        bool confirmRecovery,
        CancellationToken cancellationToken)
    {
        await EnterCheckpointGateOrThrowAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (Volatile.Read(ref _checkpointGeneration) != settlementGeneration)
            {
                return new DocumentDeleteResult(Succeeded: false) { Conflict = true };
            }

            var pending = (
                settlementGeneration,
                Volatile.Read(ref _checkpointWriteVersion),
                _checkpointSlot.Observed?.Fingerprint);
            SetPendingCheckpointCleanup(pending);

            var deleteResult = await ClearCheckpointCoreLockedAsync(confirmRecovery, cancellationToken)
                .ConfigureAwait(false);
            if (deleteResult.Succeeded)
            {
                ClearPendingCheckpointCleanup(pending);
            }

            return deleteResult;
        }
        finally
        {
            ExitCheckpointGate();
        }
    }

    private Task<DocumentDeleteResult> ClearCheckpointCoreLockedAsync(
        bool confirmRecovery,
        CancellationToken cancellationToken)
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
        Action<DocumentSaveResult>? initialCompleted,
        Action? initialException)
    {
        var current = (
            Generation: initialGeneration,
            Checkpoint: initialCheckpoint,
            OnCompleted: initialCompleted,
            OnException: initialException);
        List<Exception>? batchExceptions = null;
        try
        {
            while (true)
            {
                var (shouldContinue, itemException) = await ExecuteAutoSaveItemAsync(current).ConfigureAwait(false);
                if (itemException is not null)
                {
                    batchExceptions ??= [];
                    batchExceptions.Add(itemException);
                }

                if (!shouldContinue)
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
            batchExceptions ??= [];
            batchExceptions.Add(ex);
        }
        finally
        {
            lock (_autoSaveSync)
            {
                ReleaseActiveBatchLocked(batchId);
            }

            CompleteBatchTask(batchTcs, batchExceptions);
        }
    }

    private async Task<(bool ShouldContinue, Exception? ItemException)> ExecuteAutoSaveItemAsync(
        (long Generation, TCheckpoint Checkpoint, Action<DocumentSaveResult>? OnCompleted, Action? OnException) item)
    {
        if (_disposed || Volatile.Read(ref _checkpointGeneration) != item.Generation)
        {
            return (!_disposed, null);
        }

        if (!await TryEnterCheckpointGateAsync(CancellationToken.None).ConfigureAwait(false))
        {
            return (false, null);
        }

        DocumentSaveResult? result;
        try
        {
            if (_disposed || Volatile.Read(ref _checkpointGeneration) != item.Generation)
            {
                return (!_disposed, null);
            }

            result = await _checkpointSlot.SaveAsync(item.Checkpoint).ConfigureAwait(false);
            if (result.Status == DocumentSaveStatus.Saved)
            {
                Interlocked.Increment(ref _checkpointWriteVersion);
            }
        }
        catch (ObjectDisposedException) when (_disposed)
        {
            return (false, null);
        }
        catch (Exception ex)
        {
            item.OnException?.Invoke();
            return (!_disposed, ex);
        }
        finally
        {
            ExitCheckpointGate();
        }

        // 在完全释放 _autoSaveSync 与 _checkpointGate 后调用用户回调，避免回调重入死锁；
        // 同时捕获回调异常并交由批次任务向上传播，确保后续已排队的快照与批次清理不会被跳过。
        return InvokeAutoSaveCompleted(item.OnCompleted, result);
    }

    private (bool ShouldContinue, Exception? ItemException) InvokeAutoSaveCompleted(
        Action<DocumentSaveResult>? onCompleted,
        DocumentSaveResult? result)
    {
        if (_disposed || result is null || onCompleted is null)
        {
            return (!_disposed, null);
        }

        try
        {
            onCompleted(result);
            return (!_disposed, null);
        }
        catch (Exception ex)
        {
            return (!_disposed, ex);
        }
    }

    private async Task EnterCheckpointGateOrThrowAsync(CancellationToken cancellationToken)
    {
        var entered = await TryEnterCheckpointGateAsync(cancellationToken).ConfigureAwait(false);
        ObjectDisposedException.ThrowIf(!entered, this);
    }

    private async Task<bool> TryEnterCheckpointGateAsync(CancellationToken cancellationToken)
    {
        lock (_autoSaveSync)
        {
            if (_disposed)
            {
                return false;
            }

            _activeCheckpointOps++;
        }

        try
        {
            await _checkpointGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            ReleaseCheckpointOperationRef();
            throw;
        }

        if (_disposed)
        {
            ExitCheckpointGate();
            return false;
        }

        return true;
    }

    private void ExitCheckpointGate()
    {
        _checkpointGate.Release();
        ReleaseCheckpointOperationRef();
    }

    private void ReleaseCheckpointOperationRef()
    {
        var shouldDisposeGate = false;
        lock (_autoSaveSync)
        {
            _activeCheckpointOps--;
            if (_disposed && _activeCheckpointOps == 0 && !_checkpointGateDisposed)
            {
                _checkpointGateDisposed = true;
                shouldDisposeGate = true;
            }
        }

        if (shouldDisposeGate)
        {
            _checkpointGate.Dispose();
        }
    }

    private static async Task AwaitInFlightAutoSaveAsync(Task inFlight, CancellationToken cancellationToken)
    {
        try
        {
            await inFlight.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // 前序自动存档异常仍通过 EnqueueAutoSave 返回的任务向其调用方暴露，
            // 不应阻断后续会话启动、结算或断点清理流程。
        }
    }

    private static void CompleteBatchTask(TaskCompletionSource batchTcs, List<Exception>? batchExceptions)
    {
        if (batchExceptions is null || batchExceptions.Count == 0)
        {
            batchTcs.TrySetResult();
            return;
        }

        var exception = batchExceptions.Count == 1
            ? batchExceptions[0]
            : new AggregateException("One or more auto-save items failed.", batchExceptions);
        batchTcs.TrySetException(exception);
    }

    private (long Generation, long WriteVersion, string? ExpectedFingerprint)? TryGetPendingCheckpointCleanup()
    {
        lock (_autoSaveSync)
        {
            return _pendingCheckpointCleanup;
        }
    }

    private void SetPendingCheckpointCleanup(
        (long Generation, long WriteVersion, string? ExpectedFingerprint) pending)
    {
        lock (_autoSaveSync)
        {
            _pendingCheckpointCleanup = pending;
        }
    }

    private void ClearPendingCheckpointCleanup(
        (long Generation, long WriteVersion, string? ExpectedFingerprint)? expected = null)
    {
        lock (_autoSaveSync)
        {
            if (expected is null ||
                (_pendingCheckpointCleanup is { } current &&
                 current.Generation == expected.Value.Generation &&
                 current.WriteVersion == expected.Value.WriteVersion &&
                 string.Equals(current.ExpectedFingerprint, expected.Value.ExpectedFingerprint, StringComparison.Ordinal)))
            {
                _pendingCheckpointCleanup = null;
            }
        }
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
        var shouldDisposeGate = false;
        lock (_autoSaveSync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _queuedAutoSave = null;
            if (_activeCheckpointOps == 0 && !_checkpointGateDisposed)
            {
                _checkpointGateDisposed = true;
                shouldDisposeGate = true;
            }
        }

        if (shouldDisposeGate)
        {
            _checkpointGate.Dispose();
        }

        _auxiliarySlots.Dispose();
        if (_ownsSlots)
        {
            _profileSlot.Dispose();
            _checkpointSlot.Dispose();
        }
    }
}
