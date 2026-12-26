// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using Steamworks;

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     封装 <see cref="SteamworksSocketsBackend" /> 对原生 <see cref="SteamNetworkingSockets" /> 与
///     <see cref="SteamNetworkingMessage_t" /> 的最小调用边界，便于在纯托管单元测试中验证关闭顺序、
///     释放后零原生调用、单次轮询条数上限与超限载荷零分配释放契约。
/// </summary>
internal interface ISteamworksNativeSockets
{
    /// <summary>查询连接实时状态。</summary>
    /// <param name="connection">连接句柄。</param>
    /// <param name="status">输出的实时状态结构。</param>
    /// <returns>原生结果码。</returns>
    EResult GetConnectionRealTimeStatus(uint connection, ref SteamNetConnectionRealTimeStatus_t status);

    /// <summary>创建 P2P 监听套接字。</summary>
    /// <param name="virtualPort">虚拟端口索引。</param>
    /// <param name="options">可选底层套接字配置数组。</param>
    /// <returns>原生监听套接字句柄。</returns>
    uint CreateListenSocketP2P(int virtualPort, SteamNetworkingConfigValue_t[]? options);

    /// <summary>关闭监听套接字。</summary>
    /// <param name="listenSocket">原生监听套接字句柄。</param>
    void CloseListenSocket(uint listenSocket);

    /// <summary>向远端 SteamID 发起 P2P 连接。</summary>
    /// <param name="remoteSteamId">远端 64 位 SteamID。</param>
    /// <param name="virtualPort">虚拟端口索引。</param>
    /// <param name="options">可选底层套接字配置数组。</param>
    /// <returns>原生连接句柄。</returns>
    uint ConnectP2P(ulong remoteSteamId, int virtualPort, SteamNetworkingConfigValue_t[]? options);

    /// <summary>接受入站连接。</summary>
    /// <param name="connection">原生连接句柄。</param>
    /// <returns>原生结果码。</returns>
    EResult AcceptConnection(uint connection);

    /// <summary>关闭指定连接。</summary>
    /// <param name="connection">原生连接句柄。</param>
    /// <param name="reason">关闭原因码。</param>
    /// <param name="debugReason">关闭诊断文本。</param>
    /// <param name="enableLinger">是否等待待发数据冲刷。</param>
    void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger);

    /// <summary>向连接提交已固定内存的发送缓冲区。</summary>
    /// <param name="connection">原生连接句柄。</param>
    /// <param name="data">固定内存首地址。</param>
    /// <param name="size">有效载荷字节长度。</param>
    /// <param name="sendFlags">Steamworks 发送标志位。</param>
    /// <returns>原生结果码。</returns>
    EResult SendMessageToConnection(uint connection, IntPtr data, uint size, int sendFlags);

    /// <summary>立即冲刷指定连接的待发消息。</summary>
    /// <param name="connection">原生连接句柄。</param>
    void FlushMessagesOnConnection(uint connection);

    /// <summary>从指定连接批量拉取至多 <paramref name="maxMessages" /> 条原生消息指针。</summary>
    /// <param name="connection">原生连接句柄。</param>
    /// <param name="buffer">接收消息指针的目标数组。</param>
    /// <param name="maxMessages">本次最多拉取的消息条数。</param>
    /// <returns>实际写入 <paramref name="buffer" /> 的消息条数。</returns>
    int ReceiveMessagesOnConnection(uint connection, IntPtr[] buffer, int maxMessages);

    /// <summary>读取原生消息指针对应的载荷首地址与字节长度，不执行载荷拷贝。</summary>
    /// <param name="messagePtr">原生消息句柄指针。</param>
    /// <param name="payloadPtr">输出的载荷原生首地址。</param>
    /// <param name="payloadSize">输出的载荷字节长度。</param>
    /// <returns>成功读取有效消息头返回 <see langword="true" />。</returns>
    bool TryReadMessageMetadata(IntPtr messagePtr, out IntPtr payloadPtr, out int payloadSize);

    /// <summary>将原生消息载荷拷贝至已分配的托管字节数组。</summary>
    /// <param name="payloadPtr">原生载荷首地址。</param>
    /// <param name="destination">目标托管数组。</param>
    /// <param name="length">拷贝字节数。</param>
    void CopyPayload(IntPtr payloadPtr, byte[] destination, int length);

    /// <summary>释放原生 <see cref="SteamNetworkingMessage_t" /> 消息句柄。</summary>
    /// <param name="messagePtr">待释放的原生消息句柄指针。</param>
    void ReleaseMessage(IntPtr messagePtr);
}
