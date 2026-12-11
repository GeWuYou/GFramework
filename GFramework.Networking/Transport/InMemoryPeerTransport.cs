// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;
using GFramework.Core.Abstractions.Localization;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Networking.Transport;

/// <summary>
///     由 <see cref="InMemoryPeerTransportHub{TEnvelope}" /> 创建的单个进程内环回对等传输端。
/// </summary>
/// <typeparam name="TEnvelope">协议顶层信封类型。</typeparam>
public sealed class InMemoryPeerTransport<TEnvelope> : IPeerTransport<TEnvelope>
{
    private readonly InMemoryPeerTransportHub<TEnvelope> _hub;
    private readonly HashSet<int> _connectedPeers = [];
    private readonly Queue<(int SenderPeerId, byte[] Payload)> _inbox = new();
    private readonly Queue<HostPeerEvent> _hostEvents = new();
    private readonly double _connectTimeoutSeconds;
    private readonly string _endpointAddress;
    private readonly int _endpointPort;

    private bool _disposed;
    private bool _isActive;
    private bool _wasConnected;
    private bool _pendingConnected;
    private PeerDisconnectReason? _pendingDisconnectReason;
    private double _connectingElapsed;
    private int _maxClients;

    private InMemoryPeerTransport(
        InMemoryPeerTransportHub<TEnvelope> hub,
        bool isHost,
        int maxClients,
        string endpointAddress,
        int endpointPort,
        double connectTimeoutSeconds)
    {
        _hub = hub;
        IsHost = isHost;
        _maxClients = maxClients;
        _endpointAddress = endpointAddress;
        _endpointPort = endpointPort;
        _connectTimeoutSeconds = connectTimeoutSeconds;
        _isActive = true;
    }

    /// <inheritdoc />
    public bool IsHost
    {
        get;
    }

    /// <inheritdoc />
    public bool IsActive => !_disposed && _isActive;

    /// <inheritdoc />
    public bool IsConnected => IsHost ? _connectedPeers.Count > 0 : _wasConnected;

    /// <inheritdoc />
    public int? RemotePeerId => IsHost
        ? (_connectedPeers.Count > 0 ? _connectedPeers.Min() : null)
        : (_wasConnected ? NetworkingConstants.HostPeerId : null);

    /// <inheritdoc />
    public IReadOnlyCollection<int> ConnectedPeers => [.. _connectedPeers.Order()];

    /// <inheritdoc />
    public string EndpointAddress => _endpointAddress;

    /// <inheritdoc />
    public int EndpointPort => _endpointPort;

    /// <summary>
    ///     获取客户端端由枢纽分配的对等体标识；主机端或未连接时为 <see langword="null" />。
    /// </summary>
    public int? AssignedPeerId
    {
        get;
        private set;
    }

    internal InMemoryPeerTransportHub<TEnvelope> Hub => _hub;

    internal int MaxClients => _maxClients;

    /// <inheritdoc />
    public event EventHandler<PeerConnectedEventArgs>? PeerConnected;

    /// <inheritdoc />
    public event EventHandler<PeerDisconnectedEventArgs>? PeerDisconnected;

    /// <inheritdoc />
    public event EventHandler<TransportDisconnectedEventArgs>? Disconnected;

    /// <inheritdoc />
    public event EventHandler<PeerMessageReceivedEventArgs<TEnvelope>>? MessageReceived;

    /// <inheritdoc />
    public event EventHandler<PeerMessageDecodeFailedEventArgs>? MessageDecodeFailed;

    /// <summary>
    ///     在主机模式下调整可接纳的客户端上限。
    /// </summary>
    /// <param name="maxClients">新的客户端上限（至少为 1）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxClients" /> 小于 1 时抛出。</exception>
    public void SetMaxClients(int maxClients)
    {
        if (maxClients < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxClients), maxClients, "MaxClients must be at least 1.");
        }

        _maxClients = maxClients;
    }

    /// <inheritdoc />
    public void Poll(double deltaSeconds = 0.0)
    {
        if (!IsActive)
        {
            return;
        }

        if (IsHost)
        {
            PollHost();
            return;
        }

        PollClient(deltaSeconds);
    }

    /// <inheritdoc />
    public void Send(
        TEnvelope envelope,
        int targetPeerId = NetworkingConstants.BroadcastPeerId,
        bool reliable = true)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        if (!IsActive)
        {
            return;
        }

        if (!IsHost)
        {
            if (!_wasConnected)
            {
                return;
            }

            var clientBytes = _hub.Codec.Encode(envelope);
            _hub.SendFromClient(this, clientBytes);
            return;
        }

        if (targetPeerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(targetPeerId), targetPeerId, "Target peer ID cannot be negative.");
        }

        if (_connectedPeers.Count == 0)
        {
            return;
        }

        if (targetPeerId > 0 && !_connectedPeers.Contains(targetPeerId))
        {
            return;
        }

        var hostBytes = _hub.Codec.Encode(envelope);
        _hub.SendFromHost(targetPeerId, hostBytes);
    }

    /// <inheritdoc />
    public void DisconnectPeer(int peerId, bool force = false)
    {
        if (!IsActive || !IsHost || !_connectedPeers.Contains(peerId))
        {
            return;
        }

        _hub.DisconnectClientFromHost(peerId, flushQueuedPackets: !force);
    }

    /// <inheritdoc />
    public void DisconnectPeerAfterFlush(int peerId)
    {
        if (!IsActive || !IsHost || !_connectedPeers.Contains(peerId))
        {
            return;
        }

        _hub.DisconnectClientFromHost(peerId, flushQueuedPackets: true);
    }

    /// <inheritdoc />
    public bool TryReconnect()
    {
        if (_disposed || IsHost || _isActive)
        {
            return false;
        }

        _isActive = true;
        _wasConnected = false;
        _pendingConnected = false;
        _pendingDisconnectReason = null;
        _connectingElapsed = 0.0;
        AssignedPeerId = null;
        _inbox.Clear();
        _hub.TryConnectClient(this);
        return true;
    }

    /// <inheritdoc />
    public void Close()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _wasConnected = false;
        _pendingConnected = false;
        _pendingDisconnectReason = null;
        _connectingElapsed = 0.0;
        _connectedPeers.Clear();
        _inbox.Clear();
        _hostEvents.Clear();

        if (IsHost)
        {
            _hub.NotifyHostClosed(this);
        }
        else
        {
            _hub.NotifyClientClosed(this);
            AssignedPeerId = null;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Close();
    }

    internal static InMemoryPeerTransport<TEnvelope> CreateHost(
        InMemoryPeerTransportHub<TEnvelope> hub,
        int maxClients,
        int port)
    {
        return new InMemoryPeerTransport<TEnvelope>(
            hub,
            isHost: true,
            maxClients,
            string.Empty,
            port,
            connectTimeoutSeconds: 0.0);
    }

    internal static InMemoryPeerTransport<TEnvelope> CreateClient(
        InMemoryPeerTransportHub<TEnvelope> hub,
        string hostAddress,
        int port,
        double connectTimeoutSeconds)
    {
        return new InMemoryPeerTransport<TEnvelope>(
            hub,
            isHost: false,
            maxClients: 1,
            hostAddress,
            port,
            connectTimeoutSeconds);
    }

    internal void MarkPendingConnected(int assignedPeerId)
    {
        AssignedPeerId = assignedPeerId;
        _pendingConnected = true;
    }

    internal void ScheduleConnectFailure(PeerDisconnectReason reason)
    {
        _pendingDisconnectReason = reason;
    }

    internal void ScheduleHostDisconnect(PeerDisconnectReason reason)
    {
        _pendingDisconnectReason = reason;
    }

    internal void EnqueuePacket(int senderPeerId, byte[] payload)
    {
        if (IsActive)
        {
            _inbox.Enqueue((senderPeerId, payload));
        }
    }

    internal void DiscardQueuedPackets()
    {
        _inbox.Clear();
    }

    internal void EnqueueHostPeerConnected(int peerId)
    {
        if (IsActive && IsHost)
        {
            _hostEvents.Enqueue(new HostPeerEvent(peerId, Connected: true, PeerDisconnectReason.Unknown));
        }
    }

    internal void EnqueueHostPeerDisconnected(int peerId, PeerDisconnectReason reason)
    {
        if (IsActive && IsHost)
        {
            _hostEvents.Enqueue(new HostPeerEvent(peerId, Connected: false, reason));
        }
    }

    private void PollHost()
    {
        while (IsActive && _hostEvents.Count > 0)
        {
            var hostEvent = _hostEvents.Dequeue();
            if (hostEvent.Connected)
            {
                if (_connectedPeers.Add(hostEvent.PeerId))
                {
                    PeerConnected?.Invoke(this, new PeerConnectedEventArgs(hostEvent.PeerId));
                }
            }
            else if (_connectedPeers.Remove(hostEvent.PeerId))
            {
                var detail = LocalizedMessage.Of("networking.in_memory.peer_disconnected");
                PeerDisconnected?.Invoke(
                    this,
                    new PeerDisconnectedEventArgs(hostEvent.PeerId, hostEvent.Reason, detail));
                if (!_disposed)
                {
                    Disconnected?.Invoke(
                        this,
                        new TransportDisconnectedEventArgs(hostEvent.Reason, detail, hostEvent.PeerId));
                }
            }
        }

        DrainInbox();
    }

    private void PollClient(double deltaSeconds)
    {
        if (_pendingConnected && !_wasConnected)
        {
            _pendingConnected = false;
            _wasConnected = true;
            PeerConnected?.Invoke(this, new PeerConnectedEventArgs(NetworkingConstants.HostPeerId));
            if (!IsActive)
            {
                return;
            }
        }

        DrainInbox();
        if (!IsActive)
        {
            return;
        }

        if (_pendingDisconnectReason is { } disconnectReason)
        {
            var detail = disconnectReason switch
            {
                PeerDisconnectReason.RoomFull => LocalizedMessage.Of("networking.in_memory.room_full"),
                PeerDisconnectReason.HostDisconnected => LocalizedMessage.Of("networking.in_memory.host_disconnected"),
                _ => LocalizedMessage.Of("networking.in_memory.connect_failed"),
            };
            int? peerId = _wasConnected ? NetworkingConstants.HostPeerId : null;
            Close();
            Disconnected?.Invoke(this, new TransportDisconnectedEventArgs(disconnectReason, detail, peerId));
            return;
        }

        if (!_wasConnected && double.IsFinite(deltaSeconds) && deltaSeconds > 0.0)
        {
            _connectingElapsed += deltaSeconds;
            if (_connectingElapsed >= _connectTimeoutSeconds)
            {
                Close();
                Disconnected?.Invoke(
                    this,
                    new TransportDisconnectedEventArgs(
                        PeerDisconnectReason.ConnectTimeout,
                        LocalizedMessage.Of("networking.in_memory.connect_timeout")));
            }
        }
    }

    private void DrainInbox()
    {
        while (IsActive && _inbox.Count > 0)
        {
            var (senderPeerId, payload) = _inbox.Dequeue();
            if (payload.Length == 0)
            {
                continue;
            }

            if (_hub.Codec.TryDecode(payload, out var envelope, out var error))
            {
                MessageReceived?.Invoke(this, new PeerMessageReceivedEventArgs<TEnvelope>(senderPeerId, envelope));
            }
            else
            {
                MessageDecodeFailed?.Invoke(
                    this,
                    new PeerMessageDecodeFailedEventArgs(senderPeerId, error, payload.Length));
            }
        }
    }

    private readonly record struct HostPeerEvent(
        int PeerId,
        bool Connected,
        PeerDisconnectReason Reason);
}
