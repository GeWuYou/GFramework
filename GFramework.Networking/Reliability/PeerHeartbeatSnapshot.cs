// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.InteropServices;

namespace GFramework.Networking.Reliability;

/// <summary>
///     封装 <see cref="PeerHeartbeatMonitor" /> 当前的健康状态、心跳序号、RTT/抖动样本与最近通信时间快照。
/// </summary>
/// <param name="Status">当前心跳健康状态。</param>
/// <param name="LastSentSequence">最近一次发出的心跳序号；尚未发出时为 <c>0</c>。</param>
/// <param name="LastAcknowledgedSequence">最近一次确认的心跳序号；尚未确认时为 <c>0</c>。</param>
/// <param name="LastRttMs">最近一次测得的往返延迟样本（毫秒）；尚无样本时为 <see langword="null" />。</param>
/// <param name="SmoothedRttMs">EWMA 平滑后的往返延迟（毫秒）；尚无样本时为 <see langword="null" />。</param>
/// <param name="JitterMs">估算的往返延迟抖动（毫秒）；尚无样本时为 <see langword="null" />。</param>
/// <param name="TimeSinceLastReceive">自上次收到心跳或活跃报文以来经过的防倒退单调时长。</param>
/// <param name="LastSentUtc">最近一次发出心跳的 UTC 时间；尚未发出时为 <see langword="null" />。</param>
/// <param name="LastReceivedUtc">最近一次收到心跳或活跃报文的 UTC 时间；尚未收到时为 <see langword="null" />。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct PeerHeartbeatSnapshot(
    PeerHeartbeatStatus Status,
    long LastSentSequence,
    long LastAcknowledgedSequence,
    double? LastRttMs,
    double? SmoothedRttMs,
    double? JitterMs,
    TimeSpan TimeSinceLastReceive,
    DateTimeOffset? LastSentUtc,
    DateTimeOffset? LastReceivedUtc);
