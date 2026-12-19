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
        using var host = hub.CreateHost(maxClients: 2);
        using var client = hub.CreateClient();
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

    /// <summary>验证逐目标报告保留混合送达与失败事件契约。</summary>
    [TestCase(false)]
    [TestCase(true)]
    public void SendReportsPacketSendFailedWhenHubRejectsDeliveryBeforePoll(bool detailed)
    {
        var codec = new JsonPacketCodec<TestPacketEnvelope>(TestPacketJsonContext.Default.TestPacketEnvelope);
        var hub = new InMemoryPeerTransportHub<TestPacketEnvelope>(codec);
        using var host = hub.CreateHost(maxClients: 2);
        using var clientA = hub.CreateClient();
        using var clientB = hub.CreateClient();
        host.Poll();
        clientA.Poll();
        clientB.Poll();

        var hostFailures = new List<PeerPacketSendFailedEventArgs>();
        var clientBFailures = new List<PeerPacketSendFailedEventArgs>();
        var clientBReceived = new List<TestPacketEnvelope>();
        host.PacketSendFailed += (_, e) => hostFailures.Add(e);
        clientB.PacketSendFailed += (_, e) => clientBFailures.Add(e);
        clientB.MessageReceived += (_, e) => clientBReceived.Add(e.Envelope);

        var peerAId = clientA.AssignedPeerId!.Value;
        clientA.Close();

        // 在主机调用 Poll() 之前，主机仍认为 clientA 在线，定向发送与广播都应为 clientA 上报拒发。
        host.Send(new TestPacketEnvelope("unicast-closed", 1), targetPeerId: peerAId, reliable: true);
        var broadcast = new TestPacketEnvelope("broadcast-mixed", 2);
        if (detailed)
        {
            List<PeerSendOutcome> outcomes = [new(99, Succeeded: true, Error: null)];
            var result = host.TryBroadcast(broadcast, outcomes, reliable: false);
            Assert.That((result.Succeeded, result.SentPeerCount, result.FailedPeerCount, result.Error),
                Is.EqualTo((false, 1, 1, "transport_send_rejected")));
            Assert.That(outcomes, Is.EquivalentTo(
            [
                new PeerSendOutcome(peerAId, Succeeded: false, "transport_send_rejected"),
                new PeerSendOutcome(clientB.AssignedPeerId!.Value, Succeeded: true, Error: null),
            ]));
        }
        else
        {
            host.Send(broadcast, targetPeerId: NetworkingConstants.BroadcastPeerId, reliable: false);
        }

        Assert.That(hostFailures, Has.Count.EqualTo(2));
        Assert.That(hostFailures[0].TargetPeerId, Is.EqualTo(peerAId));
        Assert.That(hostFailures[0].ErrorCode, Is.EqualTo("transport_send_rejected"));
        Assert.That(hostFailures[1].TargetPeerId, Is.EqualTo(peerAId));
        Assert.That(hostFailures[1].Reliable, Is.False);
        Assert.That(hostFailures[1].ErrorCode, Is.EqualTo("transport_send_rejected"));

        // 仍在线的 clientB 应正常收到广播，不产生失败事件。
        clientB.Poll();
        Assert.That(clientBReceived, Has.Count.EqualTo(1));
        Assert.That(clientBReceived[0].Kind, Is.EqualTo("broadcast-mixed"));
        Assert.That(clientBFailures, Is.Empty);

        // 主机关闭后、clientB 尚未 Poll() 前发送，应上报拒发。
        host.Close();
        clientB.Send(new TestPacketEnvelope("to-closed-host", 3), reliable: true);
        Assert.That(clientBFailures, Has.Count.EqualTo(1));
        Assert.That(clientBFailures[0].TargetPeerId, Is.EqualTo(NetworkingConstants.HostPeerId));
        Assert.That(clientBFailures[0].ErrorCode, Is.EqualTo("transport_send_rejected"));
    }

    /// <summary>验证失败回调内的广播不会截断内存传输的外层广播。</summary>
    [Test]
    public void NestedBroadcastReportsKeepSeparateInMemoryOutcomes()
    {
        var codec = new JsonPacketCodec<TestPacketEnvelope>(TestPacketJsonContext.Default.TestPacketEnvelope);
        var hub = new InMemoryPeerTransportHub<TestPacketEnvelope>(codec);
        using var host = hub.CreateHost();
        using var first = hub.CreateClient();
        using var second = hub.CreateClient();
        host.Poll();
        first.Poll();
        second.Poll();

        var firstId = first.AssignedPeerId!.Value;
        var secondId = second.AssignedPeerId!.Value;
        first.Close();

        var outerOutcomes = new List<PeerSendOutcome>();
        var nestedOutcomes = new List<PeerSendOutcome>();
        host.PacketSendFailed += (_, _) =>
        {
            host.Poll();
            host.TryBroadcast(new TestPacketEnvelope("nested", 2), nestedOutcomes);
        };

        var result = host.TryBroadcast(new TestPacketEnvelope("outer", 1), outerOutcomes);

        Assert.That(result.SentPeerCount, Is.EqualTo(1));
        Assert.That(result.FailedPeerCount, Is.EqualTo(1));
        Assert.That(outerOutcomes, Is.EquivalentTo(
        [
            new PeerSendOutcome(firstId, Succeeded: false, "transport_send_rejected"),
            new PeerSendOutcome(secondId, Succeeded: true, Error: null),
        ]));
        Assert.That(nestedOutcomes, Is.EqualTo([new PeerSendOutcome(secondId, Succeeded: true, Error: null)]));
    }

    /// <summary>验证没有主机广播目标时，旧报告会被清除且传输不提交报文。</summary>
    [Test]
    public void BroadcastReportClearsOutcomesWhenNoSendCanBeAttempted()
    {
        var codec = new JsonPacketCodec<TestPacketEnvelope>(TestPacketJsonContext.Default.TestPacketEnvelope);
        var hub = new InMemoryPeerTransportHub<TestPacketEnvelope>(codec);
        using var host = hub.CreateHost();
        var envelope = new TestPacketEnvelope("no-send", 1);
        List<PeerSendOutcome> outcomes = [new(99, Succeeded: true, Error: null)];

        Assert.That(host.TryBroadcast(envelope, outcomes), Is.EqualTo(PeerSendResult.NotSent("no_connected_peers")));
        Assert.That(outcomes, Is.Empty);

        using var client = hub.CreateClient();
        host.Poll();
        client.Poll();
        outcomes.Add(new PeerSendOutcome(99, Succeeded: true, Error: null));
        Assert.That(client.TryBroadcast(envelope, outcomes), Is.EqualTo(PeerSendResult.NotSent("not_host")));
        Assert.That(outcomes, Is.Empty);

        host.Close();
        outcomes.Add(new PeerSendOutcome(99, Succeeded: true, Error: null));
        Assert.That(host.TryBroadcast(envelope, outcomes), Is.EqualTo(PeerSendResult.NotSent("transport_inactive")));
        Assert.That(outcomes, Is.Empty);
    }
}
