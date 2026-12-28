// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Steam.Leaderboards;

/// <summary>
///     封装从指定 Steam 排行榜拉取榜单条目的查询参数。
/// </summary>
/// <param name="LeaderboardName">目标排行榜名称。</param>
/// <param name="Scope">查询范围（全球、当前玩家周围或好友榜）。</param>
/// <param name="RangeStart">起始名次或相对偏移（默认 1）。</param>
/// <param name="RangeEnd">结束名次或相对偏移（默认 10，须大于等于 <paramref name="RangeStart" />）。</param>
/// <param name="MaxDetailCount">每条记录最多拉取的整数详情数量（默认 0，上限 64）。</param>
public sealed record SteamLeaderboardQueryRequest(
    string LeaderboardName,
    SteamLeaderboardQueryScope Scope = SteamLeaderboardQueryScope.Global,
    int RangeStart = 1,
    int RangeEnd = 10,
    int MaxDetailCount = 0)
{
    /// <summary>校验查询参数合法性。</summary>
    /// <exception cref="InvalidOperationException">排行榜名称为空白、区间非法或详情上限越界时抛出。</exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(LeaderboardName))
        {
            throw new InvalidOperationException("LeaderboardName cannot be null or whitespace.");
        }

        if (RangeEnd < RangeStart)
        {
            throw new InvalidOperationException("RangeEnd must be greater than or equal to RangeStart.");
        }

        if (Scope == SteamLeaderboardQueryScope.Global && RangeStart < 1)
        {
            throw new InvalidOperationException("Global leaderboard RangeStart must be >= 1.");
        }

        if (MaxDetailCount < 0 || MaxDetailCount > SteamLeaderboardUploadRequest.MaxDetailCount)
        {
            throw new InvalidOperationException(
                $"MaxDetailCount must be within [0, {SteamLeaderboardUploadRequest.MaxDetailCount}].");
        }
    }
}
