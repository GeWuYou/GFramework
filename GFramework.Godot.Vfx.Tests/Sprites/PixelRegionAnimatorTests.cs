// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Godot.Vfx.Sprites;
using Godot;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Sprites;

/// <summary>
///     验证 <see cref="PixelRegionAnimator" /> 的均匀 FPS 模式向后兼容性与逐帧可变持续时长播放逻辑。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class PixelRegionAnimatorTests
{
    private static readonly Rect2[] ThreeFrames =
    [
        new(0, 0, 16, 16),
        new(16, 0, 16, 16),
        new(32, 0, 16, 16),
    ];

    /// <summary>验证逐帧可变持续时长支持不同帧停留时长、单次大增量跨帧推进、循环与切换回均匀 FPS。</summary>
    [Test]
    public void VariableDurationFrames_Should_AdvanceByPerFrameDurationAndSwitchBackToUniformFps()
    {
        var animator = new PixelRegionAnimator(ThreeFrames, [0.30, 0.10, 0.50], loop: true);

        Assert.Multiple(() =>
        {
            Assert.That(animator.HasVariableFrameDurations, Is.True);
            Assert.That(animator.CurrentFrameDurationSeconds, Is.EqualTo(0.30).Within(1e-6));
            Assert.That(animator.GetFrameDuration(1), Is.EqualTo(0.10).Within(1e-6));
            Assert.That(animator.ConsumeDirty(), Is.True);
        });

        // 0.25s 不足以离开第 0 帧（0.30s）。
        Assert.That(animator.Update(0.25), Is.False);
        Assert.That(animator.CurrentFrameIndex, Is.Zero);

        // 再加 0.16s（累计 0.41s）：消耗第 0 帧 0.30s 与第 1 帧 0.10s，直接落到第 2 帧并剩余 0.01s。
        Assert.That(animator.Update(0.16), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(animator.CurrentFrameIndex, Is.EqualTo(2));
            Assert.That(animator.CurrentRegion, Is.EqualTo(ThreeFrames[2]));
            Assert.That(animator.CurrentFrameDurationSeconds, Is.EqualTo(0.50).Within(1e-6));
            Assert.That(animator.ConsumeDirty(), Is.True);
        });

        // 再加 0.49s（累计 0.50s）：循环回到第 0 帧。
        Assert.That(animator.Update(0.49), Is.True);
        Assert.That(animator.CurrentFrameIndex, Is.Zero);

        // 调用 SetFps 切回均匀帧率模式。
        animator.SetFps(20.0);
        Assert.Multiple(() =>
        {
            Assert.That(animator.HasVariableFrameDurations, Is.False);
            Assert.That(animator.CurrentFrameDurationSeconds, Is.EqualTo(0.05).Within(1e-6));
        });
    }

    /// <summary>验证单次播放与往返模式结合逐帧可变时长及非法参数校验。</summary>
    [Test]
    public void VariableDurationFrames_Should_HandleOneShotPingPongAndValidateArguments()
    {
        var oneShot = new PixelRegionAnimator(ThreeFrames, [0.10, 0.20, 0.05], loop: false);
        Assert.That(oneShot.Update(0.35), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(oneShot.CurrentFrameIndex, Is.EqualTo(2));
            Assert.That(oneShot.IsFinished, Is.True);
            Assert.That(oneShot.Update(0.10), Is.False);
        });

        var pingPong = new PixelRegionAnimator(ThreeFrames, [0.10, 0.20, 0.30], loop: true, pingPong: true);
        _ = pingPong.Update(0.60);
        Assert.That(pingPong.CurrentFrameIndex, Is.EqualTo(1));

        Assert.Multiple(() =>
        {
            Assert.That(() => new PixelRegionAnimator(ThreeFrames, [0.10, 0.20]), Throws.TypeOf<ArgumentException>());
            Assert.That(() => new PixelRegionAnimator(ThreeFrames, [0.10, 0.0, 0.20]), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new PixelRegionAnimator(ThreeFrames, [0.10, double.NaN, 0.20]), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => oneShot.GetFrameDuration(-1), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => oneShot.GetFrameDuration(3), Throws.TypeOf<ArgumentOutOfRangeException>());
        });
    }
}
