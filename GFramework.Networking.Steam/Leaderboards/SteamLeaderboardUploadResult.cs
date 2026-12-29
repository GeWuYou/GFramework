// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Steam.Leaderboards;

/// <summary>
///     描述一次 Steam 排行榜成绩上传的结果。
/// </summary>
/// <param name="Success">操作是否成功完成。</param>
/// <param name="LeaderboardName">目标排行榜名称。</param>
/// <param name="Score">实际提交的分数。</param>
/// <param name="ScoreChanged">排行榜上的记录是否因本次提交发生变更。</param>
/// <param name="NewGlobalRank">提交后的最新 1-based 全球排名（失败时为 0）。</param>
/// <param name="PreviousGlobalRank">提交前的 1-based 全球排名（首次上榜或失败时为 0）。</param>
/// <param name="ErrorMessage">失败时的诊断错误说明；成功时为 <see langword="null" />。</param>
public sealed record SteamLeaderboardUploadResult(
    bool Success,
    string LeaderboardName,
    int Score,
    bool ScoreChanged,
    int NewGlobalRank,
    int PreviousGlobalRank,
    string? ErrorMessage = null);
