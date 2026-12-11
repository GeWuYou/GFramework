// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     定义联机传输与主机席位权威共享的基础常量。
/// </summary>
public static class NetworkingConstants
{
    /// <summary>
    ///     权威主机保留的本地对等体标识。
    /// </summary>
    public const int HostPeerId = 1;

    /// <summary>
    ///     权威主机固定的 1 起始席位编号。
    /// </summary>
    public const int HostSeat = 1;

    /// <summary>
    ///     在主机侧发送时表示广播给全部已连接远程对等体的目标标识。
    /// </summary>
    public const int BroadcastPeerId = 0;

    /// <summary>
    ///     单条协议报文允许的默认最大字节数（256 KiB）。
    /// </summary>
    public const int DefaultMaxPayloadBytes = 256 * 1024;

    /// <summary>
    ///     不可靠报文自动升级为可靠传输的默认字节阈值，用于规避典型 UDP MTU 分片与丢包风险。
    /// </summary>
    public const int DefaultReliableUpgradeThresholdBytes = 1200;
}
