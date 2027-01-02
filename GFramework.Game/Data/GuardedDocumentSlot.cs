// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using Microsoft.Extensions.Logging;

namespace GFramework.Game.Data;

/// <summary>
///     面向单文件版本化文档的有状态守卫槽：在 <see cref="VersionedDocumentStore{T}" /> 之上追踪最近一次观察到的
///     <see cref="DocumentLoadResult{T}" /> 指纹，统一串联安全读取、指纹守卫写入与指纹守卫删除。
/// </summary>
/// <typeparam name="T">文档业务模型类型。</typeparam>
/// <remarks>
///     适用于在宿主线程串行管理单个进度或断点文档的场景；保存或删除成功后自动刷新当前观察指纹，
///     拒绝覆写未成功加载、未确认恢复或已被外部并发修改的文档。
///     调用方保留底层存储的所有权，本类 <see cref="Dispose" /> 仅释放内部 <see cref="VersionedDocumentStore{T}" />。
/// </remarks>
/// <param name="store">底层版本化文档存储协调器。</param>
/// <exception cref="ArgumentNullException"><paramref name="store" /> 为 <see langword="null" /> 时抛出。</exception>
public sealed partial class GuardedDocumentSlot<T>(VersionedDocumentStore<T> store) : IGuardedDocumentSlot<T>, IAsyncDisposable
    where T : class
{
    private readonly VersionedDocumentStore<T> _store = store ?? throw new ArgumentNullException(nameof(store));
    private readonly Lock _observedSync = new();
    private DocumentLoadResult<T>? _observed;
    private long _observedGeneration;

    /// <summary>
    ///     使用存储实例、文档键与显式文本序列化/解析委托初始化单文件守卫槽。
    /// </summary>
    /// <param name="storage">底层全异步存储实现。</param>
    /// <param name="key">文档存储键或路径。</param>
    /// <param name="serialize">序列化委托。</param>
    /// <param name="parse">解析与版本校验委托。</param>
    /// <param name="logger">可选日志记录器。</param>
    /// <param name="deleteOverride">可选删除覆盖委托。</param>
    public GuardedDocumentSlot(
        IStorage storage,
        string key,
        Func<T, string> serialize,
        Func<string, DocumentParseResult<T>> parse,
        ILogger? logger = null,
        Func<string, CancellationToken, Task>? deleteOverride = null)
        : this(new VersionedDocumentStore<T>(storage, key, serialize, parse, logger, deleteOverride))
    {
    }

    /// <summary>
    ///     使用 <see cref="IStorage" /> 与零 UTF-16 中转的 UTF-8 <see cref="ReadOnlyMemory{T}" /> 编解码委托初始化单文件守卫槽。
    /// </summary>
    /// <param name="storage">底层全异步存储实现。</param>
    /// <param name="key">文档存储键或路径。</param>
    /// <param name="serializeUtf8">UTF-8 字节序列化委托。</param>
    /// <param name="parseUtf8">UTF-8 字节解析委托。</param>
    /// <param name="logger">可选日志记录器。</param>
    /// <param name="deleteOverride">可选删除覆盖委托。</param>
    /// <param name="migrationGraph">可选版本迁移有向图。</param>
    public GuardedDocumentSlot(
        IStorage storage,
        string key,
        Func<T, ReadOnlyMemory<byte>> serializeUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8,
        ILogger? logger = null,
        Func<string, CancellationToken, Task>? deleteOverride = null,
        SaveMigrationGraph? migrationGraph = null)
        : this(new VersionedDocumentStore<T>(storage, key, serializeUtf8, parseUtf8, logger, deleteOverride, migrationGraph))
    {
    }

    /// <summary>
    ///     获取或设置是否在后台线程池执行序列化委托（透传至底层 <see cref="VersionedDocumentStore{T}.OffloadSerialization" />）。
    /// </summary>
    public bool OffloadSerialization
    {
        get => _store.OffloadSerialization;
        set => _store.OffloadSerialization = value;
    }

    /// <summary>
    ///     获取或设置可选的版本迁移有向图（透传至底层 <see cref="VersionedDocumentStore{T}.MigrationGraph" />）。
    /// </summary>
    public SaveMigrationGraph? MigrationGraph
    {
        get => _store.MigrationGraph;
        set => _store.MigrationGraph = value;
    }

    /// <summary>
    ///     获取或设置配合 <see cref="MigrationGraph" /> 使用的目标架构版本号。
    /// </summary>
    public int? TargetVersion
    {
        get => _store.TargetVersion;
        set => _store.TargetVersion = value;
    }

    /// <summary>
    ///     获取或设置是否允许自动执行包含有损步骤（<see cref="SaveMigrationStep.IsLossy" />）或降级步骤的迁移路径（默认 <see langword="false" />）。
    /// </summary>
    public bool AllowLossyAutoMigration
    {
        get => _store.AllowLossyAutoMigration;
        set => _store.AllowLossyAutoMigration = value;
    }

    /// <summary>
    ///     获取或设置读取 JSON 文档版本号时优先检查的根属性名。
    /// </summary>
    public string VersionPropertyName
    {
        get => _store.VersionPropertyName;
        set => _store.VersionPropertyName = value;
    }

    /// <summary>
    ///     获取或设置可选的兼容读取版本判定谓词（透传至底层 <see cref="VersionedDocumentStore{T}.IsCompatibleReadVersion" />）。
    /// </summary>
    public Func<int, bool>? IsCompatibleReadVersion
    {
        get => _store.IsCompatibleReadVersion;
        set => _store.IsCompatibleReadVersion = value;
    }

    /// <summary>
    ///     获取或设置可选的反序列化后增量迁移钩子（透传至底层 <see cref="VersionedDocumentStore{T}.PostDeserializeMigrate" />）。
    /// </summary>
    public Func<T, int, T>? PostDeserializeMigrate
    {
        get => _store.PostDeserializeMigrate;
        set => _store.PostDeserializeMigrate = value;
    }

    /// <summary>
    ///     获取或设置是否在加载遇到损坏或不兼容字节时保留原始字节至损坏侧车文件（透传至底层 <see cref="VersionedDocumentStore{T}.PreserveCorruptSnapshot" />）。
    /// </summary>
    public bool PreserveCorruptSnapshot
    {
        get => _store.PreserveCorruptSnapshot;
        set => _store.PreserveCorruptSnapshot = value;
    }

    /// <summary>
    ///     获取或设置是否在常规覆写前将上一份已知内容保留至备份侧车文件（透传至底层 <see cref="VersionedDocumentStore{T}.PreserveBackupSnapshot" />）。
    /// </summary>
    public bool PreserveBackupSnapshot
    {
        get => _store.PreserveBackupSnapshot;
        set => _store.PreserveBackupSnapshot = value;
    }

    /// <summary>
    ///     获取或设置损坏/被拒字节侧车后缀（默认 <c>".corrupt"</c>）。
    /// </summary>
    public string CorruptSidecarSuffix
    {
        get => _store.CorruptSidecarSuffix;
        set => _store.CorruptSidecarSuffix = value;
    }

    /// <summary>
    ///     获取或设置覆写前备份侧车后缀（默认 <c>".bak"</c>）。
    /// </summary>
    public string BackupSidecarSuffix
    {
        get => _store.BackupSidecarSuffix;
        set => _store.BackupSidecarSuffix = value;
    }

    /// <summary>
    ///     获取当前槽位对应的损坏/被拒字节侧车存储键。
    /// </summary>
    public string CorruptSidecarKey => _store.CorruptSidecarKey;

    /// <summary>
    ///     获取当前槽位对应的备份侧车存储键。
    /// </summary>
    public string BackupSidecarKey => _store.BackupSidecarKey;

    /// <inheritdoc />
    public DocumentLoadStatus Status => GetObservedSnapshot()?.Status ?? DocumentLoadStatus.ReadFailed;

    /// <inheritdoc />
    public T? Value => GetObservedSnapshot()?.Value;

    /// <inheritdoc />
    public DocumentLoadResult<T>? Observed => GetObservedSnapshot();

    /// <inheritdoc />
    public async Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken = default)
    {
        var loaded = await _store.LoadAsync(cancellationToken).ConfigureAwait(false);
        SetObservedSnapshot(loaded);
        return loaded;
    }

    /// <summary>
    ///     异步读取并解析当前槽位对应的备份侧车文档（不修改当前主文档观察指纹）。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>备份侧车文档的完整加载结果。</returns>
    public Task<DocumentLoadResult<T>> LoadBackupAsync(CancellationToken cancellationToken = default)
    {
        return _store.LoadBackupAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<DocumentSaveResult> SaveAsync(
        T data,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        var observed = GetObservedSnapshot();
        if (!CanWriteDocument(data))
        {
            return new DocumentSaveResult(
                DocumentSaveStatus.WriteFailed,
                Fingerprint: observed?.Fingerprint,
                Error: new InvalidOperationException("Save operation was rejected by CanWritePredicate."));
        }

        if (observed is null || observed.Status == DocumentLoadStatus.ReadFailed)
        {
            return new DocumentSaveResult(DocumentSaveStatus.WriteFailed);
        }

        if (!observed.CanWriteWithoutConfirmation && !(confirmRecovery && observed.RequiresRecoveryConfirmation))
        {
            return new DocumentSaveResult(DocumentSaveStatus.Conflict, Fingerprint: observed.Fingerprint);
        }

        var result = await _store.SaveGuardedAsync(data, observed, confirmRecovery, cancellationToken)
            .ConfigureAwait(false);
        if (result.Status == DocumentSaveStatus.Saved)
        {
            SetObservedSnapshot(new DocumentLoadResult<T>(DocumentLoadStatus.Valid, data, result.Fingerprint));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<DocumentDeleteResult> DeleteObservedAsync(
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        var observed = GetObservedSnapshot();
        if (observed is not { Fingerprint.Length: > 0 } ||
            !(observed.IsValid || (confirmRecovery && observed.RequiresRecoveryConfirmation)))
        {
            return new DocumentDeleteResult(Succeeded: false) { Conflict = true };
        }

        var result = await _store.DeleteGuardedAsync(observed, cancellationToken).ConfigureAwait(false);
        if (result.Succeeded)
        {
            SetObservedSnapshot(new DocumentLoadResult<T>(DocumentLoadStatus.Missing, default));
        }

        return result;
    }

    private DocumentLoadResult<T>? GetObservedSnapshot()
    {
        lock (_observedSync)
        {
            return _observed;
        }
    }

    private (DocumentLoadResult<T>? Observed, long Generation) CaptureObservedState()
    {
        lock (_observedSync)
        {
            return (_observed, _observedGeneration);
        }
    }

    private void SetObservedSnapshot(DocumentLoadResult<T> observed)
    {
        lock (_observedSync)
        {
            _observed = observed;
            _observedGeneration++;
        }
    }

    private bool TryCommitObservedIfUnchanged(
        DocumentLoadResult<T> expectedObserved,
        long expectedGeneration,
        DocumentLoadResult<T> nextObserved)
    {
        lock (_observedSync)
        {
            if (_observedGeneration != expectedGeneration || !ReferenceEquals(_observed, expectedObserved))
            {
                return false;
            }

            _observed = nextObserved;
            _observedGeneration++;
            return true;
        }
    }

    private bool IsObservedUnchanged(
        DocumentLoadResult<T> expectedObserved,
        long expectedGeneration,
        out DocumentLoadResult<T>? currentObserved)
    {
        lock (_observedSync)
        {
            currentObserved = _observed;
            return _observedGeneration == expectedGeneration && ReferenceEquals(_observed, expectedObserved);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        DisposeCoalescingSync();
        _store.Dispose();
    }
}
