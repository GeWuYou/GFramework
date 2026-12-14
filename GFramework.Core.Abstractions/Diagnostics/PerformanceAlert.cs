// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     单条运行时性能异常告警记录。
/// </summary>
/// <param name="TimestampUtc">触发告警的 UTC 时间戳。</param>
/// <param name="Kind">告警类别。</param>
/// <param name="FrameMs">触发帧耗时（毫秒）。</param>
/// <param name="AverageFrameMs">当前滚动窗口平均帧耗时（毫秒）。</param>
/// <param name="P95FrameMs">当前滚动窗口 P95 帧耗时（毫秒）。</param>
/// <param name="Fps">基于窗口平均帧耗时估算的帧率。</param>
/// <param name="TopScopeName">当帧最耗时阶段名称（无细分采样时为空字符串）。</param>
/// <param name="TopScopeMs">当帧最耗时阶段耗时（毫秒）。</param>
/// <param name="Message">格式化后的单行告警日志。</param>
public readonly record struct PerformanceAlert(
    DateTime TimestampUtc,
    PerformanceAlertKind Kind,
    double FrameMs,
    double AverageFrameMs,
    double P95FrameMs,
    double Fps,
    string TopScopeName,
    double TopScopeMs,
    string Message);
