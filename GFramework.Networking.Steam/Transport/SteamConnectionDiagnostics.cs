// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     封装单条 Steamworks SDR 连接的实时队列与链路质量诊断快照。
/// </summary>
/// <param name="PingMs">底层 SDR 测得的当前往返延迟（毫秒）。</param>
/// <param name="PendingReliableBytes">尚未发送或已排队等待重传的可靠数据字节数（不含已发送仅待确认的字节）。</param>
/// <param name="PendingUnreliableBytes">尚未发送的不可靠队列积压字节数。</param>
/// <param name="OutBytesPerSecond">当前出站吞吐速率（字节/秒）。</param>
/// <param name="InBytesPerSecond">当前入站吞吐速率（字节/秒）。</param>
/// <param name="LocalConnectionQuality">本地侧评估的连接质量（<c>[0, 1]</c>，越接近 1 越稳定）。</param>
/// <param name="RemoteConnectionQuality">远端侧反馈的连接质量（<c>[0, 1]</c>，越接近 1 越稳定）。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct SteamConnectionDiagnostics(
    int PingMs,
    int PendingReliableBytes,
    int PendingUnreliableBytes,
    float OutBytesPerSecond,
    float InBytesPerSecond,
    float LocalConnectionQuality,
    float RemoteConnectionQuality);
