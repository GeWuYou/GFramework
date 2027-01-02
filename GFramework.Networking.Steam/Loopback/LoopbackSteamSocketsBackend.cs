// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using GFramework.Networking.Steam.Transport;

namespace GFramework.Networking.Steam.Loopback;

/// <summary>
///     引擎无关的纯 .NET 本机 TCP 回环 <see cref="ISteamSocketsBackend" /> 实现，采用 4 字节小端长度前缀分帧，
///     支持在纯 .NET 集成测试与跨进程无头冒烟中确定性验证完整的 Steam 对等传输状态机。
/// </summary>
public sealed class LoopbackSteamSocketsBackend : ISteamSocketsBackend
{
    private const int FrameHeaderBytes = 4;
    private const int MaxFrameBytes = 16 * 1024 * 1024;
    private const int SendTimeoutMilliseconds = 2000;

    private readonly string _mockDir;
    private readonly ulong _localSteamId;
    private readonly int _preferredPort;
    private readonly Queue<SteamSocketEvent> _events = new();
    private readonly Dictionary<uint, LoopbackConnection> _connections = [];
    private readonly Dictionary<uint, Queue<byte[]>> _incomingPackets = [];
    private readonly HashSet<uint> _pendingAcceptHandles = [];
    private readonly byte[] _readScratch = new byte[16 * 1024];

    private TcpListener? _listener;
    private bool _isHost;
    private uint _listenHandle;
    private uint _clientHandle;
    private uint _nextHandle = 1;
    private ulong _targetHostSteamId;
    private TcpClient? _pendingClient;
    private Task? _pendingClientConnect;
    private string? _routeOwnerToken;
    private bool _disposed;

    /// <summary>
    ///     创建本机 TCP 回环套接字后端实例。
    /// </summary>
    /// <param name="mockDirectory">跨进程共享的路由协调目录。</param>
    /// <param name="localSteamId">本地模拟玩家的 64 位 SteamID。</param>
    /// <param name="preferredPort">房主优先绑定的本机回环 TCP 端口（0 表示临时端口）。</param>
    /// <exception cref="ArgumentException"><paramref name="mockDirectory" /> 为空或仅包含空白字符时抛出。</exception>
    public LoopbackSteamSocketsBackend(string mockDirectory, ulong localSteamId, int preferredPort = 0)
    {
        if (string.IsNullOrWhiteSpace(mockDirectory))
        {
            throw new ArgumentException("Mock directory must not be empty.", nameof(mockDirectory));
        }

        _mockDir = mockDirectory;
        _localSteamId = localSteamId;
        _preferredPort = preferredPort;
    }

    /// <inheritdoc />
    public bool IsDisposed => _disposed;

    /// <inheritdoc />
    public uint CreateListenSocket(int virtualPort)
    {
        CloseAll();
        var port = TryBindListener(_preferredPort, out var listener)
            ? ((IPEndPoint)listener!.LocalEndpoint).Port
            : 0;
        if (listener is null || port <= 0)
        {
            return 0;
        }

        _listener = listener;
        _isHost = true;
        _listenHandle = 1;
        var ownerToken = Guid.NewGuid().ToString("N");
        _routeOwnerToken = ownerToken;
        try
        {
            PublishHostRoute(port, ownerToken);
            return _listenHandle;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or TimeoutException)
        {
            _routeOwnerToken = null;
            _isHost = false;
            CloseAll();
            return 0;
        }
    }

    /// <inheritdoc />
    public void CloseListenSocket(uint listenSocket)
    {
        if (!_isHost || listenSocket != _listenHandle)
        {
            return;
        }

        CloseAll();
        TryDeleteOwnedHostRoute();
    }

    /// <inheritdoc />
    public uint Connect(ulong remoteSteamId, int virtualPort)
    {
        if (_isHost)
        {
            TryDeleteOwnedHostRoute();
        }

        CloseAll();
        var route = LoopbackSteamPlatform.ReadJson(
            LoopbackSteamPlatform.HostRoutePath(_mockDir, remoteSteamId),
            LoopbackSteamJsonContext.Default.LoopbackHostRouteRecord);
        if (route is null || route.Port <= 0)
        {
            return 0;
        }

        var client = new TcpClient(AddressFamily.InterNetwork)
        {
            NoDelay = true,
        };
        _isHost = false;
        _clientHandle = 1;
        _targetHostSteamId = remoteSteamId;
        _pendingClient = client;
        _pendingClientConnect = client.ConnectAsync(IPAddress.Loopback, route.Port);
        return _clientHandle;
    }

    /// <inheritdoc />
    public bool AcceptConnection(uint connection)
    {
        if (!_isHost || connection == 0 || !_pendingAcceptHandles.Remove(connection))
        {
            return false;
        }

        if (!_connections.TryGetValue(connection, out var entry))
        {
            return false;
        }

        entry.Accepted = true;
        _events.Enqueue(new SteamSocketEvent(
            connection,
            _listenHandle,
            0,
            SteamConnectionState.Connecting,
            SteamConnectionState.Connected));
        return true;
    }

    /// <inheritdoc />
    public void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)
    {
        if (connection == 0)
        {
            return;
        }

        if (!_isHost && connection == _clientHandle)
        {
            if (enableLinger && _connections.TryGetValue(connection, out var clientEntry))
            {
                TryGracefulShutdown(clientEntry.Socket);
            }

            CloseAll();
            return;
        }

        _pendingAcceptHandles.Remove(connection);
        _incomingPackets.Remove(connection);
        if (_connections.Remove(connection, out var entry))
        {
            if (enableLinger)
            {
                TryGracefulShutdown(entry.Socket);
            }

            entry.Dispose();
        }
    }

    /// <inheritdoc />
    public bool SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable)
    {
        if (connection == 0 || payload.IsEmpty || payload.Length > MaxFrameBytes)
        {
            return false;
        }

        if (!_connections.TryGetValue(connection, out var entry) || entry.ClosedNotified)
        {
            return false;
        }

        var frame = new byte[FrameHeaderBytes + payload.Length];
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(0, FrameHeaderBytes), payload.Length);
        payload.CopyTo(frame.AsSpan(FrameHeaderBytes));

        try
        {
            var socket = entry.Socket;
            socket.Blocking = true;
            socket.SendTimeout = SendTimeoutMilliseconds;
            var offset = 0;
            while (offset < frame.Length)
            {
                var written = socket.Send(frame, offset, frame.Length - offset, SocketFlags.None);
                if (written <= 0)
                {
                    return false;
                }

                offset += written;
            }

            return true;
        }
        catch (SocketException)
        {
            MarkConnectionClosed(connection, entry);
            return false;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public void FlushMessages(uint connection)
    {
        // TCP 套接字启用 NoDelay，长度前缀帧已同步写入内核发送缓冲区，无需额外缓冲冲刷。
    }

    /// <inheritdoc />
    public void ReceiveMessages(uint connection, Action<byte[]> onPayload)
    {
        ReceiveMessages(connection, maxMessages: 0, onPayload);
    }

    /// <inheritdoc />
    public void ReceiveMessages(uint connection, int maxMessages, Action<byte[]> onPayload)
    {
        ArgumentNullException.ThrowIfNull(onPayload);
        if (connection == 0)
        {
            return;
        }

        if (_connections.TryGetValue(connection, out var entry) && entry.Accepted)
        {
            PumpConnectionRead(connection, entry);
        }

        if (!_incomingPackets.TryGetValue(connection, out var queue))
        {
            return;
        }

        var remaining = maxMessages > 0 ? maxMessages : int.MaxValue;
        while (remaining > 0 && queue.Count > 0)
        {
            remaining--;
            onPayload(queue.Dequeue());
        }
    }

    /// <inheritdoc />
    public void ReceiveAllPendingMessages(uint connection, Action<byte[]> onPayload)
    {
        ReceiveMessages(connection, maxMessages: 0, onPayload);
    }

    /// <inheritdoc />
    public void DrainEvents(Action<SteamSocketEvent> onEvent)
    {
        ArgumentNullException.ThrowIfNull(onEvent);
        if (_isHost)
        {
            PumpHostAccepts();
        }
        else
        {
            PumpClientConnect();
        }

        PumpAllConnections();

        while (_events.Count > 0)
        {
            onEvent(_events.Dequeue());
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
        if (_isHost)
        {
            TryDeleteOwnedHostRoute();
        }

        CloseAll();
    }

    private void PumpHostAccepts()
    {
        if (_listener is null)
        {
            return;
        }

        while (_listener.Pending())
        {
            TcpClient accepted;
            try
            {
                accepted = _listener.AcceptTcpClient();
            }
            catch (SocketException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }

            accepted.NoDelay = true;
            var handle = _nextHandle++;
            _connections[handle] = new LoopbackConnection(accepted, accepted: false);
            _pendingAcceptHandles.Add(handle);
            _events.Enqueue(new SteamSocketEvent(
                handle,
                _listenHandle,
                0,
                SteamConnectionState.None,
                SteamConnectionState.Connecting));
        }
    }

    private void PumpClientConnect()
    {
        if (_pendingClientConnect is null || !_pendingClientConnect.IsCompleted)
        {
            return;
        }

        var connectTask = _pendingClientConnect;
        var client = _pendingClient;
        _pendingClientConnect = null;
        _pendingClient = null;

        if (connectTask.IsCompletedSuccessfully && client is not null && client.Connected)
        {
            client.NoDelay = true;
            _connections[_clientHandle] = new LoopbackConnection(client, accepted: true);
            _events.Enqueue(new SteamSocketEvent(
                _clientHandle,
                0,
                _targetHostSteamId,
                SteamConnectionState.Connecting,
                SteamConnectionState.Connected));
            return;
        }

        // 观察异常防止 UnobservedTaskException。
        _ = connectTask.Exception;
        client?.Dispose();
        _events.Enqueue(new SteamSocketEvent(
            _clientHandle,
            0,
            _targetHostSteamId,
            SteamConnectionState.Connecting,
            SteamConnectionState.ProblemDetectedLocally));
    }

    private void PumpAllConnections()
    {
        if (_connections.Count == 0)
        {
            return;
        }

        var handles = new List<uint>(_connections.Keys);
        foreach (var handle in handles)
        {
            if (_connections.TryGetValue(handle, out var entry) && entry.Accepted)
            {
                PumpConnectionRead(handle, entry);
            }
        }
    }

    private void PumpConnectionRead(uint handle, LoopbackConnection entry)
    {
        if (entry.ClosedNotified)
        {
            return;
        }

        var socket = entry.Socket;
        try
        {
            socket.Blocking = false;
            while (socket.Poll(0, SelectMode.SelectRead))
            {
                var read = socket.Receive(_readScratch, 0, _readScratch.Length, SocketFlags.None);
                if (read == 0)
                {
                    ExtractCompleteFrames(handle, entry);
                    MarkConnectionClosed(handle, entry);
                    return;
                }

                entry.AppendBytes(_readScratch, read);
                if (!ExtractCompleteFrames(handle, entry))
                {
                    MarkConnectionClosed(handle, entry);
                    return;
                }
            }
        }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.WouldBlock)
        {
            // 非阻塞套接字暂无更多可读字节。
        }
        catch (SocketException)
        {
            ExtractCompleteFrames(handle, entry);
            MarkConnectionClosed(handle, entry);
        }
        catch (ObjectDisposedException)
        {
            MarkConnectionClosed(handle, entry);
        }
    }

    private bool ExtractCompleteFrames(uint handle, LoopbackConnection entry)
    {
        while (entry.BufferedLength >= FrameHeaderBytes)
        {
            var payloadLength = BinaryPrimitives.ReadInt32LittleEndian(entry.BufferedSpan[..FrameHeaderBytes]);
            if (payloadLength <= 0 || payloadLength > MaxFrameBytes)
            {
                return false;
            }

            var totalFrameLength = FrameHeaderBytes + payloadLength;
            if (entry.BufferedLength < totalFrameLength)
            {
                break;
            }

            var payload = entry.BufferedSpan.Slice(FrameHeaderBytes, payloadLength).ToArray();
            entry.Consume(totalFrameLength);
            EnqueuePacket(handle, payload);
        }

        return true;
    }

    private void EnqueuePacket(uint handle, byte[] payload)
    {
        if (!_incomingPackets.TryGetValue(handle, out var queue))
        {
            queue = new Queue<byte[]>();
            _incomingPackets[handle] = queue;
        }

        queue.Enqueue(payload);
    }

    private void MarkConnectionClosed(uint handle, LoopbackConnection entry)
    {
        if (entry.ClosedNotified)
        {
            return;
        }

        entry.ClosedNotified = true;
        _events.Enqueue(new SteamSocketEvent(
            handle,
            _isHost ? _listenHandle : 0,
            _isHost ? 0 : _targetHostSteamId,
            SteamConnectionState.Connected,
            SteamConnectionState.ClosedByPeer));
    }

    private void CloseAll()
    {
        if (_listener is not null)
        {
            try
            {
                _listener.Stop();
            }
            catch (SocketException)
            {
            }

            _listener = null;
        }

        _pendingClient?.Dispose();
        _pendingClient = null;
        _pendingClientConnect = null;

        foreach (var entry in _connections.Values)
        {
            entry.Dispose();
        }

        _connections.Clear();
        _pendingAcceptHandles.Clear();
        _incomingPackets.Clear();
        _events.Clear();
        _listenHandle = 0;
        _clientHandle = 0;
    }

    private static bool TryBindListener(int preferredPort, out TcpListener? listener)
    {
        if (preferredPort > 0 && TryStartTcpListener(preferredPort, out listener))
        {
            return true;
        }

        return TryStartTcpListener(0, out listener);
    }

    private static bool TryStartTcpListener(int port, out TcpListener? listener)
    {
        var candidate = new TcpListener(IPAddress.Loopback, port);
        try
        {
            candidate.Start();
            listener = candidate;
            return true;
        }
        catch (SocketException)
        {
            try
            {
                candidate.Stop();
            }
            catch (SocketException)
            {
            }

            listener = null;
            return false;
        }
    }

    private static void TryGracefulShutdown(Socket socket)
    {
        try
        {
            socket.Shutdown(SocketShutdown.Send);
        }
        catch (SocketException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private void PublishHostRoute(int port, string ownerToken)
    {
        var routePath = LoopbackSteamPlatform.HostRoutePath(_mockDir, _localSteamId);
        LoopbackSteamPlatform.WithFileLock(
            routePath + ".lock",
            () =>
            {
                LoopbackSteamPlatform.WriteJsonAtomic(
                    routePath,
                    new LoopbackHostRouteRecord(_localSteamId, port, ownerToken),
                    LoopbackSteamJsonContext.Default.LoopbackHostRouteRecord);
            });
    }

    private void TryDeleteOwnedHostRoute()
    {
        var ownerToken = _routeOwnerToken;
        _routeOwnerToken = null;
        if (string.IsNullOrEmpty(ownerToken))
        {
            return;
        }

        var routePath = LoopbackSteamPlatform.HostRoutePath(_mockDir, _localSteamId);
        try
        {
            LoopbackSteamPlatform.WithFileLock(
                routePath + ".lock",
                () =>
                {
                    var current = LoopbackSteamPlatform.ReadJson(
                        routePath,
                        LoopbackSteamJsonContext.Default.LoopbackHostRouteRecord);
                    if (current is not null && string.Equals(current.OwnerToken, ownerToken, StringComparison.Ordinal))
                    {
                        LoopbackSteamPlatform.TryDeleteFile(routePath);
                    }
                });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or TimeoutException)
        {
        }
    }

    /// <summary>
    ///     本机回环房主路由协调记录。
    /// </summary>
    /// <param name="HostSteamId">房主 64 位模拟 SteamID。</param>
    /// <param name="Port">房主本地监听端口。</param>
    /// <param name="OwnerToken">用于安全清理归属路由的唯一令牌。</param>
    internal sealed record LoopbackHostRouteRecord(ulong HostSteamId, int Port, string OwnerToken);

    /// <summary>
    ///     封装单个本机回环 TCP 连接及其可变接收缓冲区，负责维护未消费字节窗口并按需压缩或扩容。
    /// </summary>
    /// <remarks>
    ///     所有权与复用策略：实例独占底层 <see cref="TcpClient" /> 与内部字节数组 <c>_buffer</c>。
    ///     已消费字节通过推进 <c>_offset</c> 实现零拷贝滑动；仅当尾部剩余空间不足以容纳新到达字节时，
    ///     才将有效窗口搬移回索引 0 或按二倍策略扩容；全部消费完毕后立即重置 <c>_offset = 0</c> 以复用整块缓冲区。
    /// </remarks>
    private sealed class LoopbackConnection : IDisposable
    {
        private readonly TcpClient _client;
        private byte[] _buffer = new byte[4096];
        private int _offset;
        private int _count;

        /// <summary>
        ///     使用已建立的 <see cref="TcpClient" /> 创建回环连接封装。
        /// </summary>
        /// <param name="client">由本实例接管释放责任的底层 TCP 客户端。</param>
        /// <param name="accepted">连接是否已处于可收发数据的已接受状态。</param>
        internal LoopbackConnection(TcpClient client, bool accepted)
        {
            _client = client;
            Accepted = accepted;
        }

        /// <summary>获取底层已连接 <see cref="Socket" /> 实例。</summary>
        internal Socket Socket => _client.Client;

        /// <summary>获取或设置该连接是否已被房主接受（客机出站连接创建即已接受）。</summary>
        internal bool Accepted
        {
            get; set;
        }

        /// <summary>获取或设置是否已向传输层派发过对端断开事件，防止重复通知。</summary>
        internal bool ClosedNotified
        {
            get; set;
        }

        /// <summary>获取当前接收缓冲区内尚未解析消费的有效字节长度。</summary>
        internal int BufferedLength => _count;

        /// <summary>获取当前接收缓冲区中有效未消费数据的只读切片视图。</summary>
        internal ReadOnlySpan<byte> BufferedSpan => _buffer.AsSpan(_offset, _count);

        /// <summary>
        ///     将新读取到的字节追加到接收缓冲区尾部，在必要时先压缩前部已消费空洞，再按需扩容。
        /// </summary>
        /// <param name="source">包含本次读取字节的暂存数组。</param>
        /// <param name="length">本次从 <paramref name="source" /> 起始位置复制的有效字节数。</param>
        internal void AppendBytes(byte[] source, int length)
        {
            if (_count == 0)
            {
                _offset = 0;
            }
            else if (_offset > 0 && _offset + _count + length > _buffer.Length)
            {
                Buffer.BlockCopy(_buffer, _offset, _buffer, 0, _count);
                _offset = 0;
            }

            var required = _offset + _count + length;
            if (required > _buffer.Length)
            {
                var nextCapacity = Math.Max(required, _buffer.Length * 2);
                Array.Resize(ref _buffer, nextCapacity);
            }

            Buffer.BlockCopy(source, 0, _buffer, _offset + _count, length);
            _count += length;
        }

        /// <summary>
        ///     从接收窗口头部消费指定字节数；当剩余有效长度为 0 时重置偏移以复用整个缓冲区。
        /// </summary>
        /// <param name="byteCount">已解析并出队的帧字节数。</param>
        internal void Consume(int byteCount)
        {
            _offset += byteCount;
            _count -= byteCount;
            if (_count == 0)
            {
                _offset = 0;
            }
        }

        /// <summary>释放底层 <see cref="TcpClient" /> 资源。</summary>
        public void Dispose()
        {
            _client.Dispose();
        }
    }
}
