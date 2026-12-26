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
public sealed class InMemoryPeerTransport<TEnvelope> : IPeerTransport<TEnvelope>,
      IPeerConnectionStatus, IPeerBroadcastReport<TEnvelope>
{
    private readonly InMemoryPeerTransportHub<TEnvelope> _hub;
    private readonly HashSet<int> _connectedPeers = [];
    private readonly List<int> _broadcastScratch = [];
    private readonly Queue<(int SenderPeerId, byte[] Payload)> _inbox = new();
    private readonly Queue<HostPeerEvent> _hostEvents = new();
    private readonly double _connectTimeoutSeconds;
    private readonly string _endpointAddress;
    private readonly int _endpointPort;

    private bool _disposed;
    private bool _broadcastScratchInUse;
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
    public bool CanReconnect => !_disposed && !IsHost && !_isActive;

    /// <inheritdoc />
    public PeerConnectionState ConnectionState
    {
        get
        {
            if (_disposed)
            {
                return PeerConnectionState.Disposed;
            }

            if (!IsActive)
            {
                return PeerConnectionState.Disconnected;
            }

            if (IsConnected)
            {
                return PeerConnectionState.Connected;
            }

            return IsHost ? PeerConnectionState.Listening : PeerConnectionState.Connecting;
        }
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
    public IReadOnlyCollection<int> ConnectedPeers => IsHost
        ? [.. _connectedPeers.Order()]
        : (_wasConnected ? [NetworkingConstants.HostPeerId] : []);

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

    /// <summary>
    ///     获取创建并托管当前环回传输端的所属枢纽实例。
    /// </summary>
    internal InMemoryPeerTransportHub<TEnvelope> Hub => _hub;

    /// <summary>
    ///     获取主机端当前允许同时连接的最大远程客户端数量。
    /// </summary>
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

    /// <inheritdoc />
    public event EventHandler<PeerPacketSendFailedEventArgs>? PacketSendFailed;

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
        if (!IsActive)
        {
            return PeerSendResult.NotSent("transport_inactive");
        }

        if (IsHost)
        {
            return SendFromHost(envelope, targetPeerId, reliable, outcomes);
        }

        return outcomes is null
            ? SendFromClient(envelope, reliable)
            : PeerSendResult.NotSent("not_host");
    }

    private PeerSendResult SendFromClient(TEnvelope envelope, bool reliable)
    {
        if (!_wasConnected)
        {
            return PeerSendResult.NotSent("not_connected");
        }

        if (!_hub.Codec.TryEncode(envelope, out var clientBytes, out var clientError))
        {
            var err = clientError ?? "encode_failed";
            PacketSendFailed?.Invoke(
                this,
                new PeerPacketSendFailedEventArgs(
                    NetworkingConstants.HostPeerId,
                    0,
                    reliable,
                    err));
            return PeerSendResult.EncodeFailed(err);
        }

        if (!_hub.TrySendFromClient(this, clientBytes))
        {
            const string err = "transport_send_rejected";
            PacketSendFailed?.Invoke(
                this,
                new PeerPacketSendFailedEventArgs(
                    NetworkingConstants.HostPeerId,
                    clientBytes.Length,
                    reliable,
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
        if (targetPeerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(targetPeerId), targetPeerId, "Target peer ID cannot be negative.");
        }

        if (_connectedPeers.Count == 0)
        {
            return PeerSendResult.NotSent("no_connected_peers");
        }

        if (targetPeerId > 0 && !_connectedPeers.Contains(targetPeerId))
        {
            return PeerSendResult.NotSent("peer_not_connected");
        }

        if (!_hub.Codec.TryEncode(envelope, out var hostBytes, out var hostError))
        {
            var err = hostError ?? "encode_failed";
            PacketSendFailed?.Invoke(
                this,
                new PeerPacketSendFailedEventArgs(
                    targetPeerId,
                    0,
                    reliable,
                    err));
            return PeerSendResult.EncodeFailed(err);
        }

        if (targetPeerId > 0)
        {
            return SendFromHostToPeer(targetPeerId, hostBytes, reliable);
        }

        return BroadcastFromHost(hostBytes, reliable, outcomes);
    }

    private PeerSendResult SendFromHostToPeer(int targetPeerId, byte[] hostBytes, bool reliable)
    {
        if (!_hub.TrySendFromHostToPeer(targetPeerId, hostBytes))
        {
            const string err = "transport_send_rejected";
            PacketSendFailed?.Invoke(
                this,
                new PeerPacketSendFailedEventArgs(
                    targetPeerId,
                    hostBytes.Length,
                    reliable,
                    err));
            return new PeerSendResult(Succeeded: false, hostBytes.Length, 0, 1, err);
        }

        return new PeerSendResult(Succeeded: true, hostBytes.Length, 1, 0);
    }

    private PeerSendResult BroadcastFromHost(
        byte[] hostBytes,
        bool reliable,
        ICollection<PeerSendOutcome>? outcomes)
    {
        // 失败事件可能触发嵌套广播，外层调用需保留自己的目标快照。
        var usingSharedScratch = !_broadcastScratchInUse;
        var snapshot = usingSharedScratch ? _broadcastScratch : new List<int>(_connectedPeers.Count);
        if (usingSharedScratch)
        {
            _broadcastScratchInUse = true;
        }

        snapshot.AddRange(_connectedPeers);
        var sentCount = 0;
        var failedCount = 0;
        string? firstError = null;
        try
        {
            for (var i = 0; i < snapshot.Count; i++)
            {
                var peerId = snapshot[i];
                if (!_hub.TrySendFromHostToPeer(peerId, hostBytes))
                {
                    failedCount++;
                    const string error = "transport_send_rejected";
                    firstError ??= error;
                    outcomes?.Add(new PeerSendOutcome(peerId, Succeeded: false, error));
                    PacketSendFailed?.Invoke(
                        this,
                        new PeerPacketSendFailedEventArgs(
                            peerId,
                            hostBytes.Length,
                            reliable,
                            error));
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
        if (!CanReconnect)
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

    /// <summary>
    ///     创建绑定到指定枢纽的主机侧环回传输实例。
    /// </summary>
    /// <param name="hub">所属环回传输枢纽。</param>
    /// <param name="maxClients">允许接纳的最大客户端数量。</param>
    /// <param name="port">逻辑监听端口。</param>
    /// <returns>新的主机侧环回传输实例。</returns>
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

    /// <summary>
    ///     创建绑定到指定枢纽的客户端侧环回传输实例。
    /// </summary>
    /// <param name="hub">所属环回传输枢纽。</param>
    /// <param name="hostAddress">逻辑目标主机地址。</param>
    /// <param name="port">逻辑目标端口。</param>
    /// <param name="connectTimeoutSeconds">客户端建连超时秒数。</param>
    /// <returns>新的客户端侧环回传输实例。</returns>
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

    /// <summary>
    ///     标记客户端已被主机接纳，等待下次 <see cref="Poll" /> 触发连接建立事件。
    /// </summary>
    /// <param name="assignedPeerId">枢纽分配的远程对等体标识。</param>
    internal void MarkPendingConnected(int assignedPeerId)
    {
        AssignedPeerId = assignedPeerId;
        _pendingConnected = true;
    }

    /// <summary>
    ///     排入一次客户端建连失败事件，将在下次 <see cref="Poll" /> 时触发。
    /// </summary>
    /// <param name="reason">建连失败原因分类。</param>
    internal void ScheduleConnectFailure(PeerDisconnectReason reason)
    {
        _pendingDisconnectReason = reason;
    }

    /// <summary>
    ///     排入一次主机侧断开通知，将在客户端排空现有收件箱后于 <see cref="Poll" /> 时触发。
    /// </summary>
    /// <param name="reason">断连原因分类。</param>
    internal void ScheduleHostDisconnect(PeerDisconnectReason reason)
    {
        _pendingDisconnectReason = reason;
    }

    /// <summary>
    ///     将一条编码后的原始字节载荷写入接收队列。
    /// </summary>
    /// <param name="senderPeerId">发送方对等体标识。</param>
    /// <param name="payload">原始字节载荷。</param>
    internal void EnqueuePacket(int senderPeerId, byte[] payload)
    {
        if (IsActive)
        {
            _inbox.Enqueue((senderPeerId, payload));
        }
    }

    /// <summary>
    ///     清空尚未投递的待读报文（用于强制断开语义）。
    /// </summary>
    internal void DiscardQueuedPackets()
    {
        _inbox.Clear();
    }

    /// <summary>
    ///     在主机事件队列中排入一条远程对等体连入通知。
    /// </summary>
    /// <param name="peerId">连入的远程对等体标识。</param>
    internal void EnqueueHostPeerConnected(int peerId)
    {
        if (IsActive && IsHost)
        {
            _hostEvents.Enqueue(new HostPeerEvent(peerId, Connected: true, PeerDisconnectReason.Unknown));
        }
    }

    /// <summary>
    ///     在主机事件队列中排入一条远程对等体断开通知。
    /// </summary>
    /// <param name="peerId">断开的远程对等体标识。</param>
    /// <param name="reason">断连原因分类。</param>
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
                MessageReceived?.Invoke(this, new PeerMessageReceivedEventArgs<TEnvelope>(senderPeerId, envelope, payload.Length));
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
