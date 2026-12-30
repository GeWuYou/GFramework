// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using Microsoft.Extensions.Logging;

namespace GFramework.Game.Data;

/// <summary>
///     为 <see cref="VersionedDocumentStore{T}" /> 提供可选的 <c>.corrupt</c> 拒绝字节保留与 <c>.bak</c> 覆盖前备份能力。
/// </summary>
public sealed partial class VersionedDocumentStore<T>
{
    private const string DefaultCorruptSidecarSuffix = ".corrupt";
    private const string DefaultBackupSidecarSuffix = ".bak";

    private string _corruptSidecarSuffix = DefaultCorruptSidecarSuffix;
    private string _backupSidecarSuffix = DefaultBackupSidecarSuffix;

    /// <summary>
    ///     获取或设置是否在加载遇到损坏或不兼容字节（以及确认恢复覆盖前）时，将原始字节尽力保留至
    ///     <see cref="CorruptSidecarKey" />（默认 <see langword="false" />，保持历史行为不变）。
    /// </summary>
    /// <remarks>
    ///     侧车写入失败时仅记录警告日志，绝不阻断正常的降级加载或恢复写入流程。
    /// </remarks>
    public bool PreserveCorruptSnapshot
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置是否在非恢复覆写主文档前，将上一份已知内容尽力保留至 <see cref="BackupSidecarKey" />
    ///     （默认 <see langword="false" />，保持历史行为不变）。
    /// </summary>
    /// <remarks>
    ///     在确认覆盖损坏或不兼容文档的恢复路径中不会使用受损主档覆盖现有备份；侧车写入失败不会导致主保存失败。
    /// </remarks>
    public bool PreserveBackupSnapshot
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置损坏/被拒字节侧车后缀（默认 <c>".corrupt"</c>）。
    /// </summary>
    /// <exception cref="ArgumentException">后缀为空白或包含路径分隔符/穿越片段时抛出。</exception>
    public string CorruptSidecarSuffix
    {
        get => _corruptSidecarSuffix;
        set => _corruptSidecarSuffix = ValidateSidecarSuffix(value, nameof(value));
    }

    /// <summary>
    ///     获取或设置覆写前备份侧车后缀（默认 <c>".bak"</c>）。
    /// </summary>
    /// <exception cref="ArgumentException">后缀为空白或包含路径分隔符/穿越片段时抛出。</exception>
    public string BackupSidecarSuffix
    {
        get => _backupSidecarSuffix;
        set => _backupSidecarSuffix = ValidateSidecarSuffix(value, nameof(value));
    }

    /// <summary>
    ///     获取当前主文档对应的损坏/被拒字节侧车存储键。
    /// </summary>
    public string CorruptSidecarKey => _key + _corruptSidecarSuffix;

    /// <summary>
    ///     获取当前主文档对应的最近有效备份侧车存储键。
    /// </summary>
    public string BackupSidecarKey => _key + _backupSidecarSuffix;

    /// <summary>
    ///     异步读取并解析 <see cref="BackupSidecarKey" /> 对应的备份侧车文档，便于主文档损坏时进行显式回退恢复。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>备份侧车文档的完整加载结果（不存在时返回 <see cref="DocumentLoadStatus.Missing" />）。</returns>
    public async Task<DocumentLoadResult<T>> LoadBackupAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();

        var backupKey = BackupSidecarKey;
        using var lease = await VersionedDocumentStoreLocks.AcquireAsync(_storage, backupKey, cancellationToken)
            .ConfigureAwait(false);
        StorageSnapshot snapshot;
        try
        {
            snapshot = await _storage.ReadSnapshotAsync(backupKey, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return new DocumentLoadResult<T>(DocumentLoadStatus.Missing, default);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Failed to read backup sidecar '{BackupKey}'.", backupKey);
            return new DocumentLoadResult<T>(DocumentLoadStatus.ReadFailed, default, Message: ex.Message, Error: ex);
        }

        return await ParseLoadedSnapshotAsync(snapshot, cancellationToken).ConfigureAwait(false);
    }

    private async Task<StorageSnapshot?> TryReadExistingSnapshotLockedAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _storage.ReadSnapshotAsync(_key, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Best-effort read of existing document '{DocumentKey}' before backup preservation failed.", _key);
            return null;
        }
    }

    private async Task TryPreserveSidecarBeforeOverwriteAsync(
        StorageSnapshot? existingSnapshot,
        bool isRecoveryOverwrite,
        CancellationToken cancellationToken)
    {
        if (existingSnapshot is null)
        {
            return;
        }

        if (isRecoveryOverwrite)
        {
            // 恢复覆盖路径中保护既有 .bak 不被损坏主档冲掉，并在启用时保留被拒字节至 .corrupt。
            if (PreserveCorruptSnapshot)
            {
                await TryPreserveSidecarSnapshotAsync(CorruptSidecarKey, existingSnapshot, cancellationToken)
                    .ConfigureAwait(false);
            }

            return;
        }

        if (PreserveBackupSnapshot)
        {
            await TryPreserveSidecarSnapshotAsync(BackupSidecarKey, existingSnapshot, cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private async Task TryPreserveSidecarSnapshotAsync(
        string sidecarKey,
        StorageSnapshot snapshot,
        CancellationToken cancellationToken)
    {
        try
        {
            await _storage.WriteSnapshotAsync(sidecarKey, snapshot, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Best-effort sidecar preservation failed for '{SidecarKey}'.", sidecarKey);
        }
    }

    private static string ValidateSidecarSuffix(string suffix, string paramName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(suffix, paramName);
        var trimmed = suffix.Trim();
        if (trimmed.Contains('/', StringComparison.Ordinal) ||
            trimmed.Contains('\\', StringComparison.Ordinal) ||
            trimmed.Contains("..", StringComparison.Ordinal))
        {
            throw new ArgumentException("Sidecar suffix cannot contain path separators or traversal segments.", paramName);
        }

        return trimmed;
    }
}
