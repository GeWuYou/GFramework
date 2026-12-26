// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     表示 Steam Datagram Relay（SDR）中继网络就绪状态快照。
/// </summary>
/// <param name="Availability">SDR 中继网络总体可用性。</param>
/// <param name="NetworkConfigAvailability">SDR 配置文件下载与校验可用性。</param>
/// <param name="AnyRelayAvailability">至少一个可用 Valve 中继节点的连通可用性。</param>
/// <param name="IsPingMeasurementInProgress">当前是否正在执行中继节点延迟测速。</param>
/// <param name="DebugMessage">底层 Steamworks 诊断消息文本。</param>
public sealed record SteamRelayNetworkStatus(
    SteamRelayNetworkAvailability Availability,
    SteamRelayNetworkAvailability NetworkConfigAvailability,
    SteamRelayNetworkAvailability AnyRelayAvailability,
    bool IsPingMeasurementInProgress,
    string DebugMessage)
{
    /// <summary>获取平台不可用时的默认不可达状态快照。</summary>
    public static SteamRelayNetworkStatus Unavailable
    {
        get;
    } = new(
        SteamRelayNetworkAvailability.CannotTry,
        SteamRelayNetworkAvailability.CannotTry,
        SteamRelayNetworkAvailability.CannotTry,
        IsPingMeasurementInProgress: false,
        DebugMessage: "Steam platform is unavailable.");

    /// <summary>获取一个布尔值，指示 SDR 中继网络是否已达到 <see cref="SteamRelayNetworkAvailability.Current" /> 就绪状态。</summary>
    public bool IsReady => Availability == SteamRelayNetworkAvailability.Current;

    /// <summary>获取一个布尔值，指示 SDR 中继网络是否已进入不可恢复的失败状态。</summary>
    public bool IsTerminalFailure =>
        Availability is SteamRelayNetworkAvailability.Failed or SteamRelayNetworkAvailability.CannotTry;
}
