// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Localization;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     异步创建或加入 Steam 大厅的操作结果。
/// </summary>
/// <param name="Success">操作是否成功。</param>
/// <param name="Lobby">成功时返回的大厅快照。</param>
/// <param name="Error">失败时返回的结构化本地化错误提示。</param>
public sealed record SteamLobbyOperationResult(
    bool Success,
    SteamLobbySnapshot? Lobby = null,
    LocalizedMessage? Error = null);
