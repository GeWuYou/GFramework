// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Storage;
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
/// <remarks>
///     包装已配置的 <see cref="VersionedDocumentStore{T}" /> 实例初始化单文件守卫槽（接管其释放生命周期）。
/// </remarks>
/// <param name="store">底层版本化文档存储协调器。</param>
/// <exception cref="ArgumentNullException"><paramref name="store" /> 为 <see langword="null" /> 时抛出。</exception>
public sealed class GuardedDocumentSlot<T>(VersionedDocumentStore<T> store) : IGuardedDocumentSlot<T>
    where T : class
{
    private readonly VersionedDocumentStore<T> _store = store ?? throw new ArgumentNullException(nameof(store));
    private DocumentLoadResult<T>? _observed;

    /// <summary>
    ///     使用存储实例、文档键与显式文本序列化/解析委托初始化单文件守卫槽。
    /// </summary>
    /// <param name="storage">底层存储实现（必须同时实现 <c>IStorageBackup</c>）。</param>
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
    ///     使用 <see cref="IStorageBackup" /> 与零 UTF-16 中转的 UTF-8 <see cref="ReadOnlyMemory{T}" /> 编解码委托初始化单文件守卫槽。
    /// </summary>
    /// <param name="backup">底层无损快照存储实现。</param>
    /// <param name="key">文档存储键或路径。</param>
    /// <param name="serializeUtf8">UTF-8 字节序列化委托。</param>
    /// <param name="parseUtf8">UTF-8 字节解析委托。</param>
    /// <param name="logger">可选日志记录器。</param>
    /// <param name="deleteOverride">可选删除覆盖委托。</param>
    /// <param name="migrationGraph">可选版本迁移有向图。</param>
    public GuardedDocumentSlot(
        IStorageBackup backup,
        string key,
        Func<T, ReadOnlyMemory<byte>> serializeUtf8,
        Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8,
        ILogger? logger = null,
        Func<string, CancellationToken, Task>? deleteOverride = null,
        SaveMigrationGraph? migrationGraph = null)
        : this(new VersionedDocumentStore<T>(backup, key, serializeUtf8, parseUtf8, logger, deleteOverride, migrationGraph))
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

    /// <inheritdoc />
    public DocumentLoadStatus Status => _observed?.Status ?? DocumentLoadStatus.ReadFailed;

    /// <inheritdoc />
    public T? Value => _observed?.Value;

    /// <inheritdoc />
    public DocumentLoadResult<T>? Observed => _observed;

    /// <inheritdoc />
    public async Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken = default)
    {
        _observed = await _store.LoadAsync(cancellationToken).ConfigureAwait(false);
        return _observed;
    }

    /// <inheritdoc />
    public async Task<DocumentSaveResult> SaveAsync(
        T data,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (_observed is null || Status == DocumentLoadStatus.ReadFailed)
        {
            return new DocumentSaveResult(DocumentSaveStatus.WriteFailed);
        }

        if (!_observed.CanWriteWithoutConfirmation && !(confirmRecovery && _observed.RequiresRecoveryConfirmation))
        {
            return new DocumentSaveResult(DocumentSaveStatus.Conflict, Fingerprint: _observed.Fingerprint);
        }

        var result = await _store.SaveGuardedAsync(data, _observed, confirmRecovery, cancellationToken)
            .ConfigureAwait(false);
        if (result.Status == DocumentSaveStatus.Saved)
        {
            _observed = new DocumentLoadResult<T>(DocumentLoadStatus.Valid, data, result.Fingerprint);
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<DocumentDeleteResult> DeleteObservedAsync(
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default)
    {
        if (_observed is not { Fingerprint.Length: > 0 } ||
            !(_observed.IsValid || (confirmRecovery && _observed.RequiresRecoveryConfirmation)))
        {
            return new DocumentDeleteResult(Succeeded: false) { Conflict = true };
        }

        var result = await _store.DeleteGuardedAsync(_observed, cancellationToken).ConfigureAwait(false);
        if (result.Succeeded)
        {
            _observed = new DocumentLoadResult<T>(DocumentLoadStatus.Missing, default);
        }

        return result;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _store.Dispose();
    }
}
