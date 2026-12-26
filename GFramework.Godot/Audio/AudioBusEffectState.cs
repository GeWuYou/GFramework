// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管音频总线滤波/闷音效果平滑插值状态机（适用于暂停、水下、受击耳鸣等低通滤波过渡）。
/// </summary>
public sealed class AudioBusEffectState
{
    private const float MinCutoffHz = 200f;
    private const float MaxCutoffHz = 20500f;

    /// <summary>初始化总线低通滤波状态机。</summary>
    /// <param name="openCutoffHz">常规未启用闷音时的截止频率（Hz，默认 <c>20500f</c>）。</param>
    /// <param name="muffledCutoffHz">闷音目标截止频率（Hz，默认 <c>1100f</c>）。</param>
    /// <param name="smoothingRate">指数逼近速率（每秒，默认 <c>8.0f</c>）。</param>
    public AudioBusEffectState(float openCutoffHz = 20500f, float muffledCutoffHz = 1100f, float smoothingRate = 8.0f)
    {
        OpenCutoffHz = Math.Clamp(float.IsFinite(openCutoffHz) ? openCutoffHz : MaxCutoffHz, MinCutoffHz, MaxCutoffHz);
        MuffledCutoffHz = Math.Clamp(float.IsFinite(muffledCutoffHz) ? muffledCutoffHz : 1100f, MinCutoffHz, OpenCutoffHz);
        SmoothingRate = MathF.Max(0.1f, float.IsFinite(smoothingRate) ? smoothingRate : 8.0f);
        CurrentCutoffHz = OpenCutoffHz;
        TargetCutoffHz = OpenCutoffHz;
    }

    /// <summary>获取常规未闷音截止频率（Hz）。</summary>
    public float OpenCutoffHz
    {
        get;
    }

    /// <summary>获取闷音目标截止频率（Hz）。</summary>
    public float MuffledCutoffHz
    {
        get;
    }

    /// <summary>获取指数平滑逼近速率。</summary>
    public float SmoothingRate
    {
        get;
    }

    /// <summary>获取当前生效截止频率（Hz）。</summary>
    public float CurrentCutoffHz
    {
        get; private set;
    }

    /// <summary>获取当前目标截止频率（Hz）。</summary>
    public float TargetCutoffHz
    {
        get; private set;
    }

    /// <summary>获取效果是否应处于启用状态（当前截止频率显著低于开放频率）。</summary>
    public bool ShouldEnableEffect => CurrentCutoffHz < OpenCutoffHz - 25f;

    /// <summary>切换标准闷音态（例如游戏暂停或进入菜单）。</summary>
    /// <param name="muffled">是否启用闷音。</param>
    public void SetMuffled(bool muffled) => TargetCutoffHz = muffled ? MuffledCutoffHz : OpenCutoffHz;

    /// <summary>设置自定义目标截止频率（Hz）。</summary>
    /// <param name="cutoffHz">目标截止频率（夹取至 <c>[200, 20500]</c>）。</param>
    public void SetTargetCutoffHz(float cutoffHz) =>
        TargetCutoffHz = Math.Clamp(float.IsFinite(cutoffHz) ? cutoffHz : OpenCutoffHz, MinCutoffHz, MaxCutoffHz);

    /// <summary>立即跳转至目标截止频率而不经过过渡插值。</summary>
    public void SnapToTarget() => CurrentCutoffHz = TargetCutoffHz;

    /// <summary>按帧增量平滑推进截止频率。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>频率发生有效变化时返回 <see langword="true" />。</returns>
    public bool Update(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds <= 0f)
        {
            return false;
        }

        var diff = TargetCutoffHz - CurrentCutoffHz;
        if (MathF.Abs(diff) <= 1f)
        {
            if (CurrentCutoffHz == TargetCutoffHz)
            {
                return false;
            }

            CurrentCutoffHz = TargetCutoffHz;
            return true;
        }

        var factor = 1f - MathF.Exp(-SmoothingRate * deltaSeconds);
        CurrentCutoffHz += diff * factor;
        return true;
    }
}
