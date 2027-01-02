// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Networking.Reliability;

/// <summary>
///     实现指数退避、可注入确定性抖动、最大重试上限与稳定在线冷却重置的自动重连策略状态机。
/// </summary>
/// <remarks>
///     本类型仅负责退避与重试预算决策，不直接操作套接字或自动发起网络调用；建议与
///     <see cref="Transport.PeerReconnectCoordinator" /> 组合使用以协调底层建连与快照恢复阶段。
/// </remarks>
public sealed class AutoReconnectPolicy
{
    private readonly AutoReconnectPolicyOptions _options;
    private readonly Func<double> _jitterProvider;
    private readonly TimeProvider _timeProvider;

    private bool _trackingStableConnection;
    private long _lastStableTimestamp;
    private TimeSpan _stableConnectedElapsed;

    /// <summary>
    ///     使用指定配置、可选确定性抖动源与可选时钟提供器创建自动重连策略实例。
    /// </summary>
    /// <param name="options">可选退避与重试配置；为 <see langword="null" /> 时使用默认配置。</param>
    /// <param name="jitterProvider">
    ///     可选的 <c>[0.0, 1.0]</c> 抖动采样委托（0.5 表示无偏移，0.0 表示向负方向最大抖动，1.0 表示向正方向最大抖动）；
    ///     为 <see langword="null" /> 时默认使用 <see cref="Random.Shared" />。
    /// </param>
    /// <param name="timeProvider">可选时钟提供器；为 <see langword="null" /> 时使用 <see cref="TimeProvider.System" />。</param>
    public AutoReconnectPolicy(
        AutoReconnectPolicyOptions? options = null,
        Func<double>? jitterProvider = null,
        TimeProvider? timeProvider = null)
    {
        var resolved = options ?? new AutoReconnectPolicyOptions();
        AutoReconnectPolicyOptions.Validate(resolved);

        _options = resolved;
        _jitterProvider = jitterProvider ?? (static () => Random.Shared.NextDouble());
        _timeProvider = timeProvider ?? TimeProvider.System;
        _lastStableTimestamp = _timeProvider.GetTimestamp();
    }

    /// <summary>
    ///     获取当前自动重连状态。
    /// </summary>
    public AutoReconnectState State { get; private set; } = AutoReconnectState.Idle;

    /// <summary>
    ///     获取当前周期内已调度的累计重试次数。
    /// </summary>
    public int AttemptCount
    {
        get; private set;
    }

    /// <summary>
    ///     获取当前周期内剩余允许的重试次数。
    /// </summary>
    public int RemainingAttempts => Math.Max(0, _options.MaxAttempts - AttemptCount);

    /// <summary>
    ///     获取最近一次调度生成的退避延迟；尚未调度或已重置时为 <see langword="null" />。
    /// </summary>
    public TimeSpan? CurrentDelay
    {
        get; private set;
    }

    /// <summary>
    ///     获取当前退避窗口剩余等待时长；非 <see cref="AutoReconnectState.WaitingBackoff" /> 状态时为 <see cref="TimeSpan.Zero" />。
    /// </summary>
    public TimeSpan RemainingBackoff
    {
        get; private set;
    }

    /// <summary>
    ///     按当前状态与可选断连原因调度下一次自动重连。
    /// </summary>
    /// <param name="reason">可选的断连原因；若提供且 <see cref="PeerDisconnectReasonExtensions.IsRecoverable" /> 返回 <see langword="false" /> 则立即停止自动重连。</param>
    /// <returns>包含是否继续重试、尝试编号、本次退避时长与新状态的裁决。</returns>
    public AutoReconnectDecision ScheduleNextAttempt(PeerDisconnectReason? reason = null)
    {
        _trackingStableConnection = false;
        _stableConnectedElapsed = TimeSpan.Zero;

        if (State == AutoReconnectState.Stopped)
        {
            return new AutoReconnectDecision(ShouldRetry: false, AttemptCount, TimeSpan.Zero, State);
        }

        if (reason.HasValue && !reason.Value.IsRecoverable())
        {
            State = AutoReconnectState.Stopped;
            RemainingBackoff = TimeSpan.Zero;
            return new AutoReconnectDecision(ShouldRetry: false, AttemptCount, TimeSpan.Zero, State);
        }

        if (AttemptCount >= _options.MaxAttempts)
        {
            State = AutoReconnectState.Exhausted;
            RemainingBackoff = TimeSpan.Zero;
            return new AutoReconnectDecision(ShouldRetry: false, AttemptCount, TimeSpan.Zero, State);
        }

        AttemptCount++;
        var delay = ComputeBackoffDelay(AttemptCount);
        CurrentDelay = delay;
        RemainingBackoff = delay;
        State = delay == TimeSpan.Zero ? AutoReconnectState.Attempting : AutoReconnectState.WaitingBackoff;
        return new AutoReconnectDecision(ShouldRetry: true, AttemptCount, delay, State);
    }

    /// <summary>
    ///     推进退避倒计时；仅在本次调用恰好将状态从 <see cref="AutoReconnectState.WaitingBackoff" /> 推进至
    ///     <see cref="AutoReconnectState.Attempting" /> 时返回 <see langword="true" />。
    /// </summary>
    /// <param name="delta">自上次轮询以来经过的非负时间增量。</param>
    /// <returns>退避刚到期并允许发起重连时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="delta" /> 小于 <see cref="TimeSpan.Zero" /> 时抛出。</exception>
    public bool Advance(TimeSpan delta)
    {
        if (delta < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(delta), delta, "Delta must be non-negative.");
        }

        if (State != AutoReconnectState.WaitingBackoff)
        {
            return false;
        }

        if (delta >= RemainingBackoff)
        {
            RemainingBackoff = TimeSpan.Zero;
            State = AutoReconnectState.Attempting;
            return true;
        }

        RemainingBackoff -= delta;
        return false;
    }

    /// <summary>
    ///     以秒数推进退避倒计时；仅在本次调用恰好将状态从 <see cref="AutoReconnectState.WaitingBackoff" /> 推进至
    ///     <see cref="AutoReconnectState.Attempting" /> 时返回 <see langword="true" />。
    /// </summary>
    /// <param name="deltaSeconds">自上次轮询以来经过的有限非负秒数。</param>
    /// <returns>退避刚到期并允许发起重连时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="deltaSeconds" /> 为负数或非有限值时抛出。</exception>
    public bool Advance(double deltaSeconds)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(deltaSeconds),
                deltaSeconds,
                "Delta seconds must be finite and non-negative.");
        }

        var maxSeconds = TimeSpan.MaxValue.TotalSeconds;
        var delta = deltaSeconds >= maxSeconds
            ? TimeSpan.MaxValue
            : TimeSpan.FromSeconds(deltaSeconds);
        return Advance(delta);
    }

    /// <summary>
    ///     通知策略底层连接已恢复；若配置的稳定重置时长为 0 则立即清零重试计数，否则开始稳定在线冷却计时。
    /// </summary>
    public void NotifyConnected()
    {
        _lastStableTimestamp = _timeProvider.GetTimestamp();
        _trackingStableConnection = true;
        _stableConnectedElapsed = TimeSpan.Zero;
        RemainingBackoff = TimeSpan.Zero;
        State = AutoReconnectState.Idle;

        if (_options.StableConnectionResetDuration == TimeSpan.Zero)
        {
            AttemptCount = 0;
            CurrentDelay = null;
        }
    }

    /// <summary>
    ///     基于单调时钟检查连接稳定在线时长是否已达到冷却重置阈值；达到后自动清零重试计数与当前退避记录。
    /// </summary>
    /// <returns>本次调用触发了冷却重置时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    public bool TryResetCooldownIfStable()
    {
        if (!_trackingStableConnection || AttemptCount == 0)
        {
            return false;
        }

        var nowTimestamp = _timeProvider.GetTimestamp();
        var delta = ComputeSafeElapsed(_timeProvider, _lastStableTimestamp, nowTimestamp);
        if (delta > TimeSpan.Zero)
        {
            var remainingTicks = TimeSpan.MaxValue.Ticks - _stableConnectedElapsed.Ticks;
            _stableConnectedElapsed = delta.Ticks >= remainingTicks
                ? TimeSpan.MaxValue
                : new TimeSpan(_stableConnectedElapsed.Ticks + delta.Ticks);
        }

        _lastStableTimestamp = nowTimestamp;
        if (_stableConnectedElapsed < _options.StableConnectionResetDuration)
        {
            return false;
        }

        AttemptCount = 0;
        CurrentDelay = null;
        return true;
    }

    /// <summary>
    ///     主动停止后续自动重连调度，直至显式调用 <see cref="Reset" />。
    /// </summary>
    public void Stop()
    {
        State = AutoReconnectState.Stopped;
        RemainingBackoff = TimeSpan.Zero;
        _trackingStableConnection = false;
        _stableConnectedElapsed = TimeSpan.Zero;
    }

    /// <summary>
    ///     完全重置策略状态、重试计数与计时器，恢复到初始 <see cref="AutoReconnectState.Idle" /> 状态。
    /// </summary>
    public void Reset()
    {
        State = AutoReconnectState.Idle;
        AttemptCount = 0;
        CurrentDelay = null;
        RemainingBackoff = TimeSpan.Zero;
        _trackingStableConnection = false;
        _stableConnectedElapsed = TimeSpan.Zero;
        _lastStableTimestamp = _timeProvider.GetTimestamp();
    }

    private static TimeSpan ComputeSafeElapsed(TimeProvider timeProvider, long startTimestamp, long endTimestamp)
    {
        if (endTimestamp <= startTimestamp)
        {
            return TimeSpan.Zero;
        }

        if (unchecked((ulong)(endTimestamp - startTimestamp)) > (ulong)long.MaxValue)
        {
            return TimeSpan.MaxValue;
        }

        try
        {
            var delta = timeProvider.GetElapsedTime(startTimestamp, endTimestamp);
            return delta > TimeSpan.Zero ? delta : TimeSpan.Zero;
        }
        catch (OverflowException)
        {
            return TimeSpan.MaxValue;
        }
    }

    private TimeSpan ComputeBackoffDelay(int attemptNumber)
    {
        var baseMs = _options.BaseDelay.TotalMilliseconds;
        var maxMs = _options.MaxDelay.TotalMilliseconds;
        var exponent = Math.Max(0, attemptNumber - 1);
        var scale = Math.Pow(_options.BackoffMultiplier, exponent);
        var rawMs = !double.IsFinite(scale) || scale > maxMs / baseMs
            ? maxMs
            : Math.Min(maxMs, baseMs * scale);

        if (_options.JitterRatio > 0.0)
        {
            var sample = _jitterProvider();
            var normalizedSample = double.IsFinite(sample) ? Math.Clamp(sample, 0.0, 1.0) : 0.5;
            var jitterFactor = 1.0 + (((normalizedSample * 2.0) - 1.0) * _options.JitterRatio);
            rawMs = Math.Clamp(rawMs * jitterFactor, 0.0, maxMs);
        }

        return rawMs <= 0.0 ? TimeSpan.Zero : TimeSpan.FromMilliseconds(rawMs);
    }
}
