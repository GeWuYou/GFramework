// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     表示对等体连接建立事件的数据载荷。
/// </summary>
/// <param name="peerId">主机侧为新连入的远程对等体标识，客户端侧为 <see cref="NetworkingConstants.HostPeerId" />。</param>
public sealed class PeerConnectedEventArgs(int peerId) : EventArgs
{
    /// <summary>
    ///     获取已连接的对等体标识。
    /// </summary>
    public int PeerId { get; } = peerId;
}
