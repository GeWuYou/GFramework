// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Steam.Leaderboards;

/// <summary>
///     定义 Steam 排行榜按分数排序的方向。
/// </summary>
public enum SteamLeaderboardSortMethod
{
    /// <summary>升序排列（数值越小排名越前，适合竞速耗时榜）。</summary>
    Ascending = 1,

    /// <summary>降序排列（数值越大排名越前，适合积分/波次榜）。</summary>
    Descending = 2,
}
