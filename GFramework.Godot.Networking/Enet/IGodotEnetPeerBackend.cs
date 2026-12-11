// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using Godot;

namespace GFramework.Godot.Networking.Enet;

/// <summary>
///     隔离 <see cref="ENetMultiplayerPeer" /> 原生调用的薄后端接口，使
///     <see cref="GodotEnetPeerTransport{TEnvelope}" /> 可以在无 Godot 原生运行时的单元测试中完整验证。
/// </summary>
public interface IGodotEnetPeerBackend : IDisposable
{
    /// <summary>
    ///     当底层服务器接纳新对等体连接时触发。
    /// </summary>
    event EventHandler<GodotEnetPeerEventArgs>? PeerConnected;

    /// <summary>
    ///     当底层服务器检测到对等体断开时触发。
    /// </summary>
    event EventHandler<GodotEnetPeerEventArgs>? PeerDisconnected;

    /// <summary>
    ///     在指定 UDP 端口启动 ENet 监听服务器。
    /// </summary>
    /// <param name="port">监听端口。</param>
    /// <param name="maxClients">允许连入的最大客户端数量。</param>
    /// <param name="maxChannels">ENet 信道总数。</param>
    /// <returns>Godot <see cref="Error" /> 状态码。</returns>
    Error CreateServer(int port, int maxClients, int maxChannels);

    /// <summary>
    ///     向指定主机与 UDP 端口发起 ENet 客户端连接。
    /// </summary>
    /// <param name="hostAddress">目标主机地址或主机名。</param>
    /// <param name="port">目标 UDP 端口。</param>
    /// <param name="channelCount">ENet 信道总数。</param>
    /// <returns>Godot <see cref="Error" /> 状态码。</returns>
    Error CreateClient(string hostAddress, int port, int channelCount);

    /// <summary>
    ///     驱动底层 ENet 事件轮询。
    /// </summary>
    void Poll();

    /// <summary>
    ///     获取当前连接状态。
    /// </summary>
    /// <returns>底层 <see cref="MultiplayerPeer.ConnectionStatus" />。</returns>
    MultiplayerPeer.ConnectionStatus GetConnectionStatus();

    /// <summary>
    ///     获取当前接收队列中待读取的报文数量。
    /// </summary>
    /// <returns>待读报文数。</returns>
    int GetAvailablePacketCount();

    /// <summary>
    ///     获取队首待读报文的发送方对等体标识。
    /// </summary>
    /// <returns>发送方对等体标识。</returns>
    int GetPacketPeer();

    /// <summary>
    ///     读取并出队队首报文的原始字节载荷。
    /// </summary>
    /// <returns>原始字节数组。</returns>
    byte[] GetPacket();

    /// <summary>
    ///     向指定目标对等体投递一条原始报文。
    /// </summary>
    /// <param name="targetPeerId">目标对等体标识。</param>
    /// <param name="payload">原始字节载荷。</param>
    /// <param name="transferMode">传输模式（可靠或不可靠有序）。</param>
    /// <param name="transferChannel">目标 ENet 信道索引。</param>
    /// <returns>Godot <see cref="Error" /> 状态码。</returns>
    Error PutPacket(
        int targetPeerId,
        byte[] payload,
        MultiplayerPeer.TransferModeEnum transferMode,
        int transferChannel);

    /// <summary>
    ///     主动断开指定远程对等体。
    /// </summary>
    /// <param name="peerId">目标对等体标识。</param>
    /// <param name="force">为 <see langword="true" /> 时立即强制断开。</param>
    void DisconnectPeer(int peerId, bool force);

    /// <summary>
    ///     在已排队可靠报文冲刷完成后优雅断开指定远程对等体。
    /// </summary>
    /// <param name="peerId">目标对等体标识。</param>
    void DisconnectPeerLater(int peerId);

    /// <summary>
    ///     关闭底层 ENet 套接字并解除事件订阅。
    /// </summary>
    void Close();
}
