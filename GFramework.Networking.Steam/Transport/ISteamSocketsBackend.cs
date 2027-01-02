// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     最小 Steam 对等套接字原语抽象，将 <see cref="SteamPeerTransport{TEnvelope}" /> 与原生 Steamworks 绑定解耦，
///     支持在纯内存单元测试与本地跨进程回环环境中确定性验证完整传输状态机。
/// </summary>
public interface ISteamSocketsBackend : IDisposable
{
    /// <summary>
    ///     获取当前套接字后端是否已释放并禁止继续访问底层连接或监听句柄。
    /// </summary>
    bool IsDisposed => false;

    /// <summary>
    ///     在指定虚拟端口创建对等监听套接字，失败时返回 0。
    /// </summary>
    /// <param name="virtualPort">监听虚拟端口索引。</param>
    /// <returns>非零监听句柄，或失败时返回 0。</returns>
    uint CreateListenSocket(int virtualPort);

    /// <summary>
    ///     关闭已创建的对等监听套接字。
    /// </summary>
    /// <param name="listenSocket">待关闭的监听句柄。</param>
    void CloseListenSocket(uint listenSocket);

    /// <summary>
    ///     向远端 64 位 SteamID 发起对等连接，失败时返回 0。
    /// </summary>
    /// <param name="remoteSteamId">目标房主的 64 位 SteamID。</param>
    /// <param name="virtualPort">目标虚拟端口索引。</param>
    /// <returns>非零连接句柄，或失败时返回 0。</returns>
    uint Connect(ulong remoteSteamId, int virtualPort);

    /// <summary>
    ///     接受一个入站对等连接请求。
    /// </summary>
    /// <param name="connection">入站连接句柄。</param>
    /// <returns>接受成功返回 <see langword="true" />。</returns>
    bool AcceptConnection(uint connection);

    /// <summary>
    ///     关闭指定对等连接，可选启用 linger 以冲刷待发可靠报文。
    /// </summary>
    /// <param name="connection">目标连接句柄。</param>
    /// <param name="reason">应用层关闭原因码。</param>
    /// <param name="debugReason">诊断关闭说明文本。</param>
    /// <param name="enableLinger">是否等待待发可靠数据冲刷后再彻底关闭。</param>
    void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger);

    /// <summary>
    ///     向指定连接发送一条原始字节载荷。
    /// </summary>
    /// <param name="connection">目标连接句柄。</param>
    /// <param name="payload">待发送载荷字节切片。</param>
    /// <param name="reliable">是否按可靠有序模式发送。</param>
    /// <returns>压入底层发送队列成功返回 <see langword="true" />。</returns>
    bool SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable);

    /// <summary>
    ///     尝试向指定连接发送一条原始字节载荷，并在失败时输出机器可读的底层错误码。
    /// </summary>
    /// <param name="connection">目标连接句柄。</param>
    /// <param name="payload">待发送载荷字节切片。</param>
    /// <param name="reliable">是否按可靠有序模式发送。</param>
    /// <param name="errorCode">发送失败时输出的规范错误码；成功时为 <see langword="null" />。</param>
    /// <returns>压入底层发送队列成功返回 <see langword="true" />。</returns>
    bool TrySendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable, out string? errorCode)
    {
        if (SendMessage(connection, payload, reliable))
        {
            errorCode = null;
            return true;
        }

        errorCode = "send_rejected";
        return false;
    }

    /// <summary>
    ///     配置后续创建监听套接字或发起出站连接时应用的可选底层 SDR 传输参数。
    /// </summary>
    /// <param name="options">底层套接字缓冲区与发送速率配置。</param>
    void ConfigureSocketOptions(SteamSocketConfigOptions options)
    {
    }

    /// <summary>
    ///     尝试读取指定连接句柄的实时队列积压、吞吐速率与链路质量诊断指标。
    /// </summary>
    /// <param name="connection">目标连接句柄。</param>
    /// <param name="diagnostics">查询成功时输出的实时诊断快照；失败或后端不支持时为默认值。</param>
    /// <returns>成功获取实时诊断信息返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    bool TryGetConnectionDiagnostics(uint connection, out SteamConnectionDiagnostics diagnostics)
    {
        diagnostics = default;
        return false;
    }

    /// <summary>
    ///     立即冲刷指定连接上缓冲的出站报文。
    /// </summary>
    /// <param name="connection">目标连接句柄。</param>
    void FlushMessages(uint connection);

    /// <summary>
    ///     排空指定连接上已到达的入站载荷（受后端默认单次轮询上限保护）。
    /// </summary>
    /// <param name="connection">目标连接句柄。</param>
    /// <param name="onPayload">针对每条入站载荷触发的回调。</param>
    void ReceiveMessages(uint connection, Action<byte[]> onPayload);

    /// <summary>
    ///     排空指定连接上最多 <paramref name="maxMessages" /> 条已到达的入站载荷（小于等于 0 时使用后端默认单次上限）。
    /// </summary>
    /// <param name="connection">目标连接句柄。</param>
    /// <param name="maxMessages">本次调用最多提取的报文条数；小于等于 0 时由后端默认上限控制。</param>
    /// <param name="onPayload">针对每条入站载荷触发的回调。</param>
    void ReceiveMessages(uint connection, int maxMessages, Action<byte[]> onPayload)
    {
        ReceiveMessages(connection, onPayload);
    }

    /// <summary>
    ///     在连接关闭前按有界原生批次循环排空已到达的全部入站载荷，避免截断断连前已入队的可靠报文。
    /// </summary>
    /// <param name="connection">目标连接句柄。</param>
    /// <param name="onPayload">针对每条入站载荷触发的回调。</param>
    void ReceiveAllPendingMessages(uint connection, Action<byte[]> onPayload)
    {
        ReceiveMessages(connection, onPayload);
    }

    /// <summary>
    ///     在调用线程排空全部排队的连接状态变更事件。
    /// </summary>
    /// <param name="onEvent">针对每条状态事件触发的回调。</param>
    void DrainEvents(Action<SteamSocketEvent> onEvent);
}
