// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Common.Display;

/// <summary>
///     配置 <see cref="ZoomLodEvaluator" /> 的基准分辨率高度、四档缩放阈值、滞回死区宽度以及模式/帧率压力偏移。
/// </summary>
public sealed class ZoomLodOptions
{
    /// <summary>获取默认共享只读配置实例（1080p 基准、0.72 / 0.48 / 0.33 分档、0.04 滞回死区）。</summary>
    public static ZoomLodOptions Default { get; } = new();

    /// <summary>获取或设置用于跨分辨率归一化等效缩放的基准视口高度（像素，默认 <c>1080f</c>）。</summary>
    public float ReferenceViewportHeightPx { get; init; } = 1080f;

    /// <summary>获取或设置 <see cref="ZoomLodTier.Close" /> 与 <see cref="ZoomLodTier.Medium" /> 的分界等效缩放（默认 <c>0.72f</c>）。</summary>
    public float CloseToMediumThreshold { get; init; } = 0.72f;

    /// <summary>获取或设置 <see cref="ZoomLodTier.Medium" /> 与 <see cref="ZoomLodTier.Far" /> 的分界等效缩放（默认 <c>0.48f</c>）。</summary>
    public float MediumToFarThreshold { get; init; } = 0.48f;

    /// <summary>获取或设置 <see cref="ZoomLodTier.Far" /> 与 <see cref="ZoomLodTier.Strategic" /> 的分界等效缩放（默认 <c>0.33f</c>）。</summary>
    public float FarToStrategicThreshold { get; init; } = 0.33f;

    /// <summary>获取或设置升降级滞回死区半宽（等效缩放单位，默认 <c>0.04f</c>），避免镜头临界抖动导致闪档。</summary>
    public float HysteresisMargin { get; init; } = 0.04f;

    /// <summary>获取或设置 <see cref="ZoomLodMode.HighDetail" /> 模式的阈值偏移（负值表示更晚降级，默认 <c>-0.15f</c>）。</summary>
    public float HighDetailThresholdBias { get; init; } = -0.15f;

    /// <summary>获取或设置 <see cref="ZoomLodMode.Performance" /> 模式的阈值偏移（正值表示更早降级，默认 <c>0.12f</c>）。</summary>
    public float PerformanceThresholdBias { get; init; } = 0.12f;

    /// <summary>获取或设置外部帧率压力（如 <see cref="FrameBudgetGovernor.CurrentTier" /> 大于 0）生效时的附加阈值偏移（默认 <c>0.10f</c>）。</summary>
    public float FramePressureThresholdBias { get; init; } = 0.10f;

    /// <summary>
    ///     获取或设置 <see cref="ZoomLodTier.Far" /> 与 <see cref="ZoomLodTier.Strategic" /> 边界求值时允许应用的最大视口高度归一化倍率
    ///     （默认 <c>0f</c> 表示不封顶并沿用完整分辨率归一化；设为正值如 <c>1.0f</c> 时，可防止高分屏在相机最小缩放处因高度倍率放大而无法进入战略概览档位）。
    /// </summary>
    public float MaxStrategicHeightRatio
    {
        get;
        init;
    }

    /// <summary>校验全部阈值与偏移参数的有效性及严格递减序。</summary>
    /// <param name="paramName">调用方传入的配置参数名称。</param>
    /// <exception cref="ArgumentOutOfRangeException">任一参数非有限、非正或阈值顺序颠倒时抛出。</exception>
    internal void Validate(string paramName)
    {
        if (!float.IsFinite(ReferenceViewportHeightPx) || ReferenceViewportHeightPx <= 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, "ReferenceViewportHeightPx must be finite and positive.");
        }

        if (!float.IsFinite(CloseToMediumThreshold) || !float.IsFinite(MediumToFarThreshold) || !float.IsFinite(FarToStrategicThreshold) ||
            FarToStrategicThreshold <= 0f || MediumToFarThreshold <= FarToStrategicThreshold || CloseToMediumThreshold <= MediumToFarThreshold)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                "Zoom LOD thresholds must be finite, positive, and strictly descending (CloseToMedium > MediumToFar > FarToStrategic > 0).");
        }

        if (!float.IsFinite(HysteresisMargin) || HysteresisMargin < 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, "HysteresisMargin must be finite and non-negative.");
        }

        if (!float.IsFinite(HighDetailThresholdBias) || !float.IsFinite(PerformanceThresholdBias) || !float.IsFinite(FramePressureThresholdBias))
        {
            throw new ArgumentOutOfRangeException(paramName, "Zoom LOD threshold biases must be finite.");
        }

        if (!float.IsFinite(MaxStrategicHeightRatio) || MaxStrategicHeightRatio < 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, "MaxStrategicHeightRatio must be finite and non-negative.");
        }
    }
}
