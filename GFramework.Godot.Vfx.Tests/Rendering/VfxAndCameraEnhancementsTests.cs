// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using GFramework.Godot.Vfx.Choreography;
using GFramework.Godot.Vfx.Rendering;
using GFramework.Godot.Vfx.Text;
using Godot;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Rendering;

/// <summary>
///     验证 <see cref="GodotMultiMesh2DBuffer" /> 的连续 <c>float[]</c> 缓冲布局、包围盒计算与保底缩容，
///     <see cref="FloatingNumberAggregator" /> 的目标/空间聚簇上限与径向分离，
///     <see cref="GodotWorldTextOverlay" /> 的屏幕空间投影与 4 向描边偏移，
///     以及 <see cref="CombatFeelCoordinator" /> 的顿帧开关与创伤上限。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class VfxAndCameraEnhancementsTests
{
    /// <summary>验证 GodotMultiMesh2DBuffer 的 2D Transform + Color + CustomData 打包布局、CustomAabb 计算与保底缩容。</summary>
    [Test]
    public void GodotMultiMesh2DBuffer_PackLayoutBoundsAndShrinkFloor_Should_MatchGodot4Contract()
    {
        var stride = GodotMultiMesh2DBuffer.ComputeFloatsPerInstance(useColors: true, useCustomData: true);
        Assert.Multiple(() =>
        {
            Assert.That(GodotMultiMesh2DBuffer.ComputeFloatsPerInstance(useColors: false, useCustomData: false), Is.EqualTo(8));
            Assert.That(GodotMultiMesh2DBuffer.ComputeFloatsPerInstance(useColors: true, useCustomData: false), Is.EqualTo(12));
            Assert.That(stride, Is.EqualTo(16));
        });

        var buffer = new float[stride * 2];
        var t0 = new Transform2D(new Vector2(2f, 0.5f), new Vector2(-0.5f, 3f), new Vector2(100f, 200f));
        var c0 = new Color(0.25f, 0.5f, 0.75f, 1.0f);
        var d0 = new Color(0.1f, 0.2f, 0.3f, 0.4f);
        var t1 = new Transform2D(Vector2.Right, Vector2.Down, new Vector2(-40f, 50f));

        GodotMultiMesh2DBuffer.PackInstance2D(buffer, 0, t0, useColors: true, c0, useCustomData: true, d0);
        GodotMultiMesh2DBuffer.PackInstance2D(buffer, 1, t1, useColors: true, Colors.White, useCustomData: true, Colors.Transparent);

        var aabb = GodotMultiMesh2DBuffer.ComputeBounds2D(buffer, count: 2, stride, padding: 10f);

        Assert.Multiple(() =>
        {
            // Row 0: [X.X, Y.X, 0, Origin.X]
            Assert.That(buffer[0], Is.EqualTo(2f));
            Assert.That(buffer[1], Is.EqualTo(-0.5f));
            Assert.That(buffer[2], Is.EqualTo(0f));
            Assert.That(buffer[3], Is.EqualTo(100f));
            // Row 1: [X.Y, Y.Y, 0, Origin.Y]
            Assert.That(buffer[4], Is.EqualTo(0.5f));
            Assert.That(buffer[5], Is.EqualTo(3f));
            Assert.That(buffer[6], Is.EqualTo(0f));
            Assert.That(buffer[7], Is.EqualTo(200f));
            // Color RGBA
            Assert.That(buffer[8], Is.EqualTo(0.25f));
            Assert.That(buffer[9], Is.EqualTo(0.5f));
            Assert.That(buffer[10], Is.EqualTo(0.75f));
            Assert.That(buffer[11], Is.EqualTo(1.0f));
            // CustomData RGBA
            Assert.That(buffer[12], Is.EqualTo(0.1f));
            Assert.That(buffer[13], Is.EqualTo(0.2f));
            Assert.That(buffer[14], Is.EqualTo(0.3f));
            Assert.That(buffer[15], Is.EqualTo(0.4f));

            // Bounds cover [-40..100] x [50..200] with 10px padding => [-50, 40] size [160, 170]
            Assert.That(aabb.Position.X, Is.EqualTo(-50f));
            Assert.That(aabb.Position.Y, Is.EqualTo(40f));
            Assert.That(aabb.Size.X, Is.EqualTo(160f));
            Assert.That(aabb.Size.Y, Is.EqualTo(170f));

            // Shrink floor preserves minimum floor capacity
            Assert.That(GodotMultiMesh2DBuffer.ComputeNextShrinkCapacity(512, requiredCount: 10, shrinkFloor: 64), Is.EqualTo(64));
            Assert.That(GodotMultiMesh2DBuffer.ComputeNextShrinkCapacity(512, requiredCount: 100, shrinkFloor: 64), Is.EqualTo(128));
            Assert.That(GodotMultiMesh2DBuffer.ComputeNextShrinkCapacity(64, requiredCount: 0, shrinkFloor: 64), Is.EqualTo(64));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotMultiMesh2DBuffer.ConfigureMultiMeshLayout" /> 严格先将 <c>InstanceCount</c> 清零，
    ///     再依次设置 <c>TransformFormat</c>、<c>UseColors</c>、<c>UseCustomData</c>，最后分配目标容量并清零可见数。
    /// </summary>
    [Test]
    public void GodotMultiMesh2DBuffer_ConfigureMultiMeshLayout_ShouldZeroInstanceCountBeforeFormatChanges()
    {
        var calls = new List<string>();
        GodotMultiMesh2DBuffer.ConfigureMultiMeshLayout(
            count => calls.Add(string.Create(CultureInfo.InvariantCulture, $"InstanceCount={count}")),
            format => calls.Add($"TransformFormat={format}"),
            colors => calls.Add($"UseColors={colors}"),
            customData => calls.Add($"UseCustomData={customData}"),
            visible => calls.Add(string.Create(CultureInfo.InvariantCulture, $"VisibleInstanceCount={visible}")),
            initialCapacity: 64,
            useColors: true,
            useCustomData: true);

        Assert.That(calls, Is.EqualTo((string[])
        [
            "InstanceCount=0",
            "TransformFormat=Transform2D",
            "UseColors=True",
            "UseCustomData=True",
            "InstanceCount=64",
            "VisibleInstanceCount=0",
        ]));
    }

    /// <summary>验证 FloatingNumberAggregator 的单目标上限、局部空间聚簇上限与确定性径向防重叠分离。</summary>
    [Test]
    public void FloatingNumberAggregator_CapsAndRadialSeparation_Should_PreventStacking()
    {
        var aggregator = new FloatingNumberAggregator(
            maxEntries: 32,
            mergeWindowSeconds: 0.0,
            riseSpeedPxPerSecond: 40f,
            maxPerTarget: 2,
            maxPerSpatialCluster: 3,
            spatialClusterRadiusPx: 40f,
            radialSeparationPx: 16f);

        var origin = new Vector2(200f, 150f);
        var e1 = aggregator.PushNumber(101, "damage", 10, origin, Colors.White);
        var e2 = aggregator.PushNumber(101, "crit", 20, origin, Colors.Yellow);
        var e3 = aggregator.PushNumber(101, "dot", 30, origin, Colors.Orange);

        // 同一目标上限为 2：最早的 e1 应被淘汰，仅保留 e2 与 e3，且径向分离使位置互不重合。
        Assert.Multiple(() =>
        {
            Assert.That(aggregator.Entries.Count, Is.EqualTo(2));
            Assert.That(aggregator.Entries[0].Id, Is.EqualTo(e2.Id));
            Assert.That(aggregator.Entries[1].Id, Is.EqualTo(e3.Id));
            Assert.That(e2.WorldPosition, Is.Not.EqualTo(origin));
            Assert.That(e3.WorldPosition, Is.Not.EqualTo(e2.WorldPosition));
            Assert.That(e1.WorldPosition, Is.EqualTo(origin));
        });

        // 在同一空间聚簇内压入不同目标（总上限 3），超过 3 时应淘汰聚簇内最旧条目。
        _ = aggregator.PushNumber(202, "damage", 5, origin, Colors.White);
        _ = aggregator.PushNumber(303, "damage", 6, origin, Colors.White);
        Assert.That(aggregator.Entries.Count, Is.EqualTo(3));

        // 启用合并窗口时，重复命中同一目标应保持径向分离而不会重新叠回相邻条目坐标。
        var mergeAggregator = new FloatingNumberAggregator(
            maxEntries: 16,
            mergeWindowSeconds: 0.5,
            riseSpeedPxPerSecond: 40f,
            maxPerTarget: 0,
            maxPerSpatialCluster: 0,
            spatialClusterRadiusPx: 36f,
            radialSeparationPx: 16f);
        var first = mergeAggregator.PushNumber(1, "damage", 10, origin, Colors.White);
        var second = mergeAggregator.PushNumber(2, "damage", 10, origin, Colors.White);
        var mergedSecond = mergeAggregator.PushNumber(2, "damage", 15, origin, Colors.White);
        Assert.Multiple(() =>
        {
            Assert.That(mergedSecond.Amount, Is.EqualTo(25));
            Assert.That(mergedSecond.WorldPosition, Is.Not.EqualTo(first.WorldPosition));
            Assert.That(mergedSecond.WorldPosition, Is.EqualTo(second.WorldPosition));
        });
    }

    /// <summary>验证 GodotWorldTextOverlay 的屏幕空间整像素投影与 4 向描边偏移计算。</summary>
    [Test]
    public void GodotWorldTextOverlay_ScreenProjectionAndFourWayOutline_Should_Work()
    {
        var canvasTransform = new Transform2D(new Vector2(1.5f, 0f), new Vector2(0f, 1.5f), new Vector2(10.2f, 20.4f));
        var projected = GodotWorldTextOverlay.ProjectWorldToCrispScreen(new Vector2(33.3f, 44.1f), canvasTransform);
        Span<Vector2> offsets = stackalloc Vector2[4];
        GodotWorldTextOverlay.GetFourWayOutlineOffsets(2f, offsets);
        var capturedOffsets = offsets.ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(projected.X, Is.EqualTo(MathF.Round((33.3f * 1.5f) + 10.2f, MidpointRounding.AwayFromZero)));
            Assert.That(projected.Y, Is.EqualTo(MathF.Round((44.1f * 1.5f) + 20.4f, MidpointRounding.AwayFromZero)));
            Assert.That(capturedOffsets[0], Is.EqualTo(new Vector2(-2f, 0f)));
            Assert.That(capturedOffsets[1], Is.EqualTo(new Vector2(2f, 0f)));
            Assert.That(capturedOffsets[2], Is.EqualTo(new Vector2(0f, -2f)));
            Assert.That(capturedOffsets[3], Is.EqualTo(new Vector2(0f, 2f)));
        });
    }

    /// <summary>验证 CombatFeelCoordinator 的 HitstopEnabled 开关与 TriggerImpact 的 maxTraumaCap 上限约束。</summary>
    [Test]
    public void CombatFeelCoordinator_HitstopEnabledAndMaxTraumaCap_Should_ControlFeedback()
    {
        var coordinator = new CombatFeelCoordinator
        {
            HitstopEnabled = false,
        };

        coordinator.TriggerImpact(traumaAmount: 0.8f, hitstopSeconds: 0.08, maxTraumaCap: 0.45f);
        Assert.Multiple(() =>
        {
            Assert.That(coordinator.IsHitstopActive, Is.False);
            Assert.That(coordinator.Trauma, Is.EqualTo(0.45f).Within(1e-4f));
        });

        // 提高创伤后，再触发较低 cap 的轻微受击不应拉低已有创伤，也不应继续叠加。
        coordinator.TriggerImpact(traumaAmount: 0.5f, hitstopSeconds: 0.0, maxTraumaCap: 0.85f);
        var beforeChip = coordinator.Trauma;
        coordinator.TriggerImpact(traumaAmount: 0.3f, hitstopSeconds: 0.0, maxTraumaCap: 0.30f);
        Assert.That(coordinator.Trauma, Is.EqualTo(beforeChip).Within(1e-5f));

        // 重新启用 HitstopEnabled 后顿帧生效。
        coordinator.HitstopEnabled = true;
        coordinator.TriggerImpact(traumaAmount: 0.1f, hitstopSeconds: 0.05);
        Assert.That(coordinator.IsHitstopActive, Is.True);
    }

    /// <summary>验证飘字合并与径向分离均遵守空间聚簇上限，且径向分离不会把条目推得比初始位置更接近已有文字。</summary>
    [Test]
    public void FloatingNumberAggregator_MergeClusterCapAndSafeRadialSeparation_Should_Hold()
    {
        var mergeAgg = new FloatingNumberAggregator(
            maxEntries: 16,
            mergeWindowSeconds: 0.5,
            riseSpeedPxPerSecond: 40f,
            maxPerTarget: 0,
            maxPerSpatialCluster: 1,
            spatialClusterRadiusPx: 40f,
            radialSeparationPx: 0f);
        mergeAgg.PushNumber(1L, "dmg", 10, new Vector2(0f, 0f), Colors.White);
        mergeAgg.PushNumber(2L, "dmg", 20, new Vector2(100f, 0f), Colors.White);
        mergeAgg.PushNumber(2L, "dmg", 5, new Vector2(0f, 0f), Colors.White);

        var separationAgg = new FloatingNumberAggregator(
            maxEntries: 16,
            mergeWindowSeconds: 0.0,
            riseSpeedPxPerSecond: 40f,
            maxPerTarget: 0,
            maxPerSpatialCluster: 0,
            spatialClusterRadiusPx: 36f,
            radialSeparationPx: 16f);
        var p1 = separationAgg.PushText("A", new Vector2(0f, 0f), Colors.White);
        var p2 = separationAgg.PushText("B", new Vector2(10f, 0f), Colors.White);

        var postSepClusterAgg = new FloatingNumberAggregator(
            maxEntries: 16,
            mergeWindowSeconds: 0.0,
            riseSpeedPxPerSecond: 40f,
            maxPerTarget: 0,
            maxPerSpatialCluster: 1,
            spatialClusterRadiusPx: 1f,
            radialSeparationPx: 16f);
        postSepClusterAgg.PushText("First", new Vector2(0f, 0f), Colors.White);
        postSepClusterAgg.PushText("Second", new Vector2(10f, 0f), Colors.White);

        Assert.Multiple(() =>
        {
            Assert.That(mergeAgg.Entries, Has.Count.EqualTo(1));
            Assert.That(mergeAgg.Entries[0].TargetId, Is.EqualTo(2L));
            Assert.That(mergeAgg.Entries[0].Amount, Is.EqualTo(25.0));
            Assert.That(p2.WorldPosition.DistanceTo(p1.WorldPosition), Is.GreaterThanOrEqualTo(10f - 1e-4f));
            Assert.That(postSepClusterAgg.Entries[0].WorldPosition.DistanceTo(postSepClusterAgg.Entries[^1].WorldPosition), Is.GreaterThan(1f));
        });
    }
}
