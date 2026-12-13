// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     提供 Steam 房主规范地址、64 位房间码以及 Rich Presence / 命令行 <c>+connect_lobby</c> 参数的纯解析与格式化工具。
/// </summary>
public static class SteamEndpointAddress
{
    /// <summary>Steam 房主规范端点地址前缀（<c>steam:</c>）。</summary>
    public const string SteamAddressPrefix = "steam:";

    /// <summary>大厅房间码可选前缀（<c>lobby:</c>）。</summary>
    public const string LobbyCodePrefix = "lobby:";

    /// <summary>Steam 命令行与 Rich Presence 加入大厅参数键。</summary>
    public const string ConnectLobbyToken = "+connect_lobby";

    private const string ConnectLobbyEqualsPrefix = "+connect_lobby=";

    /// <summary>
    ///     将房主 64 位 SteamID 格式化为规范端点地址 <c>steam:&lt;steamId64&gt;</c>。
    /// </summary>
    /// <param name="hostSteamId">非零 64 位房主 SteamID。</param>
    /// <returns>格式化后的规范端点地址。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="hostSteamId" /> 为 0 时抛出。</exception>
    public static string FormatHostAddress(ulong hostSteamId)
    {
        if (hostSteamId == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(hostSteamId), hostSteamId, "Steam host ID must be non-zero.");
        }

        return string.Concat(SteamAddressPrefix, hostSteamId.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>
    ///     解析规范端点地址 <c>steam:&lt;steamId64&gt;</c>。
    /// </summary>
    /// <param name="address">待解析的地址字符串。</param>
    /// <param name="hostSteamId">解析得到的非零 64 位 SteamID。</param>
    /// <returns>解析成功返回 <see langword="true" />。</returns>
    public static bool TryParseHostAddress(string? address, out ulong hostSteamId)
    {
        hostSteamId = 0;
        if (string.IsNullOrWhiteSpace(address))
        {
            return false;
        }

        var trimmed = address.Trim();
        if (!trimmed.StartsWith(SteamAddressPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return ulong.TryParse(
                   trimmed.AsSpan(SteamAddressPrefix.Length),
                   NumberStyles.None,
                   CultureInfo.InvariantCulture,
                   out hostSteamId)
               && hostSteamId > 0;
    }

    /// <summary>
    ///     解析玩家输入的 Steam 大厅房间码（支持纯数字以及 <c>steam:</c>、<c>lobby:</c>、<c>#</c> 前缀）。
    /// </summary>
    /// <param name="rawCode">用户输入的房间码文本。</param>
    /// <param name="lobbyId">解析得到的非零 64 位大厅 ID。</param>
    /// <returns>解析成功返回 <see langword="true" />。</returns>
    public static bool TryParseLobbyId(string? rawCode, out ulong lobbyId)
    {
        lobbyId = 0;
        if (string.IsNullOrWhiteSpace(rawCode))
        {
            return false;
        }

        var span = rawCode.Trim().AsSpan();
        if (span.StartsWith(SteamAddressPrefix, StringComparison.OrdinalIgnoreCase))
        {
            span = span[SteamAddressPrefix.Length..];
        }
        else if (span.StartsWith(LobbyCodePrefix, StringComparison.OrdinalIgnoreCase))
        {
            span = span[LobbyCodePrefix.Length..];
        }
        else if (span.StartsWith("#", StringComparison.Ordinal))
        {
            span = span[1..];
        }

        span = span.Trim();
        return ulong.TryParse(span, NumberStyles.None, CultureInfo.InvariantCulture, out lobbyId) && lobbyId > 0;
    }

    /// <summary>
    ///     解析 Steam Rich Presence 连接串（如 <c>+connect_lobby 109775241234567890</c> 或 <c>+connect_lobby=...</c>）中的 64 位大厅 ID。
    /// </summary>
    /// <param name="connectString">Steam Rich Presence 传入的 <c>connect</c> 字符串。</param>
    /// <param name="lobbyId">解析得到的非零 64 位大厅 ID。</param>
    /// <returns>解析成功返回 <see langword="true" />。</returns>
    public static bool TryParseConnectString(string? connectString, out ulong lobbyId)
    {
        lobbyId = 0;
        if (string.IsNullOrWhiteSpace(connectString))
        {
            return false;
        }

        var tokens = connectString.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return TryParseConnectLobbyArgs(tokens, out lobbyId);
    }

    /// <summary>
    ///     从命令行参数序列中解析 <c>+connect_lobby &lt;id&gt;</c> 或 <c>+connect_lobby=&lt;id&gt;</c> 携带的 64 位大厅 ID。
    /// </summary>
    /// <param name="args">命令行参数列表。</param>
    /// <param name="lobbyId">解析得到的非零 64 位大厅 ID。</param>
    /// <returns>找到合法大厅 ID 返回 <see langword="true" />。</returns>
    public static bool TryParseConnectLobbyArgs(IReadOnlyList<string>? args, out ulong lobbyId)
    {
        lobbyId = 0;
        if (args is null || args.Count == 0)
        {
            return false;
        }

        for (var index = 0; index < args.Count; index++)
        {
            var token = args[index];
            if (string.IsNullOrWhiteSpace(token))
            {
                continue;
            }

            if (string.Equals(token, ConnectLobbyToken, StringComparison.OrdinalIgnoreCase) && index + 1 < args.Count)
            {
                if (TryParsePositiveUlong(args[index + 1], out lobbyId))
                {
                    return true;
                }
            }
            else if (token.StartsWith(ConnectLobbyEqualsPrefix, StringComparison.OrdinalIgnoreCase))
            {
                if (TryParsePositiveUlong(token[ConnectLobbyEqualsPrefix.Length..], out lobbyId))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool TryParsePositiveUlong(string? rawToken, out ulong value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return false;
        }

        var cleaned = rawToken.Trim().Trim('"', '\'');
        return ulong.TryParse(cleaned, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value > 0;
    }
}
