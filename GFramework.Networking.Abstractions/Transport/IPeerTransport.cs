// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     定义引擎无关、按帧轮询驱动的对等体消息传输抽象。
/// </summary>
/// <typeparam name="TEnvelope">在传输边界上收发的协议顶层信封类型。</typeparam>
/// <remarks>
///     实现应自主管理底层套接字或会话连接，避免隐式篡改宿主引擎的全局多人网络状态。
///     所有连接状态推进与入站事件回调均在调用方显式调用 <see cref="Poll" /> 时按确定性顺序触发；
///     出站发送失败事件 <see cref="PacketSendFailed" /> 除外，它可在 <see cref="Send" /> 返回前同步触发（即使不在 <see cref="Poll" /> 内）。
/// </remarks>
public interface IPeerTransport<TEnvelope> : IDisposable
{
    /// <summary>
    ///     获取当前传输是否以权威主机模式运行。
    /// </summary>
    bool IsHost
    {
        get;
    }

    /// <summary>
    ///     获取底层监听或客户端连接句柄是否处于活动状态。
    /// </summary>
    bool IsActive
    {
        get;
    }

    /// <summary>
    ///     获取主机侧是否至少连入一名远程对等体，或客户端侧是否已连上主机。
    /// </summary>
    bool IsConnected
    {
        get;
    }

    /// <summary>
    ///     获取主机侧当前最小的已连接远程对等体标识，或客户端侧连接后的 <see cref="NetworkingConstants.HostPeerId" />。
    /// </summary>
    int? RemotePeerId
    {
        get;
    }

    /// <summary>
    ///     获取当前所有已连接远程对等体标识的有序快照。
    /// </summary>
    IReadOnlyCollection<int> ConnectedPeers
    {
        get;
    }

    /// <summary>
    ///     获取用于席位持久化与断线重连的规范端点地址。
    /// </summary>
    string EndpointAddress
    {
        get;
    }

    /// <summary>
    ///     获取当前监听端口（主机模式）或目标端口（客户端模式）。
    /// </summary>
    int EndpointPort
    {
        get;
    }

    /// <summary>
    ///     当主机接纳新远程对等体，或客户端成功连上主机时触发。
    /// </summary>
    event EventHandler<PeerConnectedEventArgs>? PeerConnected;

    /// <summary>
    ///     当主机侧某个已连接的远程对等体断开时触发。
    /// </summary>
    event EventHandler<PeerDisconnectedEventArgs>? PeerDisconnected;

    /// <summary>
    ///     当已连接对等体掉线、主机断开、建连失败或建连超时时触发。
    /// </summary>
    event EventHandler<TransportDisconnectedEventArgs>? Disconnected;

    /// <summary>
    ///     当收到并成功解码一条协议信封时触发。
    /// </summary>
    event EventHandler<PeerMessageReceivedEventArgs<TEnvelope>>? MessageReceived;

    /// <summary>
    ///     当收到的原始报文未能通过编解码或校验时触发。
    /// </summary>
    event EventHandler<PeerMessageDecodeFailedEventArgs>? MessageDecodeFailed;

    /// <summary>
    ///     当单个出站报文因 <see cref="IPacketCodec{TEnvelope}.TryEncode" /> 返回 <see langword="false" /> 而编码失败，或被底层传输拒绝发送时触发，避免因报文超限等常见失败直接打断宿主轮询主循环。
    /// </summary>
    /// <remarks>
    ///     与入站和连接生命周期回调不同，该事件可在调用 <see cref="Send" /> 期间、于 <see cref="Send" /> 返回前同步触发（即使未调用 <see cref="Poll" />）。
    /// </remarks>
    event EventHandler<PeerPacketSendFailedEventArgs>? PacketSendFailed;

    /// <summary>
    ///     轮询底层网络事件并派发所有已到达报文；建议在主循环每帧或每固定步调用。
    /// </summary>
    /// <param name="deltaSeconds">自上次轮询以来经过的秒数，用于计算客户端建连超时。</param>
    void Poll(double deltaSeconds = 0.0);

    /// <summary>
    ///     编码并发送协议信封，同步返回包含编码字节数与送达/失败计数的 <see cref="PeerSendResult" />；
    ///     在主机模式下当 <paramref name="targetPeerId" /> 为 <see cref="NetworkingConstants.BroadcastPeerId" /> 时向所有已连接对等体广播。
    /// </summary>
    /// <param name="envelope">待发送的协议信封。</param>
    /// <param name="targetPeerId">目标对等体标识；客户端模式忽略该值并固定发往主机。</param>
    /// <param name="reliable">是否优先使用可靠有序传输。</param>
    /// <returns>本次发送的同步结构化结果。</returns>
    PeerSendResult TrySend(
        TEnvelope envelope,
        int targetPeerId = NetworkingConstants.BroadcastPeerId,
        bool reliable = true);

    /// <summary>
    ///     编码并发送协议信封；在主机模式下当 <paramref name="targetPeerId" /> 为
    ///     <see cref="NetworkingConstants.BroadcastPeerId" /> 时向所有已连接对等体广播。
    /// </summary>
    /// <remarks>
    ///     当 <see cref="IPacketCodec{TEnvelope}.TryEncode" /> 返回 <see langword="false" />（例如载荷为空或超过上限）或底层传输拒绝发送时，实现不应抛出未处理异常，而应在返回前同步触发 <see cref="PacketSendFailed" />；但自定义编码器主动抛出的其他异常仍可能直接向上传播。
    /// </remarks>
    /// <param name="envelope">待发送的协议信封。</param>
    /// <param name="targetPeerId">目标对等体标识；客户端模式忽略该值并固定发往主机。</param>
    /// <param name="reliable">是否优先使用可靠有序传输。</param>
    void Send(
        TEnvelope envelope,
        int targetPeerId = NetworkingConstants.BroadcastPeerId,
        bool reliable = true);

    /// <summary>
    ///     在主机模式下主动断开指定的远程对等体。
    /// </summary>
    /// <param name="peerId">待断开的远程对等体标识。</param>
    /// <param name="force">为 <see langword="true" /> 时立即强制断开而不等待优雅挥手。</param>
    void DisconnectPeer(int peerId, bool force = false);

    /// <summary>
    ///     在主机模式下等待已排队可靠报文冲刷完成后再断开指定对等体，确保拒连或终止通知送达远端。
    /// </summary>
    /// <param name="peerId">待断开的远程对等体标识。</param>
    void DisconnectPeerAfterFlush(int peerId);

    /// <summary>
    ///     在客户端断开后使用上次记录的端点重新发起连接。
    /// </summary>
    /// <returns>成功发起重连返回 <see langword="true" />；主机模式、已激活或无历史端点时返回 <see langword="false" />。</returns>
    bool TryReconnect();

    /// <summary>
    ///     关闭底层活动连接并清空运行时会话状态；客户端实现应保留上次端点以便后续调用 <see cref="TryReconnect" />。
    /// </summary>
    void Close();
}
