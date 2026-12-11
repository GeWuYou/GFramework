// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Abstractions.Authority;

/// <summary>
///     表示主机权威拒绝一次战后全员确认操作的原因分类。
/// </summary>
public enum PostMatchConfirmationRejectReason
{
    /// <summary>
    ///     操作已接受，无拒绝原因。
    /// </summary>
    None = 0,

    /// <summary>
    ///     发送方对等体未绑定至任何有效席位。
    /// </summary>
    UnauthorizedPeer = 1,

    /// <summary>
    ///     对局尚未开始。
    /// </summary>
    MatchNotStarted = 2,

    /// <summary>
    ///     请求携带的对局代数与当前权威代数不匹配。
    /// </summary>
    StaleGeneration = 3,

    /// <summary>
    ///     对局尚未结束，当前不可提交战后确认。
    /// </summary>
    MatchNotEnded = 4,

    /// <summary>
    ///     全部在线席位已完成确认，屏障不再接受状态变更。
    /// </summary>
    AlreadyCompleted = 5,
}
