// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Runtime.ExceptionServices;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Steam.Lobby;

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     基于 <see cref="ISteamSocketsBackend" /> 实现的引擎无关 Steam 对等传输状态机，实现
///     <see cref="IPeerTransport{TEnvelope}" /> 与 <see cref="IPeerConnectionStatus" />。
/// </summary>
/// <typeparam name="TEnvelope">在传输边界上收发的协议顶层信封类型。</typeparam>
/// <remarks>
///     <para>
///         线程安全：该传输面向单线程游戏循环或专用轮询线程设计，不是线程安全类型。调用方应在统一线程上执行
///         <see cref="StartHost" />、<see cref="JoinHost" />、<see cref="Poll" />、<see cref="Send" />、
///         <see cref="Close" /> 与 <see cref="Dispose" />。
///     </para>
///     <para>
///         重连与退房语义：<see cref="Close" /> 仅关闭当前活跃套接字，保留客机重连目标且不触发
///         <c>onDisposed</c> 退房清理回调，以便在局内断线重连宽限窗口内保留 Steam 大厅归属；
///         <see cref="Dispose" /> 负责永久销毁传输、触发一次退房回调并释放底层后端。
///     </para>
/// </remarks>
public sealed class SteamPeerTransport<TEnvelope> : IPeerTransport<TEnvelope>,
      IPeerConnectionStatus, IPeerBroadcastReport<TEnvelope>
{
    /// <summary>Steam 对等监听与拨号的默认虚拟端口索引。</summary>
    public const int DefaultVirtualPort = 0;

    private const int SupersededByReconnectReasonCode = 1004;
    private const string SupersededByReconnectReason = "superseded_by_reconnect";
    private const int InboundQueueOverflowReasonCode = 1005;
    private const string InboundQueueOverflowReason = "inbound_queue_overflow";
    private static readonly ReadOnlyCollection<int> EmptyPeers = Array.AsReadOnly(Array.Empty<int>());
    private static readonly ReadOnlyCollection<int> HostOnlyPeers = Array.AsReadOnly([NetworkingConstants.HostPeerId]);

    private readonly IPacketCodec<TEnvelope> _codec;
    private readonly ISteamSocketsBackend _backend;
    private readonly SteamPeerTransportOptions _options;
    private readonly Action? _onDisposed;
    private readonly Dictionary<uint, int> _connToPeer = [];
    private readonly Dictionary<int, uint> _peerToConn = [];
    private readonly Dictionary<uint, ulong> _connToSteamId = [];
    private readonly Dictionary<ulong, uint> _steamIdToConn = [];
    private readonly Dictionary<uint, Queue<byte[]>> _deferredInbound = [];
    private readonly HashSet<uint> _pendingConnections = [];
    private readonly Dictionary<uint, LinkedListNode<uint>> _evictedConnections = [];
    private readonly LinkedList<uint> _evictedOrder = new();
    private readonly Queue<int> _pendingLocalDisconnects = new();
    private readonly HashSet<int> _connectedPeers = [];
    private readonly List<KeyValuePair<int, uint>> _broadcastScratch = [];
    private readonly List<KeyValuePair<uint, int>> _pollScratch = [];
    private readonly Action<SteamSocketEvent> _handleSocketEventCallback;
    private readonly Action<byte[]> _receivePayloadCallback;
    private ReadOnlyCollection<int>? _connectedPeersSnapshot;
    private bool _broadcastScratchInUse;
    private bool _pollScratchInUse;
    private uint _activeDrainConnection;
    private int _activeDrainSenderPeerId;
    private int _activeDrainBudget;
    private bool _activeDrainEnforceBudget;

    private bool _disposed;
    private bool _disposedCallbackFired;
    private bool _isHost;
    private int _maxClients = 1;
    private int _virtualPort = DefaultVirtualPort;
    private uint _listenSocket;
    private uint _clientConnection;
    private ulong _localHostSteamId;
    private ulong _targetHostSteamId;
    private bool _wasConnected;
    private double _connectingElapsed;
    private int? _remotePeerId;
    private int _nextPeerId = NetworkingConstants.HostPeerId + 1;
    private int _hostPollStartIndex;

    /// <summary>
    ///     使用指定协议编解码器、套接字后端与可选配置创建 Steam 对等传输实例。
    /// </summary>
    /// <param name="codec">用于收发信封的协议编解码器。</param>
    /// <param name="backend">底层 Steam 对等套接字后端（生产 SDR 或回环/测试桩）。</param>
    /// <param name="options">可选的超时、MTU 自动升级阈值、并发上限与本地化断连文案配置。</param>
    /// <param name="onDisposed">在 <see cref="Dispose" /> 首次执行时触发的可选清理回调（通常用于离开关联大厅）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="codec" /> 或 <paramref name="backend" /> 为 <see langword="null" /> 时抛出。</exception>
    public SteamPeerTransport(
        IPacketCodec<TEnvelope> codec,
        ISteamSocketsBackend backend,
        SteamPeerTransportOptions? options = null,
        Action? onDisposed = null)
    {
        ArgumentNullException.ThrowIfNull(codec);
        ArgumentNullException.ThrowIfNull(backend);

        var resolvedOptions = options ?? new SteamPeerTransportOptions();
        SteamPeerTransportOptions.Validate(resolvedOptions);

        _codec = codec;
        _backend = backend;
        _options = resolvedOptions;
        _onDisposed = onDisposed;
        _handleSocketEventCallback = HandleSocketEvent;
        _receivePayloadCallback = OnInboundPayloadReceived;
        _backend.ConfigureSocketOptions(resolvedOptions.ToSocketConfigOptions());
    }

    /// <inheritdoc />
    public bool IsHost => _isHost;

    private bool IsBackendDisposed => _backend is SteamworksSocketsBackend { IsDisposed: true };

    /// <inheritdoc />
    public bool IsActive => !_disposed && !IsBackendDisposed && (_isHost ? _listenSocket != 0 : _clientConnection != 0);

    /// <inheritdoc />
    public bool IsConnected => !_disposed && !IsBackendDisposed && (_isHost ? _connectedPeers.Count > 0 : _wasConnected);

    /// <inheritdoc />
    public bool CanReconnect => !_disposed && !IsBackendDisposed && !_isHost && !IsActive && _targetHostSteamId != 0;

    /// <inheritdoc />
    public PeerConnectionState ConnectionState
    {
        get
        {
            if (_disposed)
            {
                return PeerConnectionState.Disposed;
            }

            if (IsBackendDisposed)
            {
                return PeerConnectionState.Disconnected;
            }

            if (IsConnected)
            {
                return PeerConnectionState.Connected;
            }

            if (IsActive)
            {
                return IsHost ? PeerConnectionState.Listening : PeerConnectionState.Connecting;
            }

            return IsHost || CanReconnect ? PeerConnectionState.Disconnected : PeerConnectionState.Idle;
        }
    }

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
    public string EndpointAddress => _isHost
        ? (_localHostSteamId > 0 ? SteamEndpointAddress.FormatHostAddress(_localHostSteamId) : string.Empty)
        : (_targetHostSteamId > 0 ? SteamEndpointAddress.FormatHostAddress(_targetHostSteamId) : string.Empty);

    /// <inheritdoc />
    public int EndpointPort => _virtualPort;

    /// <summary>
    ///     获取当前允许接入的最大远程客机数量。
    /// </summary>
    public int MaxClients => _maxClients;

    /// <summary>
    ///     获取当前保留的已驱逐连接句柄历史条目数量（用于回归测试验证历史队列有界性）。
    /// </summary>
    internal int EvictedHistoryCount => _evictedOrder.Count;

    /// <summary>
    ///     尝试获取指定对等体底层 SDR 连接的实时发送队列积压、延迟与吞吐诊断快照。
    /// </summary>
    /// <param name="peerId">
    ///     目标对等体标识；主机模式传入已连入的远程客机标识，客机模式传入 <see cref="NetworkingConstants.HostPeerId" />。
    /// </param>
    /// <param name="diagnostics">查询成功时输出的实时连接诊断快照；未连接、已释放或后端不支持时为默认值。</param>
    /// <returns>成功获取实时诊断信息返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    public bool TryGetPeerDiagnostics(int peerId, out SteamConnectionDiagnostics diagnostics)
    {
        if (_disposed || !IsActive)
        {
            diagnostics = default;
            return false;
        }

        if (_isHost)
        {
            if (!_peerToConn.TryGetValue(peerId, out var conn))
            {
                diagnostics = default;
                return false;
            }

            return _backend.TryGetConnectionDiagnostics(conn, out diagnostics);
        }

        if (peerId != NetworkingConstants.HostPeerId || !_wasConnected || _clientConnection == 0)
        {
            diagnostics = default;
            return false;
        }

        return _backend.TryGetConnectionDiagnostics(_clientConnection, out diagnostics);
    }

    /// <summary>
    ///     尝试获取指定已连接对等体关联的 64 位 SteamID。
    /// </summary>
    /// <param name="peerId">
    ///     目标对等体标识；主机模式传入已连入的远程客机标识，客机模式传入 <see cref="NetworkingConstants.HostPeerId" />。
    /// </param>
    /// <param name="steamId">查询成功时输出的非零 64 位 SteamID；未连接、已释放或未记录远端 SteamID 时为 0。</param>
    /// <returns>目标对等体当前处于已连接状态且存在非零 SteamID 记录时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    public bool TryGetPeerSteamId(int peerId, out ulong steamId)
    {
        if (_disposed || !IsActive)
        {
            steamId = 0;
            return false;
        }

        if (_isHost)
        {
            if (_peerToConn.TryGetValue(peerId, out var conn) &&
                _connToSteamId.TryGetValue(conn, out var mappedSteamId) &&
                mappedSteamId != 0)
            {
                steamId = mappedSteamId;
                return true;
            }

            steamId = 0;
            return false;
        }

        if (peerId == NetworkingConstants.HostPeerId &&
            _wasConnected &&
            _clientConnection != 0 &&
            _targetHostSteamId != 0)
        {
            steamId = _targetHostSteamId;
            return true;
        }

        steamId = 0;
        return false;
    }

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
    ///     启动房主监听，接受来自远端 Steam 对等体的入站连接。
    /// </summary>
    /// <param name="localSteamId">房主本地 64 位 SteamID。</param>
    /// <param name="maxClients">允许同时接入的最大客机数量（必须在 <c>[1, MaxSupportedClients]</c> 范围内）。</param>
    /// <param name="virtualPort">虚拟监听端口索引，默认 0。</param>
    /// <returns>监听创建成功返回 <see langword="true" />。</returns>
    /// <exception cref="ObjectDisposedException">传输已释放时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxClients" /> 超出允许范围时抛出。</exception>
    public bool StartHost(ulong localSteamId, int maxClients, int virtualPort = DefaultVirtualPort)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (maxClients < 1 || maxClients > _options.MaxSupportedClients)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxClients),
                maxClients,
                string.Create(CultureInfo.InvariantCulture, $"maxClients must be within [1, {_options.MaxSupportedClients}]."));
        }

        CloseSocketsOnly();
        var listen = _backend.CreateListenSocket(virtualPort);
        if (listen == 0)
        {
            return false;
        }

        _isHost = true;
        _maxClients = maxClients;
        _virtualPort = virtualPort;
        _listenSocket = listen;
        _localHostSteamId = localSteamId;
        _targetHostSteamId = 0;
        _wasConnected = false;
        _connectingElapsed = 0.0;
        _remotePeerId = null;
        return true;
    }

    /// <summary>
    ///     建房后动态调整房主允许接入的最大远程客机数量（不强踢已连入对等体）。
    /// </summary>
    /// <param name="maxClients">新的客机数量上限（必须在 <c>[1, MaxSupportedClients]</c> 范围内）。</param>
    /// <exception cref="ObjectDisposedException">传输已释放时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxClients" /> 超出允许范围时抛出。</exception>
    public void SetMaxClients(int maxClients)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (maxClients < 1 || maxClients > _options.MaxSupportedClients)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxClients),
                maxClients,
                string.Create(CultureInfo.InvariantCulture, $"maxClients must be within [1, {_options.MaxSupportedClients}]."));
        }

        _maxClients = maxClients;
    }

    /// <summary>
    ///     作为客机向目标房主的 64 位 SteamID 发起对等连接。
    /// </summary>
    /// <param name="hostSteamId">目标房主的 64 位 SteamID。</param>
    /// <param name="virtualPort">目标虚拟端口索引，默认 0。</param>
    /// <returns>连接请求成功提交返回 <see langword="true" />。</returns>
    /// <exception cref="ObjectDisposedException">传输已释放时抛出。</exception>
    public bool JoinHost(ulong hostSteamId, int virtualPort = DefaultVirtualPort)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (hostSteamId == 0)
        {
            return false;
        }

        CloseSocketsOnly();
        var connection = _backend.Connect(hostSteamId, virtualPort);
        if (connection == 0)
        {
            return false;
        }

        _isHost = false;
        _maxClients = 1;
        _virtualPort = virtualPort;
        _clientConnection = connection;
        _targetHostSteamId = hostSteamId;
        _localHostSteamId = 0;
        _wasConnected = false;
        _connectingElapsed = 0.0;
        _remotePeerId = null;
        return true;
    }

    /// <inheritdoc />
    public bool TryReconnect()
    {
        if (!CanReconnect)
        {
            return false;
        }

        return JoinHost(_targetHostSteamId, _virtualPort);
    }

    /// <inheritdoc />
    public void Poll(double deltaSeconds = 0.0)
    {
        if (_disposed || !IsActive)
        {
            return;
        }

        if (_isHost && !DrainPendingLocalDisconnects())
        {
            return;
        }

        _backend.DrainEvents(_handleSocketEventCallback);
        if (_disposed || !IsActive)
        {
            return;
        }

        if (!_isHost && !_wasConnected && _clientConnection != 0 && TryHandleConnectTimeout(deltaSeconds))
        {
            return;
        }

        PumpInboundMessages();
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
        _connectedPeers.Remove(peerId);
        _connectedPeersSnapshot = null;
        _wasConnected = _connectedPeers.Count > 0;
        TrackEvictedConnection(conn);
        _pendingLocalDisconnects.Enqueue(peerId);
        _backend.FlushMessages(conn);
        _backend.CloseConnection(conn, 1000, "peer_disconnected_flush", enableLinger: true);
    }

    /// <summary>
    ///     仅关闭当前活跃套接字，保留客机重连目标与 Steam 房间归属；永久退房与后端释放由 <see cref="Dispose" /> 负责。
    /// </summary>
    public void Close()
    {
        CloseSocketsOnly();
    }

    /// <summary>
    ///     永久销毁传输实例：关闭全部套接字、触发一次退房清理回调并释放底层后端。
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        CloseSocketsOnly();
        FireDisposedOnce();
        _backend.Dispose();
    }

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
                PeerDisconnectReason.HostDisconnected,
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
            !_pendingConnections.Contains(socketEvent.ConnectionHandle) &&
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
        if (_connToPeer.ContainsKey(connectionHandle) || _pendingConnections.Contains(connectionHandle))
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

        _pendingConnections.Add(connectionHandle);
        TrackConnectionSteamId(connectionHandle, socketEvent.RemoteSteamId);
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
        var detail = _options.PeerDisconnectedDetail;
        PeerDisconnected?.Invoke(
            this,
            new PeerDisconnectedEventArgs(
                peerId,
                PeerDisconnectReason.PeerDisconnected,
                detail,
                transportErrorCode,
                diagnosticReason));
        Disconnected?.Invoke(
            this,
            new TransportDisconnectedEventArgs(
                PeerDisconnectReason.PeerDisconnected,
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
                _backend.CloseConnection(dropped, socketEvent.EndReason, socketEvent.DebugReason, enableLinger: false);
                shouldNotify = true;
            }
        }

        // 即使断连前冲刷报文期间业务回调抛错，也必须发出客机断连通知以免上层停留在已连接态。
        if (shouldNotify)
        {
            var disconnectReason = wasConnected ? PeerDisconnectReason.HostDisconnected : PeerDisconnectReason.ConnectFailed;
            var detail = wasConnected ? _options.HostDisconnectedDetail : _options.ConnectFailedDetail;
            var transportErrorCode = socketEvent.EndReason != 0 ? socketEvent.EndReason : (int?)null;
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

        foreach (var pending in _pendingConnections.ToArray())
        {
            _backend.CloseConnection(pending, 1000, "transport_closed", enableLinger: false);
        }

        _connToPeer.Clear();
        _peerToConn.Clear();
        _connToSteamId.Clear();
        _steamIdToConn.Clear();
        _deferredInbound.Clear();
        _pendingConnections.Clear();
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

    private void FireDisposedOnce()
    {
        if (_disposedCallbackFired)
        {
            return;
        }

        _disposedCallbackFired = true;
        _onDisposed?.Invoke();
    }
}
