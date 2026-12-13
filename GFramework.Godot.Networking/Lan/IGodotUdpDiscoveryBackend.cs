// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Godot.Networking.Lan;

/// <summary>
///     抽象局域网发现所需的最小 UDP 套接字与本机地址查询能力，便于在无原生 Godot 运行时下执行单元测试。
/// </summary>
public interface IGodotUdpDiscoveryBackend : IDisposable
{
    /// <summary>
    ///     开启用于广播发送的 UDP 套接字并绑定临时端口。
    /// </summary>
    /// <returns>绑定成功返回 <see langword="true" />；受沙箱或端口限制失败时返回 <see langword="false" />。</returns>
    bool TryOpenBroadcaster();

    /// <summary>
    ///     开启用于监听局域网广播的 UDP 套接字并绑定指定端口。
    /// </summary>
    /// <param name="port">待监听的 UDP 端口。</param>
    /// <returns>绑定成功返回 <see langword="true" />；端口被占用或受限时返回 <see langword="false" />。</returns>
    bool TryOpenListener(int port);

    /// <summary>
    ///     向指定目标地址与端口发送单个 UDP 数据报。
    /// </summary>
    /// <param name="address">目标地址（通常为广播地址）。</param>
    /// <param name="port">目标端口。</param>
    /// <param name="payload">待发送的原始字节负载。</param>
    /// <returns>发送成功返回 <see langword="true" />。</returns>
    bool TrySendPacket(string address, int port, byte[] payload);

    /// <summary>
    ///     非阻塞尝试读取一条待处理的 UDP 数据报及其发送方 IP。
    /// </summary>
    /// <param name="senderIp">成功时输出发送方 IP 地址。</param>
    /// <param name="payload">成功时输出原始字节负载。</param>
    /// <returns>读到数据包时返回 <see langword="true" />；队列为空时返回 <see langword="false" />。</returns>
    bool TryReceivePacket(out string senderIp, out byte[] payload);

    /// <summary>
    ///     返回本机全部网络接口地址列表。
    /// </summary>
    /// <returns>原始地址序列。</returns>
    IReadOnlyList<string> GetLocalAddresses();

    /// <summary>
    ///     关闭当前打开的广播与监听套接字。
    /// </summary>
    void Close();
}
