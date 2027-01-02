// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Gameplay.Common.Feedback;

namespace GFramework.Godot.Vfx.Choreography;

/// <summary>
///     纯托管战斗打击感综合协调器：统一编排 <see cref="HitstopController" />、
///     <see cref="CameraTraumaController" /> 与 <see cref="FeedbackDensityGovernor" />，
///     并内建无障碍减少动态（<see cref="ReducedMotion" />）与用户震屏倍率（<see cref="ScreenShakeScale" />）约束。
/// </summary>
/// <remarks>使用可选的顿帧、震屏与反馈密度控制器初始化打击感协调器。</remarks>
/// <param name="hitstop">可选顿帧控制器。</param>
/// <param name="trauma">可选镜头创伤震动控制器。</param>
/// <param name="density">可选视听反馈密度控制器。</param>
public sealed class CombatFeelCoordinator(
    HitstopController? hitstop = null,
    CameraTraumaController? trauma = null,
    FeedbackDensityGovernor? density = null)
{
    private static readonly CombatFeelFrameResult DefaultFrameResult = new(
        EffectiveTimeScale: 1f,
        ScaledSimulationDelta: 0.0,
        IsHitstopActive: false,
        CameraShake: default,
        Density: 0f);

    private readonly HitstopController _hitstop = hitstop ?? new HitstopController();
    private readonly CameraTraumaController _trauma = trauma ?? new CameraTraumaController();
    private readonly FeedbackDensityGovernor _density = density ?? new FeedbackDensityGovernor();
    private readonly DirectionalKickSpring _kickSpring = new();
    private float _screenShakeScale = 1.0f;
    private float _externalDensity;
    private CombatFeelFrameResult _lastFrameResult = DefaultFrameResult;

    /// <summary>获取或设置是否启用无障碍减少动态模式（启用时自动禁用顿帧冻结并衰减震屏）。</summary>
    public bool ReducedMotion
    {
        get;
        set;
    }

    /// <summary>获取或设置是否允许触发顿帧效果（默认 <see langword="true" />；关闭时跳过所有顿帧请求而不影响震屏）。</summary>
    public bool HitstopEnabled { get; set; } = true;

    /// <summary>获取或设置玩家自定义屏幕震动倍率（夹取至 <c>[0, 1]</c>，默认 <c>1.0f</c>）。</summary>
    public float ScreenShakeScale
    {
        get => _screenShakeScale;
        set => _screenShakeScale = float.IsFinite(value) ? Math.Clamp(value, 0f, 1f) : 1.0f;
    }

    /// <summary>
    ///     获取或设置可选的自定义高密拥挤度衰减曲线（输入归一化拥挤度 <c>[0, 1]</c>，返回衰减倍率并自动夹取至 <c>[0, 1]</c>）；
    ///     为 <see langword="null" /> 时使用内置默认线性衰减 <c>clamp(1 - 0.65 * density, 0.25, 1.0)</c>。
    /// </summary>
    public Func<float, float>? DensityAttenuationCurve
    {
        get;
        set;
    }

    /// <summary>获取当前归一化反馈拥挤度（<c>[0, 1]</c>，取内部密度控制器与外部输入密度的较大值）。</summary>
    public float Density => MathF.Max(_density.Density, _externalDensity);

    /// <summary>获取当前剩余镜头创伤值（<c>[0, 1]</c>）。</summary>
    public float Trauma => _trauma.Trauma;

    /// <summary>获取当前是否处于顿帧状态。</summary>
    public bool IsHitstopActive => _hitstop.IsActive;

    /// <summary>获取最近一次 <see cref="Step(double, int)" /> 产出的非破坏性只读帧结果快照（读取不推进任何模拟状态）。</summary>
    public CombatFeelFrameResult LastFrameResult => _lastFrameResult;

    /// <summary>获取当前临界阻尼方向回弹弹簧的水平位移（像素，已缩放前原始位移）。</summary>
    public float KickOffsetX => _kickSpring.OffsetX;

    /// <summary>获取当前临界阻尼方向回弹弹簧的垂直位移（像素，已缩放前原始位移）。</summary>
    public float KickOffsetY => _kickSpring.OffsetY;

    /// <summary>
    ///     计算指定归一化拥挤度对应的反馈衰减倍率（若配置了 <see cref="DensityAttenuationCurve" /> 则优先调用自定义曲线）。
    /// </summary>
    /// <param name="density">归一化反馈拥挤度（自动夹取至 <c>[0, 1]</c>）。</param>
    /// <returns>位于 <c>[0, 1]</c> 之间的衰减倍率。</returns>
    public float EvaluateDensityScale(float density)
    {
        var clampedDensity = float.IsFinite(density) ? Math.Clamp(density, 0f, 1f) : 0f;
        var curve = DensityAttenuationCurve;
        if (curve is not null)
        {
            var evaluated = curve(clampedDensity);
            return float.IsFinite(evaluated) ? Math.Clamp(evaluated, 0f, 1f) : 1f;
        }

        return Math.Clamp(1.0f - (0.65f * clampedDensity), 0.25f, 1.0f);
    }

    /// <summary>
    ///     触发一次临界阻尼方向性镜头回弹冲量（自动受拥挤度衰减、<see cref="ReducedMotion" /> 与 <see cref="ScreenShakeScale" /> 约束）。
    /// </summary>
    /// <param name="directionX">冲击方向 X 分量。</param>
    /// <param name="directionY">冲击方向 Y 分量。</param>
    /// <param name="impulsePixelsPerSecond">速度冲量大小（像素/秒，正数有效）。</param>
    /// <param name="stiffnessOmega">临界阻尼自然角频率（弧度/秒，默认 <c>28f</c>）。</param>
    /// <param name="maxOffsetPx">允许的最大方向偏移像素幅值（默认 <c>24f</c>）。</param>
    public void RequestDirectionalKick(
        float directionX,
        float directionY,
        float impulsePixelsPerSecond,
        float stiffnessOmega = 28f,
        float maxOffsetPx = 24f)
    {
        if (_screenShakeScale <= 0f || !float.IsFinite(impulsePixelsPerSecond) || impulsePixelsPerSecond <= 0f)
        {
            return;
        }

        var densityScale = EvaluateDensityScale(Density);
        var motionScale = ReducedMotion ? 0.35f : 1.0f;
        _kickSpring.AddImpulse(
            directionX,
            directionY,
            impulsePixelsPerSecond * densityScale * motionScale,
            stiffnessOmega,
            maxOffsetPx);
    }

    /// <summary>
    ///     触发一次即时像素位移方向冲击（零帧延迟直接推动镜头回弹弹簧，随后按临界阻尼平滑无超调复位），
    ///     自动受 <see cref="DensityAttenuationCurve" />、<see cref="ReducedMotion" /> 与 <see cref="ScreenShakeScale" /> 约束。
    /// </summary>
    /// <param name="directionX">冲击方向 X 分量。</param>
    /// <param name="directionY">冲击方向 Y 分量。</param>
    /// <param name="displacementPixels">瞬时像素位移幅值（正数有效）。</param>
    /// <param name="stiffnessOmega">临界阻尼自然角频率（弧度/秒，默认 <c>28f</c>）。</param>
    /// <param name="maxOffsetPx">最大允许方向偏移像素幅值（默认 <c>24f</c>）。</param>
    /// <param name="suppressWhenReducedMotion">
    ///     为 <see langword="true" /> 时在 <see cref="ReducedMotion" /> 模式下完全跳过即时冲击；
    ///     为 <see langword="false" /> 时按 <c>0.35x</c> 柔化保留轻微位移反馈。
    /// </param>
    public void RequestImmediateKick(
        float directionX,
        float directionY,
        float displacementPixels,
        float stiffnessOmega = 28f,
        float maxOffsetPx = 24f,
        bool suppressWhenReducedMotion = true)
    {
        if (_screenShakeScale <= 0f || !float.IsFinite(displacementPixels) || displacementPixels <= 0f)
        {
            return;
        }

        if (ReducedMotion && suppressWhenReducedMotion)
        {
            return;
        }

        var densityScale = EvaluateDensityScale(Density);
        var motionScale = ReducedMotion ? 0.35f : 1.0f;
        _kickSpring.AddDisplacement(
            directionX,
            directionY,
            displacementPixels * densityScale * motionScale,
            stiffnessOmega,
            maxOffsetPx);
    }

    /// <summary>
    ///     触发一次打击反馈事件：记录反馈密度事件、按当前拥挤度缩放叠加震屏创伤，并按需请求顿帧。
    /// </summary>
    /// <param name="traumaAmount">期望叠加的镜头创伤值（<c>0..1</c>）。</param>
    /// <param name="hitstopSeconds">可选顿帧时长（秒）。</param>
    /// <param name="hitstopTimeScale">顿帧期间的时间缩放。</param>
    /// <param name="eventWeight">计入反馈拥挤度窗口的事件权重。</param>
    public void TriggerImpact(
        float traumaAmount,
        double hitstopSeconds,
        float hitstopTimeScale,
        int eventWeight) =>
        TriggerImpact(traumaAmount, hitstopSeconds, hitstopTimeScale, eventWeight, maxTraumaCap: null);

    /// <summary>
    ///     触发一次打击反馈事件：记录反馈密度事件、按当前拥挤度缩放叠加震屏创伤（可选受 <paramref name="maxTraumaCap" /> 上限约束），
    ///     并在 <see cref="HitstopEnabled" /> 开启时按需请求顿帧。
    /// </summary>
    /// <param name="traumaAmount">期望叠加的镜头创伤值（<c>0..1</c>）。</param>
    /// <param name="hitstopSeconds">可选顿帧时长（秒，默认 <c>0</c> 不触发顿帧）。</param>
    /// <param name="hitstopTimeScale">顿帧期间的时间缩放（默认 <c>0f</c> 完全静止）。</param>
    /// <param name="eventWeight">计入反馈拥挤度窗口的事件权重（默认 <c>1</c>）。</param>
    /// <param name="maxTraumaCap">
    ///     可选本次打击允许推升的最高创伤上限（<c>[0, 1]</c>）；若当前创伤已高于该上限，则本次打击不会额外推高也不会降低现有创伤。
    /// </param>
    public void TriggerImpact(
        float traumaAmount,
        double hitstopSeconds = 0.0,
        float hitstopTimeScale = 0f,
        int eventWeight = 1,
        float? maxTraumaCap = null)
    {
        if (eventWeight > 0)
        {
            _density.RecordEvents(eventWeight);
        }

        // 高密场景下自动按默认或自定义衰减曲线柔和压低单次创伤增量，避免满屏震动失控。
        var densityScale = EvaluateDensityScale(Density);
        if (traumaAmount > 0f && float.IsFinite(traumaAmount) && _screenShakeScale > 0f)
        {
            if (maxTraumaCap.HasValue)
            {
                var cap = float.IsFinite(maxTraumaCap.Value) ? Math.Clamp(maxTraumaCap.Value, 0f, 1f) : 1f;
                var headroom = MathF.Max(0f, cap - _trauma.Trauma);
                var cappedDelta = MathF.Min(traumaAmount * densityScale, headroom);
                if (cappedDelta > 0f)
                {
                    _trauma.AddTrauma(cappedDelta, ReducedMotion, densityScale: 1f);
                }
            }
            else
            {
                _trauma.AddTrauma(traumaAmount, ReducedMotion, densityScale);
            }
        }

        if (HitstopEnabled && hitstopSeconds > 0.0)
        {
            _hitstop.Request(hitstopSeconds, hitstopTimeScale, ReducedMotion);
        }
    }

    /// <summary>以未缩放真实帧时间推进顿帧、震屏、方向弹簧与拥挤度控制器并返回综合帧结果。</summary>
    /// <param name="unscaledDeltaSeconds">真实帧时间增量（秒）。</param>
    /// <param name="activeEntityCount">当前视野内活跃实体数量。</param>
    /// <returns>包含缩放后模拟增量、镜头震动采样与拥挤度的结果。</returns>
    public CombatFeelFrameResult Step(double unscaledDeltaSeconds, int activeEntityCount = 0) =>
        Step(unscaledDeltaSeconds, activeEntityCount, externalDensity: null);

    /// <summary>
    ///     以未缩放真实帧时间与可选外部拥挤度输入推进顿帧、震屏、临界阻尼方向弹簧与拥挤度控制器，
    ///     同时更新非破坏性只读快照 <see cref="LastFrameResult" />。
    /// </summary>
    /// <param name="unscaledDeltaSeconds">真实帧时间增量（秒）。</param>
    /// <param name="activeEntityCount">当前视野内活跃实体数量。</param>
    /// <param name="externalDensity">可选外部归一化拥挤度（<c>[0, 1]</c>；非空时与内部密度控制器取较大值作为本帧生效密度）。</param>
    /// <returns>包含缩放后模拟增量、合并方向回弹后的镜头震动采样与生效拥挤度的结果。</returns>
    public CombatFeelFrameResult Step(double unscaledDeltaSeconds, int activeEntityCount, float? externalDensity)
    {
        var governorDensity = _density.Step(unscaledDeltaSeconds, activeEntityCount);
        _externalDensity = externalDensity.HasValue && float.IsFinite(externalDensity.Value)
            ? Math.Clamp(externalDensity.Value, 0f, 1f)
            : 0f;
        var currentDensity = MathF.Max(governorDensity, _externalDensity);

        var hitstopStep = _hitstop.Step(unscaledDeltaSeconds);
        var rawShake = _trauma.Step(unscaledDeltaSeconds);
        var (kickX, kickY) = _kickSpring.Step(unscaledDeltaSeconds);
        var scaledShake = new CameraShakeSample(
            (rawShake.OffsetX + kickX) * _screenShakeScale,
            (rawShake.OffsetY + kickY) * _screenShakeScale,
            rawShake.RotationRadians * _screenShakeScale,
            rawShake.Trauma);

        var result = new CombatFeelFrameResult(
            hitstopStep.EffectiveTimeScale,
            hitstopStep.ScaledDeltaSeconds,
            hitstopStep.IsHitstopActive,
            scaledShake,
            currentDensity);
        _lastFrameResult = result;
        return result;
    }

    /// <summary>重置顿帧、镜头震动、方向回弹弹簧、拥挤度与最近帧结果快照。</summary>
    public void Reset()
    {
        _hitstop.Reset();
        _trauma.Reset();
        _density.Reset();
        _kickSpring.Reset();
        _externalDensity = 0f;
        _lastFrameResult = DefaultFrameResult;
    }
}
