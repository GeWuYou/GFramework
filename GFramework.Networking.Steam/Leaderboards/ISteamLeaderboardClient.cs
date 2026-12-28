// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using System.Threading.Tasks;

namespace GFramework.Networking.Steam.Leaderboards;

/// <summary>
///     引擎无关的 Steam 排行榜客户端契约：统一抽象分数上传与全球/周围/好友榜单查询，
///     便于在真实 Steamworks 运行时、本地回环模拟模式与纯内存单元测试之间无缝切换。
/// </summary>
public interface ISteamLeaderboardClient
{
    /// <summary>获取当前排行榜客户端后端是否可用。</summary>
    bool IsAvailable
    {
        get;
    }

    /// <summary>异步向指定 Steam 排行榜提交一条玩家成绩。</summary>
    /// <param name="request">上传请求参数。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>包含是否变更及前后排名的结构化上传结果。</returns>
    Task<SteamLeaderboardUploadResult> UploadScoreAsync(
        SteamLeaderboardUploadRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>异步从指定 Steam 排行榜查询榜单条目列表。</summary>
    /// <param name="request">查询请求参数。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>包含匹配条目与总榜人数的结构化查询结果。</returns>
    Task<SteamLeaderboardQueryResult> QueryEntriesAsync(
        SteamLeaderboardQueryRequest request,
        CancellationToken cancellationToken = default);
}
