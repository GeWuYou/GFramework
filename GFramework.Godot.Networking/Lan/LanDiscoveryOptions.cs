// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Networking.Lan;

/// <summary>
///     配置 <see cref="GodotLanDiscovery{TBeacon}" /> 的广播端口、协议魔数、心跳与过期参数。
/// </summary>
public sealed class LanDiscoveryOptions
{
    /// <summary>
    ///     UDP 局域网发现端口，默认 <c>7789</c>。
    /// </summary>
    public int Port { get; set; } = 7789;

    /// <summary>
    ///     区分不同应用或协议版本的信标前缀标识，默认 <c>"GFRAMEWORK_LAN_V1"</c>。
    /// </summary>
    public string ProtocolMagic { get; set; } = "GFRAMEWORK_LAN_V1";

    /// <summary>
    ///     UDP 广播目标地址，默认 <c>"255.255.255.255"</c>。
    /// </summary>
    public string BroadcastAddress { get; set; } = "255.255.255.255";

    /// <summary>
    ///     主机广播信标的发送间隔（秒），默认 <c>1.5</c>。
    /// </summary>
    public double BroadcastIntervalSeconds { get; set; } = 1.5;

    /// <summary>
    ///     客机判定已发现房间超时的静默时长（秒），默认 <c>4.5</c>。
    /// </summary>
    public double RoomTimeoutSeconds { get; set; } = 4.5;

    /// <summary>
    ///     单次 <see cref="GodotLanDiscovery{TBeacon}.Poll" /> 最多处理的 UDP 数据包数，默认 <c>32</c>。
    /// </summary>
    public int MaxPacketsPerPoll { get; set; } = 32;

    /// <summary>
    ///     允许接收和发送的单包最大字节数，默认 <c>4096</c>。
    /// </summary>
    public int MaxPacketBytes { get; set; } = 4096;

    /// <summary>
    ///     客机同时跟踪的活跃局域网房间上限，防止伪造广播无限膨胀内存，默认 <c>64</c>。
    /// </summary>
    public int MaxDiscoveredRooms { get; set; } = 64;

    /// <summary>
    ///     是否显式禁用局域网套接字（例如在无头冒烟或隔离验收模式下设置为 <see langword="true" />）。
    /// </summary>
    public bool Disabled
    {
        get; set;
    }

    /// <summary>
    ///     校验配置合法性，非法时抛出 <see cref="InvalidOperationException" />。
    /// </summary>
    /// <exception cref="InvalidOperationException">任一端口、魔数、地址、间隔、超时或包上限配置非法时抛出。</exception>
    public void Validate()
    {
        if (Port is < 1 or > 65535)
        {
            throw new InvalidOperationException("Discovery port must be between 1 and 65535.");
        }

        if (string.IsNullOrWhiteSpace(ProtocolMagic))
        {
            throw new InvalidOperationException("ProtocolMagic cannot be null or whitespace.");
        }

        if (string.IsNullOrWhiteSpace(BroadcastAddress))
        {
            throw new InvalidOperationException("BroadcastAddress cannot be null or whitespace.");
        }

        if (!double.IsFinite(BroadcastIntervalSeconds) || BroadcastIntervalSeconds <= 0.0)
        {
            throw new InvalidOperationException("BroadcastIntervalSeconds must be positive.");
        }

        if (!double.IsFinite(RoomTimeoutSeconds) || RoomTimeoutSeconds <= 0.0)
        {
            throw new InvalidOperationException("RoomTimeoutSeconds must be positive.");
        }

        if (MaxPacketsPerPoll <= 0)
        {
            throw new InvalidOperationException("MaxPacketsPerPoll must be positive.");
        }

        if (MaxPacketBytes < 16)
        {
            throw new InvalidOperationException("MaxPacketBytes must be at least 16.");
        }

        if (MaxDiscoveredRooms <= 0)
        {
            throw new InvalidOperationException("MaxDiscoveredRooms must be positive.");
        }
    }
}
