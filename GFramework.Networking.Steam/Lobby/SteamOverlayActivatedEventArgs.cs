// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     表示 Steam Overlay 打开或关闭状态变更时的事件数据。
/// </summary>
/// <param name="isActive"><see langword="true" /> 表示 Overlay 已打开，<see langword="false" /> 表示已关闭。</param>
public sealed class SteamOverlayActivatedEventArgs(bool isActive) : EventArgs
{
    /// <summary>
    ///     获取当前 Steam Overlay 是否处于激活显示状态。
    /// </summary>
    public bool IsActive { get; } = isActive;
}
