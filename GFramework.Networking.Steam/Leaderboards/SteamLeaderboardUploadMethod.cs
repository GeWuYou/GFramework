// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Steam.Leaderboards;

/// <summary>
///     定义向 Steam 排行榜提交分数时的覆盖策略。
/// </summary>
public enum SteamLeaderboardUploadMethod
{
    /// <summary>仅当新分数优于历史最佳记录时更新。</summary>
    KeepBest = 1,

    /// <summary>无论历史分数如何均强制覆盖为新分数。</summary>
    ForceUpdate = 2,
}
