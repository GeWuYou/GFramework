// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.InteropServices;

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     封装单个对等连接或整个传输实例的纯托管实时诊断快照，用于在游戏循环与监控界面中观测延迟、抖动、丢包、发送队列积压与心跳活跃度。
/// </summary>
/// <param name="PeerId">
///     目标对等体标识；客户端到主机连接为 <see cref="NetworkingConstants.HostPeerId" />，主机侧远端客机为对应对等体标识，
///     传输级汇总快照或尚未连接时为 <c>0</c>。
/// </param>
/// <param name="ConnectionState">当前观察到的传输连接状态。</param>
/// <param name="RoundTripTimeMs">测得的往返延迟（毫秒）；底层未提供或尚无样本时为 <see langword="null" />。</param>
/// <param name="JitterMs">估算的往返延迟抖动（毫秒）；尚无足够样本或不可用时为 <see langword="null" />。</param>
/// <param name="PacketLossRatio">估算的丢包率，范围 <c>[0.0, 1.0]</c>；不可用时为 <see langword="null" />。</param>
/// <param name="SendQueueDepth">当前排队等待发送的出站报文数量（非负；底层仅报告待发字节时为 <c>0</c>）。</param>
/// <param name="PendingSendBytes">当前排队等待发送或等待确认的出站字节数（非负）。</param>
/// <param name="OutBytesPerSecond">当前出站吞吐速率（字节/秒，非负）。</param>
/// <param name="InBytesPerSecond">当前入站吞吐速率（字节/秒，非负）。</param>
/// <param name="LastHeartbeatUtc">最近一次观察到心跳或状态保活的 UTC 时间；尚未记录时为 <see langword="null" />。</param>
/// <param name="LastPacketReceivedUtc">最近一次收到入站报文的 UTC 时间；尚未收包时为 <see langword="null" />。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct PeerTransportDiagnosticsSnapshot(
    int PeerId,
    PeerConnectionState ConnectionState,
    double? RoundTripTimeMs = null,
    double? JitterMs = null,
    double? PacketLossRatio = null,
    int SendQueueDepth = 0,
    long PendingSendBytes = 0,
    double OutBytesPerSecond = 0.0,
    double InBytesPerSecond = 0.0,
    DateTimeOffset? LastHeartbeatUtc = null,
    DateTimeOffset? LastPacketReceivedUtc = null);
