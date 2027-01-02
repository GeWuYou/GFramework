// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Text;
using GFramework.Core.Abstractions.Localization;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Codec;
using GFramework.Networking.Steam.Transport;
using NUnit.Framework;

namespace GFramework.Networking.Steam.Tests.Transport;

/// <summary>
///     验证 <see cref="SteamPeerTransport{TEnvelope}" /> 与 <see cref="SteamPeerTransportOptions" /> 的纯内存状态机契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SteamPeerTransportTests
{
    private static readonly IPacketCodec<string> Utf8Codec = new DelegatePacketCodec<string>(
        value => Encoding.UTF8.GetBytes(value),
        TryDecodeUtf8);

    private static bool TryDecodeUtf8(
        ReadOnlySpan<byte> payload,
        [NotNullWhen(true)] out string? envelope,
        out string? error)
    {
        var decoded = Encoding.UTF8.GetString(payload);
        if (decoded.StartsWith("BAD:", StringComparison.Ordinal))
        {
            envelope = null;
            error = "corrupted_payload";
            return false;
        }

        envelope = decoded;
        error = null;
        return true;
    }

    [Test]
    public void HostAndClientShouldHandshakeAndExchangeMessages()
    {
        var backendHost = new FakeSteamSocketsBackend();
        var backendClient = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backendHost);
        using var client = new SteamPeerTransport<string>(Utf8Codec, backendClient);

        var connectedPeers = new List<int>();
        var hostReceived = new List<(int PeerId, string Payload)>();
        var clientReceived = new List<string>();
        host.PeerConnected += (_, args) => connectedPeers.Add(args.PeerId);
        host.MessageReceived += (_, args) => hostReceived.Add((args.SenderPeerId, args.Envelope));
        client.MessageReceived += (_, args) => clientReceived.Add(args.Envelope);

        ConnectPair(host, backendHost, client, backendClient, 76561198000000001UL, 76561198000000002UL);
        Assert.That(connectedPeers, Is.EqualTo([2]));
        Assert.That(host.EndpointAddress, Is.EqualTo("steam:76561198000000001"));
        Assert.That(client.RemotePeerId, Is.EqualTo(NetworkingConstants.HostPeerId));

        backendHost.EnqueueInbound(10, Encoding.UTF8.GetBytes("hello-host"));
        host.Poll();
        Assert.That(hostReceived, Is.EqualTo([(2, "hello-host")]));

        host.Send("hello-client", targetPeerId: 2, reliable: true);
        Assert.That(backendHost.SentMessages.Count, Is.EqualTo(1));
        backendClient.EnqueueInbound(1, backendHost.SentMessages[0].Payload);
        client.Poll();
        Assert.That(clientReceived, Is.EqualTo(["hello-client"]));
    }

    [Test]
    public void ClientShouldUpgradePayloadsExceedingThresholdToReliable()
    {
        var backendClient = new FakeSteamSocketsBackend();
        var options = new SteamPeerTransportOptions { ReliableUpgradeThresholdBytes = 16 };
        using var client = new SteamPeerTransport<string>(Utf8Codec, backendClient, options);

        Assert.That(client.JoinHost(76561198000000001UL), Is.True);
        backendClient.EnqueueEvent(new SteamSocketEvent(1, 0, 76561198000000001UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        client.Poll();

        client.Send("short", reliable: false);
        client.Send("payload-longer-than-sixteen-bytes", reliable: false);

        Assert.That(backendClient.SentMessages.Count, Is.EqualTo(2));
        Assert.That(backendClient.SentMessages[0].Reliable, Is.False);
        Assert.That(backendClient.SentMessages[1].Reliable, Is.True);
    }

    [Test]
    public void CloseShouldPreserveReconnectTargetWithoutFiringDisposedCallback()
    {
        var backend = new FakeSteamSocketsBackend();
        var disposedCount = 0;
        var transport = new SteamPeerTransport<string>(
            Utf8Codec,
            backend,
            onDisposed: () => disposedCount++);

        Assert.That(transport.JoinHost(76561198000000009UL), Is.True);
        backend.EnqueueEvent(new SteamSocketEvent(1, 0, 76561198000000009UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        transport.Poll();
        Assert.That(transport.IsConnected, Is.True);

        transport.Close();
        Assert.That(transport.IsActive, Is.False);
        Assert.That(transport.CanReconnect, Is.True);
        Assert.That(transport.ConnectionState, Is.EqualTo(PeerConnectionState.Disconnected));
        Assert.That(disposedCount, Is.EqualTo(0));
        Assert.That(backend.Disposed, Is.False);

        Assert.That(transport.TryReconnect(), Is.True);
        Assert.That(transport.IsActive, Is.True);
        Assert.That(transport.ConnectionState, Is.EqualTo(PeerConnectionState.Connecting));

        transport.Dispose();
        transport.Dispose();
        Assert.That(disposedCount, Is.EqualTo(1));
        Assert.That(backend.Disposed, Is.True);
        Assert.That(transport.CanReconnect, Is.False);
        Assert.That(transport.ConnectionState, Is.EqualTo(PeerConnectionState.Disposed));
    }

    [Test]
    public void ClientDisconnectShouldDrainFinalPacketsAndSuppressDuplicateDisconnectWhenHandlerCloses()
    {
        var backend = new FakeSteamSocketsBackend();
        using var client = new SteamPeerTransport<string>(Utf8Codec, backend);

        var received = new List<string>();
        var disconnectCount = 0;
        client.MessageReceived += (_, args) =>
        {
            received.Add(args.Envelope);
            if (string.Equals(args.Envelope, "final-kicked", StringComparison.Ordinal))
            {
                client.Close();
            }
        };
        client.Disconnected += (_, _) => disconnectCount++;

        Assert.That(client.JoinHost(76561198000000001UL), Is.True);
        backend.EnqueueEvent(new SteamSocketEvent(1, 0, 76561198000000001UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        client.Poll();

        backend.EnqueueInbound(1, Encoding.UTF8.GetBytes("final-kicked"));
        backend.EnqueueEvent(new SteamSocketEvent(1, 0, 76561198000000001UL, SteamConnectionState.Connected, SteamConnectionState.ClosedByPeer));
        client.Poll();

        Assert.That(received, Is.EqualTo(["final-kicked"]));
        Assert.That(disconnectCount, Is.EqualTo(0));
        Assert.That(client.CanReconnect, Is.True);
    }

    [Test]
    public void ClientConnectTimeoutShouldRaiseConnectTimeoutWithConfiguredNotice()
    {
        var backend = new FakeSteamSocketsBackend();
        var expectedNotice = LocalizedMessage.Of("custom.steam.timeout");
        var options = new SteamPeerTransportOptions
        {
            ConnectTimeoutSeconds = 2.0,
            ConnectTimeoutDetail = expectedNotice,
        };
        using var client = new SteamPeerTransport<string>(Utf8Codec, backend, options);

        TransportDisconnectedEventArgs? disconnected = null;
        client.Disconnected += (_, args) => disconnected = args;

        Assert.That(client.JoinHost(76561198000000001UL), Is.True);
        client.Poll(1.0);
        Assert.That(disconnected, Is.Null);

        client.Poll(1.5);
        Assert.That(disconnected, Is.Not.Null);
        Assert.That(disconnected!.Reason, Is.EqualTo(PeerDisconnectReason.ConnectTimeout));
        Assert.That(disconnected.Detail, Is.EqualTo(expectedNotice));
        Assert.That(client.CanReconnect, Is.True);
    }

    [Test]
    public void HostShouldEnforceMaxClientsDynamicLimitAndDecodeErrors()
    {
        var backend = new FakeSteamSocketsBackend();
        var options = new SteamPeerTransportOptions
        {
            MaxSupportedClients = 3,
            MaxPacketsPerPoll = 1,
        };
        using var host = new SteamPeerTransport<string>(Utf8Codec, backend, options);

        var decodeErrors = new List<string>();
        var received = new List<string>();
        host.MessageDecodeFailed += (_, args) => decodeErrors.Add(args.ErrorCode);
        host.MessageReceived += (_, args) => received.Add(args.Envelope);

        Assert.That(host.StartHost(76561198000000001UL, maxClients: 1), Is.True);
        backend.EnqueueEvent(new SteamSocketEvent(10, 1, 76561198000000002UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.EnqueueEvent(new SteamSocketEvent(11, 1, 76561198000000003UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        host.Poll();

        Assert.That(backend.AcceptedConnections, Is.EqualTo([10u]));
        Assert.That(backend.ClosedConnections, Does.Contain((11u, "room_full")));

        // 动态扩容后允许接入第二位客机。
        host.SetMaxClients(2);
        backend.EnqueueEvent(new SteamSocketEvent(10, 1, 76561198000000002UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        backend.EnqueueEvent(new SteamSocketEvent(12, 1, 76561198000000004UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.EnqueueEvent(new SteamSocketEvent(12, 1, 76561198000000004UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll();
        Assert.That(host.ConnectedPeers.Count, Is.EqualTo(2));

        // 校验 MaxPacketsPerPoll 与解码失败上报：超出单帧预算的报文应保留到下一帧派发，不得丢失。
        backend.EnqueueInbound(10, Encoding.UTF8.GetBytes("BAD:frame"));
        backend.EnqueueInbound(10, Encoding.UTF8.GetBytes("valid-frame"));
        host.Poll();
        Assert.That(decodeErrors, Is.EqualTo(["corrupted_payload"]));
        Assert.That(received, Is.Empty);

        host.Poll();
        Assert.That(received, Is.EqualTo(["valid-frame"]));

        host.DisconnectPeerAfterFlush(2);
        Assert.That(backend.FlushedConnections, Does.Contain(10u));
        Assert.That(backend.ClosedConnections, Does.Contain((10u, "peer_disconnected_flush")));
    }

    [Test]
    public void HostShouldStopDrainingDeferredPacketsAfterDisconnectingPeerInHandler()
    {
        var backend = new FakeSteamSocketsBackend();
        var options = new SteamPeerTransportOptions { MaxPacketsPerPoll = 2 };
        using var host = new SteamPeerTransport<string>(Utf8Codec, backend, options);

        var received = new List<string>();
        host.MessageReceived += (_, args) =>
        {
            received.Add(args.Envelope);
            if (string.Equals(args.Envelope, "kick-me", StringComparison.Ordinal))
            {
                host.DisconnectPeer(args.SenderPeerId, force: true);
            }
        };

        Assert.That(host.StartHost(76561198000000001UL, maxClients: 2), Is.True);
        backend.EnqueueEvent(new SteamSocketEvent(10, 1, 76561198000000002UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.EnqueueEvent(new SteamSocketEvent(10, 1, 76561198000000002UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll();

        // 首批 4 条报文：首帧派发前 2 条，后 2 条暂存到 _deferredInbound。
        backend.EnqueueInbound(10, Encoding.UTF8.GetBytes("m1"));
        backend.EnqueueInbound(10, Encoding.UTF8.GetBytes("m2"));
        backend.EnqueueInbound(10, Encoding.UTF8.GetBytes("kick-me"));
        backend.EnqueueInbound(10, Encoding.UTF8.GetBytes("must-not-deliver"));
        host.Poll();
        Assert.That(received, Is.EqualTo(["m1", "m2"]));

        // 第二帧处理 kick-me 时主动踢出对等体，后续暂存的 must-not-deliver 不得再投递。
        host.Poll();
        Assert.That(received, Is.EqualTo(["m1", "m2", "kick-me"]));
        Assert.That(host.ConnectedPeers, Is.Empty);
    }

    [Test]
    public void OptionsValidationShouldRejectInvalidBounds()
    {
        var backend = new FakeSteamSocketsBackend();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamPeerTransport<string>(Utf8Codec, backend, new SteamPeerTransportOptions { ConnectTimeoutSeconds = 0.0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamPeerTransport<string>(Utf8Codec, backend, new SteamPeerTransportOptions { ReliableUpgradeThresholdBytes = -1 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamPeerTransport<string>(Utf8Codec, backend, new SteamPeerTransportOptions { MaxSupportedClients = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamPeerTransport<string>(Utf8Codec, backend, new SteamPeerTransportOptions { MaxPacketsPerPoll = -1 }));
    }

    [Test]
    public void SendShouldRaisePacketSendFailedWhenBackendRejectsMessage()
    {
        var backendHost = new FakeSteamSocketsBackend();
        var backendClient = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backendHost);
        using var client = new SteamPeerTransport<string>(Utf8Codec, backendClient);

        ConnectPair(host, backendHost, client, backendClient, 76561198000000001UL, 76561198000000002UL);

        var clientFailures = new List<PeerPacketSendFailedEventArgs>();
        var hostFailures = new List<PeerPacketSendFailedEventArgs>();
        client.PacketSendFailed += (_, args) => clientFailures.Add(args);
        host.PacketSendFailed += (_, args) => hostFailures.Add(args);

        backendClient.RejectSends = true;
        client.Send("drop-client", reliable: true);
        Assert.That(clientFailures.Count, Is.EqualTo(1));
        Assert.That(clientFailures[0].TargetPeerId, Is.EqualTo(NetworkingConstants.HostPeerId));
        Assert.That(clientFailures[0].Reliable, Is.True);
        Assert.That(clientFailures[0].ErrorCode, Is.EqualTo("send_rejected"));

        backendHost.RejectSends = true;
        host.Send("drop-unicast", targetPeerId: 2, reliable: false);
        host.Send("drop-broadcast", targetPeerId: NetworkingConstants.BroadcastPeerId, reliable: true);
        Assert.That(hostFailures.Count, Is.EqualTo(2));
        Assert.That(hostFailures[0].TargetPeerId, Is.EqualTo(2));
        Assert.That(hostFailures[0].Reliable, Is.False);
        Assert.That(hostFailures[1].TargetPeerId, Is.EqualTo(2));
        Assert.That(hostFailures[1].Reliable, Is.True);
    }

    [Test]
    public void HostShouldRoundRobinPeersUnderMaxPacketsPerPoll()
    {
        var backend = new FakeSteamSocketsBackend();
        var options = new SteamPeerTransportOptions { MaxPacketsPerPoll = 1 };
        using var host = new SteamPeerTransport<string>(Utf8Codec, backend, options);

        var deliveryOrder = new List<(int PeerId, string Payload)>();
        host.MessageReceived += (_, args) => deliveryOrder.Add((args.SenderPeerId, args.Envelope));

        Assert.That(host.StartHost(76561198000000001UL, maxClients: 2), Is.True);
        backend.EnqueueEvent(new SteamSocketEvent(10, 1, 76561198000000002UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.EnqueueEvent(new SteamSocketEvent(10, 1, 76561198000000002UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        backend.EnqueueEvent(new SteamSocketEvent(11, 1, 76561198000000003UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.EnqueueEvent(new SteamSocketEvent(11, 1, 76561198000000003UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll();

        backend.EnqueueInbound(10, Encoding.UTF8.GetBytes("p2-a"));
        backend.EnqueueInbound(10, Encoding.UTF8.GetBytes("p2-b"));
        backend.EnqueueInbound(11, Encoding.UTF8.GetBytes("p3-a"));
        backend.EnqueueInbound(11, Encoding.UTF8.GetBytes("p3-b"));

        host.Poll();
        host.Poll();
        host.Poll();
        host.Poll();

        Assert.That(
            deliveryOrder,
            Is.EqualTo([(3, "p3-a"), (2, "p2-a"), (3, "p3-b"), (2, "p2-b")]));
    }

    [Test]
    public void DisconnectShouldCleanupClientAndHostStateEvenWhenFinalMessageHandlerThrows()
    {
        var backendHost = new FakeSteamSocketsBackend();
        var backendClient = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backendHost);
        using var client = new SteamPeerTransport<string>(Utf8Codec, backendClient);

        ConnectPair(host, backendHost, client, backendClient, 76561198000000001UL, 76561198000000002UL);

        client.MessageReceived += (_, _) => throw new InvalidOperationException("client-handler-boom");
        backendClient.EnqueueInbound(1, Encoding.UTF8.GetBytes("last-from-host"));
        backendClient.EnqueueEvent(new SteamSocketEvent(1, 0, 76561198000000001UL, SteamConnectionState.Connected, SteamConnectionState.ClosedByPeer));

        Assert.Throws<InvalidOperationException>(() => client.Poll());
        Assert.That(client.IsConnected, Is.False);
        Assert.That(client.IsActive, Is.False);
        Assert.That(client.CanReconnect, Is.True);
        Assert.That(backendClient.ClosedConnections, Has.Some.Matches<(uint Connection, string Reason)>(x => x.Connection == 1u));

        host.MessageReceived += (_, _) => throw new InvalidOperationException("host-handler-boom");
        backendHost.EnqueueInbound(10, Encoding.UTF8.GetBytes("last-from-client"));
        backendHost.EnqueueEvent(new SteamSocketEvent(10, 1, 76561198000000002UL, SteamConnectionState.Connected, SteamConnectionState.ClosedByPeer));

        Assert.Throws<InvalidOperationException>(() => host.Poll());
        Assert.That(host.ConnectedPeers, Is.Empty);
        Assert.That(host.IsConnected, Is.False);
        Assert.That(backendHost.ClosedConnections, Has.Some.Matches<(uint Connection, string Reason)>(x => x.Connection == 10u));
    }

    [Test]
    public void SendShouldReportPacketSendFailedWithoutThrowingOnOversizedPayloadAndPropagateBackendErrorCode()
    {
        var limitedCodec = new DelegatePacketCodec<string>(
            value => Encoding.UTF8.GetBytes(value),
            TryDecodeUtf8,
            maxPayloadBytes: 12);
        var backendHost = new FakeSteamSocketsBackend();
        var backendClient = new FakeSteamSocketsBackend();
        var options = new SteamPeerTransportOptions
        {
            SendBufferSizeBytes = 2 * 1024 * 1024,
            SendRateMinBytesPerSecond = 256 * 1024,
            SendRateMaxBytesPerSecond = 2 * 1024 * 1024,
        };
        using var host = new SteamPeerTransport<string>(limitedCodec, backendHost, options);
        using var client = new SteamPeerTransport<string>(limitedCodec, backendClient, options);

        Assert.That(backendHost.ConfiguredSocketOptions, Is.EqualTo(new SteamSocketConfigOptions(
            2 * 1024 * 1024,
            256 * 1024,
            2 * 1024 * 1024)));
        var (legacyBuffer, legacyMin, legacyMax) = backendHost.ConfiguredSocketOptions;
        backendHost.ConfiguredSocketOptions.Deconstruct(
            SendBufferSizeBytes: out var namedBuffer,
            SendRateMinBytesPerSecond: out var namedMin,
            SendRateMaxBytesPerSecond: out var namedMax);
        Assert.Multiple(() =>
        {
            Assert.That((legacyBuffer, legacyMin, legacyMax), Is.EqualTo((
                (int?)(2 * 1024 * 1024),
                (int?)(256 * 1024),
                (int?)(2 * 1024 * 1024))));
            Assert.That((namedBuffer, namedMin, namedMax), Is.EqualTo((legacyBuffer, legacyMin, legacyMax)));
        });

        ConnectPair(host, backendHost, client, backendClient, 76561198000000001UL, 76561198000000002UL);

        var hostFailures = new List<PeerPacketSendFailedEventArgs>();
        var clientFailures = new List<PeerPacketSendFailedEventArgs>();
        host.PacketSendFailed += (_, e) => hostFailures.Add(e);
        client.PacketSendFailed += (_, e) => clientFailures.Add(e);

        Assert.That(() => host.Send("oversized-host-payload"), Throws.Nothing);
        Assert.That(() => client.Send("oversized-client-payload"), Throws.Nothing);
        Assert.That(hostFailures, Has.Count.EqualTo(1));
        Assert.That(hostFailures[0].ErrorCode, Is.EqualTo("payload_too_large"));
        Assert.That(clientFailures, Has.Count.EqualTo(1));
        Assert.That(clientFailures[0].ErrorCode, Is.EqualTo("payload_too_large"));

        backendHost.RejectSends = true;
        backendHost.SendRejectErrorCode = "steam_limit_exceeded";
        host.Send("ok", targetPeerId: 2, reliable: true);
        Assert.That(hostFailures, Has.Count.EqualTo(2));
        Assert.That(hostFailures[1].TargetPeerId, Is.EqualTo(2));
        Assert.That(hostFailures[1].ErrorCode, Is.EqualTo("steam_limit_exceeded"));
    }

    [Test]
    public void OptionsShouldRejectInvalidSocketConfigBounds()
    {
        var backend = new FakeSteamSocketsBackend();
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamPeerTransport<string>(Utf8Codec, backend, new SteamPeerTransportOptions { SendBufferSizeBytes = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamPeerTransport<string>(Utf8Codec, backend, new SteamPeerTransportOptions { SendRateMinBytesPerSecond = -1 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamPeerTransport<string>(Utf8Codec, backend, new SteamPeerTransportOptions { SendRateMaxBytesPerSecond = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamPeerTransport<string>(Utf8Codec, backend, new SteamPeerTransportOptions
            {
                SendRateMinBytesPerSecond = 1024 * 1024,
                SendRateMaxBytesPerSecond = 512 * 1024,
            }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamPeerTransport<string>(Utf8Codec, backend, new SteamPeerTransportOptions { TimeoutInitialMs = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamPeerTransport<string>(Utf8Codec, backend, new SteamPeerTransportOptions { TimeoutInitialMs = -100 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamPeerTransport<string>(Utf8Codec, backend, new SteamPeerTransportOptions { TimeoutConnectedMs = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = new SteamPeerTransport<string>(Utf8Codec, backend, new SteamPeerTransportOptions { TimeoutConnectedMs = -100 }));
    }

    [Test]
    public void OptionsShouldAcceptAllNullSingleFieldAndEqualRateSocketConfigVariants()
    {
        var defaultBackend = new FakeSteamSocketsBackend();
        using (var _ = new SteamPeerTransport<string>(Utf8Codec, defaultBackend, new SteamPeerTransportOptions()))
        {
            Assert.That(defaultBackend.ConfiguredSocketOptions, Is.EqualTo(default(SteamSocketConfigOptions)));
            Assert.That(defaultBackend.ConfiguredSocketOptions.HasAnyOption, Is.False);
        }

        var bufferOnlyBackend = new FakeSteamSocketsBackend();
        using (var _ = new SteamPeerTransport<string>(
            Utf8Codec,
            bufferOnlyBackend,
            new SteamPeerTransportOptions { SendBufferSizeBytes = 1024 * 1024 }))
        {
            Assert.That(bufferOnlyBackend.ConfiguredSocketOptions.HasAnyOption, Is.True);
            Assert.That(bufferOnlyBackend.ConfiguredSocketOptions.SendBufferSizeBytes, Is.EqualTo(1024 * 1024));
            Assert.That(bufferOnlyBackend.ConfiguredSocketOptions.SendRateMinBytesPerSecond, Is.Null);
            Assert.That(bufferOnlyBackend.ConfiguredSocketOptions.SendRateMaxBytesPerSecond, Is.Null);
        }

        var minOnlyBackend = new FakeSteamSocketsBackend();
        using (var _ = new SteamPeerTransport<string>(
            Utf8Codec,
            minOnlyBackend,
            new SteamPeerTransportOptions { SendRateMinBytesPerSecond = 128 * 1024 }))
        {
            Assert.That(minOnlyBackend.ConfiguredSocketOptions.HasAnyOption, Is.True);
            Assert.That(minOnlyBackend.ConfiguredSocketOptions.SendBufferSizeBytes, Is.Null);
            Assert.That(minOnlyBackend.ConfiguredSocketOptions.SendRateMinBytesPerSecond, Is.EqualTo(128 * 1024));
            Assert.That(minOnlyBackend.ConfiguredSocketOptions.SendRateMaxBytesPerSecond, Is.Null);
        }

        var maxOnlyBackend = new FakeSteamSocketsBackend();
        using (var _ = new SteamPeerTransport<string>(
            Utf8Codec,
            maxOnlyBackend,
            new SteamPeerTransportOptions { SendRateMaxBytesPerSecond = 2 * 1024 * 1024 }))
        {
            Assert.That(maxOnlyBackend.ConfiguredSocketOptions.HasAnyOption, Is.True);
            Assert.That(maxOnlyBackend.ConfiguredSocketOptions.SendBufferSizeBytes, Is.Null);
            Assert.That(maxOnlyBackend.ConfiguredSocketOptions.SendRateMinBytesPerSecond, Is.Null);
            Assert.That(maxOnlyBackend.ConfiguredSocketOptions.SendRateMaxBytesPerSecond, Is.EqualTo(2 * 1024 * 1024));
        }

        var equalRateBackend = new FakeSteamSocketsBackend();
        using (var _ = new SteamPeerTransport<string>(
            Utf8Codec,
            equalRateBackend,
            new SteamPeerTransportOptions
            {
                SendRateMinBytesPerSecond = 512 * 1024,
                SendRateMaxBytesPerSecond = 512 * 1024,
            }))
        {
            Assert.That(equalRateBackend.ConfiguredSocketOptions.HasAnyOption, Is.True);
            Assert.That(equalRateBackend.ConfiguredSocketOptions.SendRateMinBytesPerSecond, Is.EqualTo(512 * 1024));
            Assert.That(equalRateBackend.ConfiguredSocketOptions.SendRateMaxBytesPerSecond, Is.EqualTo(512 * 1024));
        }
    }

    /// <summary>
    ///     验证超时配置字段支持单独设置并正确投影至 <see cref="SteamSocketConfigOptions" />。
    /// </summary>
    [Test]
    public void OptionsShouldAcceptSingleFieldTimeoutSocketConfigVariants()
    {
        var timeoutInitialOnlyBackend = new FakeSteamSocketsBackend();
        using (var _ = new SteamPeerTransport<string>(
            Utf8Codec,
            timeoutInitialOnlyBackend,
            new SteamPeerTransportOptions { TimeoutInitialMs = 15_000 }))
        {
            Assert.That(timeoutInitialOnlyBackend.ConfiguredSocketOptions.HasAnyOption, Is.True);
            Assert.That(timeoutInitialOnlyBackend.ConfiguredSocketOptions.TimeoutInitialMs, Is.EqualTo(15_000));
            Assert.That(timeoutInitialOnlyBackend.ConfiguredSocketOptions.TimeoutConnectedMs, Is.Null);
        }

        var timeoutConnectedOnlyBackend = new FakeSteamSocketsBackend();
        using (var _ = new SteamPeerTransport<string>(
            Utf8Codec,
            timeoutConnectedOnlyBackend,
            new SteamPeerTransportOptions { TimeoutConnectedMs = 30_000 }))
        {
            Assert.That(timeoutConnectedOnlyBackend.ConfiguredSocketOptions.HasAnyOption, Is.True);
            Assert.That(timeoutConnectedOnlyBackend.ConfiguredSocketOptions.TimeoutInitialMs, Is.Null);
            Assert.That(timeoutConnectedOnlyBackend.ConfiguredSocketOptions.TimeoutConnectedMs, Is.EqualTo(30_000));
        }
    }

    /// <summary>
    ///     验证主机与客机断连事件均透传底层 SDR 原因码与诊断文本，并将 0 / 空白字符串规范化为 <see langword="null" />。
    /// </summary>
    [TestCase(5003, "Timeout connecting to remote host", 5003, "Timeout connecting to remote host")]
    [TestCase(0, "", null, null)]
    [TestCase(0, "   ", null, null)]
    public void DisconnectShouldPropagateTransportDiagnosticsAndNormalizeEmptyValues(
        int endReason,
        string debugReason,
        int? expectedErrorCode,
        string? expectedDiagnosticReason)
    {
        var backendHost = new FakeSteamSocketsBackend();
        var backendClient = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backendHost);
        using var client = new SteamPeerTransport<string>(Utf8Codec, backendClient);

        ConnectPair(host, backendHost, client, backendClient, 76561198000000041UL, 76561198000000042UL);

        PeerDisconnectedEventArgs? hostPeerDisconnected = null;
        TransportDisconnectedEventArgs? hostDisconnected = null;
        TransportDisconnectedEventArgs? clientDisconnected = null;
        host.PeerDisconnected += (_, args) => hostPeerDisconnected = args;
        host.Disconnected += (_, args) => hostDisconnected = args;
        client.Disconnected += (_, args) => clientDisconnected = args;

        backendHost.EnqueueEvent(new SteamSocketEvent(
            10,
            1,
            76561198000000042UL,
            SteamConnectionState.Connected,
            SteamConnectionState.ProblemDetectedLocally,
            endReason,
            debugReason));
        host.Poll();

        backendClient.EnqueueEvent(new SteamSocketEvent(
            1,
            0,
            76561198000000041UL,
            SteamConnectionState.Connected,
            SteamConnectionState.ProblemDetectedLocally,
            endReason,
            debugReason));
        client.Poll();

        Assert.Multiple(() =>
        {
            Assert.That(hostPeerDisconnected, Is.Not.Null);
            Assert.That(hostPeerDisconnected!.TransportErrorCode, Is.EqualTo(expectedErrorCode));
            Assert.That(hostPeerDisconnected.DiagnosticReason, Is.EqualTo(expectedDiagnosticReason));

            Assert.That(hostDisconnected, Is.Not.Null);
            Assert.That(hostDisconnected!.TransportErrorCode, Is.EqualTo(expectedErrorCode));
            Assert.That(hostDisconnected.DiagnosticReason, Is.EqualTo(expectedDiagnosticReason));

            Assert.That(clientDisconnected, Is.Not.Null);
            Assert.That(clientDisconnected!.Reason, Is.EqualTo(PeerDisconnectReason.HostDisconnected));
            Assert.That(clientDisconnected.TransportErrorCode, Is.EqualTo(expectedErrorCode));
            Assert.That(clientDisconnected.DiagnosticReason, Is.EqualTo(expectedDiagnosticReason));
        });
    }

    /// <summary>
    ///     验证客机在建连阶段失败时同样透传底层原因码与诊断文本。
    /// </summary>
    [Test]
    public void ClientConnectFailureShouldPropagateTransportDiagnostics()
    {
        var backend = new FakeSteamSocketsBackend();
        using var client = new SteamPeerTransport<string>(Utf8Codec, backend);

        TransportDisconnectedEventArgs? disconnected = null;
        client.Disconnected += (_, args) => disconnected = args;

        Assert.That(client.JoinHost(76561198000000051UL), Is.True);
        backend.EnqueueEvent(new SteamSocketEvent(
            1,
            0,
            76561198000000051UL,
            SteamConnectionState.Connecting,
            SteamConnectionState.ProblemDetectedLocally,
            4001,
            "No relay path available"));
        client.Poll();

        Assert.Multiple(() =>
        {
            Assert.That(disconnected, Is.Not.Null);
            Assert.That(disconnected!.Reason, Is.EqualTo(PeerDisconnectReason.ConnectFailed));
            Assert.That(disconnected.PeerId, Is.Null);
            Assert.That(disconnected.TransportErrorCode, Is.EqualTo(4001));
            Assert.That(disconnected.DiagnosticReason, Is.EqualTo("No relay path available"));
        });
    }

    private static void ConnectPair(
        SteamPeerTransport<string> host,
        FakeSteamSocketsBackend backendHost,
        SteamPeerTransport<string> client,
        FakeSteamSocketsBackend backendClient,
        ulong hostSteamId,
        ulong clientSteamId)
    {
        Assert.That(host.StartHost(hostSteamId, maxClients: 2), Is.True);
        Assert.That(client.JoinHost(hostSteamId), Is.True);

        backendHost.EnqueueEvent(new SteamSocketEvent(10, 1, clientSteamId, SteamConnectionState.None, SteamConnectionState.Connecting));
        host.Poll();
        backendHost.EnqueueEvent(new SteamSocketEvent(10, 1, clientSteamId, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll();

        backendClient.EnqueueEvent(new SteamSocketEvent(1, 0, hostSteamId, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        client.Poll();
    }

    private sealed class FakeSteamSocketsBackend : ISteamSocketsBackend
    {
        private readonly Queue<SteamSocketEvent> _events = new();
        private readonly Dictionary<uint, Queue<byte[]>> _inbound = [];
        private uint _nextClientHandle = 1;

        internal List<uint> AcceptedConnections { get; } = [];
        internal List<(uint Connection, string Reason)> ClosedConnections { get; } = [];

        /// <summary>
        ///     记录按关闭顺序提交的底层连接关闭明细（句柄、原因码与诊断文本），用于断言关闭原因码契约。
        /// </summary>
        internal List<(uint Connection, int ReasonCode, string Reason)> ClosedConnectionDetails { get; } = [];

        internal List<uint> FlushedConnections { get; } = [];
        internal List<(uint Connection, byte[] Payload, bool Reliable)> SentMessages { get; } = [];

        /// <summary>
        ///     可选的入站连接接受观察回调，用于断言驱逐断连事件与新连接接受之间的先后时序。
        /// </summary>
        internal Action<uint>? OnAcceptConnection
        {
            get; set;
        }
        internal bool RejectSends
        {
            get; set;
        }
        internal string? SendRejectErrorCode
        {
            get; set;
        }
        internal SteamSocketConfigOptions ConfiguredSocketOptions
        {
            get; private set;
        }
        internal bool Disposed
        {
            get; private set;
        }

        internal void EnqueueEvent(SteamSocketEvent socketEvent)
        {
            _events.Enqueue(socketEvent);
        }

        internal void EnqueueInbound(uint connection, byte[] payload)
        {
            if (!_inbound.TryGetValue(connection, out var queue))
            {
                queue = new Queue<byte[]>();
                _inbound[connection] = queue;
            }

            queue.Enqueue(payload);
        }

        public uint CreateListenSocket(int virtualPort)
        {
            return 1;
        }

        public void CloseListenSocket(uint listenSocket)
        {
        }

        public uint Connect(ulong remoteSteamId, int virtualPort)
        {
            return _nextClientHandle++;
        }

        public bool AcceptConnection(uint connection)
        {
            AcceptedConnections.Add(connection);
            OnAcceptConnection?.Invoke(connection);
            return true;
        }

        public void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)
        {
            ClosedConnections.Add((connection, debugReason));
            ClosedConnectionDetails.Add((connection, reason, debugReason));
        }

        public void ConfigureSocketOptions(SteamSocketConfigOptions options)
        {
            ConfiguredSocketOptions = options;
        }

        public bool SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable)
        {
            return TrySendMessage(connection, payload, reliable, out _);
        }

        public bool TrySendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable, out string? errorCode)
        {
            if (RejectSends || RejectedConnections.Contains(connection))
            {
                errorCode = SendRejectErrorCode ?? "send_rejected";
                return false;
            }

            SentMessages.Add((connection, payload.ToArray(), reliable));
            errorCode = null;
            return true;
        }

        public void FlushMessages(uint connection)
        {
            FlushedConnections.Add(connection);
        }

        public void ReceiveMessages(uint connection, Action<byte[]> onPayload)
        {
            if (!_inbound.TryGetValue(connection, out var queue))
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
            while (_events.Count > 0)
            {
                onEvent(_events.Dequeue());
            }
        }

        public void Dispose()
        {
            Disposed = true;
        }

        /// <inheritdoc />
        public bool TryGetConnectionDiagnostics(uint connection, out SteamConnectionDiagnostics diagnostics)
        {
            if (ConnectionDiagnostics.TryGetValue(connection, out diagnostics))
            {
                return true;
            }

            diagnostics = default;
            return false;
        }

        /// <summary>
        ///     按连接句柄注入模拟的底层 SDR 实时诊断快照，供单元测试校验查询透传行为。
        /// </summary>
        internal Dictionary<uint, SteamConnectionDiagnostics> ConnectionDiagnostics { get; } = [];

        /// <summary>
        ///     按连接句柄配置定向发送失败集合，用于测试部分对等体发送失败及回调重入场景。
        /// </summary>
        internal HashSet<uint> RejectedConnections { get; } = [];
    }

    /// <summary>
    ///     验证主机与客机模式下 <see cref="SteamPeerTransport{TEnvelope}.TryGetPeerDiagnostics" /> 均正确透传底层连接诊断，
    ///     并在未知对等体或关闭传输后返回 <see langword="false" />。
    /// </summary>
    [Test]
    public void TryGetPeerDiagnosticsShouldReturnBackendDiagnosticsForHostAndClientPeers()
    {
        var backendHost = new FakeSteamSocketsBackend();
        var backendClient = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backendHost);
        using var client = new SteamPeerTransport<string>(Utf8Codec, backendClient);

        ConnectPair(host, backendHost, client, backendClient, 76561198000000011UL, 76561198000000012UL);

        var expectedHost = new SteamConnectionDiagnostics(34, 16384, 0, 128_000f, 8_192f, 0.99f, 0.98f);
        var expectedClient = new SteamConnectionDiagnostics(36, 512, 0, 4_096f, 128_000f, 0.98f, 0.99f);
        backendHost.ConnectionDiagnostics[10] = expectedHost;
        backendClient.ConnectionDiagnostics[1] = expectedClient;

        Assert.That(host.TryGetPeerDiagnostics(2, out var hostDiag), Is.True);
        Assert.That(hostDiag, Is.EqualTo(expectedHost));
        Assert.That(host.TryGetPeerDiagnostics(99, out _), Is.False);

        Assert.That(client.TryGetPeerDiagnostics(NetworkingConstants.HostPeerId, out var clientDiag), Is.True);
        Assert.That(clientDiag, Is.EqualTo(expectedClient));
        Assert.That(client.TryGetPeerDiagnostics(2, out _), Is.False);

        host.Close();
        Assert.That(host.TryGetPeerDiagnostics(2, out _), Is.False);
    }

    /// <summary>验证无效广播参数在已连接的主机上也不会提交报文。</summary>
    [Test]
    public void BroadcastReportShouldRejectNullAndReadOnlyArguments()
    {
        var backendHost = new FakeSteamSocketsBackend();
        var backendClient = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backendHost);
        using var client = new SteamPeerTransport<string>(Utf8Codec, backendClient);
        ConnectPair(host, backendHost, client, backendClient, 76561198000000031UL, 76561198000000032UL);
        backendHost.SentMessages.Clear();

        var stale = new PeerSendOutcome(99, Succeeded: true, Error: null);
        List<PeerSendOutcome> writable = [stale];
        PeerSendOutcome[] readOnly = [stale];

        Assert.That(() => host.TryBroadcast(null!, writable),
            Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("envelope"));
        Assert.That(() => host.TryBroadcast("message", null!),
            Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("outcomes"));
        Assert.That(() => host.TryBroadcast("message", readOnly),
            Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("outcomes"));
        Assert.That(readOnly, Is.EqualTo([stale]));
        Assert.That(backendHost.SentMessages, Is.Empty);
    }

    /// <summary>验证未启动或尚无对等体的主机清空旧报告，且不会提交报文。</summary>
    [TestCase(false, "transport_inactive")]
    [TestCase(true, "no_connected_peers")]
    public void BroadcastReportShouldClearOutcomesWhenHostHasNoTargets(bool startHost, string error)
    {
        var backend = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backend);
        if (startHost)
        {
            Assert.That(host.StartHost(76561198000000031UL, maxClients: 2), Is.True);
        }

        List<PeerSendOutcome> outcomes = [new(99, Succeeded: true, Error: null)];

        var result = host.TryBroadcast("message", outcomes);

        Assert.That(result, Is.EqualTo(PeerSendResult.NotSent(error)));
        Assert.That(outcomes, Is.Empty);
        Assert.That(backend.SentMessages, Is.Empty);
    }

    /// <summary>验证已连接的客机拒绝主机广播请求，不会将请求转发给主机。</summary>
    [Test]
    public void BroadcastReportShouldClearOutcomesAndRejectActiveClient()
    {
        var backendHost = new FakeSteamSocketsBackend();
        var backendClient = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backendHost);
        using var client = new SteamPeerTransport<string>(Utf8Codec, backendClient);
        ConnectPair(host, backendHost, client, backendClient, 76561198000000031UL, 76561198000000032UL);
        Assert.That(client.IsConnected, Is.True);
        backendClient.SentMessages.Clear();
        List<PeerSendOutcome> outcomes = [new(99, Succeeded: true, Error: null)];

        var result = client.TryBroadcast("message", outcomes);

        Assert.That(result, Is.EqualTo(PeerSendResult.NotSent("not_host")));
        Assert.That(outcomes, Is.Empty);
        Assert.That(backendClient.SentMessages, Is.Empty);
    }

    /// <summary>验证编码拒绝作为广播级失败报告，不生成虚假的逐目标结果。</summary>
    [Test]
    public void BroadcastReportShouldClearOutcomesAndReportEncodingRejection()
    {
        var codec = new DelegatePacketCodec<string>(
            static value => Encoding.UTF8.GetBytes(value),
            TryDecodeUtf8,
            maxPayloadBytes: 4);
        var backendHost = new FakeSteamSocketsBackend();
        var backendClient = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(codec, backendHost);
        using var client = new SteamPeerTransport<string>(Utf8Codec, backendClient);
        ConnectPair(host, backendHost, client, backendClient, 76561198000000031UL, 76561198000000032UL);
        backendHost.SentMessages.Clear();
        var failures = new List<PeerPacketSendFailedEventArgs>();
        host.PacketSendFailed += (_, args) => failures.Add(args);
        List<PeerSendOutcome> outcomes = [new(99, Succeeded: true, Error: null)];

        var result = host.TryBroadcast("oversized", outcomes);

        Assert.That(result, Is.EqualTo(PeerSendResult.EncodeFailed("payload_too_large")));
        Assert.That(outcomes, Is.Empty);
        Assert.That(backendHost.SentMessages, Is.Empty);
        Assert.That(failures, Has.Count.EqualTo(1));
        Assert.That(failures[0].TargetPeerId, Is.EqualTo(NetworkingConstants.BroadcastPeerId));
        Assert.That(failures[0].ErrorCode, Is.EqualTo("payload_too_large"));
    }

    /// <summary>
    ///     验证主机广播在 <see cref="SteamPeerTransport{TEnvelope}.PacketSendFailed" /> 回调内触发嵌套广播时，
    ///     外层广播不会清空或破坏对等体快照而静默跳过剩余在线对等体。
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public void NestedBroadcastInsidePacketSendFailedShouldDeliverToRemainingPeers(bool detailed)
    {
        var backendHost = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backendHost);
        Assert.That(host.StartHost(76561198000000031UL, maxClients: 3), Is.True);

        backendHost.EnqueueEvent(new SteamSocketEvent(10, 1, 76561198000000032UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        backendHost.EnqueueEvent(new SteamSocketEvent(10, 1, 76561198000000032UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        backendHost.EnqueueEvent(new SteamSocketEvent(11, 1, 76561198000000033UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        backendHost.EnqueueEvent(new SteamSocketEvent(11, 1, 76561198000000033UL, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll();

        backendHost.RejectedConnections.Add(10);
        List<PeerSendOutcome> outerOutcomes = [new(99, Succeeded: true, Error: null)];
        var nestedOutcomes = new List<PeerSendOutcome>();
        var nestedSent = false;
        host.PacketSendFailed += (_, _) =>
        {
            if (nestedSent)
            {
                return;
            }

            nestedSent = true;
            backendHost.RejectedConnections.Clear();
            if (detailed)
            {
                host.TryBroadcast("nested-alert", nestedOutcomes);
            }
            else
            {
                host.Send("nested-alert", NetworkingConstants.BroadcastPeerId, reliable: true);
            }
        };

        var result = detailed
            ? host.TryBroadcast("outer-frame", outerOutcomes)
            : host.TrySend("outer-frame", NetworkingConstants.BroadcastPeerId, reliable: true);

        Assert.That(nestedSent, Is.True);
        Assert.That(result, Is.EqualTo(new PeerSendResult(Succeeded: false, 11, 1, 1, "send_rejected")));
        if (detailed)
        {
            Assert.That(outerOutcomes, Is.EquivalentTo(
            [
                new PeerSendOutcome(2, Succeeded: false, "send_rejected"),
                new PeerSendOutcome(3, Succeeded: true, Error: null),
            ]));
            Assert.That(nestedOutcomes, Is.EquivalentTo(
            [
                new PeerSendOutcome(2, Succeeded: true, Error: null),
                new PeerSendOutcome(3, Succeeded: true, Error: null),
            ]));
        }

        var peer11Payloads = backendHost.SentMessages
            .Where(static sent => sent.Connection == 11)
            .Select(static sent => Encoding.UTF8.GetString(sent.Payload));

        Assert.That(peer11Payloads, Does.Contain("nested-alert"));
        Assert.That(peer11Payloads, Does.Contain("outer-frame"));
    }

    /// <summary>
    ///     验证主机在稳态无入站报文期间连续调用 <see cref="SteamPeerTransport{TEnvelope}.Poll" /> 保持零托管堆分配。
    /// </summary>
    [Test]
    [Category("PerformanceContract")]
    [NonParallelizable]
    public void HostPollSteadyStateShouldNotAllocatePeerSnapshotArrays()
    {
        var backendHost = new FakeSteamSocketsBackend();
        var backendClient = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backendHost);
        using var client = new SteamPeerTransport<string>(Utf8Codec, backendClient);

        ConnectPair(host, backendHost, client, backendClient, 76561198000000021UL, 76561198000000022UL);

        // 预热复用缓冲，随后校验稳态轮询零分配。
        for (var i = 0; i < 10; i++)
        {
            host.Poll(0.016);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 64; i++)
        {
            host.Poll(0.016);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero);
    }

    /// <summary>
    ///     验证满房主机在旧句柄尚未超时前收到同一远端 SteamID 的重连请求时，先驱逐陈旧已连接对等体并触发
    ///     <c>1004 / superseded_by_reconnect</c> 断连事件，再接受新连接并分配新对等体标识。
    /// </summary>
    /// <param name="maxClients">主机允许接入的最大客机数量（覆盖单客机与多客机满房场景）。</param>
    [TestCase(1)]
    [TestCase(2)]
    public void HostShouldEvictStaleConnectedPeerWhenSameSteamIdReconnectsAtCapacity(int maxClients)
    {
        const ulong hostSteamId = 76561198000000101UL;
        const ulong reconnectingSteamId = 76561198000000102UL;
        const ulong otherSteamId = 76561198000000103UL;

        var backend = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backend);
        Assert.That(host.StartHost(hostSteamId, maxClients), Is.True);

        EnqueueHostPeerHandshake(backend, 10, reconnectingSteamId);
        if (maxClients == 2)
        {
            EnqueueHostPeerHandshake(backend, 11, otherSteamId);
        }

        host.Poll();
        Assert.That(host.ConnectedPeers.Count, Is.EqualTo(maxClients));

        var timeline = new List<string>();
        var peerDisconnected = new List<PeerDisconnectedEventArgs>();
        var disconnected = new List<TransportDisconnectedEventArgs>();
        backend.OnAcceptConnection = handle => timeline.Add($"accept:{handle}");
        host.PeerDisconnected += (_, args) =>
        {
            peerDisconnected.Add(args);
            timeline.Add(FormatDisconnectTimeline("peer_disconnected", args.PeerId, args.TransportErrorCode, args.DiagnosticReason));
        };
        host.Disconnected += (_, args) =>
        {
            disconnected.Add(args);
            timeline.Add(FormatDisconnectTimeline("disconnected", args.PeerId, args.TransportErrorCode, args.DiagnosticReason));
        };
        host.PeerConnected += (_, args) =>
            timeline.Add(string.Create(CultureInfo.InvariantCulture, $"peer_connected:{args.PeerId}"));

        EnqueueHostPeerHandshake(backend, 20, reconnectingSteamId);
        host.Poll();

        var expectedNewPeerId = maxClients == 1 ? 3 : 4;
        AssertStaleEvictionSucceeded(
            host,
            backend,
            peerDisconnected,
            disconnected,
            timeline,
            expectedNewPeerId,
            reconnectingSteamId);

        // 随后到达的陈旧句柄断连通知不得重复上报断连，也不得清除新句柄的 SteamID 映射。
        backend.EnqueueEvent(new SteamSocketEvent(10, 1, reconnectingSteamId, SteamConnectionState.Connected, SteamConnectionState.ClosedByPeer, 5003, "stale_timeout"));
        host.Poll();

        Assert.That(peerDisconnected, Has.Count.EqualTo(1));
        Assert.That(disconnected, Has.Count.EqualTo(1));
        Assert.That(host.TryGetPeerSteamId(expectedNewPeerId, out var preservedSteamId), Is.True);
        Assert.That(preservedSteamId, Is.EqualTo(reconnectingSteamId));
    }

    private static void EnqueueHostPeerHandshake(FakeSteamSocketsBackend backend, uint handle, ulong remoteSteamId)
    {
        backend.EnqueueEvent(new SteamSocketEvent(handle, 1, remoteSteamId, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.EnqueueEvent(new SteamSocketEvent(handle, 1, remoteSteamId, SteamConnectionState.Connecting, SteamConnectionState.Connected));
    }

    private static string FormatDisconnectTimeline(string prefix, int? peerId, int? errorCode, string? reason)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{prefix}:{peerId}:{errorCode}:{reason}");
    }

    private static void AssertStaleEvictionSucceeded(
        SteamPeerTransport<string> host,
        FakeSteamSocketsBackend backend,
        List<PeerDisconnectedEventArgs> peerDisconnected,
        List<TransportDisconnectedEventArgs> disconnected,
        List<string> timeline,
        int expectedNewPeerId,
        ulong expectedSteamId)
    {
        Assert.Multiple(() =>
        {
            Assert.That(peerDisconnected, Has.Count.EqualTo(1));
            Assert.That(peerDisconnected[0].PeerId, Is.EqualTo(2));
            Assert.That(peerDisconnected[0].Reason, Is.EqualTo(PeerDisconnectReason.SupersededByReconnect));
            Assert.That(peerDisconnected[0].TransportErrorCode, Is.EqualTo(1004));
            Assert.That(peerDisconnected[0].DiagnosticReason, Is.EqualTo("superseded_by_reconnect"));

            Assert.That(disconnected, Has.Count.EqualTo(1));
            Assert.That(disconnected[0].PeerId, Is.EqualTo(2));
            Assert.That(disconnected[0].Reason, Is.EqualTo(PeerDisconnectReason.SupersededByReconnect));
            Assert.That(disconnected[0].TransportErrorCode, Is.EqualTo(1004));
            Assert.That(disconnected[0].DiagnosticReason, Is.EqualTo("superseded_by_reconnect"));

            Assert.That(
                timeline,
                Is.EqualTo(
                [
                    "peer_disconnected:2:1004:superseded_by_reconnect",
                    "disconnected:2:1004:superseded_by_reconnect",
                    "accept:20",
                    string.Create(CultureInfo.InvariantCulture, $"peer_connected:{expectedNewPeerId}"),
                ]));
            Assert.That(backend.ClosedConnectionDetails, Does.Contain((10u, 1004, "superseded_by_reconnect")));
            Assert.That(backend.ClosedConnectionDetails, Does.Not.Contain((20u, 1001, "room_full")));
            Assert.That(backend.AcceptedConnections, Does.Contain(20u));
            Assert.That(host.ConnectedPeers, Does.Contain(expectedNewPeerId));
            Assert.That(host.ConnectedPeers, Does.Not.Contain(2));
            Assert.That(host.TryGetPeerSteamId(2, out var evictedSteamId), Is.False);
            Assert.That(evictedSteamId, Is.EqualTo(0UL));
            Assert.That(host.TryGetPeerSteamId(expectedNewPeerId, out var newSteamId), Is.True);
            Assert.That(newSteamId, Is.EqualTo(expectedSteamId));
        });
    }

    /// <summary>
    ///     验证满房主机在待握手队列已满且同一远端 SteamID 重连时，先关闭陈旧待握手连接句柄并接受新连接。
    /// </summary>
    [Test]
    public void HostShouldEvictStalePendingConnectionWhenSameSteamIdReconnectsAtCapacity()
    {
        const ulong hostSteamId = 76561198000000111UL;
        const ulong clientSteamId = 76561198000000112UL;

        var backend = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backend);
        Assert.That(host.StartHost(hostSteamId, maxClients: 1), Is.True);

        var peerDisconnectedCount = 0;
        var disconnectedCount = 0;
        host.PeerDisconnected += (_, _) => peerDisconnectedCount++;
        host.Disconnected += (_, _) => disconnectedCount++;

        backend.EnqueueEvent(new SteamSocketEvent(10, 1, clientSteamId, SteamConnectionState.None, SteamConnectionState.Connecting));
        host.Poll();
        Assert.That(backend.AcceptedConnections, Is.EqualTo([10u]));
        Assert.That(host.ConnectedPeers, Is.Empty);

        backend.EnqueueEvent(new SteamSocketEvent(20, 1, clientSteamId, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.EnqueueEvent(new SteamSocketEvent(20, 1, clientSteamId, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll();

        Assert.Multiple(() =>
        {
            Assert.That(peerDisconnectedCount, Is.EqualTo(0));
            Assert.That(disconnectedCount, Is.EqualTo(0));
            Assert.That(backend.ClosedConnectionDetails, Does.Contain((10u, 1004, "superseded_by_reconnect")));
            Assert.That(backend.ClosedConnectionDetails, Does.Not.Contain((20u, 1001, "room_full")));
            Assert.That(backend.AcceptedConnections, Is.EqualTo([10u, 20u]));
            Assert.That(host.ConnectedPeers, Is.EqualTo([2]));
            Assert.That(host.TryGetPeerSteamId(2, out var resolvedSteamId), Is.True);
            Assert.That(resolvedSteamId, Is.EqualTo(clientSteamId));
        });
    }

    /// <summary>
    ///     验证满房主机在收到不同远端 SteamID 的入站连接时，仍以 <c>1001 / room_full</c> 拒绝且不影响现有对等体。
    /// </summary>
    [Test]
    public void HostAtCapacityShouldRejectDifferentSteamIdWithRoomFull()
    {
        const ulong hostSteamId = 76561198000000121UL;
        const ulong existingSteamId = 76561198000000122UL;
        const ulong intruderSteamId = 76561198000000123UL;

        var backend = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backend);
        Assert.That(host.StartHost(hostSteamId, maxClients: 1), Is.True);

        var peerDisconnectedCount = 0;
        host.PeerDisconnected += (_, _) => peerDisconnectedCount++;

        backend.EnqueueEvent(new SteamSocketEvent(10, 1, existingSteamId, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.EnqueueEvent(new SteamSocketEvent(10, 1, existingSteamId, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll();

        backend.EnqueueEvent(new SteamSocketEvent(11, 1, intruderSteamId, SteamConnectionState.None, SteamConnectionState.Connecting));
        host.Poll();

        Assert.Multiple(() =>
        {
            Assert.That(peerDisconnectedCount, Is.EqualTo(0));
            Assert.That(backend.AcceptedConnections, Is.EqualTo([10u]));
            Assert.That(backend.ClosedConnectionDetails, Does.Contain((11u, 1001, "room_full")));
            Assert.That(host.ConnectedPeers, Is.EqualTo([2]));
            Assert.That(host.TryGetPeerSteamId(2, out var resolvedSteamId), Is.True);
            Assert.That(resolvedSteamId, Is.EqualTo(existingSteamId));
        });
    }

    /// <summary>
    ///     验证主机模式下 <see cref="SteamPeerTransport{TEnvelope}.TryGetPeerSteamId" /> 在待握手、已连接、
    ///     主动断开与冲刷断开生命周期中的返回值契约。
    /// </summary>
    [Test]
    public void TryGetPeerSteamIdShouldReflectHostPeerLifecycle()
    {
        const ulong hostSteamId = 76561198000000131UL;
        const ulong clientSteamIdA = 76561198000000132UL;
        const ulong clientSteamIdB = 76561198000000133UL;

        var backendHost = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backendHost);
        Assert.That(host.StartHost(hostSteamId, maxClients: 3), Is.True);

        // 待握手阶段尚未分配已连接对等体，查询应返回 false。
        backendHost.EnqueueEvent(new SteamSocketEvent(10, 1, clientSteamIdA, SteamConnectionState.None, SteamConnectionState.Connecting));
        host.Poll();
        Assert.That(host.TryGetPeerSteamId(2, out _), Is.False);

        backendHost.EnqueueEvent(new SteamSocketEvent(10, 1, clientSteamIdA, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        EnqueueHostPeerHandshake(backendHost, 11, clientSteamIdB);
        host.Poll();

        Assert.Multiple(() =>
        {
            Assert.That(host.TryGetPeerSteamId(2, out var resolvedA), Is.True);
            Assert.That(resolvedA, Is.EqualTo(clientSteamIdA));
            Assert.That(host.TryGetPeerSteamId(3, out var resolvedB), Is.True);
            Assert.That(resolvedB, Is.EqualTo(clientSteamIdB));
            Assert.That(host.TryGetPeerSteamId(NetworkingConstants.HostPeerId, out var hostSelf), Is.False);
            Assert.That(hostSelf, Is.EqualTo(0UL));
            Assert.That(host.TryGetPeerSteamId(99, out var unknownPeer), Is.False);
            Assert.That(unknownPeer, Is.EqualTo(0UL));
        });

        host.DisconnectPeer(2);
        Assert.That(host.TryGetPeerSteamId(2, out var afterDisconnectA), Is.False);
        Assert.That(afterDisconnectA, Is.EqualTo(0UL));
        Assert.That(host.TryGetPeerSteamId(3, out _), Is.True);

        host.DisconnectPeerAfterFlush(3);
        Assert.That(host.TryGetPeerSteamId(3, out var afterFlushB), Is.False);
        Assert.That(afterFlushB, Is.EqualTo(0UL));
    }

    /// <summary>
    ///     验证客机模式下 <see cref="SteamPeerTransport{TEnvelope}.TryGetPeerSteamId" /> 在握手前后及关闭传输后的返回值契约。
    /// </summary>
    [Test]
    public void TryGetPeerSteamIdShouldReflectClientHostLifecycle()
    {
        const ulong hostSteamId = 76561198000000134UL;

        var backendClient = new FakeSteamSocketsBackend();
        using var client = new SteamPeerTransport<string>(Utf8Codec, backendClient);
        Assert.That(client.JoinHost(hostSteamId), Is.True);
        Assert.That(client.TryGetPeerSteamId(NetworkingConstants.HostPeerId, out _), Is.False);

        backendClient.EnqueueEvent(new SteamSocketEvent(1, 0, hostSteamId, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        client.Poll();

        Assert.Multiple(() =>
        {
            Assert.That(client.TryGetPeerSteamId(NetworkingConstants.HostPeerId, out var resolvedHost), Is.True);
            Assert.That(resolvedHost, Is.EqualTo(hostSteamId));
            Assert.That(client.TryGetPeerSteamId(2, out var invalidClientPeer), Is.False);
            Assert.That(invalidClientPeer, Is.EqualTo(0UL));
        });

        client.Close();
        Assert.That(client.TryGetPeerSteamId(NetworkingConstants.HostPeerId, out var afterClientClose), Is.False);
        Assert.That(afterClientClose, Is.EqualTo(0UL));
    }

    /// <summary>
    ///     验证 Connecting 阶段未携带远端 SteamID 而 Connected 阶段补齐时，
    ///     <see cref="SteamPeerTransport{TEnvelope}.TryGetPeerSteamId" /> 在 <see cref="SteamPeerTransport{TEnvelope}.PeerConnected" />
    ///     回调及后续查询中均可返回补填的 SteamID。
    /// </summary>
    [Test]
    public void TryGetPeerSteamIdShouldBackfillSteamIdArrivingOnConnectedEvent()
    {
        const ulong hostSteamId = 76561198000000135UL;
        const ulong clientSteamId = 76561198000000136UL;

        var backend = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backend);
        Assert.That(host.StartHost(hostSteamId, maxClients: 2), Is.True);

        ulong observedInCallback = 0;
        host.PeerConnected += (_, args) =>
        {
            if (host.TryGetPeerSteamId(args.PeerId, out var resolved))
            {
                observedInCallback = resolved;
            }
        };

        backend.EnqueueEvent(new SteamSocketEvent(11, 1, 0UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.EnqueueEvent(new SteamSocketEvent(11, 1, clientSteamId, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll();

        Assert.Multiple(() =>
        {
            Assert.That(observedInCallback, Is.EqualTo(clientSteamId));
            Assert.That(host.TryGetPeerSteamId(2, out var resolvedSteamId), Is.True);
            Assert.That(resolvedSteamId, Is.EqualTo(clientSteamId));
        });

        backend.EnqueueEvent(new SteamSocketEvent(11, 1, clientSteamId, SteamConnectionState.Connected, SteamConnectionState.ClosedByPeer));
        host.Poll();
        Assert.That(host.TryGetPeerSteamId(2, out var afterRemoteClose), Is.False);
        Assert.That(afterRemoteClose, Is.EqualTo(0UL));
    }

    /// <summary>
    ///     验证客机建连被主机以 <c>1001 / room_full</c> 拒绝时，断连事件完整透传底层错误码与诊断原因。
    /// </summary>
    [Test]
    public void ClientDisconnectShouldPropagateRoomFullErrorCodeAndDiagnosticReason()
    {
        var backend = new FakeSteamSocketsBackend();
        using var client = new SteamPeerTransport<string>(Utf8Codec, backend);

        TransportDisconnectedEventArgs? disconnected = null;
        client.Disconnected += (_, args) => disconnected = args;

        Assert.That(client.JoinHost(76561198000000141UL), Is.True);
        backend.EnqueueEvent(new SteamSocketEvent(
            1,
            0,
            76561198000000141UL,
            SteamConnectionState.Connecting,
            SteamConnectionState.ClosedByPeer,
            1001,
            "room_full"));
        client.Poll();

        Assert.Multiple(() =>
        {
            Assert.That(disconnected, Is.Not.Null);
            Assert.That(disconnected!.Reason, Is.EqualTo(PeerDisconnectReason.RoomFull));
            Assert.That(disconnected.PeerId, Is.Null);
            Assert.That(disconnected.TransportErrorCode, Is.EqualTo(1001));
            Assert.That(disconnected.DiagnosticReason, Is.EqualTo("room_full"));
            Assert.That(client.IsActive, Is.False);
            Assert.That(client.IsConnected, Is.False);
            Assert.That(client.CanReconnect, Is.True);
        });
    }

    /// <summary>
    ///     验证驱逐陈旧连接触发断连回调时若订阅方重入调用 <see cref="SteamPeerTransport{TEnvelope}.Close" /> 或
    ///     <see cref="SteamPeerTransport{TEnvelope}.Dispose" />，传输不会抛出异常且不会接受新的入站连接。
    /// </summary>
    /// <param name="disposeInHandler">为 <see langword="true" /> 时在回调中释放传输，否则仅关闭套接字。</param>
    [TestCase(false)]
    [TestCase(true)]
    public void HostShouldNotAcceptReconnectWhenEvictionHandlerClosesOrDisposesTransport(bool disposeInHandler)
    {
        const ulong hostSteamId = 76561198000000151UL;
        const ulong clientSteamId = 76561198000000152UL;

        var backend = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backend);
        Assert.That(host.StartHost(hostSteamId, maxClients: 1), Is.True);

        backend.EnqueueEvent(new SteamSocketEvent(10, 1, clientSteamId, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.EnqueueEvent(new SteamSocketEvent(10, 1, clientSteamId, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll();

        var evictionObserved = false;
        host.PeerDisconnected += (_, args) =>
        {
            evictionObserved = args.TransportErrorCode == 1004 &&
                               string.Equals(args.DiagnosticReason, "superseded_by_reconnect", StringComparison.Ordinal);
            if (disposeInHandler)
            {
                host.Dispose();
            }
            else
            {
                host.Close();
            }
        };

        backend.EnqueueEvent(new SteamSocketEvent(20, 1, clientSteamId, SteamConnectionState.None, SteamConnectionState.Connecting));
        Assert.That(() => host.Poll(), Throws.Nothing);

        Assert.Multiple(() =>
        {
            Assert.That(evictionObserved, Is.True);
            Assert.That(backend.ClosedConnectionDetails, Does.Contain((10u, 1004, "superseded_by_reconnect")));
            Assert.That(backend.AcceptedConnections, Is.EqualTo([10u]));
            Assert.That(host.IsActive, Is.False);
            Assert.That(host.ConnectedPeers, Is.Empty);
            Assert.That(host.TryGetPeerSteamId(2, out _), Is.False);
        });
    }

    /// <summary>
    ///     验证满房主机在待握手句柄被同一远端 SteamID 的新连接驱逐后，事件队列中滞后的旧句柄
    ///     <see cref="SteamConnectionState.Connected" /> 不会复活旧句柄，且新句柄正常建立唯一对等体连接。
    /// </summary>
    [Test]
    public void HostShouldIgnoreQueuedConnectedEventForEvictedPendingHandle()
    {
        const ulong hostSteamId = 76561198000000161UL;
        const ulong clientSteamId = 76561198000000162UL;

        var backend = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backend);
        Assert.That(host.StartHost(hostSteamId, maxClients: 1), Is.True);

        var connectedPeers = new List<int>();
        var disconnectedCount = 0;
        host.PeerConnected += (_, args) => connectedPeers.Add(args.PeerId);
        host.PeerDisconnected += (_, _) => disconnectedCount++;

        backend.EnqueueEvent(new SteamSocketEvent(10, 1, clientSteamId, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.EnqueueEvent(new SteamSocketEvent(20, 1, clientSteamId, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.EnqueueEvent(new SteamSocketEvent(10, 1, clientSteamId, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        backend.EnqueueEvent(new SteamSocketEvent(20, 1, clientSteamId, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll();

        host.Send("ping-new-handle", targetPeerId: 2, reliable: true);
        backend.EnqueueEvent(new SteamSocketEvent(10, 1, clientSteamId, SteamConnectionState.Connected, SteamConnectionState.ClosedByPeer, 5003, "stale_close"));
        host.Poll();

        Assert.Multiple(() =>
        {
            Assert.That(connectedPeers, Is.EqualTo([2]));
            Assert.That(disconnectedCount, Is.EqualTo(0));
            Assert.That(host.ConnectedPeers, Is.EqualTo([2]));
            Assert.That(host.TryGetPeerSteamId(2, out var resolvedSteamId), Is.True);
            Assert.That(resolvedSteamId, Is.EqualTo(clientSteamId));
            Assert.That(backend.ClosedConnectionDetails, Is.EqualTo([(10u, 1004, "superseded_by_reconnect")]));
            Assert.That(backend.SentMessages, Has.Count.EqualTo(1));
            Assert.That(backend.SentMessages[0].Connection, Is.EqualTo(20u));
        });
    }

    /// <summary>
    ///     验证当新连接在 Connecting 阶段未携带 SteamID 而于 Connected 阶段补填且与现有在线对等体同属一个 SteamID 时，
    ///     主机同样先驱逐陈旧连接并触发 <c>1004 / superseded_by_reconnect</c> 断连事件，再将新连接提升为在线对等体。
    /// </summary>
    [Test]
    public void HostShouldEvictStaleConnectedPeerWhenSameSteamIdArrivesOnConnectedBackfill()
    {
        const ulong hostSteamId = 76561198000000171UL;
        const ulong clientSteamId = 76561198000000172UL;

        var backend = new FakeSteamSocketsBackend();
        using var host = new SteamPeerTransport<string>(Utf8Codec, backend);
        Assert.That(host.StartHost(hostSteamId, maxClients: 2), Is.True);

        EnqueueHostPeerHandshake(backend, 10, clientSteamId);
        host.Poll();

        var timeline = new List<string>();
        host.PeerDisconnected += (_, args) =>
            timeline.Add(FormatDisconnectTimeline("peer_disconnected", args.PeerId, args.TransportErrorCode, args.DiagnosticReason));
        host.PeerConnected += (_, args) =>
            timeline.Add(string.Create(CultureInfo.InvariantCulture, $"peer_connected:{args.PeerId}"));

        backend.EnqueueEvent(new SteamSocketEvent(20, 1, 0UL, SteamConnectionState.None, SteamConnectionState.Connecting));
        backend.EnqueueEvent(new SteamSocketEvent(20, 1, clientSteamId, SteamConnectionState.Connecting, SteamConnectionState.Connected));
        host.Poll();

        Assert.Multiple(() =>
        {
            Assert.That(timeline, Is.EqualTo(["peer_disconnected:2:1004:superseded_by_reconnect", "peer_connected:3"]));
            Assert.That(backend.ClosedConnectionDetails, Does.Contain((10u, 1004, "superseded_by_reconnect")));
            Assert.That(host.ConnectedPeers, Is.EqualTo([3]));
            Assert.That(host.TryGetPeerSteamId(2, out var evictedSteamId), Is.False);
            Assert.That(evictedSteamId, Is.EqualTo(0UL));
            Assert.That(host.TryGetPeerSteamId(3, out var activeSteamId), Is.True);
            Assert.That(activeSteamId, Is.EqualTo(clientSteamId));
        });
    }
}
