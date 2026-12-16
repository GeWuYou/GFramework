// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Vfx.Choreography;

/// <summary>
///     纯托管受击靶桩状态机：以解析阻尼弹簧摆动、击退位移衰减和受击闪白组成独立打击感沙盒反馈，不依赖任何引擎节点。
/// </summary>
public sealed class ActTargetDummyState
{
    private const float SwayImmediateImpulseScale = 0.12f;
    private const float SwayVelocityImpulseScale = 3.5f;
    private const float KnockbackImpulseScale = 12f;
    private const float ReducedMotionFlashCap = 0.35f;
    private const float ReducedMotionMaxFlashSeconds = 0.06f;
    private const float RestEpsilon = 1e-4f;
    private const float DiscriminantEpsilon = 1e-6f;

    private readonly float _springStiffness;
    private readonly float _springDamping;
    private readonly float _knockbackDecayPerSecond;
    private readonly float _maxSwayRadians;
    private readonly float _maxKnockbackOffset;
    private readonly float _reducedMotionScale;

    private float _swayVelocity;
    private float _flashRemaining;
    private float _flashDuration;
    private float _flashPeak;

    /// <summary>
    ///     使用指定的弹簧刚度、阻尼、击退衰减与限幅参数初始化受击靶桩状态机。
    /// </summary>
    /// <param name="springStiffness">角弹簧刚度系数（有限正数）。</param>
    /// <param name="springDamping">角弹簧阻尼系数（有限正数）。</param>
    /// <param name="knockbackDecayPerSecond">击退位移的指数衰减速率（每秒，有限正数）。</param>
    /// <param name="maxSwayRadians">最大允许摆动角幅值（弧度，有限正数）。</param>
    /// <param name="maxKnockbackOffset">最大允许击退位移幅值（有限正数）。</param>
    /// <param name="reducedMotionScale">无障碍减少动态模式下的摆动与击退缩放倍率（<c>[0, 1]</c>，默认 <c>0.25f</c>）。</param>
    /// <exception cref="ArgumentOutOfRangeException">任一配置参数非有限或越界时抛出。</exception>
    public ActTargetDummyState(
        float springStiffness = 180f,
        float springDamping = 14f,
        float knockbackDecayPerSecond = 12f,
        float maxSwayRadians = 0.65f,
        float maxKnockbackOffset = 48f,
        float reducedMotionScale = 0.25f)
    {
        ValidatePositiveFinite(springStiffness, nameof(springStiffness));
        ValidatePositiveFinite(springDamping, nameof(springDamping));
        ValidatePositiveFinite(knockbackDecayPerSecond, nameof(knockbackDecayPerSecond));
        ValidatePositiveFinite(maxSwayRadians, nameof(maxSwayRadians));
        ValidatePositiveFinite(maxKnockbackOffset, nameof(maxKnockbackOffset));
        if (!float.IsFinite(reducedMotionScale) || reducedMotionScale < 0f || reducedMotionScale > 1f)
        {
            throw new ArgumentOutOfRangeException(
                nameof(reducedMotionScale),
                reducedMotionScale,
                "ReducedMotionScale must be finite and within [0, 1].");
        }

        _springStiffness = springStiffness;
        _springDamping = springDamping;
        _knockbackDecayPerSecond = knockbackDecayPerSecond;
        _maxSwayRadians = maxSwayRadians;
        _maxKnockbackOffset = maxKnockbackOffset;
        _reducedMotionScale = reducedMotionScale;
    }

    /// <summary>
    ///     获取当前弹簧摆动角度（弧度，正负方向与受击冲量符号一致）。
    /// </summary>
    public float SwayRadians
    {
        get; private set;
    }

    /// <summary>
    ///     获取当前击退位移偏移量（正负方向与受击冲量符号一致）。
    /// </summary>
    public float KnockbackOffset
    {
        get; private set;
    }

    /// <summary>
    ///     获取当前受击闪白强度（<c>[0, 1]</c>）。
    /// </summary>
    public float FlashAmount
    {
        get; private set;
    }

    /// <summary>
    ///     获取靶桩当前是否完全静止且无残留闪白。
    /// </summary>
    public bool IsResting =>
        MathF.Abs(SwayRadians) <= 0f
        && MathF.Abs(_swayVelocity) <= 0f
        && MathF.Abs(KnockbackOffset) <= 0f
        && FlashAmount <= 0f;

    /// <summary>
    ///     施加一次受击冲量与闪白脉冲。
    /// </summary>
    /// <param name="impulse">带符号受击冲量（有限实数；为 <c>0</c> 时不施加位移与摆动）。</param>
    /// <param name="flashSeconds">受击闪白持续时长（秒，有限非负数，默认 <c>0.09f</c>）。</param>
    /// <param name="reducedMotion">
    ///     是否启用无障碍减少动态模式；启用时将摆动与击退冲量按配置比例（默认 25%）衰减，并限制闪白峰值与持续时长。
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">冲量非有限或闪白时长为负数/非有限时抛出。</exception>
    public void ApplyHit(float impulse, float flashSeconds = 0.09f, bool reducedMotion = false)
    {
        if (!float.IsFinite(impulse))
        {
            throw new ArgumentOutOfRangeException(nameof(impulse), impulse, "Impulse must be finite.");
        }

        if (!float.IsFinite(flashSeconds) || flashSeconds < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(flashSeconds), flashSeconds, "FlashSeconds must be finite and non-negative.");
        }

        var motionScale = reducedMotion ? _reducedMotionScale : 1f;
        if (MathF.Abs(impulse) > 0f && motionScale > 0f)
        {
            SwayRadians = Math.Clamp(
                SwayRadians + (impulse * SwayImmediateImpulseScale * motionScale),
                -_maxSwayRadians,
                _maxSwayRadians);
            _swayVelocity += impulse * SwayVelocityImpulseScale * motionScale;
            KnockbackOffset = Math.Clamp(
                KnockbackOffset + (impulse * KnockbackImpulseScale * motionScale),
                -_maxKnockbackOffset,
                _maxKnockbackOffset);
        }

        ApplyFlash(flashSeconds, reducedMotion);
    }

    /// <summary>
    ///     按给定帧时间步进解析阻尼弹簧摆动、击退复位与受击闪白衰减。
    /// </summary>
    /// <param name="deltaSeconds">帧时间增量（秒，有限非负数）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="deltaSeconds" /> 为负数或非有限值时抛出。</exception>
    public void Step(double deltaSeconds)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds < 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "DeltaSeconds must be finite and non-negative.");
        }

        if (deltaSeconds <= 0d || IsResting)
        {
            return;
        }

        var dt = (float)deltaSeconds;
        AdvanceSway(dt);
        AdvanceKnockback(dt);
        AdvanceFlash(dt);
    }

    /// <summary>
    ///     立即清零摆动、角速度、击退偏移与受击闪白状态，使靶桩恢复静止。
    /// </summary>
    public void Reset()
    {
        SwayRadians = 0f;
        _swayVelocity = 0f;
        KnockbackOffset = 0f;
        _flashRemaining = 0f;
        _flashDuration = 0f;
        _flashPeak = 0f;
        FlashAmount = 0f;
    }

    private void ApplyFlash(float flashSeconds, bool reducedMotion)
    {
        if (flashSeconds <= 0f)
        {
            return;
        }

        var effectiveSeconds = reducedMotion ? MathF.Min(flashSeconds, ReducedMotionMaxFlashSeconds) : flashSeconds;
        var targetPeak = reducedMotion ? ReducedMotionFlashCap : 1f;

        if (reducedMotion)
        {
            _flashRemaining = MathF.Min(MathF.Max(_flashRemaining, effectiveSeconds), ReducedMotionMaxFlashSeconds);
            _flashDuration = MathF.Max(_flashRemaining, effectiveSeconds);
            _flashPeak = targetPeak;
        }
        else
        {
            _flashRemaining = MathF.Max(_flashRemaining, effectiveSeconds);
            _flashDuration = MathF.Max(_flashDuration, _flashRemaining);
            _flashPeak = targetPeak;
        }

        FlashAmount = _flashDuration > 0f ? Math.Clamp((_flashRemaining / _flashDuration) * _flashPeak, 0f, 1f) : 0f;
    }

    private void AdvanceSway(float dt)
    {
        if (MathF.Abs(SwayRadians) <= 0f && MathF.Abs(_swayVelocity) <= 0f)
        {
            return;
        }

        // 采用阻尼简谐振子解析解（x'' + c*x' + k*x = 0），保证任意大 dt 下无条件稳定且帧率无关。
        var gamma = _springDamping * 0.5f;
        var discriminant = (gamma * gamma) - _springStiffness;
        var x0 = SwayRadians;
        var v0 = _swayVelocity;
        float nextX;
        float nextV;

        if (discriminant < -DiscriminantEpsilon)
        {
            var omega = MathF.Sqrt(-discriminant);
            var decay = MathF.Exp(-gamma * dt);
            var b = (v0 + (gamma * x0)) / omega;
            var angle = omega * dt;
            var cos = MathF.Cos(angle);
            var sin = MathF.Sin(angle);
            nextX = decay * ((x0 * cos) + (b * sin));
            nextV = decay * ((((b * omega) - (x0 * gamma)) * cos) - (((x0 * omega) + (b * gamma)) * sin));
        }
        else if (discriminant > DiscriminantEpsilon)
        {
            var root = MathF.Sqrt(discriminant);
            var r1 = -gamma + root;
            var r2 = -gamma - root;
            var c1 = (v0 - (r2 * x0)) / (2f * root);
            var c2 = x0 - c1;
            var e1 = MathF.Exp(r1 * dt);
            var e2 = MathF.Exp(r2 * dt);
            nextX = (c1 * e1) + (c2 * e2);
            nextV = (c1 * r1 * e1) + (c2 * r2 * e2);
        }
        else
        {
            var decay = MathF.Exp(-gamma * dt);
            var b = v0 + (gamma * x0);
            nextX = decay * (x0 + (b * dt));
            nextV = decay * (v0 - (gamma * b * dt));
        }

        if (!float.IsFinite(nextX) || !float.IsFinite(nextV) || (MathF.Abs(nextX) < RestEpsilon && MathF.Abs(nextV) < RestEpsilon))
        {
            SwayRadians = 0f;
            _swayVelocity = 0f;
            return;
        }

        SwayRadians = Math.Clamp(nextX, -_maxSwayRadians, _maxSwayRadians);
        _swayVelocity = nextV;
    }

    private void AdvanceKnockback(float dt)
    {
        if (MathF.Abs(KnockbackOffset) <= 0f)
        {
            return;
        }

        var nextOffset = KnockbackOffset * MathF.Exp(-_knockbackDecayPerSecond * dt);
        KnockbackOffset = !float.IsFinite(nextOffset) || MathF.Abs(nextOffset) < RestEpsilon ? 0f : nextOffset;
    }

    private void AdvanceFlash(float dt)
    {
        if (_flashRemaining <= 0f)
        {
            FlashAmount = 0f;
            return;
        }

        _flashRemaining = MathF.Max(0f, _flashRemaining - dt);
        if (_flashRemaining <= 0f || _flashDuration <= 0f)
        {
            _flashRemaining = 0f;
            _flashDuration = 0f;
            _flashPeak = 0f;
            FlashAmount = 0f;
            return;
        }

        FlashAmount = Math.Clamp((_flashRemaining / _flashDuration) * _flashPeak, 0f, 1f);
    }

    private static void ValidatePositiveFinite(float value, string paramName)
    {
        if (!float.IsFinite(value) || value <= 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Parameter must be a finite positive number.");
        }
    }
}
