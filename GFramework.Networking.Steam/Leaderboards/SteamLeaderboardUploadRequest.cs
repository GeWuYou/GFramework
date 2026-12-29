// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Networking.Steam.Leaderboards;

/// <summary>
///     封装向指定 Steam 排行榜提交成绩的请求参数。
/// </summary>
/// <param name="LeaderboardName">Steamworks 后台配置的排行榜名称。</param>
/// <param name="Score">待提交的 32 位整数分数。</param>
/// <param name="UploadMethod">覆盖策略（默认保留最佳成绩）。</param>
/// <param name="Details">可选附加 32 位整数详情数组（Steamworks 上限为 64 个整数）。</param>
/// <param name="SortMethod">当排行榜不存在且允许自动创建时使用的排序方式（默认降序）。</param>
/// <param name="DisplayType">当排行榜不存在且允许自动创建时使用的展示格式（默认数值）。</param>
/// <param name="CreateIfMissing">排行榜尚未存在时是否自动调用 <c>FindOrCreateLeaderboard</c> 创建（默认 <see langword="false" />）。</param>
public sealed record SteamLeaderboardUploadRequest(
    string LeaderboardName,
    int Score,
    SteamLeaderboardUploadMethod UploadMethod = SteamLeaderboardUploadMethod.KeepBest,
    IReadOnlyList<int>? Details = null,
    SteamLeaderboardSortMethod SortMethod = SteamLeaderboardSortMethod.Descending,
    SteamLeaderboardDisplayType DisplayType = SteamLeaderboardDisplayType.Numeric,
    bool CreateIfMissing = false)
{
    /// <summary>Steamworks 单条成绩允许附加的最大 32 位整数详情数量。</summary>
    public const int MaxDetailCount = 64;

    /// <summary>校验请求参数合法性。</summary>
    /// <exception cref="InvalidOperationException">当排行榜名称为空白或附加详情超过 64 项时抛出。</exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(LeaderboardName))
        {
            throw new InvalidOperationException("LeaderboardName cannot be null or whitespace.");
        }

        if (Details is not null && Details.Count > MaxDetailCount)
        {
            throw new InvalidOperationException(
                $"Steam leaderboard details cannot exceed {MaxDetailCount} entries.");
        }
    }
}
