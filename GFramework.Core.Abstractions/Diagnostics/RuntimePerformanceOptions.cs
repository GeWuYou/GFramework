// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     运行时性能监控器与看门狗告警配置。
/// </summary>
public sealed class RuntimePerformanceOptions
{
    /// <summary>
    ///     获取或设置是否启用低消耗帧监控（默认开启）。
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    ///     获取或设置是否启用细分阶段耗时采样（默认关闭，可按需开启）。
    /// </summary>
    public bool DetailedScopesEnabled
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置是否启用 GC 回收计数与托管内存分配采样（默认关闭）。
    /// </summary>
    public bool GcTrackingEnabled
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置触发告警时是否自动输出警告日志（默认开启）。
    /// </summary>
    public bool AutoLogWarnings { get; set; } = true;

    /// <summary>
    ///     获取或设置滚动统计窗口帧数（默认 120 帧，范围 16..1200）。
    /// </summary>
    public int RollingWindowFrames { get; set; } = 120;

    /// <summary>
    ///     获取或设置单帧常规尖峰告警阈值（毫秒，默认 33.3ms）。
    /// </summary>
    public double SpikeFrameMs { get; set; } = 33.3;

    /// <summary>
    ///     获取或设置单帧严重卡顿告警阈值（毫秒，默认 50.0ms）。
    /// </summary>
    public double SevereSpikeFrameMs { get; set; } = 50.0;

    /// <summary>
    ///     获取或设置持续劣化判定的平均帧耗时阈值（毫秒，默认 22.0ms）。
    /// </summary>
    public double SustainedAvgFrameMs { get; set; } = 22.0;

    /// <summary>
    ///     获取或设置触发持续劣化告警所需的连续超标时长（秒，默认 3.0 秒）。
    /// </summary>
    public double SustainedDurationSeconds { get; set; } = 3.0;

    /// <summary>
    ///     获取或设置尖峰、阶段预算与 GC 告警的冷却间隔（秒，默认 3.0 秒）。
    /// </summary>
    public double SpikeAlertCooldownSeconds { get; set; } = 3.0;

    /// <summary>
    ///     获取或设置持续劣化告警的冷却间隔（秒，默认 8.0 秒）。
    /// </summary>
    public double SustainedAlertCooldownSeconds { get; set; } = 8.0;

    /// <summary>
    ///     获取或设置单个细分阶段的预算告警阈值（毫秒，默认 12.0ms）。
    /// </summary>
    public double ScopeBudgetMs { get; set; } = 12.0;

    /// <summary>
    ///     获取或设置单帧托管堆分配告警阈值（字节，默认 512 KiB）。
    /// </summary>
    public double GcAllocAlertBytesPerFrame { get; set; } = 512 * 1024;

    /// <summary>
    ///     获取或设置告警历史环形缓冲区保留上限（默认 200 条）。
    /// </summary>
    public int MaxAlertHistory { get; set; } = 200;

    /// <summary>
    ///     创建经过安全边界钳制的配置副本。
    /// </summary>
    /// <returns>规范化后的配置副本。</returns>
    public RuntimePerformanceOptions NormalizeCopy() => new()
    {
        Enabled = Enabled,
        DetailedScopesEnabled = DetailedScopesEnabled,
        GcTrackingEnabled = GcTrackingEnabled,
        AutoLogWarnings = AutoLogWarnings,
        RollingWindowFrames = Math.Clamp(RollingWindowFrames, 16, 1200),
        SpikeFrameMs = Math.Max(4.0, SpikeFrameMs),
        SevereSpikeFrameMs = Math.Max(8.0, SevereSpikeFrameMs),
        SustainedAvgFrameMs = Math.Max(4.0, SustainedAvgFrameMs),
        SustainedDurationSeconds = Math.Max(0.5, SustainedDurationSeconds),
        SpikeAlertCooldownSeconds = Math.Max(0.2, SpikeAlertCooldownSeconds),
        SustainedAlertCooldownSeconds = Math.Max(0.5, SustainedAlertCooldownSeconds),
        ScopeBudgetMs = Math.Max(1.0, ScopeBudgetMs),
        GcAllocAlertBytesPerFrame = Math.Max(16 * 1024, GcAllocAlertBytesPerFrame),
        MaxAlertHistory = Math.Clamp(MaxAlertHistory, 16, 1000),
    };
}
