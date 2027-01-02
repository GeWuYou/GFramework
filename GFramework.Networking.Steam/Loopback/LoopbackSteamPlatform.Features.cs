// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Transport;

namespace GFramework.Networking.Steam.Loopback;

/// <summary>
///     <see cref="LoopbackSteamPlatform" /> 的大厅聊天、成员变更事件、统计与成就读取、SDR 就绪模拟及非破坏性 Rich Presence 扩展层。
/// </summary>
public sealed partial class LoopbackSteamPlatform
{
    private const int MaxLobbyChatPayloadBytes = 4096;

    /// <inheritdoc />
    public bool SetRichPresenceKey(string key, string? value)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        var normalizedKey = key.Trim();
        if (string.IsNullOrEmpty(value))
        {
            if (string.Equals(normalizedKey, "status", StringComparison.Ordinal))
            {
                _pendingRichPresenceStatus = null;
            }

            _richPresence.Remove(normalizedKey);
            return true;
        }

        if (string.Equals(normalizedKey, "status", StringComparison.Ordinal))
        {
            _pendingRichPresenceStatus = value;
        }

        _richPresence[normalizedKey] = value;
        return true;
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

        return _intStats.TryGetValue(statName, out value);
    }

    /// <inheritdoc />
    public bool TryGetStat(string statName, out float value)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(statName))
        {
            value = 0f;
            return false;
        }

        return _floatStats.TryGetValue(statName, out value);
    }

    /// <inheritdoc />
    public bool StoreStats() => IsAvailable;

    /// <inheritdoc />
    public bool GetAchievement(string achievementId, out bool achieved)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(achievementId))
        {
            achieved = false;
            return false;
        }

        achieved = _syncedAchievements.Contains(achievementId);
        return true;
    }

    /// <inheritdoc />
    public bool ClearAchievement(string achievementId, bool storeStats = true)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(achievementId))
        {
            return false;
        }

        _syncedAchievements.Remove(achievementId);
        _achievementProgress.Remove(achievementId);
        return true;
    }

    /// <inheritdoc />
    public bool IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(achievementId) || maxProgress == 0 || currentProgress > maxProgress)
        {
            return false;
        }

        _achievementProgress[achievementId] = new SteamAchievementProgress(currentProgress, maxProgress);
        return true;
    }

    /// <inheritdoc />
    public void EnsureRelayNetworkAccess()
    {
        if (!IsAvailable)
        {
            return;
        }

        RelayAccessRequested = true;
        if (_relayStatus.Availability == SteamRelayNetworkAvailability.NeverTried)
        {
            _relayStatus = CreateSimulatedRelayStatus(SteamRelayNetworkAvailability.Current, "Loopback SDR initialized.");
        }
    }

    /// <inheritdoc />
    public SteamRelayNetworkStatus GetRelayNetworkStatus()
    {
        return IsAvailable ? _relayStatus : SteamRelayNetworkStatus.Unavailable;
    }

    /// <summary>
    ///     在回环测试中手动覆盖模拟 SDR 中继网络状态，用于验证等待就绪、超时和失败分支。
    /// </summary>
    /// <param name="status">目标模拟状态快照。</param>
    /// <exception cref="ArgumentNullException"><paramref name="status" /> 为 <see langword="null" /> 时抛出。</exception>
    public void SetSimulatedRelayStatus(SteamRelayNetworkStatus status)
    {
        _relayStatus = status ?? throw new ArgumentNullException(nameof(status));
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

        if (Encoding.UTF8.GetByteCount(message) + 1 > MaxLobbyChatPayloadBytes)
        {
            return Task.FromResult(false);
        }

        try
        {
            var sent = WithFileLock(
                LobbyLockPath(lobbyId),
                () => AppendLobbyChatMessageUnderLock(lobbyId, message),
                _platformOptions.LobbyOperationTimeout,
                cancellationToken);
            return Task.FromResult(sent);
        }
        catch (Exception ex) when (ex is OperationCanceledException or TimeoutException)
        {
            return Task.FromResult(false);
        }
    }

    private bool AppendLobbyChatMessageUnderLock(ulong lobbyId, string message)
    {
        var lobby = ReadJson(LobbyFilePath(lobbyId), LoopbackSteamJsonContext.Default.MockLobbyRecord);
        if (lobby is null)
        {
            return false;
        }

        var members = lobby.Members is { Count: > 0 } ? lobby.Members : [lobby.HostSteamId];
        if (!members.Contains(LocalSteamId))
        {
            return false;
        }

        var chatPath = LobbyChatFilePath(lobbyId);
        var log = ReadJson(chatPath, LoopbackSteamJsonContext.Default.MockLobbyChatLog) ?? new MockLobbyChatLog(0, []);
        var nextId = log.NextChatId + 1;
        var entries = new List<MockLobbyChatEntry>(log.Entries)
        {
            new(nextId, LocalSteamId, message),
        };
        WriteJsonAtomic(chatPath, new MockLobbyChatLog(nextId, entries), LoopbackSteamJsonContext.Default.MockLobbyChatLog);
        return true;
    }

    private void ResetLobbyObservation(ulong lobbyId, IEnumerable<ulong> initialMembers)
    {
        _observedLobbyMembers.Clear();
        foreach (var member in initialMembers)
        {
            _observedLobbyMembers.Add(member);
        }

        var existingChat = ReadJson(LobbyChatFilePath(lobbyId), LoopbackSteamJsonContext.Default.MockLobbyChatLog);
        _lastSeenChatMessageId = existingChat?.NextChatId ?? 0;
    }

    private void CaptureJoinedLobbyBaseline(ulong lobbyId)
    {
        var record = ReadJson(LobbyFilePath(lobbyId), LoopbackSteamJsonContext.Default.MockLobbyRecord);
        var members = record?.Members is { Count: > 0 }
            ? record.Members
            : record is not null
                ? [record.HostSteamId, LocalSteamId]
                : [LocalSteamId];
        ResetLobbyObservation(lobbyId, members);
    }

    private void PollActiveLobbyEvents()
    {
        var lobbyId = _activeLobbyId;
        if (lobbyId == 0)
        {
            return;
        }

        PollLobbyMemberChanges(lobbyId);
        PollLobbyChatMessages(lobbyId);
    }

    private void PollLobbyMemberChanges(ulong lobbyId)
    {
        var record = ReadJson(LobbyFilePath(lobbyId), LoopbackSteamJsonContext.Default.MockLobbyRecord);
        var currentMembers = record is null
            ? []
            : new HashSet<ulong>(record.Members is { Count: > 0 } ? record.Members : [record.HostSteamId]);

        var entered = currentMembers.Where(id => !_observedLobbyMembers.Contains(id)).Order().ToArray();
        var left = _observedLobbyMembers.Where(id => !currentMembers.Contains(id)).Order().ToArray();

        _observedLobbyMembers.Clear();
        foreach (var member in currentMembers)
        {
            _observedLobbyMembers.Add(member);
        }

        foreach (var memberId in entered)
        {
            LobbyMemberStateChanged?.Invoke(
                this,
                new SteamLobbyMemberStateChangedEventArgs(
                    lobbyId,
                    memberId,
                    memberId,
                    SteamLobbyMemberStateChange.Entered));
        }

        foreach (var memberId in left)
        {
            LobbyMemberStateChanged?.Invoke(
                this,
                new SteamLobbyMemberStateChangedEventArgs(
                    lobbyId,
                    memberId,
                    memberId,
                    SteamLobbyMemberStateChange.Left));
        }
    }

    private void PollLobbyChatMessages(ulong lobbyId)
    {
        var chatLog = ReadJson(LobbyChatFilePath(lobbyId), LoopbackSteamJsonContext.Default.MockLobbyChatLog);
        if (chatLog is null || chatLog.Entries.Count == 0)
        {
            return;
        }

        foreach (var entry in chatLog.Entries)
        {
            if (entry.ChatId <= _lastSeenChatMessageId)
            {
                continue;
            }

            _lastSeenChatMessageId = entry.ChatId;
            var payload = Encoding.UTF8.GetBytes(entry.Message);
            LobbyChatMessageReceived?.Invoke(
                this,
                new SteamLobbyChatMessageEventArgs(lobbyId, entry.SenderSteamId, entry.Message, payload, entry.ChatId));
        }
    }

    private string LobbyChatFilePath(ulong lobbyId)
    {
        return Path.Combine(_mockDir, $"lobby_{lobbyId.ToString(CultureInfo.InvariantCulture)}_chat.json");
    }

    private static SteamRelayNetworkStatus CreateSimulatedRelayStatus(
        SteamRelayNetworkAvailability availability,
        string debugMessage)
    {
        return new SteamRelayNetworkStatus(
            availability,
            availability,
            availability,
            IsPingMeasurementInProgress: availability is SteamRelayNetworkAvailability.Attempting or SteamRelayNetworkAvailability.Waiting,
            debugMessage);
    }

    /// <summary>
    ///     本机回环模拟大厅聊天单条记录。
    /// </summary>
    /// <param name="ChatId">递增聊天消息编号。</param>
    /// <param name="SenderSteamId">发送者 64 位模拟 SteamID。</param>
    /// <param name="Message">聊天文本正文。</param>
    internal sealed record MockLobbyChatEntry(int ChatId, ulong SenderSteamId, string Message);

    /// <summary>
    ///     本机回环模拟大厅聊天日志记录。
    /// </summary>
    /// <param name="NextChatId">最新已分配的聊天消息编号。</param>
    /// <param name="Entries">聊天条目列表。</param>
    internal sealed record MockLobbyChatLog(int NextChatId, List<MockLobbyChatEntry> Entries);
}
