// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Timing;

/// <summary>固定步时钟的运行快照。</summary>
/// <param name="TotalSteps">已执行步数。</param>
/// <param name="Accumulator">未消费时长（秒）。</param>
/// <param name="TimeScale">非负时间倍率。</param>
/// <param name="IsPaused">是否暂停。</param>
/// <param name="StepSeconds">每步时长（秒）。</param>
public readonly record struct FixedTimestepState(
    long TotalSteps, double Accumulator, double TimeScale, bool IsPaused, double StepSeconds);
