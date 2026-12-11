// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     提供不依赖引擎原生的纯托管线性振幅与分贝（dB）换算辅助方法。
/// </summary>
internal static class AudioGainMath
{
    private const float SilenceGainEpsilon = 0.0005f;

    /// <summary>
    ///     将线性振幅转换为分贝值，并在接近零振幅时钳制到 <paramref name="silentDb" />。
    /// </summary>
    /// <param name="linearGain">线性振幅值。</param>
    /// <param name="silentDb">静音底噪分贝下限（dB）。</param>
    /// <returns>不低于 <paramref name="silentDb" /> 的分贝值。</returns>
    internal static float GainToDb(float linearGain, float silentDb)
    {
        if (!float.IsFinite(linearGain) || linearGain <= SilenceGainEpsilon)
        {
            return silentDb;
        }

        return MathF.Max(silentDb, 20f * MathF.Log10(linearGain));
    }

    /// <summary>
    ///     将分贝值转换为线性振幅，低于等于底噪阈值时归零。
    /// </summary>
    /// <param name="volumeDb">分贝值（dB）。</param>
    /// <param name="silentDb">静音底噪分贝下限（dB）。</param>
    /// <returns>非负线性振幅。</returns>
    internal static float DbToGain(float volumeDb, float silentDb)
    {
        if (!float.IsFinite(volumeDb) || volumeDb <= silentDb + 0.05f)
        {
            return 0f;
        }

        return MathF.Pow(10f, volumeDb / 20f);
    }

    /// <summary>
    ///     将任意有效分贝增益转换为线性振幅（不应用底噪归零）。
    /// </summary>
    /// <param name="gainDb">目标分贝增益（dB）。</param>
    /// <returns>对应的正线性振幅；非有限输入回退为 <c>1f</c>。</returns>
    internal static float DbToLinear(float gainDb)
    {
        return float.IsFinite(gainDb) ? MathF.Pow(10f, gainDb / 20f) : 1f;
    }

    /// <summary>
    ///     计算两个浮点值之间的线性插值。
    /// </summary>
    /// <param name="from">起始值。</param>
    /// <param name="to">目标值。</param>
    /// <param name="t">归一化插值进度（<c>0..1</c>）。</param>
    /// <returns>插值结果。</returns>
    internal static float Lerp(float from, float to, float t)
    {
        return from + ((to - from) * Math.Clamp(t, 0f, 1f));
    }

    /// <summary>
    ///     按最大步长将当前值平滑推进到目标值。
    /// </summary>
    /// <param name="current">当前值。</param>
    /// <param name="target">目标值。</param>
    /// <param name="maxDelta">单步允许的最大变化量。</param>
    /// <returns>推进后的值。</returns>
    internal static float MoveToward(float current, float target, float maxDelta)
    {
        if (MathF.Abs(target - current) <= maxDelta)
        {
            return target;
        }

        return current + (MathF.Sign(target - current) * maxDelta);
    }
}
