// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Common;

/// <summary>
///     配置 <see cref="FrameBudgetGovernor" /> 的降级阈值、恢复阈值与防抖迟滞参数。
/// </summary>
public sealed class FrameBudgetOptions
{
    /// <summary>获取或设置触发画质/特效降级的平滑帧耗时阈值（毫秒），默认 <c>20.0</c> ms。</summary>
    public double DegradeThresholdMs { get; init; } = 20.0;

    /// <summary>获取或设置允许恢复更高质量档位的平滑帧耗时阈值（毫秒），必须严格小于 <see cref="DegradeThresholdMs" />，默认 <c>14.0</c> ms。</summary>
    public double RecoverThresholdMs { get; init; } = 14.0;

    /// <summary>获取或设置指数滑动平均（EMA）平滑系数 <c>(0, 1]</c>，默认 <c>0.2</c>。</summary>
    public double SmoothingAlpha { get; init; } = 0.2;

    /// <summary>获取或设置连续超标多少帧后执行降级，默认 <c>20</c> 帧。</summary>
    public int DegradeConsecutiveFrames { get; init; } = 20;

    /// <summary>获取或设置连续低于恢复阈值多少帧后执行升级恢复，默认 <c>120</c> 帧。</summary>
    public int RecoverConsecutiveFrames { get; init; } = 120;

    /// <summary>获取或设置最低质量档位（0 表示最高画质，数值越大降级越激进），默认 <c>2</c>。</summary>
    public int MaxDegradationTier { get; init; } = 2;
}
