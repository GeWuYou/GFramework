// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     解析 Steam 客户端启动参数（如 <c>+connect_lobby &lt;lobbyId&gt;</c>）与可选的本地回环模拟参数，
///     使游戏宿主无需重复手写命令行解析逻辑。
/// </summary>
public sealed class SteamLaunchArguments
{
    /// <summary>
    ///     获取 Steam 好友邀请或“加入游戏”传入的 64 位目标大厅 ID；未提供或非法时为 <see langword="null" />。
    /// </summary>
    public ulong? ConnectLobbyId
    {
        get;
        init;
    }

    /// <summary>
    ///     获取是否通过命令行显式启用了本地回环模拟模式。
    /// </summary>
    public bool UseLoopbackMock
    {
        get;
        init;
    }

    /// <summary>
    ///     获取模拟模式下的可选本地昵称覆盖。
    /// </summary>
    public string? MockPersonaName
    {
        get;
        init;
    }

    /// <summary>
    ///     获取模拟模式下的可选本地 64 位 SteamID 覆盖。
    /// </summary>
    public ulong? MockSteamId
    {
        get;
        init;
    }

    /// <summary>
    ///     获取模拟模式下的可选共享状态目录路径。
    /// </summary>
    public string? MockDirectoryPath
    {
        get;
        init;
    }

    /// <summary>
    ///     从命令行参数列表解析 Steam 启动参数。
    /// </summary>
    /// <param name="arguments">命令行参数集合（可包含引擎参数与用户参数）。</param>
    /// <returns>解析完成的不可变参数对象。</returns>
    public static SteamLaunchArguments Parse(IReadOnlyList<string>? arguments)
    {
        if (arguments is null || arguments.Count == 0)
        {
            return new SteamLaunchArguments();
        }

        ulong? connectLobbyId = null;
        var useMock = false;
        string? mockPersona = null;
        ulong? mockSteamId = null;
        string? mockDir = null;

        for (var i = 0; i < arguments.Count; i++)
        {
            ParseToken(arguments, ref i, ref connectLobbyId, ref useMock, ref mockPersona, ref mockSteamId, ref mockDir);
        }

        return new SteamLaunchArguments
        {
            ConnectLobbyId = connectLobbyId,
            UseLoopbackMock = useMock,
            MockPersonaName = mockPersona,
            MockSteamId = mockSteamId,
            MockDirectoryPath = mockDir,
        };
    }

    private static void ParseToken(
        IReadOnlyList<string> arguments,
        ref int index,
        ref ulong? connectLobbyId,
        ref bool useMock,
        ref string? mockPersona,
        ref ulong? mockSteamId,
        ref string? mockDir)
    {
        var token = arguments[index];
        if (string.IsNullOrWhiteSpace(token))
        {
            return;
        }

        if (TryParseLobbyToken(arguments, ref index, token, out var parsedLobby))
        {
            connectLobbyId = parsedLobby;
            return;
        }

        if (string.Equals(token, "--steam-mock", StringComparison.OrdinalIgnoreCase))
        {
            useMock = true;
        }
        else if (string.Equals(token, "--steam-mock-user", StringComparison.OrdinalIgnoreCase) && index + 1 < arguments.Count)
        {
            useMock = true;
            mockPersona = arguments[++index];
        }
        else if (string.Equals(token, "--steam-mock-steam-id", StringComparison.OrdinalIgnoreCase) &&
                 index + 1 < arguments.Count &&
                 TryParsePositiveUlong(arguments[index + 1], out var parsedSteamId))
        {
            useMock = true;
            mockSteamId = parsedSteamId;
            index++;
        }
        else if (string.Equals(token, "--steam-mock-dir", StringComparison.OrdinalIgnoreCase) && index + 1 < arguments.Count)
        {
            useMock = true;
            mockDir = arguments[++index];
        }
    }

    private static bool TryParseLobbyToken(
        IReadOnlyList<string> arguments,
        ref int index,
        string token,
        out ulong lobbyId)
    {
        if (string.Equals(token, "+connect_lobby", StringComparison.OrdinalIgnoreCase) &&
            index + 1 < arguments.Count &&
            TryParsePositiveUlong(arguments[index + 1], out lobbyId))
        {
            index++;
            return true;
        }

        if (token.StartsWith("+connect_lobby=", StringComparison.OrdinalIgnoreCase) &&
            TryParsePositiveUlong(token["+connect_lobby=".Length..], out lobbyId))
        {
            return true;
        }

        lobbyId = 0;
        return false;
    }

    private static bool TryParsePositiveUlong(string value, out ulong result) =>
        ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out result) && result > 0;
}
