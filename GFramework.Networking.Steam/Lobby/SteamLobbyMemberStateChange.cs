// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     表示 Steam 大厅成员状态变更位标志，与 Steamworks <c>EChatMemberStateChange</c> 对齐。
/// </summary>
[Flags]
public enum SteamLobbyMemberStateChange
{
    /// <summary>无状态变更。</summary>
    None = 0,

    /// <summary>成员加入大厅。</summary>
    Entered = 1 << 0,

    /// <summary>成员主动离开大厅。</summary>
    Left = 1 << 1,

    /// <summary>成员异常断线离开大厅。</summary>
    Disconnected = 1 << 2,

    /// <summary>成员被移出大厅。</summary>
    Kicked = 1 << 3,

    /// <summary>成员被封禁并移出大厅。</summary>
    Banned = 1 << 4,
}
