// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     承载 <see cref="SteamPeerTransport{TEnvelope}" /> 的出站发送、广播与主动断开对等体逻辑。
/// </summary>
public sealed partial class SteamPeerTransport<TEnvelope>
{
    /// <inheritdoc />
    public PeerSendResult TrySend(
        TEnvelope envelope,
        int targetPeerId = NetworkingConstants.BroadcastPeerId,
        bool reliable = true) =>
        TrySendCore(envelope, targetPeerId, reliable, outcomes: null);

    /// <inheritdoc />
    public PeerSendResult TryBroadcast(TEnvelope envelope, ICollection<PeerSendOutcome> outcomes, bool reliable = true)
    {
        ArgumentNullException.ThrowIfNull(outcomes);
        if (outcomes.IsReadOnly)
        {
            throw new ArgumentException("Broadcast outcomes must be writable.", nameof(outcomes));
        }

        outcomes.Clear();
        return TrySendCore(envelope, NetworkingConstants.BroadcastPeerId, reliable, outcomes);
    }

    /// <inheritdoc />
    public void Send(
        TEnvelope envelope,
        int targetPeerId = NetworkingConstants.BroadcastPeerId,
        bool reliable = true)
    {
        _ = TrySend(envelope, targetPeerId, reliable);
    }

    private PeerSendResult TrySendCore(
        TEnvelope envelope,
        int targetPeerId,
        bool reliable,
        ICollection<PeerSendOutcome>? outcomes)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        if (_disposed || !IsActive)
        {
            return PeerSendResult.NotSent("transport_inactive");
        }

        if (_isHost)
        {
            return SendFromHost(envelope, targetPeerId, reliable, outcomes);
        }

        return outcomes is null
            ? SendFromClient(envelope, reliable)
            : PeerSendResult.NotSent("not_host");
    }

    private PeerSendResult SendFromClient(TEnvelope envelope, bool reliable)
    {
        if (!_wasConnected || _clientConnection == 0)
        {
            return PeerSendResult.NotSent("not_connected");
        }

        if (!_codec.TryEncode(envelope, out var clientBytes, out var encodeError))
        {
            var err = encodeError ?? "encode_failed";
            PacketSendFailed?.Invoke(
                this,
                new PeerPacketSendFailedEventArgs(
                    NetworkingConstants.HostPeerId,
                    0,
                    reliable,
                    err));
            return PeerSendResult.EncodeFailed(err);
        }

        var clientReliable = reliable || clientBytes.Length > _options.ReliableUpgradeThresholdBytes;
        if (!_backend.TrySendMessage(_clientConnection, clientBytes, clientReliable, out var sendError))
        {
            var err = sendError ?? "send_rejected";
            PacketSendFailed?.Invoke(
                this,
                new PeerPacketSendFailedEventArgs(
                    NetworkingConstants.HostPeerId,
                    clientBytes.Length,
                    clientReliable,
                    err));
            return new PeerSendResult(Succeeded: false, clientBytes.Length, 0, 1, err);
        }

        return new PeerSendResult(Succeeded: true, clientBytes.Length, 1, 0);
    }

    private PeerSendResult SendFromHost(
        TEnvelope envelope,
        int targetPeerId,
        bool reliable,
        ICollection<PeerSendOutcome>? outcomes)
    {
        if (_connectedPeers.Count == 0)
        {
            return PeerSendResult.NotSent("no_connected_peers");
        }

        if (targetPeerId > 0 && !_peerToConn.ContainsKey(targetPeerId))
        {
            return PeerSendResult.NotSent("peer_not_connected");
        }

        if (!_codec.TryEncode(envelope, out var hostBytes, out var encodeError))
        {
            var err = encodeError ?? "encode_failed";
            PacketSendFailed?.Invoke(
                this,
                new PeerPacketSendFailedEventArgs(
                    targetPeerId,
                    0,
                    reliable,
                    err));
            return PeerSendResult.EncodeFailed(err);
        }

        var hostReliable = reliable || hostBytes.Length > _options.ReliableUpgradeThresholdBytes;
        return targetPeerId > 0
            ? SendFromHostToPeer(targetPeerId, hostBytes, hostReliable)
            : BroadcastFromHost(hostBytes, hostReliable, outcomes);
    }

    private PeerSendResult SendFromHostToPeer(int targetPeerId, byte[] hostBytes, bool hostReliable)
    {
        if (!_peerToConn.TryGetValue(targetPeerId, out var conn))
        {
            return PeerSendResult.NotSent("peer_not_connected");
        }

        if (!_backend.TrySendMessage(conn, hostBytes, hostReliable, out var sendError))
        {
            var err = sendError ?? "send_rejected";
            PacketSendFailed?.Invoke(
                this,
                new PeerPacketSendFailedEventArgs(
                    targetPeerId,
                    hostBytes.Length,
                    hostReliable,
                    err));
            return new PeerSendResult(Succeeded: false, hostBytes.Length, 0, 1, err);
        }

        return new PeerSendResult(Succeeded: true, hostBytes.Length, 1, 0);
    }

    private PeerSendResult BroadcastFromHost(
        byte[] hostBytes,
        bool hostReliable,
        ICollection<PeerSendOutcome>? outcomes)
    {
        var sentCount = 0;
        var failedCount = 0;
        string? firstError = null;
        var usingSharedScratch = !_broadcastScratchInUse;
        var snapshot = usingSharedScratch
            ? _broadcastScratch
            : new List<KeyValuePair<int, uint>>(_peerToConn.Count);
        if (usingSharedScratch)
        {
            _broadcastScratchInUse = true;
            snapshot.Clear();
        }

        foreach (var pair in _peerToConn)
        {
            snapshot.Add(pair);
        }

        try
        {
            for (var index = 0; index < snapshot.Count; index++)
            {
                var (peerId, conn) = snapshot[index];
                if (!_peerToConn.TryGetValue(peerId, out var activeConn) || activeConn != conn)
                {
                    continue;
                }

                if (!_backend.TrySendMessage(conn, hostBytes, hostReliable, out var sendError))
                {
                    var err = sendError ?? "send_rejected";
                    failedCount++;
                    firstError ??= err;
                    outcomes?.Add(new PeerSendOutcome(peerId, Succeeded: false, err));
                    PacketSendFailed?.Invoke(
                        this,
                        new PeerPacketSendFailedEventArgs(
                            peerId,
                            hostBytes.Length,
                            hostReliable,
                            err));
                }
                else
                {
                    sentCount++;
                    outcomes?.Add(new PeerSendOutcome(peerId, Succeeded: true, Error: null));
                }
            }
        }
        finally
        {
            if (usingSharedScratch)
            {
                snapshot.Clear();
                _broadcastScratchInUse = false;
            }
        }

        return new PeerSendResult(failedCount == 0 && sentCount > 0, hostBytes.Length, sentCount, failedCount, firstError);
    }

    /// <inheritdoc />
    public void DisconnectPeer(int peerId, bool force = false)
    {
        if (_disposed || !_isHost || !_peerToConn.Remove(peerId, out var conn))
        {
            return;
        }

        _connToPeer.Remove(conn);
        UntrackConnectionSteamId(conn);
        _deferredInbound.Remove(conn);
        RemoveConnectionTelemetry(conn);
        _connectedPeers.Remove(peerId);
        _connectedPeersSnapshot = null;
        _wasConnected = _connectedPeers.Count > 0;
        TrackEvictedConnection(conn);
        _pendingLocalDisconnects.Enqueue(peerId);
        _backend.CloseConnection(conn, 1000, "peer_disconnected", enableLinger: !force);
    }

    /// <inheritdoc />
    public void DisconnectPeerAfterFlush(int peerId)
    {
        if (_disposed || !_isHost || !_peerToConn.Remove(peerId, out var conn))
        {
            return;
        }

        _connToPeer.Remove(conn);
        UntrackConnectionSteamId(conn);
        _deferredInbound.Remove(conn);
        RemoveConnectionTelemetry(conn);
        _connectedPeers.Remove(peerId);
        _connectedPeersSnapshot = null;
        _wasConnected = _connectedPeers.Count > 0;
        TrackEvictedConnection(conn);
        _pendingLocalDisconnects.Enqueue(peerId);
        _backend.FlushMessages(conn);
        _backend.CloseConnection(conn, 1000, "peer_disconnected_flush", enableLinger: true);
    }
}
