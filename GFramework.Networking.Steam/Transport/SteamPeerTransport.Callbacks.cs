// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Linq;
using System.Runtime.ExceptionServices;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     承载 <see cref="SteamPeerTransport{TEnvelope}" /> 的套接字状态事件回调、连接跟踪与资源关闭逻辑。
/// </summary>
public sealed partial class SteamPeerTransport<TEnvelope>
{
    private void HandleSocketEvent(SteamSocketEvent socketEvent)
    {
        if (_disposed || !IsActive)
        {
            return;
        }

        if (_isHost)
        {
            HandleHostEvent(socketEvent);
        }
        else
        {
            HandleClientEvent(socketEvent);
        }
    }

    private void HandleHostEvent(SteamSocketEvent socketEvent)
    {
        if (socketEvent.ListenSocketHandle != 0 && socketEvent.ListenSocketHandle != _listenSocket)
        {
            return;
        }

        if (socketEvent.ListenSocketHandle == 0 &&
            !_pendingConnections.ContainsKey(socketEvent.ConnectionHandle) &&
            !_connToPeer.ContainsKey(socketEvent.ConnectionHandle) &&
            !_evictedConnections.ContainsKey(socketEvent.ConnectionHandle))
        {
            return;
        }

        switch (socketEvent.NewState)
        {
            case SteamConnectionState.Connecting:
                HandleHostConnecting(socketEvent);
                break;
            case SteamConnectionState.Connected:
                HandleHostConnected(socketEvent);
                break;
            case SteamConnectionState.ClosedByPeer:
            case SteamConnectionState.ProblemDetectedLocally:
                HandleHostDisconnected(socketEvent);
                break;
        }
    }

    private void HandleHostConnecting(SteamSocketEvent socketEvent)
    {
        var connectionHandle = socketEvent.ConnectionHandle;
        if (_connToPeer.ContainsKey(connectionHandle) || _pendingConnections.ContainsKey(connectionHandle))
        {
            return;
        }

        // 若后端复用了曾被驱逐的连接句柄，新的 Connecting 事件代表全新的入站连接生命周期。
        UntrackEvictedConnection(connectionHandle);

        // 当同一远端 SteamID 在主机感知旧句柄超时前发起重连时，必须先驱逐旧连接再校验名额上限，
        // 避免满房主机因陈旧句柄占坑而以 room_full 拒绝原对等体重连。
        if (!TryEvictStaleConnectionForSteamId(socketEvent))
        {
            return;
        }

        if (_connectedPeers.Count + _pendingConnections.Count >= _maxClients)
        {
            _backend.CloseConnection(connectionHandle, 1001, "room_full", enableLinger: false);
            return;
        }

        if (!_backend.AcceptConnection(connectionHandle))
        {
            _backend.CloseConnection(connectionHandle, 1003, "accept_failed", enableLinger: false);
            return;
        }

        _pendingConnections[connectionHandle] = 0.0;
        TrackConnectionSteamId(connectionHandle, socketEvent.RemoteSteamId);
    }

    private void AdvancePendingHandshakeTimers(double deltaSeconds)
    {
        if (_pendingConnections.Count == 0 || !double.IsFinite(deltaSeconds) || deltaSeconds <= 0.0)
        {
            return;
        }

        _pendingTimeoutScratch.Clear();
        foreach (var handle in _pendingConnections.Keys)
        {
            _pendingTimeoutScratch.Add(handle);
        }

        try
        {
            for (var index = 0; index < _pendingTimeoutScratch.Count; index++)
            {
                var handle = _pendingTimeoutScratch[index];
                if (_pendingConnections.TryGetValue(handle, out var elapsed))
                {
                    _pendingConnections[handle] = elapsed + deltaSeconds;
                }
            }
        }
        finally
        {
            _pendingTimeoutScratch.Clear();
        }
    }

    private void EvictTimedOutPendingConnections()
    {
        if (_pendingConnections.Count == 0)
        {
            return;
        }

        _pendingTimeoutScratch.Clear();
        foreach (var pair in _pendingConnections)
        {
            if (pair.Value >= _options.PendingHandshakeTimeoutSeconds)
            {
                _pendingTimeoutScratch.Add(pair.Key);
            }
        }

        if (_pendingTimeoutScratch.Count == 0)
        {
            return;
        }

        try
        {
            for (var index = 0; index < _pendingTimeoutScratch.Count; index++)
            {
                var handle = _pendingTimeoutScratch[index];
                if (!_pendingConnections.Remove(handle))
                {
                    continue;
                }

                TrackEvictedConnection(handle);
                UntrackConnectionSteamId(handle);
                _backend.CloseConnection(handle, 1002, "connect_timeout", enableLinger: false);
            }
        }
        finally
        {
            _pendingTimeoutScratch.Clear();
        }
    }

    private bool TryEvictStaleConnectionForSteamId(SteamSocketEvent socketEvent)
    {
        var connectionHandle = socketEvent.ConnectionHandle;
        if (socketEvent.RemoteSteamId == 0 ||
            !_steamIdToConn.TryGetValue(socketEvent.RemoteSteamId, out var staleHandle) ||
            staleHandle == connectionHandle)
        {
            return true;
        }

        EvictStaleHostConnection(staleHandle);
        return !_disposed &&
               _isHost &&
               _listenSocket != 0 &&
               !_evictedConnections.ContainsKey(connectionHandle) &&
               (socketEvent.ListenSocketHandle == 0 || socketEvent.ListenSocketHandle == _listenSocket);
    }

    private void EvictStaleHostConnection(uint staleHandle)
    {
        // 记录已驱逐句柄，防止事件队列中尚未消费的滞后 Connected 事件将已关闭句柄复活为在线对等体。
        TrackEvictedConnection(staleHandle);
        if (_pendingConnections.Remove(staleHandle))
        {
            UntrackConnectionSteamId(staleHandle);
            _backend.CloseConnection(
                staleHandle,
                SupersededByReconnectReasonCode,
                SupersededByReconnectReason,
                enableLinger: false);
            return;
        }

        if (!_connToPeer.Remove(staleHandle, out var removedPeerId))
        {
            UntrackConnectionSteamId(staleHandle);
            return;
        }

        _peerToConn.Remove(removedPeerId);
        _deferredInbound.Remove(staleHandle);
        RemoveConnectionTelemetry(staleHandle);
        _connectedPeers.Remove(removedPeerId);
        _connectedPeersSnapshot = null;
        UntrackConnectionSteamId(staleHandle);
        _wasConnected = _connectedPeers.Count > 0;
        _backend.CloseConnection(
            staleHandle,
            SupersededByReconnectReasonCode,
            SupersededByReconnectReason,
            enableLinger: false);

        RaiseHostPeerDisconnected(removedPeerId, SupersededByReconnectReasonCode, SupersededByReconnectReason);
    }

    private void HandleHostConnected(SteamSocketEvent socketEvent)
    {
        var connectionHandle = socketEvent.ConnectionHandle;
        if (_evictedConnections.ContainsKey(connectionHandle))
        {
            return;
        }

        if (_connToPeer.ContainsKey(connectionHandle))
        {
            if (socketEvent.RemoteSteamId != 0 && !_connToSteamId.ContainsKey(connectionHandle))
            {
                TrackConnectionSteamId(connectionHandle, socketEvent.RemoteSteamId);
            }

            return;
        }

        // 仅允许当前处于已接受待握手状态（_pendingConnections）的连接晋升为在线对等体，
        // 防止驱逐历史按容量上限淘汰后，滞后的旧句柄 Connected 事件复活已关闭连接或误驱逐新句柄。
        if (!_pendingConnections.Remove(connectionHandle))
        {
            return;
        }

        if (!TryEvictStaleConnectionForSteamId(socketEvent))
        {
            return;
        }

        if (_connectedPeers.Count >= _maxClients)
        {
            UntrackConnectionSteamId(connectionHandle);
            _backend.CloseConnection(connectionHandle, 1001, "room_full", enableLinger: false);
            return;
        }

        var peerId = AllocatePeerId();
        _connToPeer[connectionHandle] = peerId;
        _peerToConn[peerId] = connectionHandle;
        _connectedPeers.Add(peerId);
        _connectedPeersSnapshot = null;
        if (socketEvent.RemoteSteamId != 0 && !_connToSteamId.ContainsKey(connectionHandle))
        {
            TrackConnectionSteamId(connectionHandle, socketEvent.RemoteSteamId);
        }

        _wasConnected = true;
        RecordPeerConnectedTelemetry(connectionHandle);
        PeerConnected?.Invoke(this, new PeerConnectedEventArgs(peerId));
    }

    private void HandleHostDisconnected(SteamSocketEvent socketEvent)
    {
        if (UntrackEvictedConnection(socketEvent.ConnectionHandle))
        {
            return;
        }

        _pendingConnections.Remove(socketEvent.ConnectionHandle);
        var hadPeer = _connToPeer.TryGetValue(socketEvent.ConnectionHandle, out var existingPeerId);
        var removedPeerId = 0;
        var shouldNotify = false;
        Exception? drainException = null;
        try
        {
            if (hadPeer)
            {
                DrainAllConnectionMessagesBeforeDisconnect(socketEvent.ConnectionHandle, existingPeerId);
            }
        }
        catch (Exception ex)
        {
            drainException = ex;
        }
        finally
        {
            if (!_disposed && (!hadPeer || _connToPeer.ContainsKey(socketEvent.ConnectionHandle)))
            {
                UntrackConnectionSteamId(socketEvent.ConnectionHandle);
                _backend.CloseConnection(socketEvent.ConnectionHandle, socketEvent.EndReason, socketEvent.DebugReason, enableLinger: false);
                if (_connToPeer.Remove(socketEvent.ConnectionHandle, out var peerId))
                {
                    _peerToConn.Remove(peerId);
                    _deferredInbound.Remove(socketEvent.ConnectionHandle);
                    RemoveConnectionTelemetry(socketEvent.ConnectionHandle);
                    _connectedPeers.Remove(peerId);
                    _connectedPeersSnapshot = null;
                    _wasConnected = _connectedPeers.Count > 0;
                    removedPeerId = peerId;
                    shouldNotify = true;
                }
            }
        }

        // 即使断连前冲刷报文期间业务回调抛错，也必须发出断连通知以免上层席位或会话状态永久悬挂。
        if (shouldNotify)
        {
            var transportErrorCode = socketEvent.EndReason != 0 ? socketEvent.EndReason : (int?)null;
            var diagnosticReason = !string.IsNullOrWhiteSpace(socketEvent.DebugReason) ? socketEvent.DebugReason : null;
            RaiseHostPeerDisconnected(removedPeerId, transportErrorCode, diagnosticReason);
        }

        if (drainException is not null)
        {
            ExceptionDispatchInfo.Capture(drainException).Throw();
        }
    }

    private void RaiseHostPeerDisconnected(int peerId, int? transportErrorCode, string? diagnosticReason)
    {
        var disconnectReason = MapTransportDisconnectReason(transportErrorCode, PeerDisconnectReason.PeerDisconnected);
        var detail = _options.PeerDisconnectedDetail;
        PeerDisconnected?.Invoke(
            this,
            new PeerDisconnectedEventArgs(
                peerId,
                disconnectReason,
                detail,
                transportErrorCode,
                diagnosticReason));
        Disconnected?.Invoke(
            this,
            new TransportDisconnectedEventArgs(
                disconnectReason,
                detail,
                peerId,
                transportErrorCode,
                diagnosticReason));
    }

    private void HandleClientEvent(SteamSocketEvent socketEvent)
    {
        if (socketEvent.ConnectionHandle != _clientConnection)
        {
            return;
        }

        switch (socketEvent.NewState)
        {
            case SteamConnectionState.Connected:
                if (_wasConnected)
                {
                    return;
                }

                _wasConnected = true;
                _remotePeerId = NetworkingConstants.HostPeerId;
                RecordPeerConnectedTelemetry(_clientConnection);
                PeerConnected?.Invoke(this, new PeerConnectedEventArgs(NetworkingConstants.HostPeerId));
                break;

            case SteamConnectionState.ClosedByPeer:
            case SteamConnectionState.ProblemDetectedLocally:
                HandleClientDisconnected(socketEvent);
                break;
        }
    }

    private void HandleClientDisconnected(SteamSocketEvent socketEvent)
    {
        var wasConnected = _wasConnected;
        var dropped = _clientConnection;
        var shouldNotify = false;
        Exception? drainException = null;
        try
        {
            if (wasConnected && dropped != 0)
            {
                DrainAllConnectionMessagesBeforeDisconnect(dropped, NetworkingConstants.HostPeerId);
            }
        }
        catch (Exception ex)
        {
            drainException = ex;
        }
        finally
        {
            if (!_disposed && _clientConnection == dropped)
            {
                _clientConnection = 0;
                _wasConnected = false;
                _connectingElapsed = 0.0;
                _remotePeerId = null;
                _deferredInbound.Remove(dropped);
                RemoveConnectionTelemetry(dropped);
                _backend.CloseConnection(dropped, socketEvent.EndReason, socketEvent.DebugReason, enableLinger: false);
                shouldNotify = true;
            }
        }

        // 即使断连前冲刷报文期间业务回调抛错，也必须发出客机断连通知以免上层停留在已连接态。
        if (shouldNotify)
        {
            var transportErrorCode = socketEvent.EndReason != 0 ? socketEvent.EndReason : (int?)null;
            var fallbackReason = wasConnected ? PeerDisconnectReason.HostDisconnected : PeerDisconnectReason.ConnectFailed;
            var disconnectReason = MapTransportDisconnectReason(transportErrorCode, fallbackReason);
            var detail = disconnectReason == PeerDisconnectReason.ConnectTimeout
                ? _options.ConnectTimeoutDetail
                : wasConnected
                    ? _options.HostDisconnectedDetail
                    : _options.ConnectFailedDetail;
            var diagnosticReason = !string.IsNullOrWhiteSpace(socketEvent.DebugReason) ? socketEvent.DebugReason : null;
            Disconnected?.Invoke(
                this,
                new TransportDisconnectedEventArgs(
                    disconnectReason,
                    detail,
                    wasConnected ? NetworkingConstants.HostPeerId : null,
                    transportErrorCode,
                    diagnosticReason));
        }

        if (drainException is not null)
        {
            ExceptionDispatchInfo.Capture(drainException).Throw();
        }
    }

    private static PeerDisconnectReason MapTransportDisconnectReason(
        int? transportErrorCode,
        PeerDisconnectReason fallback)
    {
        return transportErrorCode switch
        {
            1001 => PeerDisconnectReason.RoomFull,
            1002 => PeerDisconnectReason.ConnectTimeout,
            1003 => PeerDisconnectReason.AcceptFailed,
            1004 => PeerDisconnectReason.SupersededByReconnect,
            1005 => PeerDisconnectReason.InboundQueueOverflow,
            _ => fallback,
        };
    }

    private int AllocatePeerId()
    {
        while (_nextPeerId <= NetworkingConstants.HostPeerId || _peerToConn.ContainsKey(_nextPeerId))
        {
            _nextPeerId = _nextPeerId == int.MaxValue ? NetworkingConstants.HostPeerId + 1 : _nextPeerId + 1;
        }

        return _nextPeerId++;
    }

    private void TrackConnectionSteamId(uint connectionHandle, ulong remoteSteamId)
    {
        if (remoteSteamId == 0)
        {
            return;
        }

        _connToSteamId[connectionHandle] = remoteSteamId;
        _steamIdToConn[remoteSteamId] = connectionHandle;
    }

    private void UntrackConnectionSteamId(uint connectionHandle)
    {
        if (_connToSteamId.Remove(connectionHandle, out var steamId) &&
            _steamIdToConn.TryGetValue(steamId, out var mappedHandle) &&
            mappedHandle == connectionHandle)
        {
            _steamIdToConn.Remove(steamId);
        }
    }

    private void CloseSocketsOnly()
    {
        foreach (var conn in _connToPeer.Keys.ToArray())
        {
            _backend.CloseConnection(conn, 1000, "transport_closed", enableLinger: false);
        }

        foreach (var pending in _pendingConnections.Keys.ToArray())
        {
            _backend.CloseConnection(pending, 1000, "transport_closed", enableLinger: false);
        }

        _connToPeer.Clear();
        _peerToConn.Clear();
        _connToSteamId.Clear();
        _steamIdToConn.Clear();
        _deferredInbound.Clear();
        ClearConnectionTelemetry();
        _pendingConnections.Clear();
        _pendingTimeoutScratch.Clear();
        _evictedConnections.Clear();
        _evictedOrder.Clear();
        _pendingLocalDisconnects.Clear();
        _connectedPeers.Clear();
        _connectedPeersSnapshot = null;
        _broadcastScratch.Clear();
        _pollScratch.Clear();

        if (_listenSocket != 0)
        {
            var listen = _listenSocket;
            _listenSocket = 0;
            _backend.CloseListenSocket(listen);
        }

        if (_clientConnection != 0)
        {
            var conn = _clientConnection;
            _clientConnection = 0;
            _backend.CloseConnection(conn, 1000, "transport_closed", enableLinger: false);
        }

        _wasConnected = false;
        _connectingElapsed = 0.0;
        _remotePeerId = null;
    }

    private bool DrainPendingLocalDisconnects()
    {
        var listenSocket = _listenSocket;
        while (!_disposed && _isHost && _listenSocket == listenSocket && _pendingLocalDisconnects.Count > 0)
        {
            var peerId = _pendingLocalDisconnects.Dequeue();
            var detail = _options.PeerDisconnectedDetail;
            PeerDisconnected?.Invoke(
                this,
                new PeerDisconnectedEventArgs(peerId, PeerDisconnectReason.ClosedLocally, detail));
            if (!_disposed && _isHost && _listenSocket == listenSocket)
            {
                Disconnected?.Invoke(
                    this,
                    new TransportDisconnectedEventArgs(PeerDisconnectReason.ClosedLocally, detail, peerId));
            }
        }

        return !_disposed && IsActive;
    }

    private void TrackEvictedConnection(uint connectionHandle)
    {
        if (_evictedConnections.ContainsKey(connectionHandle))
        {
            return;
        }

        var node = _evictedOrder.AddLast(connectionHandle);
        _evictedConnections[connectionHandle] = node;
        var cap = Math.Max(64, _options.MaxSupportedClients * 8);
        while (_evictedOrder.Count > cap && _evictedOrder.First is { } oldest)
        {
            _evictedOrder.RemoveFirst();
            _evictedConnections.Remove(oldest.Value);
        }
    }

    private bool UntrackEvictedConnection(uint connectionHandle)
    {
        if (!_evictedConnections.Remove(connectionHandle, out var node))
        {
            return false;
        }

        _evictedOrder.Remove(node);
        return true;
    }
}
