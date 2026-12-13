// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Localization;
using Steamworks;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     <see cref="SteamworksPlatform" /> 的 SteamMatchmaking 大厅创建、加入、公开房间检索与元数据维护层。
/// </summary>
public sealed partial class SteamworksPlatform
{
    private const int LobbyDataKeyBufferSize = 256;
    private const int LobbyDataValueBufferSize = 8192;

    /// <inheritdoc />
    public async Task<SteamLobbyOperationResult> CreateLobbyAsync(
        int maxMembers,
        SteamLobbyVisibility visibility,
        IReadOnlyDictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        if (!IsAvailable)
        {
            return new SteamLobbyOperationResult(Success: false, Error: StatusNotice);
        }

        LeaveCurrentLobby();

        var clampedMembers = Math.Clamp(maxMembers, 2, _options.MaxLobbyMembers);
        var completion = new TaskCompletionSource<SteamLobbyOperationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var callResult = CallResult<LobbyCreated_t>.Create((payload, ioFailure) =>
        {
            if (ioFailure || payload.m_eResult != EResult.k_EResultOK || payload.m_ulSteamIDLobby == 0)
            {
                completion.TrySetResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_options.LobbyCreateFailedKey)));
                return;
            }

            var lobbyId = payload.m_ulSteamIDLobby;
            _activeLobbyId = lobbyId;
            var copiedMetadata = CopyMetadata(metadata);
            ApplyLobbyMetadata(lobbyId, copiedMetadata);
            SteamFriends.SetRichPresence("connect", $"{SteamEndpointAddress.ConnectLobbyToken} {lobbyId.ToString(CultureInfo.InvariantCulture)}");

            var snapshot = new SteamLobbySnapshot(lobbyId, LocalSteamId, 1, clampedMembers, copiedMetadata);
            completion.TrySetResult(new SteamLobbyOperationResult(Success: true, snapshot));
        });

        _activeCallResults.Add(callResult);
        try
        {
            callResult.Set(SteamMatchmaking.CreateLobby(MapLobbyType(visibility), clampedMembers));
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(_options.LobbyOperationTimeout);
            return await completion.Task.WaitAsync(timeoutCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            callResult.Cancel();
            return new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_options.LobbyTimeoutKey));
        }
        finally
        {
            _activeCallResults.Remove(callResult);
            callResult.Dispose();
        }
    }

    /// <inheritdoc />
    public async Task<SteamLobbyOperationResult> JoinLobbyAsync(
        ulong lobbyId,
        CancellationToken cancellationToken = default)
    {
        if (!IsAvailable)
        {
            return new SteamLobbyOperationResult(Success: false, Error: StatusNotice);
        }

        if (lobbyId == 0)
        {
            return new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_options.LobbyInvalidKey));
        }

        LeaveCurrentLobby();

        var completion = new TaskCompletionSource<SteamLobbyOperationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var callResult = CallResult<LobbyEnter_t>.Create((payload, ioFailure) =>
        {
            var response = (EChatRoomEnterResponse)payload.m_EChatRoomEnterResponse;
            if (ioFailure || response != EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess || payload.m_ulSteamIDLobby == 0)
            {
                var errorKey = response == EChatRoomEnterResponse.k_EChatRoomEnterResponseFull
                    ? _options.LobbyFullKey
                    : _options.LobbyJoinFailedKey;
                completion.TrySetResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(errorKey)));
                return;
            }

            var joinedId = payload.m_ulSteamIDLobby;
            var steamLobbyId = new CSteamID(joinedId);
            var snapshot = BuildLobbySnapshot(steamLobbyId, _options.LobbyMetadataKeys);

            _activeLobbyId = joinedId;
            SteamFriends.SetRichPresence("connect", $"{SteamEndpointAddress.ConnectLobbyToken} {joinedId.ToString(CultureInfo.InvariantCulture)}");
            completion.TrySetResult(new SteamLobbyOperationResult(Success: true, snapshot));
        });

        _activeCallResults.Add(callResult);
        try
        {
            callResult.Set(SteamMatchmaking.JoinLobby(new CSteamID(lobbyId)));
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(_options.LobbyOperationTimeout);
            return await completion.Task.WaitAsync(timeoutCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            callResult.Cancel();
            return new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_options.LobbyTimeoutKey));
        }
        finally
        {
            _activeCallResults.Remove(callResult);
            callResult.Dispose();
        }
    }

    /// <inheritdoc />
    public async Task<SteamLobbyListResult> RequestPublicLobbiesAsync(
        SteamLobbyQueryOptions? query = null,
        CancellationToken cancellationToken = default)
    {
        if (!IsAvailable)
        {
            return new SteamLobbyListResult(Success: false, [], StatusNotice);
        }

        var resolvedQuery = query ?? new SteamLobbyQueryOptions();
        SteamLobbyQueryOptions.Validate(resolvedQuery);

        var completion = new TaskCompletionSource<SteamLobbyListResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var callResult = CallResult<LobbyMatchList_t>.Create((payload, ioFailure) =>
        {
            if (ioFailure)
            {
                completion.TrySetResult(new SteamLobbyListResult(
                    Success: false,
                    [],
                    LocalizedMessage.Of(_options.LobbyListFailedKey)));
                return;
            }

            var lobbies = ParseMatchedLobbies((int)payload.m_nLobbiesMatching, resolvedQuery);
            completion.TrySetResult(new SteamLobbyListResult(Success: true, lobbies));
        });

        _activeCallResults.Add(callResult);
        try
        {
            SteamworksPlatform.ApplyLobbyQueryFilters(resolvedQuery);
            callResult.Set(SteamMatchmaking.RequestLobbyList());
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(_options.LobbyOperationTimeout);
            return await completion.Task.WaitAsync(timeoutCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            callResult.Cancel();
            return new SteamLobbyListResult(
                Success: false,
                [],
                LocalizedMessage.Of(_options.LobbyTimeoutKey));
        }
        finally
        {
            _activeCallResults.Remove(callResult);
            callResult.Dispose();
        }
    }

    /// <inheritdoc />
    public void UpdateLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        if (!IsAvailable || lobbyId == 0)
        {
            return;
        }

        ApplyLobbyMetadata(lobbyId, metadata);
    }

    /// <inheritdoc />
    public void SetLobbyMemberLimit(ulong lobbyId, int maxMembers)
    {
        if (!IsAvailable || lobbyId == 0)
        {
            return;
        }

        SteamMatchmaking.SetLobbyMemberLimit(new CSteamID(lobbyId), Math.Clamp(maxMembers, 2, _options.MaxLobbyMembers));
    }

    /// <inheritdoc />
    public void SetLobbyVisibility(ulong lobbyId, SteamLobbyVisibility visibility)
    {
        if (!IsAvailable || lobbyId == 0)
        {
            return;
        }

        SteamMatchmaking.SetLobbyType(new CSteamID(lobbyId), MapLobbyType(visibility));
    }

    /// <inheritdoc />
    public void SetLobbyJoinable(ulong lobbyId, bool joinable)
    {
        if (!IsAvailable || lobbyId == 0)
        {
            return;
        }

        SteamMatchmaking.SetLobbyJoinable(new CSteamID(lobbyId), joinable);
    }

    /// <inheritdoc />
    public void LeaveLobby(ulong lobbyId)
    {
        if (!IsAvailable || lobbyId == 0)
        {
            return;
        }

        SteamMatchmaking.LeaveLobby(new CSteamID(lobbyId));
        if (_activeLobbyId == lobbyId)
        {
            _activeLobbyId = 0;
            SteamFriends.ClearRichPresence();
            if (!string.IsNullOrWhiteSpace(_richPresenceStatus))
            {
                SteamFriends.SetRichPresence("status", _richPresenceStatus);
            }
        }
    }

    /// <inheritdoc />
    public bool OpenInviteOverlay(ulong lobbyId)
    {
        if (!IsAvailable || lobbyId == 0)
        {
            return false;
        }

        SteamFriends.ActivateGameOverlayInviteDialog(new CSteamID(lobbyId));
        return true;
    }

    private void LeaveCurrentLobby()
    {
        if (_activeLobbyId != 0)
        {
            LeaveLobby(_activeLobbyId);
        }
    }

    private static void ApplyLobbyQueryFilters(SteamLobbyQueryOptions query)
    {
        if (query.StringFilters is not null)
        {
            foreach (var (key, value) in query.StringFilters)
            {
                if (!string.IsNullOrWhiteSpace(key))
                {
                    SteamMatchmaking.AddRequestLobbyListStringFilter(
                        key,
                        value ?? string.Empty,
                        ELobbyComparison.k_ELobbyComparisonEqual);
                }
            }
        }

        if (query.MinimumAvailableSlots > 0)
        {
            SteamMatchmaking.AddRequestLobbyListFilterSlotsAvailable(query.MinimumAvailableSlots);
        }

        SteamMatchmaking.AddRequestLobbyListDistanceFilter(MapDistanceFilter(query.DistanceFilter));
        SteamMatchmaking.AddRequestLobbyListResultCountFilter(query.MaxResults);
    }

    private List<SteamLobbySnapshot> ParseMatchedLobbies(int count, SteamLobbyQueryOptions query)
    {
        var result = new List<SteamLobbySnapshot>(Math.Max(0, count));
        var keys = query.MetadataKeys ?? _options.LobbyMetadataKeys;
        for (var index = 0; index < count; index++)
        {
            var steamLobbyId = SteamMatchmaking.GetLobbyByIndex(index);
            var lobbyId = steamLobbyId.m_SteamID;
            if (lobbyId == 0 || (query.ExcludeActiveLobby && lobbyId == _activeLobbyId))
            {
                continue;
            }

            var snapshot = BuildLobbySnapshot(steamLobbyId, keys);
            if (query.ExcludeSelfHosted && snapshot.OwnerSteamId == LocalSteamId)
            {
                continue;
            }

            if (query.MinimumAvailableSlots > 0 && snapshot.MaxMembers - snapshot.MemberCount < query.MinimumAvailableSlots)
            {
                continue;
            }

            result.Add(snapshot);
        }

        return result;
    }

    private SteamLobbySnapshot BuildLobbySnapshot(CSteamID steamLobbyId, IReadOnlyCollection<string>? explicitKeys)
    {
        var ownerSteamId = SteamMatchmaking.GetLobbyOwner(steamLobbyId).m_SteamID;
        var memberCount = Math.Max(1, SteamMatchmaking.GetNumLobbyMembers(steamLobbyId));
        var rawLimit = SteamMatchmaking.GetLobbyMemberLimit(steamLobbyId);
        var maxMembers = rawLimit > 0 ? Math.Clamp(rawLimit, 2, _options.MaxLobbyMembers) : Math.Max(2, memberCount);
        var metadata = ReadLobbyDataDictionary(steamLobbyId, explicitKeys);
        return new SteamLobbySnapshot(steamLobbyId.m_SteamID, ownerSteamId, memberCount, maxMembers, metadata);
    }

    private static Dictionary<string, string> ReadLobbyDataDictionary(
        CSteamID steamLobbyId,
        IReadOnlyCollection<string>? explicitKeys)
    {
        var data = new Dictionary<string, string>(StringComparer.Ordinal);
        var count = SteamMatchmaking.GetLobbyDataCount(steamLobbyId);
        for (var index = 0; index < count; index++)
        {
            if (SteamMatchmaking.GetLobbyDataByIndex(
                    steamLobbyId,
                    index,
                    out var key,
                    LobbyDataKeyBufferSize,
                    out var value,
                    LobbyDataValueBufferSize) &&
                !string.IsNullOrEmpty(key))
            {
                data[key] = value ?? string.Empty;
            }
        }

        if (explicitKeys is not null)
        {
            foreach (var key in explicitKeys)
            {
                if (!string.IsNullOrEmpty(key) && !data.ContainsKey(key))
                {
                    data[key] = SteamMatchmaking.GetLobbyData(steamLobbyId, key) ?? string.Empty;
                }
            }
        }

        return data;
    }

    private static Dictionary<string, string> CopyMetadata(IReadOnlyDictionary<string, string>? metadata)
    {
        var copy = new Dictionary<string, string>(StringComparer.Ordinal);
        if (metadata is null)
        {
            return copy;
        }

        foreach (var (key, value) in metadata)
        {
            if (!string.IsNullOrEmpty(key))
            {
                copy[key] = value ?? string.Empty;
            }
        }

        return copy;
    }

    private static void ApplyLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata)
    {
        var steamLobbyId = new CSteamID(lobbyId);
        foreach (var (key, value) in metadata)
        {
            if (!string.IsNullOrEmpty(key))
            {
                SteamMatchmaking.SetLobbyData(steamLobbyId, key, value ?? string.Empty);
            }
        }
    }

    private static ELobbyType MapLobbyType(SteamLobbyVisibility visibility)
    {
        return visibility == SteamLobbyVisibility.Public
            ? ELobbyType.k_ELobbyTypePublic
            : ELobbyType.k_ELobbyTypeFriendsOnly;
    }

    private static ELobbyDistanceFilter MapDistanceFilter(SteamLobbyDistanceFilter filter)
    {
        return filter switch
        {
            SteamLobbyDistanceFilter.Close => ELobbyDistanceFilter.k_ELobbyDistanceFilterClose,
            SteamLobbyDistanceFilter.Default => ELobbyDistanceFilter.k_ELobbyDistanceFilterDefault,
            SteamLobbyDistanceFilter.Far => ELobbyDistanceFilter.k_ELobbyDistanceFilterFar,
            _ => ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide,
        };
    }
}
