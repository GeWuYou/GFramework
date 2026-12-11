// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Core.Abstractions.Localization;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Godot.Networking.Enet;

/// <summary>
///     配置 <see cref="GodotEnetPeerTransport{TEnvelope}" /> 的超时、MTU 自动升级阈值、信道索引与默认断连本地化消息键。
/// </summary>
public sealed class GodotEnetTransportOptions
{
    /// <summary>
    ///     获取或初始化客户端建连超时秒数（必须为有限正数，默认 8 秒）。
    /// </summary>
    public double ConnectTimeoutSeconds { get; init; } = 8.0;

    /// <summary>
    ///     获取或初始化不可靠报文自动升级为可靠有序传输的字节阈值（必须大于等于 0，默认 1200 字节）。
    /// </summary>
    public int ReliableUpgradeThresholdBytes { get; init; } = NetworkingConstants.DefaultReliableUpgradeThresholdBytes;

    /// <summary>
    ///     获取或初始化底层 ENet 分配的信道总数（至少为 2，默认 2）。
    /// </summary>
    public int ChannelCount { get; init; } = 2;

    /// <summary>
    ///     获取或初始化可靠报文使用的 ENet 信道索引（默认 0）。
    /// </summary>
    public int ReliableChannel
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化不可靠有序报文使用的 ENet 信道索引（默认 1）。
    /// </summary>
    public int UnreliableChannel { get; init; } = 1;

    /// <summary>
    ///     获取或初始化主机模式允许配置的最大远程客户端上限（至少为 1，默认 32）。
    /// </summary>
    public int MaxSupportedClients { get; init; } = 32;

    /// <summary>
    ///     获取或初始化单次 <see cref="GodotEnetPeerTransport{TEnvelope}.Poll" /> 最多排空并派发的入站报文数
    ///     （0 表示不限制，小于 0 时校验失败；默认 0）。
    /// </summary>
    public int MaxPacketsPerPoll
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
        LocalizedMessage.Of("networking.enet.connect_failed");

    /// <summary>
    ///     获取或初始化客户端建连超时时的默认结构化本地化说明。
    /// </summary>
    public LocalizedMessage ConnectTimeoutDetail
    {
        get; init;
    } =
        LocalizedMessage.Of("networking.enet.connect_timeout");

    /// <summary>
    ///     获取或初始化客户端已连入后与主机断开时的默认结构化本地化说明。
    /// </summary>
    public LocalizedMessage HostDisconnectedDetail
    {
        get; init;
    } =
        LocalizedMessage.Of("networking.enet.host_disconnected");

    /// <summary>
    ///     获取或初始化主机检测到远程对等体断开时的默认结构化本地化说明。
    /// </summary>
    public LocalizedMessage PeerDisconnectedDetail
    {
        get; init;
    } =
        LocalizedMessage.Of("networking.enet.peer_disconnected");

    /// <summary>
    ///     校验传输配置项边界是否合法。
    /// </summary>
    /// <param name="options">待校验的配置实例。</param>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">任一配置值超出合法范围时抛出。</exception>
    internal static void Validate(GodotEnetTransportOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (!double.IsFinite(options.ConnectTimeoutSeconds) || options.ConnectTimeoutSeconds <= 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.ConnectTimeoutSeconds,
                "ConnectTimeoutSeconds must be finite and positive.");
        }

        if (options.ReliableUpgradeThresholdBytes < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.ReliableUpgradeThresholdBytes,
                "ReliableUpgradeThresholdBytes must be non-negative.");
        }

        if (options.ChannelCount < 2)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.ChannelCount,
                "ChannelCount must be at least 2.");
        }

        if (options.ReliableChannel < 0 || options.ReliableChannel >= options.ChannelCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.ReliableChannel,
                "ReliableChannel must be within [0, ChannelCount - 1].");
        }

        if (options.UnreliableChannel < 0 || options.UnreliableChannel >= options.ChannelCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.UnreliableChannel,
                "UnreliableChannel must be within [0, ChannelCount - 1].");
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
    }
}
