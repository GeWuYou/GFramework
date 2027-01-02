// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Localization;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Codec;
using GFramework.Networking.Reliability;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Storage;
using GFramework.Networking.Steam.Transport;
using GFramework.Networking.Steam.Ugc;
using NUnit.Framework;

namespace GFramework.Networking.Steam.Tests;

/// <summary>
///     纯内存验证 Wave 1 的 <see cref="IPeerTransportDiagnostics" /> 传输诊断接入与
///     <see cref="ISteamUgcClient" /> / <see cref="NullSteamUgcClient" /> / <see cref="SteamworksUgcClient" /> 契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave1SteamUgcAndDiagnosticsTests
{
    private static readonly IPacketCodec<string> Utf8Codec = new DelegatePacketCodec<string>(
        static value => Encoding.UTF8.GetBytes(value),
        TryDecodeUtf8);

    /// <summary>
    ///     验证客机 <see cref="SteamPeerTransport{TEnvelope}" /> 实现 <see cref="IPeerTransportDiagnostics" />，
    ///     正确映射 RTT、EWMA 抖动、丢包率、待发字节、吞吐速率、最近心跳与收包时间戳，且不破坏原有
    ///     <see cref="SteamPeerTransport{TEnvelope}.TryGetPeerDiagnostics" /> 契约。
    /// </summary>
    [Test]
    public void SteamPeerTransport_ClientDiagnostics_ShouldTrackRttJitterLossAndTimestamps()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.Zero));
        var backend = new DiagnosticsSocketsBackend();
        using var client = new SteamPeerTransport<string>(
            Utf8Codec,
            backend,
            new SteamPeerTransportOptions { TimeProvider = clock });

        Assert.That(client, Is.InstanceOf<IPeerTransportDiagnostics>());
        Assert.That(client.TryCapturePeerDiagnostics(NetworkingConstants.HostPeerId, out _), Is.False);
        Assert.That(client.CaptureTransportDiagnostics().ConnectionState, Is.EqualTo(PeerConnectionState.Idle));

        Assert.That(client.JoinHost(76561198000040001UL), Is.True);
        backend.Events.Enqueue(new SteamSocketEvent(2u, 0u, 76561198000040001UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        client.Poll();

        backend.DiagnosticsByConnection[2u] = new SteamConnectionDiagnostics(40, 512, 128, 4096f, 2048f, 0.95f, 0.90f);
        clock.Advance(TimeSpan.FromSeconds(1));
        backend.InboundPayloads[2u] = new Queue<byte[]>([Encoding.UTF8.GetBytes("hello")]);
        client.Poll();

        Assert.That(client.TryGetPeerDiagnostics(NetworkingConstants.HostPeerId, out var rawSteamDiag), Is.True);
        Assert.That(rawSteamDiag.PingMs, Is.EqualTo(40));

        Assert.That(client.TryCapturePeerDiagnostics(NetworkingConstants.HostPeerId, out var first), Is.True);
        backend.DiagnosticsByConnection[2u] = backend.DiagnosticsByConnection[2u] with
        {
            PingMs = 72,
        };
        var second = client.CaptureTransportDiagnostics();
        AssertClientSnapshots(first, second, clock.GetUtcNow());

        client.Close();
        Assert.That(client.TryCapturePeerDiagnostics(NetworkingConstants.HostPeerId, out _), Is.False);
        Assert.That(client.CaptureTransportDiagnostics().ConnectionState, Is.EqualTo(PeerConnectionState.Disconnected));
    }

    private static void AssertClientSnapshots(
        PeerTransportDiagnosticsSnapshot first,
        PeerTransportDiagnosticsSnapshot second,
        DateTimeOffset expectedPacketUtc)
    {
        Assert.Multiple(() =>
        {
            Assert.That(first.PeerId, Is.EqualTo(NetworkingConstants.HostPeerId));
            Assert.That(first.ConnectionState, Is.EqualTo(PeerConnectionState.Connected));
            Assert.That(first.RoundTripTimeMs, Is.EqualTo(40.0));
            Assert.That(first.JitterMs, Is.EqualTo(0.0));
            Assert.That(first.PacketLossRatio, Is.EqualTo(0.10).Within(1e-5));
            Assert.That(first.PendingSendBytes, Is.EqualTo(640L));
            Assert.That(first.OutBytesPerSecond, Is.EqualTo(4096.0).Within(1e-3));
            Assert.That(first.InBytesPerSecond, Is.EqualTo(2048.0).Within(1e-3));
            Assert.That(first.LastPacketReceivedUtc, Is.EqualTo(expectedPacketUtc));
            Assert.That(second.RoundTripTimeMs, Is.EqualTo(72.0));
            Assert.That(second.JitterMs, Is.EqualTo(2.0).Within(1e-6));
        });
    }

    /// <summary>
    ///     验证主机 <see cref="SteamPeerTransport{TEnvelope}" /> 对多对等体的聚合诊断统计与回退路径（后端不支持实时指标时）。
    /// </summary>
    [Test]
    public void SteamPeerTransport_HostDiagnostics_ShouldAggregateConnectedPeersAndSupportFallbackBackend()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 3, 2, 0, 0, 0, TimeSpan.Zero));
        var backend = new DiagnosticsSocketsBackend();
        using var host = new SteamPeerTransport<string>(
            Utf8Codec,
            backend,
            new SteamPeerTransportOptions { TimeProvider = clock });

        Assert.That(host.StartHost(76561198000040100UL, maxClients: 4), Is.True);
        ConnectHostPeer(host, backend, connectionHandle: 10u, remoteSteamId: 76561198000040101UL);
        ConnectHostPeer(host, backend, connectionHandle: 11u, remoteSteamId: 76561198000040102UL);

        backend.DiagnosticsByConnection[10u] = new SteamConnectionDiagnostics(
            PingMs: 30,
            PendingReliableBytes: 100,
            PendingUnreliableBytes: 50,
            OutBytesPerSecond: 1000f,
            InBytesPerSecond: 500f,
            LocalConnectionQuality: 1.0f,
            RemoteConnectionQuality: 0.98f);
        backend.DiagnosticsByConnection[11u] = new SteamConnectionDiagnostics(
            PingMs: 50,
            PendingReliableBytes: 300,
            PendingUnreliableBytes: 0,
            OutBytesPerSecond: 2000f,
            InBytesPerSecond: 1500f,
            LocalConnectionQuality: 0.85f,
            RemoteConnectionQuality: 0.90f);

        var aggregate = host.CaptureTransportDiagnostics();
        Assert.Multiple(() =>
        {
            Assert.That(aggregate.PeerId, Is.EqualTo(0));
            Assert.That(aggregate.ConnectionState, Is.EqualTo(PeerConnectionState.Connected));
            Assert.That(aggregate.RoundTripTimeMs, Is.EqualTo(40.0).Within(1e-6));
            Assert.That(aggregate.PacketLossRatio, Is.EqualTo(0.15).Within(1e-5));
            Assert.That(aggregate.PendingSendBytes, Is.EqualTo(450L));
            Assert.That(aggregate.OutBytesPerSecond, Is.EqualTo(3000.0).Within(1e-3));
            Assert.That(aggregate.InBytesPerSecond, Is.EqualTo(2000.0).Within(1e-3));
            Assert.That(aggregate.LastHeartbeatUtc, Is.EqualTo(clock.GetUtcNow()));
        });

        // 后端不再提供实时 SDR 指标时，仍应安全返回基础连接诊断而非失败。
        backend.DiagnosticsByConnection.Clear();
        var peerId = host.RemotePeerId!.Value;
        Assert.That(host.TryCapturePeerDiagnostics(peerId, out var fallbackSnap), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(fallbackSnap.ConnectionState, Is.EqualTo(PeerConnectionState.Connected));
            Assert.That(fallbackSnap.PacketLossRatio, Is.Null);
            Assert.That(fallbackSnap.PendingSendBytes, Is.EqualTo(0L));
        });
    }

    /// <summary>
    ///     验证高入站流量导致的延迟入站缓冲积压绝不会计入 <see cref="PeerTransportDiagnosticsSnapshot.SendQueueDepth" />，
    ///     避免在出站队列空闲时误触发 <see cref="PeerBackpressureController" /> 节流或断开保护。
    /// </summary>
    [Test]
    public void SteamPeerTransport_DeferredInboundTraffic_ShouldNotThrottleOutboundBackpressure()
    {
        var backend = new DiagnosticsSocketsBackend();
        using var client = new SteamPeerTransport<string>(
            Utf8Codec,
            backend,
            new SteamPeerTransportOptions
            {
                MaxPacketsPerPoll = 1,
                MaxDeferredInboundPacketsPerPeer = 64,
            });

        Assert.That(client.JoinHost(76561198000040201UL), Is.True);
        backend.Events.Enqueue(new SteamSocketEvent(
            2u,
            0u,
            76561198000040201UL,
            SteamConnectionState.Connecting,
            SteamConnectionState.Connected));
        client.Poll();

        var inbound = new Queue<byte[]>();
        for (var i = 0; i < 20; i++)
        {
            inbound.Enqueue(Encoding.UTF8.GetBytes("burst"));
        }

        backend.InboundPayloads[2u] = inbound;
        client.Poll();

        Assert.That(client.TryCapturePeerDiagnostics(NetworkingConstants.HostPeerId, out var peerSnapshot), Is.True);
        var aggregate = client.CaptureTransportDiagnostics();
        var controller = new PeerBackpressureController(new PeerBackpressureOptions
        {
            LowWatermarkMessages = 2,
            HighWatermarkMessages = 5,
            DropNonCriticalMessages = 10,
            DisconnectMessages = 15,
        });
        var backpressure = controller.Update(peerSnapshot);

        Assert.Multiple(() =>
        {
            Assert.That(peerSnapshot.SendQueueDepth, Is.EqualTo(0));
            Assert.That(peerSnapshot.PendingSendBytes, Is.EqualTo(0L));
            Assert.That(aggregate.SendQueueDepth, Is.EqualTo(0));
            Assert.That(backpressure.Action, Is.EqualTo(BackpressureAction.Normal));
        });
    }

    /// <summary>
    ///     验证 <see cref="NullSteamUgcClient" /> 与 <see cref="ISteamPlatform.Ugc" /> 默认接口方法契约。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task NullUgcAndPlatformDim_ShouldReturnSafeUnavailableResults()
    {
        using var nullPlatform = new NullSteamPlatform();
        ISteamPlatform dimPlatform = new MinimalDimSteamPlatform();

        var query = await NullSteamUgcClient.Instance.QueryItemsAsync([1001UL]).ConfigureAwait(false);
        var subscribe = await NullSteamUgcClient.Instance.SubscribeItemAsync(1001UL).ConfigureAwait(false);
        var unsubscribe = await NullSteamUgcClient.Instance.UnsubscribeItemAsync(1001UL).ConfigureAwait(false);
        var download = await NullSteamUgcClient.Instance.DownloadItemAsync(1001UL).ConfigureAwait(false);
        var read = NullSteamUgcClient.Instance.ReadContentFile(1001UL, "manifest.json");

        Assert.Multiple(() =>
        {
            Assert.That(nullPlatform.Ugc, Is.SameAs(NullSteamUgcClient.Instance));
            Assert.That(dimPlatform.Ugc, Is.SameAs(NullSteamUgcClient.Instance));
            Assert.That(NullSteamUgcClient.Instance.IsAvailable, Is.False);
            Assert.That(NullSteamUgcClient.Instance.GetSubscribedItemIds(), Is.Empty);
            Assert.That(NullSteamUgcClient.Instance.GetItemState(1001UL), Is.EqualTo(SteamUgcItemState.None));
            Assert.That(NullSteamUgcClient.Instance.TryGetItemInstallInfo(1001UL, out _), Is.False);
            Assert.That(NullSteamUgcClient.Instance.ListContentFiles(1001UL), Is.Empty);
            Assert.That(query.FailureKind, Is.EqualTo(SteamUgcFailureKind.Unavailable));
            Assert.That(subscribe.FailureKind, Is.EqualTo(SteamUgcFailureKind.Unavailable));
            Assert.That(unsubscribe.FailureKind, Is.EqualTo(SteamUgcFailureKind.Unavailable));
            Assert.That(download.FailureKind, Is.EqualTo(SteamUgcFailureKind.Unavailable));
            Assert.That(read.FailureKind, Is.EqualTo(SteamUgcFailureKind.Unavailable));
        });
    }

    /// <summary>
    ///     验证 <see cref="SteamworksUgcClient" /> 在未初始化、非法请求、预取消、超时以及平台关闭阶段的安全行为。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SteamworksUgcClient_ShouldHandleUnavailableInvalidCancelledTimeoutAndShutdownSafely()
    {
        var offlineClient = new SteamworksUgcClient(static () => false);
        var offlineQuery = await offlineClient.QueryItemsAsync([123UL]).ConfigureAwait(false);
        var offlineSubscribe = await offlineClient.SubscribeItemAsync(123UL).ConfigureAwait(false);
        var offlineRead = offlineClient.ReadContentFile(123UL, "data.bin");

        var onlineClient = new SteamworksUgcClient(static () => true);
        var emptyQuery = await onlineClient.QueryItemsAsync([]).ConfigureAwait(false);
        var zeroIdQuery = await onlineClient.QueryItemsAsync([0UL]).ConfigureAwait(false);
        var zeroSub = await onlineClient.SubscribeItemAsync(0UL).ConfigureAwait(false);
        var zeroUnsub = await onlineClient.UnsubscribeItemAsync(0UL).ConfigureAwait(false);
        var zeroDownload = await onlineClient.DownloadItemAsync(0UL).ConfigureAwait(false);
        var zeroRead = onlineClient.ReadContentFile(0UL, "data.bin");

        using var cancelledCts = new CancellationTokenSource();
        await cancelledCts.CancelAsync().ConfigureAwait(false);
        var cancelledQuery = await onlineClient.QueryItemsAsync([123UL], cancelledCts.Token).ConfigureAwait(false);
        var cancelledDownload = await onlineClient.DownloadItemAsync(123UL, highPriority: true, cancelledCts.Token).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(offlineClient.GetSubscribedItemIds(), Is.Empty);
            Assert.That(offlineClient.TryGetItemInstallInfo(123UL, out _), Is.False);
            Assert.That(offlineQuery.FailureKind, Is.EqualTo(SteamUgcFailureKind.Unavailable));
            Assert.That(offlineSubscribe.FailureKind, Is.EqualTo(SteamUgcFailureKind.Unavailable));
            Assert.That(offlineRead.FailureKind, Is.EqualTo(SteamUgcFailureKind.Unavailable));
            Assert.That(emptyQuery.FailureKind, Is.EqualTo(SteamUgcFailureKind.InvalidRequest));
            Assert.That(zeroIdQuery.FailureKind, Is.EqualTo(SteamUgcFailureKind.InvalidRequest));
            Assert.That(zeroSub.FailureKind, Is.EqualTo(SteamUgcFailureKind.InvalidRequest));
            Assert.That(zeroUnsub.FailureKind, Is.EqualTo(SteamUgcFailureKind.InvalidRequest));
            Assert.That(zeroDownload.FailureKind, Is.EqualTo(SteamUgcFailureKind.InvalidRequest));
            Assert.That(zeroRead.FailureKind, Is.EqualTo(SteamUgcFailureKind.InvalidRequest));
            Assert.That(cancelledQuery.FailureKind, Is.EqualTo(SteamUgcFailureKind.Cancelled));
            Assert.That(cancelledDownload.FailureKind, Is.EqualTo(SteamUgcFailureKind.Cancelled));
        });
    }

    /// <summary>
    ///     验证 <see cref="SteamworksPlatform.Shutdown" /> 会显式关闭关联的 <see cref="SteamworksUgcClient" />
    ///     并释放所有已追踪的异步回调句柄，且后台主线程调度超时不会崩溃。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SteamworksPlatform_Shutdown_ShouldShutdownUgcClientAndDisposeTrackedCallbacks()
    {
        var shutdownCalls = 0;
        using var platform = new SteamworksPlatform(
            options: null,
            shutdownSteamApi: () => shutdownCalls++);
        platform.MarkInitializedForTesting();

        var ugc = (SteamworksUgcClient)platform.Ugc;
        var disposable = new TrackingDisposable();
        ugc.TrackCallbackForTesting(disposable);

        platform.Shutdown();

        var dispatcher = new SteamMainThreadDispatcher();
        dispatcher.BindCurrentThread();
        var timeoutClient = new SteamworksUgcClient(
            static () => true,
            operationTimeout: TimeSpan.FromMilliseconds(30),
            log: null,
            mainThreadDispatcher: dispatcher);
        var timedOut = await Task.Run(() => timeoutClient.SubscribeItemAsync(999UL)).ConfigureAwait(false);
        dispatcher.Drain();

        Assert.Multiple(() =>
        {
            Assert.That(shutdownCalls, Is.EqualTo(1));
            Assert.That(ugc.ShutdownCallCount, Is.EqualTo(1));
            Assert.That(ugc.ActiveCallbackCount, Is.EqualTo(0));
            Assert.That(disposable.Disposed, Is.True);
            Assert.That(timedOut.Success, Is.False);
            Assert.That(timedOut.FailureKind, Is.EqualTo(SteamUgcFailureKind.Timeout));
        });
    }

    private static void ConnectHostPeer(
        SteamPeerTransport<string> host,
        DiagnosticsSocketsBackend backend,
        uint connectionHandle,
        ulong remoteSteamId)
    {
        backend.Events.Enqueue(new SteamSocketEvent(
            connectionHandle,
            1u,
            remoteSteamId,
            SteamConnectionState.None,
            SteamConnectionState.Connecting));
        backend.Events.Enqueue(new SteamSocketEvent(
            connectionHandle,
            1u,
            remoteSteamId,
            SteamConnectionState.Connecting,
            SteamConnectionState.Connected));
        host.Poll();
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

    private sealed class ManualTimeProvider(DateTimeOffset initialUtc) : TimeProvider
    {
        private DateTimeOffset _utcNow = initialUtc;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan delta)
        {
            _utcNow = _utcNow.Add(delta);
        }
    }

    private sealed class TrackingDisposable : IDisposable
    {
        public bool Disposed
        {
            get; private set;
        }

        public void Dispose()
        {
            Disposed = true;
        }
    }

    private sealed class DiagnosticsSocketsBackend : ISteamSocketsBackend
    {
        private bool _disposed;

        internal Queue<SteamSocketEvent> Events { get; } = new();

        internal Dictionary<uint, SteamConnectionDiagnostics> DiagnosticsByConnection { get; } = [];

        internal Dictionary<uint, Queue<byte[]>> InboundPayloads { get; } = [];

        public bool IsDisposed => _disposed;

        public uint CreateListenSocket(int virtualPort) => _disposed ? 0u : 1u;

        public void CloseListenSocket(uint listenSocket)
        {
        }

        public uint Connect(ulong remoteSteamId, int virtualPort) => _disposed ? 0u : 2u;

        public bool AcceptConnection(uint connection) => !_disposed;

        public void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)
        {
        }

        public bool SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable) => !_disposed;

        public bool TryGetConnectionDiagnostics(uint connection, out SteamConnectionDiagnostics diagnostics) =>
            DiagnosticsByConnection.TryGetValue(connection, out diagnostics);

        public void FlushMessages(uint connection)
        {
        }

        public void ReceiveMessages(uint connection, Action<byte[]> onPayload)
        {
            if (!InboundPayloads.TryGetValue(connection, out var queue))
            {
                return;
            }

            while (queue.Count > 0)
            {
                onPayload(queue.Dequeue());
            }
        }

        public void DrainEvents(Action<SteamSocketEvent> onEvent)
        {
            while (Events.Count > 0)
            {
                onEvent(Events.Dequeue());
            }
        }

        public void Dispose()
        {
            _disposed = true;
        }
    }

    private sealed class MinimalDimSteamPlatform : ISteamPlatform
    {
        public bool IsAvailable => false;

        public bool IsMockMode => false;

        public string DiagnosticsMode => "test";

        public SteamInitFailureKind InitFailureKind => SteamInitFailureKind.None;

        public string InitFailureDetail => string.Empty;

        public LocalizedMessage StatusNotice => LocalizedMessage.Of("steam.test");

        public ulong LocalSteamId => 0;

        public string LocalPersonaName => string.Empty;

        public ulong ActiveLobbyId => 0;

        public ISteamRemoteStorage RemoteStorage => NullSteamRemoteStorage.Instance;

        public event EventHandler<SteamLobbyJoinRequestedEventArgs>? LobbyJoinRequested
        {
            add
            {
            }
            remove
            {
            }
        }

        public event EventHandler<SteamOverlayActivatedEventArgs>? OverlayActivated
        {
            add
            {
            }
            remove
            {
            }
        }

        public event EventHandler<SteamLobbyMemberStateChangedEventArgs>? LobbyMemberStateChanged
        {
            add
            {
            }
            remove
            {
            }
        }

        public event EventHandler<SteamLobbyChatMessageEventArgs>? LobbyChatMessageReceived
        {
            add
            {
            }
            remove
            {
            }
        }

        public void Initialize()
        {
        }

        public void RunCallbacks()
        {
        }

        public void Shutdown()
        {
        }

        public void SetRichPresenceStatus(string statusKey, string? detail = null)
        {
        }

        public bool SetRichPresenceKey(string key, string? value) => false;

        public void SetRichPresenceDisplay(string displayToken, IReadOnlyDictionary<string, string>? tokens = null)
        {
        }

        public void ClearRichPresenceKeys(IEnumerable<string> keys)
        {
        }

        public void UnlockAchievement(string achievementId)
        {
        }

        public void SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds)
        {
        }

        public bool GetAchievement(string achievementId, out bool achieved)
        {
            achieved = false;
            return false;
        }

        public bool ClearAchievement(string achievementId, bool storeStats = true) => false;

        public bool IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress) => false;

        public string? GetCurrentGameLanguage() => null;

        public bool? IsLobbyMember(ulong lobbyId, ulong steamId) => null;

        public bool IsSubscribedApp(uint appId) => false;

        public bool OpenStoreOverlay(uint appId) => false;

        public bool SetStat(string statName, int value, bool storeStats = true) => false;

        public bool SetStat(string statName, float value, bool storeStats = true) => false;

        public bool TryGetStat(string statName, out int value)
        {
            value = 0;
            return false;
        }

        public bool TryGetStat(string statName, out float value)
        {
            value = 0f;
            return false;
        }

        public void EnsureRelayNetworkAccess()
        {
        }

        public SteamRelayNetworkStatus GetRelayNetworkStatus() => SteamRelayNetworkStatus.Unavailable;

        public Task<SteamLobbyOperationResult> CreateLobbyAsync(
            int maxMembers,
            SteamLobbyVisibility visibility,
            IReadOnlyDictionary<string, string>? metadata = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: StatusNotice));

        public Task<SteamLobbyOperationResult> JoinLobbyAsync(ulong lobbyId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: StatusNotice));

        public Task<SteamLobbyListResult> RequestPublicLobbiesAsync(
            SteamLobbyQueryOptions? query = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new SteamLobbyListResult(Success: false, [], StatusNotice));

        public void UpdateLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata)
        {
        }

        public void SetLobbyMemberLimit(ulong lobbyId, int maxMembers)
        {
        }

        public void SetLobbyVisibility(ulong lobbyId, SteamLobbyVisibility visibility)
        {
        }

        public void SetLobbyJoinable(ulong lobbyId, bool joinable)
        {
        }

        public void LeaveLobby(ulong lobbyId)
        {
        }

        public Task<bool> SendLobbyChatMessageAsync(
            ulong lobbyId,
            string message,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public bool OpenInviteOverlay(ulong lobbyId) => false;

        public SteamPeerTransport<TEnvelope> CreateHostTransport<TEnvelope>(
            IPacketCodec<TEnvelope> codec,
            ulong lobbyId,
            int maxClients,
            SteamPeerTransportOptions? options = null) =>
            throw new NotSupportedException();

        public SteamPeerTransport<TEnvelope> CreateClientTransport<TEnvelope>(
            IPacketCodec<TEnvelope> codec,
            ulong lobbyId,
            ulong hostSteamId,
            SteamPeerTransportOptions? options = null) =>
            throw new NotSupportedException();

        public void Dispose()
        {
        }
    }
}
