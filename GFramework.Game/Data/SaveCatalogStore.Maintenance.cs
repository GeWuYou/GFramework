// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Data;
using Microsoft.Extensions.Logging;

namespace GFramework.Game.Data;

/// <summary>
///     为 <see cref="SaveCatalogStore{TEntry, TPayload}" /> 提供仅更新目录元数据、保留策略与固定槽位驱逐、
///     以及孤立载荷清理（Orphan Payload Sweep）维护能力。
/// </summary>
public sealed partial class SaveCatalogStore<TEntry, TPayload>
{
    /// <summary>
    ///     仅更新目录中指定槽位的条目元数据并持久化目录索引，不读取也不重写对应的底层载荷文件。
    /// </summary>
    /// <param name="slotId">目标槽位唯一标识。</param>
    /// <param name="updateEntry">接收当前条目并返回更新后条目的纯函数（不可更改槽位标识或载荷存储键）。</param>
    /// <param name="confirmRecovery">仅当允许覆盖损坏或不兼容目录时传 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>成功更新并持久化目录返回 <see langword="true" />；槽位不存在或目录写入失败返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="updateEntry" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="InvalidOperationException">更新后的条目更改了槽位标识、载荷存储键或返回 <see langword="null" /> 时抛出。</exception>
    public async Task<bool> UpdateEntryMetadataAsync(
        string slotId,
        Func<TEntry, TEntry> updateEntry,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(updateEntry);
        if (string.IsNullOrWhiteSpace(slotId))
        {
            return false;
        }

        using var gateLease = await AcquireGateAsync(cancellationToken).ConfigureAwait(false);
        await EnsureCatalogLoadedLockedAsync(cancellationToken).ConfigureAwait(false);

        var index = FindEntryIndexLocked(slotId);
        if (index < 0 || !CanWriteCatalogLocked(confirmRecovery))
        {
            return false;
        }

        var existing = _entries[index];
        var updated = updateEntry(existing)
                      ?? throw new InvalidOperationException("Entry metadata updater returned null.");

        ValidateMetadataOnlyUpdate(existing, updated);

        _entries[index] = updated;
        PublishSnapshotsLocked();

        bool persisted;
        try
        {
            persisted = await PersistCatalogLockedAsync(confirmRecovery, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            _entries[index] = existing;
            PublishSnapshotsLocked();
            throw;
        }

        if (!persisted)
        {
            _entries[index] = existing;
            PublishSnapshotsLocked();
            return false;
        }

        return true;
    }

    /// <summary>
    ///     仅更新目录头部元数据（<see cref="SaveCatalogHeader" />）并持久化目录索引，不读取也不重写任何槽位载荷文件。
    /// </summary>
    /// <param name="updateHeader">修改头部副本的委托。</param>
    /// <param name="confirmRecovery">仅当允许覆盖损坏或不兼容目录时传 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>目录头部更新并持久化成功返回 <see langword="true" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="updateHeader" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="NotSupportedException">
    ///     当前实例通过旧版仅条目委托构造函数创建（<see cref="SupportsHeaderPersistence" /> 为 <see langword="false" />），
    ///     底层目录序列化器不会持久化 <see cref="SaveCatalogHeader" /> 时抛出。
    /// </exception>
    public async Task<bool> UpdateCatalogHeaderAsync(
        Action<SaveCatalogHeader> updateHeader,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(updateHeader);
        if (!_supportsHeaderPersistence)
        {
            throw new NotSupportedException(
                "Catalog header persistence is not supported when SaveCatalogStore is constructed with entries-only delegate constructors. " +
                "Construct SaveCatalogStore with a SaveCatalogStoreCodec (for example, SaveCatalogStoreCodec.CreateJsonEnvelopeUtf8) to persist SaveCatalogHeader metadata.");
        }

        using var gateLease = await AcquireGateAsync(cancellationToken).ConfigureAwait(false);
        await EnsureCatalogLoadedLockedAsync(cancellationToken).ConfigureAwait(false);
        if (!CanWriteCatalogLocked(confirmRecovery))
        {
            return false;
        }

        var previousHeader = _header.Clone();
        var nextHeader = _header.Clone();
        updateHeader(nextHeader);

        _header = nextHeader;
        PublishSnapshotsLocked();

        bool persisted;
        try
        {
            persisted = await PersistCatalogLockedAsync(confirmRecovery, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            _header = previousHeader;
            PublishSnapshotsLocked();
            throw;
        }

        if (!persisted)
        {
            _header = previousHeader;
            PublishSnapshotsLocked();
            return false;
        }

        return true;
    }

    /// <summary>
    ///     按当前 <see cref="MaxEntries" />、<see cref="IsPinnedPredicate" /> 与 <see cref="EvictionOrderComparer" />
    ///     执行一次显式保留策略驱逐，仅移除未固定的较旧条目并清理其载荷文件。
    /// </summary>
    /// <param name="confirmRecovery">仅当允许覆盖损坏或不兼容目录时传 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>本次成功驱逐的槽位标识列表（按驱逐先后顺序）。</returns>
    public async Task<IReadOnlyList<string>> ApplyRetentionAsync(
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        using var gateLease = await AcquireGateAsync(cancellationToken).ConfigureAwait(false);
        await EnsureCatalogLoadedLockedAsync(cancellationToken).ConfigureAwait(false);
        return await EnforceRetentionLockedAsync(protectedSlotId: null, confirmRecovery, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    ///     扫描指定存储目录，清理未被任何当前活跃目录条目引用且非目录索引自身的孤立载荷文件。
    /// </summary>
    /// <param name="payloadDirectory">待扫描的存储目录路径（空字符串表示存储根目录）。</param>
    /// <param name="predicate">
    ///     可选的过滤谓词（参数为组合后的完整存储键）；仅对返回 <see langword="true" /> 的候选孤立文件执行删除，
    ///     可用于限定只清理特定前缀或后缀的存档文件。为 <see langword="null" /> 时检查目录内所有非保护文件。
    /// </param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>包含扫描总数、已清理键列表与失败键列表的结果对象。</returns>
    /// <exception cref="InvalidOperationException">
    ///     目录当前处于损坏、不兼容或读取失败状态，无法安全判定活跃引用集合时抛出，以防误删玩家有效载荷。
    /// </exception>
    public async Task<SaveCatalogSweepResult> SweepOrphanPayloadsAsync(
        string payloadDirectory = "",
        Func<string, bool>? predicate = null,
        CancellationToken cancellationToken = default)
    {
        using var gateLease = await AcquireGateAsync(cancellationToken).ConfigureAwait(false);

        // 每次清理前均从底层存储重新加载最新目录快照（经由共享存储锁），避免跨实例缓存陈旧导致误删新存档。
        var initialStatus = await LoadCatalogLockedAsync(cancellationToken).ConfigureAwait(false);
        EnsureCatalogSafeForSweep(initialStatus);

        var directory = payloadDirectory ?? string.Empty;
        var files = await _storage.ListFilesAsync(directory, cancellationToken).ConfigureAwait(false);
        if (files.Count == 0)
        {
            return new SaveCatalogSweepResult(0, [], []);
        }

        // 在列举候选文件后再次刷新目录，防止列举期间并发写入的新槽位载荷尚未计入保护集合。
        var refreshedStatus = await LoadCatalogLockedAsync(cancellationToken).ConfigureAwait(false);
        EnsureCatalogSafeForSweep(refreshedStatus);

        var protectedKeys = BuildProtectedStorageKeysLocked();
        var sweptKeys = new List<string>();
        var failedKeys = new List<string>();
        for (var i = 0; i < files.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var candidateKey = CombineDirectoryAndFile(directory, files[i]);
            var normalizedCandidate = NormalizeStorageKey(candidateKey);

            if (protectedKeys.Contains(normalizedCandidate))
            {
                continue;
            }

            if (predicate is not null && !predicate(candidateKey))
            {
                continue;
            }

            await TrySweepCandidateAsync(candidateKey, sweptKeys, failedKeys, cancellationToken)
                .ConfigureAwait(false);
        }

        return new SaveCatalogSweepResult(files.Count, sweptKeys, failedKeys);
    }

    private static void EnsureCatalogSafeForSweep(DocumentLoadStatus status)
    {
        if (status is not (DocumentLoadStatus.Valid or DocumentLoadStatus.Missing))
        {
            throw new InvalidOperationException(
                $"Cannot sweep orphan payloads while catalog status is '{status}'.");
        }
    }

    private void ValidateMetadataOnlyUpdate(TEntry existing, TEntry updated)
    {
        var existingSlotId = _getSlotId(existing);
        var updatedSlotId = _getSlotId(updated);
        if (!string.Equals(existingSlotId, updatedSlotId, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Header-only metadata update cannot change slot id from '{existingSlotId}' to '{updatedSlotId}'.");
        }

        var existingPayloadKey = NormalizeStorageKey(_getPayloadKey(existing));
        var updatedPayloadKey = NormalizeStorageKey(_getPayloadKey(updated));
        if (!string.Equals(existingPayloadKey, updatedPayloadKey, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Header-only metadata update cannot change payload key from '{_getPayloadKey(existing)}' to '{_getPayloadKey(updated)}'.");
        }
    }

    private async Task<IReadOnlyList<string>> EnforceRetentionLockedAsync(
        string? protectedSlotId,
        bool confirmRecovery,
        CancellationToken cancellationToken)
    {
        if (_maxEntries is not { } maxEntries || _entries.Count <= maxEntries || !CanWriteCatalogLocked(confirmRecovery))
        {
            return [];
        }

        var excessCount = _entries.Count - maxEntries;
        var victims = SelectEvictionCandidatesLocked(protectedSlotId, excessCount);
        if (victims.Count == 0)
        {
            return [];
        }

        var previousSnapshot = new List<TEntry>(_entries);
        var victimIndices = new HashSet<int>();
        for (var i = 0; i < victims.Count; i++)
        {
            victimIndices.Add(victims[i].Index);
        }

        var remaining = new List<TEntry>(_entries.Count - victims.Count);
        for (var i = 0; i < _entries.Count; i++)
        {
            if (!victimIndices.Contains(i))
            {
                remaining.Add(_entries[i]);
            }
        }

        _entries = remaining;
        PublishSnapshotsLocked();

        bool persisted;
        try
        {
            persisted = await PersistCatalogLockedAsync(confirmRecovery, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            _entries = previousSnapshot;
            PublishSnapshotsLocked();
            throw;
        }

        if (!persisted)
        {
            _entries = previousSnapshot;
            PublishSnapshotsLocked();
            return [];
        }

        var evictedSlotIds = new List<string>(victims.Count);
        for (var i = 0; i < victims.Count; i++)
        {
            var victim = victims[i].Entry;
            evictedSlotIds.Add(_getSlotId(victim));
            await TryDeletePayloadSlotAsync(_getPayloadKey(victim), cancellationToken).ConfigureAwait(false);
        }

        return evictedSlotIds;
    }

    private List<(int Index, TEntry Entry)> SelectEvictionCandidatesLocked(string? protectedSlotId, int excessCount)
    {
        var isPinned = IsPinnedPredicate;
        var candidates = new List<(int Index, TEntry Entry)>();
        for (var i = 0; i < _entries.Count; i++)
        {
            var entry = _entries[i];
            if (protectedSlotId is not null &&
                string.Equals(_getSlotId(entry), protectedSlotId, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (isPinned is not null && isPinned(entry))
            {
                continue;
            }

            candidates.Add((i, entry));
        }

        if (candidates.Count == 0)
        {
            return candidates;
        }

        var comparer = EvictionOrderComparer;
        if (comparer is not null)
        {
            candidates.Sort((left, right) =>
            {
                var order = comparer.Compare(left.Entry, right.Entry);
                return order != 0 ? order : left.Index.CompareTo(right.Index);
            });
        }

        if (candidates.Count > excessCount)
        {
            candidates.RemoveRange(excessCount, candidates.Count - excessCount);
        }

        return candidates;
    }

    private HashSet<string> BuildProtectedStorageKeysLocked()
    {
        var protectedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            NormalizeStorageKey(_catalogKey),
            NormalizeStorageKey(_catalogSlot.CorruptSidecarKey),
            NormalizeStorageKey(_catalogSlot.BackupSidecarKey),
        };

        for (var i = 0; i < _entries.Count; i++)
        {
            var payloadKey = _getPayloadKey(_entries[i]);
            if (!string.IsNullOrWhiteSpace(payloadKey))
            {
                protectedKeys.Add(NormalizeStorageKey(payloadKey));
            }
        }

        return protectedKeys;
    }

    private async Task TrySweepCandidateAsync(
        string candidateKey,
        List<string> sweptKeys,
        List<string> failedKeys,
        CancellationToken cancellationToken)
    {
        try
        {
            await _storage.DeleteAsync(candidateKey, cancellationToken).ConfigureAwait(false);
            sweptKeys.Add(candidateKey);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger?.LogWarning(ex, "Failed to sweep orphan payload '{PayloadKey}'.", candidateKey);
            failedKeys.Add(candidateKey);
        }
    }

    private static string CombineDirectoryAndFile(string directory, string fileName)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            return fileName;
        }

        var normalizedDir = directory.Trim().Replace('\\', '/');
        if (normalizedDir.EndsWith("://", StringComparison.Ordinal))
        {
            return normalizedDir + fileName;
        }

        return $"{normalizedDir.TrimEnd('/')}/{fileName}";
    }
}
