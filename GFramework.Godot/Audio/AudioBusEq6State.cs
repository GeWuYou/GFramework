// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管 6 段均衡器（<c>AudioEffectEQ6</c>）平滑插值状态机：
///     管理 6 个频段（32 Hz / 100 Hz / 320 Hz / 1000 Hz / 3200 Hz / 10000 Hz）的当前与目标分贝增益，
///     所有频段均回归平直（<c>0 dB</c>）时自动旁路以保持零开销干声路径。
/// </summary>
public sealed class AudioBusEq6State
{
    /// <summary>6 段均衡器固定频段数量。</summary>
    public const int BandCount = 6;

    private const float MinGainDb = -60f;
    private const float MaxGainDb = 24f;

    private readonly float[] _current = new float[BandCount];
    private readonly float[] _target = new float[BandCount];

    /// <summary>初始化 6 段均衡器状态机。</summary>
    /// <param name="smoothingRate">指数平滑逼近速率（每秒，默认 <c>8.0f</c>）。</param>
    public AudioBusEq6State(float smoothingRate = 8.0f)
    {
        SmoothingRate = MathF.Max(0.1f, float.IsFinite(smoothingRate) ? smoothingRate : 8.0f);
    }

    /// <summary>获取指数平滑逼近速率。</summary>
    public float SmoothingRate
    {
        get;
    }

    /// <summary>获取是否应启用 6 段均衡器效果（任一频段绝对增益超过 <c>0.05 dB</c> 时启用）。</summary>
    public bool ShouldEnableEffect
    {
        get
        {
            for (var i = 0; i < BandCount; i++)
            {
                if (MathF.Abs(_current[i]) > 0.05f)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>获取指定频段的当前生效分贝增益。</summary>
    /// <param name="bandIndex">频段索引（<c>0..5</c>）。</param>
    /// <returns>当前增益（dB）。</returns>
    public float GetBandGainDb(int bandIndex)
    {
        ValidateBandIndex(bandIndex);
        return _current[bandIndex];
    }

    /// <summary>获取指定频段的目标分贝增益。</summary>
    /// <param name="bandIndex">频段索引（<c>0..5</c>）。</param>
    /// <returns>目标增益（dB）。</returns>
    public float GetTargetBandGainDb(int bandIndex)
    {
        ValidateBandIndex(bandIndex);
        return _target[bandIndex];
    }

    /// <summary>设置单个频段的目标增益（夹取至 <c>[-60, 24]</c> dB）。</summary>
    /// <param name="bandIndex">频段索引（<c>0..5</c>）。</param>
    /// <param name="gainDb">目标增益（dB）。</param>
    public void SetBandGainDb(int bandIndex, float gainDb)
    {
        ValidateBandIndex(bandIndex);
        _target[bandIndex] = ClampGain(gainDb);
    }

    /// <summary>一次性设置全部 6 个频段的目标增益（dB）。</summary>
    /// <param name="gainsDb">长度必须为 <see cref="BandCount" /> 的频段增益切片。</param>
    /// <exception cref="ArgumentException">切片长度不等于 6 时抛出。</exception>
    public void SetBandGainsDb(ReadOnlySpan<float> gainsDb)
    {
        if (gainsDb.Length != BandCount)
        {
            throw new ArgumentException($"EQ6 requires exactly {BandCount} band gain values.", nameof(gainsDb));
        }

        for (var i = 0; i < BandCount; i++)
        {
            _target[i] = ClampGain(gainsDb[i]);
        }
    }

    /// <summary>将全部 6 个频段目标增益重置为平直（<c>0 dB</c>）。</summary>
    public void ResetFlat()
    {
        Array.Clear(_target);
    }

    /// <summary>立即将全部频段当前增益跳转至目标值。</summary>
    public void SnapToTarget()
    {
        Array.Copy(_target, _current, BandCount);
    }

    /// <summary>按帧增量平滑推进全部 6 个频段增益。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>任意频段发生有效变化时返回 <see langword="true" />。</returns>
    public bool Update(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds <= 0f)
        {
            return false;
        }

        var factor = 1f - MathF.Exp(-SmoothingRate * deltaSeconds);
        var changed = false;
        for (var i = 0; i < BandCount; i++)
        {
            var diff = _target[i] - _current[i];
            if (MathF.Abs(diff) <= 0.02f)
            {
                if (_current[i] != _target[i])
                {
                    _current[i] = _target[i];
                    changed = true;
                }

                continue;
            }

            _current[i] += diff * factor;
            changed = true;
        }

        return changed;
    }

    private static float ClampGain(float gainDb) =>
        Math.Clamp(float.IsFinite(gainDb) ? gainDb : 0f, MinGainDb, MaxGainDb);

    private static void ValidateBandIndex(int bandIndex)
    {
        if ((uint)bandIndex >= BandCount)
        {
            throw new ArgumentOutOfRangeException(nameof(bandIndex), bandIndex, $"Band index must be within [0, {BandCount - 1}].");
        }
    }
}
