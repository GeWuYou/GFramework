// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Networking.Steam.Transport;
using Steamworks;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     <see cref="SteamworksPlatform" /> 的大厅聊天、成员变更回调、统计与成就读取、SDR 就绪查询及非破坏性 Rich Presence 扩展层。
/// </summary>
public sealed partial class SteamworksPlatform
{
    /// <inheritdoc />
    public bool SetRichPresenceKey(string key, string? value)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        try
        {
            var normalizedKey = key.Trim();
            var normalizedValue = string.IsNullOrEmpty(value) ? null : value;
            if (string.Equals(normalizedKey, "status", StringComparison.Ordinal))
            {
                _richPresenceStatus = normalizedValue;
            }

            return SteamFriends.SetRichPresence(normalizedKey, normalizedValue);
        }
        catch (Exception ex)
        {
            Log($"[Steam] SetRichPresenceKey('{key}') ignored error: {ex.Message}");
            return false;
        }
    }

    /// <inheritdoc />
    public void SetRichPresenceDisplay(string displayToken, IReadOnlyDictionary<string, string>? tokens = null)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(displayToken))
        {
            return;
        }

        if (tokens is not null)
        {
            foreach (var (key, value) in tokens)
            {
                if (!string.IsNullOrWhiteSpace(key) &&
                    !string.Equals(key.Trim(), SteamRichPresenceHelper.ConnectKey, StringComparison.OrdinalIgnoreCase))
                {
                    _ = SetRichPresenceKey(key, value);
                }
            }
        }

        _ = SetRichPresenceKey(SteamRichPresenceHelper.DisplayKey, displayToken.Trim());
    }

    /// <inheritdoc />
    public void ClearRichPresenceKeys(IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        if (!IsAvailable)
        {
            return;
        }

        foreach (var key in keys)
        {
            if (!string.IsNullOrWhiteSpace(key))
            {
                _ = SetRichPresenceKey(key, value: null);
            }
        }
    }

    /// <inheritdoc />
    public bool TryGetStat(string statName, out int value)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(statName))
        {
            value = 0;
            return false;
        }

        try
        {
            return SteamUserStats.GetStat(statName, out value);
        }
        catch (Exception ex)
        {
            Log($"[Steam] TryGetStat('{statName}', int) ignored error: {ex.Message}");
            value = 0;
            return false;
        }
    }

    /// <inheritdoc />
    public bool TryGetStat(string statName, out float value)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(statName))
        {
            value = 0f;
            return false;
        }

        try
        {
            return SteamUserStats.GetStat(statName, out value);
        }
        catch (Exception ex)
        {
            Log($"[Steam] TryGetStat('{statName}', float) ignored error: {ex.Message}");
            value = 0f;
            return false;
        }
    }

    /// <inheritdoc />
    public bool StoreStats()
    {
        if (!IsAvailable)
        {
            return false;
        }

        try
        {
            return SteamUserStats.StoreStats();
        }
        catch (Exception ex)
        {
            Log($"[Steam] StoreStats ignored error: {ex.Message}");
            return false;
        }
    }

    /// <inheritdoc />
    public bool GetAchievement(string achievementId, out bool achieved)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(achievementId))
        {
            achieved = false;
            return false;
        }

        try
        {
            return SteamUserStats.GetAchievement(achievementId, out achieved);
        }
        catch (Exception ex)
        {
            Log($"[Steam] GetAchievement('{achievementId}') ignored error: {ex.Message}");
            achieved = false;
            return false;
        }
    }

    /// <inheritdoc />
    public bool ClearAchievement(string achievementId, bool storeStats = true)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(achievementId))
        {
            return false;
        }

        try
        {
            if (!SteamUserStats.ClearAchievement(achievementId))
            {
                return false;
            }

            if (storeStats)
            {
                _ = SteamUserStats.StoreStats();
            }

            return true;
        }
        catch (Exception ex)
        {
            Log($"[Steam] ClearAchievement('{achievementId}') ignored error: {ex.Message}");
            return false;
        }
    }

    /// <inheritdoc />
    public bool IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(achievementId) || maxProgress == 0 || currentProgress > maxProgress)
        {
            return false;
        }

        try
        {
            return SteamUserStats.IndicateAchievementProgress(achievementId, currentProgress, maxProgress);
        }
        catch (Exception ex)
        {
            Log($"[Steam] IndicateAchievementProgress('{achievementId}') ignored error: {ex.Message}");
            return false;
        }
    }

    /// <inheritdoc />
    public void EnsureRelayNetworkAccess()
    {
        if (!IsAvailable)
        {
            return;
        }

        try
        {
            SteamNetworkingUtils.InitRelayNetworkAccess();
        }
        catch (Exception ex)
        {
            Log($"[Steam] InitRelayNetworkAccess ignored error: {ex.Message}");
        }
    }

    /// <inheritdoc />
    public SteamRelayNetworkStatus GetRelayNetworkStatus()
    {
        if (!IsAvailable)
        {
            return SteamRelayNetworkStatus.Unavailable;
        }

        try
        {
            var overall = SteamNetworkingUtils.GetRelayNetworkStatus(out var details);
            return new SteamRelayNetworkStatus(
                MapRelayAvailability(overall),
                MapRelayAvailability(details.m_eAvailNetworkConfig),
                MapRelayAvailability(details.m_eAvailAnyRelay),
                details.m_bPingMeasurementInProgress != 0,
                details.m_debugMsg ?? string.Empty);
        }
        catch (Exception ex)
        {
            Log($"[Steam] GetRelayNetworkStatus ignored error: {ex.Message}");
            return SteamRelayNetworkStatus.Unavailable;
        }
    }

    /// <inheritdoc />
    public Task<bool> SendLobbyChatMessageAsync(
        ulong lobbyId,
        string message,
        CancellationToken cancellationToken = default)
    {
        if (!IsAvailable || lobbyId == 0 || string.IsNullOrEmpty(message) || cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(false);
        }

        var byteCount = Encoding.UTF8.GetByteCount(message);
        if (byteCount + 1 > Constants.k_cubChatMetadataMax)
        {
            return Task.FromResult(false);
        }

        var payload = new byte[byteCount + 1];
        _ = Encoding.UTF8.GetBytes(message, 0, message.Length, payload, 0);
        payload[byteCount] = 0;

        try
        {
            return Task.FromResult(SteamMatchmaking.SendLobbyChatMsg(new CSteamID(lobbyId), payload, payload.Length));
        }
        catch (Exception ex)
        {
            Log($"[Steam] SendLobbyChatMessageAsync({lobbyId}) ignored error: {ex.Message}");
            return Task.FromResult(false);
        }
    }

    private void OnLobbyChatUpdate(LobbyChatUpdate_t payload)
    {
        var lobbyId = payload.m_ulSteamIDLobby;
        if (lobbyId == 0)
        {
            return;
        }

        var stateChange = MapMemberStateChange(payload.m_rgfChatMemberStateChange);
        LobbyMemberStateChanged?.Invoke(
            this,
            new SteamLobbyMemberStateChangedEventArgs(
                lobbyId,
                payload.m_ulSteamIDUserChanged,
                payload.m_ulSteamIDMakingChange,
                stateChange));
    }

    private void OnLobbyChatMessage(LobbyChatMsg_t payload)
    {
        var lobbyId = payload.m_ulSteamIDLobby;
        if (lobbyId == 0)
        {
            return;
        }

        var buffer = new byte[Constants.k_cubChatMetadataMax];
        var bytesRead = SteamMatchmaking.GetLobbyChatEntry(
            new CSteamID(lobbyId),
            (int)payload.m_iChatID,
            out var sender,
            buffer,
            buffer.Length,
            out _);

        if (bytesRead <= 0)
        {
            return;
        }

        var rawPayload = new byte[bytesRead];
        Buffer.BlockCopy(buffer, 0, rawPayload, 0, bytesRead);
        var textLength = bytesRead;
        while (textLength > 0 && rawPayload[textLength - 1] == 0)
        {
            textLength--;
        }

        var text = textLength > 0 ? Encoding.UTF8.GetString(rawPayload, 0, textLength) : string.Empty;
        var senderId = sender.m_SteamID != 0 ? sender.m_SteamID : payload.m_ulSteamIDUser;
        LobbyChatMessageReceived?.Invoke(
            this,
            new SteamLobbyChatMessageEventArgs(lobbyId, senderId, text, rawPayload, (int)payload.m_iChatID));
    }

    /// <summary>将 Steamworks 成员状态变更位掩码转换为框架枚举。</summary>
    /// <param name="rawFlags">原生 <c>EChatMemberStateChange</c> 位掩码。</param>
    /// <returns>映射后的 <see cref="SteamLobbyMemberStateChange" />。</returns>
    internal static SteamLobbyMemberStateChange MapMemberStateChange(uint rawFlags)
    {
        var mapped = SteamLobbyMemberStateChange.None;
        if ((rawFlags & (uint)EChatMemberStateChange.k_EChatMemberStateChangeEntered) != 0)
        {
            mapped |= SteamLobbyMemberStateChange.Entered;
        }

        if ((rawFlags & (uint)EChatMemberStateChange.k_EChatMemberStateChangeLeft) != 0)
        {
            mapped |= SteamLobbyMemberStateChange.Left;
        }

        if ((rawFlags & (uint)EChatMemberStateChange.k_EChatMemberStateChangeDisconnected) != 0)
        {
            mapped |= SteamLobbyMemberStateChange.Disconnected;
        }

        if ((rawFlags & (uint)EChatMemberStateChange.k_EChatMemberStateChangeKicked) != 0)
        {
            mapped |= SteamLobbyMemberStateChange.Kicked;
        }

        if ((rawFlags & (uint)EChatMemberStateChange.k_EChatMemberStateChangeBanned) != 0)
        {
            mapped |= SteamLobbyMemberStateChange.Banned;
        }

        return mapped;
    }

    /// <summary>将 Steamworks SDR 可用性枚举转换为框架枚举。</summary>
    /// <param name="availability">原生 <c>ESteamNetworkingAvailability</c> 值。</param>
    /// <returns>映射后的 <see cref="SteamRelayNetworkAvailability" />。</returns>
    internal static SteamRelayNetworkAvailability MapRelayAvailability(ESteamNetworkingAvailability availability)
    {
        return availability switch
        {
            ESteamNetworkingAvailability.k_ESteamNetworkingAvailability_NeverTried => SteamRelayNetworkAvailability.NeverTried,
            ESteamNetworkingAvailability.k_ESteamNetworkingAvailability_Waiting => SteamRelayNetworkAvailability.Waiting,
            ESteamNetworkingAvailability.k_ESteamNetworkingAvailability_Attempting => SteamRelayNetworkAvailability.Attempting,
            ESteamNetworkingAvailability.k_ESteamNetworkingAvailability_Retrying => SteamRelayNetworkAvailability.Retrying,
            ESteamNetworkingAvailability.k_ESteamNetworkingAvailability_Current => SteamRelayNetworkAvailability.Current,
            ESteamNetworkingAvailability.k_ESteamNetworkingAvailability_Previously => SteamRelayNetworkAvailability.Previously,
            ESteamNetworkingAvailability.k_ESteamNetworkingAvailability_Failed => SteamRelayNetworkAvailability.Failed,
            ESteamNetworkingAvailability.k_ESteamNetworkingAvailability_CannotTry => SteamRelayNetworkAvailability.CannotTry,
            _ => SteamRelayNetworkAvailability.Unknown,
        };
    }
}
