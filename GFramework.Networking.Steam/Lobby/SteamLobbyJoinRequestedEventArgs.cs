// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     表示收到 Steam 好友邀请或好友列表加入大厅请求时的事件数据。
/// </summary>
/// <param name="lobbyId">目标 64 位 Steam 大厅标识。</param>
public sealed class SteamLobbyJoinRequestedEventArgs(ulong lobbyId) : EventArgs
{
    /// <summary>
    ///     获取目标 64 位 Steam 大厅标识。
    /// </summary>
    public ulong LobbyId { get; } = lobbyId;
}
