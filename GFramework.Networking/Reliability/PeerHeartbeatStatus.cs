// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Reliability;

/// <summary>
///     表示对等连接心跳健康度评估结果。
/// </summary>
public enum PeerHeartbeatStatus
{
    /// <summary>对端在预期窗口内有活跃响应或收包，链路健康。</summary>
    Healthy = 0,

    /// <summary>超过疑似失联阈值但尚未超时，适合触发界面告警或探测重试。</summary>
    Suspect = 1,

    /// <summary>超过超时阈值仍未收到任何响应，判定对端已失联。</summary>
    TimedOut = 2,
}
