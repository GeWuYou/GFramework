// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Networking.Steam.Leaderboards;

/// <summary>
///     描述一次 Steam 排行榜条目查询的结果。
/// </summary>
/// <param name="Success">查询是否成功完成。</param>
/// <param name="LeaderboardName">目标排行榜名称。</param>
/// <param name="Entries">命中的排行榜条目只读列表。</param>
/// <param name="TotalEntryCount">该排行榜当前总上榜人数。</param>
/// <param name="ErrorMessage">失败时的诊断错误说明；成功时为 <see langword="null" />。</param>
public sealed record SteamLeaderboardQueryResult(
    bool Success,
    string LeaderboardName,
    IReadOnlyList<SteamLeaderboardEntry> Entries,
    int TotalEntryCount,
    string? ErrorMessage = null)
{
    /// <summary>
    ///     获取或初始化查询失败时的结构化分类；查询成功时为 <see cref="SteamLeaderboardFailureKind.None" />。
    /// </summary>
    public SteamLeaderboardFailureKind FailureKind { get; init; } = SteamLeaderboardFailureKind.None;
}
