// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Storage;
using GFramework.Networking.Steam.Transport;

namespace GFramework.Networking.Steam.Loopback;

/// <summary>
///     配置离线本地回环 <see cref="LoopbackSteamPlatform" /> 的端口、共享协调目录、模拟身份与平台选项。
/// </summary>
public sealed class LoopbackSteamOptions
{
    /// <summary>获取或初始化房主优先绑定的本机回环 TCP 端口（0 表示自动分配临时端口）。</summary>
    public int PreferredPort
    {
        get; init;
    }

    /// <summary>获取或初始化多进程共享的模拟协调目录路径；留空时自动创建并由平台释放临时目录。</summary>
    public string? MockDirectory
    {
        get; init;
    }

    /// <summary>获取或初始化模拟本地玩家的 64 位 SteamID；留空时使用默认模拟房主 ID。</summary>
    public ulong? LocalSteamId
    {
        get; init;
    }

    /// <summary>获取或初始化模拟本地玩家的展示昵称；留空时按 SteamID 生成确定性昵称。</summary>
    public string? PersonaName
    {
        get; init;
    }

    /// <summary>获取或初始化底层共享平台选项（超时、人数上限、日志委托与本地化文案键）。</summary>
    public SteamPlatformOptions? PlatformOptions
    {
        get; init;
    }

    /// <summary>获取或初始化回环模拟返回的 Steam 客户端语言标识（如 <c>schinese</c>、<c>english</c>）。</summary>
    public string? SimulatedGameLanguage
    {
        get; init;
    }

    /// <summary>获取或初始化回环模拟已拥有/订阅的 Steam AppID 或 DLC AppID 集合。</summary>
    public IReadOnlyCollection<uint>? SubscribedAppIds
    {
        get; init;
    }

    /// <summary>获取或初始化回环模拟 Steam Cloud 的总存储配额（字节），默认 100 MiB。</summary>
    public ulong CloudQuotaBytes { get; init; } = InMemorySteamRemoteStorage.DefaultQuotaBytes;

    /// <summary>获取或初始化回环模式初始化完成后的模拟 SDR 中继可用性状态，默认 <see cref="SteamRelayNetworkAvailability.Current" />。</summary>
    public SteamRelayNetworkAvailability SimulatedRelayAvailability { get; init; } = SteamRelayNetworkAvailability.Current;
}
