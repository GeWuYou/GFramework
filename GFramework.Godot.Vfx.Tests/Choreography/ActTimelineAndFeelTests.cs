// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Godot.Vfx.Choreography;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Choreography;

/// <summary>
///     验证 <see cref="ActTimelinePlayer" />、<see cref="HitstopController" /> 与 <see cref="CameraTraumaController" /> 的确定性编排与打击感行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ActTimelineAndFeelTests
{
    private static readonly string[] ExpectedBeatTags = ["start", "hit"];

    /// <summary>
    ///     验证动作编排时间轴按时刻排序、支持零时刻节拍、单调仅触发一次并在到达总时长后停止。
    /// </summary>
    [Test]
    public void ActTimelinePlayer_Should_FireSortedBeatsOnceAndComplete()
    {
        var act = new ActChoreography
        {
            ActId = "heavy_strike",
            DurationSeconds = 0.40d,
            Beats =
            [
                new ActHitBeat(0.25d, VfxCueId: "impact_burst", AudioCueId: "HeavyHit", HitstopSeconds: 0.05d, Trauma: 0.6f, EventTag: "hit"),
                new ActHitBeat(0.0d, VfxCueId: "windup_flash", EventTag: "start"),
            ],
        };

        var player = new ActTimelinePlayer();
        var tags = new List<string>();
        player.Start(act);

        Assert.That(player.Advance(0.0d, beat => tags.Add(beat.EventTag ?? string.Empty)), Is.EqualTo(1));
        Assert.That(player.Advance(0.15d, beat => tags.Add(beat.EventTag ?? string.Empty)), Is.EqualTo(0));
        Assert.That(player.Advance(0.20d, beat => tags.Add(beat.EventTag ?? string.Empty)), Is.EqualTo(1));
        Assert.That(player.Advance(0.10d, beat => tags.Add(beat.EventTag ?? string.Empty)), Is.EqualTo(0));

        Assert.Multiple(() =>
        {
            Assert.That(tags, Is.EqualTo(ExpectedBeatTags));
            Assert.That(player.IsPlaying, Is.False);
            Assert.That(player.Current, Is.Null);
            Assert.That(player.NormalizedProgress, Is.EqualTo(1f).Within(1e-4f));
        });
    }

    /// <summary>
    ///     验证同一时刻节拍保持编写顺序、回调重播不会死循环以及运行中修改编排时长不影响已快照的播放。
    /// </summary>
    [Test]
    public void ActTimelinePlayer_Should_PreserveEqualTimeOrderGuardReentrantRestartAndSnapshotDuration()
    {
        var simultaneousBeats = new ActHitBeat[20];
        var expectedOrder = new string[20];
        for (var i = 0; i < simultaneousBeats.Length; i++)
        {
            var tag = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"b{i:D2}");
            expectedOrder[i] = tag;
            simultaneousBeats[i] = new ActHitBeat(0.10d, EventTag: tag);
        }

        var stableAct = new ActChoreography
        {
            ActId = "simultaneous",
            DurationSeconds = 0.50d,
            Beats = simultaneousBeats,
        };

        var player = new ActTimelinePlayer();
        var observedOrder = new List<string>();
        player.Start(stableAct);
        stableAct.DurationSeconds = 0.05d;
        _ = player.Advance(0.20d, beat => observedOrder.Add(beat.EventTag ?? string.Empty));
        Assert.That(observedOrder, Is.EqualTo(expectedOrder));

        var zeroBeatAct = new ActChoreography
        {
            ActId = "restart_zero",
            DurationSeconds = 0.25d,
            Beats = [new ActHitBeat(0.0d, EventTag: "zero")],
        };

        var callbackCalls = 0;
        player.Start(zeroBeatAct);
        var fired = player.Advance(0.0d, _ =>
        {
            callbackCalls++;
            player.Start(zeroBeatAct);
        });

        Assert.Multiple(() =>
        {
            Assert.That(fired, Is.EqualTo(1));
            Assert.That(callbackCalls, Is.EqualTo(1));
            Assert.That(player.IsPlaying, Is.True);
        });
    }

    /// <summary>
    ///     验证受击顿帧采用非累加取大合并、部分帧平滑混合、上限夹取与无障碍减少动态跳过语义。
    /// </summary>
    [Test]
    public void HitstopController_Should_MergeNonAdditivelyBlendPartialFrameAndRespectReducedMotion()
    {
        var hitstop = new HitstopController(maxDurationSeconds: 0.15d);
        hitstop.Request(0.05d, timeScale: 0.0f, reducedMotion: true);
        Assert.That(hitstop.IsActive, Is.False);

        hitstop.Request(0.05d, timeScale: 0.2f);
        hitstop.Request(0.03d, timeScale: 0.0f);
        Assert.That(hitstop.RemainingSeconds, Is.EqualTo(0.05d).Within(1e-6d));

        var frozen = hitstop.Step(0.04d);
        var resumed = hitstop.Step(0.03d);

        Assert.Multiple(() =>
        {
            Assert.That(frozen.IsHitstopActive, Is.True);
            Assert.That(frozen.ScaledDeltaSeconds, Is.EqualTo(0d).Within(1e-6d));
            Assert.That(resumed.IsHitstopActive, Is.False);
            Assert.That(resumed.ScaledDeltaSeconds, Is.EqualTo(0.02d).Within(1e-6d));
        });
    }

    /// <summary>
    ///     验证镜头震动创伤平方曲线、确定性采样、减少动态衰减以及归零恢复行为。
    /// </summary>
    [Test]
    public void CameraTraumaController_Should_FollowQuadraticCurveDecayAndReducedMotion()
    {
        var full = new CameraTraumaController(new CameraTraumaOptions
        {
            MaxOffsetX = 20f,
            MaxOffsetY = 20f,
            MaxRotationRadians = 0.04f,
            DecayPerSecond = 2.0f,
            ReducedMotionScale = 0.25f,
        });
        full.AddTrauma(0.8f);
        var s1 = full.Step(0.02d);

        var reduced = new CameraTraumaController(new CameraTraumaOptions
        {
            MaxOffsetX = 20f,
            MaxOffsetY = 20f,
            MaxRotationRadians = 0.04f,
            DecayPerSecond = 2.0f,
            ReducedMotionScale = 0.25f,
        });
        reduced.AddTrauma(0.8f, reducedMotion: true);
        var s2 = reduced.Step(0.02d);

        var settled = full.Step(1.0d);

        Assert.Multiple(() =>
        {
            Assert.That(s2.Trauma, Is.EqualTo(s1.Trauma).Within(1e-5f));
            Assert.That(s2.OffsetX, Is.EqualTo(s1.OffsetX * 0.25f).Within(1e-4f));
            Assert.That(s2.OffsetY, Is.EqualTo(s1.OffsetY * 0.25f).Within(1e-4f));
            Assert.That(s2.RotationRadians, Is.EqualTo(s1.RotationRadians * 0.25f).Within(1e-5f));
            Assert.That(settled.Trauma, Is.EqualTo(0f));
            Assert.That(settled.OffsetX, Is.EqualTo(0f));
            Assert.That(settled.RotationRadians, Is.EqualTo(0f));
        });
    }

    /// <summary>
    ///     验证非法编排、非法顿帧上限与非法震屏配置被拒绝。
    /// </summary>
    [Test]
    public void ChoreographyComponents_Should_RejectInvalidOptions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = new HitstopController(0d));
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = new CameraTraumaController(new CameraTraumaOptions { DecayPerSecond = 0f }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ActTimelinePlayer().Start(new ActChoreography
            {
                ActId = "bad",
                DurationSeconds = 0.2d,
                Beats = [new ActHitBeat(0.5d)],
            }));
    }
}
