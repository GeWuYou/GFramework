// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>传输实例在本地观察到的连接状态。</summary>
public enum PeerConnectionState
{
    /// <summary>尚未建立过端点。</summary>
    Idle,
    /// <summary>正在等待传输层确认连接。</summary>
    Connecting,
    /// <summary>至少有一个已连通的远端。</summary>
    Connected,
    /// <summary>上次连接或监听已经结束。</summary>
    Disconnected,
    /// <summary>实例已释放，不能再用。</summary>
    Disposed,
    /// <summary>主机正在监听，尚无对端。</summary>
    Listening,
}
