// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Networking.Lan;

/// <summary>
///     客机嗅探到的活跃局域网房间记录。
/// </summary>
/// <typeparam name="TBeacon">由应用定义的房间信标载荷类型。</typeparam>
/// <param name="RoomKey">唯一标识该房间的去重键（默认基于来源 IP 或由调用方自定义）。</param>
/// <param name="HostIp">发送该信标的主机来源 IPv4 地址。</param>
/// <param name="Beacon">解码后的业务信标载荷。</param>
/// <param name="LastSeenSeconds">本地单调时钟记录的最后一次收到信标的秒数。</param>
public sealed record LanDiscoveredRoom<TBeacon>(
    string RoomKey,
    string HostIp,
    TBeacon Beacon,
    double LastSeenSeconds);
