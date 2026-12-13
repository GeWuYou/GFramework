// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     映射自 Steamworks <c>ESteamNetworkingConnectionState</c> 的标准化对等连接状态。
/// </summary>
public enum SteamConnectionState
{
    /// <summary>无活跃连接状态。</summary>
    None = 0,

    /// <summary>房主收到入站连接请求或客机正在发起出站握手。</summary>
    Connecting = 1,

    /// <summary>正在通过 Valve SDR 协商中继路由。</summary>
    FindingRoute = 2,

    /// <summary>连接已建立并可收发协议报文。</summary>
    Connected = 3,

    /// <summary>远端对等体已关闭连接。</summary>
    ClosedByPeer = 4,

    /// <summary>本地网络异常、超时或中继故障导致连接终止。</summary>
    ProblemDetectedLocally = 5,
}
