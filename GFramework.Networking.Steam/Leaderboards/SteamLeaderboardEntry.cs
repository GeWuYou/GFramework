// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Networking.Steam.Leaderboards;

/// <summary>
///     表示 Steam 排行榜中的单条玩家成绩记录。
/// </summary>
/// <param name="SteamId">玩家 64 位 SteamID。</param>
/// <param name="PersonaName">玩家 Steam 昵称（解析失败或离线时可能为空字符串）。</param>
/// <param name="GlobalRank">1-based 全球名次。</param>
/// <param name="Score">上榜分数。</param>
/// <param name="Details">随成绩附加的 32 位整数字段详情列表（最多 64 项）。</param>
public sealed record SteamLeaderboardEntry(
    ulong SteamId,
    string PersonaName,
    int GlobalRank,
    int Score,
    IReadOnlyList<int> Details);
