// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GFramework.Core.Abstractions.Localization;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Steam.Leaderboards;
using GFramework.Networking.Steam.Native;
using GFramework.Networking.Steam.Storage;
using GFramework.Networking.Steam.Transport;
using GFramework.Networking.Steam.Ugc;
using Steamworks;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     生产环境 Steamworks 联机平台服务（基于 <c>Steamworks.NET.AnyCPU</c> / SDK v1.62）：
///     负责 SteamAPI 生命周期、回调泵取、Rich Presence、成就同步与 Valve SDR 对等传输构造。
/// </summary>
public sealed partial class SteamworksPlatform : ISteamPlatform
{
    private readonly SteamPlatformOptions _options;
    private readonly Action _shutdownSteamApi;
    private readonly Action<string, string?> _setNativeRichPresence;
    private readonly List<SteamworksSocketsBackend> _activeBackends = [];
    private readonly Dictionary<SteamworksSocketsBackend, Action> _activeTransportClosers = [];
    private readonly ConcurrentDictionary<IDisposable, byte> _activeCallResults = new();
    private readonly SemaphoreSlim _lobbyListGate = new(1, 1);
    private readonly LobbyOwnershipCoordinator _lobbyOwnership = new();
    private readonly SteamMainThreadDispatcher _mainThreadDispatcher = new();
    private readonly SteamworksRemoteStorage _remoteStorage;
    private readonly SteamworksLeaderboardClient _leaderboards;
    private readonly SteamworksUgcClient _ugc;
    private Callback<GameLobbyJoinRequested_t>? _lobbyJoinRequestedCallback;
    private Callback<GameRichPresenceJoinRequested_t>? _richPresenceJoinRequestedCallback;
    private Callback<SteamNetConnectionStatusChangedCallback_t>? _connectionStatusChangedCallback;
    private Callback<GameOverlayActivated_t>? _overlayActivatedCallback;
    private Callback<LobbyChatUpdate_t>? _lobbyChatUpdateCallback;
    private Callback<LobbyChatMsg_t>? _lobbyChatMsgCallback;

    private bool _initialized;
    private bool _disposed;
    private string? _richPresenceStatus;

    /// <summary>
    ///     使用可选配置创建生产 Steamworks 平台实例。
    /// </summary>
    /// <param name="options">可选平台配置项。</param>
    public SteamworksPlatform(SteamPlatformOptions? options = null)
        : this(options, static () => SteamAPI.Shutdown())
    {
    }

    /// <summary>
    ///     使用可替换的原生关闭委托创建平台实例，供纯内存单元测试验证关闭顺序、预初始化状态冲刷与后端失效语义。
    /// </summary>
    /// <param name="options">可选平台配置项。</param>
    /// <param name="shutdownSteamApi">在资源清理完成后调用的底层关闭动作。</param>
    /// <param name="setNativeRichPresence">可选的底层 Rich Presence 写入委托；留空时调用原生 <c>SteamFriends.SetRichPresence</c>。</param>
    internal SteamworksPlatform(
        SteamPlatformOptions? options,
        Action shutdownSteamApi,
        Action<string, string?>? setNativeRichPresence = null)
    {
        _options = options ?? new SteamPlatformOptions();
        SteamPlatformOptions.Validate(_options);
        _shutdownSteamApi = shutdownSteamApi ?? throw new ArgumentNullException(nameof(shutdownSteamApi));
        _setNativeRichPresence = setNativeRichPresence ?? (static (key, value) => SteamFriends.SetRichPresence(key, value));
        _remoteStorage = new SteamworksRemoteStorage(() => IsAvailable, Log, _mainThreadDispatcher, _options.LobbyOperationTimeout);
        _leaderboards = new SteamworksLeaderboardClient(() => IsAvailable, _options.LobbyOperationTimeout, Log, _mainThreadDispatcher);
        _ugc = new SteamworksUgcClient(() => IsAvailable, _options.LobbyOperationTimeout, Log, _mainThreadDispatcher);
        StatusNotice = LocalizedMessage.Of(_options.UnavailableNoticeKey);
    }

    /// <inheritdoc />
    public bool IsAvailable => _initialized && !_disposed;

    /// <inheritdoc />
    public bool IsMockMode => false;

    /// <inheritdoc />
    public string DiagnosticsMode => IsAvailable ? "native" : "disabled";

    /// <inheritdoc />
    public SteamInitFailureKind InitFailureKind { get; private set; } = SteamInitFailureKind.None;

    /// <inheritdoc />
    public string InitFailureDetail { get; private set; } = string.Empty;

    /// <inheritdoc />
    public LocalizedMessage StatusNotice
    {
        get; private set;
    }

    /// <inheritdoc />
    public ulong LocalSteamId
    {
        get; private set;
    }

    /// <inheritdoc />
    public string LocalPersonaName { get; private set; } = string.Empty;

    /// <inheritdoc />
    public ulong ActiveLobbyId => _lobbyOwnership.ActiveLobbyId;

    /// <inheritdoc />
    public ISteamRemoteStorage RemoteStorage => _remoteStorage;

    /// <inheritdoc />
    public ISteamLeaderboardClient Leaderboards => _leaderboards;

    /// <inheritdoc />
    public ISteamUgcClient Ugc => _ugc;

    /// <inheritdoc />
    public event EventHandler<SteamLobbyJoinRequestedEventArgs>? LobbyJoinRequested;

    /// <inheritdoc />
    public event EventHandler<SteamOverlayActivatedEventArgs>? OverlayActivated;

    /// <inheritdoc />
    public event EventHandler<SteamLobbyMemberStateChangedEventArgs>? LobbyMemberStateChanged;

    /// <inheritdoc />
    public event EventHandler<SteamLobbyChatMessageEventArgs>? LobbyChatMessageReceived;

    /// <inheritdoc />
    public void Initialize()
    {
        if (_disposed || _initialized)
        {
            return;
        }

        try
        {
            SteamworksNativeResolver.EnsureRegistered(_options.AdditionalNativeSearchRoots);
            if (_options.RequireSteamRestart &&
                _options.RestartAppId > 0 &&
                SteamAPI.RestartAppIfNecessary(new AppId_t(_options.RestartAppId)))
            {
                SetInitFailure(SteamInitFailureKind.RestartRequired, string.Empty);
                return;
            }

            var result = SteamAPI.InitEx(out var errorMessage);
            if (result != ESteamAPIInitResult.k_ESteamAPIInitResult_OK)
            {
                Log($"[Steam] Steamworks unavailable ({result}): {errorMessage}");
                var failureKind = MapInitFailureKind(result);
                SetInitFailure(failureKind, errorMessage);
                return;
            }

            SteamNetworkingUtils.InitRelayNetworkAccess();
            LocalSteamId = SteamUser.GetSteamID().m_SteamID;
            LocalPersonaName = SteamFriends.GetPersonaName() ?? string.Empty;

            // 将回调对象保存在实例字段中，避免被 GC 提前回收导致底层事件丢失。
            RegisterNativeCallbacks();

            // 绑定初始化所在主线程，确保后续异步大厅超时/释放清理始终回到主线程执行原生 Steamworks 调用。
            _mainThreadDispatcher.BindCurrentThread();
            _initialized = true;
            FlushPendingRichPresenceStatus();
            InitFailureKind = SteamInitFailureKind.None;
            InitFailureDetail = string.Empty;
            StatusNotice = LocalizedMessage.Of(_options.ReadyNoticeKey, LocalPersonaName);
            Log($"[Steam] Steamworks initialized for user '{LocalPersonaName}' ({LocalSteamId}).");
        }
        catch (Exception ex) when (ex is DllNotFoundException or TypeInitializationException or BadImageFormatException or EntryPointNotFoundException)
        {
            var detail = ex.InnerException is { } inner
                ? $"{ex.GetType().Name}: {ex.Message} -> {inner.GetType().Name}: {inner.Message}"
                : $"{ex.GetType().Name}: {ex.Message}";
            Log($"[Steam] Native Steamworks binary not loaded; falling back to offline mode ({detail}).");
            SetInitFailure(SteamInitFailureKind.NativeLoadFailed, detail);
        }
        catch (Exception ex)
        {
            var detail = $"{ex.GetType().Name}: {ex.Message}";
            Log($"[Steam] Steamworks initialization skipped ({detail}).");
            SetInitFailure(SteamInitFailureKind.Failed, detail);
        }
    }

    /// <inheritdoc />
    public void RunCallbacks()
    {
        if (!IsAvailable)
        {
            return;
        }

        // 先在主线程排空可能由后台超时恢复入队的原生清理动作，再泵取新的 Steamworks 回调。
        DrainMainThreadActions();
        SteamAPI.RunCallbacks();
    }

    /// <inheritdoc />
    public void SetRichPresenceStatus(string statusKey, string? detail = null)
    {
        _richPresenceStatus = string.IsNullOrWhiteSpace(detail) ? statusKey : $"{statusKey}: {detail}";
        if (!IsAvailable || string.IsNullOrWhiteSpace(_richPresenceStatus))
        {
            return;
        }

        try
        {
            _setNativeRichPresence("status", _richPresenceStatus);
        }
        catch (Exception ex)
        {
            Log($"[Steam] SetRichPresenceStatus ignored error: {ex.Message}");
        }
    }

    /// <inheritdoc />
    public void UnlockAchievement(string achievementId)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(achievementId))
        {
            return;
        }

        try
        {
            if (SteamUserStats.GetAchievement(achievementId, out var achieved) && achieved)
            {
                return;
            }

            if (SteamUserStats.SetAchievement(achievementId))
            {
                SteamUserStats.StoreStats();
            }
        }
        catch (Exception ex)
        {
            Log($"[Steam] UnlockAchievement('{achievementId}') ignored error: {ex.Message}");
        }
    }

    /// <inheritdoc />
    public void SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds)
    {
        if (!IsAvailable || achievementIds is null || achievementIds.Count == 0)
        {
            return;
        }

        try
        {
            var dirty = false;
            foreach (var achievementId in achievementIds)
            {
                if (string.IsNullOrWhiteSpace(achievementId))
                {
                    continue;
                }

                if (SteamUserStats.GetAchievement(achievementId, out var achieved) && achieved)
                {
                    continue;
                }

                if (SteamUserStats.SetAchievement(achievementId))
                {
                    dirty = true;
                }
            }

            if (dirty)
            {
                SteamUserStats.StoreStats();
            }
        }
        catch (Exception ex)
        {
            Log($"[Steam] SyncUnlockedAchievements ignored error: {ex.Message}");
        }
    }

    /// <inheritdoc />
    public string? GetCurrentGameLanguage()
    {
        if (!IsAvailable)
        {
            return null;
        }

        try
        {
            var language = SteamApps.GetCurrentGameLanguage();
            return string.IsNullOrWhiteSpace(language) ? null : language;
        }
        catch (Exception ex)
        {
            Log($"[Steam] GetCurrentGameLanguage ignored error: {ex.Message}");
            return null;
        }
    }

    /// <inheritdoc />
    public bool IsSubscribedApp(uint appId)
    {
        if (!IsAvailable || appId == 0)
        {
            return false;
        }

        try
        {
            return SteamApps.BIsSubscribedApp(new AppId_t(appId));
        }
        catch (Exception ex)
        {
            Log($"[Steam] IsSubscribedApp({appId}) ignored error: {ex.Message}");
            return false;
        }
    }

    /// <inheritdoc />
    public bool OpenStoreOverlay(uint appId)
    {
        if (!IsAvailable || appId == 0)
        {
            return false;
        }

        try
        {
            SteamFriends.ActivateGameOverlayToStore(
                new AppId_t(appId),
                EOverlayToStoreFlag.k_EOverlayToStoreFlag_None);
            return true;
        }
        catch (Exception ex)
        {
            Log($"[Steam] OpenStoreOverlay({appId}) ignored error: {ex.Message}");
            return false;
        }
    }

    /// <inheritdoc />
    public bool SetStat(string statName, int value, bool storeStats = true)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(statName))
        {
            return false;
        }

        try
        {
            if (!SteamUserStats.SetStat(statName, value))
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
            Log($"[Steam] SetStat('{statName}', int) ignored error: {ex.Message}");
            return false;
        }
    }

    /// <inheritdoc />
    public bool SetStat(string statName, float value, bool storeStats = true)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(statName) || !float.IsFinite(value))
        {
            return false;
        }

        try
        {
            if (!SteamUserStats.SetStat(statName, value))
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
            Log($"[Steam] SetStat('{statName}', float) ignored error: {ex.Message}");
            return false;
        }
    }

    /// <inheritdoc />
    public SteamPeerTransport<TEnvelope> CreateHostTransport<TEnvelope>(
        IPacketCodec<TEnvelope> codec,
        ulong lobbyId,
        int maxClients,
        SteamPeerTransportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(codec);
        if (!IsAvailable)
        {
            throw new InvalidOperationException("Steamworks is not initialized.");
        }

        var resolvedOptions = options ?? _options.TransportOptions;
        var backend = CreateSocketsBackend(resolvedOptions);
        _activeBackends.Add(backend);
        var transport = new SteamPeerTransport<TEnvelope>(
            codec,
            backend,
            resolvedOptions,
            () => LeaveLobby(lobbyId));
        _activeTransportClosers[backend] = transport.Close;
        if (!transport.StartHost(LocalSteamId, maxClients))
        {
            transport.Dispose();
            throw new InvalidOperationException("Failed to create Steam listen socket.");
        }

        return transport;
    }

    /// <inheritdoc />
    public SteamPeerTransport<TEnvelope> CreateClientTransport<TEnvelope>(
        IPacketCodec<TEnvelope> codec,
        ulong lobbyId,
        ulong hostSteamId,
        SteamPeerTransportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(codec);
        if (!IsAvailable)
        {
            throw new InvalidOperationException("Steamworks is not initialized.");
        }

        var resolvedOptions = options ?? _options.TransportOptions;
        var backend = CreateSocketsBackend(resolvedOptions);
        _activeBackends.Add(backend);
        var transport = new SteamPeerTransport<TEnvelope>(
            codec,
            backend,
            resolvedOptions,
            () => LeaveLobby(lobbyId));
        _activeTransportClosers[backend] = transport.Close;
        if (!transport.JoinHost(hostSteamId))
        {
            transport.Dispose();
            throw new InvalidOperationException("Failed to initiate Steam connection.");
        }

        return transport;
    }

    /// <inheritdoc />
    public void Shutdown()
    {
        if (!_initialized)
        {
            return;
        }

        LeaveCurrentLobby();
        DrainMainThreadActions();
        DisposeActiveBackends();
        _leaderboards.Shutdown();
        _ugc.Shutdown();
        _remoteStorage.Shutdown();
        DisposePendingCallsAndCallbacks();
        _initialized = false;
        _mainThreadDispatcher.Reset();
        try
        {
            _shutdownSteamApi();
        }
        catch (Exception ex)
        {
            Log($"[Steam] SteamAPI.Shutdown ignored error: {ex.Message}");
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        // 先执行退房与运行时关闭，再标记已释放，避免 LeaveLobby 因 IsAvailable 为 false 提前返回。
        Shutdown();
        _disposed = true;
        _lobbyListGate.Dispose();
    }

    private void SetInitFailure(SteamInitFailureKind kind, string? detail)
    {
        InitFailureKind = kind;
        InitFailureDetail = detail?.Trim() ?? string.Empty;
        StatusNotice = _options.ResolveInitFailureNotice(kind, detail);
    }

    private void Log(string message)
    {
        _options.Log?.Invoke(message);
    }

    /// <summary>
    ///     获取当前仍在追踪中的活跃原生套接字后端数量（供单元测试验证关闭清理契约）。
    /// </summary>
    internal int ActiveBackendCount => _activeBackends.Count;

    /// <summary>
    ///     获取当前等待主线程排空的原生清理动作数量（供单元测试验证线程亲和性调度）。
    /// </summary>
    internal int PendingMainThreadActionCount => _mainThreadDispatcher.PendingActionCount;

    /// <summary>
    ///     在无需原生 Steam 客户端的单元测试中将平台标记为已初始化并绑定当前线程为主线程。
    /// </summary>
    /// <param name="activeBackend">可选注册到活跃列表中的套接字后端实例。</param>
    internal void MarkInitializedForTesting(SteamworksSocketsBackend? activeBackend = null)
    {
        _mainThreadDispatcher.BindCurrentThread();
        _initialized = true;
        FlushPendingRichPresenceStatus();
        if (activeBackend is not null)
        {
            _activeBackends.Add(activeBackend);
        }
    }

    private void FlushPendingRichPresenceStatus()
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(_richPresenceStatus))
        {
            return;
        }

        try
        {
            _setNativeRichPresence("status", _richPresenceStatus);
        }
        catch (Exception ex)
        {
            Log($"[Steam] FlushPendingRichPresenceStatus ignored error: {ex.Message}");
        }
    }

    /// <summary>
    ///     在单元测试中手动排空主线程调度队列，模拟 <see cref="RunCallbacks" /> 泵取阶段。
    /// </summary>
    internal void DrainMainThreadActions()
    {
        _mainThreadDispatcher.Drain(ex => Log($"[Steam] Deferred main-thread cleanup ignored error: {ex.Message}"));
    }

    /// <summary>
    ///     在单元测试中追踪一个待释放的异步调用句柄。
    /// </summary>
    /// <param name="callResult">待追踪的句柄对象。</param>
    internal void TrackCallResult(IDisposable callResult)
    {
        _activeCallResults.TryAdd(callResult, 0);
    }

    /// <summary>
    ///     以主线程亲和方式释放已追踪的异步调用句柄：若在后台线程调用则转入主线程队列，
    ///     避免在线程池上触发原生 Steamworks 析构。
    /// </summary>
    /// <param name="callResult">待释放的句柄对象。</param>
    internal void ReleaseCallResult(IDisposable callResult)
    {
        _mainThreadDispatcher.InvokeOrEnqueue(() =>
        {
            if (_activeCallResults.TryRemove(callResult, out _))
            {
                callResult.Dispose();
            }
        });
    }

    private void CancelCallResult<TCallResult>(CallResult<TCallResult> callResult)
        where TCallResult : struct
    {
        _mainThreadDispatcher.InvokeOrEnqueue(() =>
        {
            if (IsAvailable && _activeCallResults.ContainsKey(callResult))
            {
                callResult.Cancel();
            }
        });
    }

    private SteamworksSocketsBackend CreateSocketsBackend(SteamPeerTransportOptions? options)
    {
        var maxMessagesPerReceive = options is { MaxPacketsPerPoll: > 0 }
            ? Math.Max(options.MaxPacketsPerPoll, SteamworksSocketsBackend.DefaultMaxMessagesPerReceive)
            : SteamworksSocketsBackend.DefaultMaxMessagesPerReceive;
        return new SteamworksSocketsBackend(
            OnBackendDisposed,
            maxMessagesPerReceive,
            SteamworksSocketsBackend.DefaultMaxMessageSizeBytes);
    }

    private void DisposeActiveBackends()
    {
        // 在 SteamAPI.Shutdown 之前先关闭已追踪传输再失效全部活跃后端，
        // 确保传输状态立即转入非活跃且后续 transport.Dispose() 不再触碰原生接口。
        foreach (var backend in _activeBackends.ToArray())
        {
            if (_activeTransportClosers.Remove(backend, out var closeTransport))
            {
                closeTransport();
            }

            backend.Dispose();
        }

        _activeTransportClosers.Clear();
        _activeBackends.Clear();
    }

    private void RegisterNativeCallbacks()
    {
        _lobbyJoinRequestedCallback = Callback<GameLobbyJoinRequested_t>.Create(OnGameLobbyJoinRequested);
        _richPresenceJoinRequestedCallback = Callback<GameRichPresenceJoinRequested_t>.Create(OnGameRichPresenceJoinRequested);
        _connectionStatusChangedCallback = Callback<SteamNetConnectionStatusChangedCallback_t>.Create(OnConnectionStatusChanged);
        _overlayActivatedCallback = Callback<GameOverlayActivated_t>.Create(OnGameOverlayActivated);
        _lobbyChatUpdateCallback = Callback<LobbyChatUpdate_t>.Create(OnLobbyChatUpdate);
        _lobbyChatMsgCallback = Callback<LobbyChatMsg_t>.Create(OnLobbyChatMessage);
    }

    private void DisposePendingCallsAndCallbacks()
    {
        foreach (var callResult in _activeCallResults.Keys.ToArray())
        {
            if (_activeCallResults.TryRemove(callResult, out _))
            {
                callResult.Dispose();
            }
        }

        _lobbyJoinRequestedCallback?.Dispose();
        _lobbyJoinRequestedCallback = null;
        _richPresenceJoinRequestedCallback?.Dispose();
        _richPresenceJoinRequestedCallback = null;
        _connectionStatusChangedCallback?.Dispose();
        _connectionStatusChangedCallback = null;
        _overlayActivatedCallback?.Dispose();
        _overlayActivatedCallback = null;
        _lobbyChatUpdateCallback?.Dispose();
        _lobbyChatUpdateCallback = null;
        _lobbyChatMsgCallback?.Dispose();
        _lobbyChatMsgCallback = null;
    }

    private void OnBackendDisposed(SteamworksSocketsBackend backend)
    {
        _activeTransportClosers.Remove(backend);
        _activeBackends.Remove(backend);
    }

    private void OnGameLobbyJoinRequested(GameLobbyJoinRequested_t payload)
    {
        var lobbyId = payload.m_steamIDLobby.m_SteamID;
        if (lobbyId != 0)
        {
            LobbyJoinRequested?.Invoke(this, new SteamLobbyJoinRequestedEventArgs(lobbyId));
        }
    }

    private void OnGameRichPresenceJoinRequested(GameRichPresenceJoinRequested_t payload)
    {
        if (SteamEndpointAddress.TryParseConnectString(payload.m_rgchConnect, out var lobbyId))
        {
            LobbyJoinRequested?.Invoke(this, new SteamLobbyJoinRequestedEventArgs(lobbyId));
        }
    }

    private void OnGameOverlayActivated(GameOverlayActivated_t payload)
    {
        OverlayActivated?.Invoke(this, new SteamOverlayActivatedEventArgs(payload.m_bActive != 0));
    }

    private void OnConnectionStatusChanged(SteamNetConnectionStatusChangedCallback_t payload)
    {
        var socketEvent = new SteamSocketEvent(
            payload.m_hConn.m_HSteamNetConnection,
            payload.m_info.m_hListenSocket.m_HSteamListenSocket,
            payload.m_info.m_identityRemote.GetSteamID64(),
            MapState(payload.m_eOldState),
            MapState(payload.m_info.m_eState),
            payload.m_info.m_eEndReason,
            payload.m_info.m_szEndDebug ?? string.Empty);

        foreach (var backend in _activeBackends.ToArray())
        {
            backend.EnqueueEvent(socketEvent);
        }
    }

    private static SteamInitFailureKind MapInitFailureKind(ESteamAPIInitResult result)
    {
        return result switch
        {
            ESteamAPIInitResult.k_ESteamAPIInitResult_VersionMismatch => SteamInitFailureKind.VersionMismatch,
            ESteamAPIInitResult.k_ESteamAPIInitResult_NoSteamClient => SteamInitFailureKind.NotRunning,
            _ => SteamInitFailureKind.Failed,
        };
    }

    private static SteamConnectionState MapState(ESteamNetworkingConnectionState state)
    {
        return state switch
        {
            ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connecting => SteamConnectionState.Connecting,
            ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_FindingRoute => SteamConnectionState.FindingRoute,
            ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected => SteamConnectionState.Connected,
            ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer => SteamConnectionState.ClosedByPeer,
            ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally => SteamConnectionState.ProblemDetectedLocally,
            _ => SteamConnectionState.None,
        };
    }
}
