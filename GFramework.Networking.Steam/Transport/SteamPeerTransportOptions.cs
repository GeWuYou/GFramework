// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Core.Abstractions.Localization;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     配置 <see cref="SteamPeerTransport{TEnvelope}" /> 的超时、MTU 自动升级阈值、并发上限与默认断连本地化消息键。
/// </summary>
public sealed class SteamPeerTransportOptions
{
    /// <summary>
    ///     获取或初始化客户端建连超时秒数（必须为有限正数，默认 12 秒，为首次 Valve SDR 中继路由协商预留窗口）。
    /// </summary>
    public double ConnectTimeoutSeconds { get; init; } = 12.0;

    /// <summary>
    ///     获取或初始化主机侧已接受但尚未完成握手的半开入站连接超时秒数（必须为有限正数，默认 15 秒；
    ///     超时后主机将驱逐该半开句柄并释放并发名额，避免永久占用 <c>MaxClients</c> 席位）。
    /// </summary>
    public double PendingHandshakeTimeoutSeconds { get; init; } = 15.0;

    /// <summary>
    ///     获取或初始化不可靠报文自动升级为可靠传输的字节阈值（必须大于等于 0，默认 1200 字节）。
    /// </summary>
    public int ReliableUpgradeThresholdBytes { get; init; } = NetworkingConstants.DefaultReliableUpgradeThresholdBytes;

    /// <summary>
    ///     获取或初始化主机模式允许配置的最大远程客户端上限（至少为 1，默认 32）。
    /// </summary>
    public int MaxSupportedClients { get; init; } = 32;

    /// <summary>
    ///     获取或初始化单次 <see cref="SteamPeerTransport{TEnvelope}.Poll" /> 最多排空并派发的入站报文数
    ///     （0 表示不限制，小于 0 时校验失败；默认 256）。
    /// </summary>
    public int MaxPacketsPerPoll { get; init; } = 256;

    /// <summary>
    ///     获取或初始化单个对等连接在超出 <see cref="MaxPacketsPerPoll" /> 预算后最多允许暂存的延迟入站报文数
    ///     （必须为正数，默认 512；超出上限时断开对应连接并上报诊断原因，防止恶意洪泛导致无界内存增长）。
    /// </summary>
    public int MaxDeferredInboundPacketsPerPeer { get; init; } = 512;

    /// <summary>
    ///     获取或初始化可选的底层 Valve SDR 单连接发送缓冲区字节上限（默认 <see langword="null" /> 表示保留 Steamworks 默认值；
    ///     为高吞吐权威状态快照同步可配置例如 <c>2 * 1024 * 1024</c>）。
    /// </summary>
    public int? SendBufferSizeBytes
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化可选的底层 Valve SDR 最小发送速率（字节/秒；默认 <see langword="null" /> 表示保留 Steamworks 默认值）。
    /// </summary>
    public int? SendRateMinBytesPerSecond
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化可选的底层 Valve SDR 最大发送速率（字节/秒；默认 <see langword="null" /> 表示保留 Steamworks 默认值）。
    /// </summary>
    public int? SendRateMaxBytesPerSecond
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化可选的底层 Valve SDR 建连握手初始超时（毫秒；默认 <see langword="null" /> 表示保留 Steamworks 默认值，
    ///     高 RTT 中继路由场景可按需放宽）。
    /// </summary>
    public int? TimeoutInitialMs
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化可选的底层 Valve SDR 已建立连接超时（毫秒；默认 <see langword="null" /> 表示保留 Steamworks 默认值，
    ///     高 RTT 或易抖动的跨区域对等会话可按需放宽以避免误判失联）。
    /// </summary>
    public int? TimeoutConnectedMs
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化用于记录诊断时间戳（最近心跳与最近收包时间）的可选时钟提供器；
    ///     默认 <see langword="null" /> 表示使用 <see cref="System.TimeProvider.System" />。
    /// </summary>
    public TimeProvider? TimeProvider
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化客户端建连失败时的默认结构化本地化说明。
    /// </summary>
    public LocalizedMessage ConnectFailedDetail
    {
        get; init;
    } =
        LocalizedMessage.Of("networking.steam.connect_failed");

    /// <summary>
    ///     获取或初始化客户端建连超时时的默认结构化本地化说明。
    /// </summary>
    public LocalizedMessage ConnectTimeoutDetail
    {
        get; init;
    } =
        LocalizedMessage.Of("networking.steam.connect_timeout");

    /// <summary>
    ///     获取或初始化客户端已连入后与主机断开时的默认结构化本地化说明。
    /// </summary>
    public LocalizedMessage HostDisconnectedDetail
    {
        get; init;
    } =
        LocalizedMessage.Of("networking.steam.host_disconnected");

    /// <summary>
    ///     获取或初始化主机检测到远程对等体断开时的默认结构化本地化说明。
    /// </summary>
    public LocalizedMessage PeerDisconnectedDetail
    {
        get; init;
    } =
        LocalizedMessage.Of("networking.steam.peer_disconnected");

    /// <summary>
    ///     校验传输配置项边界是否合法。
    /// </summary>
    /// <param name="options">待校验的配置实例。</param>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">任一配置值超出合法范围时抛出。</exception>
    internal static void Validate(SteamPeerTransportOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (!double.IsFinite(options.ConnectTimeoutSeconds) || options.ConnectTimeoutSeconds <= 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.ConnectTimeoutSeconds,
                "ConnectTimeoutSeconds must be finite and positive.");
        }

        if (!double.IsFinite(options.PendingHandshakeTimeoutSeconds) || options.PendingHandshakeTimeoutSeconds <= 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.PendingHandshakeTimeoutSeconds,
                "PendingHandshakeTimeoutSeconds must be finite and positive.");
        }

        if (options.ReliableUpgradeThresholdBytes < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.ReliableUpgradeThresholdBytes,
                "ReliableUpgradeThresholdBytes must be non-negative.");
        }

        if (options.MaxSupportedClients < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.MaxSupportedClients,
                "MaxSupportedClients must be at least 1.");
        }

        if (options.MaxPacketsPerPoll < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.MaxPacketsPerPoll,
                "MaxPacketsPerPoll must be non-negative.");
        }

        if (options.MaxDeferredInboundPacketsPerPeer < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.MaxDeferredInboundPacketsPerPeer,
                "MaxDeferredInboundPacketsPerPeer must be at least 1.");
        }

        ValidateSocketConfigOptions(options);
    }

    /// <summary>
    ///     将当前配置中的底层 SDR 套接字调优项投影为只读值对象。
    /// </summary>
    /// <returns>供 <see cref="ISteamSocketsBackend.ConfigureSocketOptions" /> 使用的套接字配置值对象。</returns>
    internal SteamSocketConfigOptions ToSocketConfigOptions()
    {
        return new SteamSocketConfigOptions(
            SendBufferSizeBytes,
            SendRateMinBytesPerSecond,
            SendRateMaxBytesPerSecond,
            TimeoutInitialMs,
            TimeoutConnectedMs);
    }

    private static void ValidateSocketConfigOptions(SteamPeerTransportOptions options)
    {
        if (options.SendBufferSizeBytes is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.SendBufferSizeBytes,
                "SendBufferSizeBytes must be positive when specified.");
        }

        if (options.SendRateMinBytesPerSecond is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.SendRateMinBytesPerSecond,
                "SendRateMinBytesPerSecond must be positive when specified.");
        }

        if (options.SendRateMaxBytesPerSecond is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.SendRateMaxBytesPerSecond,
                "SendRateMaxBytesPerSecond must be positive when specified.");
        }

        if (options.SendRateMinBytesPerSecond.HasValue &&
            options.SendRateMaxBytesPerSecond.HasValue &&
            options.SendRateMinBytesPerSecond.Value > options.SendRateMaxBytesPerSecond.Value)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.SendRateMinBytesPerSecond,
                "SendRateMinBytesPerSecond must be less than or equal to SendRateMaxBytesPerSecond.");
        }

        if (options.TimeoutInitialMs is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.TimeoutInitialMs,
                "TimeoutInitialMs must be positive when specified.");
        }

        if (options.TimeoutConnectedMs is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.TimeoutConnectedMs,
                "TimeoutConnectedMs must be positive when specified.");
        }
    }
}
