// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Scene;

/// <summary>
///     定义玩家在启动开屏播放期间触发跳过输入时的跳过粒度。
/// </summary>
public enum SplashSkipMode
{
    /// <summary>
    ///     仅快速淡出并跳过当前幻灯片，继续播放后续幻灯片。
    /// </summary>
    SkipCurrentSlide = 0,

    /// <summary>
    ///     快速淡出当前幻灯片并跳过所有剩余幻灯片，直接结束开屏序列。
    /// </summary>
    SkipAll = 1,
}
