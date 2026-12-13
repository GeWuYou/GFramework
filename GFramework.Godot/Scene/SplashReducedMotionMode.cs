// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Scene;

/// <summary>
///     定义启用无障碍减少动态（Reduced Motion）偏好时启动开屏序列的降级策略。
/// </summary>
public enum SplashReducedMotionMode
{
    /// <summary>
    ///     缩短过渡与停留时长并仅保留柔和淡入淡出，通知自定义视图关闭位移动效或强扫光。
    /// </summary>
    ShortenAndFadeOnly = 0,

    /// <summary>
    ///     直接零延迟跳过整个开屏序列。
    /// </summary>
    SkipImmediately = 1,
}
