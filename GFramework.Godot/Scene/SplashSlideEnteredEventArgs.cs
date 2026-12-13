// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Scene;

/// <summary>
///     包含启动开屏序列进入新幻灯片时的事件数据。
/// </summary>
public sealed class SplashSlideEnteredEventArgs : EventArgs
{
    /// <summary>
    ///     使用进入的幻灯片索引初始化事件参数。
    /// </summary>
    /// <param name="slideIndex">目标幻灯片的从零索引。</param>
    public SplashSlideEnteredEventArgs(int slideIndex)
    {
        SlideIndex = slideIndex;
    }

    /// <summary>
    ///     获取刚刚进入的幻灯片从零索引。
    /// </summary>
    public int SlideIndex
    {
        get;
    }
}
