// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     表示底层传输发送单个报文失败时的诊断事件数据。
/// </summary>
/// <param name="targetPeerId">目标对等体标识。</param>
/// <param name="payloadLength">编码后的报文载荷字节数。</param>
/// <param name="reliable">本次实际使用的信道是否可靠。</param>
/// <param name="errorCode">底层传输返回的错误码名称。</param>
public sealed class PeerPacketSendFailedEventArgs(
    int targetPeerId,
    int payloadLength,
    bool reliable,
    string? errorCode) : EventArgs
{
    /// <summary>
    ///     获取目标对等体标识。
    /// </summary>
    public int TargetPeerId { get; } = targetPeerId;

    /// <summary>
    ///     获取编码后的载荷字节数。
    /// </summary>
    public int PayloadLength { get; } = payloadLength;

    /// <summary>
    ///     获取本次发送实际使用的信道是否可靠。
    /// </summary>
    public bool Reliable { get; } = reliable;

    /// <summary>
    ///     获取底层传输返回的错误码字符串。
    /// </summary>
    public string ErrorCode { get; } = errorCode ?? string.Empty;
}
