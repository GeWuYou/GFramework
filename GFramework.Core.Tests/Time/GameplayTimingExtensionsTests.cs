// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Gameplay.Timing;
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

    /// <summary>验证行动时钟在极小时间差下保持严格可传递排序，不随内部存储顺序改变决胜结果。</summary>
    [Test]
    public void ActionClock_Should_UseStrictlyTransitiveOrdering_ForSubEpsilonTimeDifferences()
    {
        var stateA = new ActionClockActorState<string>("A", Speed: 100.0, Energy: 0.0, Order: 3);
        var stateB = new ActionClockActorState<string>("B", Speed: 100.0 / (1.0 + 8e-13), Energy: 0.0, Order: 2);
        var stateC = new ActionClockActorState<string>("C", Speed: 100.0 / (1.0 + 1.6e-12), Energy: 0.0, Order: 1);

        var clockForward = new ActionClock<string>(actionThreshold: 100.0, StringComparer.Ordinal);
        clockForward.RestoreState([stateA, stateB, stateC]);

        var clockPermuted = new ActionClock<string>(actionThreshold: 100.0, StringComparer.Ordinal);
        clockPermuted.RestoreState([stateA, stateC, stateB]);

        var clockReversed = new ActionClock<string>(actionThreshold: 100.0, StringComparer.Ordinal);
        clockReversed.RestoreState([stateC, stateB, stateA]);

        Assert.That(clockForward.AdvanceToNextActor(out var winnerForward, out _), Is.True);
        Assert.That(clockPermuted.AdvanceToNextActor(out var winnerPermuted, out _), Is.True);
        Assert.That(clockReversed.AdvanceToNextActor(out var winnerReversed, out _), Is.True);

        // 已达标平局（neededTime == 0）按更高能量优先，能量相同再按 Order 升序。
        var readyClock = new ActionClock<string>(actionThreshold: 100.0, StringComparer.Ordinal);
        readyClock.Register("low_energy_first", speed: 10.0, initialEnergy: 110.0);
        readyClock.Register("high_energy_later", speed: 10.0, initialEnergy: 150.0);
        readyClock.Register("same_energy_later", speed: 10.0, initialEnergy: 150.0);

        Assert.That(readyClock.AdvanceToNextActor(out var readyFirst, out var readyElapsed), Is.True);
        Assert.That(readyClock.AdvanceToNextActor(out var readySecond, out _), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(winnerForward, Is.EqualTo("A"));
            Assert.That(winnerPermuted, Is.EqualTo("A"));
            Assert.That(winnerReversed, Is.EqualTo("A"));
            Assert.That(readyElapsed, Is.Zero);
            Assert.That(readyFirst, Is.EqualTo("high_energy_later"));
            Assert.That(readySecond, Is.EqualTo("same_energy_later"));
        });
    }

    /// <summary>验证 ActionClock.RestoreState 对重复单位标识按确定性末项覆盖去重，且校验失败时不破坏原状态。</summary>
    [Test]
    public void ActionClock_RestoreState_Should_DeduplicateDuplicateActorIdsAndPreserveStateOnInvalidInput()
    {
        var clock = new ActionClock<string>(actionThreshold: 100.0, StringComparer.Ordinal);
        clock.Register("existing", speed: 25.0, initialEnergy: 10.0);

        Assert.Throws<ArgumentOutOfRangeException>(() => clock.RestoreState([
            new ActionClockActorState<string>("good", Speed: 50.0, Energy: 0.0, Order: 1),
            new ActionClockActorState<string>("bad", Speed: double.NaN, Energy: 0.0, Order: 2),
        ]));
        Assert.That(clock.ActorCount, Is.EqualTo(1));
        Assert.That(clock.GetEnergy("existing"), Is.EqualTo(10.0));

        clock.RestoreState([
            new ActionClockActorState<string>("hero", Speed: 20.0, Energy: 15.0, Order: 10),
            new ActionClockActorState<string>("hero", Speed: 50.0, Energy: 40.0, Order: 3),
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(clock.ActorCount, Is.EqualTo(1));
            Assert.That(clock.GetEnergy("hero"), Is.EqualTo(40.0));
            Assert.That(clock.Unregister("hero"), Is.True);
            Assert.That(clock.ActorCount, Is.Zero);
            Assert.That(clock.Unregister("hero"), Is.False);
        });
    }

    /// <summary>验证 TimedEffectTracker.RestoreState 对重复键按确定性末项覆盖去重且无残留孤立条目。</summary>
    [Test]
    public void TimedEffectTracker_RestoreState_Should_DeduplicateDuplicateKeysWithoutOrphans()
    {
        var tracker = new TimedEffectTracker<string>(StringComparer.Ordinal);
        tracker.Apply("existing", durationSeconds: 5.0);

        Assert.Throws<ArgumentException>(() => tracker.RestoreState([
            new TimedEffectSnapshot<string>("burn", Stacks: 1, MaxStacks: 3, RemainingSeconds: 4.0, IntervalSeconds: 1.0, IntervalAccumulatorSeconds: 0.0),
            new TimedEffectSnapshot<string>(null!, Stacks: 1, MaxStacks: 3, RemainingSeconds: 4.0, IntervalSeconds: 1.0, IntervalAccumulatorSeconds: 0.0),
        ]));
        Assert.That(tracker.HasEffect("existing"), Is.True);

        tracker.RestoreState([
            new TimedEffectSnapshot<string>("burn", Stacks: 1, MaxStacks: 3, RemainingSeconds: 2.0, IntervalSeconds: 1.0, IntervalAccumulatorSeconds: 0.2),
            new TimedEffectSnapshot<string>("burn", Stacks: 3, MaxStacks: 5, RemainingSeconds: 6.0, IntervalSeconds: 1.0, IntervalAccumulatorSeconds: 0.5),
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(tracker.ActiveCount, Is.EqualTo(1));
            Assert.That(tracker.GetStacks("burn"), Is.EqualTo(3));
            Assert.That(tracker.GetRemaining("burn"), Is.EqualTo(6.0).Within(1e-9));
            Assert.That(tracker.Remove("burn"), Is.True);
            Assert.That(tracker.ActiveCount, Is.Zero);
            Assert.That(tracker.HasEffect("burn"), Is.False);
        });
    }
}
