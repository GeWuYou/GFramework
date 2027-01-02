// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Localization;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Steam.Leaderboards;
using GFramework.Networking.Steam.Storage;
using GFramework.Networking.Steam.Transport;
using GFramework.Networking.Steam.Ugc;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     禁用或非 Steam 自动化测试模式下使用的空操作 <see cref="ISteamPlatform" /> 实现。
/// </summary>
public sealed class NullSteamPlatform : ISteamPlatform
{
    private readonly SteamPlatformOptions _options;

    /// <summary>
    ///     创建空操作 Steam 平台实例。
    /// </summary>
    /// <param name="options">可选的平台配置（用于自定义离线本地化提示键）。</param>
    public NullSteamPlatform(SteamPlatformOptions? options = null)
    {
        _options = options ?? new SteamPlatformOptions();
        SteamPlatformOptions.Validate(_options);
        StatusNotice = LocalizedMessage.Of(_options.UnavailableNoticeKey);
    }

    /// <inheritdoc />
    public bool IsAvailable => false;

    /// <inheritdoc />
    public bool IsMockMode => false;

    /// <inheritdoc />
    public string DiagnosticsMode => "disabled";

    /// <inheritdoc />
    public SteamInitFailureKind InitFailureKind => SteamInitFailureKind.None;

    /// <inheritdoc />
    public string InitFailureDetail => string.Empty;

    /// <inheritdoc />
    public LocalizedMessage StatusNotice
    {
        get;
    }

    /// <inheritdoc />
    public ulong LocalSteamId => 0;

    /// <inheritdoc />
    public string LocalPersonaName => string.Empty;

    /// <inheritdoc />
    public ulong ActiveLobbyId => 0;

    /// <inheritdoc />
    public ISteamRemoteStorage RemoteStorage => NullSteamRemoteStorage.Instance;

    /// <inheritdoc />
    public ISteamLeaderboardClient Leaderboards => NullSteamLeaderboardClient.Instance;

    /// <inheritdoc />
    public ISteamUgcClient Ugc => NullSteamUgcClient.Instance;

    /// <inheritdoc />
    public event EventHandler<SteamLobbyJoinRequestedEventArgs>? LobbyJoinRequested
    {
        add
        {
        }
        remove
        {
        }
    }

    /// <inheritdoc />
    public event EventHandler<SteamOverlayActivatedEventArgs>? OverlayActivated
    {
        add
        {
        }
        remove
        {
        }
    }

    /// <inheritdoc />
    public event EventHandler<SteamLobbyMemberStateChangedEventArgs>? LobbyMemberStateChanged
    {
        add
        {
        }
        remove
        {
        }
    }

    /// <inheritdoc />
    public event EventHandler<SteamLobbyChatMessageEventArgs>? LobbyChatMessageReceived
    {
        add
        {
        }
        remove
        {
        }
    }

    /// <inheritdoc />
    public void Initialize()
    {
    }

    /// <inheritdoc />
    public void RunCallbacks()
    {
    }

    /// <inheritdoc />
    public void Shutdown()
    {
    }

    /// <inheritdoc />
    public void SetRichPresenceStatus(string statusKey, string? detail = null)
    {
    }

    /// <inheritdoc />
    public bool SetRichPresenceKey(string key, string? value) => false;

    /// <inheritdoc />
    public void SetRichPresenceDisplay(string displayToken, IReadOnlyDictionary<string, string>? tokens = null)
    {
    }

    /// <inheritdoc />
    public void ClearRichPresenceKeys(IEnumerable<string> keys)
    {
    }

    /// <inheritdoc />
    public void UnlockAchievement(string achievementId)
    {
    }

    /// <inheritdoc />
    public void SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds)
    {
    }

    /// <inheritdoc />
    public bool GetAchievement(string achievementId, out bool achieved)
    {
        achieved = false;
        return false;
    }

    /// <inheritdoc />
    public bool ClearAchievement(string achievementId, bool storeStats = true) => false;

    /// <inheritdoc />
    public bool IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress) => false;

    /// <inheritdoc />
    public string? GetCurrentGameLanguage() => null;

    /// <inheritdoc />
    public bool? IsLobbyMember(ulong lobbyId, ulong steamId) => null;

    /// <inheritdoc />
    public bool IsSubscribedApp(uint appId) => false;

    /// <inheritdoc />
    public bool OpenStoreOverlay(uint appId) => false;

    /// <inheritdoc />
    public bool SetStat(string statName, int value, bool storeStats = true) => false;

    /// <inheritdoc />
    public bool SetStat(string statName, float value, bool storeStats = true) => false;

    /// <inheritdoc />
    public bool TryGetStat(string statName, out int value)
    {
        value = 0;
        return false;
    }

    /// <inheritdoc />
    public bool TryGetStat(string statName, out float value)
    {
        value = 0f;
        return false;
    }

    /// <inheritdoc />
    public bool StoreStats() => false;

    /// <inheritdoc />
    public void EnsureRelayNetworkAccess()
    {
    }

    /// <inheritdoc />
    public SteamRelayNetworkStatus GetRelayNetworkStatus() => SteamRelayNetworkStatus.Unavailable;

    /// <inheritdoc />
    public Task<SteamLobbyOperationResult> CreateLobbyAsync(
        int maxMembers,
        SteamLobbyVisibility visibility,
        IReadOnlyDictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: StatusNotice));
    }

    /// <inheritdoc />
    public Task<SteamLobbyOperationResult> CreateLobbyAsync(
        int maxMembers,
        SteamLobbyVisibility visibility,
        bool initiallyJoinable,
        IReadOnlyDictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: StatusNotice));
    }

    /// <inheritdoc />
    public Task<SteamLobbyOperationResult> JoinLobbyAsync(
        ulong lobbyId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: StatusNotice));
    }

    /// <inheritdoc />
    public Task<SteamLobbyListResult> RequestPublicLobbiesAsync(
        SteamLobbyQueryOptions? query = null,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new SteamLobbyListResult(Success: false, [], StatusNotice));
    }

    /// <inheritdoc />
    public void UpdateLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata)
    {
    }

    /// <inheritdoc />
    public void SetLobbyMemberLimit(ulong lobbyId, int maxMembers)
    {
    }

    /// <inheritdoc />
    public void SetLobbyVisibility(ulong lobbyId, SteamLobbyVisibility visibility)
    {
    }

    /// <inheritdoc />
    public void SetLobbyJoinable(ulong lobbyId, bool joinable)
    {
    }

    /// <inheritdoc />
    public void LeaveLobby(ulong lobbyId)
    {
    }

    /// <inheritdoc />
    public Task<bool> SendLobbyChatMessageAsync(
        ulong lobbyId,
        string message,
        CancellationToken cancellationToken = default) => Task.FromResult(false);

    /// <inheritdoc />
    public bool OpenInviteOverlay(ulong lobbyId)
    {
        return false;
    }

    /// <inheritdoc />
    public SteamPeerTransport<TEnvelope> CreateHostTransport<TEnvelope>(
        IPacketCodec<TEnvelope> codec,
        ulong lobbyId,
        int maxClients,
        SteamPeerTransportOptions? options = null)
    {
        throw new InvalidOperationException("Steam platform is disabled.");
    }

    /// <inheritdoc />
    public SteamPeerTransport<TEnvelope> CreateClientTransport<TEnvelope>(
        IPacketCodec<TEnvelope> codec,
        ulong lobbyId,
        ulong hostSteamId,
        SteamPeerTransportOptions? options = null)
    {
        throw new InvalidOperationException("Steam platform is disabled.");
    }

    /// <inheritdoc />
    public void Dispose()
    {
    }
}
