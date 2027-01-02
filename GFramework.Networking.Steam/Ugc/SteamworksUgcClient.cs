// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Networking.Steam.Lobby;
using Steamworks;

namespace GFramework.Networking.Steam.Ugc;

/// <summary>
///     生产环境 Steamworks Workshop / UGC 客户端实现（基于 <c>Steamworks.SteamUGC</c> 与 <c>CallResult&lt;T&gt;</c>），
///     通过 <see cref="SteamMainThreadDispatcher" /> 保证原生 Steamworks 调用的主线程亲和性，并在未初始化、无 Steam 运行时、
///     参数非法或超时时安全返回结构化失败或空结果。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Invokes native Steamworks SteamUGC APIs.")]
public sealed partial class SteamworksUgcClient : ISteamUgcClient
{
    private const uint InstallFolderBufferChars = 4096u;
    private const string UnavailableError = "Steam UGC service is unavailable.";

    private readonly Func<bool> _availabilityProbe;
    private readonly TimeSpan _operationTimeout;
    private readonly Action<string>? _log;
    private readonly SteamMainThreadDispatcher _mainThreadDispatcher;
    private readonly bool _ownsDispatcher;
    private readonly ConcurrentDictionary<IDisposable, byte> _activeCallbacks = new();
    private readonly Lock _shutdownSync = new();
    private CancellationTokenSource _shutdownCts = new();
    private int _shutdownCallCount;

    /// <summary>
    ///     创建生产环境 Steamworks UGC 客户端实例。
    /// </summary>
    /// <param name="availabilityProbe">检测底层 Steamworks 是否已初始化可用的回调。</param>
    /// <param name="operationTimeout">单次异步工坊操作超时时间（默认 15 秒）。</param>
    /// <param name="log">可选诊断日志输出回调。</param>
    /// <exception cref="ArgumentNullException"><paramref name="availabilityProbe" /> 为 <see langword="null" /> 时抛出。</exception>
    public SteamworksUgcClient(
        Func<bool> availabilityProbe,
        TimeSpan? operationTimeout = null,
        Action<string>? log = null)
        : this(availabilityProbe, operationTimeout, log, mainThreadDispatcher: null)
    {
    }

    /// <summary>
    ///     使用共享主线程调度器创建生产环境 Steamworks UGC 客户端实例。
    /// </summary>
    /// <param name="availabilityProbe">检测底层 Steamworks 是否已初始化可用的回调。</param>
    /// <param name="operationTimeout">单次异步工坊操作超时时间（默认 15 秒）。</param>
    /// <param name="log">可选诊断日志输出回调。</param>
    /// <param name="mainThreadDispatcher">与所属平台共享的 Steam 主线程调度器。</param>
    internal SteamworksUgcClient(
        Func<bool> availabilityProbe,
        TimeSpan? operationTimeout,
        Action<string>? log,
        SteamMainThreadDispatcher? mainThreadDispatcher)
    {
        _availabilityProbe = availabilityProbe ?? throw new ArgumentNullException(nameof(availabilityProbe));
        _operationTimeout = operationTimeout is { } t && t > TimeSpan.Zero ? t : TimeSpan.FromSeconds(15);
        _log = log;
        _ownsDispatcher = mainThreadDispatcher is null;
        _mainThreadDispatcher = mainThreadDispatcher ?? new SteamMainThreadDispatcher();
    }

    /// <inheritdoc />
    public bool IsAvailable => _availabilityProbe();

    /// <summary>获取已调用 <see cref="Shutdown" /> 的累计次数（供单元测试验证关闭清理契约）。</summary>
    internal int ShutdownCallCount => Volatile.Read(ref _shutdownCallCount);

    /// <summary>获取当前仍在追踪中的活跃异步回调句柄数量（供单元测试验证关闭清理契约）。</summary>
    internal int ActiveCallbackCount => _activeCallbacks.Count;

    /// <summary>在单元测试中追踪一个待释放的异步回调句柄。</summary>
    /// <param name="handle">待追踪的句柄对象。</param>
    internal void TrackCallbackForTesting(IDisposable handle)
    {
        ArgumentNullException.ThrowIfNull(handle);
        _activeCallbacks.TryAdd(handle, 0);
    }

    /// <summary>
    ///     在平台关闭阶段取消在途 UGC 异步等待并释放全部已追踪的原生回调句柄。
    /// </summary>
    internal void Shutdown()
    {
        Interlocked.Increment(ref _shutdownCallCount);
        CancellationTokenSource previousCts;
        lock (_shutdownSync)
        {
            previousCts = _shutdownCts;
            _shutdownCts = new CancellationTokenSource();
        }

        try
        {
            previousCts.Cancel();
        }
        finally
        {
            previousCts.Dispose();
        }

        _mainThreadDispatcher.InvokeOrEnqueue(() =>
        {
            foreach (var handle in _activeCallbacks.Keys.ToArray())
            {
                if (_activeCallbacks.TryRemove(handle, out _))
                {
                    handle.Dispose();
                }
            }
        });

        if (_ownsDispatcher)
        {
            _mainThreadDispatcher.Reset();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<ulong> GetSubscribedItemIds(bool includeLocallyDisabled = false)
    {
        if (!IsAvailable)
        {
            return [];
        }

        return ExecuteSyncSafely<IReadOnlyList<ulong>>(
            () => ReadSubscribedItemIdsNative(includeLocallyDisabled),
            fallback: [],
            operationLabel: nameof(GetSubscribedItemIds));
    }

    /// <inheritdoc />
    public SteamUgcItemState GetItemState(ulong publishedFileId)
    {
        if (!IsAvailable || publishedFileId == 0)
        {
            return SteamUgcItemState.None;
        }

        return ExecuteSyncSafely(
            () => (SteamUgcItemState)SteamUGC.GetItemState(new PublishedFileId_t(publishedFileId)),
            fallback: SteamUgcItemState.None,
            operationLabel: $"GetItemState({publishedFileId})");
    }

    /// <inheritdoc />
    public bool TryGetItemInstallInfo(ulong publishedFileId, out SteamUgcItemInstallInfo installInfo)
    {
        if (!IsAvailable || publishedFileId == 0)
        {
            installInfo = default;
            return false;
        }

        var (succeeded, resolved) = ExecuteSyncSafely(
            () => ReadInstallInfoNative(publishedFileId),
            fallback: (false, default(SteamUgcItemInstallInfo)),
            operationLabel: $"GetItemInstallInfo({publishedFileId})");
        installInfo = resolved;
        return succeeded;
    }

    /// <inheritdoc />
    public async Task<SteamUgcQueryResult> QueryItemsAsync(
        IReadOnlyList<ulong> publishedFileIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(publishedFileIds);

        if (!IsAvailable)
        {
            return new SteamUgcQueryResult(Success: false, [], SteamUgcFailureKind.Unavailable, UnavailableError);
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return new SteamUgcQueryResult(Success: false, [], SteamUgcFailureKind.Cancelled, "Steam UGC query was cancelled.");
        }

        if (!TryBuildPublishedFileIdArray(publishedFileIds, out var nativeIds))
        {
            return new SteamUgcQueryResult(
                Success: false,
                [],
                SteamUgcFailureKind.InvalidRequest,
                "PublishedFileIds must contain at least one non-zero Steam Workshop item ID.");
        }

        return await ExecuteQueryItemsCoreAsync(nativeIds, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<SteamUgcOperationResult> SubscribeItemAsync(
        ulong publishedFileId,
        CancellationToken cancellationToken = default)
    {
        if (!IsAvailable)
        {
            return Task.FromResult(SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.Unavailable, UnavailableError));
        }

        if (publishedFileId == 0)
        {
            return Task.FromResult(SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.InvalidRequest, "PublishedFileId must be non-zero."));
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.Cancelled, "Steam UGC subscribe was cancelled."));
        }

        return ExecuteSubscriptionCallAsync<RemoteStorageSubscribePublishedFileResult_t>(
            publishedFileId,
            () => SteamUGC.SubscribeItem(new PublishedFileId_t(publishedFileId)),
            static payload => payload.m_eResult,
            operationLabel: "SubscribeItem",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<SteamUgcOperationResult> UnsubscribeItemAsync(
        ulong publishedFileId,
        CancellationToken cancellationToken = default)
    {
        if (!IsAvailable)
        {
            return Task.FromResult(SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.Unavailable, UnavailableError));
        }

        if (publishedFileId == 0)
        {
            return Task.FromResult(SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.InvalidRequest, "PublishedFileId must be non-zero."));
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.Cancelled, "Steam UGC unsubscribe was cancelled."));
        }

        return ExecuteSubscriptionCallAsync<RemoteStorageUnsubscribePublishedFileResult_t>(
            publishedFileId,
            () => SteamUGC.UnsubscribeItem(new PublishedFileId_t(publishedFileId)),
            static payload => payload.m_eResult,
            operationLabel: "UnsubscribeItem",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<SteamUgcOperationResult> DownloadItemAsync(
        ulong publishedFileId,
        bool highPriority = true,
        CancellationToken cancellationToken = default)
    {
        if (!IsAvailable)
        {
            return Task.FromResult(SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.Unavailable, UnavailableError));
        }

        if (publishedFileId == 0)
        {
            return Task.FromResult(SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.InvalidRequest, "PublishedFileId must be non-zero."));
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.Cancelled, "Steam UGC download was cancelled."));
        }

        return ExecuteDownloadItemCoreAsync(publishedFileId, highPriority, cancellationToken);
    }

    /// <inheritdoc />
    public IReadOnlyList<string> ListContentFiles(ulong publishedFileId, string? relativeSubdirectory = null)
    {
        if (!TryGetItemInstallInfo(publishedFileId, out var installInfo) || !installInfo.IsInstalled)
        {
            return [];
        }

        return SteamUgcPathValidator.ListContainedFiles(installInfo.InstallDirectory, relativeSubdirectory);
    }

    /// <inheritdoc />
    public SteamUgcContentReadResult ReadContentFile(ulong publishedFileId, string relativePath)
    {
        if (!IsAvailable)
        {
            return new SteamUgcContentReadResult(
                Success: false,
                publishedFileId,
                relativePath ?? string.Empty,
                Content: null,
                SteamUgcFailureKind.Unavailable,
                UnavailableError);
        }

        if (publishedFileId == 0)
        {
            return new SteamUgcContentReadResult(
                Success: false,
                publishedFileId,
                relativePath ?? string.Empty,
                Content: null,
                SteamUgcFailureKind.InvalidRequest,
                "PublishedFileId must be non-zero.");
        }

        if (!TryGetItemInstallInfo(publishedFileId, out var installInfo) || !installInfo.IsInstalled)
        {
            return new SteamUgcContentReadResult(
                Success: false,
                publishedFileId,
                relativePath ?? string.Empty,
                Content: null,
                SteamUgcFailureKind.NotInstalled,
                "Steam UGC item is not installed locally.");
        }

        return SteamUgcPathValidator.ReadContainedFile(publishedFileId, installInfo.InstallDirectory, relativePath);
    }
}
