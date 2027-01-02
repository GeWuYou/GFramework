// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Localization;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Codec;
using GFramework.Networking.Steam.Leaderboards;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Loopback;
using GFramework.Networking.Steam.Storage;
using GFramework.Networking.Steam.Transport;
using NUnit.Framework;

namespace GFramework.Networking.Steam.Tests;

/// <summary>
///     验证 Wave 0 Steam 联机传输、平台大厅可靠性、统计持久化、预初始化 Rich Presence 冲刷与排行榜结构化失败分类修复契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave0SteamReliabilityTests
{
    private static readonly IPacketCodec<string> Utf8Codec = new DelegatePacketCodec<string>(
        static value => Encoding.UTF8.GetBytes(value),
        TryDecodeUtf8);

    /// <summary>
    ///     验证新增的 <see cref="PeerDisconnectReason" /> 枚举值编号与
    ///     <see cref="PeerDisconnectReasonExtensions.IsRecoverable" /> 可恢复性分类语义。
    /// </summary>
    [Test]
    public void PeerDisconnectReason_ShouldPreserveEnumValuesAndClassifyRecoverability()
    {
        Assert.Multiple(() =>
        {
            Assert.That((int)PeerDisconnectReason.SupersededByReconnect, Is.EqualTo(7));
            Assert.That((int)PeerDisconnectReason.InboundQueueOverflow, Is.EqualTo(8));
            Assert.That((int)PeerDisconnectReason.AcceptFailed, Is.EqualTo(9));

            Assert.That(PeerDisconnectReason.RoomFull.IsRecoverable(), Is.False);
            Assert.That(PeerDisconnectReason.SupersededByReconnect.IsRecoverable(), Is.False);
            Assert.That(PeerDisconnectReason.ClosedLocally.IsRecoverable(), Is.False);
            Assert.That(PeerDisconnectReason.AcceptFailed.IsRecoverable(), Is.False);

            Assert.That(PeerDisconnectReason.Unknown.IsRecoverable(), Is.True);
            Assert.That(PeerDisconnectReason.PeerDisconnected.IsRecoverable(), Is.True);
            Assert.That(PeerDisconnectReason.HostDisconnected.IsRecoverable(), Is.True);
            Assert.That(PeerDisconnectReason.ConnectFailed.IsRecoverable(), Is.True);
            Assert.That(PeerDisconnectReason.ConnectTimeout.IsRecoverable(), Is.True);
            Assert.That(PeerDisconnectReason.InboundQueueOverflow.IsRecoverable(), Is.True);
        });
    }

    /// <summary>
    ///     验证 <see cref="SteamPeerTransport{TEnvelope}" /> 通过 <see cref="ISteamSocketsBackend.IsDisposed" />
    ///     识别非具体类后端与 <see cref="LoopbackSteamSocketsBackend" /> 的释放状态，并保持默认接口方法返回 <see langword="false" />。
    /// </summary>
    [Test]
    public void SocketsBackend_IsDisposed_ShouldWorkForCustomLoopbackAndDefaultInterfaceImplementations()
    {
        var customBackend = new CustomDisposableSocketsBackend();
        using var transport = new SteamPeerTransport<string>(Utf8Codec, customBackend);
        Assert.That(transport.StartHost(76561198000030001UL, maxClients: 2), Is.True);
        Assert.That(transport.IsActive, Is.True);
        Assert.That(transport.ConnectionState, Is.EqualTo(PeerConnectionState.Listening));

        customBackend.Dispose();
        Assert.Multiple(() =>
        {
            Assert.That(customBackend.IsDisposed, Is.True);
            Assert.That(transport.IsActive, Is.False);
            Assert.That(transport.IsConnected, Is.False);
            Assert.That(transport.CanReconnect, Is.False);
            Assert.That(transport.ConnectionState, Is.EqualTo(PeerConnectionState.Disconnected));
        });

        ISteamSocketsBackend dimBackend = new MinimalDimSocketsBackend();
        Assert.That(dimBackend.IsDisposed, Is.False);
        dimBackend.Dispose();

        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-wave0-sock-").FullName;
        try
        {
            var loopbackBackend = new LoopbackSteamSocketsBackend(mockDir, 76561199000030002UL);
            Assert.That(loopbackBackend.IsDisposed, Is.False);
            loopbackBackend.Dispose();
            Assert.That(loopbackBackend.IsDisposed, Is.True);
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    /// <summary>
    ///     验证主机侧半开握手超时配置边界校验，以及超时驱逐后释放 <c>MaxClients</c> 席位并拒绝滞后 <c>Connected</c> 事件。
    /// </summary>
    [Test]
    public void Host_PendingHandshakeTimeout_ShouldEvictStaleHalfOpenAndRestoreCapacity()
    {
        var defaults = new SteamPeerTransportOptions();
        Assert.That(defaults.PendingHandshakeTimeoutSeconds, Is.EqualTo(15.0));

        var backend = new CustomDisposableSocketsBackend();
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new SteamPeerTransport<string>(Utf8Codec, backend, new SteamPeerTransportOptions { PendingHandshakeTimeoutSeconds = 0.0 }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new SteamPeerTransport<string>(Utf8Codec, backend, new SteamPeerTransportOptions { PendingHandshakeTimeoutSeconds = -1.0 }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new SteamPeerTransport<string>(Utf8Codec, backend, new SteamPeerTransportOptions { PendingHandshakeTimeoutSeconds = double.NaN }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _ = new SteamPeerTransport<string>(Utf8Codec, backend, new SteamPeerTransportOptions { PendingHandshakeTimeoutSeconds = double.PositiveInfinity }));
        });

        using var host = new SteamPeerTransport<string>(
            Utf8Codec,
            backend,
            new SteamPeerTransportOptions { PendingHandshakeTimeoutSeconds = 2.0 });
        Assert.That(host.StartHost(76561198000030101UL, maxClients: 1), Is.True);

        // 句柄 10 进入半开握手并永不发送 Connected，占据唯一名额。
        backend.Events.Enqueue(new SteamSocketEvent(10u, 1u, 76561198000030102UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        host.Poll(0.0);

        // 在超时前，新玩家（句柄 11）因满房被拒绝。
        backend.Events.Enqueue(new SteamSocketEvent(11u, 1u, 76561198000030103UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        host.Poll(0.0);
        Assert.That(backend.ClosedConnections, Does.Contain((11u, 1001, "room_full")));

        // 非有限与非正步长以及尚未到达阈值的正常步长均不得误驱逐。
        host.Poll(double.NaN);
        host.Poll(double.PositiveInfinity);
        host.Poll(double.NegativeInfinity);
        host.Poll(-3.0);
        host.Poll(1.5);
        Assert.That(backend.ClosedConnections, Does.Not.Contain((10u, 1002, "connect_timeout")));

        // 累计超过 2.0 秒后自动驱逐半开句柄 10。
        host.Poll(0.6);
        Assert.That(backend.ClosedConnections, Does.Contain((10u, 1002, "connect_timeout")));

        // 滞后的 Connected 事件不得复活已驱逐句柄 10。
        backend.Events.Enqueue(new SteamSocketEvent(10u, 1u, 76561198000030102UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll(0.016);
        Assert.That(host.ConnectedPeers, Is.Empty);

        // 名额恢复后，新玩家（句柄 12）顺利连入。
        backend.Events.Enqueue(new SteamSocketEvent(12u, 1u, 76561198000030103UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.Events.Enqueue(new SteamSocketEvent(12u, 1u, 76561198000030103UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll(0.016);

        Assert.Multiple(() =>
        {
            Assert.That(host.ConnectedPeers, Has.Count.EqualTo(1));
            Assert.That(host.TryGetPeerSteamId(host.RemotePeerId!.Value, out var joinedSteamId), Is.True);
            Assert.That(joinedSteamId, Is.EqualTo(76561198000030103UL));
        });
    }

    /// <summary>
    ///     验证私有原因码 <c>1001..1005</c> 在客机断连回调中被精确映射为强类型 <see cref="PeerDisconnectReason" />
    ///     并继续透传 <see cref="TransportDisconnectedEventArgs.TransportErrorCode" />。
    /// </summary>
    /// <param name="errorCode">私有底层错误码。</param>
    /// <param name="debugReason">诊断原因文本。</param>
    /// <param name="wasConnected">断连前客机是否已处于已连接态。</param>
    /// <param name="expectedReason">期望映射后的强类型断连原因。</param>
    /// <param name="expectedRecoverable">期望的可恢复性分类。</param>
    [TestCase(1001, "room_full", false, PeerDisconnectReason.RoomFull, false)]
    [TestCase(1002, "connect_timeout", false, PeerDisconnectReason.ConnectTimeout, true)]
    [TestCase(1003, "accept_failed", false, PeerDisconnectReason.AcceptFailed, false)]
    [TestCase(1004, "superseded_by_reconnect", true, PeerDisconnectReason.SupersededByReconnect, false)]
    [TestCase(1005, "inbound_queue_overflow", true, PeerDisconnectReason.InboundQueueOverflow, true)]
    public void ClientDisconnect_PrivateErrorCodes1001To1005_ShouldMapToTypedReasonAndPreserveErrorCode(
        int errorCode,
        string debugReason,
        bool wasConnected,
        PeerDisconnectReason expectedReason,
        bool expectedRecoverable)
    {
        var backend = new CustomDisposableSocketsBackend();
        using var client = new SteamPeerTransport<string>(Utf8Codec, backend);

        TransportDisconnectedEventArgs? disconnected = null;
        client.Disconnected += (_, args) => disconnected = args;

        Assert.That(client.JoinHost(76561198000030201UL), Is.True);
        if (wasConnected)
        {
            backend.Events.Enqueue(new SteamSocketEvent(
                2u,
                0u,
                76561198000030201UL,
                SteamConnectionState.Connecting,
                SteamConnectionState.Connected));
            client.Poll();
        }

        backend.Events.Enqueue(new SteamSocketEvent(
            2u,
            0u,
            76561198000030201UL,
            wasConnected ? SteamConnectionState.Connected : SteamConnectionState.Connecting,
            SteamConnectionState.ClosedByPeer,
            errorCode,
            debugReason));
        client.Poll();

        Assert.Multiple(() =>
        {
            Assert.That(disconnected, Is.Not.Null);
            Assert.That(disconnected!.Reason, Is.EqualTo(expectedReason));
            Assert.That(disconnected.Reason.IsRecoverable(), Is.EqualTo(expectedRecoverable));
            Assert.That(disconnected.TransportErrorCode, Is.EqualTo(errorCode));
            Assert.That(disconnected.DiagnosticReason, Is.EqualTo(debugReason));
        });
    }

    /// <summary>
    ///     验证 <see cref="ISteamPlatform.StoreStats" /> 在回环平台、空平台、未初始化原生平台与默认接口方法实现上行为一致。
    /// </summary>
    [Test]
    public void StoreStats_ShouldReflectAvailabilityAcrossPlatformsAndDefaultInterfaceMethod()
    {
        using var nullPlatform = new NullSteamPlatform();
        using var uninitializedSteam = new SteamworksPlatform();
        using var loopback = new LoopbackSteamPlatform();
        using var minimalDim = new MinimalDimSteamPlatform();
        ISteamPlatform dimPlatform = minimalDim;

        var loopbackBeforeInit = loopback.StoreStats();
        loopback.Initialize();
        var loopbackAfterInit = loopback.StoreStats();
        loopback.Shutdown();
        var loopbackAfterShutdown = loopback.StoreStats();

        Assert.Multiple(() =>
        {
            Assert.That(nullPlatform.StoreStats(), Is.False);
            Assert.That(uninitializedSteam.StoreStats(), Is.False);
            Assert.That(dimPlatform.StoreStats(), Is.False);
            Assert.That(loopbackBeforeInit, Is.False);
            Assert.That(loopbackAfterInit, Is.True);
            Assert.That(loopbackAfterShutdown, Is.False);
        });
    }

    /// <summary>
    ///     验证 <see cref="ISteamPlatform.CreateLobbyAsync(int, SteamLobbyVisibility, bool, IReadOnlyDictionary{string, string}, CancellationToken)" />
    ///     在 <c>initiallyJoinable = false</c> 时于返回前关闭加入许可，且默认接口方法重载同样自动调用 <c>SetLobbyJoinable(..., false)</c>。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task CreateLobbyAsync_InitiallyJoinableFalse_ShouldBlockJoiningUntilReEnabled()
    {
        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-wave0-joinable-").FullName;
        try
        {
            using var host = CreateInitializedLoopbackPeer(mockDir, 76561199000030301UL);
            using var guest = CreateInitializedLoopbackPeer(mockDir, 76561199000030302UL);

            var metadata = new Dictionary<string, string>(StringComparer.Ordinal) { ["phase"] = "preparing" };
            var created = await host.CreateLobbyAsync(
                4,
                SteamLobbyVisibility.Public,
                initiallyJoinable: false,
                metadata).ConfigureAwait(false);
            Assert.That(created.Success, Is.True);
            var lobbyId = created.Lobby!.LobbyId;

            var publicWhileClosed = await guest.RequestPublicLobbiesAsync().ConfigureAwait(false);
            var joinWhileClosed = await guest.JoinLobbyAsync(lobbyId).ConfigureAwait(false);

            host.SetLobbyJoinable(lobbyId, joinable: true);
            var joinAfterOpen = await guest.JoinLobbyAsync(lobbyId).ConfigureAwait(false);

            using var dimPlatformImpl = new MinimalDimSteamPlatform();
            ISteamPlatform dimPlatform = dimPlatformImpl;
            var dimCreated = await dimPlatform.CreateLobbyAsync(
                4,
                SteamLobbyVisibility.Public,
                initiallyJoinable: false).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(created.Lobby.Metadata["phase"], Is.EqualTo("preparing"));
                Assert.That(publicWhileClosed.Lobbies, Is.Empty);
                Assert.That(joinWhileClosed.Success, Is.False);
                Assert.That(joinAfterOpen.Success, Is.True);
                Assert.That(dimCreated.Success, Is.True);
                Assert.That(dimPlatformImpl.JoinableCalls, Has.Count.EqualTo(1));
                Assert.That(dimPlatformImpl.JoinableCalls[0], Is.EqualTo((777001UL, false)));
            });
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    /// <summary>
    ///     验证建房或加房失败时完整保留调用方原有活跃大厅与 Rich Presence <c>connect</c> 字段，
    ///     仅在新大厅成功建立或加入后才离开旧大厅。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task LoopbackPlatform_FailedCreateOrJoin_ShouldPreservePreviousLobbyUntilNewLobbySucceeds()
    {
        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-wave0-preserve-").FullName;
        try
        {
            using var hostA = CreateInitializedLoopbackPeer(mockDir, 76561199000030401UL);
            using var hostB = CreateInitializedLoopbackPeer(mockDir, 76561199000030402UL);
            using var guest = CreateInitializedLoopbackPeer(mockDir, 76561199000030403UL);

            var lobbyA = (await hostA.CreateLobbyAsync(4, SteamLobbyVisibility.Public).ConfigureAwait(false)).Lobby!.LobbyId;
            var closedLobbyB = (await hostB.CreateLobbyAsync(4, SteamLobbyVisibility.Public, initiallyJoinable: false).ConfigureAwait(false)).Lobby!.LobbyId;

            var invalidMeta = new Dictionary<string, string>(StringComparer.Ordinal) { [new string('k', 512)] = "too-long" };
            var failedCreate = await hostA.CreateLobbyAsync(4, SteamLobbyVisibility.Public, invalidMeta).ConfigureAwait(false);
            var failedJoinMissing = await hostA.JoinLobbyAsync(999999999999UL).ConfigureAwait(false);
            var joinedA = await guest.JoinLobbyAsync(lobbyA).ConfigureAwait(false);
            var failedJoinClosedB = await guest.JoinLobbyAsync(closedLobbyB).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(failedCreate.Success, Is.False);
                Assert.That(failedJoinMissing.Success, Is.False);
                Assert.That(hostA.ActiveLobbyId, Is.EqualTo(lobbyA));
                Assert.That(hostA.RichPresence["connect"], Does.Contain(lobbyA.ToString(CultureInfo.InvariantCulture)));
                Assert.That(joinedA.Success, Is.True);
                Assert.That(failedJoinClosedB.Success, Is.False);
                Assert.That(guest.ActiveLobbyId, Is.EqualTo(lobbyA));
                Assert.That(guest.IsLobbyMember(lobbyA, guest.LocalSteamId), Is.True);
                Assert.That(guest.RichPresence["connect"], Does.Contain(lobbyA.ToString(CultureInfo.InvariantCulture)));
            });

            hostB.SetLobbyJoinable(closedLobbyB, joinable: true);
            var switchedToB = await guest.JoinLobbyAsync(closedLobbyB).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(switchedToB.Success, Is.True);
                Assert.That(guest.ActiveLobbyId, Is.EqualTo(closedLobbyB));
                Assert.That(guest.IsLobbyMember(lobbyA, guest.LocalSteamId), Is.False);
                Assert.That(guest.IsLobbyMember(closedLobbyB, guest.LocalSteamId), Is.True);
                Assert.That(guest.RichPresence["connect"], Does.Contain(closedLobbyB.ToString(CultureInfo.InvariantCulture)));
            });
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    /// <summary>
    ///     验证初始化前写入的 Rich Presence 状态会在初始化完成时立即冲刷，
    ///     且 <see cref="SteamworksPlatform.Shutdown" /> 会显式调用 <see cref="SteamworksRemoteStorage.Shutdown" />。
    /// </summary>
    [Test]
    public void Platform_PreInitRichPresenceFlushAndRemoteStorageShutdown_ShouldExecute()
    {
        var flushed = new List<(string Key, string? Value)>();
        var shutdownCalls = 0;
        using var steamPlatform = new SteamworksPlatform(
            options: null,
            shutdownSteamApi: () => shutdownCalls++,
            setNativeRichPresence: (key, value) => flushed.Add((key, value)));

        steamPlatform.SetRichPresenceStatus("InMenu", "PreInit");
        Assert.That(flushed, Is.Empty);

        steamPlatform.MarkInitializedForTesting();
        Assert.That(flushed, Has.Count.EqualTo(1));
        Assert.That(flushed[0], Is.EqualTo(("status", "InMenu: PreInit")));

        var remoteStorage = (SteamworksRemoteStorage)steamPlatform.RemoteStorage;
        Assert.That(remoteStorage.ShutdownCallCount, Is.Zero);

        steamPlatform.Shutdown();
        Assert.Multiple(() =>
        {
            Assert.That(remoteStorage.ShutdownCallCount, Is.EqualTo(1));
            Assert.That(shutdownCalls, Is.EqualTo(1));
        });

        using var loopback = new LoopbackSteamPlatform();
        loopback.SetRichPresenceStatus("InMenu", "LoopbackPreInit");
        Assert.That(loopback.RichPresence.ContainsKey("status"), Is.False);
        loopback.Initialize();
        Assert.That(loopback.RichPresence["status"], Is.EqualTo("InMenu: LoopbackPreInit"));
    }

    /// <summary>
    ///     验证空排行榜客户端、内存排行榜客户端及 <see cref="SteamLeaderboardQueryResult" /> 默认构造的
    ///     <see cref="SteamLeaderboardFailureKind" /> 分类语义。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task InMemoryAndNullLeaderboards_FailureKind_ShouldClassifyUnavailableNotFoundAndSuccess()
    {
        var positionalDefault = new SteamLeaderboardQueryResult(Success: true, "board", [], 0);
        var nullResult = await NullSteamLeaderboardClient.Instance
            .QueryEntriesAsync(new SteamLeaderboardQueryRequest("any"))
            .ConfigureAwait(false);

        var available = false;
        var inMemory = new InMemorySteamLeaderboardClient(() => available);
        var memUnavailable = await inMemory
            .QueryEntriesAsync(new SteamLeaderboardQueryRequest("daily"))
            .ConfigureAwait(false);

        available = true;
        var memNotFound = await inMemory
            .QueryEntriesAsync(new SteamLeaderboardQueryRequest("missing_board"))
            .ConfigureAwait(false);

        inMemory.SeedEntry("daily", 76561199000030501UL, "PlayerOne", 100);
        var memSuccess = await inMemory
            .QueryEntriesAsync(new SteamLeaderboardQueryRequest("daily"))
            .ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(positionalDefault.FailureKind, Is.EqualTo(SteamLeaderboardFailureKind.None));
            Assert.That(nullResult.Success, Is.False);
            Assert.That(nullResult.FailureKind, Is.EqualTo(SteamLeaderboardFailureKind.Unavailable));
            Assert.That(memUnavailable.Success, Is.False);
            Assert.That(memUnavailable.FailureKind, Is.EqualTo(SteamLeaderboardFailureKind.Unavailable));
            Assert.That(memNotFound.Success, Is.False);
            Assert.That(memNotFound.FailureKind, Is.EqualTo(SteamLeaderboardFailureKind.NotFound));
            Assert.That(memSuccess.Success, Is.True);
            Assert.That(memSuccess.FailureKind, Is.EqualTo(SteamLeaderboardFailureKind.None));
        });
    }

    /// <summary>
    ///     验证 <see cref="SteamworksLeaderboardClient" /> 对不可用、预取消与主线程调度超时路径分别输出
    ///     <see cref="SteamLeaderboardFailureKind.Unavailable" />、<see cref="SteamLeaderboardFailureKind.Cancelled" /> 与
    ///     <see cref="SteamLeaderboardFailureKind.Timeout" />。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SteamworksLeaderboardClient_FailureKind_ShouldClassifyUnavailableCancelledAndTimeout()
    {
        var unavailSteamClient = new SteamworksLeaderboardClient(static () => false);
        var steamUnavailable = await unavailSteamClient
            .QueryEntriesAsync(new SteamLeaderboardQueryRequest("daily"))
            .ConfigureAwait(false);

        var availSteamClient = new SteamworksLeaderboardClient(static () => true);
        using var cancelledCts = new CancellationTokenSource();
        await cancelledCts.CancelAsync().ConfigureAwait(false);
        var steamCancelled = await availSteamClient
            .QueryEntriesAsync(new SteamLeaderboardQueryRequest("daily"), cancelledCts.Token)
            .ConfigureAwait(false);

        var steamTimeout = await RunLeaderboardTimeoutProbeAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(steamUnavailable.Success, Is.False);
            Assert.That(steamUnavailable.FailureKind, Is.EqualTo(SteamLeaderboardFailureKind.Unavailable));
            Assert.That(steamCancelled.Success, Is.False);
            Assert.That(steamCancelled.FailureKind, Is.EqualTo(SteamLeaderboardFailureKind.Cancelled));
            Assert.That(steamTimeout.Success, Is.False);
            Assert.That(steamTimeout.FailureKind, Is.EqualTo(SteamLeaderboardFailureKind.Timeout));
        });
    }

    private static async Task<SteamLeaderboardQueryResult> RunLeaderboardTimeoutProbeAsync()
    {
        var dispatcher = new SteamMainThreadDispatcher();
        dispatcher.BindCurrentThread();
        var timeoutSteamClient = new SteamworksLeaderboardClient(
            static () => true,
            operationTimeout: TimeSpan.FromMilliseconds(30),
            log: null,
            mainThreadDispatcher: dispatcher);
        var result = await Task.Run(() =>
            timeoutSteamClient.QueryEntriesAsync(new SteamLeaderboardQueryRequest("daily"))).ConfigureAwait(false);
        dispatcher.Drain();
        return result;
    }

    private static LoopbackSteamPlatform CreateInitializedLoopbackPeer(string mockDir, ulong steamId)
    {
        var platform = new LoopbackSteamPlatform(new LoopbackSteamOptions
        {
            MockDirectory = mockDir,
            LocalSteamId = steamId,
        });
        platform.Initialize();
        return platform;
    }

    private static bool TryDecodeUtf8(
        ReadOnlySpan<byte> payload,
        [NotNullWhen(true)] out string? envelope,
        out string? error)
    {
        envelope = Encoding.UTF8.GetString(payload);
        error = null;
        return true;
    }

    private static void TryDeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    private sealed class CustomDisposableSocketsBackend : ISteamSocketsBackend
    {
        private bool _disposed;

        /// <summary>获取待排空的模拟套接字事件队列。</summary>
        internal Queue<SteamSocketEvent> Events { get; } = new();

        /// <summary>获取已关闭连接句柄、原因码与诊断文本记录。</summary>
        internal List<(uint Connection, int ReasonCode, string DebugReason)> ClosedConnections { get; } = [];

        /// <inheritdoc />
        public bool IsDisposed => _disposed;

        /// <inheritdoc />
        public uint CreateListenSocket(int virtualPort) => _disposed ? 0u : 1u;

        /// <inheritdoc />
        public void CloseListenSocket(uint listenSocket)
        {
        }

        /// <inheritdoc />
        public uint Connect(ulong remoteSteamId, int virtualPort) => _disposed ? 0u : 2u;

        /// <inheritdoc />
        public bool AcceptConnection(uint connection) => !_disposed;

        /// <inheritdoc />
        public void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)
        {
            ClosedConnections.Add((connection, reason, debugReason));
        }

        /// <inheritdoc />
        public bool SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable) => !_disposed;

        /// <inheritdoc />
        public void FlushMessages(uint connection)
        {
        }

        /// <inheritdoc />
        public void ReceiveMessages(uint connection, Action<byte[]> onPayload)
        {
        }

        /// <inheritdoc />
        public void DrainEvents(Action<SteamSocketEvent> onEvent)
        {
            while (Events.Count > 0)
            {
                onEvent(Events.Dequeue());
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _disposed = true;
        }
    }

    private sealed class MinimalDimSocketsBackend : ISteamSocketsBackend
    {
        /// <inheritdoc />
        public uint CreateListenSocket(int virtualPort) => 1u;

        /// <inheritdoc />
        public void CloseListenSocket(uint listenSocket)
        {
        }

        /// <inheritdoc />
        public uint Connect(ulong remoteSteamId, int virtualPort) => 2u;

        /// <inheritdoc />
        public bool AcceptConnection(uint connection) => true;

        /// <inheritdoc />
        public void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)
        {
        }

        /// <inheritdoc />
        public bool SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable) => true;

        /// <inheritdoc />
        public void FlushMessages(uint connection)
        {
        }

        /// <inheritdoc />
        public void ReceiveMessages(uint connection, Action<byte[]> onPayload)
        {
        }

        /// <inheritdoc />
        public void DrainEvents(Action<SteamSocketEvent> onEvent)
        {
        }

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }

    private sealed class MinimalDimSteamPlatform : ISteamPlatform
    {
        /// <summary>获取通过 <see cref="SetLobbyJoinable" /> 记录的全部调用参数。</summary>
        internal List<(ulong LobbyId, bool Joinable)> JoinableCalls { get; } = [];

        /// <inheritdoc />
        public bool IsAvailable => true;

        /// <inheritdoc />
        public bool IsMockMode => true;

        /// <inheritdoc />
        public string DiagnosticsMode => "test";

        /// <inheritdoc />
        public SteamInitFailureKind InitFailureKind => SteamInitFailureKind.None;

        /// <inheritdoc />
        public string InitFailureDetail => string.Empty;

        /// <inheritdoc />
        public LocalizedMessage StatusNotice => LocalizedMessage.Of("steam.test");

        /// <inheritdoc />
        public ulong LocalSteamId => 76561199000030999UL;

        /// <inheritdoc />
        public string LocalPersonaName => "DimTester";

        /// <inheritdoc />
        public ulong ActiveLobbyId => 0;

        /// <inheritdoc />
        public ISteamRemoteStorage RemoteStorage => NullSteamRemoteStorage.Instance;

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
            var snapshot = new SteamLobbySnapshot(777001UL, LocalSteamId, 1, maxMembers, new Dictionary<string, string>(StringComparer.Ordinal));
            return Task.FromResult(new SteamLobbyOperationResult(Success: true, snapshot));
        }

        /// <inheritdoc />
        public Task<SteamLobbyOperationResult> JoinLobbyAsync(ulong lobbyId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: StatusNotice));

        /// <inheritdoc />
        public Task<SteamLobbyListResult> RequestPublicLobbiesAsync(
            SteamLobbyQueryOptions? query = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new SteamLobbyListResult(Success: false, [], StatusNotice));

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
            JoinableCalls.Add((lobbyId, joinable));
        }

        /// <inheritdoc />
        public void LeaveLobby(ulong lobbyId)
        {
        }

        /// <inheritdoc />
        public Task<bool> SendLobbyChatMessageAsync(
            ulong lobbyId,
            string message,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        /// <inheritdoc />
        public bool OpenInviteOverlay(ulong lobbyId) => false;

        /// <inheritdoc />
        public SteamPeerTransport<TEnvelope> CreateHostTransport<TEnvelope>(
            IPacketCodec<TEnvelope> codec,
            ulong lobbyId,
            int maxClients,
            SteamPeerTransportOptions? options = null) =>
            throw new NotSupportedException();

        /// <inheritdoc />
        public SteamPeerTransport<TEnvelope> CreateClientTransport<TEnvelope>(
            IPacketCodec<TEnvelope> codec,
            ulong lobbyId,
            ulong hostSteamId,
            SteamPeerTransportOptions? options = null) =>
            throw new NotSupportedException();

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }
}
