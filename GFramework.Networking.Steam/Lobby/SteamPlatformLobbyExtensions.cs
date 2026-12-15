// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     为 <see cref="ISteamPlatform" /> 提供高层两阶段公开大厅就绪发布辅助方法，
///     防止公开房间在尚未写齐协议版本与房间元数据前就被外部大厅列表检索并误连。
/// </summary>
public static class SteamPlatformLobbyExtensions
{
    /// <summary>
    ///     按两阶段流程创建并发布公开大厅：先以非公开状态创建并临时关闭可加入标记，
    ///     写入完整初始元数据后再切换为 <see cref="SteamLobbyVisibility.Public" /> 并开放加入。
    /// </summary>
    /// <param name="platform">Steam 平台服务实例。</param>
    /// <param name="maxMembers">大厅最大成员数（至少为 2）。</param>
    /// <param name="metadata">公开前必须写齐的大厅元数据键值对。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>包含创建结果与最新大厅快照的异步任务。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="platform" /> 为空时抛出。</exception>
    public static async Task<SteamLobbyOperationResult> CreateAndPublishPublicLobbyAsync(
        this ISteamPlatform platform,
        int maxMembers,
        IReadOnlyDictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(platform);

        var created = await platform.CreateLobbyAsync(
            maxMembers,
            SteamLobbyVisibility.FriendsOnly,
            metadata: null,
            cancellationToken).ConfigureAwait(false);

        if (!created.Success || created.Lobby is null)
        {
            return created;
        }

        var lobbyId = created.Lobby.LobbyId;
        platform.SetLobbyJoinable(lobbyId, joinable: false);
        if (metadata is { Count: > 0 })
        {
            platform.UpdateLobbyMetadata(lobbyId, metadata);
        }

        platform.SetLobbyVisibility(lobbyId, SteamLobbyVisibility.Public);
        platform.SetLobbyJoinable(lobbyId, joinable: true);

        return created;
    }
}
