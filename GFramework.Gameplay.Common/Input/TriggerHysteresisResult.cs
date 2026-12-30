// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Common.Input;

/// <summary>
///     表示一次模拟扳机轴迟滞边沿评估的结果，包含当前按压状态及刚按下/刚松开边沿标志。
/// </summary>
/// <param name="IsPressed">评估后扳机是否处于逻辑按压态。</param>
/// <param name="JustPressed">本帧是否首次跨越按下阈值进入按压态。</param>
/// <param name="JustReleased">本帧是否首次跌破释放阈值退出按压态。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct TriggerHysteresisResult(
    bool IsPressed,
    bool JustPressed,
    bool JustReleased);
