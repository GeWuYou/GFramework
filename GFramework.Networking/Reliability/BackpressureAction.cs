// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Reliability;

/// <summary>
///     表示基于发送队列与待发字节水位产出的背压可控降级建议。
/// </summary>
public enum BackpressureAction
{
    /// <summary>发送队列与待发字节处于健康水位，正常发送全部报文。</summary>
    Normal = 0,

    /// <summary>触发高水位背压，建议降低快照或状态同步发送频率。</summary>
    Throttle = 1,

    /// <summary>积压持续攀升，建议丢弃不可靠或非关键同步报文仅保留关键指令与可靠状态。</summary>
    DropNonCritical = 2,

    /// <summary>积压突破断开保护上限，建议主动断开滞后对等体或回退全量同步以保护主机与内存。</summary>
    DisconnectProtection = 3,
}
