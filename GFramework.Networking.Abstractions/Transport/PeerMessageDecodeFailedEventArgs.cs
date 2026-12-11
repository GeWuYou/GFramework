// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     表示收到的字节载荷未能通过编解码或结构校验时的诊断事件数据。
/// </summary>
/// <param name="senderPeerId">发送方对等体标识。</param>
/// <param name="errorCode">编解码器返回的机器可读错误码。</param>
/// <param name="payloadLength">原始载荷字节长度。</param>
public sealed class PeerMessageDecodeFailedEventArgs(
    int senderPeerId,
    string? errorCode,
    int payloadLength) : EventArgs
{
    /// <summary>
    ///     获取发送方对等体标识。
    /// </summary>
    public int SenderPeerId { get; } = senderPeerId;

    /// <summary>
    ///     获取机器可读的错误码。
    /// </summary>
    public string ErrorCode { get; } = errorCode ?? string.Empty;

    /// <summary>
    ///     获取原始报文载荷字节数。
    /// </summary>
    public int PayloadLength { get; } = payloadLength;
}
