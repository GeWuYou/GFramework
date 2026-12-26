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
    ///     验证异步大厅取消状态机在取消优先与提交优先两种竞态顺序下均保持互斥所有权，避免遗留幽灵大厅。
    /// </summary>
    [Test]
    public void LobbyOperationCancellationState_ShouldMutuallyExcludeCommitAndCancellation()
    {
        var cancelFirst = new SteamworksPlatform.LobbyOperationCancellationState();
        Assert.That(cancelFirst.CancelAndTakeCommittedLobby(), Is.EqualTo(0UL));
        var committed = false;
        Assert.That(cancelFirst.TryCommitLobby(9001UL, () => committed = true), Is.False);
        Assert.That(committed, Is.False);

        var commitFirst = new SteamworksPlatform.LobbyOperationCancellationState();
        Assert.That(commitFirst.TryCommitLobby(9002UL, () => committed = true), Is.True);
        Assert.That(committed, Is.True);
        Assert.That(commitFirst.CancelAndTakeCommittedLobby(), Is.EqualTo(9002UL));
        Assert.That(commitFirst.CancelAndTakeCommittedLobby(), Is.EqualTo(0UL));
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
