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
    private readonly HitstopController _hitstop = hitstop ?? new HitstopController();
    private readonly CameraTraumaController _trauma = trauma ?? new CameraTraumaController();
    private readonly FeedbackDensityGovernor _density = density ?? new FeedbackDensityGovernor();
    private float _screenShakeScale = 1.0f;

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

    /// <summary>获取当前归一化反馈拥挤度（<c>[0, 1]</c>）。</summary>
    public float Density => _density.Density;

    /// <summary>获取当前剩余镜头创伤值（<c>[0, 1]</c>）。</summary>
    public float Trauma => _trauma.Trauma;

    /// <summary>获取当前是否处于顿帧状态。</summary>
    public bool IsHitstopActive => _hitstop.IsActive;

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

        // 高密场景下自动柔和衰减单次创伤增量，避免满屏震动失控。
        var densityScale = Math.Clamp(1.0f - (0.65f * _density.Density), 0.25f, 1.0f);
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

    /// <summary>以未缩放真实帧时间推进顿帧、震屏与拥挤度控制器并返回综合帧结果。</summary>
    /// <param name="unscaledDeltaSeconds">真实帧时间增量（秒）。</param>
    /// <param name="activeEntityCount">当前视野内活跃实体数量。</param>
    /// <returns>包含缩放后模拟增量、镜头震动采样与拥挤度的结果。</returns>
    public CombatFeelFrameResult Step(double unscaledDeltaSeconds, int activeEntityCount = 0)
    {
        var currentDensity = _density.Step(unscaledDeltaSeconds, activeEntityCount);
        var hitstopStep = _hitstop.Step(unscaledDeltaSeconds);
        var rawShake = _trauma.Step(unscaledDeltaSeconds);
        var scaledShake = new CameraShakeSample(
            rawShake.OffsetX * _screenShakeScale,
            rawShake.OffsetY * _screenShakeScale,
            rawShake.RotationRadians * _screenShakeScale,
            rawShake.Trauma);

        return new CombatFeelFrameResult(
            hitstopStep.EffectiveTimeScale,
            hitstopStep.ScaledDeltaSeconds,
            hitstopStep.IsHitstopActive,
            scaledShake,
            currentDensity);
    }

    /// <summary>重置顿帧、镜头震动与拥挤度状态。</summary>
    public void Reset()
    {
        _hitstop.Reset();
        _trauma.Reset();
        _density.Reset();
    }
}
