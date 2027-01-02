// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Vfx.Choreography;

/// <summary>
///     纯托管 2D 临界阻尼方向性镜头回弹弹簧（无超调振铃、解析精确步进、任意大帧间隔下无条件稳定），
///     用于受击方向性顿推与武器后坐力镜头偏移。
/// </summary>
public sealed class DirectionalKickSpring
{
    private const float PositionEpsilon = 0.01f;
    private const float VelocityEpsilon = 0.05f;
    private float _offsetX;
    private float _offsetY;
    private float _velocityX;
    private float _velocityY;
    private float _omega = 28f;
    private float _maxOffsetPx = 24f;

    /// <summary>获取当前水平方向位移（像素）。</summary>
    public float OffsetX => _offsetX;

    /// <summary>获取当前垂直方向位移（像素）。</summary>
    public float OffsetY => _offsetY;

    /// <summary>获取弹簧当前是否仍处于活跃回弹中。</summary>
    public bool IsActive =>
        MathF.Abs(_offsetX) > PositionEpsilon ||
        MathF.Abs(_offsetY) > PositionEpsilon ||
        MathF.Abs(_velocityX) > VelocityEpsilon ||
        MathF.Abs(_velocityY) > VelocityEpsilon;

    /// <summary>
    ///     沿指定 2D 方向注入一次速度冲量。
    /// </summary>
    /// <param name="directionX">方向向量 X 分量。</param>
    /// <param name="directionY">方向向量 Y 分量。</param>
    /// <param name="impulsePixelsPerSecond">初始速度冲量大小（像素/秒，正数有效）。</param>
    /// <param name="stiffnessOmega">临界阻尼自然角频率（弧度/秒，默认 <c>28f</c>；越大回弹越快）。</param>
    /// <param name="maxOffsetPx">最大允许位移幅值（像素，默认 <c>24f</c>）。</param>
    public void AddImpulse(
        float directionX,
        float directionY,
        float impulsePixelsPerSecond,
        float stiffnessOmega = 28f,
        float maxOffsetPx = 24f)
    {
        if (!float.IsFinite(directionX) ||
            !float.IsFinite(directionY) ||
            !float.IsFinite(impulsePixelsPerSecond) ||
            impulsePixelsPerSecond <= 0f)
        {
            return;
        }

        var lenSq = (directionX * directionX) + (directionY * directionY);
        if (lenSq <= 1e-8f)
        {
            return;
        }

        var invLen = 1f / MathF.Sqrt(lenSq);
        var omega = float.IsFinite(stiffnessOmega) && stiffnessOmega > 0.1f ? stiffnessOmega : 28f;
        var maxOffset = float.IsFinite(maxOffsetPx) && maxOffsetPx > 0f ? maxOffsetPx : 24f;
        _omega = omega;
        _maxOffsetPx = maxOffset;

        // 限制最大瞬时合成速度，避免高连击叠加超出 maxOffsetPx 对应的临界峰值速度（e * omega * maxOffset）。
        var maxVel = MathF.E * omega * maxOffset;
        _velocityX += directionX * invLen * impulsePixelsPerSecond;
        _velocityY += directionY * invLen * impulsePixelsPerSecond;
        var velLen = MathF.Sqrt((_velocityX * _velocityX) + (_velocityY * _velocityY));
        if (velLen > maxVel && velLen > 1e-6f)
        {
            var scale = maxVel / velLen;
            _velocityX *= scale;
            _velocityY *= scale;
        }
    }

    /// <summary>
    ///     沿指定 2D 方向立即叠加一次像素位移冲击（首帧即呈现确定性偏移，随后按临界阻尼平滑无超调回弹至零）。
    /// </summary>
    /// <param name="directionX">方向向量 X 分量。</param>
    /// <param name="directionY">方向向量 Y 分量。</param>
    /// <param name="displacementPixels">瞬时像素位移幅值（正数有效）。</param>
    /// <param name="stiffnessOmega">临界阻尼自然角频率（弧度/秒，默认 <c>28f</c>）。</param>
    /// <param name="maxOffsetPx">最大允许位移幅值（像素，默认 <c>24f</c>）。</param>
    public void AddDisplacement(
        float directionX,
        float directionY,
        float displacementPixels,
        float stiffnessOmega = 28f,
        float maxOffsetPx = 24f)
    {
        if (!float.IsFinite(directionX) ||
            !float.IsFinite(directionY) ||
            !float.IsFinite(displacementPixels) ||
            displacementPixels <= 0f)
        {
            return;
        }

        var lenSq = (directionX * directionX) + (directionY * directionY);
        if (lenSq <= 1e-8f)
        {
            return;
        }

        var invLen = 1f / MathF.Sqrt(lenSq);
        _omega = float.IsFinite(stiffnessOmega) && stiffnessOmega > 0.1f ? stiffnessOmega : 28f;
        _maxOffsetPx = float.IsFinite(maxOffsetPx) && maxOffsetPx > 0f ? maxOffsetPx : 24f;

        _offsetX += directionX * invLen * displacementPixels;
        _offsetY += directionY * invLen * displacementPixels;
        var offsetLen = MathF.Sqrt((_offsetX * _offsetX) + (_offsetY * _offsetY));
        if (offsetLen > _maxOffsetPx && offsetLen > 1e-6f)
        {
            var scale = _maxOffsetPx / offsetLen;
            _offsetX *= scale;
            _offsetY *= scale;
        }
    }

    /// <summary>
    ///     使用临界阻尼解析闭式解推进弹簧状态并返回当前 2D 位移（像素）。
    /// </summary>
    /// <param name="deltaSeconds">帧增量时间（秒）。</param>
    /// <returns>推进后的 <c>(OffsetX, OffsetY)</c> 位移（像素）。</returns>
    public (float OffsetX, float OffsetY) Step(double deltaSeconds)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds <= 0.0 || !IsActive)
        {
            return (_offsetX, _offsetY);
        }

        var dt = (float)Math.Min(deltaSeconds, 0.25);
        var omega = _omega;
        var exp = MathF.Exp(-omega * dt);

        StepAxis(ref _offsetX, ref _velocityX, omega, dt, exp);
        StepAxis(ref _offsetY, ref _velocityY, omega, dt, exp);

        var offsetLen = MathF.Sqrt((_offsetX * _offsetX) + (_offsetY * _offsetY));
        if (offsetLen > _maxOffsetPx && offsetLen > 1e-6f)
        {
            var clampScale = _maxOffsetPx / offsetLen;
            _offsetX *= clampScale;
            _offsetY *= clampScale;
        }

        if (!IsActive)
        {
            _offsetX = 0f;
            _offsetY = 0f;
            _velocityX = 0f;
            _velocityY = 0f;
        }

        return (_offsetX, _offsetY);
    }

    /// <summary>重置位移与速度为零。</summary>
    public void Reset()
    {
        _offsetX = 0f;
        _offsetY = 0f;
        _velocityX = 0f;
        _velocityY = 0f;
    }

    private static void StepAxis(ref float x, ref float v, float omega, float dt, float exp)
    {
        var coeff = v + (omega * x);
        x = (x + (coeff * dt)) * exp;
        v = (v - (coeff * omega * dt)) * exp;
    }
}
