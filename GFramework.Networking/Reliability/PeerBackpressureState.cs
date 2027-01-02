// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Networking.Reliability;

/// <summary>
///     封装 <see cref="PeerBackpressureController" /> 在某次水位观测后的背压状态与降级建议。
/// </summary>
/// <param name="Action">当前建议采取的背压降级动作。</param>
/// <param name="InFlightMessages">本次观测的在途或排队消息数量。</param>
/// <param name="PendingSendBytes">本次观测的待发送字节数。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct PeerBackpressureState(
    BackpressureAction Action,
    int InFlightMessages,
    long PendingSendBytes)
{
    /// <summary>获取当前是否处于任何背压降级状态。</summary>
    public bool IsPressured => Action != BackpressureAction.Normal;

    /// <summary>获取当前是否建议丢弃不可靠或非关键报文。</summary>
    public bool ShouldDropNonCritical =>
        Action is BackpressureAction.DropNonCritical or BackpressureAction.DisconnectProtection;

    /// <summary>获取当前是否已触发断开保护建议。</summary>
    public bool ShouldDisconnect => Action == BackpressureAction.DisconnectProtection;
}
