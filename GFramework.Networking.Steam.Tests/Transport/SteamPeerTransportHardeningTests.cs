// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Codec;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Transport;
using NUnit.Framework;

namespace GFramework.Networking.Steam.Tests.Transport;

/// <summary>
///     验证 <see cref="SteamPeerTransport{TEnvelope}" /> 主动踢人事件语义对齐 ENet 与载荷字节长度透传。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SteamPeerTransportHardeningTests
{
    /// <summary>
    ///     验证主机主动调用 <see cref="SteamPeerTransport{TEnvelope}.DisconnectPeer" /> 后在下一次 <c>Poll()</c> 触发本地断连事件。
    /// </summary>
    [Test]
    public void DisconnectPeer_ShouldEmitClosedLocallyEventsOnNextPoll()
    {
        var codec = new DelegatePacketCodec<string>(
            static value => Encoding.UTF8.GetBytes(value),
            DecodeUtf8);
        var backend = new MinimalSocketsBackend();
        using var host = new SteamPeerTransport<string>(codec, backend);

        var peerDisconnectedReasons = new List<(int PeerId, PeerDisconnectReason Reason)>();
        var receivedPayloadLengths = new List<int>();
        host.PeerDisconnected += (_, e) => peerDisconnectedReasons.Add((e.PeerId, e.Reason));
        host.MessageReceived += (_, e) => receivedPayloadLengths.Add(e.PayloadLength);

        Assert.That(host.StartHost(76561198000000001UL, maxClients: 2), Is.True);
        backend.Events.Enqueue(new SteamSocketEvent(10, 1, 76561198000000002UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.Events.Enqueue(new SteamSocketEvent(10, 1, 76561198000000002UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll();

        backend.Inbound.Enqueue((10, Encoding.UTF8.GetBytes("steam-msg")));
        host.Poll();

        host.DisconnectPeer(2, force: true);
        Assert.That(peerDisconnectedReasons, Is.Empty);

        host.Poll();
        Assert.Multiple(() =>
        {
            Assert.That(receivedPayloadLengths, Is.EqualTo((int[])[9]));
            Assert.That(peerDisconnectedReasons, Has.Count.EqualTo(1));
            Assert.That(peerDisconnectedReasons[0], Is.EqualTo((2, PeerDisconnectReason.ClosedLocally)));
            Assert.That(host.ConnectedPeers, Is.Empty);
        });
    }

    /// <summary>
    ///     验证大量主动踢人与终止断开事件交替发生时，已驱逐句柄历史队列会被同步清理且严格保持有界。
    /// </summary>
    [Test]
    public void DisconnectPeer_ChurnWithTerminalEventsShouldKeepEvictedHistoryBounded()
    {
        var codec = new DelegatePacketCodec<string>(
            static value => Encoding.UTF8.GetBytes(value),
            DecodeUtf8);
        var backend = new MinimalSocketsBackend();
        using var host = new SteamPeerTransport<string>(
            codec,
            backend,
            new SteamPeerTransportOptions { MaxSupportedClients = 4 });

        Assert.That(host.StartHost(76561198000000001UL, maxClients: 2), Is.True);

        for (uint handle = 100; handle < 400; handle++)
        {
            var steamId = 76561198000010000UL + handle;
            backend.Events.Enqueue(new SteamSocketEvent(handle, 1, steamId, SteamConnectionState.None, SteamConnectionState.Connecting));
            backend.Events.Enqueue(new SteamSocketEvent(handle, 1, steamId, SteamConnectionState.Connecting, SteamConnectionState.Connected));
            host.Poll();

            var peerId = host.RemotePeerId;
            Assert.That(peerId, Is.Not.Null);
            host.DisconnectPeer(peerId!.Value, force: true);

            // 模拟底层稍后投递该句柄的终态断开事件，确认历史节点被即时清理而非永久堆积。
            backend.Events.Enqueue(new SteamSocketEvent(handle, 1, steamId, SteamConnectionState.Connected, SteamConnectionState.ClosedByPeer));
            host.Poll();
        }

        Assert.That(host.EvictedHistoryCount, Is.EqualTo(0));

        // 若终态事件永远未到达，历史队列也必须被严格限制在上限以内。
        for (uint handle = 1000; handle < 1300; handle++)
        {
            var steamId = 76561198000020000UL + handle;
            backend.Events.Enqueue(new SteamSocketEvent(handle, 1, steamId, SteamConnectionState.None, SteamConnectionState.Connecting));
            backend.Events.Enqueue(new SteamSocketEvent(handle, 1, steamId, SteamConnectionState.Connecting, SteamConnectionState.Connected));
            host.Poll();

            host.DisconnectPeer(host.RemotePeerId!.Value, force: true);
            host.Poll();
        }

        Assert.That(host.EvictedHistoryCount, Is.EqualTo(64));
    }

    /// <summary>
    ///     验证异步大厅所有权协调器在取消优先、提交优先、并发重试同大厅、覆盖旧大厅及显式退房场景下均保持正确所有权。
    /// </summary>
    [Test]
    public void LobbyOwnershipCoordinator_ShouldCoordinateCommitCancelAndConcurrentSessions()
    {
        var coordinator = new SteamworksPlatform.LobbyOwnershipCoordinator();

        // 1. 取消优先：晚到提交必须被拒绝。
        var cancelFirst = SteamworksPlatform.LobbyOwnershipCoordinator.BeginOperation();
        Assert.That(coordinator.CancelOperation(cancelFirst), Is.EqualTo(0UL));
        Assert.That(coordinator.TryCommitOperation(cancelFirst, 9001UL, out var displaced1), Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(displaced1, Is.EqualTo(0UL));
            Assert.That(coordinator.ActiveLobbyId, Is.EqualTo(0UL));
        });

        // 2. 提交优先后取消：应归还已提交大厅并清空活跃状态。
        var commitFirst = SteamworksPlatform.LobbyOwnershipCoordinator.BeginOperation();
        Assert.That(coordinator.TryCommitOperation(commitFirst, 9002UL, out var displaced2), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(displaced2, Is.EqualTo(0UL));
            Assert.That(coordinator.ActiveLobbyId, Is.EqualTo(9002UL));
            Assert.That(coordinator.CancelOperation(commitFirst), Is.EqualTo(9002UL));
            Assert.That(coordinator.ActiveLobbyId, Is.EqualTo(0UL));
            Assert.That(coordinator.CancelOperation(commitFirst), Is.EqualTo(0UL));
        });

        // 3. 并发重试加入同一大厅后，旧操作的晚到取消不得误退新会话。
        var op1 = SteamworksPlatform.LobbyOwnershipCoordinator.BeginOperation();
        var op2 = SteamworksPlatform.LobbyOwnershipCoordinator.BeginOperation();
        Assert.That(coordinator.TryCommitOperation(op1, 9003UL, out _), Is.True);
        Assert.That(coordinator.TryCommitOperation(op2, 9003UL, out var displacedSame), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(displacedSame, Is.EqualTo(0UL));
            Assert.That(coordinator.CancelOperation(op1), Is.EqualTo(0UL));
            Assert.That(coordinator.ActiveLobbyId, Is.EqualTo(9003UL));
        });

        // 4. 并发提交到不同大厅应返回被覆盖的旧大厅以供离开，旧操作取消不再重复退房。
        var op3 = SteamworksPlatform.LobbyOwnershipCoordinator.BeginOperation();
        Assert.That(coordinator.TryCommitOperation(op3, 9004UL, out var displacedDiff), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(displacedDiff, Is.EqualTo(9003UL));
            Assert.That(coordinator.CancelOperation(op2), Is.EqualTo(0UL));
            Assert.That(coordinator.ActiveLobbyId, Is.EqualTo(9004UL));
        });

        // 5. 显式退房后，旧操作的晚到取消不再触发退房。
        Assert.That(coordinator.TryReleaseActiveLobby(9004UL), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(coordinator.ActiveLobbyId, Is.EqualTo(0UL));
            Assert.That(coordinator.CancelOperation(op3), Is.EqualTo(0UL));
        });
    }

    /// <summary>
    ///     验证驱逐历史因容量上限淘汰最旧句柄后，滞后的旧句柄 <see cref="SteamConnectionState.Connected" /> 仍被拒绝，
    ///     不会驱逐当前最新的待握手连接或复活已关闭句柄。
    /// </summary>
    [Test]
    public void HandleHostConnected_ShouldIgnoreStaleEvictedHandleEvenAfterEvictionHistoryCapOverflow()
    {
        const ulong hostSteamId = 76561198000000801UL;
        const ulong clientSteamId = 76561198000000802UL;

        var codec = new DelegatePacketCodec<string>(
            static value => Encoding.UTF8.GetBytes(value),
            DecodeUtf8);
        var backend = new MinimalSocketsBackend();
        using var host = new SteamPeerTransport<string>(
            codec,
            backend,
            new SteamPeerTransportOptions { MaxSupportedClients = 4 });

        Assert.That(host.StartHost(hostSteamId, maxClients: 1), Is.True);

        // 连续排队 66 次同 SteamID 重连握手，使最早的句柄 10 滑出 64 条容量的驱逐历史。
        for (uint handle = 10; handle <= 75; handle++)
        {
            backend.Events.Enqueue(new SteamSocketEvent(handle, 1, clientSteamId, SteamConnectionState.None, SteamConnectionState.Connecting));
        }

        backend.Events.Enqueue(new SteamSocketEvent(10, 1, clientSteamId, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        backend.Events.Enqueue(new SteamSocketEvent(75, 1, clientSteamId, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll();
        host.Send("verify-handle-75", targetPeerId: 2);

        Assert.Multiple(() =>
        {
            Assert.That(host.ConnectedPeers, Is.EqualTo((int[])[2]));
            Assert.That(host.ConnectedPeers, Is.Not.InstanceOf<int[]>());
            Assert.Throws<NotSupportedException>(() => ((IList<int>)host.ConnectedPeers)[0] = 999);
            Assert.That(host.RemotePeerId, Is.EqualTo(2));
            Assert.That(host.TryGetPeerSteamId(2, out var resolvedSteamId), Is.True);
            Assert.That(resolvedSteamId, Is.EqualTo(clientSteamId));
            Assert.That(backend.SentConnections, Is.EqualTo((uint[])[75u]));
        });
    }

    /// <summary>
    ///     验证 <see cref="SteamPeerTransportOptions" /> 默认启用有界单帧轮询与延迟队列上限，并校验非法边界。
    /// </summary>
    [Test]
    public void OptionsDefaults_ShouldEnableBoundedPollAndDeferredQueueLimits()
    {
        var defaults = new SteamPeerTransportOptions();
        Assert.Multiple(() =>
        {
            Assert.That(defaults.MaxPacketsPerPoll, Is.EqualTo(256));
            Assert.That(defaults.MaxDeferredInboundPacketsPerPeer, Is.EqualTo(512));
        });

        var codec = new DelegatePacketCodec<string>(
            static value => Encoding.UTF8.GetBytes(value),
            DecodeUtf8);
        var backend = new MinimalSocketsBackend();

        Assert.DoesNotThrow(() =>
        {
            using var unlimited = new SteamPeerTransport<string>(
                codec,
                backend,
                new SteamPeerTransportOptions { MaxPacketsPerPoll = 0 });
        });

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamPeerTransport<string>(
                codec,
                backend,
                new SteamPeerTransportOptions { MaxDeferredInboundPacketsPerPeer = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamPeerTransport<string>(
                codec,
                backend,
                new SteamPeerTransportOptions { MaxDeferredInboundPacketsPerPeer = -5 }));
    }

    /// <summary>
    ///     验证主机侧单个对等体延迟入站队列超过 <see cref="SteamPeerTransportOptions.MaxDeferredInboundPacketsPerPeer" /> 时，
    ///     立即以 <c>1005 / inbound_queue_overflow</c> 断开该洪泛对等体且不影响同房其他对等体。
    /// </summary>
    [Test]
    public void Host_DeferredInboundOverflow_ShouldDisconnectFloodingPeerWithDiagnosticsAndIsolateOthers()
    {
        var codec = new DelegatePacketCodec<string>(
            static value => Encoding.UTF8.GetBytes(value),
            DecodeUtf8);
        var backend = new MinimalSocketsBackend();
        using var host = new SteamPeerTransport<string>(
            codec,
            backend,
            new SteamPeerTransportOptions
            {
                MaxPacketsPerPoll = 2,
                MaxDeferredInboundPacketsPerPeer = 3,
            });

        var disconnected = new List<PeerDisconnectedEventArgs>();
        var received = new List<(int PeerId, string Payload)>();
        host.PeerDisconnected += (_, e) => disconnected.Add(e);
        host.MessageReceived += (_, e) => received.Add((e.SenderPeerId, e.Envelope));

        Assert.That(host.StartHost(76561198000000911UL, maxClients: 2), Is.True);
        backend.Events.Enqueue(new SteamSocketEvent(10u, 1u, 76561198000000912UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.Events.Enqueue(new SteamSocketEvent(10u, 1u, 76561198000000912UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        backend.Events.Enqueue(new SteamSocketEvent(11u, 1u, 76561198000000913UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.Events.Enqueue(new SteamSocketEvent(11u, 1u, 76561198000000913UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll();

        // 连接 10 连续涌入 7 条报文：最多派发 2 条 + 暂存 3 条，第 6 条触发溢出断连。
        for (var i = 0; i < 7; i++)
        {
            backend.EnqueueInbound(10u, Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"flood-{i}")));
        }

        backend.EnqueueInbound(11u, Encoding.UTF8.GetBytes("healthy-peer"));

        host.Poll();
        host.Poll();

        Assert.Multiple(() =>
        {
            Assert.That(disconnected, Has.Count.EqualTo(1));
            Assert.That(disconnected[0].PeerId, Is.EqualTo(2));
            Assert.That(disconnected[0].TransportErrorCode, Is.EqualTo(1005));
            Assert.That(disconnected[0].DiagnosticReason, Is.EqualTo("inbound_queue_overflow"));
            Assert.That(backend.ClosedConnections, Does.Contain((10u, 1005, "inbound_queue_overflow")));
            Assert.That(host.ConnectedPeers, Is.EqualTo((int[])[3]));
            Assert.That(received, Does.Contain((3, "healthy-peer")));
        });
    }

    /// <summary>
    ///     验证客机侧延迟入站队列溢出时主动关闭连接并携带 <c>1005 / inbound_queue_overflow</c> 诊断信息。
    /// </summary>
    [Test]
    public void Client_DeferredInboundOverflow_ShouldDisconnectWithDiagnostics()
    {
        var codec = new DelegatePacketCodec<string>(
            static value => Encoding.UTF8.GetBytes(value),
            DecodeUtf8);
        var backend = new MinimalSocketsBackend();
        using var client = new SteamPeerTransport<string>(
            codec,
            backend,
            new SteamPeerTransportOptions
            {
                MaxPacketsPerPoll = 1,
                MaxDeferredInboundPacketsPerPeer = 2,
            });

        TransportDisconnectedEventArgs? disconnected = null;
        client.Disconnected += (_, e) => disconnected = e;

        Assert.That(client.JoinHost(76561198000000921UL), Is.True);
        backend.Events.Enqueue(new SteamSocketEvent(2u, 0u, 76561198000000921UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        client.Poll();

        // 1 条立即派发 + 2 条暂存，第 4 条触发溢出。
        for (var i = 0; i < 5; i++)
        {
            backend.EnqueueInbound(2u, Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"host-flood-{i}")));
        }

        client.Poll();

        Assert.Multiple(() =>
        {
            Assert.That(disconnected, Is.Not.Null);
            Assert.That(disconnected!.Reason, Is.EqualTo(PeerDisconnectReason.InboundQueueOverflow));
            Assert.That(disconnected.TransportErrorCode, Is.EqualTo(1005));
            Assert.That(disconnected.DiagnosticReason, Is.EqualTo("inbound_queue_overflow"));
            Assert.That(backend.ClosedConnections, Does.Contain((2u, 1005, "inbound_queue_overflow")));
            Assert.That(client.IsConnected, Is.False);
            Assert.That(client.IsActive, Is.False);
        });
    }

    /// <summary>
    ///     验证断连前冲刷报文期间即使消息回调抛出异常，主机与客机仍会发出断连事件而不吞掉断连状态转换。
    /// </summary>
    [Test]
    public void Disconnect_ShouldStillEmitDisconnectEventsWhenPreDisconnectDrainThrows()
    {
        var codec = new DelegatePacketCodec<string>(
            static value => Encoding.UTF8.GetBytes(value),
            DecodeUtf8);
        var hostBackend = new MinimalSocketsBackend();
        using var host = new SteamPeerTransport<string>(codec, hostBackend);

        var hostPeerDisconnected = new List<int>();
        var hostDisconnected = new List<TransportDisconnectedEventArgs>();
        host.PeerDisconnected += (_, e) => hostPeerDisconnected.Add(e.PeerId);
        host.Disconnected += (_, e) => hostDisconnected.Add(e);
        host.MessageReceived += (_, _) => throw new InvalidOperationException("host_drain_boom");

        Assert.That(host.StartHost(76561198000000931UL, maxClients: 2), Is.True);
        hostBackend.Events.Enqueue(new SteamSocketEvent(10u, 1u, 76561198000000932UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        hostBackend.Events.Enqueue(new SteamSocketEvent(10u, 1u, 76561198000000932UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll();

        hostBackend.EnqueueInbound(10u, Encoding.UTF8.GetBytes("final-host-pkt"));
        hostBackend.Events.Enqueue(new SteamSocketEvent(10u, 1u, 76561198000000932UL, SteamConnectionState.Connected, SteamConnectionState.ClosedByPeer));
        Assert.Throws<InvalidOperationException>(() => host.Poll());

        var clientBackend = new MinimalSocketsBackend();
        using var client = new SteamPeerTransport<string>(codec, clientBackend);
        var clientDisconnected = new List<TransportDisconnectedEventArgs>();
        client.Disconnected += (_, e) => clientDisconnected.Add(e);
        client.MessageReceived += (_, _) => throw new InvalidOperationException("client_drain_boom");

        Assert.That(client.JoinHost(76561198000000931UL), Is.True);
        clientBackend.Events.Enqueue(new SteamSocketEvent(2u, 0u, 76561198000000931UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        client.Poll();

        clientBackend.EnqueueInbound(2u, Encoding.UTF8.GetBytes("final-client-pkt"));
        clientBackend.Events.Enqueue(new SteamSocketEvent(2u, 0u, 76561198000000931UL, SteamConnectionState.Connected, SteamConnectionState.ClosedByPeer));
        Assert.Throws<InvalidOperationException>(() => client.Poll());

        Assert.Multiple(() =>
        {
            Assert.That(hostPeerDisconnected, Is.EqualTo((int[])[2]));
            Assert.That(hostDisconnected, Has.Count.EqualTo(1));
            Assert.That(hostDisconnected[0].Reason, Is.EqualTo(PeerDisconnectReason.PeerDisconnected));
            Assert.That(clientDisconnected, Has.Count.EqualTo(1));
            Assert.That(clientDisconnected[0].Reason, Is.EqualTo(PeerDisconnectReason.HostDisconnected));
        });
    }

    /// <summary>
    ///     验证客机建连超时累加忽略 <see cref="double.NaN" />、正负无穷与非正步长，不会被异常帧增量污染而误判超时。
    /// </summary>
    [Test]
    public void Poll_ShouldIgnoreNonFiniteConnectTimeoutDeltas()
    {
        var codec = new DelegatePacketCodec<string>(
            static value => Encoding.UTF8.GetBytes(value),
            DecodeUtf8);
        var backend = new MinimalSocketsBackend();
        using var client = new SteamPeerTransport<string>(
            codec,
            backend,
            new SteamPeerTransportOptions { ConnectTimeoutSeconds = 2.0 });

        var disconnects = new List<PeerDisconnectReason>();
        client.Disconnected += (_, e) => disconnects.Add(e.Reason);

        Assert.That(client.JoinHost(76561198000000941UL), Is.True);
        client.Poll(double.NaN);
        client.Poll(double.PositiveInfinity);
        client.Poll(double.NegativeInfinity);
        client.Poll(-5.0);
        client.Poll(1.5);
        Assert.That(disconnects, Is.Empty);
        Assert.That(client.IsActive, Is.True);

        client.Poll(0.6);
        Assert.Multiple(() =>
        {
            Assert.That(disconnects, Is.EqualTo((PeerDisconnectReason[])[PeerDisconnectReason.ConnectTimeout]));
            Assert.That(client.IsActive, Is.False);
        });
    }

    /// <summary>
    ///     验证取消大厅操作后的延迟主线程退房必须校验所有权代次，防止误退并发重新加入的同一大厅。
    /// </summary>
    [Test]
    public void LobbyOwnershipCoordinator_ShouldVerifyGenerationBeforeLeavingCanceledLobby()
    {
        var coordinator = new SteamworksPlatform.LobbyOwnershipCoordinator();
        var op1 = SteamworksPlatform.LobbyOwnershipCoordinator.BeginOperation();
        Assert.That(coordinator.TryCommitOperation(op1, 9100UL, out _), Is.True);
        var canceledLobby = coordinator.CancelOperation(op1, out var cancelGeneration);

        Assert.Multiple(() =>
        {
            Assert.That(canceledLobby, Is.EqualTo(9100UL));
            Assert.That(coordinator.IsAtGeneration(cancelGeneration), Is.True);
            Assert.That(coordinator.ShouldLeaveCanceledLobby(9100UL, cancelGeneration), Is.True);
        });

        // 并发新会话重新加入同一大厅 9100 后，旧取消代次不得再触发退房或清空 Rich Presence。
        var op2 = SteamworksPlatform.LobbyOwnershipCoordinator.BeginOperation();
        Assert.That(coordinator.TryCommitOperation(op2, 9100UL, out _), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(coordinator.IsAtGeneration(cancelGeneration), Is.False);
            Assert.That(coordinator.ShouldLeaveCanceledLobby(9100UL, cancelGeneration), Is.False);
        });

        // 若新会话切换到了不同大厅 9200，则离开旧大厅 9100 是安全的。
        var op3 = SteamworksPlatform.LobbyOwnershipCoordinator.BeginOperation();
        Assert.That(coordinator.TryCommitOperation(op3, 9200UL, out _), Is.True);
        Assert.That(coordinator.ShouldLeaveCanceledLobby(9100UL, cancelGeneration), Is.True);
    }

    private sealed class MinimalSocketsBackend : ISteamSocketsBackend
    {
        /// <summary>获取待排空的模拟套接字事件队列。</summary>
        public Queue<SteamSocketEvent> Events
        {
            get;
        } = new();

        /// <summary>获取通用模拟入站报文队列。</summary>
        public Queue<(uint Conn, byte[] Payload)> Inbound
        {
            get;
        } = new();

        private readonly Dictionary<uint, Queue<byte[]>> _inboundByConnection = [];

        /// <summary>获取已尝试发送消息的连接句柄列表。</summary>
        public List<uint> SentConnections
        {
            get;
        } = [];

        /// <summary>获取已关闭连接及原因记录列表。</summary>
        public List<(uint Connection, int ReasonCode, string DebugReason)> ClosedConnections
        {
            get;
        } = [];

        /// <summary>向指定连接的专属模拟队列入队一条入站报文。</summary>
        public void EnqueueInbound(uint connection, byte[] payload)
        {
            if (!_inboundByConnection.TryGetValue(connection, out var queue))
            {
                queue = new Queue<byte[]>();
                _inboundByConnection[connection] = queue;
            }

            queue.Enqueue(payload);
        }

        /// <inheritdoc />
        public void ConfigureSocketOptions(SteamSocketConfigOptions options)
        {
        }

        /// <inheritdoc />
        public uint CreateListenSocket(int virtualPort) => 1;

        /// <inheritdoc />
        public void CloseListenSocket(uint listenSocketHandle)
        {
        }

        /// <inheritdoc />
        public uint Connect(ulong hostSteamId, int virtualPort) => 2;

        /// <inheritdoc />
        public bool AcceptConnection(uint connectionHandle) => true;

        /// <inheritdoc />
        public void CloseConnection(uint connectionHandle, int reasonCode, string debugReason, bool enableLinger)
        {
            ClosedConnections.Add((connectionHandle, reasonCode, debugReason));
        }

        /// <inheritdoc />
        public bool SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable) => true;

        /// <inheritdoc />
        public bool TrySendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable, out string? error)
        {
            SentConnections.Add(connection);
            error = null;
            return true;
        }

        /// <inheritdoc />
        public void FlushMessages(uint connectionHandle)
        {
        }

        /// <inheritdoc />
        public void ReceiveMessages(uint connectionHandle, Action<byte[]> onPayload)
        {
            while (Inbound.Count > 0 && Inbound.Peek().Conn == connectionHandle)
            {
                onPayload(Inbound.Dequeue().Payload);
            }

            if (_inboundByConnection.TryGetValue(connectionHandle, out var queue))
            {
                while (queue.Count > 0)
                {
                    onPayload(queue.Dequeue());
                }
            }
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
        public bool TryGetConnectionDiagnostics(uint connectionHandle, out SteamConnectionDiagnostics diagnostics)
        {
            diagnostics = default;
            return false;
        }

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }

    private static bool DecodeUtf8(ReadOnlySpan<byte> bytes, [NotNullWhen(true)] out string? envelope, out string? error)
    {
        envelope = Encoding.UTF8.GetString(bytes);
        error = null;
        return true;
    }
}
