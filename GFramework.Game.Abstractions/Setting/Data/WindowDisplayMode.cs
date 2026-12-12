// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Setting.Data;

/// <summary>
///     定义引擎无关的窗口显示模式。
/// </summary>
public enum WindowDisplayMode
{
    /// <summary>
    ///     常规窗口模式。
    /// </summary>
    Windowed = 0,

    /// <summary>
    ///     无边框全屏模式（在 Godot 4 中对应原生 <c>DisplayServer.WindowMode.Fullscreen</c>）。
    /// </summary>
    BorderlessFullscreen = 1,

    /// <summary>
    ///     独占全屏模式（在 Godot 4 中对应原生 <c>DisplayServer.WindowMode.ExclusiveFullscreen</c>）。
    /// </summary>
    ExclusiveFullscreen = 2,
}
