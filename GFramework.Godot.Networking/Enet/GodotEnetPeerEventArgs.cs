// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Networking.Enet;

/// <summary>
///     封装底层 Godot ENet 对等体连接或断开回调传入的 64 位对等体标识。
/// </summary>
/// <param name="peerId">Godot <c>MultiplayerPeer</c> 信号报告的对等体标识。</param>
public sealed class GodotEnetPeerEventArgs(long peerId) : EventArgs
{
    /// <summary>
    ///     获取底层信号报告的对等体标识。
    /// </summary>
    public long PeerId { get; } = peerId;
}
