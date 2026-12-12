// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Time;

/// <summary>固定步时钟的运行快照。</summary>
public readonly record struct FixedTimestepState(
    long TotalSteps, double Accumulator, double TimeScale, bool IsPaused, double StepSeconds);
