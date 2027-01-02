// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Timing;

/// <summary>
///     提供确定性的固定步长模拟时钟累加器，支持单次推进步数上限、时间倍率、暂停与状态重置。
/// </summary>
/// <remarks>
///     该类型不依赖任何引擎主循环，适用于纯 C# 领域模拟会话将可变帧时间稳定切片为固定逻辑步长。
///     当单次推进累积时间超过 <see cref="MaxStepsPerAdvance" /> 允许的最大步数时，剩余溢出时间将被丢弃，
///     除非显式指定其它积压策略。以此限制卡顿后的工作量并保持插值因子 <see cref="InterpolationAlpha" /> 处于合法区间。
///     该类型不提供内部锁，应由所属模拟会话在同一线程或外层同步边界内驱动。
/// </remarks>
public sealed class FixedTimestepClock
{
    private readonly FixedTimestepOptions _options;
    private long _revision;
    private double _timeScale = 1.0;

    /// <summary>
    ///     初始化固定步长时钟实例。
    /// </summary>
    /// <param name="stepSeconds">单个固定模拟步长的持续秒数，必须为有限正数，默认 0.05 秒（20Hz）。</param>
    /// <param name="maxStepsPerAdvance">单次 <see cref="Advance(double)" /> 允许执行的最大追帧步数，必须大于等于 1。</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="stepSeconds" /> 非有限正数或 <paramref name="maxStepsPerAdvance" /> 小于 1 时抛出。
    /// </exception>
    public FixedTimestepClock(double stepSeconds = 0.05, int maxStepsPerAdvance = 5)
        : this(new FixedTimestepOptions { StepSeconds = stepSeconds, MaxStepsPerAdvance = maxStepsPerAdvance })
    {
    }

    /// <summary>使用指定的输入、精度与积压策略创建时钟。</summary>
    /// <param name="options">步长、输入限幅、容差及积压处理策略。</param>
    /// <exception cref="ArgumentNullException">参数为空。</exception>
    /// <exception cref="ArgumentOutOfRangeException">步长、容差、步数或策略无效。</exception>
    public FixedTimestepClock(FixedTimestepOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        var stepSeconds = options.StepSeconds;
        var maxStepsPerAdvance = options.MaxStepsPerAdvance;
        if (!double.IsFinite(stepSeconds) || stepSeconds <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), stepSeconds, "Step seconds must be a finite positive number.");
        }

        if (maxStepsPerAdvance < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(options), maxStepsPerAdvance, "Max steps per advance must be at least 1.");
        }

        if (!(options.MaxDeltaSeconds > 0) || !double.IsFinite(options.MaxDeltaSeconds) ||
            !double.IsFinite(options.ToleranceSeconds) || options.ToleranceSeconds < 0 ||
            options.ToleranceSeconds >= stepSeconds || !Enum.IsDefined(options.Overflow))
        {
            throw new ArgumentOutOfRangeException(nameof(options));
        }

        StepSeconds = stepSeconds;
        MaxStepsPerAdvance = maxStepsPerAdvance;
    }

    /// <summary>
    ///     获取单个固定模拟步长的持续时间（秒）。
    /// </summary>
    public double StepSeconds
    {
        get;
    }

    /// <summary>
    ///     获取单次推进允许执行的最大追帧步数。
    /// </summary>
    public int MaxStepsPerAdvance
    {
        get;
    }

    /// <summary>
    ///     获取当前尚未消费的累积余量时间（秒）。
    /// </summary>
    public double Accumulator
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取自创建或上次重置以来累计执行的固定步数。
    /// </summary>
    public long TotalSteps
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取累计已推进的模拟时间（秒）。
    /// </summary>
    public double ElapsedSimulationSeconds => TotalSteps * StepSeconds;

    /// <summary>
    ///     获取当前渲染插值比例（位于 [0, 1] 区间）。
    /// </summary>
    public double InterpolationAlpha => Math.Clamp(Accumulator / StepSeconds, 0.0, 1.0);

    /// <summary>
    ///     获取或设置模拟时间倍率（必须为非负有限数值，默认 1.0）。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">设置值为负数或非有限数值时抛出。</exception>
    public double TimeScale
    {
        get => _timeScale;
        set
        {
            if (!double.IsFinite(value) || value < 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Time scale must be a finite non-negative number.");
            }

            _timeScale = value;
        }
    }

    /// <summary>
    ///     获取或设置一个值，指示时钟是否处于暂停状态。
    /// </summary>
    public bool IsPaused
    {
        get;
        set;
    }

    /// <summary>
    ///     按给定帧耗时推进时钟，并返回本次应当执行的固定步数。
    /// </summary>
    /// <param name="deltaSeconds">外部帧耗时（秒）；负值返回 0。仅启用 DrainOnZeroDelta 时零值可消费已有积压。</param>
    /// <returns>本次推进消费的固定步数。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="deltaSeconds" /> 为 NaN 或无穷大时抛出。</exception>
    public int Advance(double deltaSeconds) => AdvanceCore(deltaSeconds, action: null, predicate: null, MaxStepsPerAdvance);

    /// <summary>
    ///     使用单帧覆写步数上限推进时钟（适用于动态降帧或追帧限流场景），返回本次应当执行的固定步数。
    /// </summary>
    /// <param name="deltaSeconds">外部帧耗时（秒）。</param>
    /// <param name="maxStepsOverride">本次调用允许执行的最大步数（必须大于等于 1）。</param>
    /// <returns>本次推进消费的固定步数。</returns>
    public int Advance(double deltaSeconds, int maxStepsOverride)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxStepsOverride, 1);
        return AdvanceCore(deltaSeconds, action: null, predicate: null, maxStepsOverride);
    }

    /// <summary>逐步回调；暂停时保留余量。</summary>
    /// <param name="deltaSeconds">帧时长（秒），零值仅在开启 DrainOnZeroDelta 后排空积压。</param>
    /// <param name="onStep">收到每步秒数的回调，重置或恢复状态会中止当前推进。</param>
    /// <returns>实际执行的步数，含中止时已消费的一步。</returns>
    /// <exception cref="ArgumentNullException">回调为空。</exception>
    /// <exception cref="ArgumentOutOfRangeException">输入或累积时长非有限数。</exception>
    public int Advance(double deltaSeconds, Action<double> onStep)
    {
        ArgumentNullException.ThrowIfNull(onStep);
        return AdvanceCore(deltaSeconds, onStep, predicate: null, MaxStepsPerAdvance);
    }

    /// <summary>使用单帧覆写步数上限逐步回调；暂停时保留余量。</summary>
    /// <param name="deltaSeconds">帧时长（秒）。</param>
    /// <param name="onStep">收到每步秒数的回调。</param>
    /// <param name="maxStepsOverride">本次调用允许执行的最大步数（必须大于等于 1）。</param>
    /// <returns>实际执行的步数。</returns>
    public int Advance(double deltaSeconds, Action<double> onStep, int maxStepsOverride)
    {
        ArgumentNullException.ThrowIfNull(onStep);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxStepsOverride, 1);
        return AdvanceCore(deltaSeconds, onStep, predicate: null, maxStepsOverride);
    }

    /// <summary>执行每个固定步。回调返回 false 时停止本帧并保留积压。</summary>
    /// <param name="deltaSeconds">帧时长（秒），零值仅在开启 DrainOnZeroDelta 后排空积压。</param>
    /// <param name="onStep">收到每步秒数的回调，重置或恢复状态会中止当前推进。</param>
    /// <returns>实际执行的步数，含中止时已消费的一步。</returns>
    /// <exception cref="ArgumentNullException">回调为空。</exception>
    /// <exception cref="ArgumentOutOfRangeException">输入或累积时长非有限数。</exception>
    public int AdvanceWhile(double deltaSeconds, Func<double, bool> onStep)
    {
        ArgumentNullException.ThrowIfNull(onStep);
        return AdvanceCore(deltaSeconds, action: null, onStep, MaxStepsPerAdvance);
    }

    /// <summary>使用单帧覆写步数上限执行每个固定步；回调返回 false 时停止本帧并保留积压。</summary>
    /// <param name="deltaSeconds">帧时长（秒）。</param>
    /// <param name="onStep">收到每步秒数的回调。</param>
    /// <param name="maxStepsOverride">本次调用允许执行的最大步数（必须大于等于 1）。</param>
    /// <returns>实际执行的步数。</returns>
    public int AdvanceWhile(double deltaSeconds, Func<double, bool> onStep, int maxStepsOverride)
    {
        ArgumentNullException.ThrowIfNull(onStep);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxStepsOverride, 1);
        return AdvanceCore(deltaSeconds, action: null, onStep, maxStepsOverride);
    }

    /// <summary>
    ///     确定性推进单个固定逻辑步并递增 <see cref="TotalSteps" />（不受 <see cref="IsPaused" /> 与
    ///     <see cref="TimeScale" /> 影响，也不修改未消费余量 <see cref="Accumulator" />），
    ///     适用于逐帧调试、无头测试步进与暂停态单步回放。
    /// </summary>
    /// <returns>本次推进的固定步长 <see cref="StepSeconds" />。</returns>
    /// <exception cref="OverflowException"><see cref="TotalSteps" /> 递增超出 <see cref="long.MaxValue" /> 时抛出。</exception>
    public double StepOnce()
    {
        TotalSteps = checked(TotalSteps + 1);
        _revision++;
        return StepSeconds;
    }

    /// <summary>
    ///     确定性推进单个固定逻辑步、递增 <see cref="TotalSteps" /> 并向 <paramref name="onStep" /> 派发 <see cref="StepSeconds" />。
    /// </summary>
    /// <param name="onStep">收到单步秒数 <see cref="StepSeconds" /> 的回调。</param>
    /// <exception cref="ArgumentNullException"><paramref name="onStep" /> 为空时抛出。</exception>
    /// <exception cref="OverflowException"><see cref="TotalSteps" /> 递增超出 <see cref="long.MaxValue" /> 时抛出。</exception>
    public void StepOnce(Action<double> onStep)
    {
        ArgumentNullException.ThrowIfNull(onStep);
        onStep(StepOnce());
    }

    private int AdvanceCore(double deltaSeconds, Action<double>? action, Func<double, bool>? predicate, int maxSteps)
    {
        ValidateDelta(deltaSeconds);
        if (deltaSeconds < 0 || (deltaSeconds == 0 && !_options.DrainOnZeroDelta) || IsPaused || TimeScale == 0)
        {
            return 0;
        }

        var available = Accumulator + Math.Min(deltaSeconds, _options.MaxDeltaSeconds) * TimeScale;
        ValidateDelta(available);
        if (_options.Overflow == FixedTimestepOverflow.ClampBeforeAdvance)
        {
            available = Math.Min(available, maxSteps * StepSeconds);
        }

        // 用本帧起始余额计算每个边界，避免反复相减累积误差。
        var revision = ++_revision;
        Accumulator = available;
        var tolerance = Math.Max(_options.ToleranceSeconds, Math.Min(StepSeconds * 1e-10, available * 2e-15));
        var steps = 0;
        while (steps < maxSteps && Accumulator >= StepSeconds - tolerance)
        {
            TotalSteps = checked(TotalSteps + 1);
            steps++;
            Accumulator = Math.Max(0, available - steps * StepSeconds);
            action?.Invoke(StepSeconds);
            if (predicate?.Invoke(StepSeconds) == false || IsPaused || _revision != revision)
            {
                return steps;
            }
        }

        if (steps == maxSteps && Accumulator >= StepSeconds - tolerance)
        {
            Accumulator = _options.Overflow == FixedTimestepOverflow.KeepOneStep ? StepSeconds : 0;
        }

        return steps;
    }

    /// <summary>捕获包括暂停、倍率及完整积压时间的运行状态。</summary>
    /// <returns>当前步长、步数、余量、暂停和倍率的副本。</returns>
    public FixedTimestepState CaptureState() => new(TotalSteps, Accumulator, TimeScale, IsPaused, StepSeconds);

    /// <summary>还原步长一致的时钟。允许暂停时积压多个完整步长。</summary>
    /// <param name="state">相同步长时钟捕获的状态。</param>
    /// <exception cref="ArgumentOutOfRangeException">步长不匹配或计数、余量、倍率无效。</exception>
    public void RestoreState(FixedTimestepState state)
    {
        if (state.StepSeconds != StepSeconds || state.TotalSteps < 0 ||
            state.Accumulator < 0 || !double.IsFinite(state.Accumulator))
        {
            throw new ArgumentOutOfRangeException(nameof(state));
        }

        TimeScale = state.TimeScale;
        IsPaused = state.IsPaused;
        _revision++;
        TotalSteps = state.TotalSteps;
        Accumulator = state.Accumulator;
    }

    /// <summary>
    ///     重置累计步数与余量时间，适用于开局初始化或读取断点存档后恢复时钟状态。
    /// </summary>
    /// <param name="totalSteps">目标累计步数，必须大于等于 0。</param>
    /// <param name="accumulator">目标余量时间（秒），必须满足 <c>0 &lt;= accumulator &lt; StepSeconds</c>。</param>
    /// <exception cref="ArgumentOutOfRangeException">参数越界或非有限数值时抛出。</exception>
    public void Reset(long totalSteps = 0, double accumulator = 0.0)
    {
        if (totalSteps < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalSteps), totalSteps, "Total steps cannot be negative.");
        }

        if (!double.IsFinite(accumulator) || accumulator < 0.0 || accumulator >= StepSeconds)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accumulator),
                accumulator,
                "Accumulator must be finite, non-negative, and strictly less than StepSeconds.");
        }

        _revision++;
        TotalSteps = totalSteps;
        Accumulator = accumulator;
    }

    private static void ValidateDelta(double deltaSeconds)
    {
        if (!double.IsFinite(deltaSeconds))
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta seconds must be finite.");
        }
    }
}
