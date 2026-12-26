// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Vfx.Choreography;
using GFramework.Godot.Vfx.Rendering;
using GFramework.Godot.Vfx.Sprites;
using GFramework.Godot.Vfx.Text;
using Godot;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Choreography;

/// <summary>
///     验证 Wave 2C 在 <c>GFramework.Godot.Vfx</c> 中新增的打击感协调器、世界飘字聚合器、
///     像素区域帧动画器及 MultiMesh 容量增长辅助契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class VfxWave2CExtensionsTests
{
    /// <summary>验证 CombatFeelCoordinator 正确联动顿帧、震屏倍率、减少动态与反馈密度缩放。</summary>
    [Test]
    public void CombatFeelCoordinator_Should_CoordinateHitstopShakeAndAccessibility()
    {
        var coordinator = new CombatFeelCoordinator
        {
            ScreenShakeScale = 0.5f,
        };

        coordinator.TriggerImpact(traumaAmount: 0.8f, hitstopSeconds: 0.08, hitstopTimeScale: 0f);
        var frame1 = coordinator.Step(0.04, activeEntityCount: 5);
        Assert.Multiple(() =>
        {
            Assert.That(frame1.IsHitstopActive, Is.True);
            Assert.That(frame1.ScaledSimulationDelta, Is.EqualTo(0.0).Within(1e-6));
            Assert.That(frame1.CameraShake.Trauma, Is.GreaterThan(0f));
        });

        coordinator.Reset();
        coordinator.ReducedMotion = true;
        coordinator.TriggerImpact(traumaAmount: 0.8f, hitstopSeconds: 0.08, hitstopTimeScale: 0f);
        var reducedFrame = coordinator.Step(0.04, activeEntityCount: 5);
        Assert.Multiple(() =>
        {
            Assert.That(reducedFrame.IsHitstopActive, Is.False);
            Assert.That(reducedFrame.ScaledSimulationDelta, Is.EqualTo(0.04).Within(1e-6));
        });
    }

    /// <summary>验证 FloatingNumberAggregator 在窗口内合并同目标同分类数值、区分不同分类并支持减少动态悬停。</summary>
    [Test]
    public void FloatingNumberAggregator_Should_MergeWithinWindowAndRespectReducedMotion()
    {
        var aggregator = new FloatingNumberAggregator(maxEntries: 4, mergeWindowSeconds: 0.3, riseSpeedPxPerSecond: 40f);
        var first = aggregator.PushNumber(targetId: 10, "damage", 15, new Vector2(100f, 100f), Colors.Red);
        aggregator.Update(0.1, reducedMotion: false);
        var merged = aggregator.PushNumber(targetId: 10, "damage", 25, new Vector2(100f, 96f), Colors.Red);
        _ = aggregator.PushNumber(targetId: 10, "heal", 10, new Vector2(100f, 96f), Colors.Green);

        Assert.Multiple(() =>
        {
            Assert.That(merged.Id, Is.EqualTo(first.Id));
            Assert.That(merged.Amount, Is.EqualTo(40.0));
            Assert.That(merged.DisplayText, Is.EqualTo("40"));
            Assert.That(aggregator.Entries, Has.Count.EqualTo(2));
        });

        var yBefore = aggregator.Entries[0].WorldPosition.Y;
        aggregator.Update(0.2, reducedMotion: true);
        Assert.That(aggregator.Entries[0].WorldPosition.Y, Is.EqualTo(yBefore));

        aggregator.Update(2.0, reducedMotion: true);
        Assert.That(aggregator.Entries, Is.Empty);
    }

    /// <summary>验证 PixelRegionAnimator 支持循环、往返、单次结束与脏标记消费，以及 MultiMesh 容量倍增计算。</summary>
    [Test]
    public void PixelRegionAnimatorAndMultiMeshCapacity_Should_BehaveDeterministically()
    {
        Rect2[] frames =
        [
            new(0, 0, 16, 16),
            new(16, 0, 16, 16),
            new(32, 0, 16, 16),
        ];

        var pingPong = new PixelRegionAnimator(frames, fps: 10.0, loop: true, pingPong: true);
        Assert.That(pingPong.ConsumeDirty(), Is.True);
        Assert.That(pingPong.ConsumeDirty(), Is.False);

        pingPong.Update(0.21);
        Assert.Multiple(() =>
        {
            Assert.That(pingPong.CurrentFrameIndex, Is.EqualTo(2));
            Assert.That(pingPong.IsDirty, Is.True);
        });

        pingPong.Update(0.10);
        Assert.That(pingPong.CurrentFrameIndex, Is.EqualTo(1));

        var oneShot = new PixelRegionAnimator(frames, fps: 10.0, loop: false);
        oneShot.Update(0.50);
        var singleFrame = new PixelRegionAnimator([new Rect2(0, 0, 16, 16)], fps: 10.0, loop: false);
        singleFrame.Update(0.05);
        var finishedEarly = singleFrame.IsFinished;
        singleFrame.Update(0.06);

        var coordinator = new CombatFeelCoordinator();
        coordinator.TriggerImpact(0.5f, eventWeight: 20);
        _ = coordinator.Step(0.1, activeEntityCount: 50);
        Assert.That(coordinator.Density, Is.GreaterThan(0f));
        coordinator.Reset();

        Assert.Multiple(() =>
        {
            Assert.That(oneShot.CurrentFrameIndex, Is.EqualTo(2));
            Assert.That(oneShot.IsFinished, Is.True);
            Assert.That(finishedEarly, Is.False);
            Assert.That(singleFrame.IsFinished, Is.True);
            Assert.That(coordinator.Density, Is.Zero);
            Assert.That(GodotMultiMesh2DBuffer.ComputeNextCapacity(64, 130), Is.EqualTo(256));
        });
    }
}
