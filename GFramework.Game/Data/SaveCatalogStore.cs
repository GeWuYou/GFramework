// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using Microsoft.Extensions.Logging;

namespace GFramework.Game.Data;

/// <summary>
///     通用多槽位存档目录与独立槽位载荷协调器：
///     基于 <see cref="GuardedDocumentSlot{T}" /> 管理一份目录索引文档（支持可选 <see cref="SaveCatalogHeader" /> 头部元数据）
///     与多份独立槽位载荷文档，写入时先落盘载荷再更新目录，删除时先持久化目录再清理载荷，避免出现指向缺失载荷的悬空目录项。
/// </summary>
/// <typeparam name="TEntry">目录索引条目类型。</typeparam>
/// <typeparam name="TPayload">独立槽位载荷业务类型。</typeparam>
/// <remarks>
///     线程安全契约：内部通过内置非重入 <see cref="SemaphoreSlim" /> 与基于规范化底层存储与目录键的进程内跨实例协调锁
///     串行化所有异步读写与维护操作，防止并发保存与孤立载荷清理之间出现 TOCTOU 竞态；
///     同时通过不可变快照暴露 <see cref="Entries" />、<see cref="Header" /> 与 <see cref="FindEntry" /> 的无锁只读视图。
///     调用方保留底层 <see cref="IStorage" /> 的所有权，<see cref="Dispose" /> 仅释放内部目录文档槽与并发闸门。
/// </remarks>
public sealed partial class SaveCatalogStore<TEntry, TPayload> : IDisposable
    where TEntry : class
    where TPayload : class
{
    private const string DefaultVersionPropertyName = "version";
    private const string CatalogCoordinationLockPrefix = "__save_catalog_coord__/";

    private readonly IStorage _storage;
    private readonly string _catalogKey;
    private readonly object _coordinationLockStorage;
    private readonly string _coordinationLockKey;
    private readonly Func<TEntry, string> _getSlotId;
    private readonly Func<TEntry, string> _getPayloadKey;
    private readonly Func<TPayload, string>? _serializePayloadText;
    private readonly Func<string, DocumentParseResult<TPayload>>? _parsePayloadText;
    private readonly Func<TPayload, ReadOnlyMemory<byte>>? _serializePayloadUtf8;
    private readonly Func<ReadOnlyMemory<byte>, DocumentParseResult<TPayload>>? _parsePayloadUtf8;
    private readonly ILogger? _logger;
    private readonly GuardedDocumentSlot<SaveCatalogDocument<TEntry>> _catalogSlot;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly bool _supportsHeaderPersistence;

    private List<TEntry> _entries = [];
    private volatile IReadOnlyList<TEntry> _entriesSnapshot = [];
    private SaveCatalogHeader _header = new();
    private volatile SaveCatalogHeader _headerSnapshot = new();
    private bool _catalogLoaded;
    private bool _offloadSerialization;
    private int? _maxEntries;
    private string _payloadVersionPropertyName = DefaultVersionPropertyName;
    private int _gateUsers = 1;
    private int _disposed;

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
        : this(
            storage,
            catalogKey,
            SaveCatalogStoreCodec.CreateDocumentText(
                WrapLegacyCatalogSerializer(serializeCatalog),
                WrapLegacyCatalogParser(parseCatalog),
                getSlotId,
                getPayloadKey,
                serializePayload,
                parsePayload),
            supportsHeaderPersistence: false,
            logger)
    {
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
        : this(
            storage,
            catalogKey,
            SaveCatalogStoreCodec.CreateDocumentUtf8(
                WrapLegacyCatalogSerializerUtf8(serializeCatalogUtf8),
                WrapLegacyCatalogParserUtf8(parseCatalogUtf8),
                getSlotId,
                getPayloadKey,
                serializePayloadUtf8,
                parsePayloadUtf8),
            supportsHeaderPersistence: false,
            logger)
    {
    }

    /// <summary>
    ///     使用 <see cref="SaveCatalogStoreCodec{TEntry, TPayload}" /> 初始化支持可选目录头部元数据的多槽位存档目录存储器。
    /// </summary>
    /// <param name="storage">底层全异步存储。</param>
    /// <param name="catalogKey">目录索引文档存储键。</param>
    /// <param name="codec">目录文档与槽位载荷编解码配置。</param>
    /// <param name="logger">可选日志记录器。</param>
    /// <exception cref="ArgumentNullException"><paramref name="storage" /> 或 <paramref name="codec" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="catalogKey" /> 为空或空白时抛出。</exception>
    public SaveCatalogStore(
        IStorage storage,
        string catalogKey,
        SaveCatalogStoreCodec<TEntry, TPayload> codec,
        ILogger? logger = null)
        : this(storage, catalogKey, codec, supportsHeaderPersistence: true, logger)
    {
    }

    private SaveCatalogStore(
        IStorage storage,
        string catalogKey,
        SaveCatalogStoreCodec<TEntry, TPayload> codec,
        bool supportsHeaderPersistence,
        ILogger? logger)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentException.ThrowIfNullOrWhiteSpace(catalogKey);
        ArgumentNullException.ThrowIfNull(codec);

        _storage = storage;
        _catalogKey = catalogKey;
        var (canonicalStorage, canonicalCatalogKey) = VersionedDocumentStoreLocks.ResolveCanonicalTarget(storage, catalogKey);
        _coordinationLockStorage = canonicalStorage;
        _coordinationLockKey = CatalogCoordinationLockPrefix + canonicalCatalogKey;
        _getSlotId = codec.GetSlotId;
        _getPayloadKey = codec.GetPayloadKey;
        _serializePayloadText = codec.SerializePayloadText;
        _parsePayloadText = codec.ParsePayloadText;
        _serializePayloadUtf8 = codec.SerializePayloadUtf8;
        _parsePayloadUtf8 = codec.ParsePayloadUtf8;
        _logger = logger;
        _supportsHeaderPersistence = supportsHeaderPersistence;

        _catalogSlot = codec.SerializeCatalogUtf8 is not null
            ? new GuardedDocumentSlot<SaveCatalogDocument<TEntry>>(
                storage,
                catalogKey,
                codec.SerializeCatalogUtf8,
                codec.ParseCatalogUtf8!,
                logger)
            : new GuardedDocumentSlot<SaveCatalogDocument<TEntry>>(
                storage,
                catalogKey,
                codec.SerializeCatalogText!,
                codec.ParseCatalogText!,
                logger);
    }

    /// <summary>获取当前内存缓存的目录条目不可变只读视图。</summary>
    public IReadOnlyList<TEntry> Entries => _entriesSnapshot;

    /// <summary>获取当前目录头部元数据的深拷贝副本。</summary>
    public SaveCatalogHeader Header => _headerSnapshot.Clone();

    /// <summary>
    ///     获取当前存储实例是否支持持久化 <see cref="SaveCatalogHeader" /> 目录头部元数据
    ///     （使用 <see cref="SaveCatalogStoreCodec{TEntry, TPayload}" /> 构造时为 <see langword="true" />，使用旧版仅条目委托构造函数时为 <see langword="false" />）。
    /// </summary>
    public bool SupportsHeaderPersistence => _supportsHeaderPersistence;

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

    /// <summary>
    ///     获取或设置目录允许保留的最大条目数量上限；为 <see langword="null" /> 时不限制条目数。
    /// </summary>
    /// <remarks>
    ///     写入新槽位超出上限或显式调用 <see cref="ApplyRetentionAsync" /> 时，将按顺序驱逐较旧且未被
    ///     <see cref="IsPinnedPredicate" /> 标记为固定的条目，固定条目永远不会被自动驱逐。
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">设置为非正整数时抛出。</exception>
    public int? MaxEntries
    {
        get => _maxEntries;
        set
        {
            if (value is <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "MaxEntries must be greater than zero when specified.");
            }

            _maxEntries = value;
        }
    }

    /// <summary>
    ///     获取或设置用于判定目录条目是否被固定（不可被保留策略驱逐）的可选谓词；返回 <see langword="true" /> 的条目受保护不被驱逐。
    /// </summary>
    public Func<TEntry, bool>? IsPinnedPredicate
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的保留驱逐排序比较器；较小（较旧）的未固定条目将优先被驱逐。
    ///     为 <see langword="null" /> 时按目录条目的登记先后顺序（FIFO）从最早条目开始驱逐。
    /// </summary>
    public IComparer<TEntry>? EvictionOrderComparer
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的槽位载荷版本迁移有向图；配置后在 <see cref="LoadSlotAsync" /> 与 <see cref="InspectAllSlotsAsync" />
    ///     读取旧版本 JSON 载荷时透明执行内存迁移。
    /// </summary>
    public SaveMigrationGraph? PayloadMigrationGraph
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置配合 <see cref="PayloadMigrationGraph" /> 使用的目标槽位载荷版本号；
    ///     为 <see langword="null" /> 时自动推断迁移图中声明的最高目标版本。
    /// </summary>
    public int? PayloadTargetVersion
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置是否允许对槽位载荷自动执行有损或降级迁移路径（默认 <see langword="false" />）。
    /// </summary>
    public bool AllowLossyPayloadAutoMigration
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置读取槽位载荷 JSON 版本号时优先检查的根属性名（默认 <c>"version"</c>）。
    /// </summary>
    /// <exception cref="ArgumentException">属性名为空或空白时抛出。</exception>
    public string PayloadVersionPropertyName
    {
        get => _payloadVersionPropertyName;
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            _payloadVersionPropertyName = value.Trim();
        }
    }

    /// <summary>从底层存储加载或刷新多槽位目录索引与头部元数据。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>目录文档加载状态。</returns>
    public async Task<DocumentLoadStatus> LoadCatalogAsync(CancellationToken cancellationToken = default)
    {
        using var gateLease = await AcquireGateAsync(cancellationToken).ConfigureAwait(false);
        return await LoadCatalogLockedAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>按槽位标识查找当前目录条目（忽略大小写，线程安全无锁读取）。</summary>
    /// <param name="slotId">槽位唯一标识。</param>
    /// <returns>匹配的目录条目；未找到返回 <see langword="null" />。</returns>
    public TEntry? FindEntry(string slotId)
    {
        if (string.IsNullOrWhiteSpace(slotId))
        {
            return null;
        }

        var snapshot = _entriesSnapshot;
        for (var i = 0; i < snapshot.Count; i++)
        {
            if (string.Equals(_getSlotId(snapshot[i]), slotId, StringComparison.OrdinalIgnoreCase))
            {
                return snapshot[i];
            }
        }

        return null;
    }

    /// <summary>
    ///     写入或覆盖指定槽位：首次操作前自动加载已有目录以防覆盖其他槽位，强制槽位标识与载荷存储键一对一归属，
    ///     先原子持久化独立载荷文档，再更新并持久化目录索引；若配置了 <see cref="MaxEntries" /> 则自动执行未固定条目保留驱逐。
    ///     若目录落盘失败或被取消/抛异常，则回滚内存目录并尽力恢复原载荷快照。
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
        var result = await SaveSlotWithResultAsync(entry, payload, confirmRecovery, cancellationToken)
            .ConfigureAwait(false);
        return result.Succeeded;
    }

    /// <summary>
    ///     写入或覆盖指定槽位并返回完整的 <see cref="DocumentSaveResult" />（区分 <see cref="DocumentSaveStatus.Saved" />、
    ///     <see cref="DocumentSaveStatus.Conflict" /> 与 <see cref="DocumentSaveStatus.WriteFailed" /> 及底层异常），
    ///     便于上层向玩家展示精确的保存冲突或磁盘 I/O 失败原因。
    /// </summary>
    /// <param name="entry">待登记或更新的目录条目。</param>
    /// <param name="payload">对应的槽位完整载荷。</param>
    /// <param name="confirmRecovery">仅当调用方已明确确认覆盖损坏或不兼容的目录/载荷文档时传 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>包含保存状态、指纹与可选异常详情的结构化结果。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="entry" /> 或 <paramref name="payload" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException">目录条目缺少非空槽位标识或载荷键时抛出。</exception>
    /// <exception cref="InvalidOperationException">目标载荷键已被另一不同槽位占用时抛出。</exception>
    public async Task<DocumentSaveResult> SaveSlotWithResultAsync(
        TEntry entry,
        TPayload payload,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(payload);

        var slotId = _getSlotId(entry);
        var payloadKey = _getPayloadKey(entry);
        if (string.IsNullOrWhiteSpace(slotId) || string.IsNullOrWhiteSpace(payloadKey))
        {
            throw new ArgumentException("Catalog entry must provide non-empty slot id and payload key.", nameof(entry));
        }

        using var gateLease = await AcquireGateAsync(cancellationToken).ConfigureAwait(false);

        await EnsureCatalogLoadedLockedAsync(cancellationToken).ConfigureAwait(false);
        ValidatePayloadKeyOwnershipLocked(slotId, payloadKey);
        if (!CanWriteCatalogLocked(confirmRecovery))
        {
            return CreateCatalogUnwritableResultLocked();
        }

        var existingIndex = FindEntryIndexLocked(slotId);
        var previousEntry = existingIndex >= 0 ? _entries[existingIndex] : null;
        var (hadPreviousPayload, previousPayload) = await TryCapturePayloadSnapshotAsync(payloadKey, cancellationToken)
            .ConfigureAwait(false);

        var payloadSlot = CreatePayloadSlot(payloadKey);
        await using (payloadSlot.ConfigureAwait(false))
        {
            _ = await payloadSlot.LoadAsync(cancellationToken).ConfigureAwait(false);
            var savedPayload = await payloadSlot.SaveAsync(payload, confirmRecovery, cancellationToken)
                .ConfigureAwait(false);
            if (!savedPayload.Succeeded)
            {
                return savedPayload;
            }
        }

        var commitResult = await CommitEntryUpdateLockedAsync(
            entry,
            existingIndex,
            previousEntry,
            payloadKey,
            hadPreviousPayload,
            previousPayload,
            confirmRecovery,
            cancellationToken).ConfigureAwait(false);

        if (commitResult.Succeeded && _maxEntries is { } maxEntries && _entries.Count > maxEntries)
        {
            _ = await EnforceRetentionLockedAsync(slotId, confirmRecovery, cancellationToken).ConfigureAwait(false);
        }

        return commitResult;
    }

    /// <summary>按槽位标识加载并校验独立载荷文档（支持透明迁移），隔离损坏与过期版本而不抛出异常。</summary>
    /// <param name="slotId">槽位唯一标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>包含槽位状态、目录条目与载荷的结构化结果。</returns>
    public async Task<SaveCatalogSlotLoadResult<TEntry, TPayload>> LoadSlotAsync(
        string slotId,
        CancellationToken cancellationToken = default)
    {
        using var gateLease = await AcquireGateAsync(cancellationToken).ConfigureAwait(false);
        await EnsureCatalogLoadedLockedAsync(cancellationToken).ConfigureAwait(false);
        return await LoadSlotLockedAsync(slotId, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>批量巡检目录内所有槽位的载荷健康状态。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>以槽位标识为键、健康状态为值的只读字典。</returns>
    public async Task<IReadOnlyDictionary<string, SaveCatalogSlotStatus>> InspectAllSlotsAsync(
        CancellationToken cancellationToken = default)
    {
        using var gateLease = await AcquireGateAsync(cancellationToken).ConfigureAwait(false);
        await EnsureCatalogLoadedLockedAsync(cancellationToken).ConfigureAwait(false);
        var map = new Dictionary<string, SaveCatalogSlotStatus>(_entries.Count, StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < _entries.Count; i++)
        {
            var slotId = _getSlotId(_entries[i]);
            var result = await LoadSlotLockedAsync(slotId, cancellationToken).ConfigureAwait(false);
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
        using var gateLease = await AcquireGateAsync(cancellationToken).ConfigureAwait(false);
        await EnsureCatalogLoadedLockedAsync(cancellationToken).ConfigureAwait(false);
        var index = FindEntryIndexLocked(slotId);
        if (index < 0 || !CanWriteCatalogLocked(confirmRecovery))
        {
            return false;
        }

        var removed = _entries[index];
        _entries.RemoveAt(index);
        PublishSnapshotsLocked();
        bool persisted;
        try
        {
            persisted = await PersistCatalogLockedAsync(confirmRecovery, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            _entries.Insert(index, removed);
            PublishSnapshotsLocked();
            throw;
        }

        if (!persisted)
        {
            _entries.Insert(index, removed);
            PublishSnapshotsLocked();
            return false;
        }

        await TryDeletePayloadSlotAsync(_getPayloadKey(removed), cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        ReleaseGateUser();
    }

    private async ValueTask<GateLease> AcquireGateAsync(CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(!TryAddGateUser(), this);

        try
        {
            await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            ReleaseGateUser();
            throw;
        }

        VersionedDocumentStoreLocks.LockLease coordinationLease;
        try
        {
            // 按固定顺序（实例闸门 -> 跨实例目录协调锁）获取共享锁，确保同存储同目录的多实例保存/删除/清理严格互斥，
            // 且使用独立前缀键与底层 _catalogSlot 文档锁隔离，杜绝重入死锁。
            coordinationLease = await VersionedDocumentStoreLocks.AcquireAsync(
                    _coordinationLockStorage,
                    _coordinationLockKey,
                    cancellationToken)
                .ConfigureAwait(false);
        }
        catch
        {
            _gate.Release();
            ReleaseGateUser();
            throw;
        }

        return new GateLease(this, coordinationLease);
    }

    private bool TryAddGateUser()
    {
        while (true)
        {
            var current = Volatile.Read(ref _gateUsers);
            if (current <= 0 || Volatile.Read(ref _disposed) != 0)
            {
                return false;
            }

            if (Interlocked.CompareExchange(ref _gateUsers, current + 1, current) == current)
            {
                return true;
            }
        }
    }

    private void ReleaseGateUser()
    {
        if (Interlocked.Decrement(ref _gateUsers) == 0)
        {
            _gate.Dispose();
            _catalogSlot.Dispose();
        }
    }

    private async Task<DocumentLoadStatus> LoadCatalogLockedAsync(CancellationToken cancellationToken)
    {
        var loaded = await _catalogSlot.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (loaded.Status == DocumentLoadStatus.Valid && loaded.Value is not null)
        {
            _entries = [.. loaded.Value.Entries];
            _header = (loaded.Value.Header ?? new SaveCatalogHeader()).Clone();
        }
        else
        {
            _entries = [];
            _header = new SaveCatalogHeader();
        }

        PublishSnapshotsLocked();
        _catalogLoaded = true;
        return loaded.Status;
    }

    private async Task EnsureCatalogLoadedLockedAsync(CancellationToken cancellationToken)
    {
        if (!_catalogLoaded)
        {
            _ = await LoadCatalogLockedAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<SaveCatalogSlotLoadResult<TEntry, TPayload>> LoadSlotLockedAsync(
        string slotId,
        CancellationToken cancellationToken)
    {
        var index = FindEntryIndexLocked(slotId);
        if (index < 0)
        {
            return new SaveCatalogSlotLoadResult<TEntry, TPayload>(SaveCatalogSlotStatus.Missing, Entry: null, Payload: null);
        }

        var entry = _entries[index];
        var payloadSlot = CreatePayloadSlot(_getPayloadKey(entry));
        await using (payloadSlot.ConfigureAwait(false))
        {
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
    }

    private async Task<DocumentSaveResult> CommitEntryUpdateLockedAsync(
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

        PublishSnapshotsLocked();

        DocumentSaveResult catalogResult;
        try
        {
            catalogResult = await PersistCatalogWithResultLockedAsync(confirmRecovery, cancellationToken)
                .ConfigureAwait(false);
        }
        catch
        {
            RestoreInMemoryEntryLocked(existingIndex, previousEntry);
            await TryRollbackPayloadAsync(payloadKey, hadPreviousPayload, previousPayload).ConfigureAwait(false);
            throw;
        }

        if (!catalogResult.Succeeded)
        {
            RestoreInMemoryEntryLocked(existingIndex, previousEntry);
            await TryRollbackPayloadAsync(payloadKey, hadPreviousPayload, previousPayload).ConfigureAwait(false);
            return catalogResult;
        }

        await TryDeleteSupersededPayloadAsync(previousEntry, payloadKey, cancellationToken)
            .ConfigureAwait(false);
        return catalogResult;
    }

    private void RestoreInMemoryEntryLocked(int existingIndex, TEntry? previousEntry)
    {
        if (existingIndex >= 0 && previousEntry is not null)
        {
            _entries[existingIndex] = previousEntry;
        }
        else if (existingIndex < 0 && _entries.Count > 0)
        {
            _entries.RemoveAt(_entries.Count - 1);
        }

        PublishSnapshotsLocked();
    }

    private void PublishSnapshotsLocked()
    {
        _entriesSnapshot = [.. _entries];
        _headerSnapshot = _header.Clone();
    }

    private bool CanWriteCatalogLocked(bool confirmRecovery)
    {
        if (_catalogSlot.Observed is null || _catalogSlot.Status == DocumentLoadStatus.ReadFailed)
        {
            return false;
        }

        return _catalogSlot.Observed.CanWriteWithoutConfirmation ||
               (confirmRecovery && _catalogSlot.Observed.RequiresRecoveryConfirmation);
    }

    private DocumentSaveResult CreateCatalogUnwritableResultLocked()
    {
        if (_catalogSlot.Observed is { RequiresRecoveryConfirmation: true } observed)
        {
            return new DocumentSaveResult(DocumentSaveStatus.Conflict, Fingerprint: observed.Fingerprint);
        }

        return new DocumentSaveResult(
            DocumentSaveStatus.WriteFailed,
            Fingerprint: _catalogSlot.Observed?.Fingerprint,
            Error: _catalogSlot.Observed?.Error);
    }

    private void ValidatePayloadKeyOwnershipLocked(string slotId, string payloadKey)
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

        await TryDeletePayloadSlotAsync(oldPayloadKey, cancellationToken).ConfigureAwait(false);
    }

    private async Task TryDeletePayloadSlotAsync(string payloadKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(payloadKey))
        {
            return;
        }

        try
        {
            var slot = CreatePayloadSlot(payloadKey);
            await using (slot.ConfigureAwait(false))
            {
                _ = await slot.LoadAsync(cancellationToken).ConfigureAwait(false);
                _ = await slot.DeleteObservedAsync(confirmRecovery: true, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger?.LogWarning(ex, "Best-effort cleanup of payload '{PayloadKey}' failed.", payloadKey);
        }
    }

    private static string NormalizeStorageKey(string key)
    {
        var normalized = key.Trim().Replace('\\', '/');
        var schemePrefix = string.Empty;
        if (normalized.StartsWith("user://", StringComparison.OrdinalIgnoreCase))
        {
            schemePrefix = "user://";
            normalized = normalized["user://".Length..];
        }
        else if (normalized.StartsWith("res://", StringComparison.OrdinalIgnoreCase))
        {
            schemePrefix = "res://";
            normalized = normalized["res://".Length..];
        }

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

        return schemePrefix + string.Join('/', kept);
    }

    private int FindEntryIndexLocked(string slotId)
    {
        if (string.IsNullOrWhiteSpace(slotId))
        {
            return -1;
        }

        for (var i = 0; i < _entries.Count; i++)
        {
            if (string.Equals(_getSlotId(_entries[i]), slotId, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    private async Task<bool> PersistCatalogLockedAsync(bool confirmRecovery, CancellationToken cancellationToken)
    {
        var saved = await PersistCatalogWithResultLockedAsync(confirmRecovery, cancellationToken)
            .ConfigureAwait(false);
        return saved.Succeeded;
    }

    private Task<DocumentSaveResult> PersistCatalogWithResultLockedAsync(
        bool confirmRecovery,
        CancellationToken cancellationToken)
    {
        var document = new SaveCatalogDocument<TEntry>
        {
            Header = _header.Clone(),
            Entries = [.. _entries],
        };
        return _catalogSlot.SaveAsync(document, confirmRecovery, cancellationToken);
    }

    private GuardedDocumentSlot<TPayload> CreatePayloadSlot(string payloadKey)
    {
        var slot = _serializePayloadUtf8 is not null
            ? new GuardedDocumentSlot<TPayload>(_storage, payloadKey, _serializePayloadUtf8, _parsePayloadUtf8!, _logger)
            : new GuardedDocumentSlot<TPayload>(_storage, payloadKey, _serializePayloadText!, _parsePayloadText!, _logger);
        slot.OffloadSerialization = _offloadSerialization;
        slot.MigrationGraph = PayloadMigrationGraph;
        slot.TargetVersion = PayloadTargetVersion;
        slot.AllowLossyAutoMigration = AllowLossyPayloadAutoMigration;
        slot.VersionPropertyName = _payloadVersionPropertyName;
        return slot;
    }

    private static Func<SaveCatalogDocument<TEntry>, string> WrapLegacyCatalogSerializer(
        Func<IReadOnlyList<TEntry>, string> serializeCatalog)
    {
        ArgumentNullException.ThrowIfNull(serializeCatalog);
        return doc => serializeCatalog(doc.Entries);
    }

    private static Func<string, DocumentParseResult<SaveCatalogDocument<TEntry>>> WrapLegacyCatalogParser(
        Func<string, DocumentParseResult<List<TEntry>>> parseCatalog)
    {
        ArgumentNullException.ThrowIfNull(parseCatalog);
        return raw => ConvertLegacyParseResult(parseCatalog(raw));
    }

    private static Func<SaveCatalogDocument<TEntry>, ReadOnlyMemory<byte>> WrapLegacyCatalogSerializerUtf8(
        Func<IReadOnlyList<TEntry>, ReadOnlyMemory<byte>> serializeCatalogUtf8)
    {
        ArgumentNullException.ThrowIfNull(serializeCatalogUtf8);
        return doc => serializeCatalogUtf8(doc.Entries);
    }

    private static Func<ReadOnlyMemory<byte>, DocumentParseResult<SaveCatalogDocument<TEntry>>> WrapLegacyCatalogParserUtf8(
        Func<ReadOnlyMemory<byte>, DocumentParseResult<List<TEntry>>> parseCatalogUtf8)
    {
        ArgumentNullException.ThrowIfNull(parseCatalogUtf8);
        return raw => ConvertLegacyParseResult(parseCatalogUtf8(raw));
    }

    private static DocumentParseResult<SaveCatalogDocument<TEntry>> ConvertLegacyParseResult(
        DocumentParseResult<List<TEntry>> parsed)
    {
        ArgumentNullException.ThrowIfNull(parsed);
        return parsed.Status switch
        {
            DocumentLoadStatus.Valid when parsed.Value is not null =>
                DocumentParseResult.Valid(new SaveCatalogDocument<TEntry> { Entries = parsed.Value }),
            DocumentLoadStatus.IncompatibleVersion =>
                DocumentParseResult.IncompatibleVersion<SaveCatalogDocument<TEntry>>(parsed.Message, parsed.Error),
            DocumentLoadStatus.Corrupt =>
                DocumentParseResult.Corrupt<SaveCatalogDocument<TEntry>>(parsed.Message, parsed.Error),
            _ => DocumentParseResult.Corrupt<SaveCatalogDocument<TEntry>>(parsed.Message, parsed.Error),
        };
    }

    /// <summary>表示一次内置实例闸门与跨实例目录协调锁的组合持有租约。</summary>
    private sealed class GateLease(
        SaveCatalogStore<TEntry, TPayload> owner,
        VersionedDocumentStoreLocks.LockLease coordinationLease) : IDisposable
    {
        private int _released;

        /// <inheritdoc />
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) != 0)
            {
                return;
            }

            try
            {
                coordinationLease.Dispose();
            }
            finally
            {
                owner._gate.Release();
                owner.ReleaseGateUser();
            }
        }
    }
}
