// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Scene;

/// <summary>
///     表示启动开屏序列中当前幻灯片所处的播放阶段。
/// </summary>
public enum SplashSlidePhase
{
    /// <summary>
    ///     尚未启动播放。
    /// </summary>
    Idle = 0,

    /// <summary>
    ///     当前幻灯片正在淡入显现。
    /// </summary>
    FadeIn = 1,

    /// <summary>
    ///     当前幻灯片处于完整可见的停留阶段。
    /// </summary>
    Hold = 2,

    /// <summary>
    ///     当前幻灯片正在淡出隐藏。
    /// </summary>
    FadeOut = 3,

    /// <summary>
    ///     相邻幻灯片之间的纯底色间隔阶段。
    /// </summary>
    Gap = 4,

    /// <summary>
    ///     整个启动开屏序列已全部播放或跳过完成。
    /// </summary>
    Completed = 5,
}
