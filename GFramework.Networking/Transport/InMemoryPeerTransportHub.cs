// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;
using GFramework.Core.Abstractions.Localization;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Networking.Transport;

/// <summary>
///     基于真实 <see cref="IPacketCodec{TEnvelope}" /> 编解码的进程内环回传输枢纽，
///     用于在无引擎、无真实套接字的纯 C# 测试中确定性地验证主机与多客机联机流程。
/// </summary>
/// <typeparam name="TEnvelope">协议顶层信封类型。</typeparam>
/// <remarks>
///     线程安全：该测试与模拟枢纽面向单线程确定性测试循环设计，不保证跨线程并发调用的安全性。
///     所有报文均先经由 <see cref="IPacketCodec{TEnvelope}" /> 序列化为独立字节数组并写入接收队列，
///     再在接收方显式调用 <see cref="IPeerTransport{TEnvelope}.Poll" /> 时解码并派发事件。
/// </remarks>
public sealed class InMemoryPeerTransportHub<TEnvelope>
{
    private readonly Dictionary<int, InMemoryPeerTransport<TEnvelope>> _clientsByPeerId = [];
    private int _nextPeerId = NetworkingConstants.HostPeerId + 1;
    private InMemoryPeerTransport<TEnvelope>? _host;

    /// <summary>
    ///     使用指定协议编解码器初始化内存环回传输枢纽。
    /// </summary>
    /// <param name="codec">主机与客户端共用的协议报文编解码器。</param>
    /// <exception cref="ArgumentNullException"><paramref name="codec" /> 为 <see langword="null" /> 时抛出。</exception>
    public InMemoryPeerTransportHub(IPacketCodec<TEnvelope> codec)
    {
        ArgumentNullException.ThrowIfNull(codec);
        Codec = codec;
    }

    /// <summary>
    ///     获取枢纽使用的协议报文编解码器。
    /// </summary>
    public IPacketCodec<TEnvelope> Codec
    {
        get;
    }

    /// <summary>
    ///     获取当前已绑定的活动主机传输；无主机时为 <see langword="null" />。
    /// </summary>
    public InMemoryPeerTransport<TEnvelope>? Host => _host;

    /// <summary>
    ///     创建并激活一个新的主机环回传输端（自动关闭旧主机）。
    /// </summary>
    /// <param name="maxClients">允许接纳的最大远程客户端数量（至少为 1）。</param>
    /// <param name="port">逻辑监听端口，用于测试端点记录。</param>
    /// <returns>新的主机环回传输实例。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxClients" /> 小于 1 或端口为负数时抛出。</exception>
    public InMemoryPeerTransport<TEnvelope> CreateHost(int maxClients = 4, int port = 0)
    {
        if (maxClients < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxClients), maxClients, "MaxClients must be at least 1.");
        }

        if (port < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(port), port, "Port cannot be negative.");
        }

        _host?.Close();
        var host = InMemoryPeerTransport<TEnvelope>.CreateHost(this, maxClients, port);
        _host = host;
        return host;
    }

    /// <summary>
    ///     创建一个客户端环回传输端，并尝试连接当前活动主机。
    /// </summary>
    /// <param name="hostAddress">逻辑主机地址，供端点记录与重连使用。</param>
    /// <param name="port">逻辑主机端口。</param>
    /// <param name="connectTimeoutSeconds">当无活动主机时触发建连超时的秒数上限。</param>
    /// <returns>新的客户端环回传输实例。</returns>
    /// <exception cref="ArgumentException"><paramref name="hostAddress" /> 为空白时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">端口为负数或超时小于等于 0 时抛出。</exception>
    public InMemoryPeerTransport<TEnvelope> CreateClient(
        string hostAddress = "loopback",
        int port = 0,
        double connectTimeoutSeconds = 8.0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hostAddress);
        if (port < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(port), port, "Port cannot be negative.");
        }

        if (!double.IsFinite(connectTimeoutSeconds) || connectTimeoutSeconds <= 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(connectTimeoutSeconds),
                connectTimeoutSeconds,
                "ConnectTimeoutSeconds must be finite and positive.");
        }

        var client = InMemoryPeerTransport<TEnvelope>.CreateClient(this, hostAddress, port, connectTimeoutSeconds);
        TryConnectClient(client);
        return client;
    }

    /// <summary>
    ///     向指定目标端注入原始字节载荷，用于测试损坏报文与 <see cref="IPeerTransport{TEnvelope}.MessageDecodeFailed" /> 路径。
    /// </summary>
    /// <param name="target">目标环回传输实例。</param>
    /// <param name="senderPeerId">声称的发送方对等体标识。</param>
    /// <param name="rawPayload">原始字节载荷。</param>
    /// <exception cref="ArgumentNullException"><paramref name="target" /> 或 <paramref name="rawPayload" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="target" /> 不属于当前环回枢纽时抛出。</exception>
    public void InjectRawPacket(InMemoryPeerTransport<TEnvelope> target, int senderPeerId, byte[] rawPayload)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(rawPayload);
        if (!ReferenceEquals(target.Hub, this))
        {
            throw new ArgumentException("Target transport does not belong to this hub.", nameof(target));
        }

        target.EnqueuePacket(senderPeerId, [.. rawPayload]);
    }

    /// <summary>
    ///     尝试将客户端环回端接入当前活动主机，并在房间满员时排入拒连通知。
    /// </summary>
    /// <param name="client">待接入的客户端环回端。</param>
    /// <returns>接入成功返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    internal bool TryConnectClient(InMemoryPeerTransport<TEnvelope> client)
    {
        if (_host is null || !_host.IsActive)
        {
            return false;
        }

        if (_clientsByPeerId.Count >= _host.MaxClients)
        {
            client.ScheduleConnectFailure(PeerDisconnectReason.RoomFull);
            return false;
        }

        var peerId = AllocatePeerId();
        _clientsByPeerId[peerId] = client;
        client.MarkPendingConnected(peerId);
        _host.EnqueueHostPeerConnected(peerId);
        return true;
    }

    /// <summary>
    ///     将客户端编码后的字节报文投递至当前活动主机收件箱。
    /// </summary>
    /// <param name="client">发送方客户端环回端。</param>
    /// <param name="payload">原始字节载荷。</param>
    /// <returns>成功入队返回 <see langword="true" />；主机关闭或客户端席位已移除时返回 <see langword="false" />。</returns>
    internal bool TrySendFromClient(InMemoryPeerTransport<TEnvelope> client, byte[] payload)
    {
        if (_host is null || !_host.IsActive || client.AssignedPeerId is not { } peerId)
        {
            return false;
        }

        if (!_clientsByPeerId.ContainsKey(peerId))
        {
            return false;
        }

        _host.EnqueuePacket(peerId, [.. payload]);
        return true;
    }

    /// <summary>
    ///     将主机编码后的字节报文投递至指定客户端收件箱。
    /// </summary>
    /// <param name="targetPeerId">目标客户端对等体标识（必须大于 0）。</param>
    /// <param name="payload">原始字节载荷。</param>
    /// <returns>成功入队返回 <see langword="true" />；目标客户端已关闭或不存在时返回 <see langword="false" />。</returns>
    internal bool TrySendFromHostToPeer(int targetPeerId, byte[] payload)
    {
        if (targetPeerId <= 0 ||
            !_clientsByPeerId.TryGetValue(targetPeerId, out var client) ||
            !client.IsActive)
        {
            return false;
        }

        client.EnqueuePacket(NetworkingConstants.HostPeerId, [.. payload]);
        return true;
    }

    /// <summary>
    ///     由主机侧发起断开指定客户端，并按冲刷策略保留或丢弃其尚未读取的收件箱报文。
    /// </summary>
    /// <param name="peerId">待断开的客户端对等体标识。</param>
    /// <param name="flushQueuedPackets">为 <see langword="true" /> 时保留已入队报文供客户端断连前读取。</param>
    internal void DisconnectClientFromHost(int peerId, bool flushQueuedPackets)
    {
        if (!_clientsByPeerId.Remove(peerId, out var client))
        {
            return;
        }

        if (!flushQueuedPackets)
        {
            client.DiscardQueuedPackets();
        }

        client.ScheduleHostDisconnect(PeerDisconnectReason.HostDisconnected);
        _host?.EnqueueHostPeerDisconnected(peerId, PeerDisconnectReason.PeerDisconnected);
    }

    /// <summary>
    ///     在客户端主动关闭时将其从枢纽移除并通知主机。
    /// </summary>
    /// <param name="client">已关闭的客户端环回端。</param>
    internal void NotifyClientClosed(InMemoryPeerTransport<TEnvelope> client)
    {
        if (client.AssignedPeerId is not { } peerId)
        {
            return;
        }

        if (_clientsByPeerId.Remove(peerId))
        {
            _host?.EnqueueHostPeerDisconnected(peerId, PeerDisconnectReason.PeerDisconnected);
        }
    }

    /// <summary>
    ///     在主机主动关闭时解除枢纽绑定并向所有在线客户端排入主机断开事件。
    /// </summary>
    /// <param name="host">已关闭的主机环回端。</param>
    internal void NotifyHostClosed(InMemoryPeerTransport<TEnvelope> host)
    {
        if (!ReferenceEquals(_host, host))
        {
            return;
        }

        _host = null;
        foreach (var client in _clientsByPeerId.Values.ToArray())
        {
            client.ScheduleHostDisconnect(PeerDisconnectReason.HostDisconnected);
        }

        _clientsByPeerId.Clear();
    }

    private int AllocatePeerId()
    {
        while (_nextPeerId <= NetworkingConstants.HostPeerId || _clientsByPeerId.ContainsKey(_nextPeerId))
        {
            _nextPeerId = _nextPeerId == int.MaxValue
                ? NetworkingConstants.HostPeerId + 1
                : _nextPeerId + 1;
        }

        return _nextPeerId++;
    }
}
