// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     为 <see cref="PeerDisconnectReason" /> 提供可恢复性分类扩展方法，
///     协助上层断线重连策略区分瞬态网络故障与终态拒绝/替代语义。
/// </summary>
public static class PeerDisconnectReasonExtensions
{
    /// <summary>
    ///     判定指定断连原因是否属于可尝试自动重连恢复的瞬态断连。
    /// </summary>
    /// <param name="reason">待判定的对等体断连原因。</param>
    /// <returns>
    ///     当原因为 <see cref="PeerDisconnectReason.RoomFull" />、
    ///     <see cref="PeerDisconnectReason.SupersededByReconnect" />、
    ///     <see cref="PeerDisconnectReason.ClosedLocally" /> 或
    ///     <see cref="PeerDisconnectReason.AcceptFailed" /> 时返回 <see langword="false" />；
    ///     其余瞬态断连原因返回 <see langword="true" />。
    /// </returns>
    public static bool IsRecoverable(this PeerDisconnectReason reason)
    {
        return reason switch
        {
            PeerDisconnectReason.RoomFull => false,
            PeerDisconnectReason.SupersededByReconnect => false,
            PeerDisconnectReason.ClosedLocally => false,
            PeerDisconnectReason.AcceptFailed => false,
            _ => true,
        };
    }
}
