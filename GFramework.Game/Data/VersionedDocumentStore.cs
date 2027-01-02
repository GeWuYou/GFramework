// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;
using System.Text;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Game.Data;

/// <summary>
///     面向单文件版本化文档（如战役进度、指挥官档案、局内断点存档）的轻量原子存储协调器。
/// </summary>
/// <typeparam name="T">文档业务模型类型。</typeparam>
/// <remarks>
///     该类型在调用方提供的 <see cref="IStorage" /> 之上，使用显式文本或 UTF-8 字节（<see cref="ReadOnlyMemory{T}" />）序列化/解析委托
///     （天然支持 <c>System.Text.Json</c> 源生成且零反射），统一封装状态区分、可选 <see cref="SaveMigrationGraph" /> 自动迁移、
///     进程内按键串行化以及基于 SHA-256 指纹的乐观锁确认覆写。
///     所有共享同一底层存储实例与相同键的 <see cref="VersionedDocumentStore{T}" /> 会自动共享同一把按键串行闸门，
///     且序列化在加锁与指纹校验前完成，避免序列化期间或同进程多实例并发写导致的覆盖丢失；跨进程协调仍由外层或操作系统文件锁负责。
///     调用方保留底层存储的所有权；<see cref="Dispose" /> 仅关闭当前协调器实例的访问权限。
/// </remarks>
public sealed partial class VersionedDocumentStore<T> : IDisposable
{
    private readonly IStorage _storage;
    private readonly string _key;
    private readonly Func<T, string>? _serializeText;
    private readonly Func<string, DocumentParseResult<T>>? _parseText;
    private readonly Func<T, ReadOnlyMemory<byte>>? _serializeUtf8;
    private readonly Func<ReadOnlyMemory<byte>, DocumentParseResult<T>>? _parseUtf8;
    private readonly ILogger _logger;
    private readonly Func<string, CancellationToken, Task>? _deleteOverride;
    private bool _disposed;

    /// <summary>
    ///     使用文本序列化/解析委托初始化单文件版本化文档存储。
    /// </summary>
    /// <param name="storage">底层全异步存储实现。</param>
    /// <param name="key">文档对应的存储键或路径。</param>
    /// <param name="serialize">将业务模型序列化为 UTF-8 文本的显式委托。</param>
    /// <param name="parse">将原始文本解析为 <see cref="DocumentParseResult{T}" /> 的显式委托。</param>
    /// <param name="logger">可选日志记录器，用于记录读取、写入或删除的 I/O 警告。</param>
    /// <param name="deleteOverride">可选的删除覆盖委托，默认委托给 <see cref="IStorage.DeleteAsync" />。</param>
    /// <exception cref="ArgumentNullException">必填参数为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或空白时抛出。</exception>
    public VersionedDocumentStore(
        IStorage storage,
        string key,
        Func<T, string> serialize,
        Func<string, DocumentParseResult<T>> parse,
        ILogger? logger = null,
        Func<string, CancellationToken, Task>? deleteOverride = null)
        : this(
            storage ?? throw new ArgumentNullException(nameof(storage)),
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
    ///     使用零 UTF-16 中转的 UTF-8 <see cref="ReadOnlyMemory{T}" /> 编解码委托与 <see cref="IStorage" /> 初始化单文件版本化文档存储。
    /// </summary>
    /// <param name="storage">底层全异步存储实现。</param>
    /// <param name="key">文档对应的存储键或路径。</param>
    /// <param name="serializeUtf8">将业务模型直接序列化为 UTF-8 字节序列的显式委托。</param>
    /// <param name="parseUtf8">直接解析 UTF-8 字节序列为 <see cref="DocumentParseResult{T}" /> 的显式委托。</param>
    /// <param name="logger">可选日志记录器，用于记录读取、写入或删除的 I/O 警告。</param>
    /// <param name="deleteOverride">可选的删除覆盖委托，默认委托给 <see cref="IStorage.DeleteAsync" />。</param>
    /// <param name="migrationGraph">可选的版本迁移有向图；配置后将在加载旧版本 JSON 文档时自动执行内存迁移。</param>
    /// <exception cref="ArgumentNullException">必填参数为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或空白时抛出。</exception>
    public VersionedDocumentStore(
        IStorage storage,
        string key,
        Func<T, ReadOnlyMemory<byte>> serializeUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8,
        ILogger? logger = null,
        Func<string, CancellationToken, Task>? deleteOverride = null,
        SaveMigrationGraph? migrationGraph = null)
        : this(
            storage ?? throw new ArgumentNullException(nameof(storage)),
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
    ///     使用显式配置选项与零 UTF-16 中转的 UTF-8 <see cref="ReadOnlyMemory{T}" /> 编解码委托初始化单文件版本化文档存储。
    /// </summary>
    /// <param name="storage">底层全异步存储实现。</param>
    /// <param name="key">文档对应的存储键或路径。</param>
    /// <param name="options">版本化文档存储选项（含兼容读取版本快路径、迁移图、侧车与后台序列化设置）。</param>
    /// <param name="serializeUtf8">将业务模型直接序列化为 UTF-8 字节序列的显式委托。</param>
    /// <param name="parseUtf8">直接解析 UTF-8 字节序列为 <see cref="DocumentParseResult{T}" /> 的显式委托。</param>
    /// <param name="logger">可选日志记录器。</param>
    /// <param name="deleteOverride">可选删除覆盖委托。</param>
    public VersionedDocumentStore(
        IStorage storage,
        string key,
        VersionedDocumentStoreOptions<T> options,
        Func<T, ReadOnlyMemory<byte>> serializeUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8,
        ILogger? logger = null,
        Func<string, CancellationToken, Task>? deleteOverride = null)
        : this(
            storage,
            key,
            serializeUtf8,
            parseUtf8,
            logger,
            deleteOverride,
            migrationGraph: null)
    {
        ApplyOptions(options);
    }

    /// <summary>
    ///     使用显式配置选项与文本编解码委托初始化单文件版本化文档存储。
    /// </summary>
    /// <param name="storage">底层全异步存储实现。</param>
    /// <param name="key">文档对应的存储键或路径。</param>
    /// <param name="options">版本化文档存储选项（含兼容读取版本快路径、迁移图、侧车与后台序列化设置）。</param>
    /// <param name="serialize">将业务模型序列化为文本的显式委托。</param>
    /// <param name="parse">将文本解析为 <see cref="DocumentParseResult{T}" /> 的显式委托。</param>
    /// <param name="logger">可选日志记录器。</param>
    /// <param name="deleteOverride">可选删除覆盖委托。</param>
    public VersionedDocumentStore(
        IStorage storage,
        string key,
        VersionedDocumentStoreOptions<T> options,
        Func<T, string> serialize,
        Func<string, DocumentParseResult<T>> parse,
        ILogger? logger = null,
        Func<string, CancellationToken, Task>? deleteOverride = null)
        : this(
            storage,
            key,
            serialize,
            parse,
            logger,
            deleteOverride)
    {
        ApplyOptions(options);
    }

    /// <summary>内部统一构造函数：按文本或 UTF-8 字节编解码通道初始化版本化文档存储器。</summary>
    internal VersionedDocumentStore(
        IStorage storage,
        string key,
        Func<T, string>? serializeText,
        Func<string, DocumentParseResult<T>>? parseText,
        Func<T, ReadOnlyMemory<byte>>? serializeUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<T>>? parseUtf8,
        ILogger? logger,
        Func<string, CancellationToken, Task>? deleteOverride,
        SaveMigrationGraph? migrationGraph)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        _storage = storage;
        _key = key;
        _serializeText = serializeText;
        _parseText = parseText;
        _serializeUtf8 = serializeUtf8;
        _parseUtf8 = parseUtf8;
        _logger = logger ?? NullLogger<VersionedDocumentStore<T>>.Instance;
        _deleteOverride = deleteOverride;
        MigrationGraph = migrationGraph;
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
    ///     将 <see cref="VersionedDocumentStoreOptions{T}" /> 中的全部配置批量应用至当前存储器实例。
    /// </summary>
    /// <param name="options">待应用的选项对象。</param>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    public void ApplyOptions(VersionedDocumentStoreOptions<T> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        OffloadSerialization = options.OffloadSerialization;
        MigrationGraph = options.MigrationGraph;
        TargetVersion = options.TargetVersion;
        AllowLossyAutoMigration = options.AllowLossyAutoMigration;
        VersionPropertyName = options.VersionPropertyName;
        PreserveCorruptSnapshot = options.PreserveCorruptSnapshot;
        PreserveBackupSnapshot = options.PreserveBackupSnapshot;
        CorruptSidecarSuffix = options.CorruptSidecarSuffix;
        BackupSidecarSuffix = options.BackupSidecarSuffix;
        IsCompatibleReadVersion = options.IsCompatibleReadVersion;
        PostDeserializeMigrate = options.PostDeserializeMigrate;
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

        using var lease = await VersionedDocumentStoreLocks.AcquireAsync(_storage, _key, cancellationToken)
            .ConfigureAwait(false);
        return await LoadCoreAsync(cancellationToken).ConfigureAwait(false);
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
        return await WriteAsync(
            value,
            expectedFingerprint,
            requireMissing: false,
            isRecoveryOverwrite: false,
            cancellationToken).ConfigureAwait(false);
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
            return WriteAsync(
                value,
                expectedFingerprint: null,
                requireMissing: true,
                isRecoveryOverwrite: false,
                cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(original.Fingerprint) ||
            !(original.IsValid || (original.RequiresRecoveryConfirmation && confirmRecovery)))
        {
            throw new InvalidOperationException("Load the original document and confirm recovery before saving.");
        }

        return WriteAsync(
            value,
            original.Fingerprint,
            requireMissing: false,
            isRecoveryOverwrite: original.RequiresRecoveryConfirmation,
            cancellationToken);
    }

    private async Task<DocumentSaveResult> WriteAsync(
        T value,
        string? expectedFingerprint,
        bool requireMissing,
        bool isRecoveryOverwrite,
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

        using var lease = await VersionedDocumentStoreLocks.AcquireAsync(_storage, _key, cancellationToken)
            .ConfigureAwait(false);
        return await SaveCoreAsync(snapshot, expectedFingerprint, requireMissing, isRecoveryOverwrite, cancellationToken)
            .ConfigureAwait(false);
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

        using var lease = await VersionedDocumentStoreLocks.AcquireAsync(_storage, _key, cancellationToken)
            .ConfigureAwait(false);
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

        using var lease = await VersionedDocumentStoreLocks.AcquireAsync(_storage, _key, cancellationToken)
            .ConfigureAwait(false);
        try
        {
            var (conflict, _) = await CheckExpectedFingerprintWithSnapshotAsync(original.Fingerprint, cancellationToken)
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

        return _storage.DeleteAsync(_key, cancellationToken);
    }

    private async Task<DocumentLoadResult<T>> LoadCoreAsync(CancellationToken cancellationToken)
    {
        StorageSnapshot snapshot;
        try
        {
            snapshot = await _storage.ReadSnapshotAsync(_key, cancellationToken).ConfigureAwait(false);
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

        var result = await ParseLoadedSnapshotAsync(snapshot, cancellationToken).ConfigureAwait(false);
        if (PreserveCorruptSnapshot && result.RequiresRecoveryConfirmation)
        {
            await TryPreserveSidecarSnapshotAsync(CorruptSidecarKey, snapshot, cancellationToken).ConfigureAwait(false);
        }

        return result;
    }

    private Task<DocumentLoadResult<T>> ParseLoadedSnapshotAsync(
        StorageSnapshot snapshot,
        CancellationToken cancellationToken)
    {
        return _parseUtf8 is not null
            ? LoadUtf8SnapshotAsync(snapshot, cancellationToken)
            : LoadTextSnapshotAsync(snapshot, cancellationToken);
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
        bool isRecoveryOverwrite,
        CancellationToken cancellationToken)
    {
        try
        {
            if (requireMissing)
            {
                var created = await _storage.TryCreateSnapshotAsync(_key, snapshot, cancellationToken)
                    .ConfigureAwait(false);
                return created
                    ? new DocumentSaveResult(DocumentSaveStatus.Saved, Fingerprint: snapshot.Fingerprint)
                    : new DocumentSaveResult(DocumentSaveStatus.Conflict);
            }

            StorageSnapshot? existingSnapshot = null;
            if (expectedFingerprint is not null)
            {
                var (conflict, retained) = await CheckExpectedFingerprintWithSnapshotAsync(expectedFingerprint, cancellationToken)
                    .ConfigureAwait(false);
                if (conflict is not null)
                {
                    return conflict;
                }

                existingSnapshot = retained;
            }
            else if (PreserveBackupSnapshot && !isRecoveryOverwrite)
            {
                existingSnapshot = await TryReadExistingSnapshotLockedAsync(cancellationToken).ConfigureAwait(false);
            }

            await TryPreserveSidecarBeforeOverwriteAsync(existingSnapshot, isRecoveryOverwrite, cancellationToken)
                .ConfigureAwait(false);

            await _storage.WriteSnapshotAsync(_key, snapshot, cancellationToken).ConfigureAwait(false);
            return new DocumentSaveResult(DocumentSaveStatus.Saved, Fingerprint: snapshot.Fingerprint);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Failed to write versioned document '{DocumentKey}'.", _key);
            return new DocumentSaveResult(DocumentSaveStatus.WriteFailed, Error: ex);
        }
    }

    private async Task<(DocumentSaveResult? Conflict, StorageSnapshot? Retained)> CheckExpectedFingerprintWithSnapshotAsync(
        string expectedFingerprint,
        CancellationToken cancellationToken)
    {
        try
        {
            var retained = await _storage.ReadSnapshotAsync(_key, cancellationToken).ConfigureAwait(false);
            return StringComparer.Ordinal.Equals(expectedFingerprint, retained.Fingerprint)
                ? (null, retained)
                : (new DocumentSaveResult(DocumentSaveStatus.Conflict, Fingerprint: retained.Fingerprint), null);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return (new DocumentSaveResult(DocumentSaveStatus.Conflict), null);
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
    /// <param name="storage">底层全异步存储实现。</param>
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
            storage,
            key,
            serializeUtf8,
            parseUtf8,
            logger,
            deleteOverride,
            migrationGraph);
    }

    /// <summary>
    ///     基于 <see cref="IStorage" /> 与显式 <see cref="VersionedDocumentStoreOptions{T}" /> 创建 UTF-8 文档存储实例。
    /// </summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <param name="storage">底层全异步存储实现。</param>
    /// <param name="key">文档对应的存储键或路径。</param>
    /// <param name="options">文档存储配置选项。</param>
    /// <param name="serializeUtf8">将业务模型直接序列化为 UTF-8 字节序列的显式委托。</param>
    /// <param name="parseUtf8">直接解析 UTF-8 字节序列的显式委托。</param>
    /// <param name="logger">可选日志记录器。</param>
    /// <param name="deleteOverride">可选删除覆盖委托。</param>
    /// <returns>新的 <see cref="VersionedDocumentStore{T}" /> 实例。</returns>
    public static VersionedDocumentStore<T> CreateUtf8<T>(
        IStorage storage,
        string key,
        VersionedDocumentStoreOptions<T> options,
        Func<T, ReadOnlyMemory<byte>> serializeUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8,
        ILogger? logger = null,
        Func<string, CancellationToken, Task>? deleteOverride = null)
    {
        return new VersionedDocumentStore<T>(
            storage,
            key,
            options,
            serializeUtf8,
            parseUtf8,
            logger,
            deleteOverride);
    }
}
