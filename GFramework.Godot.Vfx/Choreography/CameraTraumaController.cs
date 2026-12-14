// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Vfx.Choreography;

/// <summary>
///     纯托管平方创伤曲线镜头震动控制器（<c>shake = trauma^2</c>）：使用确定性多频无理数谐波采样，
///     支持高密战场缩放与无障碍减少动态衰减，不依赖任何引擎节点。
/// </summary>
public sealed class CameraTraumaController
{
    private const float TwoPi = MathF.PI * 2f;
    private readonly float _decayPerSecond;
    private readonly float _frequencyHz;
    private readonly float _maxOffsetX;
    private readonly float _maxOffsetY;
    private readonly float _maxRotationRadians;
    private readonly float _reducedMotionScale;
    private float _amplitudeScale = 1f;
    private double _elapsed;

    /// <summary>
    ///     使用指定参数初始化镜头震动控制器。
    /// </summary>
    /// <param name="options">可选配置；为空时使用默认震屏幅度和衰减速率。构造时会快照校验后的配置值。</param>
    /// <exception cref="ArgumentOutOfRangeException">配置非法时抛出。</exception>
    public CameraTraumaController(CameraTraumaOptions? options = null)
    {
        var resolved = options ?? new CameraTraumaOptions();
        resolved.Validate(nameof(options));
        _maxOffsetX = resolved.MaxOffsetX;
        _maxOffsetY = resolved.MaxOffsetY;
        _maxRotationRadians = resolved.MaxRotationRadians;
        _decayPerSecond = resolved.DecayPerSecond;
        _reducedMotionScale = resolved.ReducedMotionScale;
        _frequencyHz = resolved.FrequencyHz;
    }

    /// <summary>
    ///     获取当前剩余创伤值（<c>[0, 1]</c>）。
    /// </summary>
    public float Trauma
    {
        get; private set;
    }

    /// <summary>
    ///     叠加一次镜头震动创伤量，自动夹取至 <c>[0, 1]</c>。
    /// </summary>
    /// <param name="amount">增量创伤值；非正数或非有限值将被忽略。</param>
    /// <param name="reducedMotion">是否启用无障碍减少动态模式；启用时按配置的振幅倍率缩放最终位移与旋转输出，同时保持创伤衰减时长一致。</param>
    /// <param name="densityScale">外部拥挤度缩放倍率（<c>[0, 1]</c>，默认 <c>1f</c>）。</param>
    public void AddTrauma(float amount, bool reducedMotion = false, float densityScale = 1f)
    {
        if (!float.IsFinite(amount) || amount <= 0f)
        {
            return;
        }

        var dScale = float.IsFinite(densityScale) ? Math.Clamp(densityScale, 0f, 1f) : 1f;
        var effective = amount * dScale;
        if (effective <= 0f)
        {
            return;
        }

        _amplitudeScale = reducedMotion
            ? (Trauma > 0f ? MathF.Min(_amplitudeScale, _reducedMotionScale) : _reducedMotionScale)
            : 1f;
        Trauma = Math.Clamp(Trauma + effective, 0f, 1f);
    }

    /// <summary>
    ///     按帧时间推进创伤衰减并返回本帧镜头位移与旋转采样。
    /// </summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>本帧镜头震动采样结果。</returns>
    public CameraShakeSample Step(double deltaSeconds)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds < 0d)
        {
            return SampleAtCurrentTrauma();
        }

        _elapsed += deltaSeconds;
        if (deltaSeconds > 0d && Trauma > 0f)
        {
            Trauma = MathF.Max(0f, Trauma - (float)(_decayPerSecond * deltaSeconds));
            if (Trauma <= 0f)
            {
                _amplitudeScale = 1f;
            }
        }

        return SampleAtCurrentTrauma();
    }

    /// <summary>
    ///     清空创伤值并重置内部谐波相位时钟。
    /// </summary>
    public void Reset()
    {
        Trauma = 0f;
        _amplitudeScale = 1f;
        _elapsed = 0d;
    }

    private CameraShakeSample SampleAtCurrentTrauma()
    {
        if (Trauma <= 0f)
        {
            return new CameraShakeSample(0f, 0f, 0f, 0f);
        }

        var scaledShake = Trauma * Trauma * _amplitudeScale;
        var t = (float)(_elapsed * _frequencyHz * TwoPi);
        var nx = (0.65f * MathF.Sin(t)) + (0.35f * MathF.Sin((t * 1.7320508f) + 1.1f));
        var ny = (0.65f * MathF.Cos((t * 1.1414214f) + 0.7f)) + (0.35f * MathF.Sin((t * 2.236068f) + 2.3f));
        var nr = (0.7f * MathF.Sin((t * 0.8660254f) + 2.1f)) + (0.3f * MathF.Cos((t * 1.618034f) + 0.4f));

        return new CameraShakeSample(
            nx * _maxOffsetX * scaledShake,
            ny * _maxOffsetY * scaledShake,
            nr * _maxRotationRadians * scaledShake,
            Trauma);
    }
}
