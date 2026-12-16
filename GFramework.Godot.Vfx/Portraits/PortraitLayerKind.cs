// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     分层立绘图层的渲染与语义类别。
/// </summary>
public enum PortraitLayerKind
{
    /// <summary>
    ///     背景图层。
    /// </summary>
    Background = 0,

    /// <summary>
    ///     主体或可动部件图层（躯干、头部、发丝、服饰、配饰等）。
    /// </summary>
    Part = 1,

    /// <summary>
    ///     眨眼闭眼叠层，随周期性眨眼窗口平滑淡入淡出。
    /// </summary>
    Blink = 2,

    /// <summary>
    ///     自发光叠层，默认采用加法混合并可配合脉冲透明度。
    /// </summary>
    Glow = 3,
}
