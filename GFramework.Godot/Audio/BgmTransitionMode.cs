// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     背景音乐音轨切换过渡模式。
/// </summary>
public enum BgmTransitionMode
{
    /// <summary>双声道等功率交叉淡入淡出（旧曲淡出的同时新曲淡入）。</summary>
    Crossfade = 0,

    /// <summary>三拍式过渡：先将旧曲淡出至静音，静默留白指定间隙后再淡入目标新曲。</summary>
    FadeOutGapFadeIn = 1,
}
