// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Vfx.Choreography;

/// <summary>
///     纯托管受击顿帧（Hitstop）与局部慢放控制器：不修改引擎全局 <c>Engine.TimeScale</c>，
///     以非累加取大策略合并并发顿帧请求，并在开启减少动态效果时自动克制或跳过完全冻结。
/// </summary>
public sealed class HitstopController
{
    private const double DefaultMaxDurationSeconds = 0.25d;
    private readonly double _maxDurationSeconds;
    private float _activeTimeScale = 1f;

    /// <summary>
    ///     初始化受击顿帧控制器。
    /// </summary>
    /// <param name="maxDurationSeconds">单次顿帧允许的最大上限时长（秒，默认 <c>0.25</c> 秒），防止误传长冻结卡死手感。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxDurationSeconds" /> 非正数或非有限值时抛出。</exception>
    public HitstopController(double maxDurationSeconds = DefaultMaxDurationSeconds)
    {
        if (!double.IsFinite(maxDurationSeconds) || maxDurationSeconds <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(maxDurationSeconds), maxDurationSeconds, "Max duration must be a finite positive number.");
        }

        _maxDurationSeconds = maxDurationSeconds;
    }

    /// <summary>
    ///     获取当前剩余顿帧时长（秒）。
    /// </summary>
    public double RemainingSeconds
    {
        get; private set;
    }

    /// <summary>
    ///     获取当前是否处于顿帧或局部慢放激活态。
    /// </summary>
    public bool IsActive => RemainingSeconds > 0d;

    /// <summary>
    ///     请求一次顿帧或局部慢放；若当前已有激活顿帧，则对剩余时长取最大值、对时间缩放取较小值。
    /// </summary>
    /// <param name="durationSeconds">期望顿帧时长（秒）；非正数或非有限值将被忽略。</param>
    /// <param name="timeScale">顿帧期间的时间缩放（<c>[0, 1]</c>，默认 <c>0f</c> 完全静止）。</param>
    /// <param name="reducedMotion">是否启用无障碍减少动态模式；启用时忽略顿帧冻结以保持画面平稳。</param>
    public void Request(double durationSeconds, float timeScale = 0f, bool reducedMotion = false)
    {
        if (reducedMotion || !double.IsFinite(durationSeconds) || durationSeconds <= 0d)
        {
            return;
        }

        var clampedDuration = Math.Min(durationSeconds, _maxDurationSeconds);
        var clampedScale = float.IsFinite(timeScale) ? Math.Clamp(timeScale, 0f, 1f) : 0f;

        if (!IsActive)
        {
            RemainingSeconds = clampedDuration;
            _activeTimeScale = clampedScale;
            return;
        }

        RemainingSeconds = Math.Max(RemainingSeconds, clampedDuration);
        _activeTimeScale = MathF.Min(_activeTimeScale, clampedScale);
    }

    /// <summary>
    ///     以未缩放的真实帧时间推进顿帧状态，返回本帧有效时间缩放与缩放后时间增量。
    /// </summary>
    /// <param name="unscaledDeltaSeconds">真实帧时间增量（秒）。</param>
    /// <returns>包含有效时间缩放与缩放后增量的结果。</returns>
    public HitstopStepResult Step(double unscaledDeltaSeconds)
    {
        if (!double.IsFinite(unscaledDeltaSeconds) || unscaledDeltaSeconds <= 0d)
        {
            return new HitstopStepResult(IsActive ? _activeTimeScale : 1f, 0d, IsActive);
        }

        if (!IsActive)
        {
            return new HitstopStepResult(1f, unscaledDeltaSeconds, IsHitstopActive: false);
        }

        var hitstopSlice = Math.Min(unscaledDeltaSeconds, RemainingSeconds);
        var normalSlice = unscaledDeltaSeconds - hitstopSlice;
        var scaledDelta = (hitstopSlice * _activeTimeScale) + normalSlice;
        RemainingSeconds = Math.Max(0d, RemainingSeconds - unscaledDeltaSeconds);

        var activeScale = _activeTimeScale;
        if (RemainingSeconds <= 0d)
        {
            _activeTimeScale = 1f;
        }

        var effectiveScale = (float)(scaledDelta / unscaledDeltaSeconds);
        return new HitstopStepResult(
            IsActive ? activeScale : effectiveScale,
            scaledDelta,
            IsActive);
    }

    /// <summary>
    ///     立即清除当前顿帧状态并恢复正常时间缩放。
    /// </summary>
    public void Reset()
    {
        RemainingSeconds = 0d;
        _activeTimeScale = 1f;
    }
}
