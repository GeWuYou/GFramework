// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Data;

namespace GFramework.Game.Data;

/// <summary>
///     协调主档案（Profile）与局内断点（Checkpoint）两个 <see cref="GuardedDocumentSlot{T}" /> 的单文件守卫存档工作流，
///     统一管理加载、恢复确认状态、受保护保存与断点清理，避免游戏侧重复编排双槽状态机。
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
    public Task<DocumentSaveResult> SaveCheckpointAsync(
        TCheckpoint checkpoint,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _checkpointSlot.SaveAsync(checkpoint, confirmRecovery, cancellationToken);
    }

    /// <summary>
    ///     在确认断点指纹未发生外部变更后安全删除当前局内断点；若断点本身已缺失则视为成功无操作。
    /// </summary>
    /// <param name="confirmRecovery">已明确确认清理损坏或不兼容断点时传 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>删除结果。</returns>
    public Task<DocumentDeleteResult> ClearCheckpointAsync(
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_checkpointSlot.Status == DocumentLoadStatus.Missing)
        {
            return Task.FromResult(new DocumentDeleteResult(Succeeded: true));
        }

        return _checkpointSlot.DeleteObservedAsync(confirmRecovery, cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_ownsSlots)
        {
            _profileSlot.Dispose();
            _checkpointSlot.Dispose();
        }
    }
}
