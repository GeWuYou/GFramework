// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Common.Display;

/// <summary>
///     跨分辨率归一化的四档滞回二维缩放 LOD 求值器（纯托管、零分配）：
///     按当前等效视口高度将相机缩放折算至基准分辨率（默认 1080p），结合用户画质/性能偏好与外部帧率压力
///     （例如 <see cref="FrameBudgetGovernor.CurrentTier" /> &gt; 0）输出防抖动档位，同时支持大幅跳变缩放一步到位。
/// </summary>
public static class ZoomLodEvaluator
{
    /// <summary>
    ///     将实际相机缩放倍率按等效视口高度归一化至基准分辨率高度（纯托管数学辅助）。
    /// </summary>
    /// <param name="actualCameraZoom">当前相机缩放倍率（正有限数）。</param>
    /// <param name="effectiveViewportHeightPx">当前等效视口物理高度（像素）。</param>
    /// <param name="referenceViewportHeightPx">基准视口高度（像素，默认 <c>1080f</c>）。</param>
    /// <returns>归一化后的等效缩放倍率；输入无效时安全回退为 <c>1f</c>。</returns>
    public static float ComputeEffectiveZoom(
        float actualCameraZoom,
        float effectiveViewportHeightPx,
        float referenceViewportHeightPx = 1080f)
    {
        var safeZoom = float.IsFinite(actualCameraZoom) && actualCameraZoom > 0f ? actualCameraZoom : 1f;
        var safeRef = float.IsFinite(referenceViewportHeightPx) && referenceViewportHeightPx > 1f ? referenceViewportHeightPx : 1080f;
        var safeHeight = float.IsFinite(effectiveViewportHeightPx) && effectiveViewportHeightPx > 1f ? effectiveViewportHeightPx : safeRef;
        return safeZoom * (safeHeight / safeRef);
    }

    /// <summary>
    ///     基于上一帧档位、当前相机缩放、世界参考单元像素尺寸、等效视口高度、模式偏好及帧率压力求值最新缩放 LOD 快照。
    /// </summary>
    /// <param name="previousTier">上一帧生效的缩放 LOD 档位（用于应用滞回死区）。</param>
    /// <param name="actualCameraZoom">当前相机缩放倍率。</param>
    /// <param name="unitWorldPx">参考世界单元像素尺寸（例如瓦片边长 <c>32f</c>）。</param>
    /// <param name="effectiveViewportHeightPx">当前等效视口物理高度（像素）。</param>
    /// <param name="mode">玩家可选的分级偏好模式（默认 <see cref="ZoomLodMode.Auto" />）。</param>
    /// <param name="underFramePressure">当前是否处于持续低帧率压力状态（默认 <see langword="false" />）。</param>
    /// <param name="options">可选阈值与滞回配置；为空时使用 <see cref="ZoomLodOptions.Default" />。</param>
    /// <returns>本帧零分配缩放 LOD 求值快照。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="options" /> 包含非法阈值配置时抛出。</exception>
    public static ZoomLodSnapshot Evaluate(
        ZoomLodTier previousTier,
        float actualCameraZoom,
        float unitWorldPx,
        float effectiveViewportHeightPx,
        ZoomLodMode mode = ZoomLodMode.Auto,
        bool underFramePressure = false,
        ZoomLodOptions? options = null)
    {
        var opt = options ?? ZoomLodOptions.Default;
        if (!ReferenceEquals(opt, ZoomLodOptions.Default))
        {
            opt.Validate(nameof(options));
        }

        var safeMode = Enum.IsDefined(mode) ? mode : ZoomLodMode.Auto;
        var safePrevious = Enum.IsDefined(previousTier) ? previousTier : ZoomLodTier.Close;
        var safeZoom = float.IsFinite(actualCameraZoom) && actualCameraZoom > 0f ? actualCameraZoom : 1f;
        var safeUnit = float.IsFinite(unitWorldPx) && unitWorldPx > 0f ? unitWorldPx : 0f;
        var safeHeight = float.IsFinite(effectiveViewportHeightPx) && effectiveViewportHeightPx > 1f
            ? effectiveViewportHeightPx
            : opt.ReferenceViewportHeightPx;
        var heightRatio = safeHeight / opt.ReferenceViewportHeightPx;
        var effectiveZoom = safeZoom * heightRatio;
        var strategicHeightRatio = opt.MaxStrategicHeightRatio > 0f
            ? MathF.Min(heightRatio, opt.MaxStrategicHeightRatio)
            : heightRatio;
        var strategicEffectiveZoom = safeZoom * strategicHeightRatio;
        var unitScreenPx = safeZoom * safeUnit * heightRatio;

        var bias = ResolveTotalBias(safeMode, underFramePressure, opt);
        var (t01, t12, t23) = ResolveOrderedThresholds(opt, bias);
        var nextTier = ResolveTierWithHysteresis(safePrevious, effectiveZoom, strategicEffectiveZoom, t01, t12, t23, opt.HysteresisMargin);

        return new ZoomLodSnapshot(
            nextTier,
            safeMode,
            safeZoom,
            effectiveZoom,
            unitScreenPx,
            underFramePressure);
    }

    private static float ResolveTotalBias(ZoomLodMode mode, bool underFramePressure, ZoomLodOptions options)
    {
        var modeBias = mode switch
        {
            ZoomLodMode.HighDetail => options.HighDetailThresholdBias,
            ZoomLodMode.Performance => options.PerformanceThresholdBias,
            _ => 0f,
        };

        return underFramePressure ? modeBias + options.FramePressureThresholdBias : modeBias;
    }

    private static (float T01, float T12, float T23) ResolveOrderedThresholds(ZoomLodOptions options, float bias)
    {
        var t23 = MathF.Max(float.Epsilon, options.FarToStrategicThreshold + bias);
        var rawT12 = options.MediumToFarThreshold + bias;
        var rawT01 = options.CloseToMediumThreshold + bias;
        var t12 = rawT12 > t23 ? rawT12 : MathF.BitIncrement(t23);
        var t01 = rawT01 > t12 ? rawT01 : MathF.BitIncrement(t12);
        return (t01, t12, t23);
    }

    private static ZoomLodTier ResolveTierWithHysteresis(
        ZoomLodTier previousTier,
        float effectiveZoom,
        float strategicEffectiveZoom,
        float t01,
        float t12,
        float t23,
        float hysteresis)
    {
        var tier = previousTier;

        // 当战略概览档位启用受限高度倍率且已跌破战略边界时，允许高分屏从任意较近档位一步直达战略概览。
        if (tier < ZoomLodTier.Strategic && strategicEffectiveZoom < t23 - hysteresis)
        {
            return ZoomLodTier.Strategic;
        }

        // 缩小视野（缩放倍率下降）时要求跌破「阈值 - 滞回」，支持大幅跳变缩放一步直达目标档位。
        while (tier < ZoomLodTier.Strategic)
        {
            var boundary = GetLowerBoundary(tier, t01, t12, t23);
            var probeZoom = tier == ZoomLodTier.Far ? strategicEffectiveZoom : effectiveZoom;
            if (probeZoom < boundary - hysteresis)
            {
                tier++;
                continue;
            }

            break;
        }

        // 放大视野（缩放倍率回升）时要求升破「阈值 + 滞回」，同样支持大幅跳变一步回升。
        while (tier > ZoomLodTier.Close)
        {
            var boundary = GetUpperBoundary(tier, t01, t12, t23);
            var probeZoom = tier == ZoomLodTier.Strategic ? strategicEffectiveZoom : effectiveZoom;
            if (probeZoom > boundary + hysteresis)
            {
                tier--;
                continue;
            }

            break;
        }

        return tier;
    }

    private static float GetLowerBoundary(ZoomLodTier tier, float t01, float t12, float t23) => tier switch
    {
        ZoomLodTier.Close => t01,
        ZoomLodTier.Medium => t12,
        _ => t23,
    };

    private static float GetUpperBoundary(ZoomLodTier tier, float t01, float t12, float t23) => tier switch
    {
        ZoomLodTier.Strategic => t23,
        ZoomLodTier.Far => t12,
        _ => t01,
    };
}
