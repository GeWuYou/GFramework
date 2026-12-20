// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Core.Abstractions.Localization;

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     表示传输层断连、建连失败或超时事件的数据载荷。
/// </summary>
public sealed class TransportDisconnectedEventArgs : EventArgs
{
    /// <summary>
    ///     使用标准断连原因、可选本地化说明与可选对等体标识创建断连事件载荷（保留既有二进制构造函数签名）。
    /// </summary>
    /// <param name="reason">标准断连原因分类。</param>
    /// <param name="detail">可选的结构化本地化说明消息。</param>
    /// <param name="peerId">关联的对等体标识；当建连尚未分配远端标识时为 <see langword="null" />。</param>
    public TransportDisconnectedEventArgs(
        PeerDisconnectReason reason,
        LocalizedMessage? detail = null,
        int? peerId = null)
        : this(reason, detail, peerId, transportErrorCode: null, diagnosticReason: null)
    {
    }

    /// <summary>
    ///     使用标准断连原因、本地化说明、对等体标识及底层传输诊断信息创建断连事件载荷。
    /// </summary>
    /// <param name="reason">标准断连原因分类。</param>
    /// <param name="detail">可选的结构化本地化说明消息。</param>
    /// <param name="peerId">关联的对等体标识；当建连尚未分配远端标识时为 <see langword="null" />。</param>
    /// <param name="transportErrorCode">可选的底层传输断开原因码（如 Steam SDR 的 <c>EndReason</c>）；未知或未上报时为 <see langword="null" />。</param>
    /// <param name="diagnosticReason">可选的底层传输诊断说明文本（仅用于日志与排障，不用于面向玩家的本地化展示）。</param>
    public TransportDisconnectedEventArgs(
        PeerDisconnectReason reason,
        LocalizedMessage? detail,
        int? peerId,
        int? transportErrorCode,
        string? diagnosticReason = null)
    {
        Reason = reason;
        Detail = LocalizedMessage.From(detail);
        PeerId = peerId;
        TransportErrorCode = transportErrorCode;
        DiagnosticReason = diagnosticReason;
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
    ///     获取关联的对等体标识。
    /// </summary>
    public int? PeerId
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
