// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Steam.Leaderboards;

/// <summary>
///     定义从 Steam 排行榜拉取榜单条目时的查询范围。
/// </summary>
public enum SteamLeaderboardQueryScope
{
    /// <summary>按全球绝对名次区间（1-based）查询。</summary>
    Global = 0,

    /// <summary>围绕当前登录玩家所在名次按相对偏移区间查询。</summary>
    GlobalAroundUser = 1,

    /// <summary>仅查询当前玩家及其 Steam 好友的榜单条目。</summary>
    Friends = 2,
}
