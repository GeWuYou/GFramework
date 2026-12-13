// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Steam.Transport;

/// <summary>
///     由 <see cref="ISteamSocketsBackend" /> 上报的单个连接生命周期状态变更事件。
/// </summary>
/// <param name="ConnectionHandle">后端分配的不透明连接句柄。</param>
/// <param name="ListenSocketHandle">房主入站监听套接字句柄（客机出站连接为 0）。</param>
/// <param name="RemoteSteamId">远端对等体的 64 位 SteamID。</param>
/// <param name="OldState">变更前的连接状态。</param>
/// <param name="NewState">变更后的连接状态。</param>
/// <param name="EndReason">后端特定的断开原因码。</param>
/// <param name="DebugReason">简短诊断说明文本。</param>
public readonly record struct SteamSocketEvent(
    uint ConnectionHandle,
    uint ListenSocketHandle,
    ulong RemoteSteamId,
    SteamConnectionState OldState,
    SteamConnectionState NewState,
    int EndReason = 0,
    string DebugReason = "");
