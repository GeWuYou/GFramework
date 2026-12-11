// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     表示成功解码一条远程协议信封后的事件数据载荷。
/// </summary>
/// <typeparam name="TEnvelope">协议顶层信封类型。</typeparam>
public sealed class PeerMessageReceivedEventArgs<TEnvelope> : EventArgs
{
    /// <summary>
    ///     初始化协议信封到达事件参数。
    /// </summary>
    /// <param name="senderPeerId">发送方对等体标识。</param>
    /// <param name="envelope">已解码的协议信封。</param>
    /// <exception cref="ArgumentNullException"><paramref name="envelope" /> 为 <see langword="null" /> 时抛出。</exception>
    public PeerMessageReceivedEventArgs(int senderPeerId, TEnvelope envelope)
    {
        if (envelope is null)
        {
            throw new ArgumentNullException(nameof(envelope));
        }

        SenderPeerId = senderPeerId;
        Envelope = envelope;
    }

    /// <summary>
    ///     获取发送方对等体标识。
    /// </summary>
    public int SenderPeerId
    {
        get;
    }

    /// <summary>
    ///     获取已解码的协议信封。
    /// </summary>
    public TEnvelope Envelope
    {
        get;
    }
}
