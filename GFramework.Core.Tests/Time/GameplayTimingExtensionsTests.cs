// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Core.Time;
using NUnit.Framework;

namespace GFramework.Core.Tests.Time;

/// <summary>
///     验证 <see cref="FixedTimestepClock" /> 单帧最大步数覆写、<see cref="CooldownSet{TKey}" />、
///     <see cref="TimedEffectTracker{TKey}" /> 与 <see cref="ActionClock{TActorId}" /> 的确定性时序行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GameplayTimingExtensionsTests
{
    /// <summary>验证单帧 maxStepsOverride 限制当帧步数而不修改构造期默认上限。</summary>
    [Test]
    public void FixedTimestepClock_AdvanceWithMaxStepsOverride_Should_CapSingleAdvance()
    {
        var clock = new FixedTimestepClock(stepSeconds: 0.05, maxStepsPerAdvance: 5);
        var steps = clock.Advance(0.25, maxStepsOverride: 2);

        Assert.Multiple(() =>
        {
            Assert.That(steps, Is.EqualTo(2));
            Assert.That(clock.TotalSteps, Is.EqualTo(2));
            Assert.That(clock.MaxStepsPerAdvance, Is.EqualTo(5));
        });
    }

    /// <summary>验证冷却集合支持启动、延长、缩减、步进到期通知与快照往返恢复。</summary>
    [Test]
    public void CooldownSet_Should_TrackProgressExpireAndRoundTripState()
    {
        var cooldowns = new CooldownSet<string>(StringComparer.Ordinal);
        cooldowns.Start("dash", 4.0);
        cooldowns.StartOrExtend("dash", 2.0);
        cooldowns.Start("ult", 10.0);
        var expired = new List<string>();

        var fired1 = cooldowns.Tick(2.0, expired);
        var snapshot = cooldowns.CaptureState();
        var restored = new CooldownSet<string>(StringComparer.Ordinal);
        restored.RestoreState(snapshot);
        var progressMid = restored.GetNormalizedProgress("dash");
        var fired2 = restored.Tick(2.0, expired);

        Assert.Multiple(() =>
        {
            Assert.That(fired1, Is.Zero);
            Assert.That(progressMid, Is.EqualTo(0.5).Within(1e-6));
            Assert.That(fired2, Is.EqualTo(1));
            Assert.That(expired, Is.EqualTo((string[])["dash"]));
            Assert.That(restored.IsReady("dash"), Is.True);
            Assert.That(restored.GetRemaining("ult"), Is.EqualTo(6.0).Within(1e-6));
        });
    }

    /// <summary>验证定时状态效果追踪器的叠加策略、周期性触发、过期移除与状态恢复。</summary>
    [Test]
    public void TimedEffectTracker_Should_StackTickPeriodicallyAndExpire()
    {
        var tracker = new TimedEffectTracker<string>(StringComparer.Ordinal);
        tracker.Apply("burn", durationSeconds: 3.0, TimedEffectStackPolicy.AddStackAndRefresh, stacks: 1, maxStacks: 3, intervalSeconds: 1.0);
        tracker.Apply("burn", durationSeconds: 3.0, TimedEffectStackPolicy.AddStackAndRefresh, stacks: 2, maxStacks: 3, intervalSeconds: 1.0);

        var tickStacks = new List<int>();
        var expired = new List<string>();
        tracker.Tick(1.5, onPeriodicTick: (_, s) => tickStacks.Add(s), onExpired: k => expired.Add(k));

        var snapshot = tracker.CaptureState();
        var restored = new TimedEffectTracker<string>(StringComparer.Ordinal);
        restored.RestoreState(snapshot);
        restored.Tick(1.5, onPeriodicTick: (_, s) => tickStacks.Add(s), onExpired: k => expired.Add(k));

        Assert.Multiple(() =>
        {
            Assert.That(tickStacks, Is.EqualTo((int[])[3, 3, 3]));
            Assert.That(expired, Is.EqualTo((string[])["burn"]));
            Assert.That(restored.HasEffect("burn"), Is.False);
        });
    }

    /// <summary>验证 RefreshDuration 保留原有层数、极小周期被拒绝、以及周期回调中移除或刷新效果安全无异常。</summary>
    [Test]
    public void TimedEffectTracker_Should_PreserveStacksOnRefreshRejectTinyIntervalAndHandleReentrantCallbacks()
    {
        var tracker = new TimedEffectTracker<string>(StringComparer.Ordinal);
        tracker.Apply("shield", durationSeconds: 2.0, TimedEffectStackPolicy.RefreshDuration, stacks: 1, maxStacks: 5);
        tracker.Apply("shield", durationSeconds: 4.0, TimedEffectStackPolicy.RefreshDuration, stacks: 3, maxStacks: 5);
        Assert.That(tracker.GetStacks("shield"), Is.EqualTo(1));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            tracker.Apply("tiny", durationSeconds: 1.0, intervalSeconds: 1e-12));

        tracker.Apply("dispel_self", durationSeconds: 3.0, intervalSeconds: 1.0);
        tracker.Apply("refresh_self", durationSeconds: 1.5, intervalSeconds: 1.0);

        var dispelledExpired = false;
        tracker.Tick(
            2.0,
            onPeriodicTick: (key, _) =>
            {
                if (string.Equals(key, "dispel_self", StringComparison.Ordinal))
                {
                    tracker.Remove("dispel_self");
                }
                else if (string.Equals(key, "refresh_self", StringComparison.Ordinal))
                {
                    tracker.Apply("refresh_self", durationSeconds: 5.0, TimedEffectStackPolicy.RefreshDuration);
                }
            },
            onExpired: key =>
            {
                if (string.Equals(key, "dispel_self", StringComparison.Ordinal))
                {
                    dispelledExpired = true;
                }
            });

        Assert.Multiple(() =>
        {
            Assert.That(tracker.HasEffect("dispel_self"), Is.False);
            Assert.That(dispelledExpired, Is.False);
            Assert.That(tracker.HasEffect("refresh_self"), Is.True);
            Assert.That(tracker.GetRemaining("refresh_self"), Is.EqualTo(5.0).Within(1e-6));
        });
    }

    /// <summary>验证行动时钟的确定性平局决胜、非破坏性前瞻预览与快照恢复。</summary>
    [Test]
    public void ActionClock_Should_ScheduleDeterministicallyAndPeekWithoutMutating()
    {
        var clock = new ActionClock<string>(actionThreshold: 100.0, StringComparer.Ordinal);
        clock.Register("fast", speed: 50.0);
        clock.Register("slow", speed: 25.0);
        clock.Register("tied", speed: 50.0);

        Span<string> preview = new string[4];
        var previewCount = clock.PeekTurnOrder(preview);
        var previewArray = preview.ToArray();
        var snapshot = clock.CaptureState();

        var actual = new List<string>(4);
        for (var i = 0; i < 4; i++)
        {
            Assert.That(clock.AdvanceToNextActor(out var actor, out _), Is.True);
            actual.Add(actor);
        }

        var restored = new ActionClock<string>(actionThreshold: 100.0, StringComparer.Ordinal);
        restored.RestoreState(snapshot);
        Assert.That(restored.AdvanceToNextActor(out var firstRestored, out var elapsed), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(previewCount, Is.EqualTo(4));
            Assert.That(previewArray, Is.EqualTo(actual));
            Assert.That(actual[0], Is.EqualTo("fast"));
            Assert.That(actual[1], Is.EqualTo("tied"));
            Assert.That(firstRestored, Is.EqualTo("fast"));
            Assert.That(elapsed, Is.EqualTo(2.0).Within(1e-9));
        });
    }
}
