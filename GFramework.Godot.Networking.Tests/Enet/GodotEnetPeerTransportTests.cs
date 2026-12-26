// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using Godot;
using GFramework.Godot.Networking.Enet;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Codec;
using NUnit.Framework;
using System.Globalization;

namespace GFramework.Godot.Networking.Tests.Enet;

/// <summary>
///     通过可替换的 <see cref="IGodotEnetPeerBackend" /> 替身验证 <see cref="GodotEnetPeerTransport{TEnvelope}" />
///     在主机与客户端生命周期、超 MTU 升级可靠信道、断连前排空报文、重入与释放场景下的完整行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotEnetPeerTransportTests
{
    private static DelegatePacketCodec<string> CreateCodec()
    {
        return new DelegatePacketCodec<string>(
            static value => Encoding.UTF8.GetBytes(value),
            DecodePacket);
    }

    private static bool DecodePacket(
        ReadOnlySpan<byte> payload,
        [NotNullWhen(true)] out string? envelope,
        out string? error)
    {
        var text = Encoding.UTF8.GetString(payload);
        if (string.Equals(text, "__CORRUPT__", StringComparison.Ordinal))
        {
            envelope = null;
            error = "corrupt_packet";
            return false;
        }

        envelope = text;
        error = null;
        return true;
    }

    [Test]
    public void StartHostEnforcesMaxClientsAndRejectsOverflowWithoutSpuriousDisconnectEvent()
    {
        var backends = new List<FakeGodotEnetPeerBackend>();
        using var transport = new GodotEnetPeerTransport<string>(
            CreateCodec(),
            () =>
            {
                var backend = new FakeGodotEnetPeerBackend();
                backends.Add(backend);
                return backend;
            });

        var connectedPeers = new List<int>();
        var disconnectedPeers = new List<int>();
        transport.PeerConnected += (_, e) => connectedPeers.Add(e.PeerId);
        transport.PeerDisconnected += (_, e) => disconnectedPeers.Add(e.PeerId);

        Assert.That(transport.StartHost(7788, maxClients: 1), Is.EqualTo(Error.Ok));
        Assert.That(transport.IsHost, Is.True);
        Assert.That(transport.IsActive, Is.True);
        Assert.That(transport.EndpointPort, Is.EqualTo(7788));

        var backend = backends[0];
        Assert.That(backend.CreatedServerMaxClients, Is.EqualTo(32));
        backend.RaisePeerConnected(2);
        backend.RaisePeerConnected(3);
        backend.RaisePeerDisconnected(3);

        Assert.That(connectedPeers, Is.EqualTo([2]));
        Assert.That(disconnectedPeers, Is.Empty);
        Assert.That(backend.DisconnectedCalls, Is.EqualTo([(3, true)]));

        transport.SetMaxClients(2);
        backend.RaisePeerConnected(4);
        Assert.That(transport.ConnectedPeers, Is.EqualTo([2, 4]));

        transport.DisconnectPeerAfterFlush(2);
        Assert.That(backend.DisconnectLaterPeers, Is.EqualTo([2]));

        backend.RaisePeerDisconnected(2);
        Assert.That(disconnectedPeers, Is.EqualTo([2]));
        Assert.That(transport.RemotePeerId, Is.EqualTo(4));
    }

    [Test]
    public void SendAutoUpgradesOversizedPayloadsAndReportsPutPacketErrors()
    {
        var backend = new FakeGodotEnetPeerBackend();
        using var transport = new GodotEnetPeerTransport<string>(
            CreateCodec(),
            () => backend,
            new GodotEnetTransportOptions
            {
                ReliableUpgradeThresholdBytes = 10,
            });

        var sendFailures = new List<PeerPacketSendFailedEventArgs>();
        transport.PacketSendFailed += (_, e) => sendFailures.Add(e);

        Assert.That(transport.StartHost(7788, maxClients: 2), Is.EqualTo(Error.Ok));
        backend.RaisePeerConnected(2);
        backend.RaisePeerConnected(5);

        transport.Send("small", targetPeerId: 2, reliable: false);
        transport.Send("oversized-payload", targetPeerId: 2, reliable: false);
        transport.Send("broadcast", targetPeerId: NetworkingConstants.BroadcastPeerId, reliable: true);
        transport.Send("skipped", targetPeerId: 99, reliable: true);

        Assert.That(backend.SentPackets.Count, Is.EqualTo(4));
        Assert.That(backend.SentPackets[0].TransferMode, Is.EqualTo(MultiplayerPeer.TransferModeEnum.UnreliableOrdered));
        Assert.That(backend.SentPackets[0].TransferChannel, Is.EqualTo(1));
        Assert.That(backend.SentPackets[1].TransferMode, Is.EqualTo(MultiplayerPeer.TransferModeEnum.Reliable));
        Assert.That(backend.SentPackets[1].TransferChannel, Is.EqualTo(0));
        Assert.That(backend.SentPackets[2].TargetPeerId, Is.EqualTo(2));
        Assert.That(backend.SentPackets[3].TargetPeerId, Is.EqualTo(5));

        Assert.That(() => transport.Send("bad", targetPeerId: -1), Throws.TypeOf<ArgumentOutOfRangeException>());

        backend.NextPutPacketError = Error.Busy;
        transport.Send("fail-me", targetPeerId: 2, reliable: true);
        Assert.That(sendFailures.Count, Is.EqualTo(1));
        Assert.That(sendFailures[0].TargetPeerId, Is.EqualTo(2));
        Assert.That(sendFailures[0].ErrorCode, Is.EqualTo(nameof(Error.Busy)));
    }

    [Test]
    public void ClientPollDrainsFinalTerminatePacketBeforeGenericHostDisconnect()
    {
        var backend = new FakeGodotEnetPeerBackend
        {
            Status = MultiplayerPeer.ConnectionStatus.Connecting,
        };
        using var transport = new GodotEnetPeerTransport<string>(CreateCodec(), () => backend);

        var received = new List<string>();
        var disconnectEvents = new List<TransportDisconnectedEventArgs>();
        transport.MessageReceived += (_, e) =>
        {
            received.Add(e.Envelope);
            if (string.Equals(e.Envelope, "terminate:protocol_mismatch", StringComparison.Ordinal))
            {
                transport.Close();
            }
        };
        transport.Disconnected += (_, e) => disconnectEvents.Add(e);

        Assert.That(transport.JoinHost("127.0.0.1", 7788), Is.EqualTo(Error.Ok));
        backend.Status = MultiplayerPeer.ConnectionStatus.Connected;
        transport.Poll(0.016);
        Assert.That(transport.IsConnected, Is.True);
        Assert.That(transport.RemotePeerId, Is.EqualTo(NetworkingConstants.HostPeerId));
        Assert.That(transport.ConnectedPeers, Is.EqualTo([NetworkingConstants.HostPeerId]));

        // Simulate host sending a final reliable terminate packet and disconnecting in the same poll frame.
        backend.EnqueueIncoming(NetworkingConstants.HostPeerId, Encoding.UTF8.GetBytes("terminate:protocol_mismatch"));
        backend.Status = MultiplayerPeer.ConnectionStatus.Disconnected;
        transport.Poll(0.016);

        Assert.That(received, Is.EqualTo(["terminate:protocol_mismatch"]));
        Assert.That(disconnectEvents, Is.Empty);
        Assert.That(transport.IsActive, Is.False);
        Assert.That(transport.ConnectedPeers, Is.Empty);
    }

    [Test]
    public void ClientHandlesConnectTimeoutConnectFailureReconnectAndDecodeErrors()
    {
        var created = new List<FakeGodotEnetPeerBackend>();
        using var transport = new GodotEnetPeerTransport<string>(
            CreateCodec(),
            () =>
            {
                var backend = new FakeGodotEnetPeerBackend
                {
                    Status = MultiplayerPeer.ConnectionStatus.Connecting,
                };
                created.Add(backend);
                return backend;
            },
            new GodotEnetTransportOptions { ConnectTimeoutSeconds = 2.0 });

        var disconnectReasons = new List<PeerDisconnectReason>();
        var decodeErrors = new List<string>();
        transport.Disconnected += (_, e) => disconnectReasons.Add(e.Reason);
        transport.MessageDecodeFailed += (_, e) => decodeErrors.Add(e.ErrorCode);

        Assert.That(transport.TryReconnect(), Is.False);
        Assert.That(transport.JoinHost("127.0.0.1", 7788), Is.EqualTo(Error.Ok));

        Assert.That(transport.IsConnecting, Is.True);
        Assert.That(transport.ConnectionState, Is.EqualTo(PeerConnectionState.Connecting));
        Assert.That(transport.CanReconnect, Is.False);
        transport.Poll(double.NaN);
        transport.Poll(-1.0);
        transport.Poll(1.5);
        Assert.That(disconnectReasons, Is.Empty);

        transport.Poll(0.6);
        Assert.That(disconnectReasons, Is.EqualTo([PeerDisconnectReason.ConnectTimeout]));
        Assert.That(transport.IsActive, Is.False);
        Assert.That(transport.EndpointAddress, Is.EqualTo("127.0.0.1"));
        Assert.That(transport.EndpointPort, Is.EqualTo(7788));

        Assert.That(transport.IsConnecting, Is.False);
        Assert.That(transport.CanReconnect, Is.True);
        Assert.That(transport.ConnectionState, Is.EqualTo(PeerConnectionState.Disconnected));
        Assert.That(transport.TryReconnect(), Is.True);
        created[1].Status = MultiplayerPeer.ConnectionStatus.Connected;
        created[1].EnqueueIncoming(NetworkingConstants.HostPeerId, Encoding.UTF8.GetBytes("__CORRUPT__"));
        transport.Poll(0.016);
        Assert.That(decodeErrors, Is.EqualTo(["corrupt_packet"]));

        created[1].Status = MultiplayerPeer.ConnectionStatus.Disconnected;
        transport.Poll(0.016);
        Assert.That(disconnectReasons, Is.EqualTo(
        [
            PeerDisconnectReason.ConnectTimeout,
            PeerDisconnectReason.HostDisconnected,
        ]));

        Assert.That(transport.TryReconnect(), Is.True);
        created[2].Status = MultiplayerPeer.ConnectionStatus.Disconnected;
        transport.Poll(0.016);
        Assert.That(disconnectReasons[^1], Is.EqualTo(PeerDisconnectReason.ConnectFailed));
    }

    [Test]
    public void StartAndJoinFailuresDisposeBackendAndDisposedTransportRejectsFurtherUse()
    {
        var failedBackend = new FakeGodotEnetPeerBackend
        {
            CreateServerError = Error.CantCreate,
            CreateClientError = Error.CantConnect,
        };
        var transport = new GodotEnetPeerTransport<string>(CreateCodec(), () => failedBackend);

        Assert.That(transport.StartHost(7788, maxClients: 1), Is.EqualTo(Error.CantCreate));
        Assert.That(transport.IsActive, Is.False);
        Assert.That(failedBackend.Disposed, Is.True);

        failedBackend.Disposed = false;
        Assert.That(transport.JoinHost("127.0.0.1", 7788), Is.EqualTo(Error.CantConnect));
        Assert.That(transport.IsActive, Is.False);
        Assert.That(failedBackend.Disposed, Is.True);

        Assert.That(() => transport.StartHost(0), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(() => transport.JoinHost(" ", 7788), Throws.TypeOf<ArgumentException>());

        transport.Dispose();
        Assert.That(transport.TryReconnect(), Is.False);
        Assert.That(() => transport.StartHost(7788), Throws.TypeOf<ObjectDisposedException>());
        Assert.That(() => transport.JoinHost("127.0.0.1", 7788), Throws.TypeOf<ObjectDisposedException>());
    }

    [Test]
    public void ForcedDisconnectReleasesHostSlotImmediatelyAndEmitsNotificationOnPoll()
    {
        var backend = new FakeGodotEnetPeerBackend();
        using var transport = new GodotEnetPeerTransport<string>(CreateCodec(), () => backend);
        var disconnectedPeers = new List<(int PeerId, PeerDisconnectReason Reason)>();
        var transportDisconnects = new List<(int? PeerId, PeerDisconnectReason Reason)>();
        var lifecycleOrder = new List<(string EventKind, int PeerId)>();
        transport.PeerConnected += (_, e) => lifecycleOrder.Add(("connected", e.PeerId));
        transport.PeerDisconnected += (_, e) =>
        {
            disconnectedPeers.Add((e.PeerId, e.Reason));
            lifecycleOrder.Add(("disconnected", e.PeerId));
        };
        transport.Disconnected += (_, e) => transportDisconnects.Add((e.PeerId, e.Reason));

        Assert.That(transport.StartHost(7788, maxClients: 1), Is.EqualTo(Error.Ok));
        backend.RaisePeerConnected(2);
        Assert.That(transport.IsConnected, Is.True);

        transport.DisconnectPeer(2, force: true);
        Assert.That(transport.IsConnected, Is.False);
        Assert.That(transport.ConnectedPeers, Is.Empty);
        Assert.That(disconnectedPeers, Is.Empty);

        // When a replacement peer arrives during Poll, the evicted peer's disconnect event fires first.
        backend.OnPoll = () => backend.RaisePeerConnected(3);
        transport.Poll();

        Assert.That(transport.ConnectedPeers, Is.EqualTo([3]));
        Assert.That(lifecycleOrder, Is.EqualTo([("connected", 2), ("disconnected", 2), ("connected", 3)]));
        Assert.That(disconnectedPeers, Is.EqualTo([(2, PeerDisconnectReason.ClosedLocally)]));
        Assert.That(transportDisconnects, Is.EqualTo([((int?)2, PeerDisconnectReason.ClosedLocally)]));

        // Any subsequent native peer_disconnected for the forcibly evicted peer is ignored.
        backend.RaisePeerDisconnected(2);
        Assert.That(disconnectedPeers.Count, Is.EqualTo(1));
    }

    /// <summary>验证旧广播与详细广播均跳过回调期间已断开的对等体。</summary>
    [TestCase(false)]
    [TestCase(true)]
    public void HostDisconnectReentrancyDuplicateConnectAndBroadcastStalePeerAreGuarded(bool detailed)
    {
        var backend = new FakeGodotEnetPeerBackend();
        var encodeCount = 0;
        var codec = new DelegatePacketCodec<string>(
            payload =>
            {
                encodeCount++;
                return Encoding.UTF8.GetBytes(payload);
            },
            DecodePacket);
        using var transport = new GodotEnetPeerTransport<string>(codec, () => backend);

        var connectedPeers = new List<int>();
        var disconnectedEvents = new List<TransportDisconnectedEventArgs>();
        transport.PeerConnected += (_, e) => connectedPeers.Add(e.PeerId);
        transport.Disconnected += (_, e) => disconnectedEvents.Add(e);

        Assert.That(transport.StartHost(7788, maxClients: 2), Is.EqualTo(Error.Ok));

        // 重复的底层 PeerConnected 信号不应重复触发事件。
        backend.RaisePeerConnected(2);
        backend.RaisePeerConnected(2);
        backend.RaisePeerConnected(3);
        Assert.That(connectedPeers, Is.EqualTo([2, 3]));

        // 广播期间若回调主动强制断开后续目标对等体，则不再向已断开的对等体继续发送。
        backend.NextPutPacketError = Error.Busy;
        transport.PacketSendFailed += (_, e) =>
        {
            if (e.TargetPeerId == 2)
            {
                transport.DisconnectPeer(3, force: true);
            }
        };
        if (detailed)
        {
            List<PeerSendOutcome> outcomes = [new(99, Succeeded: true, Error: null)];
            Assert.That(transport, Is.InstanceOf<IPeerBroadcastReport<string>>());
            Assert.That(() => transport.TryBroadcast("read-only", new PeerSendOutcome[1]), Throws.ArgumentException);
            Assert.That(encodeCount, Is.Zero);
            Assert.That(backend.SentPackets, Is.Empty);
            var result = transport.TryBroadcast("broadcast", outcomes);
            Assert.That(result, Is.EqualTo(new PeerSendResult(Succeeded: false, 9, 0, 1, nameof(Error.Busy))));
            Assert.That(outcomes, Is.EqualTo([new PeerSendOutcome(2, Succeeded: false, nameof(Error.Busy))]));
        }
        else
        {
            transport.Send("broadcast", NetworkingConstants.BroadcastPeerId, reliable: true);
        }

        Assert.That(encodeCount, Is.EqualTo(1));
        Assert.That(backend.SentPackets.Select(static p => p.TargetPeerId), Is.EqualTo([2]));

        // 若 PeerDisconnected 订阅方在回调内主动关闭传输，则不应再补发后续的通用 Disconnected 事件。
        transport.PeerDisconnected += (_, _) => transport.Close();
        backend.RaisePeerDisconnected(2);
        Assert.That(disconnectedEvents, Is.Empty);
    }

    /// <summary>验证嵌套广播的目标快照和结果列表与外层调用相互独立。</summary>
    [Test]
    public void NestedBroadcastReportsKeepSeparateEnetOutcomes()
    {
        var backend = new FakeGodotEnetPeerBackend();
        using var host = new GodotEnetPeerTransport<string>(CreateCodec(), () => backend);
        Assert.That(host.StartHost(7788, maxClients: 2), Is.EqualTo(Error.Ok));
        backend.RaisePeerConnected(2);
        backend.RaisePeerConnected(3);

        var outerOutcomes = new List<PeerSendOutcome>();
        var nestedOutcomes = new List<PeerSendOutcome>();
        backend.NextPutPacketError = Error.Busy;
        host.PacketSendFailed += (_, _) =>
        {
            backend.NextPutPacketError = Error.Ok;
            host.TryBroadcast("nested", nestedOutcomes);
        };

        var result = host.TryBroadcast("outer", outerOutcomes);

        Assert.That(result, Is.EqualTo(new PeerSendResult(Succeeded: false, 5, 1, 1, nameof(Error.Busy))));
        Assert.That(outerOutcomes, Is.EquivalentTo(
        [
            new PeerSendOutcome(2, Succeeded: false, nameof(Error.Busy)),
            new PeerSendOutcome(3, Succeeded: true, Error: null),
        ]));
        Assert.That(nestedOutcomes, Is.EquivalentTo(
        [
            new PeerSendOutcome(2, Succeeded: true, Error: null),
            new PeerSendOutcome(3, Succeeded: true, Error: null),
        ]));
    }

    [Test]
    public void MaxPacketsPerPollLimitsPacketsDrainedPerPollCycle()
    {
        var backend = new FakeGodotEnetPeerBackend();
        using var transport = new GodotEnetPeerTransport<string>(
            CreateCodec(),
            () => backend,
            new GodotEnetTransportOptions
            {
                MaxPacketsPerPoll = 2,
            });

        var received = new List<string>();
        transport.MessageReceived += (_, e) => received.Add(e.Envelope);

        Assert.That(transport.StartHost(7788, maxClients: 2), Is.EqualTo(Error.Ok));
        backend.EnqueueIncoming(2, Encoding.UTF8.GetBytes("pkt-1"));
        backend.EnqueueIncoming(2, Encoding.UTF8.GetBytes("pkt-2"));
        backend.EnqueueIncoming(2, Encoding.UTF8.GetBytes("pkt-3"));

        transport.Poll();
        Assert.That(received, Is.EqualTo(["pkt-1", "pkt-2"]));

        transport.Poll();
        Assert.That(received, Is.EqualTo(["pkt-1", "pkt-2", "pkt-3"]));
    }

    /// <summary>
    ///     验证默认配置在单次 <see cref="GodotEnetPeerTransport{TEnvelope}.Poll" /> 中最多排空 256 条报文，
    ///     同时显式配置 <c>MaxPacketsPerPoll = 0</c> 仍可在单次轮询中全部排空。
    /// </summary>
    [Test]
    public void DefaultMaxPacketsPerPollCapsAt256WhileExplicitZeroDrainsAll()
    {
        var boundedBackend = new FakeGodotEnetPeerBackend();
        using var boundedTransport = new GodotEnetPeerTransport<string>(CreateCodec(), () => boundedBackend);
        var boundedReceived = new List<string>();
        boundedTransport.MessageReceived += (_, e) => boundedReceived.Add(e.Envelope);

        Assert.That(boundedTransport.StartHost(7788, maxClients: 2), Is.EqualTo(Error.Ok));
        for (var i = 0; i < 300; i++)
        {
            boundedBackend.EnqueueIncoming(2, Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"p-{i}")));
        }

        boundedTransport.Poll();
        Assert.That(boundedReceived, Has.Count.EqualTo(256));

        boundedTransport.Poll();
        Assert.That(boundedReceived, Has.Count.EqualTo(300));

        var unlimitedBackend = new FakeGodotEnetPeerBackend();
        using var unlimitedTransport = new GodotEnetPeerTransport<string>(
            CreateCodec(),
            () => unlimitedBackend,
            new GodotEnetTransportOptions { MaxPacketsPerPoll = 0 });
        var unlimitedReceived = new List<string>();
        unlimitedTransport.MessageReceived += (_, e) => unlimitedReceived.Add(e.Envelope);

        Assert.That(unlimitedTransport.StartHost(7789, maxClients: 2), Is.EqualTo(Error.Ok));
        for (var i = 0; i < 300; i++)
        {
            unlimitedBackend.EnqueueIncoming(2, Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"u-{i}")));
        }

        unlimitedTransport.Poll();
        Assert.That(unlimitedReceived, Has.Count.EqualTo(300));
    }

    private sealed class FakeGodotEnetPeerBackend : IGodotEnetPeerBackend
    {
        private readonly Queue<(int SenderPeerId, byte[] Payload)> _incoming = new();

        public int CreatedServerMaxClients
        {
            get;
            private set;
        }

        public Action? OnPoll
        {
            get;
            set;
        }

        /// <summary>获取或设置在调用 <see cref="DisconnectPeer" /> 时触发的可选回调（用于模拟同步重入）。</summary>
        public Action<int, bool>? OnDisconnectPeer
        {
            get;
            set;
        }

        public Error CreateServerError { get; set; } = Error.Ok;

        public Error CreateClientError { get; set; } = Error.Ok;

        public Error NextPutPacketError { get; set; } = Error.Ok;

        public MultiplayerPeer.ConnectionStatus Status { get; set; } = MultiplayerPeer.ConnectionStatus.Connected;

        public bool Disposed
        {
            get; set;
        }

        public List<SentPacketRecord> SentPackets { get; } = [];

        public List<(int PeerId, bool Force)> DisconnectedCalls { get; } = [];

        public List<int> DisconnectLaterPeers { get; } = [];

        public event EventHandler<GodotEnetPeerEventArgs>? PeerConnected;

        public event EventHandler<GodotEnetPeerEventArgs>? PeerDisconnected;

        public Error CreateServer(int port, int maxClients, int maxChannels)
        {
            CreatedServerMaxClients = maxClients;
            return CreateServerError;
        }

        public Error CreateClient(string hostAddress, int port, int channelCount)
        {
            return CreateClientError;
        }

        public void Poll()
        {
            OnPoll?.Invoke();
        }

        public MultiplayerPeer.ConnectionStatus GetConnectionStatus()
        {
            return Status;
        }

        public int GetAvailablePacketCount()
        {
            return _incoming.Count;
        }

        public int GetPacketPeer()
        {
            return _incoming.Peek().SenderPeerId;
        }

        public byte[] GetPacket()
        {
            return _incoming.Dequeue().Payload;
        }

        public Error PutPacket(
            int targetPeerId,
            byte[] payload,
            MultiplayerPeer.TransferModeEnum transferMode,
            int transferChannel)
        {
            SentPackets.Add(new SentPacketRecord(targetPeerId, payload, transferMode, transferChannel));
            return NextPutPacketError;
        }

        public void DisconnectPeer(int peerId, bool force)
        {
            DisconnectedCalls.Add((peerId, force));
            OnDisconnectPeer?.Invoke(peerId, force);
        }

        public void DisconnectPeerLater(int peerId)
        {
            DisconnectLaterPeers.Add(peerId);
        }

        public void Close()
        {
        }

        public void Dispose()
        {
            Disposed = true;
        }

        public void EnqueueIncoming(int senderPeerId, byte[] payload)
        {
            _incoming.Enqueue((senderPeerId, payload));
        }

        public void RaisePeerConnected(long peerId)
        {
            PeerConnected?.Invoke(this, new GodotEnetPeerEventArgs(peerId));
        }

        public void RaisePeerDisconnected(long peerId)
        {
            PeerDisconnected?.Invoke(this, new GodotEnetPeerEventArgs(peerId));
        }
    }

    [Test]
    public void SendReportsPacketSendFailedInsteadOfThrowingWhenPayloadExceedsCodecLimit()
    {
        var limitedCodec = new DelegatePacketCodec<string>(
            static value => Encoding.UTF8.GetBytes(value),
            DecodePacket,
            maxPayloadBytes: 8);
        var hostBackend = new FakeGodotEnetPeerBackend();
        using var host = new GodotEnetPeerTransport<string>(limitedCodec, () => hostBackend);
        var hostFailures = new List<PeerPacketSendFailedEventArgs>();
        host.PacketSendFailed += (_, e) => hostFailures.Add(e);

        Assert.That(host.StartHost(7788, maxClients: 2), Is.EqualTo(Error.Ok));
        hostBackend.RaisePeerConnected(2);
        Assert.That(() => host.Send("oversized-broadcast"), Throws.Nothing);
        Assert.That(() => host.Send("oversized-unicast", targetPeerId: 2), Throws.Nothing);
        Assert.That(hostFailures, Has.Count.EqualTo(2));
        Assert.That(hostFailures[0].TargetPeerId, Is.EqualTo(NetworkingConstants.BroadcastPeerId));
        Assert.That(hostFailures[0].ErrorCode, Is.EqualTo("payload_too_large"));
        Assert.That(hostFailures[1].TargetPeerId, Is.EqualTo(2));
        Assert.That(hostFailures[1].ErrorCode, Is.EqualTo("payload_too_large"));

        List<PeerSendOutcome> outcomes = [new(2, Succeeded: true, Error: null)];
        var result = host.TryBroadcast("oversized-with-report", outcomes);
        Assert.That(result, Is.EqualTo(PeerSendResult.EncodeFailed("payload_too_large")));
        Assert.That(outcomes, Is.Empty);
        Assert.That(hostBackend.SentPackets, Is.Empty);
        Assert.That(hostFailures, Has.Count.EqualTo(3));
        Assert.That(hostFailures[2].TargetPeerId, Is.EqualTo(NetworkingConstants.BroadcastPeerId));

        var clientBackend = new FakeGodotEnetPeerBackend();
        using var client = new GodotEnetPeerTransport<string>(limitedCodec, () => clientBackend);
        var clientFailures = new List<PeerPacketSendFailedEventArgs>();
        client.PacketSendFailed += (_, e) => clientFailures.Add(e);

        Assert.That(client.JoinHost("127.0.0.1", 7788), Is.EqualTo(Error.Ok));
        client.Poll();
        Assert.That(() => client.Send("oversized-client"), Throws.Nothing);
        Assert.That(clientFailures, Has.Count.EqualTo(1));
        Assert.That(clientFailures[0].TargetPeerId, Is.EqualTo(NetworkingConstants.HostPeerId));
        Assert.That(clientFailures[0].ErrorCode, Is.EqualTo("payload_too_large"));
    }

    /// <summary>
    ///     验证强制断开对等体时会先更新内部追踪集合再调用底层断开接口，
    ///     确保同步重入回调看到一致状态、不重复触发断连事件且新对等体可立即复用释放的席位。
    /// </summary>
    [Test]
    public void DisconnectPeerForce_ShouldUntrackBeforeBackendCallToGuardReentrantCallbacks()
    {
        var backend = new FakeGodotEnetPeerBackend();
        using var host = new GodotEnetPeerTransport<string>(CreateCodec(), () => backend);

        var disconnectEvents = new List<(int PeerId, PeerDisconnectReason Reason)>();
        var peerConnectedDuringDisconnect = false;
        var seenPeersInsideDisconnect = Array.Empty<int>();
        host.PeerDisconnected += (_, e) => disconnectEvents.Add((e.PeerId, e.Reason));
        host.PeerConnected += (_, e) =>
        {
            if (e.PeerId == 3)
            {
                peerConnectedDuringDisconnect = true;
            }
        };

        Assert.That(host.StartHost(7791, maxClients: 1), Is.EqualTo(Error.Ok));
        backend.RaisePeerConnected(2);

        backend.OnDisconnectPeer = (peerId, force) =>
        {
            if (peerId == 2 && force)
            {
                seenPeersInsideDisconnect = [.. host.ConnectedPeers];
                // 模拟底层在强制断开回调中同步触发断连与新对等体连入。
                backend.RaisePeerDisconnected(2);
                backend.RaisePeerConnected(3);
            }
        };

        host.DisconnectPeer(2, force: true);
        host.Poll();

        Assert.Multiple(() =>
        {
            Assert.That(seenPeersInsideDisconnect, Is.Empty);
            Assert.That(peerConnectedDuringDisconnect, Is.True);
            Assert.That(host.ConnectedPeers, Is.EqualTo((int[])[3]));
            Assert.That(disconnectEvents, Is.EqualTo([(2, PeerDisconnectReason.ClosedLocally)]));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotEnetPeerTransport{TEnvelope}.SetMaxClients" /> 严格执行连接上限、
    ///     拒绝主机保留 ID 与越界配置，并在释放后抛出 <see cref="ObjectDisposedException" />。
    /// </summary>
    [Test]
    public void SetMaxClients_ShouldStrictlyEnforceLoweredLimitAndRejectDisposedOrInvalidCalls()
    {
        var backend = new FakeGodotEnetPeerBackend();
        var host = new GodotEnetPeerTransport<string>(
            CreateCodec(),
            () => backend,
            new GodotEnetTransportOptions { MaxSupportedClients = 4 });

        Assert.That(host.StartHost(7792, maxClients: 2), Is.EqualTo(Error.Ok));
        Assert.That(host.MaxClients, Is.EqualTo(2));

        // 主机保留 ID 1 不应被误识别为远程客户端。
        backend.RaisePeerConnected(NetworkingConstants.HostPeerId);
        Assert.That(host.ConnectedPeers, Is.Empty);

        backend.RaisePeerConnected(2);
        backend.RaisePeerConnected(3);
        host.SetMaxClients(1);
        Assert.That(host.MaxClients, Is.EqualTo(1));

        // 当前已有 2 名已连入客户端，降低上限至 1 后新客户端 4 必须被拒；
        // 即使断开 1 名后仍剩余 1 名（已达上限 1），客户端 5 仍必须被拒。
        backend.RaisePeerConnected(4);
        backend.RaisePeerDisconnected(3);
        backend.RaisePeerConnected(5);

        Assert.Multiple(() =>
        {
            Assert.That(host.ConnectedPeers, Is.EqualTo((int[])[2]));
            Assert.That(backend.DisconnectedCalls, Is.EqualTo([(4, true), (5, true)]));
            Assert.Throws<ArgumentOutOfRangeException>(() => host.SetMaxClients(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => host.SetMaxClients(5));
        });

        host.Dispose();
        Assert.Throws<ObjectDisposedException>(() => host.SetMaxClients(1));
    }

    private sealed record SentPacketRecord(
        int TargetPeerId,
        byte[] Payload,
        MultiplayerPeer.TransferModeEnum TransferMode,
        int TransferChannel);
}
