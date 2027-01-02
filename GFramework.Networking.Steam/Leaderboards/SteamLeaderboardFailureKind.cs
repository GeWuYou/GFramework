// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Steam.Leaderboards;

/// <summary>
///     表示 Steam 排行榜查询操作失败的结构化分类，便于上层区分目标榜单缺失与离线、网络 I/O、超时或取消故障。
/// </summary>
public enum SteamLeaderboardFailureKind
{
    /// <summary>
    ///     查询成功或无失败分类。
    /// </summary>
    None = 0,

    /// <summary>
    ///     Steam 平台未初始化、已关闭或排行榜服务当前不可用。
    /// </summary>
    Unavailable = 1,

    /// <summary>
    ///     指定名称的排行榜不存在或未能找到。
    /// </summary>
    NotFound = 2,

    /// <summary>
    ///     Steamworks 底层通信、I/O 失败或返回无效原生调用句柄。
    /// </summary>
    IoFailure = 3,

    /// <summary>
    ///     排行榜查询超过配置的操作超时窗口。
    /// </summary>
    Timeout = 4,

    /// <summary>
    ///     排行榜查询被调用方取消令牌或平台关闭取消。
    /// </summary>
    Cancelled = 5,

    /// <summary>
    ///     排行榜查询请求参数不合法。
    /// </summary>
    InvalidRequest = 6,

    /// <summary>
    ///     发生未归类的异常或未知失败。
    /// </summary>
    Unknown = 7,
}
