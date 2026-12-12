// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Transport;

/// <summary>区分底层连接、协议握手与应用状态恢复。</summary>
public enum PeerReconnectPhase
{
    /// <summary>会话可用。</summary>
    Connected,
    /// <summary>意外掉线，等待手动操作。</summary>
    Disconnected,
    /// <summary>等待底层连接。</summary>
    Connecting,
    /// <summary>等待业务握手确认。</summary>
    AwaitingHandshake,
    /// <summary>正在恢复状态。</summary>
    Restoring,
    /// <summary>尝试失败，可重新检查资格。</summary>
    Failed,
    /// <summary>不再接受任何尝试。</summary>
    Stopped,
}
