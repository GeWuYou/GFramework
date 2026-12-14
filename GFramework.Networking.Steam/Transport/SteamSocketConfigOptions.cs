// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     封装传递给底层 Valve SDR 套接字后端的可选传输缓冲区与发送速率调优参数。
/// </summary>
/// <param name="SendBufferSizeBytes">可选的单个连接发送缓冲区字节上限（对应 <c>k_ESteamNetworkingConfig_SendBufferSize</c>）。</param>
/// <param name="SendRateMinBytesPerSecond">可选的最小发送速率（字节/秒，对应 <c>k_ESteamNetworkingConfig_SendRateMin</c>）。</param>
/// <param name="SendRateMaxBytesPerSecond">可选的最大发送速率（字节/秒，对应 <c>k_ESteamNetworkingConfig_SendRateMax</c>）。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct SteamSocketConfigOptions(
    int? SendBufferSizeBytes = null,
    int? SendRateMinBytesPerSecond = null,
    int? SendRateMaxBytesPerSecond = null)
{
    /// <summary>
    ///     获取当前配置是否至少启用了一项底层套接字调优参数。
    /// </summary>
    public bool HasAnyOption =>
        SendBufferSizeBytes.HasValue ||
        SendRateMinBytesPerSecond.HasValue ||
        SendRateMaxBytesPerSecond.HasValue;
}
