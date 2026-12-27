// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     表示 Steam Datagram Relay（SDR）中继网络的可用性阶段，与 Steamworks <c>ESteamNetworkingAvailability</c> 对齐。
/// </summary>
public enum SteamRelayNetworkAvailability
{
    /// <summary>状态未知或底层平台未初始化。</summary>
    Unknown = 0,

    /// <summary>尚未请求初始化 SDR 中继网络。</summary>
    NeverTried = 1,

    /// <summary>正在等待前置网络依赖就绪。</summary>
    Waiting = 2,

    /// <summary>正在尝试获取 SDR 网络配置与中继测速。</summary>
    Attempting = 3,

    /// <summary>此前尝试失败，正在后台重试。</summary>
    Retrying = 4,

    /// <summary>SDR 中继网络已就绪，可用于路由连接。</summary>
    Current = 5,

    /// <summary>此前曾就绪，当前处于陈旧或重新验证状态。</summary>
    Previously = 6,

    /// <summary>SDR 中继网络初始化或连接失败。</summary>
    Failed = 7,

    /// <summary>当前环境无法尝试访问 SDR 中继网络（如离线或禁用状态）。</summary>
    CannotTry = 8,
}
