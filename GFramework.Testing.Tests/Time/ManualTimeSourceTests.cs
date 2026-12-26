// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Time;
using GFramework.Testing.Time;
using NUnit.Framework;

namespace GFramework.Testing.Tests.Time;

/// <summary>
///     Unit tests verifying <see cref="ManualTimeSource" /> deterministic time stepping, timers, and BCL integration.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ManualTimeSourceTests
{
    /// <summary>
    ///     Verifies default construction starts at <see cref="ManualTimeSource.DefaultStartUtc" /> with zero elapsed time.
    /// </summary>
    [Test]
    public void InitialState_Should_UseDeterministicStartAndZeroElapsed()
    {
        var clock = new ManualTimeSource();

        Assert.Multiple(() =>
        {
            Assert.That(clock.CurrentTime, Is.Zero);
            Assert.That(clock.DeltaTime, Is.Zero);
            Assert.That(clock.FrameCount, Is.Zero);
            Assert.That(clock.GetUtcNow(), Is.EqualTo(ManualTimeSource.DefaultStartUtc));
            Assert.That(clock.UtcNow, Is.EqualTo(ManualTimeSource.DefaultStartUtc.UtcDateTime));
            Assert.That(clock.GetTimestamp(), Is.Zero);
            Assert.That(clock.TimestampFrequency, Is.EqualTo(TimeSpan.TicksPerSecond));
            Assert.That(clock.LocalTimeZone, Is.EqualTo(TimeZoneInfo.Utc));
        });
    }

    /// <summary>
    ///     Verifies advancing by seconds and <see cref="TimeSpan" /> updates all time projections consistently.
    /// </summary>
    [Test]
    public void AdvanceSecondsAndTimeSpan_Should_UpdateTimeDeltaUtcAndTimestamps()
    {
        var start = new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);
        var clock = new ManualTimeSource(start);
        var startTimestamp = clock.GetTimestamp();

        clock.Advance(1.5);
        Assert.Multiple(() =>
        {
            Assert.That(clock.CurrentTime, Is.EqualTo(1.5).Within(1e-9));
            Assert.That(clock.DeltaTime, Is.EqualTo(1.5).Within(1e-9));
            Assert.That(clock.FrameCount, Is.EqualTo(1));
            Assert.That(clock.GetUtcNow(), Is.EqualTo(start.AddSeconds(1.5)));
            Assert.That(clock.GetElapsedTime(startTimestamp), Is.EqualTo(TimeSpan.FromMilliseconds(1500)));
        });

        clock.Advance(TimeSpan.FromMilliseconds(250));
        Assert.Multiple(() =>
        {
            Assert.That(clock.CurrentTime, Is.EqualTo(1.75).Within(1e-9));
            Assert.That(clock.DeltaTime, Is.EqualTo(0.25).Within(1e-9));
            Assert.That(clock.FrameCount, Is.EqualTo(2));
            Assert.That(clock.GetUtcNow(), Is.EqualTo(start.AddMilliseconds(1750)));
        });
    }

    /// <summary>
    ///     Verifies <see cref="ManualTimeSource.StepFrames(int, double)" /> and its callback overload step deterministically.
    /// </summary>
    [Test]
    public void StepFrames_Should_AdvanceEachFrameAndInvokeCallback()
    {
        var clock = new ManualTimeSource();
        var observedIndices = new List<int>();

        clock.StepFrames(3, 0.5);
        Assert.Multiple(() =>
        {
            Assert.That(clock.FrameCount, Is.EqualTo(3));
            Assert.That(clock.CurrentTime, Is.EqualTo(1.5).Within(1e-9));
            Assert.That(clock.DeltaTime, Is.EqualTo(0.5).Within(1e-9));
        });

        clock.StepFrames(2, 0.25, index => observedIndices.Add(index));
        Assert.Multiple(() =>
        {
            Assert.That(observedIndices, Is.EqualTo((int[])[0, 1]));
            Assert.That(clock.FrameCount, Is.EqualTo(5));
            Assert.That(clock.CurrentTime, Is.EqualTo(2.0).Within(1e-9));
            Assert.That(clock.DeltaTime, Is.EqualTo(0.25).Within(1e-9));
        });
    }

    /// <summary>
    ///     Verifies <see cref="ManualTimeSource.Update" /> is a no-op by default and steps automatically when
    ///     <see cref="ManualTimeSource.AutoStepDelta" /> is set.
    /// </summary>
    [Test]
    public void Update_Should_BeNoOpByDefaultAndAdvanceWhenAutoStepConfigured()
    {
        var clock = new ManualTimeSource();
        clock.Advance(0.2);
        clock.Update();

        Assert.Multiple(() =>
        {
            Assert.That(clock.CurrentTime, Is.EqualTo(0.2).Within(1e-9));
            Assert.That(clock.FrameCount, Is.EqualTo(1));
        });

        clock.AutoStepDelta = 0.1;
        clock.Update();
        clock.Update();

        Assert.Multiple(() =>
        {
            Assert.That(clock.CurrentTime, Is.EqualTo(0.4).Within(1e-9));
            Assert.That(clock.DeltaTime, Is.EqualTo(0.1).Within(1e-9));
            Assert.That(clock.FrameCount, Is.EqualTo(3));
        });
    }

    /// <summary>
    ///     Verifies timers created via <see cref="ManualTimeSource.CreateTimer" /> fire in chronological order, support
    ///     rescheduling via <see cref="ITimer.Change" />, and stop firing when disposed.
    /// </summary>
    [Test]
    public void CreateTimer_Should_FireOneShotAndPeriodicTimersDeterministically()
    {
        var clock = new ManualTimeSource();
        var log = new List<string>();

        using var immediateTimer = clock.CreateTimer(_ => log.Add("immediate"), state: null, TimeSpan.Zero, Timeout.InfiniteTimeSpan);
        using var oneShot = clock.CreateTimer(_ => log.Add("oneshot"), state: null, TimeSpan.FromSeconds(1.5), Timeout.InfiniteTimeSpan);
        using var periodic = clock.CreateTimer(_ => log.Add("periodic"), state: null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));

        Assert.That(log, Is.EqualTo((string[])["immediate"]));

        clock.Advance(TimeSpan.FromSeconds(2.2));
        Assert.That(log, Is.EqualTo((string[])["immediate", "periodic", "oneshot", "periodic"]));

        Assert.That(periodic.Change(TimeSpan.FromSeconds(0.5), Timeout.InfiniteTimeSpan), Is.True);
        clock.Advance(TimeSpan.FromSeconds(0.5));
        Assert.That(log, Is.EqualTo((string[])["immediate", "periodic", "oneshot", "periodic", "periodic"]));

        periodic.Dispose();
        Assert.That(periodic.Change(TimeSpan.FromSeconds(0.1), Timeout.InfiniteTimeSpan), Is.False);
        clock.Advance(TimeSpan.FromSeconds(5));
        Assert.That(log, Has.Count.EqualTo(5));
    }

    /// <summary>
    ///     Verifies BCL <see cref="Task.Delay(TimeSpan, TimeProvider)" /> completes deterministically when the clock advances.
    /// </summary>
    [Test]
    public async Task TaskDelayWithTimeProvider_Should_CompleteDeterministicallyOnAdvance()
    {
        var clock = new ManualTimeSource();
        var delayTask = Task.Delay(TimeSpan.FromSeconds(3), clock);

        clock.Advance(2.9);
        Assert.That(delayTask.IsCompleted, Is.False);

        clock.Advance(0.1);
        await delayTask.ConfigureAwait(false);
        Assert.That(delayTask.IsCompletedSuccessfully, Is.True);
    }

    /// <summary>
    ///     Verifies <see cref="ManualTimeSource.Reset" /> clears elapsed state, frame count, and active timers.
    /// </summary>
    [Test]
    public void Reset_Should_ClearElapsedTimeFrameCountAndPendingTimers()
    {
        var clock = new ManualTimeSource();
        var fired = 0;
        using var timer = clock.CreateTimer(_ => fired++, state: null, TimeSpan.FromSeconds(1), Timeout.InfiniteTimeSpan);

        clock.StepFrames(4, 0.2);
        var newStart = new DateTimeOffset(2027, 2, 3, 4, 5, 6, TimeSpan.Zero);
        clock.Reset(newStart);

        clock.Advance(2.0);
        Assert.Multiple(() =>
        {
            Assert.That(fired, Is.Zero);
            Assert.That(clock.FrameCount, Is.EqualTo(1));
            Assert.That(clock.CurrentTime, Is.EqualTo(2.0).Within(1e-9));
            Assert.That(clock.GetUtcNow(), Is.EqualTo(newStart.AddSeconds(2)));
        });
    }

    /// <summary>
    ///     Verifies <see cref="ManualTimeSource.Reset" /> marks all previously created timer handles as disposed
    ///     so subsequent <see cref="ITimer.Change" /> calls return <see langword="false" /> and disposal stays idempotent.
    /// </summary>
    [Test]
    public async Task Reset_Should_MarkClearedTimerHandlesDisposed()
    {
        var clock = new ManualTimeSource();
        var fired = 0;
        var timer = clock.CreateTimer(_ => fired++, state: null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));

        clock.Reset();

        var delayedChange = timer.Change(TimeSpan.FromMilliseconds(100), Timeout.InfiniteTimeSpan);
        var immediateChange = timer.Change(TimeSpan.Zero, Timeout.InfiniteTimeSpan);

        // Disposal must remain idempotent after Reset already invalidated the handle.
        timer.Dispose();
        await timer.DisposeAsync().ConfigureAwait(false);

        clock.Advance(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(delayedChange, Is.False);
            Assert.That(immediateChange, Is.False);
            Assert.That(fired, Is.Zero);
        });
    }

    /// <summary>
    ///     Verifies repeated fractional <see cref="ManualTimeSource.Advance(double)" /> calls preserve sub-tick remainders
    ///     so <c>3 x (1.0 / 3.0)</c> advances by exactly <see cref="TimeSpan.TicksPerSecond" /> ticks and fires a 1-second timer.
    /// </summary>
    [Test]
    public void Advance_RepeatedFractionalSteps_Should_FireOneSecondTimerAndStaySynchronized()
    {
        var start = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var clock = new ManualTimeSource(start);
        var oneSecondFired = 0;
        using var oneSecondTimer = clock.CreateTimer(
            _ => oneSecondFired++,
            state: null,
            TimeSpan.FromSeconds(1),
            Timeout.InfiniteTimeSpan);

        clock.StepFrames(3, 1.0 / 3.0);

        Assert.Multiple(() =>
        {
            Assert.That(clock.CurrentTime, Is.EqualTo(1.0).Within(1e-12));
            Assert.That(clock.GetTimestamp(), Is.EqualTo(TimeSpan.TicksPerSecond));
            Assert.That(clock.GetUtcNow(), Is.EqualTo(start.AddSeconds(1)));
            Assert.That(oneSecondFired, Is.EqualTo(1));
        });

        // Also verify higher-frequency fractional frames (60 FPS) after Reset clears fractional carry cleanly.
        clock.Reset(start);
        var sixtyFpsFired = 0;
        using var sixtyFpsTimer = clock.CreateTimer(
            _ => sixtyFpsFired++,
            state: null,
            TimeSpan.FromSeconds(1),
            Timeout.InfiniteTimeSpan);

        clock.StepFrames(60, 1.0 / 60.0);

        Assert.Multiple(() =>
        {
            Assert.That(clock.CurrentTime, Is.EqualTo(1.0).Within(1e-12));
            Assert.That(clock.GetTimestamp(), Is.EqualTo(TimeSpan.TicksPerSecond));
            Assert.That(clock.GetUtcNow(), Is.EqualTo(start.AddSeconds(1)));
            Assert.That(sixtyFpsFired, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     Verifies <see cref="TimeProviderTimeSource" /> consumes <see cref="ManualTimeSource" /> seamlessly.
    /// </summary>
    [Test]
    public void TimeProviderTimeSourceAdapter_Should_ObserveManualAdvance()
    {
        var clock = new ManualTimeSource();
        var adapter = new TimeProviderTimeSource(clock);

        adapter.Update();
        Assert.That(adapter.DeltaTime, Is.Zero);

        clock.Advance(0.5);
        adapter.Update();

        Assert.Multiple(() =>
        {
            Assert.That(adapter.DeltaTime, Is.EqualTo(0.5).Within(1e-9));
            Assert.That(adapter.CurrentTime, Is.EqualTo(0.5).Within(1e-9));
        });
    }

    /// <summary>
    ///     Verifies invalid negative, NaN, or infinite arguments are rejected.
    /// </summary>
    [Test]
    public void InvalidArguments_Should_ThrowArgumentOutOfRangeException()
    {
        var clock = new ManualTimeSource();

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new ManualTimeSource(autoStepDelta: -0.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.AutoStepDelta = double.NaN);
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-1.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(double.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(TimeSpan.FromMilliseconds(-1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.StepFrames(-1, 0.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.StepFrames(1, -0.1));
            Assert.Throws<ArgumentNullException>(() => clock.StepFrames(1, 0.1, null!));
            Assert.Throws<ArgumentNullException>(() => clock.CreateTimer(null!, state: null, TimeSpan.Zero, Timeout.InfiniteTimeSpan));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                clock.CreateTimer(_ => { }, state: null, TimeSpan.FromMilliseconds(-5), Timeout.InfiniteTimeSpan));
        });
    }
}
