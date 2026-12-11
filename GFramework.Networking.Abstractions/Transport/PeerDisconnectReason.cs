// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     表示对等连接断开或建立失败的标准原因分类。
/// </summary>
public enum PeerDisconnectReason
{
    /// <summary>
    ///     未分类或底层未提供具体原因。
    /// </summary>
    Unknown = 0,

    /// <summary>
    ///     主机侧检测到某个远程对等体断开连接。
    /// </summary>
    PeerDisconnected = 1,

    /// <summary>
    ///     客户端在建立连接后与主机断开。
    /// </summary>
    HostDisconnected = 2,

    /// <summary>
    ///     客户端在握手或建连阶段失败。
    /// </summary>
    ConnectFailed = 3,

    /// <summary>
    ///     客户端在超时窗口内未能连上主机。
    /// </summary>
    ConnectTimeout = 4,

    /// <summary>
    ///     主机房间人数已达上限而拒绝新连接。
    /// </summary>
    RoomFull = 5,

    /// <summary>
    ///     本地主动关闭传输连接。
    /// </summary>
    ClosedLocally = 6,
}
