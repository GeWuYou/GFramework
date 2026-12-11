// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Core.Abstractions.Localization;

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     表示主机侧单个远程对等体断开连接事件的数据载荷。
/// </summary>
/// <param name="peerId">断开连接的远程对等体标识。</param>
/// <param name="reason">标准断连原因分类。</param>
/// <param name="detail">可选的结构化本地化说明消息。</param>
public sealed class PeerDisconnectedEventArgs(
    int peerId,
    PeerDisconnectReason reason,
    LocalizedMessage? detail = null) : EventArgs
{
    /// <summary>
    ///     获取断开连接的远程对等体标识。
    /// </summary>
    public int PeerId { get; } = peerId;

    /// <summary>
    ///     获取标准断连原因分类。
    /// </summary>
    public PeerDisconnectReason Reason { get; } = reason;

    /// <summary>
    ///     获取规范化后的结构化本地化说明消息。
    /// </summary>
    public LocalizedMessage Detail { get; } = LocalizedMessage.From(detail);
}
