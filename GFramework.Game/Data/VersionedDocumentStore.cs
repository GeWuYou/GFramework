// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Game.Data;

/// <summary>
///     面向单文件版本化文档（如战役进度、指挥官档案、局内断点存档）的轻量原子存储协调器。
/// </summary>
/// <typeparam name="T">文档业务模型类型。</typeparam>
/// <remarks>
///     该类型在调用方提供的 <see cref="IStorage" />（必须同时实现 <see cref="IStorageBackup" />）或直接传入的
///     <see cref="IStorageBackup" /> 之上，使用显式文本或 UTF-8 字节（<see cref="ReadOnlyMemory{T}" />）序列化/解析委托
///     （天然支持 <c>System.Text.Json</c> 源生成且零反射），统一封装状态区分、可选 <see cref="SaveMigrationGraph" /> 自动迁移、
///     进程内按键串行化以及基于 SHA-256 指纹的乐观锁确认覆写。
///     所有共享同一底层存储实例与相同键的 <see cref="VersionedDocumentStore{T}" /> 会自动共享同一把按键串行闸门，
///     且序列化在加锁与指纹校验前完成，避免序列化期间或同进程多实例并发写导致的覆盖丢失；跨进程协调仍由外层或操作系统文件锁负责。
///     调用方保留底层存储的所有权；<see cref="Dispose" /> 仅关闭当前协调器实例的访问权限。
/// </remarks>
public sealed class VersionedDocumentStore<T> : IDisposable
{
    private const string DefaultVersionPropertyName = "version";
    private const string FallbackVersionPropertyName = "schemaVersion";
    private static readonly JsonDocumentOptions s_migrationJsonOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
    };

    private readonly IStorage? _storage;
    private readonly IStorageBackup _backup;
    private readonly string _key;
    private readonly Func<T, string>? _serializeText;
    private readonly Func<string, DocumentParseResult<T>>? _parseText;
    private readonly Func<T, ReadOnlyMemory<byte>>? _serializeUtf8;
    private readonly Func<ReadOnlyMemory<byte>, DocumentParseResult<T>>? _parseUtf8;
    private readonly ILogger _logger;
    private readonly Func<string, CancellationToken, Task>? _deleteOverride;
    private readonly SemaphoreSlim _gate;
    private string _versionPropertyName = DefaultVersionPropertyName;
    private bool _disposed;

    /// <summary>
    ///     使用文本序列化/解析委托初始化单文件版本化文档存储。
    /// </summary>
    /// <param name="storage">底层存储实现，必须同时实现 <see cref="IStorageBackup" />。</param>
    /// <param name="key">文档对应的存储键或路径。</param>
    /// <param name="serialize">将业务模型序列化为 UTF-8 文本的显式委托。</param>
    /// <param name="parse">将原始文本解析为 <see cref="DocumentParseResult{T}" /> 的显式委托。</param>
    /// <param name="logger">可选日志记录器，用于记录读取、写入或删除的 I/O 警告。</param>
    /// <param name="deleteOverride">可选的删除覆盖委托，默认委托给 <see cref="IStorage.DeleteAsync" />。</param>
    /// <exception cref="ArgumentNullException">必填参数为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="storage" /> 未实现 <see cref="IStorageBackup" /> 或 <paramref name="key" /> 为空时抛出。
    /// </exception>
    public VersionedDocumentStore(
        IStorage storage,
        string key,
        Func<T, string> serialize,
        Func<string, DocumentParseResult<T>> parse,
        ILogger? logger = null,
        Func<string, CancellationToken, Task>? deleteOverride = null)
        : this(
            VersionedDocumentStore.RequireBackup(storage),
            storage,
            key,
            serializeText: serialize ?? throw new ArgumentNullException(nameof(serialize)),
            parseText: parse ?? throw new ArgumentNullException(nameof(parse)),
            serializeUtf8: null,
            parseUtf8: null,
            logger,
            deleteOverride,
            migrationGraph: null)
    {
    }

    /// <summary>
    ///     使用零 UTF-16 中转的 UTF-8 <see cref="ReadOnlyMemory{T}" /> 编解码委托与 <see cref="IStorageBackup" /> 初始化单文件版本化文档存储。
    /// </summary>
    /// <param name="backup">底层无损快照存储实现（若同时实现 <see cref="IStorage" /> 将自动支持默认删除与存在性校验）。</param>
    /// <param name="key">文档对应的存储键或路径。</param>
    /// <param name="serializeUtf8">将业务模型直接序列化为 UTF-8 字节序列的显式委托。</param>
    /// <param name="parseUtf8">直接解析 UTF-8 字节序列为 <see cref="DocumentParseResult{T}" /> 的显式委托。</param>
    /// <param name="logger">可选日志记录器，用于记录读取、写入或删除的 I/O 警告。</param>
    /// <param name="deleteOverride">可选的删除覆盖委托；当 <paramref name="backup" /> 未实现 <see cref="IStorage" /> 时删除操作必须提供此委托。</param>
    /// <param name="migrationGraph">可选的版本迁移有向图；配置后将在加载旧版本 JSON 文档时自动执行内存迁移。</param>
    /// <exception cref="ArgumentNullException">必填参数为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或空白时抛出。</exception>
    public VersionedDocumentStore(
        IStorageBackup backup,
        string key,
        Func<T, ReadOnlyMemory<byte>> serializeUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8,
        ILogger? logger = null,
        Func<string, CancellationToken, Task>? deleteOverride = null,
        SaveMigrationGraph? migrationGraph = null)
        : this(
            backup ?? throw new ArgumentNullException(nameof(backup)),
            backup as IStorage,
            key,
            serializeText: null,
            parseText: null,
            serializeUtf8: serializeUtf8 ?? throw new ArgumentNullException(nameof(serializeUtf8)),
            parseUtf8: parseUtf8 ?? throw new ArgumentNullException(nameof(parseUtf8)),
            logger,
            deleteOverride,
            migrationGraph)
    {
    }

    /// <summary>
    ///     使用已校验的底层存储、文本或 UTF-8 编解码委托对以及可选迁移图初始化单文件版本化文档存储实例。
    /// </summary>
    /// <param name="backup">必填底层无损快照存储实现。</param>
    /// <param name="storage">可选底层 <see cref="IStorage" /> 实现；为 <see langword="null" /> 时默认删除操作需要通过 <paramref name="deleteOverride" /> 提供。</param>
    /// <param name="key">文档对应的存储键或路径，不能为空或空白。</param>
    /// <param name="serializeText">文本序列化委托；与 <paramref name="parseText" /> 成对提供，且与 UTF-8 委托对互斥。</param>
    /// <param name="parseText">文本解析委托；与 <paramref name="serializeText" /> 成对提供，且与 UTF-8 委托对互斥。</param>
    /// <param name="serializeUtf8">UTF-8 字节序列化委托；与 <paramref name="parseUtf8" /> 成对提供，且与文本委托对互斥。</param>
    /// <param name="parseUtf8">UTF-8 字节解析委托；与 <paramref name="serializeUtf8" /> 成对提供，且与文本委托对互斥。</param>
    /// <param name="logger">可选日志记录器，为空时回退至空日志器。</param>
    /// <param name="deleteOverride">可选删除覆盖委托。</param>
    /// <param name="migrationGraph">可选版本迁移有向图。</param>
    /// <remarks>
    ///     调用方（公共构造函数或 <see cref="VersionedDocumentStore" /> 工厂方法）必须保证恰好提供一组非空编解码委托：
    ///     要么同时提供 <paramref name="serializeText" /> 与 <paramref name="parseText" /> 并将 UTF-8 委托置为 <see langword="null" />，
    ///     要么同时提供 <paramref name="serializeUtf8" /> 与 <paramref name="parseUtf8" /> 并将文本委托置为 <see langword="null" />。
    /// </remarks>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或空白时抛出。</exception>
    internal VersionedDocumentStore(
        IStorageBackup backup,
        IStorage? storage,
        string key,
        Func<T, string>? serializeText,
        Func<string, DocumentParseResult<T>>? parseText,
        Func<T, ReadOnlyMemory<byte>>? serializeUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<T>>? parseUtf8,
        ILogger? logger,
        Func<string, CancellationToken, Task>? deleteOverride,
        SaveMigrationGraph? migrationGraph)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        _backup = backup;
        _storage = storage;
        _key = key;
        _serializeText = serializeText;
        _parseText = parseText;
        _serializeUtf8 = serializeUtf8;
        _parseUtf8 = parseUtf8;
        _logger = logger ?? NullLogger<VersionedDocumentStore<T>>.Instance;
        _deleteOverride = deleteOverride;
        MigrationGraph = migrationGraph;
        _gate = VersionedDocumentStoreLocks.GetGate(backup, key);
    }

    /// <summary>
    ///     获取或设置是否在后台线程池执行序列化委托，避免大体积存档的 JSON 序列化阻塞宿主渲染或 UI 线程（默认 <see langword="false" />）。
    /// </summary>
    /// <remarks>
    ///     启用时调用方必须确保传入 <see cref="SaveAsync" /> 或 <see cref="SaveGuardedAsync" /> 的对象在后台序列化完成前不再被并发修改。
    /// </remarks>
    public bool OffloadSerialization
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的版本迁移有向图；配置后加载旧版本 JSON 文档时将自动规划并执行迁移管线，
    ///     返回迁移后解析出的文档对象并保留原磁盘快照指纹以支持后续受保护写回。
    /// </summary>
    public SaveMigrationGraph? MigrationGraph
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置配合 <see cref="MigrationGraph" /> 使用的目标架构版本号；
    ///     为 <see langword="null" /> 时自动推断迁移图中声明的最高目标版本。
    /// </summary>
    public int? TargetVersion
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置是否允许自动执行包含有损步骤（<see cref="SaveMigrationStep.IsLossy" />）或降级步骤的迁移路径（默认 <see langword="false" />）。
    /// </summary>
    /// <remarks>
    ///     为 <see langword="false" /> 时，若规划出的迁移路径包含有损转换或版本降级，加载将返回 <see cref="DocumentLoadStatus.IncompatibleVersion" />
    ///     并保留原盘指纹，避免调用方在未经玩家确认的情况下直接覆写旧存档。
    /// </remarks>
    public bool AllowLossyAutoMigration
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置读取 JSON 文档版本号时优先检查的根属性名（默认 <c>"version"</c>，不区分大小写，且默认兼容回退至 <c>"schemaVersion"</c>）。
    /// </summary>
    public string VersionPropertyName
    {
        get => _versionPropertyName;
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            _versionPropertyName = value.Trim();
        }
    }

    /// <summary>
    ///     异步读取并解析文档，返回包含完整状态与文件指纹的结果对象。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>包含加载状态、业务值（有效时）、SHA-256 指纹与错误详情的结果。</returns>
    public async Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await LoadCoreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    ///     异步原子保存文档；当提供 <paramref name="expectedFingerprint" /> 时，仅在当前存储快照指纹完全一致时才允许覆盖。
    /// </summary>
    /// <param name="value">要序列化的文档对象。</param>
    /// <param name="expectedFingerprint">
    ///     可选的预期文件 SHA-256 指纹，用于在用户确认重建旧版或损坏文件期间防止覆盖外部并发修改。
    /// </param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>包含保存状态、新指纹或冲突/失败详情的结果。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value" /> 为 <see langword="null" /> 时抛出。</exception>
    public async Task<DocumentSaveResult> SaveAsync(
        T value,
        string? expectedFingerprint = null,
        CancellationToken cancellationToken = default)
    {
        return await WriteAsync(value, expectedFingerprint, requireMissing: false, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// 按原始加载结果保护写入。缺失文档只允许新建，损坏与不兼容文档必须显式确认。
    /// 指纹检查与写入在同一存储实例、同一键的进程内锁中完成，不提供跨进程事务。
    /// </summary>
    /// <param name="value">待写入的值。</param>
    /// <param name="original">同一键最近一次加载的完整结果。</param>
    /// <param name="confirmRecovery">仅在明确同意覆盖损坏或不兼容文档后设为真。</param>
    /// <param name="cancellationToken">取消等待和存储操作。</param>
    /// <returns>保存状态以及可用的新指纹或异常。</returns>
    /// <exception cref="InvalidOperationException">原档未成功读取或尚未确认恢复。</exception>
    /// <exception cref="ArgumentNullException">原始结果或目标值为空。</exception>
    /// <exception cref="ObjectDisposedException">文档协调器已关闭。</exception>
    /// <exception cref="OperationCanceledException">等待写入或执行存储操作期间取消。</exception>
    public Task<DocumentSaveResult> SaveGuardedAsync(T value, DocumentLoadResult<T> original,
        bool confirmRecovery = false, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(original);
        if (original.Status == DocumentLoadStatus.Missing)
        {
            return WriteAsync(value, expectedFingerprint: null, requireMissing: true, cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(original.Fingerprint) ||
            !(original.IsValid || (original.RequiresRecoveryConfirmation && confirmRecovery)))
        {
            throw new InvalidOperationException("Load the original document and confirm recovery before saving.");
        }

        return WriteAsync(value, original.Fingerprint, requireMissing: false, cancellationToken);
    }

    private async Task<DocumentSaveResult> WriteAsync(T value, string? expectedFingerprint, bool requireMissing,
        CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        cancellationToken.ThrowIfCancellationRequested();

        // 在进入共享键锁与指纹校验前完成序列化，避免序列化期间阻塞并发访问或在校验后、写入前出现替换窗口。
        var snapshot = OffloadSerialization
            ? await Task.Run(() => CreateSnapshot(value), cancellationToken).ConfigureAwait(false)
            : CreateSnapshot(value);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await SaveCoreAsync(snapshot, expectedFingerprint, requireMissing, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    private StorageSnapshot CreateSnapshot(T value)
    {
        if (_serializeUtf8 is not null)
        {
            var utf8 = _serializeUtf8(value);
            // 当底层 ReadOnlyMemory<byte> 恰好覆盖完整数组时直接复用该数组引用（StorageSnapshot 内部负责深拷贝），避免二次分配。
            var bytes = MemoryMarshal.TryGetArray(utf8, out var segment) &&
                        segment.Array is not null &&
                        segment.Offset == 0 &&
                        segment.Count == segment.Array.Length
                ? segment.Array
                : utf8.ToArray();
            return new StorageSnapshot(bytes);
        }

        var serialized = _serializeText!(value);
        return new StorageSnapshot(Encoding.UTF8.GetBytes(serialized));
    }

    /// <summary>
    ///     异步删除目标文档。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示删除是否成功及底层 I/O 错误的结果。</returns>
    public async Task<DocumentDeleteResult> DeleteAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await DeleteCoreLockedAsync(cancellationToken).ConfigureAwait(false);
            return new DocumentDeleteResult(Succeeded: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Failed to delete versioned document '{DocumentKey}'.", _key);
            return new DocumentDeleteResult(Succeeded: false, Error: ex);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    ///     在确认当前存储中的文档指纹与 <paramref name="original" /> 完全一致后，再执行删除操作，
    ///     避免误删外部进程或并发写入替换后的较新文档。
    /// </summary>
    /// <param name="original">同一键最近一次读取得到的有效或待恢复文档结果（必须携带指纹）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>
    ///     指纹一致且删除成功时返回 <c>Succeeded = true</c>；指纹已变化或文件已被外部移除时返回
    ///     <c>Succeeded = false, Conflict = true</c>；发生 I/O 异常时返回对应 <c>Error</c>。
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="original" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="InvalidOperationException"><paramref name="original" /> 未携带可用指纹或读取失败时抛出。</exception>
    /// <exception cref="ObjectDisposedException">当前文档协调器已释放时抛出。</exception>
    public async Task<DocumentDeleteResult> DeleteGuardedAsync(
        DocumentLoadResult<T> original,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(original);
        if (string.IsNullOrWhiteSpace(original.Fingerprint) ||
            !(original.IsValid || original.RequiresRecoveryConfirmation))
        {
            throw new InvalidOperationException("Load the original document with a valid fingerprint before guarded deletion.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var conflict = await CheckExpectedFingerprintAsync(original.Fingerprint, cancellationToken)
                .ConfigureAwait(false);
            if (conflict is not null)
            {
                return new DocumentDeleteResult(Succeeded: false) { Conflict = true };
            }

            await DeleteCoreLockedAsync(cancellationToken).ConfigureAwait(false);
            return new DocumentDeleteResult(Succeeded: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Failed to delete versioned document '{DocumentKey}'.", _key);
            return new DocumentDeleteResult(Succeeded: false, Error: ex);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        // 共享按键信号量由所有指向同一 (storage, key) 的协调器复用且不分配内核句柄，此处仅关闭当前实例访问。
        _disposed = true;
    }

    private Task DeleteCoreLockedAsync(CancellationToken cancellationToken)
    {
        if (_deleteOverride is not null)
        {
            return _deleteOverride(_key, cancellationToken);
        }

        if (_storage is not null)
        {
            return _storage.DeleteAsync(_key);
        }

        throw new NotSupportedException(
            "Deleting a versioned document requires either an IStorage implementation or a deleteOverride delegate.");
    }

    private async Task<DocumentLoadResult<T>> LoadCoreAsync(CancellationToken cancellationToken)
    {
        StorageSnapshot snapshot;
        try
        {
            snapshot = await _backup.ReadSnapshotAsync(_key, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return new DocumentLoadResult<T>(DocumentLoadStatus.Missing, default);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Failed to read versioned document '{DocumentKey}'.", _key);
            return new DocumentLoadResult<T>(DocumentLoadStatus.ReadFailed, default, Message: ex.Message, Error: ex);
        }

        return _parseUtf8 is not null
            ? await LoadUtf8SnapshotAsync(snapshot, cancellationToken).ConfigureAwait(false)
            : await LoadTextSnapshotAsync(snapshot, cancellationToken).ConfigureAwait(false);
    }

    private async Task<DocumentLoadResult<T>> LoadUtf8SnapshotAsync(
        StorageSnapshot snapshot,
        CancellationToken cancellationToken)
    {
        var rawBytes = StripUtf8Bom(snapshot.ToArray());
        if (IsUtf8Whitespace(rawBytes.Span))
        {
            return CreateEmptyCorruptResult(snapshot.Fingerprint);
        }

        var (payload, _, failure) = await TryMigrateUtf8Async(rawBytes, snapshot.Fingerprint, cancellationToken)
            .ConfigureAwait(false);
        if (failure is not null)
        {
            return failure;
        }

        return ParseSnapshotUtf8(payload, snapshot.Fingerprint);
    }

    private async Task<DocumentLoadResult<T>> LoadTextSnapshotAsync(
        StorageSnapshot snapshot,
        CancellationToken cancellationToken)
    {
        var raw = snapshot.ReadText();
        if (string.IsNullOrWhiteSpace(raw))
        {
            return CreateEmptyCorruptResult(snapshot.Fingerprint);
        }

        if (MigrationGraph is not null)
        {
            var rawBytes = StripUtf8Bom(snapshot.ToArray());
            var (payload, migrated, failure) = await TryMigrateUtf8Async(rawBytes, snapshot.Fingerprint, cancellationToken)
                .ConfigureAwait(false);
            if (failure is not null)
            {
                return failure;
            }

            if (migrated)
            {
                raw = Encoding.UTF8.GetString(payload.Span);
            }
        }

        return ParseSnapshotText(raw, snapshot.Fingerprint);
    }

    private async Task<(ReadOnlyMemory<byte> Payload, bool Migrated, DocumentLoadResult<T>? Failure)> TryMigrateUtf8Async(
        ReadOnlyMemory<byte> utf8Payload,
        string fingerprint,
        CancellationToken cancellationToken)
    {
        var graph = MigrationGraph;
        if (graph is null)
        {
            return (utf8Payload, false, null);
        }

        var targetVersion = TargetVersion ?? graph.InferHighestTargetVersion();
        if (targetVersion is null or < 1)
        {
            return (utf8Payload, false, null);
        }

        // 先使用零堆分配的 Utf8JsonReader 探查根版本号，当存档已是目标版本时跳过 JsonNode 分配。
        if (!TryReadRootVersion(utf8Payload.Span, _versionPropertyName, out var sourceVersion, out var matchedPropertyName))
        {
            return (utf8Payload, false, null);
        }

        if (sourceVersion == targetVersion.Value)
        {
            return (utf8Payload, false, null);
        }

        if (sourceVersion < 1)
        {
            return (
                utf8Payload,
                false,
                new DocumentLoadResult<T>(
                    DocumentLoadStatus.IncompatibleVersion,
                    default,
                    Fingerprint: fingerprint,
                    Message: string.Create(CultureInfo.InvariantCulture, $"Unsupported document schema version '{sourceVersion}'.")));
        }

        return await ExecuteMigrationAsync(
            graph,
            utf8Payload,
            sourceVersion,
            targetVersion.Value,
            matchedPropertyName,
            fingerprint,
            AllowLossyAutoMigration,
            cancellationToken).ConfigureAwait(false);
    }

    private static async Task<(ReadOnlyMemory<byte> Payload, bool Migrated, DocumentLoadResult<T>? Failure)> ExecuteMigrationAsync(
        SaveMigrationGraph graph,
        ReadOnlyMemory<byte> utf8Payload,
        int sourceVersion,
        int targetVersion,
        string versionPropertyName,
        string fingerprint,
        bool allowLossyAutoMigration,
        CancellationToken cancellationToken)
    {
        if (!TryPlanMigration(graph, sourceVersion, targetVersion, fingerprint, allowLossyAutoMigration, out var path, out var planFailure))
        {
            return (utf8Payload, false, planFailure);
        }

        if (!TryParseRootJsonObject(utf8Payload.Span, fingerprint, out var rootObject, out var parseFailure))
        {
            return (utf8Payload, false, parseFailure);
        }

        if (rootObject is null)
        {
            return (utf8Payload, false, null);
        }

        var (migrated, convertFailure) = await TryConvertBlockAsync(
            sourceVersion,
            rootObject,
            path,
            fingerprint,
            cancellationToken).ConfigureAwait(false);
        if (convertFailure is not null || migrated is null)
        {
            return (utf8Payload, false, convertFailure);
        }

        migrated.Data[versionPropertyName] = migrated.Version;
        return (SerializeJsonObjectToUtf8(migrated.Data), true, null);
    }

    private static bool TryPlanMigration(
        SaveMigrationGraph graph,
        int sourceVersion,
        int targetVersion,
        string fingerprint,
        bool allowLossyAutoMigration,
        out IReadOnlyList<SaveMigrationStep> path,
        out DocumentLoadResult<T>? failure)
    {
        try
        {
            path = graph.Plan(sourceVersion, targetVersion);
            if (!allowLossyAutoMigration && PathRequiresConfirmation(path))
            {
                path = [];
                failure = new DocumentLoadResult<T>(
                    DocumentLoadStatus.IncompatibleVersion,
                    default,
                    Fingerprint: fingerprint,
                    Message: string.Create(
                        CultureInfo.InvariantCulture,
                        $"Migration from version '{sourceVersion}' to '{targetVersion}' is lossy or a downgrade and requires explicit confirmation."));
                return false;
            }

            failure = null;
            return true;
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            path = [];
            failure = new DocumentLoadResult<T>(
                DocumentLoadStatus.IncompatibleVersion,
                default,
                Fingerprint: fingerprint,
                Message: ex.Message,
                Error: ex);
            return false;
        }
    }

    private static bool PathRequiresConfirmation(IReadOnlyList<SaveMigrationStep> path)
    {
        for (var i = 0; i < path.Count; i++)
        {
            var step = path[i];
            if (step.IsLossy || step.ToVersion < step.FromVersion)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryParseRootJsonObject(
        ReadOnlySpan<byte> utf8Payload,
        string fingerprint,
        out JsonObject? rootObject,
        out DocumentLoadResult<T>? failure)
    {
        try
        {
            rootObject = JsonNode.Parse(utf8Payload, nodeOptions: null, documentOptions: s_migrationJsonOptions) as JsonObject;
            failure = null;
            return true;
        }
        catch (JsonException ex)
        {
            rootObject = null;
            failure = new DocumentLoadResult<T>(
                DocumentLoadStatus.Corrupt,
                default,
                Fingerprint: fingerprint,
                Message: ex.Message,
                Error: ex);
            return false;
        }
    }

    private static async Task<(SaveDataBlock? Migrated, DocumentLoadResult<T>? Failure)> TryConvertBlockAsync(
        int sourceVersion,
        JsonObject rootObject,
        IReadOnlyList<SaveMigrationStep> path,
        string fingerprint,
        CancellationToken cancellationToken)
    {
        try
        {
            var block = new SaveDataBlock
            {
                Version = sourceVersion,
                Data = rootObject,
            };
            var migrated = await SaveMigrationGraph.ConvertAsync(block, path, cancellationToken).ConfigureAwait(false);
            return (migrated, null);
        }
        catch (Exception ex) when (ex is InvalidOperationException or InvalidDataException or FormatException or JsonException)
        {
            return (
                null,
                new DocumentLoadResult<T>(
                    DocumentLoadStatus.IncompatibleVersion,
                    default,
                    Fingerprint: fingerprint,
                    Message: ex.Message,
                    Error: ex));
        }
    }

    private static byte[] SerializeJsonObjectToUtf8(JsonObject jsonObject)
    {
        var buffer = new ArrayBufferWriter<byte>(256);
        using (var writer = new Utf8JsonWriter(buffer))
        {
            jsonObject.WriteTo(writer);
        }

        return buffer.WrittenSpan.ToArray();
    }

    private DocumentLoadResult<T> ParseSnapshotUtf8(ReadOnlyMemory<byte> rawBytes, string fingerprint)
    {
        DocumentParseResult<T> parsed;
        try
        {
            parsed = _parseUtf8!(rawBytes)
                     ?? throw new InvalidOperationException("Document parser returned null.");
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or FormatException)
        {
            return new DocumentLoadResult<T>(
                DocumentLoadStatus.Corrupt,
                default,
                Fingerprint: fingerprint,
                Message: ex.Message,
                Error: ex);
        }

        return ConvertParseResult(parsed, fingerprint);
    }

    private DocumentLoadResult<T> ParseSnapshotText(string raw, string fingerprint)
    {
        DocumentParseResult<T> parsed;
        try
        {
            parsed = _parseText!(raw)
                     ?? throw new InvalidOperationException("Document parser returned null.");
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or FormatException)
        {
            return new DocumentLoadResult<T>(
                DocumentLoadStatus.Corrupt,
                default,
                Fingerprint: fingerprint,
                Message: ex.Message,
                Error: ex);
        }

        return ConvertParseResult(parsed, fingerprint);
    }

    private static DocumentLoadResult<T> ConvertParseResult(DocumentParseResult<T> parsed, string fingerprint)
    {
        return parsed.Status switch
        {
            DocumentLoadStatus.Valid when parsed.Value is not null =>
                new DocumentLoadResult<T>(DocumentLoadStatus.Valid, parsed.Value, Fingerprint: fingerprint),
            DocumentLoadStatus.Valid =>
                throw new InvalidOperationException("Document parser returned Valid with a null value."),
            DocumentLoadStatus.IncompatibleVersion =>
                new DocumentLoadResult<T>(
                    DocumentLoadStatus.IncompatibleVersion,
                    default,
                    Fingerprint: fingerprint,
                    Message: parsed.Message,
                    Error: parsed.Error),
            DocumentLoadStatus.Corrupt =>
                new DocumentLoadResult<T>(
                    DocumentLoadStatus.Corrupt,
                    default,
                    Fingerprint: fingerprint,
                    Message: parsed.Message,
                    Error: parsed.Error),
            _ => throw new InvalidOperationException(
                $"Document parser returned unsupported status '{parsed.Status}'."),
        };
    }

    private async Task<DocumentSaveResult> SaveCoreAsync(
        StorageSnapshot snapshot,
        string? expectedFingerprint,
        bool requireMissing,
        CancellationToken cancellationToken)
    {
        try
        {
            if (requireMissing)
            {
                if (_backup is IExclusiveSnapshotStorage exclusive)
                {
                    var created = await exclusive.TryCreateSnapshotAsync(_key, snapshot, cancellationToken)
                        .ConfigureAwait(false);
                    return created
                        ? new DocumentSaveResult(DocumentSaveStatus.Saved, Fingerprint: snapshot.Fingerprint)
                        : new DocumentSaveResult(DocumentSaveStatus.Conflict);
                }

                if (await ExistsLockedAsync(cancellationToken).ConfigureAwait(false))
                {
                    return new DocumentSaveResult(DocumentSaveStatus.Conflict);
                }
            }

            if (expectedFingerprint is not null)
            {
                var conflict = await CheckExpectedFingerprintAsync(expectedFingerprint, cancellationToken)
                    .ConfigureAwait(false);
                if (conflict is not null)
                {
                    return conflict;
                }
            }

            await _backup.WriteSnapshotAsync(_key, snapshot, cancellationToken).ConfigureAwait(false);
            return new DocumentSaveResult(DocumentSaveStatus.Saved, Fingerprint: snapshot.Fingerprint);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Failed to write versioned document '{DocumentKey}'.", _key);
            return new DocumentSaveResult(DocumentSaveStatus.WriteFailed, Error: ex);
        }
    }

    private async Task<bool> ExistsLockedAsync(CancellationToken cancellationToken)
    {
        if (_storage is not null)
        {
            return await _storage.ExistsAsync(_key).ConfigureAwait(false);
        }

        try
        {
            _ = await _backup.ReadSnapshotAsync(_key, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return false;
        }
    }

    private async Task<DocumentSaveResult?> CheckExpectedFingerprintAsync(
        string expectedFingerprint,
        CancellationToken cancellationToken)
    {
        try
        {
            var retained = await _backup.ReadSnapshotAsync(_key, cancellationToken).ConfigureAwait(false);
            return StringComparer.Ordinal.Equals(expectedFingerprint, retained.Fingerprint)
                ? null
                : new DocumentSaveResult(DocumentSaveStatus.Conflict, Fingerprint: retained.Fingerprint);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return new DocumentSaveResult(DocumentSaveStatus.Conflict);
        }
    }

    private static DocumentLoadResult<T> CreateEmptyCorruptResult(string fingerprint) =>
        new(
            DocumentLoadStatus.Corrupt,
            default,
            Fingerprint: fingerprint,
            Message: "Document content is empty.");

    private static ReadOnlyMemory<byte> StripUtf8Bom(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return bytes.AsMemory(3);
        }

        return bytes.AsMemory();
    }

    private static bool IsUtf8Whitespace(ReadOnlySpan<byte> bytes)
    {
        for (var i = 0; i < bytes.Length; i++)
        {
            if (bytes[i] is not (0x20 or 0x09 or 0x0A or 0x0D))
            {
                return false;
            }
        }

        return true;
    }

    private static bool TryReadRootVersion(
        ReadOnlySpan<byte> utf8,
        string preferredPropertyName,
        out int version,
        out string matchedPropertyName)
    {
        version = 0;
        matchedPropertyName = preferredPropertyName;
        var checkFallback = string.Equals(preferredPropertyName, DefaultVersionPropertyName, StringComparison.OrdinalIgnoreCase);

        try
        {
            var reader = new Utf8JsonReader(utf8, new JsonReaderOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
            });
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                return false;
            }

            return ScanRootVersionProperties(
                ref reader,
                preferredPropertyName,
                checkFallback,
                out version,
                out matchedPropertyName);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool ScanRootVersionProperties(
        ref Utf8JsonReader reader,
        string preferredPropertyName,
        bool checkFallback,
        out int version,
        out string matchedPropertyName)
    {
        version = 0;
        matchedPropertyName = preferredPropertyName;
        var hasFallback = false;
        var fallbackVersion = 0;
        var fallbackName = FallbackVersionPropertyName;

        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                continue;
            }

            var currentName = reader.GetString() ?? string.Empty;
            var isPreferred = string.Equals(currentName, preferredPropertyName, StringComparison.OrdinalIgnoreCase);
            var isFallback = !isPreferred && checkFallback &&
                             string.Equals(currentName, FallbackVersionPropertyName, StringComparison.OrdinalIgnoreCase);

            if (!reader.Read())
            {
                break;
            }

            if (isPreferred && reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out version))
            {
                matchedPropertyName = currentName;
                return true;
            }

            if (isFallback && !hasFallback && reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out fallbackVersion))
            {
                hasFallback = true;
                fallbackName = currentName;
            }
            else if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
            {
                reader.Skip();
            }
        }

        if (!hasFallback)
        {
            return false;
        }

        version = fallbackVersion;
        matchedPropertyName = fallbackName;
        return true;
    }
}

/// <summary>
///     提供创建 <see cref="VersionedDocumentStore{T}" /> 实例的静态工厂方法，避免在泛型类型上声明公共静态成员。
/// </summary>
public static class VersionedDocumentStore
{
    /// <summary>
    ///     基于 <see cref="IStorage" /> 创建使用 UTF-8 <see cref="ReadOnlyMemory{T}" /> 编解码委托的文档存储实例。
    /// </summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <param name="storage">底层存储实现，必须同时实现 <see cref="IStorageBackup" />。</param>
    /// <param name="key">文档对应的存储键或路径。</param>
    /// <param name="serializeUtf8">将业务模型直接序列化为 UTF-8 字节序列的显式委托。</param>
    /// <param name="parseUtf8">直接解析 UTF-8 字节序列的显式委托。</param>
    /// <param name="logger">可选日志记录器。</param>
    /// <param name="deleteOverride">可选删除覆盖委托。</param>
    /// <param name="migrationGraph">可选版本迁移有向图。</param>
    /// <returns>新的 <see cref="VersionedDocumentStore{T}" /> 实例。</returns>
    public static VersionedDocumentStore<T> CreateUtf8<T>(
        IStorage storage,
        string key,
        Func<T, ReadOnlyMemory<byte>> serializeUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8,
        ILogger? logger = null,
        Func<string, CancellationToken, Task>? deleteOverride = null,
        SaveMigrationGraph? migrationGraph = null)
    {
        return new VersionedDocumentStore<T>(
            RequireBackup(storage),
            key,
            serializeUtf8,
            parseUtf8,
            logger,
            deleteOverride,
            migrationGraph);
    }

    /// <summary>
    ///     基于 <see cref="IStorageBackup" /> 创建使用文本编解码委托的文档存储实例。
    /// </summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <param name="backup">底层无损快照存储实现。</param>
    /// <param name="key">文档对应的存储键或路径。</param>
    /// <param name="serialize">文本序列化委托。</param>
    /// <param name="parse">文本解析委托。</param>
    /// <param name="logger">可选日志记录器。</param>
    /// <param name="deleteOverride">可选删除覆盖委托。</param>
    /// <param name="migrationGraph">可选版本迁移有向图。</param>
    /// <returns>新的 <see cref="VersionedDocumentStore{T}" /> 实例。</returns>
    public static VersionedDocumentStore<T> CreateFromBackup<T>(
        IStorageBackup backup,
        string key,
        Func<T, string> serialize,
        Func<string, DocumentParseResult<T>> parse,
        ILogger? logger = null,
        Func<string, CancellationToken, Task>? deleteOverride = null,
        SaveMigrationGraph? migrationGraph = null)
    {
        ArgumentNullException.ThrowIfNull(backup);
        ArgumentNullException.ThrowIfNull(serialize);
        ArgumentNullException.ThrowIfNull(parse);
        return new VersionedDocumentStore<T>(
            backup,
            backup as IStorage,
            key,
            serializeText: serialize,
            parseText: parse,
            serializeUtf8: null,
            parseUtf8: null,
            logger,
            deleteOverride,
            migrationGraph);
    }

    /// <summary>
    ///     校验传入的 <see cref="IStorage" /> 实例同时实现 <see cref="IStorageBackup" /> 并返回该无损快照接口。
    /// </summary>
    /// <param name="storage">待校验的底层存储实现。</param>
    /// <returns>转换后的 <see cref="IStorageBackup" /> 实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="storage" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="storage" /> 未实现 <see cref="IStorageBackup" /> 时抛出。</exception>
    internal static IStorageBackup RequireBackup(IStorage storage)
    {
        ArgumentNullException.ThrowIfNull(storage);
        return storage as IStorageBackup
               ?? throw new ArgumentException(
                   "Storage must implement IStorageBackup to support versioned document snapshots.",
                   nameof(storage));
    }
}
