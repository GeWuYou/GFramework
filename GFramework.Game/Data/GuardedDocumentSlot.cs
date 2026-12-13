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
///     调用方保留底层 <see cref="IStorage" /> 的所有权，本类 <see cref="Dispose" /> 仅释放内部 <see cref="VersionedDocumentStore{T}" />。
/// </remarks>
/// <remarks>
///     使用存储实例、文档键与显式序列化/解析委托初始化单文件守卫槽。
/// </remarks>
/// <param name="storage">底层存储实现（必须同时实现 <c>IStorageBackup</c>）。</param>
/// <param name="key">文档存储键或路径。</param>
/// <param name="serialize">序列化委托。</param>
/// <param name="parse">解析与版本校验委托。</param>
/// <param name="logger">可选日志记录器。</param>
/// <param name="deleteOverride">可选删除覆盖委托。</param>
public sealed class GuardedDocumentSlot<T>(
    IStorage storage,
    string key,
    Func<T, string> serialize,
    Func<string, DocumentParseResult<T>> parse,
    ILogger? logger = null,
    Func<string, CancellationToken, Task>? deleteOverride = null) : IDisposable where T : class
{
    private readonly VersionedDocumentStore<T> _store = new(storage, key, serialize, parse, logger, deleteOverride);
    private DocumentLoadResult<T>? _observed;

    /// <summary>
    ///     获取最近一次观察到的文档加载状态；尚未调用 <see cref="LoadAsync" /> 前返回 <see cref="DocumentLoadStatus.ReadFailed" />。
    /// </summary>
    public DocumentLoadStatus Status => _observed?.Status ?? DocumentLoadStatus.ReadFailed;

    /// <summary>
    ///     获取最近一次有效加载或保存的文档实例；无效或缺失时为 <see langword="null" />。
    /// </summary>
    public T? Value => _observed?.Value;

    /// <summary>
    ///     获取最近一次完整观察到的加载结果（含状态、指纹与错误详情）。
    /// </summary>
    public DocumentLoadResult<T>? Observed => _observed;

    /// <summary>
    ///     异步读取并刷新当前观察状态与指纹。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>完整加载结果。</returns>
    public async Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken = default)
    {
        _observed = await _store.LoadAsync(cancellationToken).ConfigureAwait(false);
        return _observed;
    }

    /// <summary>
    ///     依据最近一次观察到的文档指纹执行受保护保存，成功后同步更新当前观察值与指纹。
    /// </summary>
    /// <param name="data">待写入的文档对象。</param>
    /// <param name="confirmRecovery">仅当调用方已明确确认覆盖损坏或不兼容旧档时设为 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>保存结果；若尚未成功读取则返回 <see cref="DocumentSaveStatus.WriteFailed" />，若未确认恢复则返回 <see cref="DocumentSaveStatus.Conflict" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="data" /> 为 <see langword="null" /> 时抛出。</exception>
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

    /// <summary>
    ///     在确认磁盘内容指纹与最近一次观察完全一致后删除文档，并将槽位重置为 <see cref="DocumentLoadStatus.Missing" />。
    /// </summary>
    /// <param name="confirmRecovery">仅当调用方已明确确认删除损坏或不兼容旧档时设为 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>删除结果；若当前并非有效已观察文档（或未确认恢复）或磁盘已被外部改动，则返回 <c>Conflict = true</c>。</returns>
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
