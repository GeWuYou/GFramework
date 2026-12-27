// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace MinimalGameLoop;

/// <summary>表示玩家成功守住一个波次后发出的事件。</summary>
/// <param name="WaveNumber">刚刚清除的波次编号（从 1 开始）。</param>
/// <param name="RemainingHp">波次结束时玩家的剩余生命值。</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct WaveClearedEvent(int WaveNumber, int RemainingHp);
