// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Steam.Lobby;

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     基于 <see cref="ISteamSocketsBackend" /> 实现的引擎无关 Steam 对等传输状态机，实现
///     <see cref="IPeerTransport{TEnvelope}" />、<see cref="IPeerConnectionStatus" />、
///     <see cref="IPeerBroadcastReport{TEnvelope}" /> 与 <see cref="IPeerTransportDiagnostics" />。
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
public sealed partial class SteamPeerTransport<TEnvelope> : IPeerTransport<TEnvelope>,
    IPeerConnectionStatus, IPeerBroadcastReport<TEnvelope>, IPeerTransportDiagnostics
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
    private readonly TimeProvider _timeProvider;
    private readonly Action? _onDisposed;
    private readonly Dictionary<uint, int> _connToPeer = [];
    private readonly Dictionary<int, uint> _peerToConn = [];
    private readonly Dictionary<uint, ulong> _connToSteamId = [];
    private readonly Dictionary<ulong, uint> _steamIdToConn = [];
    private readonly Dictionary<uint, Queue<byte[]>> _deferredInbound = [];
    private readonly Dictionary<uint, PeerConnectionTelemetry> _peerTelemetry = [];
    private readonly Dictionary<uint, double> _pendingConnections = [];
    private readonly List<uint> _pendingTimeoutScratch = [];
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
        _timeProvider = resolvedOptions.TimeProvider ?? TimeProvider.System;
        _onDisposed = onDisposed;
        _handleSocketEventCallback = HandleSocketEvent;
        _receivePayloadCallback = OnInboundPayloadReceived;
        _backend.ConfigureSocketOptions(resolvedOptions.ToSocketConfigOptions());
    }

    /// <inheritdoc />
    public bool IsHost => _isHost;

    private bool IsBackendDisposed => _backend.IsDisposed;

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

        if (_isHost)
        {
            AdvancePendingHandshakeTimers(deltaSeconds);
        }

        _backend.DrainEvents(_handleSocketEventCallback);
        if (_disposed || !IsActive)
        {
            return;
        }

        if (_isHost)
        {
            EvictTimedOutPendingConnections();
            if (_disposed || !IsActive)
            {
                return;
            }
        }
        else if (!_wasConnected && _clientConnection != 0 && TryHandleConnectTimeout(deltaSeconds))
        {
            return;
        }

        PumpInboundMessages();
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
