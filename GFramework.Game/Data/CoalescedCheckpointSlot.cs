// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;

namespace GFramework.Game.Data;

/// <summary>
///     开箱即用的单文件持久化检查点门面：统一封装 <see cref="IStorage" />、<see cref="VersionedDocumentStore{T}" />、
///     <see cref="GuardedDocumentSlot{T}" />、确定性防抖与最新优先合并写入以及 <c>.bak</c>/<c>.corrupt</c> 侧车保护，
///     将常见游戏局内断点与进度检查点服务壳收敛至极简调用面。
/// </summary>
/// <typeparam name="T">检查点文档业务模型类型。</typeparam>
public sealed class CoalescedCheckpointSlot<T> : IAsyncDisposable, IDisposable
    where T : class
{
    private readonly GuardedDocumentSlot<T> _slot;
    private readonly bool _ownsSlot;
    private readonly bool _confirmRecoveryOnWrite;
    private readonly Action<DocumentSaveResult>? _onSaveCompleted;
    private readonly Action<Exception>? _onSaveError;
    private int _disposed;

    /// <summary>
    ///     使用 <see cref="IStorage" /> 与零反射 UTF-8 编解码委托初始化检查点门面。
    /// </summary>
    /// <param name="storage">底层全异步存储实现。</param>
    /// <param name="key">检查点文档存储键或路径。</param>
    /// <param name="serializeUtf8">将检查点对象序列化为 UTF-8 字节序列的委托。</param>
    /// <param name="parseUtf8">将 UTF-8 字节序列解析为 <see cref="DocumentParseResult{T}" /> 的委托。</param>
    /// <param name="options">可选的防抖、迁移、侧车与门控选项。</param>
    public CoalescedCheckpointSlot(
        IStorage storage,
        string key,
        Func<T, ReadOnlyMemory<byte>> serializeUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8,
        CoalescedCheckpointSlotOptions<T>? options = null)
        : this(
            CreateConfiguredSlot(
                new VersionedDocumentStore<T>(
                    storage,
                    key,
                    serializeUtf8,
                    parseUtf8,
                    options?.Logger,
                    options?.DeleteOverride),
                options),
            ownsSlot: true,
            options)
    {
    }

    /// <summary>
    ///     使用 <see cref="IStorage" /> 与 <see cref="AotJsonDocumentCodec.CreateVersionedUtf8{T}" /> 返回的编解码元组初始化检查点门面。
    /// </summary>
    /// <param name="storage">底层全异步存储实现。</param>
    /// <param name="key">检查点文档存储键或路径。</param>
    /// <param name="codec">包含 UTF-8 序列化与解析委托的元组。</param>
    /// <param name="options">可选的防抖、迁移、侧车与门控选项。</param>
    public CoalescedCheckpointSlot(
        IStorage storage,
        string key,
        (Func<T, ReadOnlyMemory<byte>> SerializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> ParseUtf8) codec,
        CoalescedCheckpointSlotOptions<T>? options = null)
        : this(storage, key, codec.SerializeUtf8, codec.ParseUtf8, options)
    {
    }

    /// <summary>
    ///     使用 <see cref="IStorage" /> 与文本编解码委托初始化检查点门面。
    /// </summary>
    /// <param name="storage">底层全异步存储实现。</param>
    /// <param name="key">检查点文档存储键或路径。</param>
    /// <param name="serialize">将检查点对象序列化为 JSON 文本的委托。</param>
    /// <param name="parse">将文本解析为 <see cref="DocumentParseResult{T}" /> 的委托。</param>
    /// <param name="options">可选的防抖、迁移、侧车与门控选项。</param>
    public CoalescedCheckpointSlot(
        IStorage storage,
        string key,
        Func<T, string> serialize,
        Func<string, DocumentParseResult<T>> parse,
        CoalescedCheckpointSlotOptions<T>? options = null)
        : this(
            CreateConfiguredSlot(
                new VersionedDocumentStore<T>(
                    storage,
                    key,
                    serialize,
                    parse,
                    options?.Logger,
                    options?.DeleteOverride),
                options),
            ownsSlot: true,
            options)
    {
    }

    /// <summary>
    ///     包装既有的 <see cref="GuardedDocumentSlot{T}" /> 实例创建检查点门面。
    /// </summary>
    /// <param name="slot">底层有状态守卫槽。</param>
    /// <param name="ownsSlot">释放本门面时是否同时释放 <paramref name="slot" />（默认 <see langword="true" />）。</param>
    /// <param name="options">可选的防抖、侧车与回调选项。</param>
    /// <exception cref="ArgumentNullException"><paramref name="slot" /> 为 <see langword="null" /> 时抛出。</exception>
    public CoalescedCheckpointSlot(
        GuardedDocumentSlot<T> slot,
        bool ownsSlot = true,
        CoalescedCheckpointSlotOptions<T>? options = null)
    {
        _slot = slot ?? throw new ArgumentNullException(nameof(slot));
        _ownsSlot = ownsSlot;
        _confirmRecoveryOnWrite = options?.ConfirmRecoveryOnWrite ?? false;
        _onSaveCompleted = options?.OnSaveCompleted;
        _onSaveError = options?.OnSaveError;
        ApplySlotOptions(_slot, options);
    }

    /// <summary>获取底层有状态守卫槽实例。</summary>
    public GuardedDocumentSlot<T> Slot => _slot;

    /// <summary>获取当前是否存在尚未完成入队落盘的脏状态。</summary>
    public bool IsDirty => _slot.IsCoalescedDirty;

    /// <summary>获取后台最新优先合并写入器当前是否存在在途或待写快照。</summary>
    public bool HasPendingWrites => _slot.HasPendingCoalescedWrites;

    /// <summary>获取最近一次通过合并写入通道成功提交的修订号；尚未成功提交时为 <c>0</c>。</summary>
    public long LastFlushedRevision => _slot.LastFlushedRevision;

    /// <summary>获取最近一次观察到的文档加载状态。</summary>
    public DocumentLoadStatus Status => _slot.Status;

    /// <summary>获取最近一次有效加载或保存的检查点文档实例。</summary>
    public T? Value => _slot.Value;

    /// <summary>获取最近一次完整观察到的加载结果（含 SHA-256 指纹与错误详情）。</summary>
    public DocumentLoadResult<T>? Observed => _slot.Observed;

    /// <summary>获取覆写前备份侧车存储键（默认 <c>&lt;key&gt;.bak</c>）。</summary>
    public string BackupSidecarKey => _slot.BackupSidecarKey;

    /// <summary>获取损坏/被拒字节侧车存储键（默认 <c>&lt;key&gt;.corrupt</c>）。</summary>
    public string CorruptSidecarKey => _slot.CorruptSidecarKey;

    /// <summary>
    ///     使用内部单调递增修订号将检查点标记为脏。
    /// </summary>
    /// <param name="highPriority">为 <see langword="true" /> 时在下一次步进或刷盘时绕过防抖静默与最小间隔限制。</param>
    /// <returns>分配的新修订号。</returns>
    public long MarkDirty(bool highPriority = false)
    {
        ThrowIfDisposed();
        return _slot.MarkDirty(highPriority);
    }

    /// <summary>
    ///     使用调用方维护的单调修订号将检查点标记为脏；若不高于最近已落盘修订号则自动短路跳过。
    /// </summary>
    /// <param name="revision">单调业务修订号。</param>
    /// <param name="highPriority">是否为高优先级刷盘请求。</param>
    public void MarkDirty(long revision, bool highPriority = false)
    {
        ThrowIfDisposed();
        _slot.MarkDirty(revision, highPriority);
    }

    /// <summary>
    ///     异步读取并解析主检查点文档，同时更新观察指纹；当启用损坏侧车且遇到损坏或不兼容文档时自动留存原始字节。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>包含状态、值、指纹与错误的加载结果。</returns>
    public Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        return _slot.LoadAsync(cancellationToken);
    }

    /// <summary>
    ///     异步读取并解析 <see cref="BackupSidecarKey" /> 对应的备份侧车文档（不改变主文档当前观察指纹）。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>备份侧车加载结果。</returns>
    public Task<DocumentLoadResult<T>> LoadBackupAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        return _slot.LoadBackupAsync(cancellationToken);
    }

    /// <summary>
    ///     异步加载主检查点文档，并在遇到损坏、不兼容或读取失败时通过恢复决策回调执行重试、保留、覆写或删除。
    /// </summary>
    /// <param name="recoveryResolver">可选的本次调用恢复回调；为空时回退至初始化选项中的回调。</param>
    /// <param name="maxRecoveryAttempts">允许的最大恢复尝试轮次（默认 <c>8</c>）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>恢复处置完成后的最新文档加载结果。</returns>
    public Task<DocumentLoadResult<T>> LoadWithRecoveryAsync(
        Func<DocumentLoadResult<T>, CancellationToken, Task<GuardedDocumentRecoveryDecision<T>>>? recoveryResolver = null,
        int maxRecoveryAttempts = 8,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        return _slot.LoadWithRecoveryAsync(recoveryResolver, maxRecoveryAttempts, cancellationToken);
    }

    /// <summary>
    ///     以非阻塞方式按确定性时间步长推进防抖计时器，并在满足刷盘条件时采样快照入队至后台合并写入器。
    /// </summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <param name="snapshotFactory">仅在确定需要刷盘时调用的不可变或独立快照构造委托。</param>
    /// <param name="confirmRecovery">是否确认覆盖损坏或不兼容旧档。</param>
    /// <returns>成功入队返回 <see langword="true" />；未到期、无脏变更或被门控谓词拒绝返回 <see langword="false" />。</returns>
    public bool TryStepAutosave(
        double deltaSeconds,
        Func<T> snapshotFactory,
        bool confirmRecovery = false)
    {
        ThrowIfDisposed();
        return _slot.TryStepCoalescedSave(
            deltaSeconds,
            snapshotFactory,
            confirmRecovery || _confirmRecoveryOnWrite,
            _onSaveCompleted,
            _onSaveError);
    }

    /// <summary>
    ///     按确定性时间步长推进防抖计时器；若满足刷盘条件则采样快照、通过最新优先合并通道落盘并等待本次写入完成。
    /// </summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <param name="snapshotFactory">仅在确定需要刷盘时调用的不可变或独立快照构造委托。</param>
    /// <param name="confirmRecovery">是否确认覆盖损坏或不兼容旧档。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>本次步进触发并完成落盘返回 <see langword="true" />；未触发返回 <see langword="false" />。</returns>
    public Task<bool> StepAutosaveAsync(
        double deltaSeconds,
        Func<T> snapshotFactory,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        cancellationToken.ThrowIfCancellationRequested();

        var enqueued = TryStepAutosave(deltaSeconds, snapshotFactory, confirmRecovery);
        if (!enqueued)
        {
            return Task.FromResult(result: false);
        }

        return AwaitAutosaveFlushAsync(cancellationToken);
    }

    /// <summary>
    ///     将一份不可变或独立检查点快照直接非阻塞入队至后台最新优先合并写入器。
    /// </summary>
    /// <param name="snapshot">待持久化的检查点快照。</param>
    /// <param name="confirmRecovery">是否确认覆盖损坏或不兼容旧档。</param>
    /// <returns>成功入队返回 <see langword="true" />；被写前谓词拒绝返回 <see langword="false" />。</returns>
    public bool TryEnqueueSave(T snapshot, bool confirmRecovery = false)
    {
        ThrowIfDisposed();
        return _slot.TryEnqueueCoalescedSave(
            snapshot,
            confirmRecovery || _confirmRecoveryOnWrite,
            _onSaveCompleted,
            _onSaveError);
    }

    /// <summary>
    ///     异步等待截至调用时刻全部已入队的后台合并写入完成落盘。
    /// </summary>
    /// <param name="cancellationToken">仅取消当前等待者的取消令牌。</param>
    /// <returns>在待写快照完成落盘后完成的异步任务。</returns>
    public Task FlushAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        return _slot.FlushCoalescedWritesAsync(cancellationToken);
    }

    /// <summary>
    ///     立即绕过防抖窗口刷盘当前脏态（若存在），并等待全部待写快照完成落盘。
    ///     当检查点非脏时不会调用 <paramref name="snapshotFactory" />，仅等待既有在途写入完成。
    /// </summary>
    /// <param name="snapshotFactory">仅在检查点处于脏态时调用的快照构造委托。</param>
    /// <param name="confirmRecovery">是否确认覆盖损坏或不兼容旧档。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>实际触发并落盘了脏态快照返回 <see langword="true" />；无脏态或被写前谓词阻止返回 <see langword="false" />。</returns>
    public async Task<bool> FlushAsync(
        Func<T> snapshotFactory,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(snapshotFactory);
        cancellationToken.ThrowIfCancellationRequested();

        if (_slot.HasPendingCoalescedWrites)
        {
            await _slot.FlushCoalescedWritesAsync(cancellationToken).ConfigureAwait(false);
        }

        if (!_slot.IsCoalescedDirty)
        {
            return false;
        }

        _slot.PromoteDirtyToHighPriority();
        var enqueued = _slot.TryStepCoalescedSave(
            0.0,
            snapshotFactory,
            confirmRecovery || _confirmRecoveryOnWrite,
            _onSaveCompleted,
            _onSaveError);
        if (!enqueued)
        {
            return false;
        }

        await _slot.FlushCoalescedWritesAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    ///     排空当前在途合并写入、清除待写脏态，并在确认观察指纹一致后安全删除磁盘检查点文档。
    ///     若目标文档本身缺失，则视为无操作成功。
    /// </summary>
    /// <param name="confirmRecovery">是否允许删除损坏或不兼容的旧检查点文档。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>删除操作结果。</returns>
    public async Task<DocumentDeleteResult> ClearAsync(
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        cancellationToken.ThrowIfCancellationRequested();

        _slot.ResetDebounceState();
        if (_slot.HasPendingCoalescedWrites)
        {
            try
            {
                await _slot.FlushCoalescedWritesAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                // 前序自动存档写入失败不应阻止局终清理；后续依据最新观察状态执行守卫删除。
            }
        }

        if (_slot.Observed is null)
        {
            _ = await _slot.LoadAsync(cancellationToken).ConfigureAwait(false);
        }

        if (_slot.Status == DocumentLoadStatus.Missing)
        {
            return new DocumentDeleteResult(Succeeded: true);
        }

        var result = await _slot.DeleteObservedAsync(
            confirmRecovery || _confirmRecoveryOnWrite,
            cancellationToken).ConfigureAwait(false);
        if (result.Succeeded)
        {
            _slot.ResetDebounceState();
        }

        return result;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        if (_ownsSlot)
        {
            await _slot.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        if (_ownsSlot)
        {
            _slot.Dispose();
        }
    }

    private async Task<bool> AwaitAutosaveFlushAsync(CancellationToken cancellationToken)
    {
        await _slot.FlushCoalescedWritesAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
    }

    private static GuardedDocumentSlot<T> CreateConfiguredSlot(
        VersionedDocumentStore<T> store,
        CoalescedCheckpointSlotOptions<T>? options)
    {
        if (options?.StoreOptions is { } storeOptions)
        {
            store.ApplyOptions(storeOptions);
        }

        var preserveBackup = options is null ||
                             options.PreserveBackupSnapshot ||
                             (options.StoreOptions?.PreserveBackupSnapshot ?? false);
        var preserveCorrupt = options is null ||
                              options.PreserveCorruptSnapshot ||
                              (options.StoreOptions?.PreserveCorruptSnapshot ?? false);

        store.PreserveBackupSnapshot = preserveBackup;
        store.PreserveCorruptSnapshot = preserveCorrupt;
        return new GuardedDocumentSlot<T>(store);
    }

    private static void ApplySlotOptions(
        GuardedDocumentSlot<T> slot,
        CoalescedCheckpointSlotOptions<T>? options)
    {
        if (options?.DebounceOptions is { } debounce)
        {
            slot.CoalesceDebounceOptions = debounce;
        }
        else
        {
            slot.CoalesceDebounceOptions ??= new AutoSaveDebounceOptions();
        }

        if (options is null)
        {
            return;
        }

        if (options.CanWritePredicate is not null)
        {
            slot.CanWritePredicate = options.CanWritePredicate;
        }

        if (options.RecoveryResolver is not null)
        {
            slot.RecoveryResolver = options.RecoveryResolver;
        }
    }
}
