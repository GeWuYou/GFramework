// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GFramework.Networking.Steam.Ugc;

/// <summary>
///     禁用或非 Steam 环境下使用的空操作 <see cref="ISteamUgcClient" /> 实现。
/// </summary>
public sealed class NullSteamUgcClient : ISteamUgcClient
{
    private const string UnavailableError = "Steam UGC service is unavailable.";

    private NullSteamUgcClient()
    {
    }

    /// <summary>获取全局共享的空 UGC 客户端单例。</summary>
    public static NullSteamUgcClient Instance { get; } = new();

    /// <inheritdoc />
    public bool IsAvailable => false;

    /// <inheritdoc />
    public IReadOnlyList<ulong> GetSubscribedItemIds(bool includeLocallyDisabled = false) => [];

    /// <inheritdoc />
    public SteamUgcItemState GetItemState(ulong publishedFileId) => SteamUgcItemState.None;

    /// <inheritdoc />
    public bool TryGetItemInstallInfo(ulong publishedFileId, out SteamUgcItemInstallInfo installInfo)
    {
        installInfo = default;
        return false;
    }

    /// <inheritdoc />
    public Task<SteamUgcQueryResult> QueryItemsAsync(
        IReadOnlyList<ulong> publishedFileIds,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new SteamUgcQueryResult(
            Success: false,
            [],
            SteamUgcFailureKind.Unavailable,
            UnavailableError));

    /// <inheritdoc />
    public Task<SteamUgcOperationResult> SubscribeItemAsync(
        ulong publishedFileId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(SteamUgcOperationResult.Failed(
            publishedFileId,
            SteamUgcFailureKind.Unavailable,
            UnavailableError));

    /// <inheritdoc />
    public Task<SteamUgcOperationResult> UnsubscribeItemAsync(
        ulong publishedFileId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(SteamUgcOperationResult.Failed(
            publishedFileId,
            SteamUgcFailureKind.Unavailable,
            UnavailableError));

    /// <inheritdoc />
    public Task<SteamUgcOperationResult> DownloadItemAsync(
        ulong publishedFileId,
        bool highPriority = true,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(SteamUgcOperationResult.Failed(
            publishedFileId,
            SteamUgcFailureKind.Unavailable,
            UnavailableError));

    /// <inheritdoc />
    public IReadOnlyList<string> ListContentFiles(ulong publishedFileId, string? relativeSubdirectory = null) => [];

    /// <inheritdoc />
    public SteamUgcContentReadResult ReadContentFile(ulong publishedFileId, string relativePath) =>
        new(
            Success: false,
            publishedFileId,
            relativePath ?? string.Empty,
            Content: null,
            SteamUgcFailureKind.Unavailable,
            UnavailableError);
}
