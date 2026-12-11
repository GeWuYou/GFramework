// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Abstractions.Authority;

/// <summary>
///     表示主机权威拒绝远程对等体认领离线席位的原因分类。
/// </summary>
public enum SeatReconnectRejectReason
{
    /// <summary>
    ///     认领成功，无拒绝原因。
    /// </summary>
    None = 0,

    /// <summary>
    ///     请求方的对等体标识无效（如小于等于主机保留标识）。
    /// </summary>
    InvalidPeer = 1,

    /// <summary>
    ///     未提供重连令牌。
    /// </summary>
    MissingToken = 2,

    /// <summary>
    ///     对局尚未开始，当前不接受断线重连认领。
    /// </summary>
    MatchNotStarted = 3,

    /// <summary>
    ///     对局已结束，不再允许重新接入。
    /// </summary>
    MatchAlreadyEnded = 4,

    /// <summary>
    ///     该对等体标识已绑定至某个席位。
    /// </summary>
    PeerAlreadyBound = 5,

    /// <summary>
    ///     令牌对应的席位当前仍处于在线占用状态。
    /// </summary>
    SeatAlreadyConnected = 6,

    /// <summary>
    ///     提供的重连令牌与任何席位均不匹配。
    /// </summary>
    InvalidToken = 7,
}
