// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     由 Steam 平台返回的通用大厅快照，不耦合任何具体游戏的房间元数据模式。
/// </summary>
/// <param name="LobbyId">64 位 Steam 大厅标识。</param>
/// <param name="OwnerSteamId">当前大厅拥有者（权威房主）的 64 位 SteamID。</param>
/// <param name="MemberCount">当前大厅成员数量。</param>
/// <param name="MaxMembers">当前大厅允许的最大成员数量。</param>
/// <param name="Metadata">大厅键值元数据只读字典。</param>
public sealed record SteamLobbySnapshot(
    ulong LobbyId,
    ulong OwnerSteamId,
    int MemberCount,
    int MaxMembers,
    IReadOnlyDictionary<string, string> Metadata);
