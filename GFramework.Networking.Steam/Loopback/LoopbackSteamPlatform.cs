// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Localization;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Steam.Leaderboards;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Storage;
using GFramework.Networking.Steam.Transport;
using GFramework.Networking.Steam.Ugc;

namespace GFramework.Networking.Steam.Loopback;

/// <summary>
///     离线本机回环 <see cref="ISteamPlatform" /> 实现：基于共享目录的原子 JSON 协调文件与
///     <see cref="LoopbackSteamSocketsBackend" />，在无真实 Steam 客户端环境下驱动同一套生产级
///     <see cref="SteamPeerTransport{TEnvelope}" />、公开大厅检索、好友邀请、Rich Presence、成就同步与 Overlay 模拟。
/// </summary>
public sealed partial class LoopbackSteamPlatform : ISteamPlatform
{
    private const ulong DefaultMockHostId = 76561199000000001UL;
    private const ulong BaseMockLobbyId = 109775240000000000UL;
    private const int LockRetryMaxMilliseconds = 2000;

    private static long _globalLobbySequence;

    private readonly SteamPlatformOptions _platformOptions;
    private readonly string _mockDir;
    private readonly int _preferredPort;
    private readonly bool _ownsMockDir;
    private readonly HashSet<string> _seenInviteNonces = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _richPresence = new(StringComparer.Ordinal);
    private readonly HashSet<string> _syncedAchievements = new(StringComparer.Ordinal);
    private readonly HashSet<uint> _subscribedAppIds = [];
    private readonly List<uint> _openedStoreAppIds = [];
    private readonly Dictionary<string, int> _intStats = new(StringComparer.Ordinal);
    private readonly Dictionary<string, float> _floatStats = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SteamAchievementProgress> _achievementProgress = new(StringComparer.Ordinal);
    private readonly HashSet<ulong> _observedLobbyMembers = [];
    private readonly HashSet<ulong> _pendingRollbackLobbies = [];
    private readonly InMemorySteamRemoteStorage _remoteStorage;
    private readonly InMemorySteamLeaderboardClient _leaderboards;
    private readonly LoopbackDirectoryUgcClient _ugc;
    private readonly SteamRelayNetworkAvailability _initialRelayAvailability;
    private readonly ConcurrentDictionary<IDisposable, byte> _activeTransports = new();
    private readonly string? _simulatedGameLanguage;

    private Func<string, string> _readFileText = File.ReadAllText;
    private Action<string> _deleteFileStrict = DeleteFileIfExistsOrThrow;

    private ulong _activeLobbyId;
    private int _lastSeenChatMessageId;
    private string? _pendingRichPresenceStatus;
    private SteamRelayNetworkStatus _relayStatus = SteamRelayNetworkStatus.Unavailable;
    private bool _initialized;
    private bool _disposed;

    /// <summary>
    ///     使用指定选项创建本机回环 Steam 模拟平台实例。
    /// </summary>
    /// <param name="options">可选的回环配置项。</param>
    public LoopbackSteamPlatform(LoopbackSteamOptions? options = null)
    {
        var resolved = options ?? new LoopbackSteamOptions();
        _platformOptions = resolved.PlatformOptions ?? new SteamPlatformOptions();
        SteamPlatformOptions.Validate(_platformOptions);

        _preferredPort = resolved.PreferredPort;
        if (string.IsNullOrWhiteSpace(resolved.MockDirectory))
        {
            _mockDir = Directory.CreateTempSubdirectory("gframework-steam-mock-").FullName;
            _ownsMockDir = true;
        }
        else
        {
            _mockDir = resolved.MockDirectory;
            Directory.CreateDirectory(_mockDir);
            _ownsMockDir = false;
        }

        LocalSteamId = resolved.LocalSteamId is > 0 ? resolved.LocalSteamId.Value : DefaultMockHostId;
        LocalPersonaName = string.IsNullOrWhiteSpace(resolved.PersonaName)
            ? $"MockPlayer_{(LocalSteamId % 1000).ToString(CultureInfo.InvariantCulture)}"
            : resolved.PersonaName.Trim();
        _simulatedGameLanguage = string.IsNullOrWhiteSpace(resolved.SimulatedGameLanguage)
            ? null
            : resolved.SimulatedGameLanguage.Trim();
        _remoteStorage = new InMemorySteamRemoteStorage(resolved.CloudQuotaBytes, () => IsAvailable);
        _leaderboards = new InMemorySteamLeaderboardClient(
            () => IsAvailable,
            () => LocalSteamId,
            () => LocalPersonaName);
        _ugc = new LoopbackDirectoryUgcClient(
            Path.Combine(_mockDir, "ugc"),
            () => IsAvailable,
            LocalSteamId);
        _initialRelayAvailability = resolved.SimulatedRelayAvailability;
        if (resolved.SubscribedAppIds is not null)
        {
            foreach (var appId in resolved.SubscribedAppIds)
            {
                if (appId != 0)
                {
                    _subscribedAppIds.Add(appId);
                }
            }
        }

        StatusNotice = LocalizedMessage.Of(_platformOptions.UnavailableNoticeKey);
    }

    /// <inheritdoc />
    public bool IsAvailable => _initialized && !_disposed;

    /// <inheritdoc />
    public bool IsMockMode => true;

    /// <inheritdoc />
    public string DiagnosticsMode => "mock";

    /// <inheritdoc />
    public SteamInitFailureKind InitFailureKind => SteamInitFailureKind.None;

    /// <inheritdoc />
    public string InitFailureDetail => string.Empty;

    /// <inheritdoc />
    public LocalizedMessage StatusNotice
    {
        get; private set;
    }

    /// <inheritdoc />
    public ulong LocalSteamId
    {
        get;
    }

    /// <inheritdoc />
    public string LocalPersonaName
    {
        get;
    }

    /// <inheritdoc />
    public ulong ActiveLobbyId => _activeLobbyId;

    /// <inheritdoc />
    public ISteamRemoteStorage RemoteStorage => _remoteStorage;

    /// <inheritdoc />
    public ISteamLeaderboardClient Leaderboards => _leaderboards;

    /// <inheritdoc />
    public ISteamUgcClient Ugc => _ugc;

    /// <summary>获取可预置条目与好友集合的内存排行榜模拟实例，供自动化测试断言。</summary>
    public InMemorySteamLeaderboardClient MockLeaderboards => _leaderboards;

    /// <summary>获取可预置条目与内容文件的本地目录回环 UGC 模拟实例，供自动化测试断言。</summary>
    public LoopbackDirectoryUgcClient MockUgc => _ugc;

    /// <summary>获取等待后续持锁重试清理的回滚大厅数量（供自动化测试验证延迟清理契约）。</summary>
    internal int PendingRollbackLobbyCount => _pendingRollbackLobbies.Count;

    /// <summary>
    ///     在自动化测试中覆盖延迟回滚路径的文件读取与删除操作，用于确定性模拟并发读锁或瞬态 I/O 失败。
    /// </summary>
    /// <param name="readFileText">可选文件读取委托；传 <see langword="null" /> 恢复默认 <see cref="File.ReadAllText(string)" />。</param>
    /// <param name="deleteFileStrict">可选严格删除委托；传 <see langword="null" /> 恢复默认严格删档逻辑。</param>
    internal void SetRollbackFileOperationsForTesting(
        Func<string, string>? readFileText = null,
        Action<string>? deleteFileStrict = null)
    {
        _readFileText = readFileText ?? File.ReadAllText;
        _deleteFileStrict = deleteFileStrict ?? DeleteFileIfExistsOrThrow;
    }

    /// <summary>获取回环模拟协调目录的绝对路径。</summary>
    public string MockDirectory => _mockDir;

    /// <summary>获取当前本地模拟 Rich Presence 键值只读视图，供自动化测试断言。</summary>
    public IReadOnlyDictionary<string, string> RichPresence => _richPresence;

    /// <summary>获取本地已记录同步的 Steam 成就 API 名称集合，供自动化测试断言。</summary>
    public IReadOnlySet<string> SyncedAchievements => _syncedAchievements;

    /// <summary>获取回环模式下通过 <c>IndicateAchievementProgress</c> 上报的成就进度记录。</summary>
    public IReadOnlyDictionary<string, SteamAchievementProgress> AchievementProgress => _achievementProgress;

    /// <summary>获取回环模式下已模拟打开商店页的 AppID 记录列表，供自动化测试断言。</summary>
    public IReadOnlyList<uint> OpenedStoreAppIds => _openedStoreAppIds;

    /// <summary>获取回环模式下已写入的整数型 Steam 统计字典，供自动化测试断言。</summary>
    public IReadOnlyDictionary<string, int> IntStats => _intStats;

    /// <summary>获取回环模式下已写入的浮点型 Steam 统计字典，供自动化测试断言。</summary>
    public IReadOnlyDictionary<string, float> FloatStats => _floatStats;

    /// <summary>获取是否已调用过 <see cref="EnsureRelayNetworkAccess" />。</summary>
    public bool RelayAccessRequested
    {
        get;
        private set;
    }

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

        Directory.CreateDirectory(_mockDir);
        _initialized = true;
        if (!string.IsNullOrWhiteSpace(_pendingRichPresenceStatus))
        {
            _richPresence["status"] = _pendingRichPresenceStatus;
        }

        _relayStatus = CreateSimulatedRelayStatus(_initialRelayAvailability, "Loopback SDR ready.");
        StatusNotice = LocalizedMessage.Of(_platformOptions.MockReadyNoticeKey, LocalPersonaName);
        _platformOptions.Log?.Invoke(
            $"[SteamMock] Initialized user='{LocalPersonaName}' steamId={LocalSteamId} dir={_mockDir}");
    }

    /// <inheritdoc />
    public void RunCallbacks()
    {
        if (!IsAvailable)
        {
            return;
        }

        DrainPendingRollbackLobbies(TimeSpan.FromMilliseconds(1));
        PollInviteFile(
            Path.Combine(_mockDir, $"invite_{LocalSteamId.ToString(CultureInfo.InvariantCulture)}.json"),
            deleteAfterRead: true);
        PollInviteFile(
            Path.Combine(_mockDir, "invite_broadcast.json"),
            deleteAfterRead: false);
        PollActiveLobbyEvents();
    }

    /// <inheritdoc />
    public void SetRichPresenceStatus(string statusKey, string? detail = null)
    {
        if (string.IsNullOrWhiteSpace(statusKey))
        {
            return;
        }

        var formatted = string.IsNullOrWhiteSpace(detail) ? statusKey : $"{statusKey}: {detail}";
        _pendingRichPresenceStatus = formatted;
        if (!IsAvailable)
        {
            return;
        }

        _richPresence["status"] = formatted;
    }

    /// <inheritdoc />
    public void UnlockAchievement(string achievementId)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(achievementId))
        {
            return;
        }

        _syncedAchievements.Add(achievementId);
    }

    /// <inheritdoc />
    public void SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds)
    {
        if (!IsAvailable || achievementIds is null)
        {
            return;
        }

        foreach (var achievementId in achievementIds)
        {
            if (!string.IsNullOrWhiteSpace(achievementId))
            {
                _syncedAchievements.Add(achievementId);
            }
        }
    }

    /// <inheritdoc />
    public string? GetCurrentGameLanguage()
    {
        return IsAvailable ? _simulatedGameLanguage : null;
    }

    /// <inheritdoc />
    public bool? IsLobbyMember(ulong lobbyId, ulong steamId)
    {
        if (!IsAvailable || lobbyId == 0 || steamId == 0)
        {
            return null;
        }

        var record = ReadJson(LobbyFilePath(lobbyId), LoopbackSteamJsonContext.Default.MockLobbyRecord);
        if (record is null)
        {
            return null;
        }

        return record.Members is { Count: > 0 }
            ? record.Members.Contains(steamId)
            : record.HostSteamId == steamId;
    }

    /// <inheritdoc />
    public bool IsSubscribedApp(uint appId)
    {
        return IsAvailable && appId != 0 && _subscribedAppIds.Contains(appId);
    }

    /// <inheritdoc />
    public bool OpenStoreOverlay(uint appId)
    {
        if (!IsAvailable || appId == 0)
        {
            return false;
        }

        _openedStoreAppIds.Add(appId);
        return true;
    }

    /// <inheritdoc />
    public bool SetStat(string statName, int value, bool storeStats = true)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(statName))
        {
            return false;
        }

        _intStats[statName] = value;
        return true;
    }

    /// <inheritdoc />
    public bool SetStat(string statName, float value, bool storeStats = true)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(statName) || !float.IsFinite(value))
        {
            return false;
        }

        _floatStats[statName] = value;
        return true;
    }

    /// <summary>
    ///     模拟 Steam Overlay 打开或关闭事件，供自动化测试验证暂停策略。
    /// </summary>
    /// <param name="active"><see langword="true" /> 表示 Overlay 打开，<see langword="false" /> 表示关闭。</param>
    public void SimulateOverlayActivated(bool active)
    {
        if (IsAvailable)
        {
            OverlayActivated?.Invoke(this, new SteamOverlayActivatedEventArgs(active));
        }
    }

    /// <summary>
    ///     向指定模拟 SteamID 投递定向大厅邀请，供双进程自动化测试确定性触发 <see cref="LobbyJoinRequested" />。
    /// </summary>
    /// <param name="lobbyId">目标 64 位大厅 ID。</param>
    /// <param name="targetSteamId">目标受邀玩家的 64 位模拟 SteamID。</param>
    public void SendMockInvite(ulong lobbyId, ulong targetSteamId)
    {
        if (!IsAvailable || lobbyId == 0 || targetSteamId == 0)
        {
            return;
        }

        var nonce = $"{lobbyId}-{Guid.NewGuid():N}";
        WriteJsonAtomic(
            Path.Combine(_mockDir, $"invite_{targetSteamId.ToString(CultureInfo.InvariantCulture)}.json"),
            new MockInviteRecord(lobbyId, LocalSteamId, nonce),
            LoopbackSteamJsonContext.Default.MockInviteRecord);
    }

    /// <inheritdoc />
    public Task<SteamLobbyOperationResult> CreateLobbyAsync(
        int maxMembers,
        SteamLobbyVisibility visibility,
        IReadOnlyDictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default) =>
        CreateLobbyAsync(maxMembers, visibility, initiallyJoinable: true, metadata, cancellationToken);

    /// <inheritdoc />
    public Task<SteamLobbyOperationResult> CreateLobbyAsync(
        int maxMembers,
        SteamLobbyVisibility visibility,
        bool initiallyJoinable,
        IReadOnlyDictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        if (!IsAvailable)
        {
            return Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: StatusNotice));
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_platformOptions.LobbyTimeoutKey)));
        }

        if (!SteamworksPlatform.AreLobbyMetadataEntriesValid(metadata))
        {
            return Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_platformOptions.LobbyCreateFailedKey)));
        }

        DrainPendingRollbackLobbies(TimeSpan.FromMilliseconds(1));
        var previousLobbyId = _activeLobbyId;
        var clampedMax = Math.Clamp(maxMembers, 2, _platformOptions.MaxLobbyMembers);
        var copiedMetadata = CopyMetadata(metadata);
        if (!TryCreateLobbyFile(initiallyJoinable, clampedMax, visibility, copiedMetadata, cancellationToken, out var lobbyId))
        {
            return Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_platformOptions.LobbyTimeoutKey)));
        }

        if (previousLobbyId != 0 && previousLobbyId != lobbyId &&
            !TryLeavePreviousLobbyOnSwitch(previousLobbyId, cancellationToken, out var leaveErrorKey))
        {
            TryRollbackCreatedLobby(lobbyId);
            return Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(leaveErrorKey)));
        }

        _activeLobbyId = lobbyId;
        ResetLobbyObservation(lobbyId, [LocalSteamId]);
        _richPresence["connect"] = $"{SteamEndpointAddress.ConnectLobbyToken} {lobbyId.ToString(CultureInfo.InvariantCulture)}";

        var snapshot = new SteamLobbySnapshot(lobbyId, LocalSteamId, 1, clampedMax, copiedMetadata);
        return Task.FromResult(new SteamLobbyOperationResult(Success: true, snapshot));
    }

    /// <inheritdoc />
    public Task<SteamLobbyOperationResult> JoinLobbyAsync(
        ulong lobbyId,
        CancellationToken cancellationToken = default)
    {
        if (!IsAvailable)
        {
            return Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: StatusNotice));
        }

        if (lobbyId == 0)
        {
            return Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_platformOptions.LobbyInvalidKey)));
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_platformOptions.LobbyTimeoutKey)));
        }

        DrainPendingRollbackLobbies(TimeSpan.FromMilliseconds(1));
        var previousLobbyId = _activeLobbyId;
        SteamLobbyOperationResult joinResult;
        bool addedMember;
        try
        {
            (joinResult, addedMember) = WithFileLock(
                LobbyLockPath(lobbyId),
                () => JoinLobbyUnderLock(lobbyId),
                _platformOptions.LobbyOperationTimeout,
                cancellationToken);
        }
        catch (Exception ex) when (ex is OperationCanceledException or TimeoutException)
        {
            return Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_platformOptions.LobbyTimeoutKey)));
        }

        if (joinResult.Success)
        {
            if (previousLobbyId != 0 && previousLobbyId != lobbyId &&
                !TryLeavePreviousLobbyOnSwitch(previousLobbyId, cancellationToken, out var leaveErrorKey))
            {
                if (addedMember)
                {
                    TryRollbackJoinedLobby(lobbyId);
                }

                return Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(leaveErrorKey)));
            }

            _pendingRollbackLobbies.Remove(lobbyId);
            _activeLobbyId = lobbyId;
            CaptureJoinedLobbyBaseline(lobbyId);
            _richPresence["connect"] = $"{SteamEndpointAddress.ConnectLobbyToken} {lobbyId.ToString(CultureInfo.InvariantCulture)}";
        }

        return Task.FromResult(joinResult);
    }

    /// <inheritdoc />
    public Task<SteamLobbyListResult> RequestPublicLobbiesAsync(
        SteamLobbyQueryOptions? query = null,
        CancellationToken cancellationToken = default)
    {
        if (!IsAvailable)
        {
            return Task.FromResult(new SteamLobbyListResult(Success: false, [], StatusNotice));
        }

        var resolvedQuery = query ?? new SteamLobbyQueryOptions();
        SteamLobbyQueryOptions.Validate(resolvedQuery);
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(new SteamLobbyListResult(Success: false, [], LocalizedMessage.Of(_platformOptions.LobbyTimeoutKey)));
        }

        var deadline = Environment.TickCount64 + Math.Max(1L, (long)_platformOptions.LobbyOperationTimeout.TotalMilliseconds);
        var snapshots = new List<SteamLobbySnapshot>();
        if (Directory.Exists(_mockDir))
        {
            foreach (var file in Directory.EnumerateFiles(_mockDir, "lobby_*.json"))
            {
                if (cancellationToken.IsCancellationRequested || Environment.TickCount64 >= deadline)
                {
                    return Task.FromResult(new SteamLobbyListResult(Success: false, [], LocalizedMessage.Of(_platformOptions.LobbyTimeoutKey)));
                }

                TryCollectPublicLobby(file, resolvedQuery, snapshots);
            }
        }

        snapshots.Sort((left, right) => left.LobbyId.CompareTo(right.LobbyId));
        if (snapshots.Count > resolvedQuery.MaxResults)
        {
            snapshots.RemoveRange(resolvedQuery.MaxResults, snapshots.Count - resolvedQuery.MaxResults);
        }

        return Task.FromResult(new SteamLobbyListResult(Success: true, snapshots));
    }

    /// <inheritdoc />
    public void UpdateLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        if (!IsAvailable || lobbyId == 0)
        {
            return;
        }

        WithFileLock(LobbyLockPath(lobbyId), () =>
        {
            var existing = ReadJson(LobbyFilePath(lobbyId), LoopbackSteamJsonContext.Default.MockLobbyRecord);
            if (existing is null || existing.HostSteamId != LocalSteamId)
            {
                return;
            }

            var merged = CopyMetadata(existing.Metadata);
            foreach (var (key, value) in metadata)
            {
                if (!string.IsNullOrEmpty(key))
                {
                    merged[key] = value ?? string.Empty;
                }
            }

            WriteJsonAtomic(LobbyFilePath(lobbyId), existing with
            {
                Metadata = merged,
            }, LoopbackSteamJsonContext.Default.MockLobbyRecord);
        });
    }

    /// <inheritdoc />
    public void SetLobbyMemberLimit(ulong lobbyId, int maxMembers)
    {
        if (!IsAvailable || lobbyId == 0)
        {
            return;
        }

        WithFileLock(LobbyLockPath(lobbyId), () =>
        {
            var existing = ReadJson(LobbyFilePath(lobbyId), LoopbackSteamJsonContext.Default.MockLobbyRecord);
            if (existing is null || existing.HostSteamId != LocalSteamId)
            {
                return;
            }

            var clamped = Math.Clamp(maxMembers, 2, _platformOptions.MaxLobbyMembers);
            WriteJsonAtomic(LobbyFilePath(lobbyId), existing with
            {
                MaxMembers = clamped,
            }, LoopbackSteamJsonContext.Default.MockLobbyRecord);
        });
    }

    /// <inheritdoc />
    public void SetLobbyVisibility(ulong lobbyId, SteamLobbyVisibility visibility)
    {
        if (!IsAvailable || lobbyId == 0)
        {
            return;
        }

        WithFileLock(LobbyLockPath(lobbyId), () =>
        {
            var existing = ReadJson(LobbyFilePath(lobbyId), LoopbackSteamJsonContext.Default.MockLobbyRecord);
            if (existing is null || existing.HostSteamId != LocalSteamId)
            {
                return;
            }

            WriteJsonAtomic(LobbyFilePath(lobbyId), existing with
            {
                Visibility = visibility,
            }, LoopbackSteamJsonContext.Default.MockLobbyRecord);
        });
    }

    /// <inheritdoc />
    public void SetLobbyJoinable(ulong lobbyId, bool joinable)
    {
        if (!IsAvailable || lobbyId == 0)
        {
            return;
        }

        WithFileLock(LobbyLockPath(lobbyId), () =>
        {
            var existing = ReadJson(LobbyFilePath(lobbyId), LoopbackSteamJsonContext.Default.MockLobbyRecord);
            if (existing is null || existing.HostSteamId != LocalSteamId)
            {
                return;
            }

            WriteJsonAtomic(LobbyFilePath(lobbyId), existing with
            {
                Joinable = joinable,
            }, LoopbackSteamJsonContext.Default.MockLobbyRecord);
        });
    }

    /// <inheritdoc />
    public void LeaveLobby(ulong lobbyId)
    {
        if (!IsAvailable || lobbyId == 0)
        {
            return;
        }

        LeaveLobbyCore(lobbyId);
    }

    /// <inheritdoc />
    public bool OpenInviteOverlay(ulong lobbyId)
    {
        if (!IsAvailable || lobbyId == 0)
        {
            return false;
        }

        var nonce = $"{lobbyId}-{Guid.NewGuid():N}";
        WriteJsonAtomic(
            Path.Combine(_mockDir, "invite_broadcast.json"),
            new MockInviteRecord(lobbyId, LocalSteamId, nonce),
            LoopbackSteamJsonContext.Default.MockInviteRecord);
        return true;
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
            throw new InvalidOperationException("Loopback Steam mock platform is not initialized.");
        }

        var backend = new LoopbackSteamSocketsBackend(_mockDir, LocalSteamId, _preferredPort);
        SteamPeerTransport<TEnvelope>? transport = null;
        transport = new SteamPeerTransport<TEnvelope>(
            codec,
            backend,
            options ?? _platformOptions.TransportOptions,
            () =>
            {
                if (transport is not null)
                {
                    _activeTransports.TryRemove(transport, out _);
                }

                LeaveLobby(lobbyId);
            });
        _activeTransports.TryAdd(transport, 0);
        if (!transport.StartHost(LocalSteamId, maxClients))
        {
            transport.Dispose();
            throw new InvalidOperationException("Failed to start loopback Steam host socket.");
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
            throw new InvalidOperationException("Loopback Steam mock platform is not initialized.");
        }

        var backend = new LoopbackSteamSocketsBackend(_mockDir, LocalSteamId, preferredPort: 0);
        SteamPeerTransport<TEnvelope>? transport = null;
        transport = new SteamPeerTransport<TEnvelope>(
            codec,
            backend,
            options ?? _platformOptions.TransportOptions,
            () =>
            {
                if (transport is not null)
                {
                    _activeTransports.TryRemove(transport, out _);
                }

                LeaveLobby(lobbyId);
            });
        _activeTransports.TryAdd(transport, 0);
        if (!transport.JoinHost(hostSteamId))
        {
            transport.Dispose();
            throw new InvalidOperationException("Failed to connect loopback Steam client socket.");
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

        // 先释放所有在途回环传输，关闭 TCP 监听并按路由所有权清理路由文件，再执行退房清理。
        foreach (var transport in _activeTransports.Keys.ToArray())
        {
            if (_activeTransports.TryRemove(transport, out _))
            {
                transport.Dispose();
            }
        }

        if (_activeLobbyId != 0)
        {
            LeaveLobbyCore(_activeLobbyId);
        }

        DrainPendingRollbackLobbies(_platformOptions.LobbyOperationTimeout);
        _initialized = false;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        // 先执行退房与成员槽位清理，再标记已释放，避免共享协调目录下残留幽灵房间或占槽成员。
        Shutdown();
        _disposed = true;
        if (_ownsMockDir)
        {
            try
            {
                Directory.Delete(_mockDir, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }

    private (SteamLobbyOperationResult Result, bool AddedMember) JoinLobbyUnderLock(ulong lobbyId)
    {
        var record = ReadJson(LobbyFilePath(lobbyId), LoopbackSteamJsonContext.Default.MockLobbyRecord);
        if (record is null || !record.Joinable)
        {
            return (new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_platformOptions.LobbyJoinFailedKey)), false);
        }

        var members = record.Members is { Count: > 0 } ? new List<ulong>(record.Members) : [record.HostSteamId];
        var addedMember = false;
        if (!members.Contains(LocalSteamId))
        {
            if (members.Count >= record.MaxMembers)
            {
                return (new SteamLobbyOperationResult(Success: false, Error: LocalizedMessage.Of(_platformOptions.LobbyFullKey)), false);
            }

            members.Add(LocalSteamId);
            addedMember = true;
            WriteJsonAtomic(LobbyFilePath(lobbyId), record with
            {
                Members = members,
            }, LoopbackSteamJsonContext.Default.MockLobbyRecord);
        }

        var snapshot = new SteamLobbySnapshot(
            lobbyId,
            record.HostSteamId,
            members.Count,
            record.MaxMembers,
            CopyMetadata(record.Metadata));
        return (new SteamLobbyOperationResult(Success: true, snapshot), addedMember);
    }

    private bool TryCreateLobbyFile(
        bool initiallyJoinable,
        int clampedMax,
        SteamLobbyVisibility visibility,
        Dictionary<string, string> copiedMetadata,
        CancellationToken cancellationToken,
        out ulong lobbyId)
    {
        try
        {
            lobbyId = WithFileLock(
                Path.Combine(_mockDir, "lobbies.lock"),
                () =>
                {
                    var allocatedId = AllocateUniqueLobbyId();
                    var record = new MockLobbyRecord(
                        allocatedId,
                        LocalSteamId,
                        Joinable: initiallyJoinable,
                        clampedMax,
                        visibility,
                        [LocalSteamId],
                        copiedMetadata);
                    WriteJsonAtomic(LobbyFilePath(allocatedId), record, LoopbackSteamJsonContext.Default.MockLobbyRecord);
                    return allocatedId;
                },
                _platformOptions.LobbyOperationTimeout,
                cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is OperationCanceledException or TimeoutException)
        {
            lobbyId = 0;
            return false;
        }
    }

    private bool TryLeavePreviousLobbyOnSwitch(
        ulong previousLobbyId,
        CancellationToken cancellationToken,
        out string errorKey)
    {
        try
        {
            LeaveLobbyCore(previousLobbyId, _platformOptions.LobbyOperationTimeout, cancellationToken);
            errorKey = string.Empty;
            return true;
        }
        catch (Exception ex) when (ex is OperationCanceledException or TimeoutException)
        {
            errorKey = _platformOptions.LobbyTimeoutKey;
            return false;
        }
        catch (IOException)
        {
            errorKey = _platformOptions.LobbyJoinFailedKey;
            return false;
        }
    }

    /// <summary>
    ///     在持有大厅文件锁的前提下回滚已落盘的新建大厅；若锁暂时被对端占用或读写删档遇到瞬态 I/O 失败，
    ///     则登记延迟清理并保留重试，严禁无锁强删或静默丢失清理。
    /// </summary>
    /// <param name="lobbyId">待回滚的新建大厅 64 位标识。</param>
    internal void TryRollbackCreatedLobby(ulong lobbyId)
    {
        if (TryCleanupPendingRollbackLobby(lobbyId, _platformOptions.LobbyOperationTimeout))
        {
            _pendingRollbackLobbies.Remove(lobbyId);
        }
        else
        {
            _pendingRollbackLobbies.Add(lobbyId);
        }
    }

    private void TryRollbackJoinedLobby(ulong lobbyId)
    {
        var path = LobbyFilePath(lobbyId);
        var completed = false;
        try
        {
            WithFileLock(LobbyLockPath(lobbyId), () =>
            {
                if (!TryReadLobbyRecordStrict(path, out var existing))
                {
                    return;
                }

                if (existing is not null &&
                    existing.HostSteamId != LocalSteamId &&
                    existing.Members is { Count: > 0 } &&
                    existing.Members.Remove(LocalSteamId))
                {
                    WriteJsonAtomic(path, existing, LoopbackSteamJsonContext.Default.MockLobbyRecord);
                }

                completed = true;
            }, _platformOptions.LobbyOperationTimeout);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or TimeoutException or OperationCanceledException)
        {
            completed = false;
        }

        if (completed)
        {
            _pendingRollbackLobbies.Remove(lobbyId);
        }
        else
        {
            _pendingRollbackLobbies.Add(lobbyId);
        }
    }

    private void DrainPendingRollbackLobbies(TimeSpan lockTimeout)
    {
        if (_pendingRollbackLobbies.Count == 0)
        {
            return;
        }

        foreach (var lobbyId in _pendingRollbackLobbies.ToArray())
        {
            if (lobbyId == _activeLobbyId)
            {
                _pendingRollbackLobbies.Remove(lobbyId);
                continue;
            }

            if (TryCleanupPendingRollbackLobby(lobbyId, lockTimeout))
            {
                _pendingRollbackLobbies.Remove(lobbyId);
            }
        }
    }

    private bool TryCleanupPendingRollbackLobby(ulong lobbyId, TimeSpan lockTimeout)
    {
        var path = LobbyFilePath(lobbyId);
        var chatPath = LobbyChatFilePath(lobbyId);
        var deleteLockFile = false;
        var completed = false;
        try
        {
            WithFileLock(LobbyLockPath(lobbyId), () =>
            {
                if (!TryReadLobbyRecordStrict(path, out var existing))
                {
                    return;
                }

                if (existing is null || existing.HostSteamId == LocalSteamId)
                {
                    _deleteFileStrict(path);
                    _deleteFileStrict(chatPath);
                    deleteLockFile = true;
                }
                else if (existing.Members is { Count: > 0 } && existing.Members.Remove(LocalSteamId))
                {
                    if (existing.Members.Count == 0)
                    {
                        _deleteFileStrict(path);
                        _deleteFileStrict(chatPath);
                        deleteLockFile = true;
                    }
                    else
                    {
                        WriteJsonAtomic(path, existing, LoopbackSteamJsonContext.Default.MockLobbyRecord);
                    }
                }

                completed = true;
            }, lockTimeout);

            if (completed && deleteLockFile)
            {
                TryDeleteFile(LobbyLockPath(lobbyId));
            }

            return completed;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or TimeoutException or OperationCanceledException)
        {
            return false;
        }
    }

    private bool TryReadLobbyRecordStrict(string path, out MockLobbyRecord? record)
    {
        if (!File.Exists(path))
        {
            record = null;
            return true;
        }

        try
        {
            record = JsonSerializer.Deserialize(_readFileText(path), LoopbackSteamJsonContext.Default.MockLobbyRecord);
            return true;
        }
        catch (JsonException)
        {
            record = null;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            record = null;
            return false;
        }
    }

    private static void DeleteFileIfExistsOrThrow(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        if (File.Exists(path))
        {
            throw new IOException($"Failed to confirm deletion of file '{path}'.");
        }
    }

    private void LeaveLobbyCore(ulong lobbyId) =>
        LeaveLobbyCore(lobbyId, timeout: null, cancellationToken: default);

    private void LeaveLobbyCore(ulong lobbyId, TimeSpan? timeout, CancellationToken cancellationToken)
    {
        var path = LobbyFilePath(lobbyId);
        var deleteLockFile = false;
        WithFileLock(LobbyLockPath(lobbyId), () =>
        {
            var existing = ReadJson(path, LoopbackSteamJsonContext.Default.MockLobbyRecord);
            if (existing is not null)
            {
                if (existing.HostSteamId == LocalSteamId)
                {
                    TryDeleteFile(path);
                    TryDeleteFile(LobbyChatFilePath(lobbyId));
                    deleteLockFile = true;
                }
                else if (existing.Members is { Count: > 0 } && existing.Members.Remove(LocalSteamId))
                {
                    if (existing.Members.Count == 0)
                    {
                        TryDeleteFile(path);
                        TryDeleteFile(LobbyChatFilePath(lobbyId));
                        deleteLockFile = true;
                    }
                    else
                    {
                        WriteJsonAtomic(path, existing, LoopbackSteamJsonContext.Default.MockLobbyRecord);
                    }
                }
            }
        }, timeout, cancellationToken);

        if (deleteLockFile)
        {
            TryDeleteFile(LobbyLockPath(lobbyId));
        }

        if (_activeLobbyId == lobbyId)
        {
            _activeLobbyId = 0;
            _observedLobbyMembers.Clear();
            _lastSeenChatMessageId = 0;
            _richPresence.Remove("connect");
        }
    }

    private ulong AllocateUniqueLobbyId()
    {
        var processSegment = (ulong)(Environment.ProcessId % 100000) * 10000UL;
        while (true)
        {
            var sequence = (ulong)Interlocked.Increment(ref _globalLobbySequence);
            var candidate = BaseMockLobbyId + processSegment + sequence;
            if (!File.Exists(LobbyFilePath(candidate)))
            {
                return candidate;
            }
        }
    }

    private string LobbyLockPath(ulong lobbyId)
    {
        return Path.Combine(_mockDir, $"lobby_{lobbyId.ToString(CultureInfo.InvariantCulture)}.lock");
    }

    /// <summary>在独占锁文件保护下执行无返回值跨进程互斥操作。</summary>
    /// <param name="lockPath">锁文件路径。</param>
    /// <param name="action">持有文件锁期间执行的临界区回调。</param>
    /// <param name="timeout">可选的锁等待超时时长；留空时使用默认 2 秒退避上限。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    internal static void WithFileLock(
        string lockPath,
        Action action,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        _ = WithFileLock(
            lockPath,
            () =>
            {
                action();
                return true;
            },
            timeout,
            cancellationToken);
    }

    /// <summary>在独占锁文件保护下执行带返回值的跨进程互斥操作。</summary>
    /// <typeparam name="T">临界区返回值类型。</typeparam>
    /// <param name="lockPath">锁文件路径。</param>
    /// <param name="action">持有文件锁期间执行的临界区回调。</param>
    /// <param name="timeout">可选的锁等待超时时长；留空时使用默认 2 秒退避上限。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>临界区回调返回值。</returns>
    internal static T WithFileLock<T>(
        string lockPath,
        Func<T> action,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(lockPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var stream = AcquireLockStream(lockPath, timeout, cancellationToken);
        return action();
    }

    private static FileStream AcquireLockStream(string lockPath, TimeSpan? timeout, CancellationToken cancellationToken)
    {
        var waitMs = timeout.HasValue
            ? Math.Max(1L, (long)timeout.Value.TotalMilliseconds)
            : LockRetryMaxMilliseconds;
        var deadline = Environment.TickCount64 + waitMs;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                return new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (Environment.TickCount64 < deadline)
            {
                if (cancellationToken.WaitHandle.WaitOne(5))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                }
            }
            catch (IOException ex)
            {
                throw new TimeoutException($"Timed out acquiring file lock '{lockPath}'.", ex);
            }
        }
    }

    private void TryCollectPublicLobby(string file, SteamLobbyQueryOptions query, List<SteamLobbySnapshot> snapshots)
    {
        var record = ReadJson(file, LoopbackSteamJsonContext.Default.MockLobbyRecord);
        if (record is null || !record.Joinable || record.Visibility != SteamLobbyVisibility.Public)
        {
            return;
        }

        if ((query.ExcludeSelfHosted && record.HostSteamId == LocalSteamId) ||
            (query.ExcludeActiveLobby && record.LobbyId == _activeLobbyId))
        {
            return;
        }

        var metadata = CopyMetadata(record.Metadata);
        if (!MatchesStringFilters(metadata, query.StringFilters))
        {
            return;
        }

        var memberCount = Math.Max(1, record.Members?.Count ?? 1);
        var maxMembers = Math.Max(2, record.MaxMembers);
        if (query.MinimumAvailableSlots > 0 && maxMembers - memberCount < query.MinimumAvailableSlots)
        {
            return;
        }

        snapshots.Add(new SteamLobbySnapshot(record.LobbyId, record.HostSteamId, memberCount, maxMembers, metadata));
    }

    private static bool MatchesStringFilters(
        Dictionary<string, string> metadata,
        IReadOnlyDictionary<string, string>? filters)
    {
        if (filters is null || filters.Count == 0)
        {
            return true;
        }

        foreach (var (key, expected) in filters)
        {
            if (string.IsNullOrEmpty(key))
            {
                continue;
            }

            if (!metadata.TryGetValue(key, out var actual) ||
                !string.Equals(actual, expected ?? string.Empty, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private void PollInviteFile(string path, bool deleteAfterRead)
    {
        var invite = ReadJson(path, LoopbackSteamJsonContext.Default.MockInviteRecord);
        if (invite is null || invite.LobbyId == 0 || invite.FromSteamId == LocalSteamId)
        {
            return;
        }

        if (!_seenInviteNonces.Add(invite.Nonce))
        {
            return;
        }

        if (deleteAfterRead)
        {
            TryDeleteFile(path);
        }

        LobbyJoinRequested?.Invoke(this, new SteamLobbyJoinRequestedEventArgs(invite.LobbyId));
    }

    private string LobbyFilePath(ulong lobbyId)
    {
        return Path.Combine(_mockDir, $"lobby_{lobbyId.ToString(CultureInfo.InvariantCulture)}.json");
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

    /// <summary>生成指定模拟房主对应的路由协调文件路径。</summary>
    /// <param name="dir">协调根目录。</param>
    /// <param name="hostSteamId">房主 64 位模拟 SteamID。</param>
    /// <returns>完整文件路径。</returns>
    internal static string HostRoutePath(string dir, ulong hostSteamId)
    {
        return Path.Combine(dir, $"host_{hostSteamId.ToString(CultureInfo.InvariantCulture)}.json");
    }

    /// <summary>通过临时文件替换的方式原子写入 JSON 协调记录。</summary>
    /// <typeparam name="T">序列化对象类型。</typeparam>
    /// <param name="path">目标文件路径。</param>
    /// <param name="value">待写入对象。</param>
    /// <param name="jsonTypeInfo">源码生成的 JSON 类型元数据。</param>
    internal static void WriteJsonAtomic<T>(string path, T value, JsonTypeInfo<T> jsonTypeInfo)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = string.Create(CultureInfo.InvariantCulture, $"{path}.{Environment.ProcessId}.{Guid.NewGuid():N}.tmp");
        File.WriteAllText(tempPath, JsonSerializer.Serialize(value, jsonTypeInfo));
        File.Move(tempPath, path, overwrite: true);
    }

    /// <summary>安全读取并反序列化 JSON 协调记录；文件不存在或损坏时返回 <see langword="null" />。</summary>
    /// <typeparam name="T">目标记录类型。</typeparam>
    /// <param name="path">文件路径。</param>
    /// <param name="jsonTypeInfo">源码生成的 JSON 类型元数据。</param>
    /// <returns>反序列化结果，失败时返回 <see langword="null" />。</returns>
    internal static T? ReadJson<T>(string path, JsonTypeInfo<T> jsonTypeInfo) where T : class
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(File.ReadAllText(path), jsonTypeInfo);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    /// <summary>尽力删除指定协调文件，忽略瞬时 I/O 争用异常。</summary>
    /// <param name="path">待删除文件路径。</param>
    internal static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
    }

    /// <summary>
    ///     本机回环模拟大厅持久化记录。
    /// </summary>
    /// <param name="LobbyId">大厅 64 位标识。</param>
    /// <param name="HostSteamId">房主 64 位模拟 SteamID。</param>
    /// <param name="Joinable">当前是否允许加入。</param>
    /// <param name="MaxMembers">成员上限。</param>
    /// <param name="Visibility">大厅可见性。</param>
    /// <param name="Members">当前大厅成员列表。</param>
    /// <param name="Metadata">大厅元数据键值表。</param>
    internal sealed record MockLobbyRecord(
        ulong LobbyId,
        ulong HostSteamId,
        bool Joinable,
        int MaxMembers,
        SteamLobbyVisibility Visibility,
        List<ulong> Members,
        Dictionary<string, string> Metadata);

    /// <summary>
    ///     本机回环模拟大厅邀请记录。
    /// </summary>
    /// <param name="LobbyId">被邀请加入的大厅 ID。</param>
    /// <param name="FromSteamId">发起邀请的玩家 64 位模拟 SteamID。</param>
    /// <param name="Nonce">用于去重的邀请随机串。</param>
    internal sealed record MockInviteRecord(ulong LobbyId, ulong FromSteamId, string Nonce);
}
