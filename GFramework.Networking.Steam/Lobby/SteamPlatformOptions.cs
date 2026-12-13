// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Core.Abstractions.Localization;
using GFramework.Networking.Steam.Transport;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     配置 <see cref="SteamworksPlatform" /> 与 <see cref="Loopback.LoopbackSteamPlatform" /> 的超时、人数上限、
///     日志输出回调、默认传输选项及可覆盖的本地化消息键。
/// </summary>
public sealed class SteamPlatformOptions
{
    /// <summary>
    ///     获取或初始化异步创建/加入/检索大厅的超时时间（必须为正数，默认 10 秒）。
    /// </summary>
    public TimeSpan LobbyOperationTimeout { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>
    ///     获取或初始化平台允许设置的最大大厅成员上限（至少为 2，默认 32）。
    /// </summary>
    public int MaxLobbyMembers { get; init; } = 32;

    /// <summary>
    ///     获取或初始化加入大厅时额外显式读取的元数据键集合；留空时自动枚举大厅内的全部键值对。
    /// </summary>
    public IReadOnlyCollection<string>? LobbyMetadataKeys
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化是否在初始化前检查 <c>SteamAPI.RestartAppIfNecessary</c>（默认 <see langword="false" />）。
    /// </summary>
    public bool RequireSteamRestart
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化配合 <see cref="RequireSteamRestart" /> 使用的 Steam AppID（0 表示不触发重启检查）。
    /// </summary>
    public uint RestartAppId
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化传递给 <see cref="Native.SteamworksNativeResolver" /> 的额外原生库搜索根目录。
    /// </summary>
    public IReadOnlyCollection<string>? AdditionalNativeSearchRoots
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化诊断日志输出委托（例如宿主引擎打印函数）；为 <see langword="null" /> 时静默。
    /// </summary>
    public Action<string>? Log
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化创建对等传输时使用的默认 <see cref="SteamPeerTransportOptions" />。
    /// </summary>
    public SteamPeerTransportOptions? TransportOptions
    {
        get; init;
    }

    /// <summary>获取或初始化 Steam 不可用或未启动客户端时的本地化消息键。</summary>
    public string UnavailableNoticeKey { get; init; } = "networking.steam.unavailable";

    /// <summary>获取或初始化 Steam 生产运行时就绪时的本地化消息键（接收 1 个参数：本地昵称）。</summary>
    public string ReadyNoticeKey { get; init; } = "networking.steam.ready";

    /// <summary>获取或初始化本地回环模拟运行时就绪时的本地化消息键（接收 1 个参数：模拟昵称）。</summary>
    public string MockReadyNoticeKey { get; init; } = "networking.steam.mock_ready";

    /// <summary>获取或初始化带详细原因的 Steam 客户端版本过旧本地化消息键（接收 1 个参数：错误详情）。</summary>
    public string VersionMismatchNoticeKey { get; init; } = "networking.steam.version_mismatch";

    /// <summary>获取或初始化无详细原因的 Steam 客户端版本过旧本地化消息键。</summary>
    public string VersionMismatchGenericNoticeKey { get; init; } = "networking.steam.version_mismatch_generic";

    /// <summary>获取或初始化创建大厅失败的本地化消息键。</summary>
    public string LobbyCreateFailedKey { get; init; } = "networking.steam.lobby.create_failed";

    /// <summary>获取或初始化加入大厅失败的本地化消息键。</summary>
    public string LobbyJoinFailedKey { get; init; } = "networking.steam.lobby.join_failed";

    /// <summary>获取或初始化大厅标识或元数据无效的本地化消息键。</summary>
    public string LobbyInvalidKey { get; init; } = "networking.steam.lobby.invalid";

    /// <summary>获取或初始化大厅已满的本地化消息键。</summary>
    public string LobbyFullKey { get; init; } = "networking.steam.lobby.full";

    /// <summary>获取或初始化大厅异步操作超时的本地化消息键。</summary>
    public string LobbyTimeoutKey { get; init; } = "networking.steam.lobby.timeout";

    /// <summary>获取或初始化检索公开大厅列表失败的本地化消息键。</summary>
    public string LobbyListFailedKey { get; init; } = "networking.steam.lobby.list_failed";

    /// <summary>
    ///     根据初始化失败分类与原生详情构造结构化本地化状态提示。
    /// </summary>
    /// <param name="failureKind">初始化失败分类。</param>
    /// <param name="errorDetail">可选的底层错误详情文本。</param>
    /// <returns>供界面展示的 <see cref="LocalizedMessage" />。</returns>
    public LocalizedMessage ResolveInitFailureNotice(SteamInitFailureKind failureKind, string? errorDetail)
    {
        if (failureKind != SteamInitFailureKind.VersionMismatch)
        {
            return LocalizedMessage.Of(UnavailableNoticeKey);
        }

        var detail = errorDetail?.Trim();
        return string.IsNullOrWhiteSpace(detail)
            ? LocalizedMessage.Of(VersionMismatchGenericNoticeKey)
            : LocalizedMessage.Of(VersionMismatchNoticeKey, detail);
    }

    /// <summary>
    ///     校验平台配置项边界。
    /// </summary>
    /// <param name="options">待校验的配置实例。</param>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">任一数值配置超出合法范围时抛出。</exception>
    internal static void Validate(SteamPlatformOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.LobbyOperationTimeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.LobbyOperationTimeout,
                "LobbyOperationTimeout must be positive.");
        }

        if (options.MaxLobbyMembers < 2)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.MaxLobbyMembers,
                "MaxLobbyMembers must be at least 2.");
        }

        if (options.TransportOptions is not null)
        {
            SteamPeerTransportOptions.Validate(options.TransportOptions);
        }
    }
}
