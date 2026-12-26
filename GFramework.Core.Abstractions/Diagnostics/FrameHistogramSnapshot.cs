// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     8 桶帧耗时直方图与分位统计不可变快照。
/// </summary>
/// <param name="TotalFrames">自启动或重置以来累计记录的帧数。</param>
/// <param name="BucketLabels">各耗时桶的人类可读区间标签。</param>
/// <param name="BucketCounts">与 <paramref name="BucketLabels" /> 对应的各桶累计帧数。</param>
/// <param name="P50Ms">滚动窗口 P50 帧耗时（毫秒）。</param>
/// <param name="P95Ms">滚动窗口 P95 帧耗时（毫秒）。</param>
/// <param name="P99Ms">滚动窗口 P99 帧耗时（毫秒）。</param>
/// <param name="MaxMs">观测到的历史最大帧耗时（毫秒）。</param>
public sealed record FrameHistogramSnapshot(
    long TotalFrames,
    IReadOnlyList<string> BucketLabels,
    IReadOnlyList<long> BucketCounts,
    double P50Ms,
    double P95Ms,
    double P99Ms,
    double MaxMs);
