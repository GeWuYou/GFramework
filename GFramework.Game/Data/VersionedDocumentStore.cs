// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Game.Data;

/// <summary>
///     面向单文件版本化文档（如战役进度、指挥官档案、局内断点存档）的轻量原子存储协调器。
/// </summary>
/// <typeparam name="T">文档业务模型类型。</typeparam>
/// <remarks>
///     该类型在调用方提供的 <see cref="IStorage" />（必须同时实现 <see cref="IStorageBackup" />）之上，
///     使用显式序列化/解析委托（天然支持 <c>System.Text.Json</c> 源生成且零反射），统一封装状态区分、
///     进程内按键串行化以及基于 SHA-256 指纹的乐观锁确认覆写。
///     所有共享同一 <see cref="IStorage" /> 实例与相同键的 <see cref="VersionedDocumentStore{T}" /> 会自动共享同一把按键串行闸门，
///     且序列化在加锁与指纹校验前完成，避免序列化期间或同进程多实例并发写导致的覆盖丢失；跨进程协调仍由外层或操作系统文件锁负责。
///     调用方保留底层 <see cref="IStorage" /> 的所有权；<see cref="Dispose" /> 仅关闭当前协调器实例的访问权限。
/// </remarks>
public sealed class VersionedDocumentStore<T> : IDisposable
{
    private readonly IStorage _storage;
    private readonly IStorageBackup _backup;
    private readonly string _key;
    private readonly Func<T, string> _serialize;
    private readonly Func<string, DocumentParseResult<T>> _parse;
    private readonly ILogger _logger;
    private readonly Func<string, CancellationToken, Task>? _deleteOverride;
    private readonly SemaphoreSlim _gate;
    private bool _disposed;

    /// <summary>
    ///     初始化单文件版本化文档存储。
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
    {
        ArgumentNullException.ThrowIfNull(storage);
        if (storage is not IStorageBackup backup)
        {
            throw new ArgumentException("Storage must implement IStorageBackup to support versioned document snapshots.", nameof(storage));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(serialize);
        ArgumentNullException.ThrowIfNull(parse);

        _storage = storage;
        _backup = backup;
        _key = key;
        _serialize = serialize;
        _parse = parse;
        _logger = logger ?? NullLogger<VersionedDocumentStore<T>>.Instance;
        _deleteOverride = deleteOverride;
        _gate = VersionedDocumentStoreLocks.GetGate(storage, key);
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
        var serialized = OffloadSerialization
            ? await Task.Run(() => _serialize(value), cancellationToken).ConfigureAwait(false)
            : _serialize(value);
        var snapshot = new StorageSnapshot(Encoding.UTF8.GetBytes(serialized));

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
            var deleteTask = _deleteOverride is not null
                ? _deleteOverride(_key, cancellationToken)
                : _storage.DeleteAsync(_key);
            await deleteTask.ConfigureAwait(false);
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

            var deleteTask = _deleteOverride is not null
                ? _deleteOverride(_key, cancellationToken)
                : _storage.DeleteAsync(_key);
            await deleteTask.ConfigureAwait(false);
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
        // 共享按键信号量由所有指向同一 (IStorage, key) 的协调器复用且不分配内核句柄，此处仅关闭当前实例访问。
        _disposed = true;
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

        var raw = snapshot.ReadText();
        if (string.IsNullOrWhiteSpace(raw))
        {
            return new DocumentLoadResult<T>(
                DocumentLoadStatus.Corrupt,
                default,
                Fingerprint: snapshot.Fingerprint,
                Message: "Document content is empty.");
        }

        return ParseSnapshotText(raw, snapshot.Fingerprint);
    }

    private DocumentLoadResult<T> ParseSnapshotText(string raw, string fingerprint)
    {
        DocumentParseResult<T> parsed;
        try
        {
            parsed = _parse(raw)
                     ?? throw new InvalidOperationException("Document parser returned null.");
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException
                                   or InvalidDataException
                                   or FormatException)
        {
            return new DocumentLoadResult<T>(
                DocumentLoadStatus.Corrupt,
                default,
                Fingerprint: fingerprint,
                Message: ex.Message,
                Error: ex);
        }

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
                if (TryGetExclusiveSnapshotStorage(_storage, out var exclusive))
                {
                    var created = await exclusive.TryCreateSnapshotAsync(_key, snapshot, cancellationToken)
                        .ConfigureAwait(false);
                    return created
                        ? new DocumentSaveResult(DocumentSaveStatus.Saved, Fingerprint: snapshot.Fingerprint)
                        : new DocumentSaveResult(DocumentSaveStatus.Conflict);
                }

                if (await _storage.ExistsAsync(_key).ConfigureAwait(false))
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

    private static bool TryGetExclusiveSnapshotStorage(
        IStorage storage,
        out IExclusiveSnapshotStorage exclusive)
    {
        if (storage is ScopedStorage scoped && !scoped.SupportsExclusiveSnapshot)
        {
            exclusive = null!;
            return false;
        }

        if (storage is IExclusiveSnapshotStorage candidate)
        {
            exclusive = candidate;
            return true;
        }

        exclusive = null!;
        return false;
    }
}
