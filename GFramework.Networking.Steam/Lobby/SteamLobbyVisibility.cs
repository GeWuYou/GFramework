// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     Steam 联机大厅的可见性策略。
/// </summary>
public enum SteamLobbyVisibility
{
    /// <summary>仅限好友加入（或通过好友邀请 / 64 位大厅码直连）。</summary>
    FriendsOnly = 0,

    /// <summary>公开大厅（可被 Steam 大厅列表检索并返回）。</summary>
    Public = 1,
}
