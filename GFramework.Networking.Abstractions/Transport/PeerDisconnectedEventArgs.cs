// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Core.Abstractions.Localization;

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     表示主机侧单个远程对等体断开连接事件的数据载荷。
/// </summary>
public sealed class PeerDisconnectedEventArgs : EventArgs
{
    /// <summary>
    ///     使用对等体标识、标准断连原因与可选本地化说明创建断连事件载荷（保留既有二进制构造函数签名）。
    /// </summary>
    /// <param name="peerId">断开连接的远程对等体标识。</param>
    /// <param name="reason">标准断连原因分类。</param>
    /// <param name="detail">可选的结构化本地化说明消息。</param>
    public PeerDisconnectedEventArgs(
        int peerId,
        PeerDisconnectReason reason,
        LocalizedMessage? detail = null)
        : this(peerId, reason, detail, transportErrorCode: null, diagnosticReason: null)
    {
    }

    /// <summary>
    ///     使用对等体标识、标准断连原因、本地化说明及底层传输诊断信息创建断连事件载荷。
    /// </summary>
    /// <param name="peerId">断开连接的远程对等体标识。</param>
    /// <param name="reason">标准断连原因分类。</param>
    /// <param name="detail">可选的结构化本地化说明消息。</param>
    /// <param name="transportErrorCode">可选的底层传输断开原因码（如 Steam SDR 的 <c>EndReason</c>）；未知或未上报时为 <see langword="null" />。</param>
    /// <param name="diagnosticReason">可选的底层传输诊断说明文本（仅用于日志与排障，不用于面向玩家的本地化展示）。</param>
    public PeerDisconnectedEventArgs(
        int peerId,
        PeerDisconnectReason reason,
        LocalizedMessage? detail,
        int? transportErrorCode,
        string? diagnosticReason = null)
    {
        PeerId = peerId;
        Reason = reason;
        Detail = LocalizedMessage.From(detail);
        TransportErrorCode = transportErrorCode;
        DiagnosticReason = diagnosticReason;
    }

    /// <summary>
    ///     获取断开连接的远程对等体标识。
    /// </summary>
    public int PeerId
    {
        get;
    }

    /// <summary>
    ///     获取标准断连原因分类。
    /// </summary>
    public PeerDisconnectReason Reason
    {
        get;
    }

    /// <summary>
    ///     获取规范化后的结构化本地化说明消息。
    /// </summary>
    public LocalizedMessage Detail
    {
        get;
    }

    /// <summary>
    ///     获取可选的底层传输断开原因码。
    /// </summary>
    public int? TransportErrorCode
    {
        get;
    }

    /// <summary>
    ///     获取可选的底层传输诊断说明文本。
    /// </summary>
    public string? DiagnosticReason
    {
        get;
    }
}
