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

    /// <summary>
    ///     按目标刷新率（如 30/60/120/144 Hz）推导比例一致的帧预算降级与恢复参数。
    /// </summary>
    /// <param name="targetFps">目标帧率（必须为有限正数）。</param>
    /// <param name="degradeRatio">触发降级阈值占目标帧时间的倍率（默认 1.2，必须大于 <paramref name="recoverRatio" />）。</param>
    /// <param name="recoverRatio">允许恢复阈值占目标帧时间的倍率（默认 0.85，必须为正数）。</param>
    /// <param name="maxDegradationTier">最低质量档位（至少为 1，默认 2）。</param>
    /// <returns>与目标刷新率匹配的 <see cref="FrameBudgetOptions" />。</returns>
    public static FrameBudgetOptions ForRefreshRate(
        double targetFps,
        double degradeRatio = 1.2,
        double recoverRatio = 0.85,
        int maxDegradationTier = 2)
    {
        if (!double.IsFinite(targetFps) || targetFps <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(targetFps), targetFps, "Target FPS must be a finite positive number.");
        }

        if (!double.IsFinite(recoverRatio) || recoverRatio <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(recoverRatio), recoverRatio, "Recover ratio must be a finite positive number.");
        }

        if (!double.IsFinite(degradeRatio) || degradeRatio <= recoverRatio)
        {
            throw new ArgumentOutOfRangeException(nameof(degradeRatio), degradeRatio, "Degrade ratio must be finite and greater than recover ratio.");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(maxDegradationTier, 1);

        var frameMs = 1000.0 / targetFps;
        return new FrameBudgetOptions
        {
            DegradeThresholdMs = frameMs * degradeRatio,
            RecoverThresholdMs = frameMs * recoverRatio,
            DegradeConsecutiveFrames = Math.Max(4, (int)Math.Round(targetFps / 3.0, MidpointRounding.AwayFromZero)),
            RecoverConsecutiveFrames = Math.Max(15, (int)Math.Round(targetFps * 2.0, MidpointRounding.AwayFromZero)),
            MaxDegradationTier = maxDegradationTier,
        };
    }
}
