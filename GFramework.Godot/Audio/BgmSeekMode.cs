// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     指定切换背景音乐（BGM）时新音轨的起始定位（Seek）策略。
/// </summary>
public enum BgmSeekMode
{
    /// <summary>从音轨开头（<c>0</c> 秒）启动播放（默认行为）。</summary>
    FromStart = 0,

    /// <summary>对齐当前活跃旧音轨的实时播放进度（按目标音轨时长取模），适用于同拍速无缝变奏交叉淡入淡出。</summary>
    MatchActivePhase = 1,

    /// <summary>从目标音轨中点（<c>length * 0.5</c> 秒）切入，避免循环曲目或场景切换反复重听前奏。</summary>
    TrackMidpoint = 2,
}
