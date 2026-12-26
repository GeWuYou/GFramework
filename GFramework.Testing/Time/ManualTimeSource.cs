// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Abstractions.Time;

namespace GFramework.Testing.Time;

/// <summary>
///     Deterministic, manually controlled clock that acts simultaneously as a BCL <see cref="TimeProvider" />,
///     a coroutine <see cref="ITimeSource" />, and a framework <see cref="ITimeProvider" />.
/// </summary>
/// <remarks>
///     Time never advances on its own unless <see cref="AutoStepDelta" /> is configured and <see cref="Update" /> is
///     called. Timers created through <see cref="CreateTimer" /> (including <c>Task.Delay(TimeSpan, TimeProvider)</c>)
///     fire deterministically in chronological order when <see cref="Advance(double)" />,
///     <see cref="Advance(TimeSpan)" />, or <see cref="StepFrames(int, double)" /> moves the clock past their due time.
/// </remarks>
public sealed class ManualTimeSource : TimeProvider, ITimeSource, ITimeProvider
{
    /// <summary>
    ///     Default deterministic UTC starting timestamp (<c>2026-01-01T00:00:00Z</c>).
    /// </summary>
    public static readonly DateTimeOffset DefaultStartUtc = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

#if NET9_0_OR_GREATER
    private readonly System.Threading.Lock _syncRoot = new();
#else
    private readonly object _syncRoot = new();
#endif
    private readonly TimeZoneInfo _localTimeZone;
    private readonly List<ManualTimer> _timers = [];
    private DateTimeOffset _startUtc;
    private long _elapsedTicks;
    private double _fractionalTicks;
    private double _currentTime;
    private double _deltaTime;
    private int _frameCount;
    private double? _autoStepDelta;

    /// <summary>
    ///     Initializes a deterministic manual time source.
    /// </summary>
    /// <param name="startUtc">
    ///     Initial UTC timestamp; defaults to <see cref="DefaultStartUtc" /> when <see langword="null" />.
    /// </param>
    /// <param name="localTimeZone">
    ///     Local time zone exposed via <see cref="LocalTimeZone" />; defaults to <see cref="TimeZoneInfo.Utc" />.
    /// </param>
    /// <param name="autoStepDelta">
    ///     Optional fixed delta (in seconds) applied whenever <see cref="Update" /> is invoked.
    ///     When <see langword="null" />, <see cref="Update" /> is a no-op and callers drive time explicitly via
    ///     <see cref="Advance(double)" /> or <see cref="StepFrames(int, double)" />.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="autoStepDelta" /> is negative, <see cref="double.NaN" />, or infinite.
    /// </exception>
    public ManualTimeSource(
        DateTimeOffset? startUtc = null,
        TimeZoneInfo? localTimeZone = null,
        double? autoStepDelta = null)
    {
        if (autoStepDelta.HasValue)
        {
            ValidateNonNegativeSeconds(autoStepDelta.Value, nameof(autoStepDelta));
        }

        _startUtc = (startUtc ?? DefaultStartUtc).ToUniversalTime();
        _localTimeZone = localTimeZone ?? TimeZoneInfo.Utc;
        _autoStepDelta = autoStepDelta;
    }

    /// <inheritdoc />
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <inheritdoc />
    public override TimeZoneInfo LocalTimeZone => _localTimeZone;

    /// <inheritdoc />
    public double CurrentTime
    {
        get
        {
            lock (_syncRoot)
            {
                return _currentTime;
            }
        }
    }

    /// <inheritdoc />
    public double DeltaTime
    {
        get
        {
            lock (_syncRoot)
            {
                return _deltaTime;
            }
        }
    }

    /// <summary>
    ///     Gets the total number of manual steps applied since construction or the last <see cref="Reset" />.
    /// </summary>
    public int FrameCount
    {
        get
        {
            lock (_syncRoot)
            {
                return _frameCount;
            }
        }
    }

    /// <summary>
    ///     Gets or sets an optional fixed delta in seconds applied when <see cref="Update" /> is invoked.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     The assigned value is negative, <see cref="double.NaN" />, or infinite.
    /// </exception>
    public double? AutoStepDelta
    {
        get
        {
            lock (_syncRoot)
            {
                return _autoStepDelta;
            }
        }
        set
        {
            if (value.HasValue)
            {
                ValidateNonNegativeSeconds(value.Value, nameof(value));
            }

            lock (_syncRoot)
            {
                _autoStepDelta = value;
            }
        }
    }

    /// <inheritdoc />
    public DateTime UtcNow => GetUtcNow().UtcDateTime;

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow()
    {
        lock (_syncRoot)
        {
            return _startUtc + TimeSpan.FromTicks(_elapsedTicks);
        }
    }

    /// <inheritdoc />
    public override long GetTimestamp()
    {
        lock (_syncRoot)
        {
            return _elapsedTicks;
        }
    }

    /// <inheritdoc />
    public void Update()
    {
        double? step;
        lock (_syncRoot)
        {
            step = _autoStepDelta;
        }

        if (step.HasValue)
        {
            Advance(step.Value);
        }
    }

    /// <summary>
    ///     Advances the clock by <paramref name="seconds" />, updating <see cref="DeltaTime" />,
    ///     <see cref="CurrentTime" />, <see cref="FrameCount" />, and firing any due timers.
    /// </summary>
    /// <param name="seconds">Non-negative finite duration in seconds.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="seconds" /> is negative, <see cref="double.NaN" />, or infinite.
    /// </exception>
    /// <remarks>
    ///     Sub-tick fractional remainders are carried across calls so repeated fractional steps (for example
    ///     three steps of <c>1.0 / 3.0</c> seconds) keep <see cref="CurrentTime" />, <see cref="GetTimestamp" />,
    ///     <see cref="GetUtcNow" />, and scheduled timers strictly synchronized without cumulative tick loss.
    /// </remarks>
    public void Advance(double seconds)
    {
        ValidateNonNegativeSeconds(seconds, nameof(seconds));

        long targetTicks;
        lock (_syncRoot)
        {
            var exactDeltaTicks = (seconds * TimeSpan.TicksPerSecond) + _fractionalTicks;
            var wholeTicks = exactDeltaTicks <= 0
                ? 0L
                : checked((long)Math.Round(exactDeltaTicks, MidpointRounding.AwayFromZero));
            targetTicks = checked(_elapsedTicks + wholeTicks);
            var nextFractionalTicks = exactDeltaTicks - wholeTicks;

            _elapsedTicks = targetTicks;
            _fractionalTicks = nextFractionalTicks;
            _deltaTime = seconds;
            _currentTime = (_elapsedTicks + _fractionalTicks) / TimeSpan.TicksPerSecond;
            _frameCount++;
        }

        FireDueTimers(targetTicks);
    }

    /// <summary>
    ///     Advances the clock by <paramref name="duration" />, updating <see cref="DeltaTime" />,
    ///     <see cref="CurrentTime" />, <see cref="FrameCount" />, and firing any due timers.
    /// </summary>
    /// <param name="duration">Non-negative duration.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="duration" /> is negative.</exception>
    public void Advance(TimeSpan duration)
    {
        if (duration < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), duration, "Duration cannot be negative.");
        }

        long targetTicks;
        lock (_syncRoot)
        {
            targetTicks = checked(_elapsedTicks + duration.Ticks);
            _elapsedTicks = targetTicks;
            _deltaTime = duration.TotalSeconds;
            _currentTime = (_elapsedTicks + _fractionalTicks) / TimeSpan.TicksPerSecond;
            _frameCount++;
        }

        FireDueTimers(targetTicks);
    }

    /// <summary>
    ///     Advances the clock by <paramref name="count" /> consecutive frames of duration <paramref name="dt" /> seconds.
    /// </summary>
    /// <param name="count">Non-negative number of frames to step.</param>
    /// <param name="dt">Non-negative finite duration per frame in seconds.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="count" /> is negative, or <paramref name="dt" /> is negative, <see cref="double.NaN" />,
    ///     or infinite.
    /// </exception>
    public void StepFrames(int count, double dt)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ValidateNonNegativeSeconds(dt, nameof(dt));

        for (var i = 0; i < count; i++)
        {
            Advance(dt);
        }
    }

    /// <summary>
    ///     Advances the clock by <paramref name="count" /> frames of duration <paramref name="dt" /> seconds, invoking
    ///     <paramref name="onFrame" /> after each frame advance with the zero-based frame index.
    /// </summary>
    /// <param name="count">Non-negative number of frames to step.</param>
    /// <param name="dt">Non-negative finite duration per frame in seconds.</param>
    /// <param name="onFrame">Callback invoked after each frame step.</param>
    /// <exception cref="ArgumentNullException"><paramref name="onFrame" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="count" /> is negative, or <paramref name="dt" /> is negative, <see cref="double.NaN" />,
    ///     or infinite.
    /// </exception>
    public void StepFrames(int count, double dt, Action<int> onFrame)
    {
        ArgumentNullException.ThrowIfNull(onFrame);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ValidateNonNegativeSeconds(dt, nameof(dt));

        for (var i = 0; i < count; i++)
        {
            Advance(dt);
            onFrame(i);
        }
    }

    /// <summary>
    ///     Resets elapsed time, frame count, and active timers back to zero, disposing all previously created timer handles.
    /// </summary>
    /// <param name="startUtc">Optional replacement UTC start timestamp; preserves the existing start when <see langword="null" />.</param>
    /// <remarks>
    ///     Existing timer handles created before the reset are marked disposed so subsequent <see cref="ITimer.Change" />
    ///     calls return <see langword="false" /> and <see cref="IDisposable.Dispose" /> / <see cref="IAsyncDisposable.DisposeAsync" />
    ///     remain idempotent.
    /// </remarks>
    public void Reset(DateTimeOffset? startUtc = null)
    {
        lock (_syncRoot)
        {
            if (startUtc.HasValue)
            {
                _startUtc = startUtc.Value.ToUniversalTime();
            }

            _elapsedTicks = 0;
            _fractionalTicks = 0;
            _currentTime = 0;
            _deltaTime = 0;
            _frameCount = 0;

            for (var i = 0; i < _timers.Count; i++)
            {
                _timers[i].MarkDisposedLocked();
            }

            _timers.Clear();
        }
    }

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        ArgumentNullException.ThrowIfNull(callback);
        ValidateTimerInterval(dueTime, nameof(dueTime));
        ValidateTimerInterval(period, nameof(period));

        var timer = new ManualTimer(this, callback, state);
        bool fireImmediately;
        lock (_syncRoot)
        {
            _timers.Add(timer);
            fireImmediately = timer.ScheduleLocked(_elapsedTicks, dueTime, period);
        }

        if (fireImmediately)
        {
            callback(state);
        }

        return timer;
    }

    private void FireDueTimers(long targetTicks)
    {
        while (true)
        {
            ManualTimer? nextTimer;
            lock (_syncRoot)
            {
                nextTimer = FindEarliestDueTimerLocked(targetTicks);
                if (nextTimer is null)
                {
                    return;
                }

                nextTimer.ConsumeDueTickLocked();
            }

            nextTimer.InvokeCallback();
        }
    }

    private ManualTimer? FindEarliestDueTimerLocked(long targetTicks)
    {
        ManualTimer? earliest = null;
        for (var i = 0; i < _timers.Count; i++)
        {
            var candidate = _timers[i];
            if (!candidate.IsDue(targetTicks))
            {
                continue;
            }

            if (earliest is null || candidate.NextDueTicks < earliest.NextDueTicks)
            {
                earliest = candidate;
            }
        }

        return earliest;
    }

    private bool ChangeTimer(ManualTimer timer, TimeSpan dueTime, TimeSpan period)
    {
        ValidateTimerInterval(dueTime, nameof(dueTime));
        ValidateTimerInterval(period, nameof(period));

        bool fireImmediately;
        lock (_syncRoot)
        {
            if (timer.IsDisposed)
            {
                return false;
            }

            fireImmediately = timer.ScheduleLocked(_elapsedTicks, dueTime, period);
        }

        if (fireImmediately)
        {
            timer.InvokeCallback();
        }

        return true;
    }

    private void RemoveTimer(ManualTimer timer)
    {
        lock (_syncRoot)
        {
            timer.MarkDisposedLocked();
            _timers.Remove(timer);
        }
    }

    private static void ValidateNonNegativeSeconds(double seconds, string paramName)
    {
        if (!double.IsFinite(seconds) || seconds < 0)
        {
            throw new ArgumentOutOfRangeException(paramName, seconds, "Seconds must be a finite non-negative number.");
        }
    }

    private static void ValidateTimerInterval(TimeSpan interval, string paramName)
    {
        if (interval != Timeout.InfiniteTimeSpan && interval < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                interval,
                "Timer interval must be non-negative or Timeout.InfiniteTimeSpan.");
        }
    }

    /// <summary>
    ///     Deterministic timer backed by <see cref="ManualTimeSource" />.
    /// </summary>
    private sealed class ManualTimer(ManualTimeSource owner, TimerCallback callback, object? state) : ITimer
    {
        private long _nextDueTicks = long.MaxValue;
        private long _periodTicks;
        private bool _disposed;

        /// <summary>
        ///     Gets a value indicating whether the timer has been disposed.
        /// </summary>
        internal bool IsDisposed => _disposed;

        /// <summary>
        ///     Gets the next scheduled due timestamp in ticks, or <see cref="long.MaxValue" /> when disabled.
        /// </summary>
        internal long NextDueTicks => _nextDueTicks;

        /// <summary>
        ///     Determines whether this timer is active and due at or before <paramref name="currentTicks" />.
        /// </summary>
        /// <param name="currentTicks">Current clock ticks.</param>
        /// <returns><see langword="true" /> when the timer should fire; otherwise <see langword="false" />.</returns>
        internal bool IsDue(long currentTicks) => !_disposed && _nextDueTicks <= currentTicks;

        /// <summary>
        ///     Updates the timer schedule while holding the owner's synchronization lock.
        /// </summary>
        /// <param name="nowTicks">Current owner ticks.</param>
        /// <param name="dueTime">Requested due time.</param>
        /// <param name="period">Requested repeat interval.</param>
        /// <returns><see langword="true" /> if the callback should be invoked immediately outside the lock.</returns>
        internal bool ScheduleLocked(long nowTicks, TimeSpan dueTime, TimeSpan period)
        {
            _periodTicks = period == Timeout.InfiniteTimeSpan || period == TimeSpan.Zero ? 0 : period.Ticks;

            if (dueTime == Timeout.InfiniteTimeSpan)
            {
                _nextDueTicks = long.MaxValue;
                return false;
            }

            if (dueTime == TimeSpan.Zero)
            {
                _nextDueTicks = _periodTicks > 0 ? checked(nowTicks + _periodTicks) : long.MaxValue;
                return true;
            }

            _nextDueTicks = checked(nowTicks + dueTime.Ticks);
            return false;
        }

        /// <summary>
        ///     Advances or disables the next due tick before invoking the callback outside the lock.
        /// </summary>
        internal void ConsumeDueTickLocked()
        {
            _nextDueTicks = _periodTicks > 0
                ? checked(_nextDueTicks + _periodTicks)
                : long.MaxValue;
        }

        /// <summary>
        ///     Marks the timer as disposed while holding the owner's synchronization lock.
        /// </summary>
        internal void MarkDisposedLocked()
        {
            _disposed = true;
            _nextDueTicks = long.MaxValue;
            _periodTicks = 0;
        }

        /// <summary>
        ///     Invokes the registered timer callback outside the owner's lock.
        /// </summary>
        internal void InvokeCallback() => callback(state);

        /// <inheritdoc />
        public bool Change(TimeSpan dueTime, TimeSpan period) => owner.ChangeTimer(this, dueTime, period);

        /// <inheritdoc />
        public void Dispose() => owner.RemoveTimer(this);

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            owner.RemoveTimer(this);
            return ValueTask.CompletedTask;
        }
    }
}
