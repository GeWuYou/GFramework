// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Threading;
using System.Threading.Tasks;

namespace GFramework.Networking.Steam.Leaderboards;

/// <summary>
///     离线或禁用的 Steam 平台所使用的空操作排行榜客户端实现。
/// </summary>
public sealed class NullSteamLeaderboardClient : ISteamLeaderboardClient
{
    /// <summary>获取共享单例实例。</summary>
    public static NullSteamLeaderboardClient Instance { get; } = new();

    private NullSteamLeaderboardClient()
    {
    }

    /// <inheritdoc />
    public bool IsAvailable => false;

    /// <inheritdoc />
    public Task<SteamLeaderboardUploadResult> UploadScoreAsync(
        SteamLeaderboardUploadRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        request.Validate();
        return Task.FromResult(new SteamLeaderboardUploadResult(
            Success: false,
            LeaderboardName: request.LeaderboardName,
            Score: request.Score,
            ScoreChanged: false,
            NewGlobalRank: 0,
            PreviousGlobalRank: 0,
            ErrorMessage: "Steam leaderboard service is unavailable."));
    }

    /// <inheritdoc />
    public Task<SteamLeaderboardQueryResult> QueryEntriesAsync(
        SteamLeaderboardQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        request.Validate();
        return Task.FromResult(new SteamLeaderboardQueryResult(
            Success: false,
            LeaderboardName: request.LeaderboardName,
            Entries: [],
            TotalEntryCount: 0,
            ErrorMessage: "Steam leaderboard service is unavailable.")
        {
            FailureKind = SteamLeaderboardFailureKind.Unavailable,
        });
    }
}
