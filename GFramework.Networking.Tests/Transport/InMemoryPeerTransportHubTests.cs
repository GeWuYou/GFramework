// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Codec;
using GFramework.Networking.Tests.Codec;
using GFramework.Networking.Transport;
using NUnit.Framework;

namespace GFramework.Networking.Tests.Transport;

/// <summary>
///     验证 <see cref="InMemoryPeerTransportHub{TEnvelope}" /> 与 <see cref="InMemoryPeerTransport{TEnvelope}" /> 的完整联机闭环。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class InMemoryPeerTransportHubTests
{
    [Test]
    public void HostAndClientsExchangeTargetedBroadcastAndFlushBeforeDisconnectMessages()
    {
        var codec = new JsonPacketCodec<TestPacketEnvelope>(TestPacketJsonContext.Default.TestPacketEnvelope);
        var hub = new InMemoryPeerTransportHub<TestPacketEnvelope>(codec);
        using var host = hub.CreateHost(maxClients: 2, port: 7788);
        using var clientA = hub.CreateClient("127.0.0.1", port: 7788);
        using var clientB = hub.CreateClient("127.0.0.1", port: 7788);

        var hostConnected = new List<int>();
        var clientAMessages = new List<TestPacketEnvelope>();
        var clientBMessages = new List<TestPacketEnvelope>();
        PeerDisconnectReason? clientADisconnectReason = null;

        host.PeerConnected += (_, e) => hostConnected.Add(e.PeerId);
        clientA.MessageReceived += (_, e) => clientAMessages.Add(e.Envelope);
        clientB.MessageReceived += (_, e) => clientBMessages.Add(e.Envelope);
        clientA.Disconnected += (_, e) => clientADisconnectReason = e.Reason;

        Assert.That(host.ConnectionState, Is.EqualTo(PeerConnectionState.Listening));
        Assert.That(clientA.ConnectionState, Is.EqualTo(PeerConnectionState.Connecting));
        host.Poll();
        clientA.Poll();
        clientB.Poll();

        Assert.That(hostConnected, Is.EqualTo([2, 3]));
        Assert.That(clientA.IsConnected, Is.True);
        Assert.That(clientA.ConnectionState, Is.EqualTo(PeerConnectionState.Connected));
        Assert.That(clientA.CanReconnect, Is.False);
        Assert.That(clientA.RemotePeerId, Is.EqualTo(NetworkingConstants.HostPeerId));
        Assert.That(clientA.ConnectedPeers, Is.EqualTo([NetworkingConstants.HostPeerId]));

        host.Send(new TestPacketEnvelope("broadcast", 1), targetPeerId: NetworkingConstants.BroadcastPeerId);
        host.Send(new TestPacketEnvelope("terminate", 2), targetPeerId: 2);
        host.DisconnectPeerAfterFlush(2);

        clientA.Poll();
        clientB.Poll();
        host.Poll();

        Assert.That(clientAMessages, Is.EqualTo(
        [
            new TestPacketEnvelope("broadcast", 1),
            new TestPacketEnvelope("terminate", 2),
        ]));
        Assert.That(clientBMessages, Is.EqualTo([new TestPacketEnvelope("broadcast", 1)]));
        Assert.That(clientADisconnectReason, Is.EqualTo(PeerDisconnectReason.HostDisconnected));
        Assert.That(clientA.IsActive, Is.False);
        Assert.That(clientA.ConnectedPeers, Is.Empty);
        Assert.That(host.ConnectedPeers, Is.EqualTo([3]));
    }

    [Test]
    public void ClientTimeoutReconnectRoomFullAndDecodeFailureAreReportedCleanly()
    {
        var codec = new JsonPacketCodec<TestPacketEnvelope>(TestPacketJsonContext.Default.TestPacketEnvelope);
        var hub = new InMemoryPeerTransportHub<TestPacketEnvelope>(codec);
        using var orphanClient = hub.CreateClient(connectTimeoutSeconds: 1.0);
        PeerDisconnectReason? timeoutReason = null;
        orphanClient.Disconnected += (_, e) => timeoutReason = e.Reason;

        orphanClient.Poll(0.5);
        Assert.That(timeoutReason, Is.Null);
        orphanClient.Poll(0.6);
        Assert.That(timeoutReason, Is.EqualTo(PeerDisconnectReason.ConnectTimeout));
        Assert.That(orphanClient.IsActive, Is.False);

        using var host = hub.CreateHost(maxClients: 1);
        Assert.That(orphanClient.TryReconnect(), Is.True);
        host.Poll();
        orphanClient.Poll();
        Assert.That(orphanClient.IsConnected, Is.True);

        using var overflowClient = hub.CreateClient();
        PeerDisconnectReason? overflowReason = null;
        overflowClient.Disconnected += (_, e) => overflowReason = e.Reason;
        overflowClient.Poll();
        Assert.That(overflowReason, Is.EqualTo(PeerDisconnectReason.RoomFull));

        string? decodeError = null;
        orphanClient.MessageDecodeFailed += (_, e) => decodeError = e.ErrorCode;
        hub.InjectRawPacket(orphanClient, NetworkingConstants.HostPeerId, "{"u8.ToArray());
        orphanClient.Poll();
        Assert.That(decodeError, Is.EqualTo("malformed_json"));
    }

    [Test]
    public void SendReportsPacketSendFailedInsteadOfThrowingWhenPayloadExceedsCodecLimit()
    {
        var codec = new JsonPacketCodec<TestPacketEnvelope>(
            TestPacketJsonContext.Default.TestPacketEnvelope,
            maxPayloadBytes: 32);
        var hub = new InMemoryPeerTransportHub<TestPacketEnvelope>(codec);
        using IPeerTransport<TestPacketEnvelope> host = hub.CreateHost(maxClients: 2);
        using IPeerTransport<TestPacketEnvelope> client = hub.CreateClient();
        host.Poll();
        client.Poll();

        var hostFailures = new List<PeerPacketSendFailedEventArgs>();
        var clientFailures = new List<PeerPacketSendFailedEventArgs>();
        host.PacketSendFailed += (_, e) => hostFailures.Add(e);
        client.PacketSendFailed += (_, e) => clientFailures.Add(e);

        var oversized = new TestPacketEnvelope(new string('z', 64), 1);
        Assert.That(() => host.Send(oversized), Throws.Nothing);
        Assert.That(() => client.Send(oversized), Throws.Nothing);

        Assert.That(hostFailures, Has.Count.EqualTo(1));
        Assert.That(hostFailures[0].ErrorCode, Is.EqualTo("payload_too_large"));
        Assert.That(clientFailures, Has.Count.EqualTo(1));
        Assert.That(clientFailures[0].TargetPeerId, Is.EqualTo(NetworkingConstants.HostPeerId));
        Assert.That(clientFailures[0].ErrorCode, Is.EqualTo("payload_too_large"));
    }
}
