// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Abstractions.Authority;

/// <summary>
///     表示权威房间席位名册中的单个席位快照。
/// </summary>
/// <param name="Seat">1 起始的权威席位编号（主机固定为 1）。</param>
/// <param name="IsConnected">该席位当前是否在线。</param>
/// <param name="IsHost">该席位是否为权威主机。</param>
/// <param name="PeerId">当前绑定的传输对等体标识；离线席位为 <see langword="null" />。</param>
public sealed record HostSeatRosterEntry(
    int Seat,
    bool IsConnected,
    bool IsHost,
    int? PeerId);
