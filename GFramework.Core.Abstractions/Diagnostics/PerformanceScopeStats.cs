// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     单个性能阶段的滚动耗时统计。
/// </summary>
/// <param name="Name">阶段标识名。</param>
/// <param name="LastMs">最近一次记录耗时（毫秒）。</param>
/// <param name="AverageMs">累计平均耗时（毫秒）。</param>
/// <param name="MaxMs">观测到的峰值耗时（毫秒）。</param>
/// <param name="SampleCount">累计采样次数。</param>
public readonly record struct PerformanceScopeStats(
    string Name,
    double LastMs,
    double AverageMs,
    double MaxMs,
    long SampleCount);
