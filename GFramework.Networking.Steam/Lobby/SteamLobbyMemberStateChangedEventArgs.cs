// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     当 Steam 大厅成员加入、离开、断线或被移出时触发的事件参数。
/// </summary>
/// <param name="lobbyId">发生变更的 64 位大厅 ID。</param>
/// <param name="memberSteamId">状态发生变化的成员 64 位 SteamID。</param>
/// <param name="actingSteamId">触发该变更的操作者 64 位 SteamID。</param>
/// <param name="stateChange">成员状态变更标志。</param>
public sealed class SteamLobbyMemberStateChangedEventArgs(
    ulong lobbyId,
    ulong memberSteamId,
    ulong actingSteamId,
    SteamLobbyMemberStateChange stateChange) : EventArgs
{
    /// <summary>获取发生变更的 64 位大厅 ID。</summary>
    public ulong LobbyId { get; } = lobbyId;

    /// <summary>获取状态发生变化的成员 64 位 SteamID。</summary>
    public ulong MemberSteamId { get; } = memberSteamId;

    /// <summary>获取触发该变更的操作者 64 位 SteamID。</summary>
    public ulong ActingSteamId { get; } = actingSteamId;

    /// <summary>获取成员状态变更标志。</summary>
    public SteamLobbyMemberStateChange StateChange { get; } = stateChange;
}
