// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管音频总线增益闪避（Ducking）平滑插值状态机（驱动 <c>AudioEffectAmplify</c> 音量衰减，
///     适用于语音播报、过场或大招触发时压低背景音乐音量，回归 0 dB 时自动旁路）。
/// </summary>
public sealed class AudioBusDuckingState
{
    private const float MinGainDb = -80f;
    private const float MaxGainDb = 24f;

    /// <summary>初始化总线增益闪避状态机。</summary>
    /// <param name="smoothingRate">指数平滑逼近速率（每秒，默认 <c>10.0f</c>）。</param>
    public AudioBusDuckingState(float smoothingRate = 10.0f)
    {
        SmoothingRate = MathF.Max(0.1f, float.IsFinite(smoothingRate) ? smoothingRate : 10.0f);
    }

    /// <summary>获取指数平滑逼近速率。</summary>
    public float SmoothingRate
    {
        get;
    }

    /// <summary>获取当前生效增益（dB，常规态为 <c>0f</c>）。</summary>
    public float CurrentGainDb
    {
        get;
        private set;
    }

    /// <summary>获取目标增益（dB）。</summary>
    public float TargetGainDb
    {
        get;
        private set;
    }

    /// <summary>获取是否应启用放大/衰减效果（增益偏离 <c>0 dB</c> 超过 <c>0.05 dB</c> 时启用，否则旁路）。</summary>
    public bool ShouldEnableEffect => MathF.Abs(CurrentGainDb) > 0.05f;

    /// <summary>设置自定义目标增益（dB，夹取至 <c>[-80, 24]</c>）。</summary>
    /// <param name="gainDb">目标增益分贝值。</param>
    public void SetTargetGainDb(float gainDb) =>
        TargetGainDb = Math.Clamp(float.IsFinite(gainDb) ? gainDb : 0f, MinGainDb, MaxGainDb);

    /// <summary>切换标准闪避状态。</summary>
    /// <param name="ducked">为 <see langword="true" /> 时压低至 <paramref name="duckGainDb" />，否则恢复至 <c>0 dB</c>。</param>
    /// <param name="duckGainDb">闪避目标分贝偏移（默认 <c>-6.0f</c> dB）。</param>
    public void SetDucked(bool ducked, float duckGainDb = -6.0f) =>
        SetTargetGainDb(ducked ? duckGainDb : 0f);

    /// <summary>立即跳转至目标增益而不经过插值过渡。</summary>
    public void SnapToTarget() => CurrentGainDb = TargetGainDb;

    /// <summary>按帧增量平滑推进当前增益。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>增益发生有效变化时返回 <see langword="true" />。</returns>
    public bool Update(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds <= 0f)
        {
            return false;
        }

        var diff = TargetGainDb - CurrentGainDb;
        if (MathF.Abs(diff) <= 0.02f)
        {
            if (CurrentGainDb == TargetGainDb)
            {
                return false;
            }

            CurrentGainDb = TargetGainDb;
            return true;
        }

        var factor = 1f - MathF.Exp(-SmoothingRate * deltaSeconds);
        CurrentGainDb += diff * factor;
        return true;
    }
}
