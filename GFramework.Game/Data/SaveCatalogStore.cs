// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using Microsoft.Extensions.Logging;

namespace GFramework.Game.Data;

/// <summary>
///     通用多槽位存档目录与独立槽位载荷协调器：
///     基于 <see cref="GuardedDocumentSlot{T}" /> 管理一份目录索引文档与多份独立槽位载荷文档，
///     写入时先落盘载荷再更新目录，删除时先持久化目录再清理载荷，避免出现指向缺失载荷的悬空目录项。
/// </summary>
/// <typeparam name="TEntry">目录索引条目类型。</typeparam>
/// <typeparam name="TPayload">独立槽位载荷业务类型。</typeparam>
/// <remarks>
///     线程安全契约：约定在宿主串行流程（如主线程存档协调器）调用；底层文档写入由 <see cref="VersionedDocumentStore{T}" /> 按键串行保护。
///     调用方保留底层 <see cref="IStorage" /> 的所有权，<see cref="Dispose" /> 仅释放内部目录文档槽。
/// </remarks>
public sealed class SaveCatalogStore<TEntry, TPayload> : IDisposable
    where TEntry : class
    where TPayload : class
{
    private readonly IStorage _storage;
    private readonly Func<TEntry, string> _getSlotId;
    private readonly Func<TEntry, string> _getPayloadKey;
    private readonly Func<TPayload, string>? _serializePayloadText;
    private readonly Func<string, DocumentParseResult<TPayload>>? _parsePayloadText;
    private readonly Func<TPayload, ReadOnlyMemory<byte>>? _serializePayloadUtf8;
    private readonly Func<ReadOnlyMemory<byte>, DocumentParseResult<TPayload>>? _parsePayloadUtf8;
    private readonly ILogger? _logger;
    private readonly GuardedDocumentSlot<List<TEntry>> _catalogSlot;
    private List<TEntry> _entries = [];
    private bool _catalogLoaded;
    private bool _offloadSerialization;
    private bool _disposed;

    /// <summary>
    ///     使用共享存储、目录文档键以及文本编解码委托初始化多槽位存档目录存储器。
    /// </summary>
    /// <param name="storage">底层全异步存储。</param>
    /// <param name="catalogKey">目录索引文档存储键。</param>
    /// <param name="serializeCatalog">目录条目列表序列化委托。</param>
    /// <param name="parseCatalog">目录条目列表解析委托。</param>
    /// <param name="getSlotId">从目录条目提取槽位唯一标识的委托。</param>
    /// <param name="getPayloadKey">从目录条目提取槽位载荷存储键的委托。</param>
    /// <param name="serializePayload">单个槽位载荷序列化委托。</param>
    /// <param name="parsePayload">单个槽位载荷解析委托。</param>
    /// <param name="logger">可选日志记录器。</param>
    /// <exception cref="ArgumentNullException">必填委托或存储为空时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="catalogKey" /> 为空或空白时抛出。</exception>
    public SaveCatalogStore(
        IStorage storage,
        string catalogKey,
        Func<IReadOnlyList<TEntry>, string> serializeCatalog,
        Func<string, DocumentParseResult<List<TEntry>>> parseCatalog,
        Func<TEntry, string> getSlotId,
        Func<TEntry, string> getPayloadKey,
        Func<TPayload, string> serializePayload,
        Func<string, DocumentParseResult<TPayload>> parsePayload,
        ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentException.ThrowIfNullOrWhiteSpace(catalogKey);
        ArgumentNullException.ThrowIfNull(serializeCatalog);
        ArgumentNullException.ThrowIfNull(parseCatalog);
        ArgumentNullException.ThrowIfNull(getSlotId);
        ArgumentNullException.ThrowIfNull(getPayloadKey);
        ArgumentNullException.ThrowIfNull(serializePayload);
        ArgumentNullException.ThrowIfNull(parsePayload);

        _storage = storage;
        _getSlotId = getSlotId;
        _getPayloadKey = getPayloadKey;
        _serializePayloadText = serializePayload;
        _parsePayloadText = parsePayload;
        _logger = logger;
        _catalogSlot = new GuardedDocumentSlot<List<TEntry>>(
            storage,
            catalogKey,
            list => serializeCatalog(list),
            parseCatalog,
            logger);
    }

    /// <summary>
    ///     使用共享存储、目录文档键以及零 UTF-16 中转的 UTF-8 <see cref="ReadOnlyMemory{T}" /> 编解码委托初始化多槽位存档目录存储器。
    /// </summary>
    /// <param name="storage">底层全异步存储。</param>
    /// <param name="catalogKey">目录索引文档存储键。</param>
    /// <param name="serializeCatalogUtf8">目录条目列表 UTF-8 序列化委托。</param>
    /// <param name="parseCatalogUtf8">目录条目列表 UTF-8 解析委托。</param>
    /// <param name="getSlotId">从目录条目提取槽位唯一标识的委托。</param>
    /// <param name="getPayloadKey">从目录条目提取槽位载荷存储键的委托。</param>
    /// <param name="serializePayloadUtf8">单个槽位载荷 UTF-8 序列化委托。</param>
    /// <param name="parsePayloadUtf8">单个槽位载荷 UTF-8 解析委托。</param>
    /// <param name="logger">可选日志记录器。</param>
    /// <exception cref="ArgumentNullException">必填委托或存储为空时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="catalogKey" /> 为空或空白时抛出。</exception>
    public SaveCatalogStore(
        IStorage storage,
        string catalogKey,
        Func<IReadOnlyList<TEntry>, ReadOnlyMemory<byte>> serializeCatalogUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<List<TEntry>>> parseCatalogUtf8,
        Func<TEntry, string> getSlotId,
        Func<TEntry, string> getPayloadKey,
        Func<TPayload, ReadOnlyMemory<byte>> serializePayloadUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<TPayload>> parsePayloadUtf8,
        ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentException.ThrowIfNullOrWhiteSpace(catalogKey);
        ArgumentNullException.ThrowIfNull(serializeCatalogUtf8);
        ArgumentNullException.ThrowIfNull(parseCatalogUtf8);
        ArgumentNullException.ThrowIfNull(getSlotId);
        ArgumentNullException.ThrowIfNull(getPayloadKey);
        ArgumentNullException.ThrowIfNull(serializePayloadUtf8);
        ArgumentNullException.ThrowIfNull(parsePayloadUtf8);

        _storage = storage;
        _getSlotId = getSlotId;
        _getPayloadKey = getPayloadKey;
        _serializePayloadUtf8 = serializePayloadUtf8;
        _parsePayloadUtf8 = parsePayloadUtf8;
        _logger = logger;
        _catalogSlot = new GuardedDocumentSlot<List<TEntry>>(
            storage,
            catalogKey,
            list => serializeCatalogUtf8(list),
            parseCatalogUtf8,
            logger);
    }

    /// <summary>获取当前内存缓存的目录条目只读视图。</summary>
    public IReadOnlyList<TEntry> Entries => _entries;

    /// <summary>获取目录文档槽最近一次加载状态。</summary>
    public DocumentLoadStatus CatalogStatus => _catalogSlot.Status;

    /// <summary>
    ///     获取或设置是否在后台线程池执行目录索引与各槽位载荷的序列化委托，避免大体积存档阻塞渲染或 UI 线程（默认 <see langword="false" />）。
    /// </summary>
    public bool OffloadSerialization
    {
        get => _offloadSerialization;
        set
        {
            _offloadSerialization = value;
            _catalogSlot.OffloadSerialization = value;
        }
    }

    /// <summary>从底层存储加载或刷新多槽位目录索引。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>目录文档加载状态。</returns>
    public async Task<DocumentLoadStatus> LoadCatalogAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var loaded = await _catalogSlot.LoadAsync(cancellationToken).ConfigureAwait(false);
        _entries = loaded.Status == DocumentLoadStatus.Valid && loaded.Value is not null
            ? [.. loaded.Value]
            : [];
        _catalogLoaded = true;
        return loaded.Status;
    }

    /// <summary>按槽位标识查找当前目录条目（忽略大小写）。</summary>
    /// <param name="slotId">槽位唯一标识。</param>
    /// <returns>匹配的目录条目；未找到返回 <see langword="null" />。</returns>
    public TEntry? FindEntry(string slotId)
    {
        if (string.IsNullOrWhiteSpace(slotId))
        {
            return null;
        }

        for (var i = 0; i < _entries.Count; i++)
        {
            if (string.Equals(_getSlotId(_entries[i]), slotId, StringComparison.OrdinalIgnoreCase))
            {
                return _entries[i];
            }
        }

        return null;
    }

    /// <summary>
    ///     写入或覆盖指定槽位：首次操作前自动加载已有目录以防覆盖其他槽位，强制槽位标识与载荷存储键一对一归属，
    ///     先原子持久化独立载荷文档，再更新并持久化目录索引；若目录落盘失败或被取消/抛异常，则回滚内存目录并尽力恢复原载荷快照。
    /// </summary>
    /// <param name="entry">待登记或更新的目录条目。</param>
    /// <param name="payload">对应的槽位完整载荷。</param>
    /// <param name="confirmRecovery">仅当调用方已明确确认覆盖损坏或不兼容的目录/载荷文档时传 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>载荷与目录均持久化成功返回 <see langword="true" />。</returns>
    /// <exception cref="InvalidOperationException">目标载荷键已被另一不同槽位占用时抛出。</exception>
    public async Task<bool> SaveSlotAsync(
        TEntry entry,
        TPayload payload,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(payload);

        var slotId = _getSlotId(entry);
        var payloadKey = _getPayloadKey(entry);
        if (string.IsNullOrWhiteSpace(slotId) || string.IsNullOrWhiteSpace(payloadKey))
        {
            throw new ArgumentException("Catalog entry must provide non-empty slot id and payload key.", nameof(entry));
        }

        await EnsureCatalogLoadedAsync(cancellationToken).ConfigureAwait(false);
        ValidatePayloadKeyOwnership(slotId, payloadKey);
        if (!CanWriteCatalog(confirmRecovery))
        {
            return false;
        }

        var existingIndex = FindEntryIndex(slotId);
        var previousEntry = existingIndex >= 0 ? _entries[existingIndex] : null;
        var (hadPreviousPayload, previousPayload) = await TryCapturePayloadSnapshotAsync(payloadKey, cancellationToken)
            .ConfigureAwait(false);

        using (var payloadSlot = CreatePayloadSlot(payloadKey))
        {
            _ = await payloadSlot.LoadAsync(cancellationToken).ConfigureAwait(false);
            var savedPayload = await payloadSlot.SaveAsync(payload, confirmRecovery, cancellationToken)
                .ConfigureAwait(false);
            if (savedPayload.Status != DocumentSaveStatus.Saved)
            {
                return false;
            }
        }

        return await CommitEntryUpdateAsync(
            entry,
            existingIndex,
            previousEntry,
            payloadKey,
            hadPreviousPayload,
            previousPayload,
            confirmRecovery,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>按槽位标识加载并校验独立载荷文档，隔离损坏与过期版本而不抛出异常。</summary>
    /// <param name="slotId">槽位唯一标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>包含槽位状态、目录条目与载荷的结构化结果。</returns>
    public async Task<SaveCatalogSlotLoadResult<TEntry, TPayload>> LoadSlotAsync(
        string slotId,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        await EnsureCatalogLoadedAsync(cancellationToken).ConfigureAwait(false);
        var entry = FindEntry(slotId);
        if (entry is null)
        {
            return new SaveCatalogSlotLoadResult<TEntry, TPayload>(SaveCatalogSlotStatus.Missing, Entry: null, Payload: null);
        }

        using var payloadSlot = CreatePayloadSlot(_getPayloadKey(entry));
        var loaded = await payloadSlot.LoadAsync(cancellationToken).ConfigureAwait(false);
        return loaded.Status switch
        {
            DocumentLoadStatus.Valid when loaded.Value is not null =>
                new SaveCatalogSlotLoadResult<TEntry, TPayload>(SaveCatalogSlotStatus.Valid, entry, loaded.Value),
            DocumentLoadStatus.IncompatibleVersion =>
                new SaveCatalogSlotLoadResult<TEntry, TPayload>(SaveCatalogSlotStatus.IncompatibleVersion, entry, Payload: null),
            DocumentLoadStatus.Missing =>
                new SaveCatalogSlotLoadResult<TEntry, TPayload>(SaveCatalogSlotStatus.Missing, entry, Payload: null),
            _ =>
                new SaveCatalogSlotLoadResult<TEntry, TPayload>(SaveCatalogSlotStatus.Corrupt, entry, Payload: null),
        };
    }

    /// <summary>批量巡检目录内所有槽位的载荷健康状态。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>以槽位标识为键、健康状态为值的只读字典。</returns>
    public async Task<IReadOnlyDictionary<string, SaveCatalogSlotStatus>> InspectAllSlotsAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        await EnsureCatalogLoadedAsync(cancellationToken).ConfigureAwait(false);
        var map = new Dictionary<string, SaveCatalogSlotStatus>(_entries.Count, StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < _entries.Count; i++)
        {
            var slotId = _getSlotId(_entries[i]);
            var result = await LoadSlotAsync(slotId, cancellationToken).ConfigureAwait(false);
            map[slotId] = result.Status;
        }

        return map;
    }

    /// <summary>
    ///     安全删除指定槽位：先持久化移除该槽位后的目录索引，再清理底层载荷文件；
    ///     若目录更新失败或发生取消/异常，则还原内存条目并保留底层载荷文件。
    /// </summary>
    /// <param name="slotId">槽位唯一标识。</param>
    /// <param name="confirmRecovery">仅当调用方已明确确认删除损坏或不兼容文档时传 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>成功移除并持久化目录返回 <see langword="true" />。</returns>
    public async Task<bool> DeleteSlotAsync(
        string slotId,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        await EnsureCatalogLoadedAsync(cancellationToken).ConfigureAwait(false);
        var index = FindEntryIndex(slotId);
        if (index < 0 || !CanWriteCatalog(confirmRecovery))
        {
            return false;
        }

        var removed = _entries[index];
        _entries.RemoveAt(index);
        bool persisted;
        try
        {
            persisted = await PersistCatalogAsync(confirmRecovery, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            _entries.Insert(index, removed);
            throw;
        }

        if (!persisted)
        {
            _entries.Insert(index, removed);
            return false;
        }

        var payloadKey = _getPayloadKey(removed);
        if (!string.IsNullOrWhiteSpace(payloadKey))
        {
            using var payloadSlot = CreatePayloadSlot(payloadKey);
            _ = await payloadSlot.LoadAsync(cancellationToken).ConfigureAwait(false);
            _ = await payloadSlot.DeleteObservedAsync(confirmRecovery: true, cancellationToken).ConfigureAwait(false);
        }

        return true;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _catalogSlot.Dispose();
    }

    private async Task<bool> CommitEntryUpdateAsync(
        TEntry entry,
        int existingIndex,
        TEntry? previousEntry,
        string payloadKey,
        bool hadPreviousPayload,
        StorageSnapshot? previousPayload,
        bool confirmRecovery,
        CancellationToken cancellationToken)
    {
        if (existingIndex >= 0)
        {
            _entries[existingIndex] = entry;
        }
        else
        {
            _entries.Add(entry);
        }

        bool persisted;
        try
        {
            persisted = await PersistCatalogAsync(confirmRecovery, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            RestoreInMemoryEntry(existingIndex, previousEntry);
            await TryRollbackPayloadAsync(payloadKey, hadPreviousPayload, previousPayload).ConfigureAwait(false);
            throw;
        }

        if (!persisted)
        {
            RestoreInMemoryEntry(existingIndex, previousEntry);
            await TryRollbackPayloadAsync(payloadKey, hadPreviousPayload, previousPayload).ConfigureAwait(false);
            return false;
        }

        await TryDeleteSupersededPayloadAsync(previousEntry, payloadKey, cancellationToken)
            .ConfigureAwait(false);
        return true;
    }

    private void RestoreInMemoryEntry(int existingIndex, TEntry? previousEntry)
    {
        if (existingIndex >= 0 && previousEntry is not null)
        {
            _entries[existingIndex] = previousEntry;
        }
        else if (existingIndex < 0 && _entries.Count > 0)
        {
            _entries.RemoveAt(_entries.Count - 1);
        }
    }

    private async Task EnsureCatalogLoadedAsync(CancellationToken cancellationToken)
    {
        if (!_catalogLoaded)
        {
            _ = await LoadCatalogAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private bool CanWriteCatalog(bool confirmRecovery)
    {
        if (_catalogSlot.Observed is null || _catalogSlot.Status == DocumentLoadStatus.ReadFailed)
        {
            return false;
        }

        return _catalogSlot.Observed.CanWriteWithoutConfirmation ||
               (confirmRecovery && _catalogSlot.Observed.RequiresRecoveryConfirmation);
    }

    private void ValidatePayloadKeyOwnership(string slotId, string payloadKey)
    {
        var normalizedTarget = NormalizeStorageKey(payloadKey);
        for (var i = 0; i < _entries.Count; i++)
        {
            var existingSlotId = _getSlotId(_entries[i]);
            if (string.Equals(existingSlotId, slotId, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (string.Equals(NormalizeStorageKey(_getPayloadKey(_entries[i])), normalizedTarget, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Payload key '{payloadKey}' is already owned by slot '{existingSlotId}'.");
            }
        }
    }

    private async Task<(bool Existed, StorageSnapshot? Snapshot)> TryCapturePayloadSnapshotAsync(
        string payloadKey,
        CancellationToken cancellationToken)
    {
        if (!await _storage.ExistsAsync(payloadKey, cancellationToken).ConfigureAwait(false))
        {
            return (false, null);
        }

        var snapshot = await _storage.ReadSnapshotAsync(payloadKey, cancellationToken).ConfigureAwait(false);
        return (true, snapshot);
    }

    private async Task TryRollbackPayloadAsync(
        string payloadKey,
        bool hadPreviousPayload,
        StorageSnapshot? previousPayload)
    {
        try
        {
            if (hadPreviousPayload && previousPayload is not null)
            {
                await _storage.WriteSnapshotAsync(payloadKey, previousPayload, CancellationToken.None)
                    .ConfigureAwait(false);
            }
            else if (!hadPreviousPayload)
            {
                await _storage.DeleteAsync(payloadKey, CancellationToken.None).ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger?.LogWarning(ex, "Best-effort rollback of payload '{PayloadKey}' failed.", payloadKey);
        }
    }

    private async Task TryDeleteSupersededPayloadAsync(
        TEntry? previousEntry,
        string newPayloadKey,
        CancellationToken cancellationToken)
    {
        if (previousEntry is null)
        {
            return;
        }

        var oldPayloadKey = _getPayloadKey(previousEntry);
        if (string.IsNullOrWhiteSpace(oldPayloadKey) ||
            string.Equals(NormalizeStorageKey(oldPayloadKey), NormalizeStorageKey(newPayloadKey), StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            using var oldSlot = CreatePayloadSlot(oldPayloadKey);
            _ = await oldSlot.LoadAsync(cancellationToken).ConfigureAwait(false);
            _ = await oldSlot.DeleteObservedAsync(confirmRecovery: true, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger?.LogWarning(ex, "Best-effort cleanup of superseded payload '{PayloadKey}' failed.", oldPayloadKey);
        }
    }

    private static string NormalizeStorageKey(string key)
    {
        var normalized = key.Trim().Replace('\\', '/');
        var segments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var kept = new List<string>(segments.Length);
        for (var i = 0; i < segments.Length; i++)
        {
            if (string.Equals(segments[i], ".", StringComparison.Ordinal))
            {
                continue;
            }

            kept.Add(segments[i]);
        }

        return string.Join('/', kept);
    }

    private int FindEntryIndex(string slotId)
    {
        for (var i = 0; i < _entries.Count; i++)
        {
            if (string.Equals(_getSlotId(_entries[i]), slotId, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    private async Task<bool> PersistCatalogAsync(bool confirmRecovery, CancellationToken cancellationToken)
    {
        var saved = await _catalogSlot.SaveAsync([.. _entries], confirmRecovery, cancellationToken)
            .ConfigureAwait(false);
        return saved.Status == DocumentSaveStatus.Saved;
    }

    private GuardedDocumentSlot<TPayload> CreatePayloadSlot(string payloadKey)
    {
        var slot = _serializePayloadUtf8 is not null
            ? new GuardedDocumentSlot<TPayload>(_storage, payloadKey, _serializePayloadUtf8, _parsePayloadUtf8!, _logger)
            : new GuardedDocumentSlot<TPayload>(_storage, payloadKey, _serializePayloadText!, _parsePayloadText!, _logger);
        slot.OffloadSerialization = _offloadSerialization;
        return slot;
    }
}
