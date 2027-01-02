// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Reliability;

/// <summary>
///     表示 <see cref="AutoReconnectPolicy" /> 当前所处的自动重连状态。
/// </summary>
public enum AutoReconnectState
{
    /// <summary>未处于退避或尝试状态（例如已连接或尚未调度重连）。</summary>
    Idle = 0,

    /// <summary>正在等待本次退避倒计时到期。</summary>
    WaitingBackoff = 1,

    /// <summary>退避已到期，等待调用方执行本次重连并反馈成功或再次失败。</summary>
    Attempting = 2,

    /// <summary>已耗尽允许的最大重试次数，不再调度后续重连。</summary>
    Exhausted = 3,

    /// <summary>因主动停止或不可恢复断连而终止自动重连，直至显式重置。</summary>
    Stopped = 4,
}
