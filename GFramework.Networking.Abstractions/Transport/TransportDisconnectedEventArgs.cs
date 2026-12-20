// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Core.Abstractions.Localization;

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     表示传输层断连、建连失败或超时事件的数据载荷。
/// </summary>
/// <param name="reason">标准断连原因分类。</param>
/// <param name="detail">可选的结构化本地化说明消息。</param>
/// <param name="peerId">关联的对等体标识；当建连尚未分配远端标识时为 <see langword="null" />。</param>
/// <param name="transportErrorCode">可选的底层传输断开原因码（如 Steam SDR 的 <c>EndReason</c>）；未知或未上报时为 <see langword="null" />。</param>
/// <param name="diagnosticReason">可选的底层传输诊断说明文本（仅用于日志与排障，不用于面向玩家的本地化展示）。</param>
public sealed class TransportDisconnectedEventArgs(
    PeerDisconnectReason reason,
    LocalizedMessage? detail = null,
    int? peerId = null,
    int? transportErrorCode = null,
    string? diagnosticReason = null) : EventArgs
{
    /// <summary>
    ///     获取标准断连原因分类。
    /// </summary>
    public PeerDisconnectReason Reason { get; } = reason;

    /// <summary>
    ///     获取规范化后的结构化本地化说明消息。
    /// </summary>
    public LocalizedMessage Detail { get; } = LocalizedMessage.From(detail);

    /// <summary>
    ///     获取关联的对等体标识。
    /// </summary>
    public int? PeerId { get; } = peerId;

    /// <summary>
    ///     获取可选的底层传输断开原因码。
    /// </summary>
    public int? TransportErrorCode { get; } = transportErrorCode;

    /// <summary>
    ///     获取可选的底层传输诊断说明文本。
    /// </summary>
    public string? DiagnosticReason { get; } = diagnosticReason;
}
