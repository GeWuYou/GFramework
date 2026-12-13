// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     公开 Steam 大厅列表检索过滤条件。
/// </summary>
public sealed class SteamLobbyQueryOptions
{
    /// <summary>
    ///     获取或初始化精确字符串键值过滤条件（例如游戏标识键与协议版本键，建议在共享测试 AppID 下必填）。
    /// </summary>
    public IReadOnlyDictionary<string, string>? StringFilters
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化最少剩余空位数量（默认 1，0 表示不按空位过滤）。
    /// </summary>
    public int MinimumAvailableSlots { get; init; } = 1;

    /// <summary>
    ///     获取或初始化单次检索最多返回的大厅数量（必须为正数，默认 25）。
    /// </summary>
    public int MaxResults { get; init; } = 25;

    /// <summary>
    ///     获取或初始化大厅检索地理距离过滤范围（默认 <see cref="SteamLobbyDistanceFilter.Worldwide" />）。
    /// </summary>
    public SteamLobbyDistanceFilter DistanceFilter { get; init; } = SteamLobbyDistanceFilter.Worldwide;

    /// <summary>
    ///     获取或初始化需要显式读取的大厅元数据键集合；留空时自动枚举大厅内的全部键值对。
    /// </summary>
    public IReadOnlyCollection<string>? MetadataKeys
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化是否排除当前本地玩家自己担任房主的大厅（默认 <see langword="true" />）。
    /// </summary>
    public bool ExcludeSelfHosted { get; init; } = true;

    /// <summary>
    ///     获取或初始化是否排除当前本地玩家已经加入的大厅（默认 <see langword="true" />）。
    /// </summary>
    public bool ExcludeActiveLobby { get; init; } = true;

    /// <summary>
    ///     校验公开大厅检索条件边界。
    /// </summary>
    /// <param name="options">待校验的配置实例。</param>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">数值配置项超出合法范围时抛出。</exception>
    internal static void Validate(SteamLobbyQueryOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.MinimumAvailableSlots < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.MinimumAvailableSlots,
                "MinimumAvailableSlots must be non-negative.");
        }

        if (options.MaxResults < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.MaxResults,
                "MaxResults must be at least 1.");
        }
    }
}
