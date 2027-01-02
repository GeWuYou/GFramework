// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Gameplay.Common;
using GFramework.Gameplay.Common.Display;
using GFramework.Gameplay.Grid;
using NUnit.Framework;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     验证 <see cref="QuantizedGridCullWindow" /> 分块滞回视口裁剪与
///     <see cref="ZoomLodEvaluator" /> 跨分辨率滞回四档缩放 LOD 的完整契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class QuantizedGridCullAndZoomLodTests
{
    /// <summary>
    ///     验证 <see cref="QuantizedGridCullWindow" /> 默认构造、分块对齐、滞回稳定、放大超冗余收缩、
    ///     极小探针精确裁剪、越界空返回及重置契约。
    /// </summary>
    [Test]
    public void QuantizedGridCullWindow_Should_QuantizeStabilizeShrinkAndHandleProbes()
    {
        var window = default(QuantizedGridCullWindow);
        const int width = 128;
        const int height = 128;
        const float cellSize = 32f;

        // 真实视口（>= 8 格）：40..60 格 -> 分块 [2..3]，含 1 块滞回边 -> [1..4] => [16..80)。
        var first = window.Resolve(width, height, cellSize, 40f * cellSize, 40f * cellSize, 20f * cellSize, 20f * cellSize);
        Assert.Multiple(() =>
        {
            Assert.That(window.ChunkSize, Is.EqualTo(16));
            Assert.That(window.HasCachedWindow, Is.True);
            Assert.That(first, Is.EqualTo(new GridRect(16, 16, 64, 64)));
            Assert.That(window.CachedCells, Is.EqualTo(first));
        });

        // 在滞回窗口内轻微平移不应重建裁剪矩形。
        var pannedSlightly = window.Resolve(width, height, cellSize, 42.5f * cellSize, 41.2f * cellSize, 20f * cellSize, 20f * cellSize);
        Assert.That(pannedSlightly, Is.EqualTo(first));

        // 大幅放大导致冗余分块超过 MaxSlackChunks (2) 时应收缩重算。
        var zoomedOut = window.Resolve(width, height, cellSize, 0f, 0f, 128f * cellSize, 128f * cellSize);
        Assert.That(zoomedOut, Is.EqualTo(new GridRect(0, 0, 128, 128)));
        var zoomedIn = window.Resolve(width, height, cellSize, 50f * cellSize, 50f * cellSize, 10f * cellSize, 10f * cellSize);
        Assert.That(zoomedIn.Width, Is.LessThan(zoomedOut.Width));

        // 极小探针视口（< 8 格）直接返回保守覆盖的格级区间而不污染缓存（5.1..7.1 -> [5..8] 宽 4，6.2..8.2 -> [6..9] 高 4）。
        var cachedBeforeProbe = window.CachedCells;
        var probe = window.Resolve(width, height, cellSize, 5.1f * cellSize, 6.2f * cellSize, 2f * cellSize, 2f * cellSize);
        Assert.Multiple(() =>
        {
            Assert.That(probe, Is.EqualTo(new GridRect(5, 6, 4, 4)));
            Assert.That(window.CachedCells, Is.EqualTo(cachedBeforeProbe));
        });

        // 越界、非法参数、世界边界转换与重置语义。
        var worldBounds = QuantizedGridCullWindow.ToWorldBounds(new GridRect(2, 3, 4, 5), cellSize);
        window.Reset();
        Assert.Multiple(() =>
        {
            Assert.That(window.HasCachedWindow, Is.False);
            Assert.That(window.CachedCells, Is.EqualTo(GridRect.Empty));
            Assert.That(window.Resolve(width, height, cellSize, -500f, -500f, 100f, 100f), Is.EqualTo(GridRect.Empty));
            Assert.That(window.Resolve(0, height, cellSize, 0f, 0f, 100f, 100f), Is.EqualTo(GridRect.Empty));
            Assert.That(window.Resolve(width, height, float.NaN, 0f, 0f, 100f, 100f), Is.EqualTo(GridRect.Empty));
            Assert.That(QuantizedGridCullWindow.ResolveAll(width, height), Is.EqualTo(new GridRect(0, 0, width, height)));
            Assert.That(QuantizedGridCullWindow.ResolveAll(0, height), Is.EqualTo(GridRect.Empty));
            Assert.That(worldBounds, Is.EqualTo((64f, 96f, 128f, 160f)));
            Assert.That(QuantizedGridCullWindow.ToWorldBounds(GridRect.Empty, cellSize), Is.EqualTo((0f, 0f, 0f, 0f)));

            Assert.Throws<ArgumentOutOfRangeException>(() => new QuantizedGridCullWindow(chunkSize: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new QuantizedGridCullWindow(hysteresisMarginChunks: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new QuantizedGridCullWindow(hysteresisMarginChunks: 3, maxSlackChunks: 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new QuantizedGridCullWindow(minQuantizeViewportCells: -1));
        });
    }

    /// <summary>
    ///     验证 <see cref="ZoomLodEvaluator" /> 跨 720p/1080p/1440p/4K 分辨率归一化与滞回防闪档契约。
    /// </summary>
    [Test]
    public void ZoomLodEvaluator_Should_NormalizeResolutionAndPreventFlicker()
    {
        var snap1080 = ZoomLodEvaluator.Evaluate(ZoomLodTier.Close, actualCameraZoom: 0.50f, unitWorldPx: 32f, effectiveViewportHeightPx: 1080f);
        var snap4K = ZoomLodEvaluator.Evaluate(ZoomLodTier.Close, actualCameraZoom: 0.25f, unitWorldPx: 32f, effectiveViewportHeightPx: 2160f);
        var snap720 = ZoomLodEvaluator.Evaluate(ZoomLodTier.Close, actualCameraZoom: 0.50f, unitWorldPx: 32f, effectiveViewportHeightPx: 720f);

        var stayClose = ZoomLodEvaluator.Evaluate(ZoomLodTier.Close, 0.70f, 32f, 1080f);
        var dropToMedium = ZoomLodEvaluator.Evaluate(ZoomLodTier.Close, 0.67f, 32f, 1080f);
        var stayMedium = ZoomLodEvaluator.Evaluate(ZoomLodTier.Medium, 0.74f, 32f, 1080f);
        var returnToClose = ZoomLodEvaluator.Evaluate(ZoomLodTier.Medium, 0.77f, 32f, 1080f);

        Assert.Multiple(() =>
        {
            Assert.That(snap1080.EffectiveZoom, Is.EqualTo(0.50f).Within(0.001f));
            Assert.That(snap4K.EffectiveZoom, Is.EqualTo(0.50f).Within(0.001f));
            Assert.That(snap1080.UnitScreenPx, Is.EqualTo(16f).Within(0.01f));
            Assert.That(snap4K.UnitScreenPx, Is.EqualTo(16f).Within(0.01f));
            Assert.That(snap1080.Tier, Is.EqualTo(ZoomLodTier.Medium));
            Assert.That(snap4K.Tier, Is.EqualTo(ZoomLodTier.Medium));
            Assert.That(snap720.Tier, Is.EqualTo(ZoomLodTier.Far));

            Assert.That(stayClose.Tier, Is.EqualTo(ZoomLodTier.Close));
            Assert.That(dropToMedium.Tier, Is.EqualTo(ZoomLodTier.Medium));
            Assert.That(stayMedium.Tier, Is.EqualTo(ZoomLodTier.Medium));
            Assert.That(returnToClose.Tier, Is.EqualTo(ZoomLodTier.Close));
        });
    }

    /// <summary>
    ///     验证 <see cref="ZoomLodEvaluator" /> 多档一步跳变、模式偏移与 <see cref="FrameBudgetGovernor" /> 帧率压力联动。
    /// </summary>
    [Test]
    public void ZoomLodEvaluator_Should_SupportJumpsModeBiasAndFramePressure()
    {
        var jumpDown = ZoomLodEvaluator.Evaluate(ZoomLodTier.Close, 0.25f, 32f, 1080f);
        var jumpUp = ZoomLodEvaluator.Evaluate(ZoomLodTier.Strategic, 1.0f, 32f, 1080f);
        var highDetailAt060 = ZoomLodEvaluator.Evaluate(ZoomLodTier.Close, 0.60f, 32f, 1080f, ZoomLodMode.HighDetail);
        var perfAt075 = ZoomLodEvaluator.Evaluate(ZoomLodTier.Close, 0.75f, 32f, 1080f, ZoomLodMode.Performance);

        var governor = new FrameBudgetGovernor(new FrameBudgetOptions
        {
            DegradeThresholdMs = 25.0,
            RecoverThresholdMs = 18.0,
            DegradeConsecutiveFrames = 2,
            RecoverConsecutiveFrames = 2,
            SmoothingAlpha = 1.0,
        });
        governor.RecordFrameMs(30.0);
        governor.RecordFrameMs(30.0);
        var underPressureAt075 = ZoomLodEvaluator.Evaluate(
            ZoomLodTier.Close,
            0.75f,
            32f,
            1080f,
            ZoomLodMode.Auto,
            underFramePressure: governor.CurrentTier > 0);

        Assert.Multiple(() =>
        {
            Assert.That(jumpDown.Tier, Is.EqualTo(ZoomLodTier.Strategic));
            Assert.That(jumpDown.TierIndex, Is.EqualTo(3));
            Assert.That(jumpUp.Tier, Is.EqualTo(ZoomLodTier.Close));
            Assert.That(jumpUp.TierIndex, Is.Zero);
            Assert.That(highDetailAt060.Tier, Is.EqualTo(ZoomLodTier.Close));
            Assert.That(perfAt075.Tier, Is.EqualTo(ZoomLodTier.Medium));
            Assert.That(governor.CurrentTier, Is.GreaterThan(0));
            Assert.That(underPressureAt075.UnderFramePressure, Is.True);
            Assert.That(underPressureAt075.Tier, Is.EqualTo(ZoomLodTier.Medium));
        });
    }

    /// <summary>验证 <see cref="ZoomLodEvaluator" /> 对非法缩放与非法 <see cref="ZoomLodOptions" /> 的防御契约。</summary>
    [Test]
    public void ZoomLodEvaluator_WhenInputsOrOptionsInvalid_Should_SanitizeOrThrow()
    {
        var fallback = ZoomLodEvaluator.Evaluate(ZoomLodTier.Close, float.NaN, 32f, -100f);
        // 极小正缩放（0.0001f）与紧凑自定义阈值（无滞回）不得被静默改写或错误回退为 Close。
        var tinyZoom = ZoomLodEvaluator.Evaluate(ZoomLodTier.Strategic, 0.0001f, 32f, 1080f);
        var tightOptions = new ZoomLodOptions
        {
            CloseToMediumThreshold = 0.50f,
            MediumToFarThreshold = 0.49f,
            FarToStrategicThreshold = 0.48f,
            HysteresisMargin = 0f,
        };
        var tightStayClose = ZoomLodEvaluator.Evaluate(ZoomLodTier.Close, 0.51f, 32f, 1080f, options: tightOptions);
        var largeMarginWindow = new QuantizedGridCullWindow(
            chunkSize: 16,
            hysteresisMarginChunks: int.MaxValue,
            maxSlackChunks: int.MaxValue);
        var clampedFullGrid = largeMarginWindow.Resolve(128, 128, 1f, 40f, 40f, 20f, 20f);

        Assert.Multiple(() =>
        {
            Assert.That(tinyZoom.ActualZoom, Is.EqualTo(0.0001f));
            Assert.That(tinyZoom.Tier, Is.EqualTo(ZoomLodTier.Strategic));
            Assert.That(tightStayClose.Tier, Is.EqualTo(ZoomLodTier.Close));
            Assert.That(clampedFullGrid, Is.EqualTo(new GridRect(0, 0, 128, 128)));

            Assert.That(ZoomLodSnapshot.FullDetail.Tier, Is.EqualTo(ZoomLodTier.Close));
            Assert.That(fallback.ActualZoom, Is.EqualTo(1f));
            Assert.That(fallback.EffectiveZoom, Is.EqualTo(1f));
            Assert.That(ZoomLodEvaluator.ComputeEffectiveZoom(0f, 1080f), Is.EqualTo(1f));

            Assert.Throws<ArgumentOutOfRangeException>(() => ZoomLodEvaluator.Evaluate(
                ZoomLodTier.Close,
                1f,
                32f,
                1080f,
                options: new ZoomLodOptions { ReferenceViewportHeightPx = 0f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => ZoomLodEvaluator.Evaluate(
                ZoomLodTier.Close,
                1f,
                32f,
                1080f,
                options: new ZoomLodOptions { CloseToMediumThreshold = 0.40f, MediumToFarThreshold = 0.50f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => ZoomLodEvaluator.Evaluate(
                ZoomLodTier.Close,
                1f,
                32f,
                1080f,
                options: new ZoomLodOptions { HysteresisMargin = -0.01f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => ZoomLodEvaluator.Evaluate(
                ZoomLodTier.Close,
                1f,
                32f,
                1080f,
                options: new ZoomLodOptions { MaxStrategicHeightRatio = -0.5f }));
        });
    }

    /// <summary>
    ///     验证配置 <see cref="ZoomLodOptions.MaxStrategicHeightRatio" /> 后，1080p/1440p/1600p/4K 高分屏在最小缩放处均可稳定切入
    ///     <see cref="ZoomLodTier.Strategic" />，同时保留 <see cref="ZoomLodTier.Close" />/<see cref="ZoomLodTier.Medium" /> 的高分清晰度归一化与退出滞回。
    /// </summary>
    [Test]
    public void ZoomLodEvaluator_WhenMaxStrategicHeightRatioSet_Should_ReachStrategicAcrossHiDpiViewports()
    {
        var cappedOptions = new ZoomLodOptions { MaxStrategicHeightRatio = 1.0f };

        var snap1080 = ZoomLodEvaluator.Evaluate(ZoomLodTier.Close, 0.25f, 32f, 1080f, options: cappedOptions);
        var snap1080Scaled = ZoomLodEvaluator.Evaluate(ZoomLodTier.Close, 0.25f, 32f, 1296f, options: cappedOptions);
        var snap1440 = ZoomLodEvaluator.Evaluate(ZoomLodTier.Close, 0.25f, 32f, 1440f, options: cappedOptions);
        var snap1600 = ZoomLodEvaluator.Evaluate(ZoomLodTier.Close, 0.25f, 32f, 1600f, options: cappedOptions);
        var snap4K = ZoomLodEvaluator.Evaluate(ZoomLodTier.Close, 0.25f, 32f, 2160f, options: cappedOptions);
        var stayStrategic4K = ZoomLodEvaluator.Evaluate(ZoomLodTier.Strategic, 0.35f, 32f, 2160f, options: cappedOptions);
        var exitStrategic4K = ZoomLodEvaluator.Evaluate(ZoomLodTier.Strategic, 0.38f, 32f, 2160f, options: cappedOptions);
        var midZoom4KStillSharp = ZoomLodEvaluator.Evaluate(ZoomLodTier.Close, 0.45f, 32f, 2160f, options: cappedOptions);

        Assert.Multiple(() =>
        {
            Assert.That(snap1080.Tier, Is.EqualTo(ZoomLodTier.Strategic));
            Assert.That(snap1080Scaled.Tier, Is.EqualTo(ZoomLodTier.Strategic));
            Assert.That(snap1440.Tier, Is.EqualTo(ZoomLodTier.Strategic));
            Assert.That(snap1600.Tier, Is.EqualTo(ZoomLodTier.Strategic));
            Assert.That(snap4K.Tier, Is.EqualTo(ZoomLodTier.Strategic));
            Assert.That(stayStrategic4K.Tier, Is.EqualTo(ZoomLodTier.Strategic));
            Assert.That(exitStrategic4K.Tier, Is.EqualTo(ZoomLodTier.Medium));
            Assert.That(midZoom4KStillSharp.Tier, Is.EqualTo(ZoomLodTier.Close));
        });
    }
}
