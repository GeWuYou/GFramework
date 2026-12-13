// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     公开 Steam 大厅检索时使用的地理距离过滤范围。
/// </summary>
public enum SteamLobbyDistanceFilter
{
    /// <summary>仅返回同一区域的最近大厅。</summary>
    Close = 0,

    /// <summary>Steam 默认区域范围。</summary>
    Default = 1,

    /// <summary>较远区域范围。</summary>
    Far = 2,

    /// <summary>全球范围不限距离。</summary>
    Worldwide = 3,
}
