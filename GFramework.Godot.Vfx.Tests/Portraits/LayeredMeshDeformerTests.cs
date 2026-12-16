// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Numerics;
using GFramework.Godot.Vfx.Portraits;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Portraits;

/// <summary>
///     验证 <see cref="LayeredMeshDeformer" /> 的四种形变模式、无缝循环闭合性、网格完整性审计、
///     眨眼与脉冲曲线以及局部高斯呼吸的肩部零漂移保护。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class LayeredMeshDeformerTests
{
    /// <summary>
    ///     验证全部四种形变模式在合法参数下均通过网格完整性审计（零翻转且拉伸落在 <c>[0.65, 1.35]</c>），并严格锁定根部固定半径。
    /// </summary>
    /// <param name="mode">待测形变模式。</param>
    [TestCase(PortraitDeformMode.Rigid)]
    [TestCase(PortraitDeformMode.Linear)]
    [TestCase(PortraitDeformMode.StrandFlow)]
    [TestCase(PortraitDeformMode.SplineFlow)]
    public void AuditMeshIntegrity_Should_PassForAllFourValidDeformModes(PortraitDeformMode mode)
    {
        var layer = CreateSwayLayer(mode, amplitude: 0.018f, waveFreq: 1.0f);

        var audit = LayeredMeshDeformer.AuditMeshIntegrity(layer, phases: 12, cols: 12, rows: 12);
        var rootAtQuarter = LayeredMeshDeformer.EvaluatePoint(layer, 0.5f, 0.2f, 0.25d);
        var tipAtQuarter = LayeredMeshDeformer.EvaluatePoint(layer, 0.5f, 0.8f, 0.25d);

        Assert.Multiple(() =>
        {
            Assert.That(audit.IsValid, Is.True);
            Assert.That(audit.FlippedTriangles, Is.EqualTo(0));
            Assert.That(audit.MinEdgeStretch, Is.GreaterThanOrEqualTo(0.65f));
            Assert.That(audit.MaxEdgeStretch, Is.LessThanOrEqualTo(1.35f));
            Assert.That(Vector2.Distance(rootAtQuarter, new Vector2(0.5f, 0.2f)), Is.LessThan(1e-6f));

            if (mode == PortraitDeformMode.Rigid)
            {
                Assert.That(Vector2.Distance(tipAtQuarter, new Vector2(0.5f, 0.8f)), Is.LessThan(1e-6f));
            }
            else
            {
                Assert.That(Vector2.Distance(tipAtQuarter, new Vector2(0.5f, 0.8f)), Is.GreaterThan(1e-4f));
            }
        });
    }

    /// <summary>
    ///     验证极端 <see cref="PortraitDeformMode.SplineFlow" /> 振幅导致网格自交翻转时，<see cref="LayeredMeshDeformer.AuditMeshIntegrity" /> 能够可靠检出。
    /// </summary>
    [Test]
    public void AuditMeshIntegrity_Should_DetectFlippedTrianglesOnExtremeSplineFlow()
    {
        var extremeLayer = CreateSwayLayer(PortraitDeformMode.SplineFlow, amplitude: 1.2f, waveFreq: 1.5f);

        var audit = LayeredMeshDeformer.AuditMeshIntegrity(extremeLayer, phases: 12, cols: 12, rows: 12);

        Assert.Multiple(() =>
        {
            Assert.That(audit.FlippedTriangles, Is.GreaterThan(0));
            Assert.That(audit.IsValid, Is.False);
        });
    }

    /// <summary>
    ///     验证所有形变组件、眨眼透明度与脉冲透明度在 <c>phase = 0.0</c> 与 <c>phase = 1.0</c> 处无缝闭合。
    /// </summary>
    [Test]
    public void Evaluate_Should_WrapSeamlesslyBetweenPhaseZeroAndPhaseOne()
    {
        var complexLayer = CreateComplexLayer();
        var restGrid = LayeredMeshDeformer.BuildRestGrid(complexLayer.Bounds, 6, 6);
        var atZero = new Vector2[restGrid.RestPositions.Length];
        var atOne = new Vector2[restGrid.RestPositions.Length];

        LayeredMeshDeformer.EvaluateVertices(complexLayer, restGrid, 0.0d, atZero);
        LayeredMeshDeformer.EvaluateVertices(complexLayer, restGrid, 1.0d, atOne);

        var blink = new PortraitBlinkSpec { BlinkDurationSec = 0.16f, BlinkPhase = 0.5f };
        var pulse = new PortraitPulseSpec { MinOpacity = 0.3f, MaxOpacity = 0.9f, PeriodMult = 2, PhaseOffset = 0.12f };

        Assert.Multiple(() =>
        {
            for (var i = 0; i < atZero.Length; i++)
            {
                Assert.That(Vector2.Distance(atZero[i], atOne[i]), Is.LessThan(1e-6f));
            }

            Assert.That(
                LayeredMeshDeformer.EvaluateBlinkAlpha(blink, 0.0d, 4.0d),
                Is.EqualTo(LayeredMeshDeformer.EvaluateBlinkAlpha(blink, 1.0d, 4.0d)).Within(1e-6f));
            Assert.That(
                LayeredMeshDeformer.EvaluatePulseOpacity(pulse, 0.0d),
                Is.EqualTo(LayeredMeshDeformer.EvaluatePulseOpacity(pulse, 1.0d)).Within(1e-6f));
        });
    }

    /// <summary>
    ///     验证眨眼透明度在峰值相位达到 <c>1.0</c>、窗口内呈对称平滑钟形，且在眨眼窗口外严格为 <c>0.0</c>。
    /// </summary>
    [Test]
    public void EvaluateBlinkAlpha_Should_PeakAtBlinkPhaseAndReturnZeroOutsideWindow()
    {
        var blink = new PortraitBlinkSpec
        {
            BlinkDurationSec = 0.2f,
            BlinkPhase = 0.5f,
        };

        var atPeak = LayeredMeshDeformer.EvaluateBlinkAlpha(blink, 0.5d, 4.0d);
        var atQuarterLeft = LayeredMeshDeformer.EvaluateBlinkAlpha(blink, 0.4875d, 4.0d);
        var atQuarterRight = LayeredMeshDeformer.EvaluateBlinkAlpha(blink, 0.5125d, 4.0d);
        var atOutsideLeft = LayeredMeshDeformer.EvaluateBlinkAlpha(blink, 0.2d, 4.0d);
        var atOutsideRight = LayeredMeshDeformer.EvaluateBlinkAlpha(blink, 0.85d, 4.0d);

        Assert.Multiple(() =>
        {
            Assert.That(atPeak, Is.EqualTo(1f).Within(1e-6f));
            Assert.That(atQuarterLeft, Is.GreaterThan(0.1f).And.LessThan(0.95f));
            Assert.That(atQuarterLeft, Is.EqualTo(atQuarterRight).Within(1e-5f));
            Assert.That(atOutsideLeft, Is.EqualTo(0f));
            Assert.That(atOutsideRight, Is.EqualTo(0f));
        });
    }

    /// <summary>
    ///     验证脉冲透明度始终保持在 <c>[MinOpacity, MaxOpacity]</c> 范围内并在周期内触及上下极值。
    /// </summary>
    [Test]
    public void EvaluatePulseOpacity_Should_StayWithinConfiguredBoundsAndReachExtrema()
    {
        var pulse = new PortraitPulseSpec
        {
            MinOpacity = 0.25f,
            MaxOpacity = 0.85f,
            PeriodMult = 2,
            PhaseOffset = 0f,
        };

        var observedMin = float.PositiveInfinity;
        var observedMax = float.NegativeInfinity;
        for (var i = 0; i < 64; i++)
        {
            var value = LayeredMeshDeformer.EvaluatePulseOpacity(pulse, i / 64.0d);
            Assert.That(value, Is.InRange(pulse.MinOpacity - 1e-6f, pulse.MaxOpacity + 1e-6f));
            observedMin = MathF.Min(observedMin, value);
            observedMax = MathF.Max(observedMax, value);
        }

        Assert.Multiple(() =>
        {
            Assert.That(observedMin, Is.EqualTo(pulse.MinOpacity).Within(1e-4f));
            Assert.That(observedMax, Is.EqualTo(pulse.MaxOpacity).Within(1e-4f));
        });
    }

    /// <summary>
    ///     验证局部高斯呼吸在胸区中心产生明显垂直起伏、<c>BreathSwell = 0</c> 时不产生水平膨胀，且受保护肩部点位移严格小于 <c>0.2px</c>。
    /// </summary>
    [Test]
    public void ChestBounce_Should_IsolateMotionAndKeepProtectedShoulderUnderThreshold()
    {
        var bodyLayer = new PortraitLayerSpec
        {
            Id = "torso",
            Bounds = PortraitBounds.Full,
            ChestBounce = new PortraitChestBounceSpec
            {
                Cx = 0.50f,
                Cy = 0.52f,
                Rx = 0.08f,
                Ry = 0.06f,
                BreathLift = 0.008f,
                JiggleAmp = 0.0015f,
                BreathSwell = 0f,
                PeriodMult = 1,
            },
        };

        var maxCenterPx = 0f;
        var maxShoulderPx = 0f;
        var maxHorizontalDrift = 0f;

        for (var step = 0; step < 24; step++)
        {
            var phase = step / 24.0d;
            var centerPoint = LayeredMeshDeformer.EvaluatePoint(bodyLayer, 0.50f, 0.52f, phase);
            maxHorizontalDrift = MathF.Max(maxHorizontalDrift, MathF.Abs(centerPoint.X - 0.50f));

            var centerPx = LayeredMeshDeformer.EvaluatePointDisplacementPx(bodyLayer, 0.50f, 0.52f, phase, 1024, 1024);
            var shoulderPx = LayeredMeshDeformer.EvaluatePointDisplacementPx(bodyLayer, 0.28f, 0.36f, phase, 1024, 1024);
            maxCenterPx = MathF.Max(maxCenterPx, centerPx);
            maxShoulderPx = MathF.Max(maxShoulderPx, shoulderPx);
        }

        Assert.Multiple(() =>
        {
            Assert.That(maxCenterPx, Is.GreaterThan(4.0f));
            Assert.That(maxHorizontalDrift, Is.LessThan(1e-6f));
            Assert.That(maxShoulderPx, Is.LessThan(0.2f));
        });
    }

    /// <summary>
    ///     验证声明 <see cref="PortraitBlinkSpec.HeadLayerId" /> 的眨眼层自动继承目标头部图层的形变参数，
    ///     确保闭眼网格随移动中的面部严格同步运动。
    /// </summary>
    [Test]
    public void ResolveEffectiveDeformLayer_Should_InheritHeadMotionForBlinkLayer()
    {
        var head = new PortraitLayerSpec
        {
            Id = "head",
            Kind = PortraitLayerKind.Part,
            Role = "head",
            Pin = new PortraitPinSpec(0.5f, 0.65f, 0.5f, 0.25f, 0.04f, 0.25f),
            Motion = new PortraitMotionSpec { PendulumDeg = 4.0f, PeriodMult = 1 },
            ParentPivot = new PortraitParentPivotSpec(0.5f, 0.8f, 2.0f, PeriodMult: 1),
        };
        var blink = new PortraitLayerSpec
        {
            Id = "blink",
            Kind = PortraitLayerKind.Blink,
            Blink = new PortraitBlinkSpec { HeadLayerId = "head", BlinkDurationSec = 0.16f, BlinkPhase = 0.5f },
        };
        var rig = new PortraitRigSpec { Layers = [head, blink] };

        var effective = LayeredMeshDeformer.ResolveEffectiveDeformLayer(rig, blink);
        var headPoint = LayeredMeshDeformer.EvaluatePoint(head, 0.55f, 0.35f, 0.25d);
        var blinkPoint = LayeredMeshDeformer.EvaluatePoint(effective, 0.55f, 0.35f, 0.25d);

        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(headPoint, new Vector2(0.55f, 0.35f)), Is.GreaterThan(1e-3f));
            Assert.That(Vector2.Distance(blinkPoint, headPoint), Is.LessThan(1e-6f));
        });
    }

    /// <summary>
    ///     验证非正方形画布（<c>1024×1536</c>）上执行刚性摆动与父枢轴旋转时，像素空间边长保持刚体不变形。
    /// </summary>
    [Test]
    public void EvaluatePoint_Should_PreserveRigidShapeOnNonSquareCanvas()
    {
        const float canvasWidth = 1024f;
        const float canvasHeight = 1536f;
        const float aspectRatio = canvasWidth / canvasHeight;

        var layer = new PortraitLayerSpec
        {
            Id = "rigid_part",
            Bounds = PortraitBounds.Full,
            ParentPivot = new PortraitParentPivotSpec(0.5f, 0.5f, 18.0f, PeriodMult: 1),
        };

        var p0 = new Vector2(0.4f, 0.4f);
        var p1 = new Vector2(0.6f, 0.4f);
        var p2 = new Vector2(0.4f, 0.6f);

        var r0 = LayeredMeshDeformer.EvaluatePoint(layer, p0.X, p0.Y, 0.25d, aspectRatio);
        var r1 = LayeredMeshDeformer.EvaluatePoint(layer, p1.X, p1.Y, 0.25d, aspectRatio);
        var r2 = LayeredMeshDeformer.EvaluatePoint(layer, p2.X, p2.Y, 0.25d, aspectRatio);

        static float PixelDist(Vector2 a, Vector2 b) =>
            Vector2.Distance(new Vector2(a.X * canvasWidth, a.Y * canvasHeight), new Vector2(b.X * canvasWidth, b.Y * canvasHeight));

        var audit = LayeredMeshDeformer.AuditMeshIntegrity(layer, phases: 12, cols: 6, rows: 6, aspectRatio: aspectRatio);

        Assert.Multiple(() =>
        {
            Assert.That(PixelDist(r0, r1), Is.EqualTo(PixelDist(p0, p1)).Within(1e-2f));
            Assert.That(PixelDist(r0, r2), Is.EqualTo(PixelDist(p0, p2)).Within(1e-2f));
            Assert.That(audit.IsValid, Is.True);
            Assert.That(audit.MinEdgeStretch, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(audit.MaxEdgeStretch, Is.EqualTo(1f).Within(1e-3f));
        });
    }

    /// <summary>
    ///     验证高频 <see cref="PortraitChestBounceSpec.PeriodMult" />（如 <c>6</c>）在默认 <c>phases = 12</c> 下
    ///     不会因混叠落于零点而漏检网格翻转。
    /// </summary>
    [Test]
    public void AuditMeshIntegrity_Should_DetectFoldsOnHighFrequencyChestBounceWithDefaultPhases()
    {
        var layer = new PortraitLayerSpec
        {
            Id = "high_freq_chest",
            Bounds = PortraitBounds.Full,
            ChestBounce = new PortraitChestBounceSpec
            {
                Cx = 0.5f,
                Cy = 0.5f,
                Rx = 0.08f,
                Ry = 0.06f,
                BreathLift = 0.12f,
                JiggleAmp = 0f,
                BreathSwell = 0f,
                PeriodMult = 6,
            },
        };

        var audit = LayeredMeshDeformer.AuditMeshIntegrity(layer);

        Assert.Multiple(() =>
        {
            Assert.That(audit.FlippedTriangles, Is.GreaterThan(0));
            Assert.That(audit.IsValid, Is.False);
        });
    }

    /// <summary>
    ///     验证超出审计上限的活跃超高倍频会被立即拒绝而不会导致死循环卡顿，同时零振幅非活跃呼吸层不受高倍频影响。
    /// </summary>
    [Test]
    public void AuditMeshIntegrity_Should_RejectUnsupportedActiveFrequencyAndIgnoreInactiveChestBounce()
    {
        var inactive = new PortraitLayerSpec
        {
            Id = "inactive_chest",
            Bounds = PortraitBounds.Full,
            ChestBounce = new PortraitChestBounceSpec
            {
                BreathLift = 0f,
                JiggleAmp = 0f,
                BreathSwell = 0f,
                PeriodMult = 1_000_000,
            },
        };

        var activeExtreme = new PortraitLayerSpec
        {
            Id = "extreme_chest",
            Bounds = PortraitBounds.Full,
            ChestBounce = new PortraitChestBounceSpec
            {
                BreathLift = 0.01f,
                PeriodMult = 1_000_000,
            },
        };

        var inactiveAudit = LayeredMeshDeformer.AuditMeshIntegrity(inactive);
        Assert.Multiple(() =>
        {
            Assert.That(inactiveAudit.IsValid, Is.True);
            Assert.Throws<ArgumentOutOfRangeException>(() => LayeredMeshDeformer.AuditMeshIntegrity(activeExtreme));
            Assert.Throws<ArgumentOutOfRangeException>(() => LayeredMeshDeformer.AuditMeshIntegrity(inactive, phases: 1000));
        });
    }

    private static PortraitLayerSpec CreateComplexLayer()
    {
        return new PortraitLayerSpec
        {
            Id = "complex_hair",
            Bounds = new PortraitBounds(0.1f, 0.1f, 0.9f, 0.95f),
            Pin = new PortraitPinSpec(0.5f, 0.2f, 0.5f, 0.85f, 0.04f, 0.22f),
            Sway = new PortraitSwaySpec
            {
                Mode = PortraitDeformMode.StrandFlow,
                Amplitude = 0.02f,
                WaveFreq = 1.2f,
                PeriodMult = 2,
                PhaseOffset = 0.17f,
                Irregularity = 0.25f,
                StrandSpread = 1.3f,
            },
            Motion = new PortraitMotionSpec
            {
                PendulumDeg = 2.0f,
                PeriodMult = 1,
                PhaseOffset = 0.3f,
                FloatEnabled = true,
            },
            ParentPivot = new PortraitParentPivotSpec(0.5f, 0.25f, 1.2f, PeriodMult: 1, PhaseOffset: 0.1f),
            ChestBounce = new PortraitChestBounceSpec
            {
                Cx = 0.5f,
                Cy = 0.55f,
                Rx = 0.08f,
                Ry = 0.06f,
                BreathLift = 0.006f,
                JiggleAmp = 0.0015f,
                BreathSwell = 0f,
                PeriodMult = 1,
            },
        };
    }

    private static PortraitLayerSpec CreateSwayLayer(PortraitDeformMode mode, float amplitude, float waveFreq)
    {
        return new PortraitLayerSpec
        {
            Id = "test_layer",
            Bounds = PortraitBounds.Full,
            Pin = new PortraitPinSpec(0.5f, 0.2f, 0.5f, 0.8f, FixedRadius: 0.05f, InfluenceRadius: 0.22f),
            Sway = new PortraitSwaySpec
            {
                Mode = mode,
                Amplitude = amplitude,
                WaveFreq = waveFreq,
                PeriodMult = 1,
                DirectionDeg = 90f,
                Irregularity = 0.2f,
                StrandSpread = 1.2f,
            },
        };
    }
}
