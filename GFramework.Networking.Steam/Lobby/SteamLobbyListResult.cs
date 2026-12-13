// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using GFramework.Core.Abstractions.Localization;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     异步检索公开 Steam 大厅列表的操作结果。
/// </summary>
/// <param name="Success">检索是否成功。</param>
/// <param name="Lobbies">符合过滤条件的公开大厅快照集合。</param>
/// <param name="Error">失败时返回的结构化本地化错误提示。</param>
public sealed record SteamLobbyListResult(
    bool Success,
    IReadOnlyList<SteamLobbySnapshot> Lobbies,
    LocalizedMessage? Error = null);
