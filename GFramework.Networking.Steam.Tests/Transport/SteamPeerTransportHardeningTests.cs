// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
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

    private sealed class MinimalSocketsBackend : ISteamSocketsBackend
    {
        public Queue<SteamSocketEvent> Events
        {
            get;
        } = new();

        public Queue<(uint Conn, byte[] Payload)> Inbound
        {
            get;
        } = new();

        public List<uint> SentConnections
        {
            get;
        } = [];

        public void ConfigureSocketOptions(SteamSocketConfigOptions options)
        {
        }

        public uint CreateListenSocket(int virtualPort) => 1;

        public void CloseListenSocket(uint listenSocketHandle)
        {
        }

        public uint Connect(ulong hostSteamId, int virtualPort) => 2;

        public bool AcceptConnection(uint connectionHandle) => true;

        public void CloseConnection(uint connectionHandle, int reasonCode, string debugReason, bool enableLinger)
        {
        }

        public bool SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable) => true;

        public bool TrySendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable, out string? error)
        {
            SentConnections.Add(connection);
            error = null;
            return true;
        }

        public void FlushMessages(uint connectionHandle)
        {
        }

        public void ReceiveMessages(uint connectionHandle, Action<byte[]> onPayload)
        {
            while (Inbound.Count > 0 && Inbound.Peek().Conn == connectionHandle)
            {
                onPayload(Inbound.Dequeue().Payload);
            }
        }

        public void DrainEvents(Action<SteamSocketEvent> onEvent)
        {
            while (Events.Count > 0)
            {
                onEvent(Events.Dequeue());
            }
        }

        public bool TryGetConnectionDiagnostics(uint connectionHandle, out SteamConnectionDiagnostics diagnostics)
        {
            diagnostics = default;
            return false;
        }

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
