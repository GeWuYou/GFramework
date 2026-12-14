// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     运行时性能看门狗告警类型。
/// </summary>
public enum PerformanceAlertKind
{
    /// <summary>
    ///     单帧耗时超过常规尖峰阈值。
    /// </summary>
    FrameSpike = 0,

    /// <summary>
    ///     单帧耗时超过严重卡顿阈值。
    /// </summary>
    SevereFrameSpike = 1,

    /// <summary>
    ///     滚动窗口平均帧耗时持续超标。
    /// </summary>
    SustainedDegradation = 2,

    /// <summary>
    ///     单个细分阶段耗时超出预算阈值。
    /// </summary>
    ScopeBudgetExceeded = 3,

    /// <summary>
    ///     单帧垃圾回收或托管内存分配突发超标。
    /// </summary>
    GcSpike = 4,
}
