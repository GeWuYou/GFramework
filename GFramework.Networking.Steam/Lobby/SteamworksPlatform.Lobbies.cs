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
    public Task<SteamLobbyOperationResult> CreateLobbyAsync(
        int maxMembers,
        SteamLobbyVisibility visibility,
        IReadOnlyDictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default) =>
        CreateLobbyAsync(maxMembers, visibility, initiallyJoinable: true, metadata, cancellationToken);

    /// <inheritdoc />
    public async Task<SteamLobbyOperationResult> CreateLobbyAsync(
        int maxMembers,
        SteamLobbyVisibility visibility,
        bool initiallyJoinable,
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

        var clampedMembers = Math.Clamp(maxMembers, 2, _options.MaxLobbyMembers);
        var operationToken = LobbyOwnershipCoordinator.BeginOperation();
        var completion = new TaskCompletionSource<SteamLobbyOperationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var callResult = CallResult<LobbyCreated_t>.Create((payload, ioFailure) =>
            CompleteLobbyCreation(payload, ioFailure, clampedMembers, initiallyJoinable, metadata, operationToken, completion));

        TrackCallResult(callResult);
        try
        {
            callResult.Set(SteamMatchmaking.CreateLobby(MapLobbyType(visibility), clampedMembers));
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(_options.LobbyOperationTimeout);

            // 保留调用方同步上下文，使超时取消与 CallResult 释放优先在 Steam 主线程恢复执行。
#pragma warning disable MA0004
            return await completion.Task.WaitAsync(timeoutCts.Token);
#pragma warning restore MA0004
        }
        catch (OperationCanceledException)
        {
            CancelTimedOutLobbyOperation(operationToken, callResult);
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

        var operationToken = LobbyOwnershipCoordinator.BeginOperation();
        var completion = new TaskCompletionSource<SteamLobbyOperationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var callResult = CallResult<LobbyEnter_t>.Create((payload, ioFailure) =>
            CompleteLobbyJoin(payload, ioFailure, operationToken, completion));

        TrackCallResult(callResult);
        try
        {
            callResult.Set(SteamMatchmaking.JoinLobby(new CSteamID(lobbyId)));
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(_options.LobbyOperationTimeout);

            // 保留调用方同步上下文，使超时取消与 CallResult 释放优先在 Steam 主线程恢复执行。
#pragma warning disable MA0004
            return await completion.Task.WaitAsync(timeoutCts.Token);
#pragma warning restore MA0004
        }
        catch (OperationCanceledException)
        {
            CancelTimedOutLobbyOperation(operationToken, callResult);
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
        try
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(_options.LobbyOperationTimeout);

            // SteamMatchmaking 过滤器与 RequestLobbyList 要求主线程亲和性，等待门锁后必须保留调用方同步上下文。
#pragma warning disable MA0004
            await _lobbyListGate.WaitAsync(timeoutCts.Token);
#pragma warning restore MA0004
            gateAcquired = true;
            if (!IsAvailable)
            {
                return new SteamLobbyListResult(Success: false, [], StatusNotice);
            }

            // 保留调用方同步上下文，确保内部查询超时清理与 CallResult 释放不主动切离主线程。
#pragma warning disable MA0004
            return await ExecutePublicLobbyQueryAsync(resolvedQuery, timeoutCts.Token);
#pragma warning restore MA0004
        }
        catch (OperationCanceledException)
        {
            return new SteamLobbyListResult(Success: false, [], LocalizedMessage.Of(_options.LobbyTimeoutKey));
        }
        catch (ObjectDisposedException)
        {
            return new SteamLobbyListResult(Success: false, [], StatusNotice);
        }
        finally
        {
            if (gateAcquired)
            {
                TryReleaseLobbyListGate();
            }
        }
    }

    private async Task<SteamLobbyListResult> ExecutePublicLobbyQueryAsync(
        SteamLobbyQueryOptions resolvedQuery,
        CancellationToken timeoutToken)
    {
        var completion = new TaskCompletionSource<SteamLobbyListResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var callResult = CallResult<LobbyMatchList_t>.Create((payload, ioFailure) =>
            CompleteLobbyListRequest(payload, ioFailure, resolvedQuery, completion));

        TrackCallResult(callResult);
        try
        {
            SteamworksPlatform.ApplyLobbyQueryFilters(resolvedQuery);
            callResult.Set(SteamMatchmaking.RequestLobbyList());

            // 保留调用方同步上下文，并在无同步上下文时由 CancelCallResult / ReleaseCallResult 封送回主线程。
#pragma warning disable MA0004
            return await completion.Task.WaitAsync(timeoutToken);
#pragma warning restore MA0004
        }
        catch
        {
            CancelCallResult(callResult);
            throw;
        }
        finally
        {
            ReleaseCallResult(callResult);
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
        _lobbyOwnership.TryReleaseActiveLobby(lobbyId, RestoreRichPresenceWithoutLobby);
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

    /// <inheritdoc />
    public bool? IsLobbyMember(ulong lobbyId, ulong steamId)
    {
        if (!IsAvailable || lobbyId == 0 || steamId == 0)
        {
            return null;
        }

        try
        {
            var lobby = new CSteamID(lobbyId);
            var count = SteamMatchmaking.GetNumLobbyMembers(lobby);
            for (var index = 0; index < count; index++)
            {
                if (SteamMatchmaking.GetLobbyMemberByIndex(lobby, index).m_SteamID == steamId)
                {
                    return true;
                }
            }

            return false;
        }
        catch (Exception ex)
        {
            Log($"[Steam] IsLobbyMember({lobbyId}, {steamId}) ignored error: {ex.Message}");
            return null;
        }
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
        bool initiallyJoinable,
        IReadOnlyDictionary<string, string>? metadata,
        LobbyOperationToken operationToken,
        TaskCompletionSource<SteamLobbyOperationResult> completion)
    {
        if (ioFailure || payload.m_eResult != EResult.k_EResultOK || payload.m_ulSteamIDLobby == 0)
        {
            completion.TrySetResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_options.LobbyCreateFailedKey)));
            return;
        }

        var lobbyId = payload.m_ulSteamIDLobby;
        if (_lobbyOwnership.IsCanceled(operationToken))
        {
            SteamMatchmaking.LeaveLobby(new CSteamID(lobbyId));
            completion.TrySetResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_options.LobbyTimeoutKey)));
            return;
        }

        if (!initiallyJoinable)
        {
            SteamMatchmaking.SetLobbyJoinable(new CSteamID(lobbyId), bLobbyJoinable: false);
        }

        var copiedMetadata = CopyMetadata(metadata);
        if (!TryApplyLobbyMetadata(lobbyId, copiedMetadata))
        {
            SteamMatchmaking.LeaveLobby(new CSteamID(lobbyId));
            completion.TrySetResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_options.LobbyCreateFailedKey)));
            return;
        }

        if (!_lobbyOwnership.TryCommitOperation(operationToken, lobbyId, out var displacedLobbyId, () => SetLobbyConnectRichPresence(lobbyId)))
        {
            SteamMatchmaking.LeaveLobby(new CSteamID(lobbyId));
            completion.TrySetResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_options.LobbyTimeoutKey)));
            return;
        }

        if (displacedLobbyId != 0 && displacedLobbyId != lobbyId)
        {
            SteamMatchmaking.LeaveLobby(new CSteamID(displacedLobbyId));
        }

        var snapshot = new SteamLobbySnapshot(lobbyId, LocalSteamId, 1, clampedMembers, copiedMetadata);
        completion.TrySetResult(new SteamLobbyOperationResult(Success: true, snapshot));
    }

    private void CompleteLobbyJoin(
        LobbyEnter_t payload,
        bool ioFailure,
        LobbyOperationToken operationToken,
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
        if (_lobbyOwnership.IsCanceled(operationToken))
        {
            SteamMatchmaking.LeaveLobby(new CSteamID(joinedId));
            completion.TrySetResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_options.LobbyTimeoutKey)));
            return;
        }

        var steamLobbyId = new CSteamID(joinedId);
        var snapshot = BuildLobbySnapshot(steamLobbyId, _options.LobbyMetadataKeys);

        if (!_lobbyOwnership.TryCommitOperation(operationToken, joinedId, out var displacedLobbyId, () => SetLobbyConnectRichPresence(joinedId)))
        {
            SteamMatchmaking.LeaveLobby(new CSteamID(joinedId));
            completion.TrySetResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_options.LobbyTimeoutKey)));
            return;
        }

        if (displacedLobbyId != 0 && displacedLobbyId != joinedId)
        {
            SteamMatchmaking.LeaveLobby(new CSteamID(displacedLobbyId));
        }

        completion.TrySetResult(new SteamLobbyOperationResult(Success: true, snapshot));
    }

    private void CancelTimedOutLobbyOperation<TCallResult>(LobbyOperationToken operationToken, CallResult<TCallResult> callResult)
        where TCallResult : struct
    {
        var shouldRestoreRichPresence = false;
        var ownedLateLobbyId = _lobbyOwnership.CancelOperation(
            operationToken,
            out var cancelGeneration,
            () => shouldRestoreRichPresence = true);
        CancelCallResult(callResult);

        if (ownedLateLobbyId == 0 && !shouldRestoreRichPresence)
        {
            return;
        }

        // 无同步上下文环境下超时可能恢复在线程池上，所有原生退房与 Rich Presence 恢复必须封送回 Steam 主线程。
        _mainThreadDispatcher.InvokeOrEnqueue(() =>
        {
            if (!IsAvailable)
            {
                return;
            }

            // 校验会话代次：若取消入队后并发新会话重新加入了同一大厅，则禁止延迟退房误退新会话。
            if (ownedLateLobbyId != 0 && _lobbyOwnership.ShouldLeaveCanceledLobby(ownedLateLobbyId, cancelGeneration))
            {
                SteamMatchmaking.LeaveLobby(new CSteamID(ownedLateLobbyId));
            }

            // 仅在仍处于取消代次且无新活跃大厅时恢复 Rich Presence，防止延迟清理误清空新大厅 connect 字段。
            if (shouldRestoreRichPresence && _lobbyOwnership.IsAtGeneration(cancelGeneration) && ActiveLobbyId == 0)
            {
                RestoreRichPresenceWithoutLobby();
            }
        });
    }

    private static void SetLobbyConnectRichPresence(ulong lobbyId)
    {
        SteamFriends.SetRichPresence("connect", $"{SteamEndpointAddress.ConnectLobbyToken} {lobbyId.ToString(CultureInfo.InvariantCulture)}");
    }

    private static void RestoreRichPresenceWithoutLobby()
    {
        // 非破坏性移除 connect 字段，避免 ClearRichPresence 误清 steam_display、status 或自定义令牌键。
        SteamFriends.SetRichPresence(SteamRichPresenceHelper.ConnectKey, pchValue: null);
    }

    /// <summary>
    ///     代表单次异步大厅创建或加入操作的所有权令牌，与 <see cref="LobbyOwnershipCoordinator" /> 配合避免并发重试误退新会话。
    /// </summary>
    internal sealed class LobbyOperationToken
    {
        /// <summary>该操作是否已被调用方取消或超时。</summary>
        internal bool Canceled;

        /// <summary>该操作已提交的大厅标识；未提交或已释放时为 0。</summary>
        internal ulong CommittedLobbyId;

        /// <summary>该操作提交时获得的单调会话代次。</summary>
        internal long CommittedGeneration;
    }

    /// <summary>
    ///     平台级活跃大厅所有权协调器：通过单调会话代次协调异步提交、超时取消与显式退房，
    ///     既防止晚到回调遗留幽灵大厅，也避免旧超时清理误退并发建立的新大厅会话。
    /// </summary>
    internal sealed class LobbyOwnershipCoordinator
    {
        private readonly Lock _syncRoot = new();
        private ulong _activeLobbyId;
        private long _generation;

        /// <summary>获取当前活跃大厅标识。</summary>
        internal ulong ActiveLobbyId
        {
            get
            {
                lock (_syncRoot)
                {
                    return _activeLobbyId;
                }
            }
        }

        /// <summary>开始一次新的异步大厅操作并分配独立令牌。</summary>
        /// <returns>新的操作令牌。</returns>
        internal static LobbyOperationToken BeginOperation() => new();

        /// <summary>查询指定操作令牌是否已被取消。</summary>
        /// <param name="token">待查询的操作令牌。</param>
        /// <returns>已取消返回 <see langword="true" />。</returns>
        internal bool IsCanceled(LobbyOperationToken token)
        {
            lock (_syncRoot)
            {
                return token.Canceled;
            }
        }

        /// <summary>
        ///     在令牌未被取消的前提下原子提交活跃大厅并分配新会话代次。
        /// </summary>
        /// <param name="token">本次操作令牌。</param>
        /// <param name="lobbyId">已创建或已加入的大厅标识。</param>
        /// <param name="displacedLobbyId">若本次提交覆盖了另一未退出的不同活跃大厅，则输出需由调用方离开的旧大厅标识；否则为 0。</param>
        /// <param name="onCommitted">提交成功时在互斥区内执行的可选状态同步回调。</param>
        /// <returns>成功取得提交所有权返回 <see langword="true" />；若令牌已取消返回 <see langword="false" />。</returns>
        internal bool TryCommitOperation(
            LobbyOperationToken token,
            ulong lobbyId,
            out ulong displacedLobbyId,
            Action? onCommitted = null)
        {
            lock (_syncRoot)
            {
                if (token.Canceled)
                {
                    displacedLobbyId = 0;
                    return false;
                }

                displacedLobbyId = _activeLobbyId != 0 && _activeLobbyId != lobbyId ? _activeLobbyId : 0;
                _activeLobbyId = lobbyId;
                _generation++;
                token.CommittedLobbyId = lobbyId;
                token.CommittedGeneration = _generation;
                onCommitted?.Invoke();
                return true;
            }
        }

        /// <summary>
        ///     标记操作已取消；仅当当前活跃大厅仍归属本次操作代次时才释放活跃状态并返回需退出的大厅标识。
        /// </summary>
        /// <param name="token">待取消的操作令牌。</param>
        /// <param name="onReleased">确认释放当前活跃大厅时在互斥区内执行的可选回调。</param>
        /// <returns>仍归属本操作且需退出的大厅标识；若未提交或已被更新会话接管则返回 0。</returns>
        internal ulong CancelOperation(LobbyOperationToken token, Action? onReleased = null) =>
            CancelOperation(token, out _, onReleased);

        /// <summary>
        ///     标记操作已取消并输出取消生效时的会话代次，供延迟至主线程执行的退房清理校验所有权代次。
        /// </summary>
        /// <param name="token">待取消的操作令牌。</param>
        /// <param name="cancelGeneration">输出取消操作完成时的单调会话代次。</param>
        /// <param name="onReleased">确认释放当前活跃大厅时在互斥区内执行的可选回调。</param>
        /// <returns>仍归属本操作且需退出的大厅标识；若未提交或已被更新会话接管则返回 0。</returns>
        internal ulong CancelOperation(
            LobbyOperationToken token,
            out long cancelGeneration,
            Action? onReleased = null)
        {
            lock (_syncRoot)
            {
                token.Canceled = true;
                var lobbyId = token.CommittedLobbyId;
                var generation = token.CommittedGeneration;
                token.CommittedLobbyId = 0;
                token.CommittedGeneration = 0;

                if (lobbyId != 0 && _activeLobbyId == lobbyId && _generation == generation)
                {
                    _activeLobbyId = 0;
                    _generation++;
                    cancelGeneration = _generation;
                    onReleased?.Invoke();
                    return lobbyId;
                }

                cancelGeneration = _generation;
                return 0;
            }
        }

        /// <summary>
        ///     检查延迟执行的主线程退房清理是否仍应离开 <paramref name="lobbyId" />：
        ///     若取消后已有更新代次的并发会话重新加入同一大厅，则返回 <see langword="false" /> 以防误退新会话。
        /// </summary>
        /// <param name="lobbyId">待离开的大厅标识。</param>
        /// <param name="cancelGeneration">取消操作生效时记录的会话代次。</param>
        /// <returns>可安全离开该大厅返回 <see langword="true" />；已被更新代次重新接管同一大厅返回 <see langword="false" />。</returns>
        internal bool ShouldLeaveCanceledLobby(ulong lobbyId, long cancelGeneration)
        {
            lock (_syncRoot)
            {
                return _activeLobbyId != lobbyId || _generation == cancelGeneration;
            }
        }

        /// <summary>
        ///     检查协调器当前是否仍停留在指定会话代次。
        /// </summary>
        /// <param name="generation">期望比对的会话代次。</param>
        /// <returns>当前代次一致返回 <see langword="true" />。</returns>
        internal bool IsAtGeneration(long generation)
        {
            lock (_syncRoot)
            {
                return _generation == generation;
            }
        }

        /// <summary>
        ///     显式离开大厅时尝试释放匹配的活跃大厅记录并推进会话代次。
        /// </summary>
        /// <param name="lobbyId">目标大厅标识。</param>
        /// <param name="onReleased">活跃大厅匹配并被清除时在互斥区内执行的可选回调。</param>
        /// <returns>匹配并清除当前活跃大厅返回 <see langword="true" />。</returns>
        internal bool TryReleaseActiveLobby(ulong lobbyId, Action? onReleased = null)
        {
            lock (_syncRoot)
            {
                if (_activeLobbyId != lobbyId)
                {
                    return false;
                }

                _activeLobbyId = 0;
                _generation++;
                onReleased?.Invoke();
                return true;
            }
        }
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
        var activeLobbyId = ActiveLobbyId;
        if (activeLobbyId != 0)
        {
            LeaveLobby(activeLobbyId);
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
            if (lobbyId == 0 || (query.ExcludeActiveLobby && lobbyId == ActiveLobbyId))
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
        return visibility switch
        {
            SteamLobbyVisibility.Public => ELobbyType.k_ELobbyTypePublic,
            SteamLobbyVisibility.Private => ELobbyType.k_ELobbyTypePrivate,
            _ => ELobbyType.k_ELobbyTypeFriendsOnly,
        };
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
