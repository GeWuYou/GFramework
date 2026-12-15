// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Replication;

/// <summary>
///     单个远程对等体在权威主机同步引擎中的只读状态快照。
/// </summary>
/// <param name="PeerId">远程对等体标识。</param>
/// <param name="LastSentTick">最近一次成功发送的逻辑刻。</param>
/// <param name="LastAcknowledgedTick">远端已确认收到的最新逻辑刻。</param>
/// <param name="RequiresFullSync">下一次同步是否必须发送完整基线快照而非增量补丁。</param>
/// <param name="ConsecutiveSendFailures">连续发送失败次数。</param>
/// <param name="TotalBytesSent">累计成功发送的字节数。</param>
public readonly record struct PeerReplicationState(
    int PeerId,
    long LastSentTick,
    long LastAcknowledgedTick,
    bool RequiresFullSync,
    int ConsecutiveSendFailures,
    long TotalBytesSent);
