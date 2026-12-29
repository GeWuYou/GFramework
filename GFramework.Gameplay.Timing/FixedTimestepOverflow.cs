// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Timing;

/// <summary>达到单帧追帧限制时的剩余时间策略。</summary>
public enum FixedTimestepOverflow
{
    /// <summary>余量不足一个步长时保留，否则全部丢弃。</summary>
    DropOverflow,
    /// <summary>最多保留一个步长。</summary>
    KeepOneStep,
    /// <summary>在推进前将总时间限制为本帧可执行的时长。</summary>
    ClampBeforeAdvance,
}
