// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO.Compression;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Authority;
using GFramework.Networking.Codec;
using GFramework.Networking.Replication;
using GFramework.Networking.Tests.Codec;
using GFramework.Networking.Transport;
using NUnit.Framework;

namespace GFramework.Networking.Tests;

/// <summary>
///     验证 v3 联机增强契约：<see cref="IPeerTransport{TEnvelope}.TrySend" />、池化压缩编码、
///     <see cref="HostSeatAuthority.CompactLobbySeats" />/席位元数据及 <see cref="AuthoritativePeerReplicationTracker" />。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class NetworkingV3ContractTests
{
    /// <summary>验证 InMemoryPeerTransport.TrySend 返回精确字节数与目标统计。</summary>
    [Test]
    public void InMemoryTransport_TrySend_Should_ReportByteCountAndDeliveryCounts()
    {
        var codec = new JsonPacketCodec<TestPacketEnvelope>(TestPacketJsonContext.Default.TestPacketEnvelope);
        var hub = new InMemoryPeerTransportHub<TestPacketEnvelope>(codec);
        using var host = hub.CreateHost(maxClients: 2, port: 7799);
        using var client = hub.CreateClient("127.0.0.1", port: 7799);
        host.Poll();
        client.Poll();

        var sent = host.TrySend(new TestPacketEnvelope("hello-world", 1), NetworkingConstants.BroadcastPeerId, reliable: true);
        var missingPeer = host.TrySend(new TestPacketEnvelope("hello-world", 2), targetPeerId: 999, reliable: true);

        Assert.Multiple(() =>
        {
            Assert.That(sent.Succeeded, Is.True);
            Assert.That(sent.EncodedByteCount, Is.GreaterThan(0));
            Assert.That(sent.SentPeerCount, Is.EqualTo(1));
            Assert.That(sent.FailedPeerCount, Is.EqualTo(0));
            Assert.That(sent.Error, Is.Null);
            Assert.That(missingPeer.Succeeded, Is.False);
            Assert.That(missingPeer.Error, Is.EqualTo("peer_not_connected"));
        });
    }

    /// <summary>验证池化 Brotli 压缩编解码往返与原始透传回退。</summary>
    [Test]
    public void CompressedPacketCodec_Should_RoundTripLargeAndSmallPayloadsWithPooledEncoder()
    {
        var inner = new JsonPacketCodec<TestPacketEnvelope>(TestPacketJsonContext.Default.TestPacketEnvelope);
        var codec = new CompressedPacketCodec<TestPacketEnvelope>(inner, compressionThresholdBytes: 64, compressionLevel: CompressionLevel.Fastest);
        var large = new TestPacketEnvelope(new string('A', 2048), 42);
        var small = new TestPacketEnvelope("ok", 1);

        var encodedLargeOk = codec.TryEncode(large, out var largeWire, out _);
        var decodedLargeOk = codec.TryDecode(largeWire!, out var decodedLarge, out _);
        var encodedSmallOk = codec.TryEncode(small, out var smallWire, out _);
        var decodedSmallOk = codec.TryDecode(smallWire!, out var decodedSmall, out _);

        Assert.Multiple(() =>
        {
            Assert.That(encodedLargeOk, Is.True);
            Assert.That(largeWire!.Length, Is.LessThan(256));
            Assert.That(decodedLargeOk, Is.True);
            Assert.That(decodedLarge, Is.EqualTo(large));
            Assert.That(encodedSmallOk, Is.True);
            Assert.That(decodedSmallOk, Is.True);
            Assert.That(decodedSmall, Is.EqualTo(small));
        });
    }

    /// <summary>验证 HostSeatAuthority 席位紧缩与席位元数据同步迁移。</summary>
    [Test]
    public void HostSeatAuthority_Should_CompactLobbySeatsAndMigrateSeatMetadata()
    {
        var authority = new HostSeatAuthority(maxSeats: 4, maxSupportedSeats: 4);
        authority.SetSeatMetadata(1, "name", "Host");
        Assert.That(authority.TryAttachRemotePeerToSeat(20, 2), Is.True);
        Assert.That(authority.TryAttachRemotePeerToSeat(40, 4), Is.True);
        authority.SetSeatMetadata(4, "name", "PlayerFour");
        Assert.That(authority.DetachRemotePeer(20, out _, voluntaryLeave: true), Is.True);

        var remapped = authority.CompactLobbySeats();

        Assert.Multiple(() =>
        {
            Assert.That(remapped, Has.Count.EqualTo(1));
            Assert.That(remapped[4], Is.EqualTo(2));
            Assert.That(authority.TryGetSeatForPeer(40, out var newSeat), Is.True);
            Assert.That(newSeat, Is.EqualTo(2));
            Assert.That(authority.TryGetSeatMetadata(2, "name", out var movedName), Is.True);
            Assert.That(movedName, Is.EqualTo("PlayerFour"));
            Assert.That(authority.TryGetSeatMetadata(4, "name", out _), Is.False);
            Assert.That(authority.TryGetSeatMetadata(1, "name", out var hostName), Is.True);
            Assert.That(hostName, Is.EqualTo("Host"));
        });
    }

    /// <summary>验证 AuthoritativePeerReplicationTracker 全量/增量切换、失败回退与确认推进。</summary>
    [Test]
    public void AuthoritativePeerReplicationTracker_Should_TrackFullSyncAckAndFailureRecovery()
    {
        var tracker = new AuthoritativePeerReplicationTracker();
        tracker.TrackPeer(10);
        Assert.That(tracker.RequiresFullSync(10), Is.True);

        tracker.RecordDelivery(10, tick: 100, isFullSync: true, succeeded: true, encodedByteCount: 512);
        tracker.RecordAck(10, 100);
        Assert.That(tracker.RequiresFullSync(10), Is.False);

        tracker.RecordDelivery(10, tick: 105, isFullSync: false, succeeded: false, encodedByteCount: 128);
        Assert.That(tracker.TryGetState(10, out var state), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(state.RequiresFullSync, Is.True);
            Assert.That(state.ConsecutiveSendFailures, Is.EqualTo(1));
            Assert.That(state.LastAcknowledgedTick, Is.EqualTo(100));
            Assert.That(state.TotalBytesSent, Is.EqualTo(512));
        });
    }

    /// <summary>验证断连事件载荷的底层错误码与诊断文本默认为 null 且显式传入时原样透传。</summary>
    [Test]
    public void DisconnectEventArgs_Should_ExposeOptionalTransportDiagnostics()
    {
        var defaultTransportArgs = new TransportDisconnectedEventArgs(PeerDisconnectReason.HostDisconnected);
        var detailedTransportArgs = new TransportDisconnectedEventArgs(
            PeerDisconnectReason.ConnectFailed,
            detail: null,
            peerId: null,
            transportErrorCode: 5003,
            diagnosticReason: "SDR timeout");
        var defaultPeerArgs = new PeerDisconnectedEventArgs(2, PeerDisconnectReason.PeerDisconnected);
        var detailedPeerArgs = new PeerDisconnectedEventArgs(
            3,
            PeerDisconnectReason.PeerDisconnected,
            detail: null,
            transportErrorCode: 4002,
            diagnosticReason: "Remote closed");

        Assert.Multiple(() =>
        {
            Assert.That(defaultTransportArgs.TransportErrorCode, Is.Null);
            Assert.That(defaultTransportArgs.DiagnosticReason, Is.Null);
            Assert.That(detailedTransportArgs.TransportErrorCode, Is.EqualTo(5003));
            Assert.That(detailedTransportArgs.DiagnosticReason, Is.EqualTo("SDR timeout"));
            Assert.That(defaultPeerArgs.TransportErrorCode, Is.Null);
            Assert.That(defaultPeerArgs.DiagnosticReason, Is.Null);
            Assert.That(detailedPeerArgs.TransportErrorCode, Is.EqualTo(4002));
            Assert.That(detailedPeerArgs.DiagnosticReason, Is.EqualTo("Remote closed"));
        });
    }
}
