// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>可选的传输层状态查询。连接成功不代表上层握手或数据恢复完成。</summary>
public interface IPeerConnectionStatus
{
    /// <summary>读取当前传输状态，轮询型实现仅在宿主线程上查询。</summary>
    PeerConnectionState ConnectionState
    {
        get;
    }

    /// <summary>当前传输是否允许尝试重新连接。业务层仍需检查凭证和会话资格。</summary>
    bool CanReconnect
    {
        get;
    }
}
