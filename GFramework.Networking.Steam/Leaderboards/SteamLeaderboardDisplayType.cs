// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Steam.Leaderboards;

/// <summary>
///     定义 Steam 排行榜在社区与客户端中的分数展示格式。
/// </summary>
public enum SteamLeaderboardDisplayType
{
    /// <summary>纯整数数值。</summary>
    Numeric = 1,

    /// <summary>以秒为单位的时间值。</summary>
    TimeSeconds = 2,

    /// <summary>以毫秒为单位的时间值。</summary>
    TimeMilliseconds = 3,
}
