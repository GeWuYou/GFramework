// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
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

        if (cancellationToken.IsCancellationRequested)
        {
            return new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_options.LobbyTimeoutKey));
        }

        if (!AreLobbyMetadataEntriesValid(metadata))
        {
            return new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_options.LobbyCreateFailedKey));
        }

        LeaveCurrentLobby();

        var clampedMembers = Math.Clamp(maxMembers, 2, _options.MaxLobbyMembers);
        var completion = new TaskCompletionSource<SteamLobbyOperationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var callResult = CallResult<LobbyCreated_t>.Create((payload, ioFailure) =>
            CompleteLobbyCreation(payload, ioFailure, clampedMembers, metadata, completion));

        TrackCallResult(callResult);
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
            ReleaseCallResult(callResult);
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

        if (cancellationToken.IsCancellationRequested)
        {
            return new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_options.LobbyTimeoutKey));
        }

        LeaveCurrentLobby();

        var completion = new TaskCompletionSource<SteamLobbyOperationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var callResult = CallResult<LobbyEnter_t>.Create((payload, ioFailure) =>
            CompleteLobbyJoin(payload, ioFailure, completion));

        TrackCallResult(callResult);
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
            ReleaseCallResult(callResult);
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
        if (cancellationToken.IsCancellationRequested)
        {
            return new SteamLobbyListResult(Success: false, [], LocalizedMessage.Of(_options.LobbyTimeoutKey));
        }

        var gateAcquired = false;
        CallResult<LobbyMatchList_t>? callResult = null;
        try
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(_options.LobbyOperationTimeout);

            // SteamMatchmaking 的过滤条件绑定在全局下一次 RequestLobbyList 调用上，必须串行化设置与检索。
            await _lobbyListGate.WaitAsync(timeoutCts.Token).ConfigureAwait(false);
            gateAcquired = true;
            if (!IsAvailable)
            {
                return new SteamLobbyListResult(Success: false, [], StatusNotice);
            }

            var completion = new TaskCompletionSource<SteamLobbyListResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            callResult = CallResult<LobbyMatchList_t>.Create((payload, ioFailure) =>
                CompleteLobbyListRequest(payload, ioFailure, resolvedQuery, completion));

            TrackCallResult(callResult);
            SteamworksPlatform.ApplyLobbyQueryFilters(resolvedQuery);
            callResult.Set(SteamMatchmaking.RequestLobbyList());
            return await completion.Task.WaitAsync(timeoutCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            callResult?.Cancel();
            return new SteamLobbyListResult(Success: false, [], LocalizedMessage.Of(_options.LobbyTimeoutKey));
        }
        catch (ObjectDisposedException)
        {
            callResult?.Cancel();
            return new SteamLobbyListResult(Success: false, [], StatusNotice);
        }
        finally
        {
            if (callResult is not null)
            {
                ReleaseCallResult(callResult);
            }

            if (gateAcquired)
            {
                TryReleaseLobbyListGate();
            }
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

        if (!TryApplyLobbyMetadata(lobbyId, metadata))
        {
            Log($"[Steam] UpdateLobbyMetadata had one or more rejected entries for lobby {lobbyId}.");
        }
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

    /// <summary>
    ///     校验大厅元数据键值是否满足 SteamMatchmaking 的 UTF-8 字节长度上限。
    /// </summary>
    /// <param name="metadata">待校验的大厅元数据字典。</param>
    /// <returns>全部非空键值均在限制范围内时返回 <see langword="true" />。</returns>
    internal static bool AreLobbyMetadataEntriesValid(IReadOnlyDictionary<string, string>? metadata)
    {
        if (metadata is null)
        {
            return true;
        }

        foreach (var (key, value) in metadata)
        {
            if (string.IsNullOrEmpty(key))
            {
                continue;
            }

            if (Encoding.UTF8.GetByteCount(key) > Constants.k_nMaxLobbyKeyLength)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(value) && Encoding.UTF8.GetByteCount(value) > Constants.k_cubChatMetadataMax)
            {
                return false;
            }
        }

        return true;
    }

    private void CompleteLobbyCreation(
        LobbyCreated_t payload,
        bool ioFailure,
        int clampedMembers,
        IReadOnlyDictionary<string, string>? metadata,
        TaskCompletionSource<SteamLobbyOperationResult> completion)
    {
        if (ioFailure || payload.m_eResult != EResult.k_EResultOK || payload.m_ulSteamIDLobby == 0)
        {
            completion.TrySetResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_options.LobbyCreateFailedKey)));
            return;
        }

        var lobbyId = payload.m_ulSteamIDLobby;
        var copiedMetadata = CopyMetadata(metadata);
        if (!TryApplyLobbyMetadata(lobbyId, copiedMetadata))
        {
            SteamMatchmaking.LeaveLobby(new CSteamID(lobbyId));
            completion.TrySetResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_options.LobbyCreateFailedKey)));
            return;
        }

        _activeLobbyId = lobbyId;
        SteamFriends.SetRichPresence("connect", $"{SteamEndpointAddress.ConnectLobbyToken} {lobbyId.ToString(CultureInfo.InvariantCulture)}");

        var snapshot = new SteamLobbySnapshot(lobbyId, LocalSteamId, 1, clampedMembers, copiedMetadata);
        completion.TrySetResult(new SteamLobbyOperationResult(Success: true, snapshot));
    }

    private void CompleteLobbyJoin(
        LobbyEnter_t payload,
        bool ioFailure,
        TaskCompletionSource<SteamLobbyOperationResult> completion)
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
    }

    private void CompleteLobbyListRequest(
        LobbyMatchList_t payload,
        bool ioFailure,
        SteamLobbyQueryOptions resolvedQuery,
        TaskCompletionSource<SteamLobbyListResult> completion)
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
    }

    private void TryReleaseLobbyListGate()
    {
        try
        {
            _lobbyListGate.Release();
        }
        catch (ObjectDisposedException)
        {
        }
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

    private static SteamLobbySnapshot BuildLobbySnapshot(CSteamID steamLobbyId, IReadOnlyCollection<string>? explicitKeys)
    {
        var ownerSteamId = SteamMatchmaking.GetLobbyOwner(steamLobbyId).m_SteamID;
        var memberCount = Math.Max(1, SteamMatchmaking.GetNumLobbyMembers(steamLobbyId));
        var rawLimit = SteamMatchmaking.GetLobbyMemberLimit(steamLobbyId);
        var maxMembers = rawLimit > 0 ? Math.Max(2, rawLimit) : Math.Max(2, memberCount);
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

    private static bool TryApplyLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata)
    {
        var steamLobbyId = new CSteamID(lobbyId);
        var allSucceeded = true;
        foreach (var (key, value) in metadata)
        {
            if (!string.IsNullOrEmpty(key) &&
                !SteamMatchmaking.SetLobbyData(steamLobbyId, key, value ?? string.Empty))
            {
                allSucceeded = false;
            }
        }

        return allSucceeded;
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
