// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using GFramework.Core.Abstractions.Serializer;
using GFramework.Core.Abstractions.Storage;
using GFramework.Core.Events;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Data.Events;
using Microsoft.Extensions.Logging;
using RuntimeJsonSerializer = GFramework.Game.Serializer.JsonSerializer;

namespace GFramework.Game.Data;

/// <summary>
///     基于 UTF-8 <see cref="VersionedDocumentStore{T}" /> 与 <see cref="SaveMigrationGraph" /> 的单文件统一设置数据仓库。
/// </summary>
/// <remarks>
///     所有设置节直接以单层嵌套 JSON 对象存储于统一文档的 <c>sections</c> 节点下（消除双层 JSON 字符串转义），
///     底层持久化与架构迁移统一交由 UTF-8 <see cref="VersionedDocumentStore{T}" /> 与 <see cref="SaveMigrationGraph" /> 协调。
///     启用 <see cref="DataRepositoryOptions.AutoBackup" /> 时，覆盖写入前会为整个统一设置文档写入单份备份；
///     启用 <see cref="DataRepositoryOptions.LatchReadOnlyOnCorruptLoad" /> 时，损坏加载会进入只读锁存态，
///     需显式异步调用 <see cref="ClearReadOnlyLatchAsync" /> 解除（无同步锁阻塞）。
/// </remarks>
public class UnifiedSettingsDataRepository : ISettingsDataRepository, IDisposable
{
    private const string FormatPropertyName = "format";
    private const string InlineJsonFormat = "inline-json";
    private const string VersionPropertyName = "version";
    private const string SectionsPropertyName = "sections";

    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly DataRepositoryOptions _options;
    private readonly ConcurrentDictionary<string, Type> _typeRegistry = new(StringComparer.Ordinal);
    private readonly IStorage _storage;
    private readonly IRuntimeTypeSerializer _serializer;
    private readonly string _fileName;
    private readonly SaveMigrationGraph? _migrationGraph;
    private readonly int _targetVersion;
    private readonly Action<object>? _publishEvent;
    private readonly ILogger? _observerLogger;
    private VersionedDocumentStore<UnifiedSettingsDocument>? _primaryStore;
    private VersionedDocumentStore<UnifiedSettingsDocument>? _backupStore;
    private volatile UnifiedSettingsDocument? _document;
    private volatile bool _loaded;
    private volatile bool _readOnlyLatched;
    private volatile bool _skipNextEmptyBackup;
    private volatile bool _hasUnrecoveredLoadFailure;
    private Exception? _lastLoadFailure;
    private int _disposed;

    /// <summary>
    ///     使用指定存储、运行时类型序列化器与可选迁移图初始化统一设置数据仓库。
    /// </summary>
    /// <param name="storage">由宿主持有的全异步底层存储。</param>
    /// <param name="serializer">用于各设置节序列化与反序列化的零反射运行时序列化器。</param>
    /// <param name="options">备份、事件与损坏只读锁存策略选项。</param>
    /// <param name="fileName">统一设置文件名（默认 <c>"settings.json"</c>）。</param>
    /// <param name="migrationGraph">可选的统一设置文档版本迁移有向图。</param>
    /// <param name="targetVersion">当前运行时目标设置文档版本号（必须大于 0，默认 <c>1</c>）。</param>
    /// <param name="publishEvent">可选的观察通知回调；回调异常不会回滚已完成的持久化。</param>
    /// <param name="observerLogger">可选的通知与存储诊断日志器。</param>
    /// <exception cref="ArgumentNullException"><paramref name="storage" /> 或 <paramref name="serializer" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="fileName" /> 为空白时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="targetVersion" /> 小于 1 时抛出。</exception>
    public UnifiedSettingsDataRepository(
        IStorage storage,
        IRuntimeTypeSerializer serializer,
        DataRepositoryOptions? options = null,
        string fileName = "settings.json",
        SaveMigrationGraph? migrationGraph = null,
        int targetVersion = 1,
        Action<object>? publishEvent = null,
        ILogger? observerLogger = null)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(serializer);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        if (targetVersion < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(targetVersion), targetVersion, "Target settings version must be at least 1.");
        }

        _storage = storage;
        _serializer = serializer;
        _options = options ?? new DataRepositoryOptions();
        _fileName = fileName;
        _migrationGraph = migrationGraph;
        _targetVersion = targetVersion;
        _publishEvent = publishEvent;
        _observerLogger = observerLogger;
    }

    /// <summary>
    ///     使用指定存储与源生成 <see cref="IJsonTypeInfoResolver" />（例如 <c>JsonSerializerContext</c>）初始化统一设置数据仓库。
    /// </summary>
    /// <param name="storage">由宿主持有的全异步底层存储。</param>
    /// <param name="typeInfoResolver">提供各设置节 <see cref="JsonTypeInfo" /> 的源生成元数据解析器。</param>
    /// <param name="options">备份、事件与损坏只读锁存策略选项。</param>
    /// <param name="fileName">统一设置文件名（默认 <c>"settings.json"</c>）。</param>
    /// <param name="migrationGraph">可选的统一设置文档版本迁移有向图。</param>
    /// <param name="targetVersion">当前运行时目标设置文档版本号（必须大于 0，默认 <c>1</c>）。</param>
    /// <param name="publishEvent">可选的观察通知回调。</param>
    /// <param name="observerLogger">可选的通知与存储诊断日志器。</param>
    public UnifiedSettingsDataRepository(
        IStorage storage,
        IJsonTypeInfoResolver typeInfoResolver,
        DataRepositoryOptions? options = null,
        string fileName = "settings.json",
        SaveMigrationGraph? migrationGraph = null,
        int targetVersion = 1,
        Action<object>? publishEvent = null,
        ILogger? observerLogger = null)
        : this(
            storage,
            new RuntimeJsonSerializer(typeInfoResolver),
            options,
            fileName,
            migrationGraph,
            targetVersion,
            publishEvent,
            observerLogger)
    {
    }

    /// <summary>
    ///     获取当前仓库是否因损坏加载而处于只读保护锁存状态。
    /// </summary>
    public bool IsReadOnlyLatched => _readOnlyLatched;

    /// <summary>
    ///     获取触发只读保护锁存时的最近一次加载异常；未触发或已清除时为 <see langword="null" />。
    /// </summary>
    public Exception? LastLoadFailure => Volatile.Read(ref _lastLoadFailure);

    /// <summary>
    ///     在仓库内部异步互斥锁保护下显式解除只读保护锁存，允许后续保存与删除重新落盘。
    /// </summary>
    /// <param name="reloadFromStorage">
    ///     为 <see langword="true" />（默认）时清空内存缓存使下次读写从存储重新加载（适用于磁盘文件已修复）；
    ///     为 <see langword="false" /> 时保留当前内存快照并允许用新设置覆写磁盘（同时跳过一次空快照备份以保护已有备份）。
    /// </param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>解除锁存完成的异步任务。</returns>
    /// <exception cref="ObjectDisposedException">当前仓库实例已释放时抛出。</exception>
    public async Task ClearReadOnlyLatchAsync(bool reloadFromStorage = true, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        cancellationToken.ThrowIfCancellationRequested();

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
            var wasInRecoveryState = _readOnlyLatched || _hasUnrecoveredLoadFailure;
            _readOnlyLatched = false;
            _hasUnrecoveredLoadFailure = false;
            Volatile.Write(ref _lastLoadFailure, null);
            if (reloadFromStorage)
            {
                _loaded = false;
                _document = null;
                _skipNextEmptyBackup = false;
            }
            else if (wasInRecoveryState)
            {
                // 仅在确实处于只读锁存态或刚经历加载失败时，才为未加载仓库建立空白内存基线以允许覆写恢复；
                // 对健康未加载仓库解除未激活保护时必须保留正常磁盘读取路径。
                if (!_loaded || _document is null)
                {
                    _document = new UnifiedSettingsDocument(_targetVersion);
                    _loaded = true;
                }

                _skipNextEmptyBackup = true;
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    ///     释放受托管资源。
    /// </summary>
    /// <param name="disposing">为 <see langword="true" /> 时释放同步原语与文档存储协调器。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing && Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            _primaryStore?.Dispose();
            _backupStore?.Dispose();
            _lock.Dispose();
        }
    }

    /// <inheritdoc />
    public async Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken = default)
        where T : class, IData, new()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        ArgumentNullException.ThrowIfNull(location);
        cancellationToken.ThrowIfCancellationRequested();

        var currentDocument = await EnsureLoadedAsync(cancellationToken).ConfigureAwait(false);
        var key = location.Key;
        T result;
        if (currentDocument.Sections.TryGetValue(key, out var rawNode) && rawNode is not null)
        {
            try
            {
                result = (T)DeserializeSection(rawNode, typeof(T));
            }
            catch (Exception ex) when (_options.LatchReadOnlyOnCorruptLoad && ex is not OperationCanceledException)
            {
                await LatchReadOnlyAsync(ex).ConfigureAwait(false);
                result = new T();
            }
        }
        else
        {
            result = new T();
        }

        if (_options.EnableEvents)
        {
            ObserverNotification.Notify(_publishEvent, (object)new DataLoadedEvent<T>(result), _observerLogger);
        }

        return result;
    }

    /// <inheritdoc />
    public async Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken = default)
        where T : class, IData
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(data);
        cancellationToken.ThrowIfCancellationRequested();

        await MutateAndPersistAsync(
            document => document.Sections[location.Key] = SerializeSection(data, data.GetType()),
            cancellationToken).ConfigureAwait(false);

        if (_options.EnableEvents)
        {
            ObserverNotification.Notify(_publishEvent, (object)new DataSavedEvent<T>(data), _observerLogger);
        }
    }

    /// <inheritdoc />
    public async Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        ArgumentNullException.ThrowIfNull(location);
        cancellationToken.ThrowIfCancellationRequested();

        var currentDocument = await EnsureLoadedAsync(cancellationToken).ConfigureAwait(false);
        return currentDocument.Sections.ContainsKey(location.Key);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        ArgumentNullException.ThrowIfNull(location);
        cancellationToken.ThrowIfCancellationRequested();
        var removed = false;

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currentDocument = await EnsureLoadedLockedAsync(cancellationToken).ConfigureAwait(false);
            var nextDocument = CloneDocument(currentDocument);
            removed = nextDocument.Sections.Remove(location.Key);
            if (!removed)
            {
                return;
            }

            await WriteUnifiedDocumentCoreAsync(currentDocument, nextDocument).ConfigureAwait(false);
            _document = nextDocument;
        }
        finally
        {
            _lock.Release();
        }

        if (removed && _options.EnableEvents)
        {
            ObserverNotification.Notify(_publishEvent, (object)new DataDeletedEvent(location), _observerLogger);
        }
    }

    /// <inheritdoc />
    public async Task SaveAllAsync(
        IEnumerable<(IDataLocation location, IData data)> dataList,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        ArgumentNullException.ThrowIfNull(dataList);
        cancellationToken.ThrowIfCancellationRequested();

        var valueTuples = dataList.ToList();

        await MutateAndPersistAsync(
            document =>
            {
                foreach (var (location, data) in valueTuples)
                {
                    document.Sections[location.Key] = SerializeSection(data, data.GetType());
                }
            },
            cancellationToken).ConfigureAwait(false);

        if (_options.EnableEvents)
        {
            ObserverNotification.Notify(_publishEvent, (object)new DataBatchSavedEvent(valueTuples), _observerLogger);
        }
    }

    /// <inheritdoc />
    public async Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        cancellationToken.ThrowIfCancellationRequested();

        var currentDocument = await EnsureLoadedAsync(cancellationToken).ConfigureAwait(false);
        var result = new Dictionary<string, IData>(StringComparer.Ordinal);

        foreach (var (key, rawNode) in currentDocument.Sections)
        {
            if (rawNode is null || !_typeRegistry.TryGetValue(key, out var type))
            {
                continue;
            }

            try
            {
                var data = (IData)DeserializeSection(rawNode, type);
                result[key] = data;
            }
            catch (Exception ex) when (_options.LatchReadOnlyOnCorruptLoad && ex is not OperationCanceledException)
            {
                await LatchReadOnlyAsync(ex).ConfigureAwait(false);
            }
        }

        return result;
    }

    /// <inheritdoc />
    public void RegisterDataType(IDataLocation location, Type type)
    {
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(type);
        _typeRegistry[location.Key] = type;
    }

    /// <summary>
    ///     获取统一设置文件的存储键名。
    /// </summary>
    /// <returns>完整的存储键名。</returns>
    protected virtual string GetUnifiedKey()
    {
        return string.IsNullOrEmpty(_options.BasePath) ? _fileName : $"{_options.BasePath}/{_fileName}";
    }

    private VersionedDocumentStore<UnifiedSettingsDocument> GetPrimaryStoreLocked() =>
        _primaryStore ??= CreateDocumentStore(_storage, GetUnifiedKey(), _migrationGraph, _targetVersion, _observerLogger);

    private VersionedDocumentStore<UnifiedSettingsDocument> GetBackupStoreLocked() =>
        _backupStore ??= CreateDocumentStore(_storage, $"{GetUnifiedKey()}.backup", _migrationGraph, _targetVersion, _observerLogger);

    private static VersionedDocumentStore<UnifiedSettingsDocument> CreateDocumentStore(
        IStorage storage,
        string key,
        SaveMigrationGraph? migrationGraph,
        int targetVersion,
        ILogger? logger)
    {
        var store = VersionedDocumentStore.CreateUtf8(
            storage,
            key,
            SerializeDocumentUtf8,
            utf8 => ParseDocumentUtf8(utf8, targetVersion),
            logger,
            migrationGraph: migrationGraph);
        store.TargetVersion = targetVersion;
        store.VersionPropertyName = VersionPropertyName;
        return store;
    }

    private async Task<UnifiedSettingsDocument> EnsureLoadedAsync(CancellationToken cancellationToken)
    {
        var existing = _document;
        if (_loaded && existing is not null)
        {
            return existing;
        }

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await EnsureLoadedLockedAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<UnifiedSettingsDocument> EnsureLoadedLockedAsync(CancellationToken cancellationToken)
    {
        if (_loaded && _document is not null)
        {
            return _document;
        }

        cancellationToken.ThrowIfCancellationRequested();
        UnifiedSettingsDocument? resolved;
        try
        {
            resolved = await LoadPrimaryOrBackupLockedAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _hasUnrecoveredLoadFailure = true;
            throw;
        }

        var loadedDocument = resolved ?? new UnifiedSettingsDocument(_targetVersion);
        _document = loadedDocument;
        _loaded = true;
        _hasUnrecoveredLoadFailure = false;
        return loadedDocument;
    }

    private async Task<UnifiedSettingsDocument?> LoadPrimaryOrBackupLockedAsync(CancellationToken cancellationToken)
    {
        var primary = await GetPrimaryStoreLocked().LoadAsync(cancellationToken).ConfigureAwait(false);
        if (primary.Status == DocumentLoadStatus.Valid && primary.Value is not null)
        {
            return CloneDocument(primary.Value);
        }

        if (primary.Status == DocumentLoadStatus.Missing)
        {
            return _options.AutoBackup
                ? await TryLoadValidBackupLockedAsync(latchOnCorrupt: _options.LatchReadOnlyOnCorruptLoad, cancellationToken)
                    .ConfigureAwait(false)
                : null;
        }

        if (_options.AutoBackup)
        {
            var backup = await TryLoadValidBackupLockedAsync(latchOnCorrupt: false, cancellationToken).ConfigureAwait(false);
            if (backup is not null)
            {
                return backup;
            }
        }

        var failure = primary.Error ?? new InvalidDataException(
            primary.Message ?? $"Unified settings file '{GetUnifiedKey()}' could not be loaded ({primary.Status}).");
        if (_options.LatchReadOnlyOnCorruptLoad)
        {
            Volatile.Write(ref _lastLoadFailure, failure);
            _readOnlyLatched = true;
            return new UnifiedSettingsDocument(_targetVersion);
        }

        throw failure;
    }

    private async Task<UnifiedSettingsDocument?> TryLoadValidBackupLockedAsync(
        bool latchOnCorrupt,
        CancellationToken cancellationToken)
    {
        var backup = await GetBackupStoreLocked().LoadAsync(cancellationToken).ConfigureAwait(false);
        if (backup.Status == DocumentLoadStatus.Valid && backup.Value is not null)
        {
            return CloneDocument(backup.Value);
        }

        if (backup.Status != DocumentLoadStatus.Missing && latchOnCorrupt)
        {
            var failure = backup.Error ?? new InvalidDataException(
                backup.Message ?? $"Unified settings backup file '{GetUnifiedKey()}.backup' could not be loaded ({backup.Status}).");
            Volatile.Write(ref _lastLoadFailure, failure);
            _readOnlyLatched = true;
        }

        return null;
    }

    private async Task LatchReadOnlyAsync(Exception failure)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        await _lock.WaitAsync(CancellationToken.None).ConfigureAwait(false);
        try
        {
            Volatile.Write(ref _lastLoadFailure, failure);
            _readOnlyLatched = true;
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task MutateAndPersistAsync(Action<UnifiedSettingsDocument> mutation, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currentDocument = await EnsureLoadedLockedAsync(cancellationToken).ConfigureAwait(false);
            var nextDocument = CloneDocument(currentDocument);

            // 先在独立副本上应用修改，仅当底层落盘全部成功后才切换内存缓存。
            mutation(nextDocument);
            await WriteUnifiedDocumentCoreAsync(currentDocument, nextDocument).ConfigureAwait(false);
            _document = nextDocument;
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task WriteUnifiedDocumentCoreAsync(
        UnifiedSettingsDocument currentDocument,
        UnifiedSettingsDocument nextDocument)
    {
        if (_readOnlyLatched)
        {
            throw new InvalidOperationException(
                "Unified settings repository is read-only latched after a corrupt load. Call ClearReadOnlyLatchAsync() before persisting changes.");
        }

        var skipEmptyBackup = _skipNextEmptyBackup && currentDocument.Sections.Count == 0;
        if (_options.AutoBackup && !skipEmptyBackup &&
            await _storage.ExistsAsync(GetUnifiedKey(), CancellationToken.None).ConfigureAwait(false))
        {
            var backupResult = await GetBackupStoreLocked().SaveAsync(currentDocument, cancellationToken: CancellationToken.None)
                .ConfigureAwait(false);
            if (backupResult.Status != DocumentSaveStatus.Saved)
            {
                throw backupResult.Error ?? new IOException(
                    $"Failed to write unified settings backup '{GetUnifiedKey()}.backup' ({backupResult.Status}).");
            }
        }

        var saveResult = await GetPrimaryStoreLocked().SaveAsync(nextDocument, cancellationToken: CancellationToken.None)
            .ConfigureAwait(false);
        if (saveResult.Status != DocumentSaveStatus.Saved)
        {
            throw saveResult.Error ?? new IOException(
                $"Failed to write unified settings file '{GetUnifiedKey()}' ({saveResult.Status}).");
        }

        _skipNextEmptyBackup = false;
    }

    private JsonNode? SerializeSection(object data, Type runtimeType)
    {
        if (_serializer is RuntimeJsonSerializer jsonSerializer)
        {
            return jsonSerializer.SerializeToNode(data, runtimeType);
        }

        var json = _serializer.Serialize(data, runtimeType);
        return JsonNode.Parse(json);
    }

    private object DeserializeSection(JsonNode sectionNode, Type targetType)
    {
        if (_serializer is RuntimeJsonSerializer jsonSerializer)
        {
            return jsonSerializer.DeserializeNode(sectionNode, targetType);
        }

        return _serializer.Deserialize(sectionNode.ToJsonString(), targetType);
    }

    private static ReadOnlyMemory<byte> SerializeDocumentUtf8(UnifiedSettingsDocument document)
    {
        var buffer = new ArrayBufferWriter<byte>(256);
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString(FormatPropertyName, InlineJsonFormat);
            writer.WriteNumber(VersionPropertyName, document.Version);
            writer.WritePropertyName(SectionsPropertyName);
            writer.WriteStartObject();
            foreach (var (key, value) in document.Sections)
            {
                writer.WritePropertyName(key);
                if (value is null)
                {
                    writer.WriteNullValue();
                }
                else
                {
                    value.WriteTo(writer);
                }
            }

            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        return buffer.WrittenMemory;
    }

    private static DocumentParseResult<UnifiedSettingsDocument> ParseDocumentUtf8(
        ReadOnlyMemory<byte> utf8,
        int expectedVersion)
    {
        JsonNode? parsedNode;
        try
        {
            parsedNode = JsonNode.Parse(utf8.Span);
        }
        catch (JsonException ex)
        {
            return DocumentParseResult.Corrupt<UnifiedSettingsDocument>(ex.Message, ex);
        }

        if (parsedNode is not JsonObject root)
        {
            return DocumentParseResult.Corrupt<UnifiedSettingsDocument>(
                "Unified settings root must be a JSON object.");
        }

        var version = TryReadVersion(root);
        if (version < 1)
        {
            return DocumentParseResult.IncompatibleVersion<UnifiedSettingsDocument>(
                string.Create(CultureInfo.InvariantCulture, $"Invalid unified settings version '{version}'."));
        }

        if (version != expectedVersion)
        {
            return DocumentParseResult.IncompatibleVersion<UnifiedSettingsDocument>(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Unified settings version '{version}' does not match expected version '{expectedVersion}'."));
        }

        if (!TryGetPropertyIgnoreCase(root, SectionsPropertyName, out var sectionsNode) ||
            sectionsNode is not JsonObject sectionsObj)
        {
            return DocumentParseResult.Corrupt<UnifiedSettingsDocument>(
                "Unified settings file is missing a valid 'sections' object.");
        }

        var isInlineJsonFormat = IsInlineJsonFormat(root);
        var document = new UnifiedSettingsDocument(version);
        if (!TryPopulateSections(sectionsObj, isInlineJsonFormat, document, out var sectionErrorMessage, out var sectionError))
        {
            return DocumentParseResult.Corrupt<UnifiedSettingsDocument>(sectionErrorMessage!, sectionError);
        }

        return DocumentParseResult.Valid(document);
    }

    private static bool TryPopulateSections(
        JsonObject sectionsObj,
        bool isInlineJsonFormat,
        UnifiedSettingsDocument document,
        out string? errorMessage,
        out Exception? error)
    {
        foreach (var pair in sectionsObj)
        {
            if (isInlineJsonFormat)
            {
                // 当前 v5 格式直接原样保留 JsonNode，兼容将对象编码为 JSON 字符串的自定义 JsonConverter。
                document.Sections[pair.Key] = pair.Value?.DeepClone();
                continue;
            }

            if (!TryNormalizeSectionNode(pair.Value, out var normalized, out var sectionError))
            {
                errorMessage = $"Unified settings section '{pair.Key}' contains invalid legacy JSON: {sectionError?.Message}";
                error = sectionError;
                return false;
            }

            document.Sections[pair.Key] = normalized;
        }

        errorMessage = null;
        error = null;
        return true;
    }

    private static bool IsInlineJsonFormat(JsonObject root) =>
        TryGetPropertyIgnoreCase(root, FormatPropertyName, out var formatNode) &&
        formatNode is JsonValue formatVal &&
        formatVal.TryGetValue<string>(out var format) &&
        string.Equals(format, InlineJsonFormat, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     兼容旧版 v4 双层 JSON 字符串格式的设置节：将字符串载荷解包为单层 <see cref="JsonNode" />，
    ///     以便后续零反射反序列化与保存时自动升级为单层 UTF-8 JSON。
    /// </summary>
    private static bool TryNormalizeSectionNode(JsonNode? rawNode, out JsonNode? normalized, out Exception? error)
    {
        if (rawNode is JsonValue val && val.TryGetValue<string>(out var legacyJson))
        {
            if (string.IsNullOrWhiteSpace(legacyJson))
            {
                normalized = null;
                error = new JsonException("Legacy JSON string section is empty.");
                return false;
            }

            try
            {
                normalized = JsonNode.Parse(legacyJson);
                error = null;
                return true;
            }
            catch (JsonException ex)
            {
                normalized = null;
                error = ex;
                return false;
            }
        }

        normalized = rawNode?.DeepClone();
        error = null;
        return true;
    }

    private static int TryReadVersion(JsonObject root)
    {
        if (TryGetPropertyIgnoreCase(root, VersionPropertyName, out var node) &&
            node is JsonValue val &&
            val.TryGetValue<int>(out var parsedVersion))
        {
            return parsedVersion;
        }

        return 0;
    }

    private static bool TryGetPropertyIgnoreCase(JsonObject obj, string propertyName, out JsonNode? value)
    {
        foreach (var pair in obj)
        {
            if (string.Equals(pair.Key, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                value = pair.Value;
                return true;
            }
        }

        value = null;
        return false;
    }

    private static UnifiedSettingsDocument CloneDocument(UnifiedSettingsDocument source)
    {
        var copy = new UnifiedSettingsDocument(source.Version);
        foreach (var (key, node) in source.Sections)
        {
            copy.Sections[key] = node?.DeepClone();
        }

        return copy;
    }

    /// <summary>
    ///     统一设置文档的内部单层 JSON 内存模型（消除双层字符串序列化）。
    /// </summary>
    private sealed class UnifiedSettingsDocument(int version)
    {
        /// <summary>获取统一设置文档的架构版本号。</summary>
        public int Version { get; } = version;

        /// <summary>获取按设置节键名索引的单层 JSON 节点映射。</summary>
        public Dictionary<string, JsonNode?> Sections { get; } = new(StringComparer.Ordinal);
    }
}
