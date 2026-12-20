// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     封装传递给底层 Valve SDR 套接字后端的可选传输缓冲区、发送速率与连接超时调优参数。
/// </summary>
/// <param name="SendBufferSizeBytes">可选的单个连接发送缓冲区字节上限（对应 <c>k_ESteamNetworkingConfig_SendBufferSize</c>）。</param>
/// <param name="SendRateMinBytesPerSecond">可选的最小发送速率（字节/秒，对应 <c>k_ESteamNetworkingConfig_SendRateMin</c>）。</param>
/// <param name="SendRateMaxBytesPerSecond">可选的最大发送速率（字节/秒，对应 <c>k_ESteamNetworkingConfig_SendRateMax</c>）。</param>
/// <param name="TimeoutInitialMs">可选的建连握手初始超时毫秒数（对应 <c>k_ESteamNetworkingConfig_TimeoutInitial</c>）。</param>
/// <param name="TimeoutConnectedMs">可选的已建立连接保活超时毫秒数（对应 <c>k_ESteamNetworkingConfig_TimeoutConnected</c>）。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct SteamSocketConfigOptions(
    int? SendBufferSizeBytes = null,
    int? SendRateMinBytesPerSecond = null,
    int? SendRateMaxBytesPerSecond = null,
    int? TimeoutInitialMs = null,
    int? TimeoutConnectedMs = null)
{
    /// <summary>
    ///     仅指定缓冲区与发送速率参数创建配置（保留既有三参数构造函数签名）。
    /// </summary>
    /// <param name="sendBufferSizeBytes">可选的单个连接发送缓冲区字节上限。</param>
    /// <param name="sendRateMinBytesPerSecond">可选的最小发送速率（字节/秒）。</param>
    /// <param name="sendRateMaxBytesPerSecond">可选的最大发送速率（字节/秒）。</param>
    public SteamSocketConfigOptions(
        int? sendBufferSizeBytes,
        int? sendRateMinBytesPerSecond,
        int? sendRateMaxBytesPerSecond)
        : this(
            sendBufferSizeBytes,
            sendRateMinBytesPerSecond,
            sendRateMaxBytesPerSecond,
            TimeoutInitialMs: null,
            TimeoutConnectedMs: null)
    {
    }

    /// <summary>
    ///     获取当前配置是否至少启用了一项底层套接字调优参数。
    /// </summary>
    public bool HasAnyOption =>
        SendBufferSizeBytes.HasValue ||
        SendRateMinBytesPerSecond.HasValue ||
        SendRateMaxBytesPerSecond.HasValue ||
        TimeoutInitialMs.HasValue ||
        TimeoutConnectedMs.HasValue;

    /// <summary>
    ///     解构缓冲区与发送速率三项配置（保留既有三元组解构签名与命名参数）。
    /// </summary>
    /// <param name="SendBufferSizeBytes">单个连接发送缓冲区字节上限。</param>
    /// <param name="SendRateMinBytesPerSecond">最小发送速率（字节/秒）。</param>
    /// <param name="SendRateMaxBytesPerSecond">最大发送速率（字节/秒）。</param>
    public void Deconstruct(
        out int? SendBufferSizeBytes,
        out int? SendRateMinBytesPerSecond,
        out int? SendRateMaxBytesPerSecond)
    {
        SendBufferSizeBytes = this.SendBufferSizeBytes;
        SendRateMinBytesPerSecond = this.SendRateMinBytesPerSecond;
        SendRateMaxBytesPerSecond = this.SendRateMaxBytesPerSecond;
    }
}
