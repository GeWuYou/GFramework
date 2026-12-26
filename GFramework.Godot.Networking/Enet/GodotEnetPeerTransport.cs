// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using Godot;
using GFramework.Core.Abstractions.Localization;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Godot.Networking.Enet;

/// <summary>
///     独立的 Godot ENet UDP 对等传输实现：自主管理 <see cref="ENetMultiplayerPeer" />，
///     绝不修改 <see cref="SceneTree" /> 全局多人 API；内置超 MTU 自动升级可靠信道、
///     建连超时、客户端断连前冲刷已到达报文与快速重连支持。
/// </summary>
/// <typeparam name="TEnvelope">在传输边界上收发的协议顶层信封类型。</typeparam>
/// <remarks>
///     <para>
///         线程安全：该传输面向 Godot 主线程游戏循环设计，不是线程安全类型。调用方应在统一线程上执行
///         <see cref="StartHost" />、<see cref="JoinHost" />、<see cref="Poll" />、<see cref="Send" />、
///         <see cref="Close" /> 与 <see cref="Dispose" />。
///     </para>
///     <para>
///         断连与冲刷语义：当客户端在同一次 <see cref="Poll" /> 中同时收到远端最后的可靠终止报文并检测到连接断开时，
///         传输会先排空所有已到达报文并触发 <see cref="MessageReceived" />；若事件处理方在回调内已主动调用
///         <see cref="Close" />，则不再补发重复的通用断连事件。
///     </para>
/// </remarks>
public sealed class GodotEnetPeerTransport<TEnvelope> : IPeerTransport<TEnvelope>,
      IPeerConnectionStatus, IPeerBroadcastReport<TEnvelope>
{
    private const int MinPort = 1;
    private const int MaxPort = 65535;
    private static readonly ReadOnlyCollection<int> EmptyPeers = Array.AsReadOnly(Array.Empty<int>());
    private static readonly ReadOnlyCollection<int> HostOnlyPeers = Array.AsReadOnly([NetworkingConstants.HostPeerId]);

    private readonly IPacketCodec<TEnvelope> _codec;
    private readonly Func<IGodotEnetPeerBackend> _backendFactory;
    private readonly GodotEnetTransportOptions _options;
    private readonly HashSet<int> _connectedPeers = [];
    private readonly List<int> _broadcastScratch = [];
    private readonly Queue<int> _pendingForcedDisconnectPeers = new();
    private readonly Queue<int> _pendingDeferredPeerDisconnects = new();
    private ReadOnlyCollection<int>? _connectedPeersSnapshot;

    private IGodotEnetPeerBackend? _backend;
    private bool _disposed;
    private bool _broadcastScratchInUse;
    private bool _isHost;
    private int _maxClients = 1;
    private bool _wasConnected;
    private double _connectingElapsed;
    private int? _remotePeerId;
    private string _lastHostAddress = string.Empty;
    private int _lastHostPort;
    private int _hostListenPort;

    /// <summary>
    ///     使用默认原生 <see cref="GodotEnetPeerBackend" /> 初始化 Godot ENet 传输实例。
    /// </summary>
    /// <param name="codec">用于收发信封的协议编解码器。</param>
    /// <param name="options">可选的传输超时、MTU 阈值与信道配置。</param>
    public GodotEnetPeerTransport(
        IPacketCodec<TEnvelope> codec,
        GodotEnetTransportOptions? options = null)
        : this(codec, static () => new GodotEnetPeerBackend(), options)
    {
    }

    /// <summary>
    ///     使用自定义后端工厂初始化 Godot ENet 传输实例，便于在无原生 Godot 环境下进行单元测试。
    /// </summary>
    /// <param name="codec">用于收发信封的协议编解码器。</param>
    /// <param name="backendFactory">每次启动主机或连接主机时创建新后端实例的工厂委托。</param>
    /// <param name="options">可选的传输超时、MTU 阈值与信道配置。</param>
    /// <exception cref="ArgumentNullException"><paramref name="codec" /> 或 <paramref name="backendFactory" /> 为 <see langword="null" /> 时抛出。</exception>
    public GodotEnetPeerTransport(
        IPacketCodec<TEnvelope> codec,
        Func<IGodotEnetPeerBackend> backendFactory,
        GodotEnetTransportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(codec);
        ArgumentNullException.ThrowIfNull(backendFactory);

        var resolvedOptions = options ?? new GodotEnetTransportOptions();
        GodotEnetTransportOptions.Validate(resolvedOptions);

        _codec = codec;
        _backendFactory = backendFactory;
        _options = resolvedOptions;
    }

    /// <inheritdoc />
    public bool IsHost => _isHost;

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
                return IsHost || CanReconnect ? PeerConnectionState.Disconnected : PeerConnectionState.Idle;
            }

            if (IsConnected)
            {
                return PeerConnectionState.Connected;
            }

            return IsHost ? PeerConnectionState.Listening : PeerConnectionState.Connecting;
        }
    }

    /// <inheritdoc />
    public bool IsActive => !_disposed && _backend is not null;

    /// <inheritdoc />
    public bool IsConnected => _isHost ? _connectedPeers.Count > 0 : _wasConnected;

    /// <inheritdoc />
    public int? RemotePeerId
    {
        get
        {
            if (!_isHost)
            {
                return _remotePeerId;
            }

            var peers = GetHostConnectedPeersSnapshot();
            return peers.Count > 0 ? peers[0] : null;
        }
    }

    /// <inheritdoc />
    public IReadOnlyCollection<int> ConnectedPeers => _isHost
        ? GetHostConnectedPeersSnapshot()
        : (_wasConnected ? HostOnlyPeers : EmptyPeers);

    /// <inheritdoc />
    public string EndpointAddress => _isHost ? string.Empty : _lastHostAddress;

    /// <inheritdoc />
    public int EndpointPort => _isHost ? _hostListenPort : _lastHostPort;

    /// <summary>
    ///     获取当前允许同时连入的最大远程客户端数上限。
    /// </summary>
    public int MaxClients => _maxClients;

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
    ///     启动局域网 ENet 主机监听。
    /// </summary>
    /// <param name="port">监听的 UDP 端口（1..65535）。</param>
    /// <param name="maxClients">允许同时连入的最大远程客户端数（1..MaxSupportedClients）。</param>
    /// <returns>Godot <see cref="Error" /> 状态码。</returns>
    /// <exception cref="ObjectDisposedException">传输实例已被释放时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">端口或客户端上限超出有效范围时抛出。</exception>
    public Error StartHost(int port, int maxClients = 1)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ValidatePort(port);
        ValidateMaxClients(maxClients);

        Close();
        var backend = _backendFactory()
                      ?? throw new InvalidOperationException("Godot ENet backend factory returned null.");
        // Allocate native ENet capacity for MaxSupportedClients so SetMaxClients can raise or lower the active lobby cap without recreating the socket.
        var error = backend.CreateServer(port, _options.MaxSupportedClients, _options.ChannelCount);
        if (error != Error.Ok)
        {
            backend.Dispose();
            return error;
        }

        _backend = backend;
        _isHost = true;
        _maxClients = maxClients;
        _hostListenPort = port;
        _wasConnected = false;
        _connectingElapsed = 0.0;
        _remotePeerId = null;
        _connectedPeers.Clear();
        _connectedPeersSnapshot = null;
        _pendingForcedDisconnectPeers.Clear();
        _pendingDeferredPeerDisconnects.Clear();
        backend.PeerConnected += OnHostPeerConnected;
        backend.PeerDisconnected += OnHostPeerDisconnected;
        return Error.Ok;
    }

    /// <summary>
    ///     在主机运行期间动态调整后续接纳新客户端的数量上限（不会主动踢出已连入对等体）。
    /// </summary>
    /// <param name="maxClients">新的客户端上限（1..MaxSupportedClients）。</param>
    /// <exception cref="ObjectDisposedException">传输实例已被释放时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxClients" /> 超出有效范围时抛出。</exception>
    public void SetMaxClients(int maxClients)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ValidateMaxClients(maxClients);
        _maxClients = maxClients;
    }

    /// <summary>
    ///     以客户端模式连接至指定主机与 UDP 端口。
    /// </summary>
    /// <param name="hostAddress">目标主机 IP 或主机名。</param>
    /// <param name="port">目标 UDP 端口（1..65535）。</param>
    /// <returns>Godot <see cref="Error" /> 状态码。</returns>
    /// <exception cref="ObjectDisposedException">传输实例已被释放时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="hostAddress" /> 为空白时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="port" /> 超出 1..65535 时抛出。</exception>
    public Error JoinHost(string hostAddress, int port)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(hostAddress);
        ValidatePort(port);

        Close();
        var backend = _backendFactory()
                      ?? throw new InvalidOperationException("Godot ENet backend factory returned null.");
        var error = backend.CreateClient(hostAddress, port, _options.ChannelCount);
        if (error != Error.Ok)
        {
            backend.Dispose();
            return error;
        }

        _backend = backend;
        _isHost = false;
        _maxClients = 1;
        _lastHostAddress = hostAddress;
        _lastHostPort = port;
        _wasConnected = false;
        _connectingElapsed = 0.0;
        _remotePeerId = null;
        _connectedPeers.Clear();
        _connectedPeersSnapshot = null;
        _pendingForcedDisconnectPeers.Clear();
        _pendingDeferredPeerDisconnects.Clear();
        return Error.Ok;
    }

    /// <summary>当前无活动连接且上次成功建立过客户端后端时，允许手动重连。</summary>
    public bool CanReconnect => !_disposed && !_isHost && !IsActive &&
        !string.IsNullOrWhiteSpace(_lastHostAddress) && _lastHostPort > 0;

    /// <summary>客户端后端已创建、尚未由 Poll 确认连通时为真。该值随轮询更新。</summary>
    public bool IsConnecting => IsActive && !_isHost && !_wasConnected;

    /// <inheritdoc />
    public bool TryReconnect()
    {
        if (!CanReconnect)
        {
            return false;
        }

        return JoinHost(_lastHostAddress, _lastHostPort) == Error.Ok;
    }

    /// <inheritdoc />
    public void Poll(double deltaSeconds = 0.0)
    {
        var backend = _backend;
        if (backend is null)
        {
            return;
        }

        // Flush queued forced-disconnect notifications before polling native events so seat release
        // is observed ahead of any replacement peer connecting in the same frame.
        if (_isHost && !DrainPendingForcedDisconnects(backend))
        {
            return;
        }

        if (_isHost && !DrainPendingDeferredPeerDisconnects(backend))
        {
            return;
        }

        backend.Poll();
        if (!ReferenceEquals(_backend, backend))
        {
            return;
        }

        if (!_isHost && !PollClientLifecycle(backend, deltaSeconds))
        {
            return;
        }

        DrainPackets(backend);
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
        var backend = _backend;
        if (backend is null)
        {
            return PeerSendResult.NotSent("transport_inactive");
        }

        if (_isHost)
        {
            return SendFromHost(backend, envelope, targetPeerId, reliable, outcomes);
        }

        return outcomes is null
            ? SendFromClient(backend, envelope, reliable)
            : PeerSendResult.NotSent("not_host");
    }

    /// <inheritdoc />
    public void DisconnectPeer(int peerId, bool force = false)
    {
        var backend = _backend;
        if (!_isHost || backend is null || !_connectedPeers.Contains(peerId))
        {
            return;
        }

        if (force)
        {
            // 先从追踪集合中移除对等体并入队强制断连通知，再调用底层断开接口，
            // 确保若底层同步重入 PeerDisconnected/PeerConnected 回调时看到一致状态且不重复派发断连事件。
            _connectedPeers.Remove(peerId);
            _connectedPeersSnapshot = null;
            _wasConnected = _connectedPeers.Count > 0;
            _pendingForcedDisconnectPeers.Enqueue(peerId);
        }

        backend.DisconnectPeer(peerId, force);
    }

    /// <inheritdoc />
    public void DisconnectPeerAfterFlush(int peerId)
    {
        if (_isHost && _backend is not null && _connectedPeers.Contains(peerId))
        {
            _backend.DisconnectPeerLater(peerId);
        }
    }

    /// <inheritdoc />
    public void Close()
    {
        var backend = _backend;
        var wasHost = _isHost;
        _backend = null;
        _wasConnected = false;
        _connectingElapsed = 0.0;
        _remotePeerId = null;
        _connectedPeers.Clear();
        _connectedPeersSnapshot = null;
        _pendingForcedDisconnectPeers.Clear();
        _pendingDeferredPeerDisconnects.Clear();

        if (backend is null)
        {
            return;
        }

        if (wasHost)
        {
            backend.PeerConnected -= OnHostPeerConnected;
            backend.PeerDisconnected -= OnHostPeerDisconnected;
        }

        backend.Close();
        backend.Dispose();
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

    private bool PollClientLifecycle(IGodotEnetPeerBackend backend, double deltaSeconds)
    {
        var status = backend.GetConnectionStatus();
        if (!_wasConnected)
        {
            return PollClientConnecting(backend, status, deltaSeconds);
        }

        if (status == MultiplayerPeer.ConnectionStatus.Disconnected)
        {
            // Drain any final reliable termination envelope before notifying generic host disconnect.
            DrainPackets(backend, ignoreBudget: true);
            if (!ReferenceEquals(_backend, backend))
            {
                return false;
            }

            Close();
            Disconnected?.Invoke(
                this,
                new TransportDisconnectedEventArgs(
                    PeerDisconnectReason.HostDisconnected,
                    _options.HostDisconnectedDetail,
                    NetworkingConstants.HostPeerId));
            return false;
        }

        return true;
    }

    private bool PollClientConnecting(
        IGodotEnetPeerBackend backend,
        MultiplayerPeer.ConnectionStatus status,
        double deltaSeconds)
    {
        if (status == MultiplayerPeer.ConnectionStatus.Connected)
        {
            _wasConnected = true;
            _remotePeerId = NetworkingConstants.HostPeerId;
            PeerConnected?.Invoke(this, new PeerConnectedEventArgs(NetworkingConstants.HostPeerId));
            return ReferenceEquals(_backend, backend);
        }

        if (status == MultiplayerPeer.ConnectionStatus.Disconnected)
        {
            DrainPackets(backend, ignoreBudget: true);
            if (!ReferenceEquals(_backend, backend))
            {
                return false;
            }

            Close();
            Disconnected?.Invoke(
                this,
                new TransportDisconnectedEventArgs(
                    PeerDisconnectReason.ConnectFailed,
                    _options.ConnectFailedDetail));
            return false;
        }

        if (double.IsFinite(deltaSeconds) && deltaSeconds > 0.0)
        {
            _connectingElapsed += deltaSeconds;
            if (_connectingElapsed >= _options.ConnectTimeoutSeconds)
            {
                Close();
                Disconnected?.Invoke(
                    this,
                    new TransportDisconnectedEventArgs(
                        PeerDisconnectReason.ConnectTimeout,
                        _options.ConnectTimeoutDetail));
                return false;
            }
        }

        return true;
    }

    private bool DrainPendingForcedDisconnects(IGodotEnetPeerBackend backend)
    {
        while (ReferenceEquals(_backend, backend) && _pendingForcedDisconnectPeers.Count > 0)
        {
            var peerId = _pendingForcedDisconnectPeers.Dequeue();
            var detail = _options.PeerDisconnectedDetail;
            PeerDisconnected?.Invoke(
                this,
                new PeerDisconnectedEventArgs(peerId, PeerDisconnectReason.ClosedLocally, detail));
            if (!_disposed && ReferenceEquals(_backend, backend))
            {
                Disconnected?.Invoke(
                    this,
                    new TransportDisconnectedEventArgs(PeerDisconnectReason.ClosedLocally, detail, peerId));
            }
        }

        return ReferenceEquals(_backend, backend);
    }

    private bool DrainPendingDeferredPeerDisconnects(IGodotEnetPeerBackend backend)
    {
        if (_pendingDeferredPeerDisconnects.Count == 0)
        {
            return true;
        }

        DrainPackets(backend, ignoreBudget: true);
        if (_disposed || !ReferenceEquals(_backend, backend))
        {
            return false;
        }

        var detail = _options.PeerDisconnectedDetail;
        while (!_disposed && ReferenceEquals(_backend, backend) && _pendingDeferredPeerDisconnects.Count > 0)
        {
            var peerId = _pendingDeferredPeerDisconnects.Dequeue();
            PeerDisconnected?.Invoke(
                this,
                new PeerDisconnectedEventArgs(peerId, PeerDisconnectReason.PeerDisconnected, detail));
            if (!_disposed && ReferenceEquals(_backend, backend))
            {
                Disconnected?.Invoke(
                    this,
                    new TransportDisconnectedEventArgs(PeerDisconnectReason.PeerDisconnected, detail, peerId));
            }
        }

        return !_disposed && ReferenceEquals(_backend, backend);
    }

    private void DrainPackets(IGodotEnetPeerBackend backend, bool ignoreBudget = false)
    {
        var maxPackets = ignoreBudget ? 0 : _options.MaxPacketsPerPoll;
        var processed = 0;

        while (ReferenceEquals(_backend, backend) && backend.GetAvailablePacketCount() > 0)
        {
            if (maxPackets > 0 && processed >= maxPackets)
            {
                break;
            }

            processed++;
            var sender = backend.GetPacketPeer();
            var bytes = backend.GetPacket();
            if (bytes is null || bytes.Length == 0)
            {
                continue;
            }

            if (_codec.TryDecode(bytes, out var envelope, out var error))
            {
                MessageReceived?.Invoke(this, new PeerMessageReceivedEventArgs<TEnvelope>(sender, envelope, bytes.Length));
            }
            else
            {
                MessageDecodeFailed?.Invoke(
                    this,
                    new PeerMessageDecodeFailedEventArgs(sender, error ?? "decode_failed", bytes.Length));
            }
        }
    }

    private PeerSendResult SendFromClient(IGodotEnetPeerBackend backend, TEnvelope envelope, bool reliable)
    {
        if (backend.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Connected)
        {
            return PeerSendResult.NotSent("not_connected");
        }

        if (!TryEncodeOrReportFailure(NetworkingConstants.HostPeerId, envelope, reliable, out var payload, out var encodeError))
        {
            return PeerSendResult.EncodeFailed(encodeError);
        }

        var useReliable = ShouldUseReliable(reliable, payload.Length);
        var sendError = SendPacket(backend, NetworkingConstants.HostPeerId, payload, useReliable);
        return sendError is null
            ? new PeerSendResult(Succeeded: true, payload.Length, 1, 0)
            : new PeerSendResult(Succeeded: false, payload.Length, 0, 1, sendError);
    }

    private PeerSendResult SendFromHost(
        IGodotEnetPeerBackend backend,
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

        if (targetPeerId > 0)
        {
            return SendFromHostToSinglePeer(backend, envelope, targetPeerId, reliable);
        }

        return BroadcastFromHost(backend, envelope, reliable, outcomes);
    }

    private PeerSendResult SendFromHostToSinglePeer(
        IGodotEnetPeerBackend backend,
        TEnvelope envelope,
        int targetPeerId,
        bool reliable)
    {
        if (!_connectedPeers.Contains(targetPeerId))
        {
            return PeerSendResult.NotSent("peer_not_connected");
        }

        if (!TryEncodeOrReportFailure(targetPeerId, envelope, reliable, out var targetPayload, out var targetEncodeError))
        {
            return PeerSendResult.EncodeFailed(targetEncodeError);
        }

        var targetError = SendPacket(backend, targetPeerId, targetPayload, ShouldUseReliable(reliable, targetPayload.Length));
        return targetError is null
            ? new PeerSendResult(Succeeded: true, targetPayload.Length, 1, 0)
            : new PeerSendResult(Succeeded: false, targetPayload.Length, 0, 1, targetError);
    }

    private PeerSendResult BroadcastFromHost(
        IGodotEnetPeerBackend backend,
        TEnvelope envelope,
        bool reliable,
        ICollection<PeerSendOutcome>? outcomes)
    {
        if (!TryEncodeOrReportFailure(NetworkingConstants.BroadcastPeerId, envelope, reliable, out var broadcastPayload, out var broadcastEncodeError))
        {
            return PeerSendResult.EncodeFailed(broadcastEncodeError);
        }

        var useReliable = ShouldUseReliable(reliable, broadcastPayload.Length);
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
                var destinationPeerId = snapshot[i];
                if (!ReferenceEquals(_backend, backend))
                {
                    break;
                }

                if (!_connectedPeers.Contains(destinationPeerId))
                {
                    continue;
                }

                var sendError = SendPacket(backend, destinationPeerId, broadcastPayload, useReliable);
                if (sendError is null)
                {
                    sentCount++;
                    outcomes?.Add(new PeerSendOutcome(destinationPeerId, Succeeded: true, Error: null));
                }
                else
                {
                    failedCount++;
                    firstError ??= sendError;
                    outcomes?.Add(new PeerSendOutcome(destinationPeerId, Succeeded: false, sendError));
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

        return new PeerSendResult(failedCount == 0 && sentCount > 0, broadcastPayload.Length, sentCount, failedCount, firstError);
    }

    private bool TryEncodeOrReportFailure(
        int destinationPeerId,
        TEnvelope envelope,
        bool reliable,
        [NotNullWhen(true)] out byte[]? payload,
        out string? error)
    {
        if (_codec.TryEncode(envelope, out payload, out var encodeError))
        {
            error = null;
            return true;
        }

        error = encodeError ?? "encode_failed";
        PacketSendFailed?.Invoke(
            this,
            new PeerPacketSendFailedEventArgs(
                destinationPeerId,
                0,
                reliable,
                error));
        return false;
    }

    private bool ShouldUseReliable(bool requestedReliable, int payloadLength)
    {
        return requestedReliable || payloadLength > _options.ReliableUpgradeThresholdBytes;
    }

    private string? SendPacket(
        IGodotEnetPeerBackend backend,
        int destinationPeerId,
        byte[] payload,
        bool reliable)
    {
        var transferMode = reliable
            ? MultiplayerPeer.TransferModeEnum.Reliable
            : MultiplayerPeer.TransferModeEnum.UnreliableOrdered;
        var transferChannel = reliable ? _options.ReliableChannel : _options.UnreliableChannel;
        var error = backend.PutPacket(destinationPeerId, payload, transferMode, transferChannel);
        if (error != Error.Ok)
        {
            var errorName = error.ToString();
            PacketSendFailed?.Invoke(
                this,
                new PeerPacketSendFailedEventArgs(destinationPeerId, payload.Length, reliable, errorName));
            return errorName;
        }

        return null;
    }

    private void OnHostPeerConnected(object? sender, GodotEnetPeerEventArgs e)
    {
        var backend = _backend;
        if (_disposed || !_isHost || backend is null || e.PeerId is <= NetworkingConstants.HostPeerId or > int.MaxValue)
        {
            return;
        }

        var peerId = (int)e.PeerId;
        if (_connectedPeers.Contains(peerId))
        {
            return;
        }

        if (_connectedPeers.Count >= _maxClients)
        {
            backend.DisconnectPeer(peerId, force: true);
            return;
        }

        if (!_connectedPeers.Add(peerId))
        {
            return;
        }

        _connectedPeersSnapshot = null;
        _wasConnected = _connectedPeers.Count > 0;
        PeerConnected?.Invoke(this, new PeerConnectedEventArgs(peerId));
    }

    private void OnHostPeerDisconnected(object? sender, GodotEnetPeerEventArgs e)
    {
        var backend = _backend;
        if (_disposed || !_isHost || backend is null || e.PeerId is <= NetworkingConstants.HostPeerId or > int.MaxValue)
        {
            return;
        }

        var peerId = (int)e.PeerId;
        if (!_connectedPeers.Contains(peerId))
        {
            return;
        }

        var removed = false;
        var drainCompleted = false;
        try
        {
            if (backend is not null)
            {
                // 在通知主机对等体断开前先排空同帧已到达的尾部可靠报文，避免丢包或乱序。
                DrainPackets(backend, ignoreBudget: true);
            }

            drainCompleted = true;
        }
        finally
        {
            if (!_disposed && ReferenceEquals(_backend, backend) && _connectedPeers.Remove(peerId))
            {
                _connectedPeersSnapshot = null;
                _wasConnected = _connectedPeers.Count > 0;
                removed = true;
                if (!drainCompleted)
                {
                    _pendingDeferredPeerDisconnects.Enqueue(peerId);
                }
            }
        }

        if (!drainCompleted || !removed)
        {
            return;
        }

        LocalizedMessage detail = _options.PeerDisconnectedDetail;
        PeerDisconnected?.Invoke(
            this,
            new PeerDisconnectedEventArgs(peerId, PeerDisconnectReason.PeerDisconnected, detail));
        if (!_disposed && ReferenceEquals(_backend, backend))
        {
            Disconnected?.Invoke(
                this,
                new TransportDisconnectedEventArgs(PeerDisconnectReason.PeerDisconnected, detail, peerId));
        }
    }

    private ReadOnlyCollection<int> GetHostConnectedPeersSnapshot()
    {
        if (_connectedPeersSnapshot is not null)
        {
            return _connectedPeersSnapshot;
        }

        if (_connectedPeers.Count == 0)
        {
            _connectedPeersSnapshot = EmptyPeers;
            return EmptyPeers;
        }

        var snapshot = new int[_connectedPeers.Count];
        _connectedPeers.CopyTo(snapshot);
        Array.Sort(snapshot);
        _connectedPeersSnapshot = Array.AsReadOnly(snapshot);
        return _connectedPeersSnapshot;
    }

    private static void ValidatePort(int port)
    {
        if (port is < MinPort or > MaxPort)
        {
            throw new ArgumentOutOfRangeException(nameof(port), port, "Port must be between 1 and 65535.");
        }
    }

    private void ValidateMaxClients(int maxClients)
    {
        if (maxClients < 1 || maxClients > _options.MaxSupportedClients)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxClients),
                maxClients,
                "MaxClients must be between 1 and MaxSupportedClients.");
        }
    }
}
