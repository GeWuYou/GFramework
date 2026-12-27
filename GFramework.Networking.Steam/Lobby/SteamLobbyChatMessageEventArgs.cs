// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     当 Steam 大厅收到聊天消息时触发的事件参数。
/// </summary>
/// <param name="lobbyId">消息所属的 64 位大厅 ID。</param>
/// <param name="senderSteamId">发送者的 64 位 SteamID。</param>
/// <param name="message">按 UTF-8 解码后的文本消息内容。</param>
/// <param name="rawPayload">消息原始字节载荷副本。</param>
/// <param name="chatMessageId">底层大厅聊天消息序号。</param>
public sealed class SteamLobbyChatMessageEventArgs(
    ulong lobbyId,
    ulong senderSteamId,
    string message,
    byte[] rawPayload,
    int chatMessageId) : EventArgs
{
    /// <summary>获取消息所属的 64 位大厅 ID。</summary>
    public ulong LobbyId { get; } = lobbyId;

    /// <summary>获取发送者的 64 位 SteamID。</summary>
    public ulong SenderSteamId { get; } = senderSteamId;

    /// <summary>获取按 UTF-8 解码后的文本消息。</summary>
    public string Message { get; } = message ?? string.Empty;

    /// <summary>获取消息原始字节载荷。</summary>
    public ReadOnlyMemory<byte> RawPayload { get; } = rawPayload ?? [];

    /// <summary>获取底层大厅聊天消息序号。</summary>
    public int ChatMessageId { get; } = chatMessageId;
}
