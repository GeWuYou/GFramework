// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     承载 <see cref="SteamPeerTransport{TEnvelope}" /> 的连接超时检测、入站轮询、延迟队列与解码派发逻辑。
/// </summary>
public sealed partial class SteamPeerTransport<TEnvelope>
{
    private bool TryHandleConnectTimeout(double deltaSeconds)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds <= 0.0)
        {
            return false;
        }

        _connectingElapsed += deltaSeconds;
        if (_connectingElapsed < _options.ConnectTimeoutSeconds)
        {
            return false;
        }

        var timedOut = _clientConnection;
        _clientConnection = 0;
        _connectingElapsed = 0.0;
        _remotePeerId = null;
        _backend.CloseConnection(timedOut, 1002, "connect_timeout", enableLinger: false);
        Disconnected?.Invoke(
            this,
            new TransportDisconnectedEventArgs(PeerDisconnectReason.ConnectTimeout, _options.ConnectTimeoutDetail));
        return true;
    }

    private void PumpInboundMessages()
    {
        var remainingBudget = _options.MaxPacketsPerPoll > 0 ? _options.MaxPacketsPerPoll : int.MaxValue;
        if (_isHost)
        {
            if (_connToPeer.Count == 0)
            {
                return;
            }

            var usingSharedScratch = !_pollScratchInUse;
            var snapshot = usingSharedScratch
                ? _pollScratch
                : new List<KeyValuePair<uint, int>>(_connToPeer.Count);
            if (usingSharedScratch)
            {
                _pollScratchInUse = true;
                snapshot.Clear();
            }

            foreach (var pair in _connToPeer)
            {
                snapshot.Add(pair);
            }

            try
            {
                // 轮询起始游标按帧轮转，避免高吞吐单对等体在 MaxPacketsPerPoll 限额下饿死其余对等体。
                var start = _hostPollStartIndex % snapshot.Count;
                _hostPollStartIndex = (start + 1) % snapshot.Count;
                for (var offset = 0; offset < snapshot.Count && remainingBudget > 0; offset++)
                {
                    var (conn, peerId) = snapshot[(start + offset) % snapshot.Count];
                    if (_disposed || !_connToPeer.ContainsKey(conn))
                    {
                        continue;
                    }

                    DrainConnectionMessages(conn, peerId, ref remainingBudget);
                }
            }
            finally
            {
                if (usingSharedScratch)
                {
                    snapshot.Clear();
                    _pollScratchInUse = false;
                }
            }

            return;
        }

        if (_wasConnected && _clientConnection != 0 && remainingBudget > 0)
        {
            DrainConnectionMessages(_clientConnection, NetworkingConstants.HostPeerId, ref remainingBudget);
        }
    }

    private bool IsConnectionStillActive(uint connection)
    {
        if (_disposed || !IsActive || connection == 0)
        {
            return false;
        }

        return _isHost ? _connToPeer.ContainsKey(connection) : _clientConnection == connection;
    }

    private void DrainConnectionMessages(uint connection, int senderPeerId, ref int remainingBudget)
    {
        var budget = remainingBudget;

        // 先派发上次轮询因预算受限而暂存的入站报文，确保可靠报文不会被丢弃；
        // 若回调内主动断开该对等体，则立即中止继续派发其剩余报文。
        if (_deferredInbound.TryGetValue(connection, out var deferred))
        {
            while (budget > 0 && deferred.Count > 0 && IsConnectionStillActive(connection))
            {
                budget--;
                DeliverPacket(senderPeerId, deferred.Dequeue());
            }

            if (deferred.Count == 0 || !IsConnectionStillActive(connection))
            {
                _deferredInbound.Remove(connection);
            }
        }

        if (budget <= 0 || !IsConnectionStillActive(connection))
        {
            remainingBudget = budget;
            return;
        }

        var prevConnection = _activeDrainConnection;
        var prevSenderPeerId = _activeDrainSenderPeerId;
        var prevBudget = _activeDrainBudget;
        var prevEnforceBudget = _activeDrainEnforceBudget;
        _activeDrainConnection = connection;
        _activeDrainSenderPeerId = senderPeerId;
        _activeDrainBudget = budget;
        _activeDrainEnforceBudget = true;
        try
        {
            var receiveLimit = _options.MaxPacketsPerPoll > 0 ? budget : 0;
            _backend.ReceiveMessages(connection, receiveLimit, _receivePayloadCallback);
        }
        finally
        {
            remainingBudget = _activeDrainBudget;
            _activeDrainConnection = prevConnection;
            _activeDrainSenderPeerId = prevSenderPeerId;
            _activeDrainBudget = prevBudget;
            _activeDrainEnforceBudget = prevEnforceBudget;
        }
    }

    private void DrainAllConnectionMessagesBeforeDisconnect(uint connection, int senderPeerId)
    {
        if (_deferredInbound.Remove(connection, out var deferred))
        {
            while (deferred.Count > 0 && IsConnectionStillActive(connection))
            {
                DeliverPacket(senderPeerId, deferred.Dequeue());
            }
        }

        var prevConnection = _activeDrainConnection;
        var prevSenderPeerId = _activeDrainSenderPeerId;
        var prevBudget = _activeDrainBudget;
        var prevEnforceBudget = _activeDrainEnforceBudget;
        _activeDrainConnection = connection;
        _activeDrainSenderPeerId = senderPeerId;
        _activeDrainBudget = 0;
        _activeDrainEnforceBudget = false;
        try
        {
            _backend.ReceiveAllPendingMessages(connection, _receivePayloadCallback);
        }
        finally
        {
            _activeDrainConnection = prevConnection;
            _activeDrainSenderPeerId = prevSenderPeerId;
            _activeDrainBudget = prevBudget;
            _activeDrainEnforceBudget = prevEnforceBudget;
        }
    }

    private void OnInboundPayloadReceived(byte[] payload)
    {
        var connection = _activeDrainConnection;
        if (!IsConnectionStillActive(connection))
        {
            return;
        }

        RecordPacketReceivedTelemetry(connection);

        if (!_activeDrainEnforceBudget)
        {
            DeliverPacket(_activeDrainSenderPeerId, payload);
            return;
        }

        if (_activeDrainBudget > 0)
        {
            _activeDrainBudget--;
            DeliverPacket(_activeDrainSenderPeerId, payload);
        }
        else if (payload is { Length: > 0 })
        {
            EnqueueDeferredInbound(connection, payload);
        }
    }

    private void EnqueueDeferredInbound(uint connection, byte[] payload)
    {
        if (!_deferredInbound.TryGetValue(connection, out var queue))
        {
            queue = new Queue<byte[]>();
            _deferredInbound[connection] = queue;
        }

        if (queue.Count >= _options.MaxDeferredInboundPacketsPerPeer)
        {
            HandleDeferredInboundOverflow(connection);
            return;
        }

        queue.Enqueue(payload);
    }

    private void HandleDeferredInboundOverflow(uint connection)
    {
        _deferredInbound.Remove(connection);
        RemoveConnectionTelemetry(connection);
        if (_isHost)
        {
            if (!_connToPeer.Remove(connection, out var peerId))
            {
                return;
            }

            _peerToConn.Remove(peerId);
            UntrackConnectionSteamId(connection);
            _connectedPeers.Remove(peerId);
            _connectedPeersSnapshot = null;
            _wasConnected = _connectedPeers.Count > 0;
            TrackEvictedConnection(connection);
            _backend.CloseConnection(
                connection,
                InboundQueueOverflowReasonCode,
                InboundQueueOverflowReason,
                enableLinger: false);
            RaiseHostPeerDisconnected(peerId, InboundQueueOverflowReasonCode, InboundQueueOverflowReason);
            return;
        }

        if (_clientConnection != connection)
        {
            return;
        }

        _clientConnection = 0;
        _wasConnected = false;
        _connectingElapsed = 0.0;
        _remotePeerId = null;
        _backend.CloseConnection(
            connection,
            InboundQueueOverflowReasonCode,
            InboundQueueOverflowReason,
            enableLinger: false);
        Disconnected?.Invoke(
            this,
            new TransportDisconnectedEventArgs(
                PeerDisconnectReason.InboundQueueOverflow,
                _options.HostDisconnectedDetail,
                NetworkingConstants.HostPeerId,
                InboundQueueOverflowReasonCode,
                InboundQueueOverflowReason));
    }

    private void DeliverPacket(int senderPeerId, byte[] payload)
    {
        if (_disposed || !IsActive || payload is null || payload.Length == 0)
        {
            return;
        }

        if (_codec.TryDecode(payload, out var envelope, out var error) && envelope is not null)
        {
            MessageReceived?.Invoke(this, new PeerMessageReceivedEventArgs<TEnvelope>(senderPeerId, envelope, payload.Length));
        }
        else
        {
            MessageDecodeFailed?.Invoke(
                this,
                new PeerMessageDecodeFailedEventArgs(senderPeerId, error ?? "decode_failed", payload.Length));
        }
    }
}
