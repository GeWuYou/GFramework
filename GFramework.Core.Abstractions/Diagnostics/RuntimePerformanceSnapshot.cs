// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     运行时性能指标的不可变快照。
/// </summary>
/// <param name="CapturedAtUtc">快照采样 UTC 时间。</param>
/// <param name="SampledFrames">当前滚动窗口内已采集帧数。</param>
/// <param name="TotalFrames">监控器自启动或重置以来累计帧数。</param>
/// <param name="LastFrameMs">最近一帧耗时（毫秒）。</param>
/// <param name="AverageFrameMs">窗口平均帧耗时（毫秒）。</param>
/// <param name="P95FrameMs">窗口 P95 帧耗时（毫秒）。</param>
/// <param name="MaxFrameMs">窗口最大帧耗时（毫秒）。</param>
/// <param name="EstimatedFps">根据平均帧耗时估算的帧率。</param>
/// <param name="GcGen0Delta">最近一帧 Gen0 GC 增量。</param>
/// <param name="GcGen1Delta">最近一帧 Gen1 GC 增量。</param>
/// <param name="GcGen2Delta">最近一帧 Gen2 GC 增量。</param>
/// <param name="AllocatedBytesLastFrame">最近一帧托管堆分配估算字节数。</param>
/// <param name="TotalAlertCount">累计触发告警次数。</param>
/// <param name="Scopes">按平均耗时降序排列的细分阶段统计。</param>
/// <param name="Gauges">当前外部上报的指标键值对。</param>
/// <param name="RecentAlerts">最近保留的告警历史记录。</param>
public sealed record RuntimePerformanceSnapshot(
    DateTime CapturedAtUtc,
    int SampledFrames,
    long TotalFrames,
    double LastFrameMs,
    double AverageFrameMs,
    double P95FrameMs,
    double MaxFrameMs,
    double EstimatedFps,
    int GcGen0Delta,
    int GcGen1Delta,
    int GcGen2Delta,
    long AllocatedBytesLastFrame,
    long TotalAlertCount,
    IReadOnlyList<PerformanceScopeStats> Scopes,
    IReadOnlyDictionary<string, double> Gauges,
    IReadOnlyList<PerformanceAlert> RecentAlerts);
