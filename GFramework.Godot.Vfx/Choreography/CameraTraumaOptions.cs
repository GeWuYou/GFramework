// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Vfx.Choreography;

/// <summary>
///     配置 <see cref="CameraTraumaController" /> 的最大位移、最大倾角、衰减速率与振荡频率。
/// </summary>
public sealed class CameraTraumaOptions
{
    /// <summary>
    ///     获取或设置满创伤时的最大水平位移（像素），默认 <c>14f</c>。
    /// </summary>
    public float MaxOffsetX { get; set; } = 14f;

    /// <summary>
    ///     获取或设置满创伤时的最大垂直位移（像素），默认 <c>12f</c>。
    /// </summary>
    public float MaxOffsetY { get; set; } = 12f;

    /// <summary>
    ///     获取或设置满创伤时的最大旋转弧度，默认 <c>0.03f</c>。
    /// </summary>
    public float MaxRotationRadians { get; set; } = 0.03f;

    /// <summary>
    ///     获取或设置创伤值每秒线性衰减速度，默认 <c>2.2f</c>。
    /// </summary>
    public float DecayPerSecond { get; set; } = 2.2f;

    /// <summary>
    ///     获取或设置无障碍减少动态模式下的振幅缩放倍率（<c>[0, 1]</c>），默认 <c>0.2f</c>。
    /// </summary>
    public float ReducedMotionScale { get; set; } = 0.2f;

    /// <summary>
    ///     获取或设置确定性高频震荡基频（Hz），默认 <c>22f</c>。
    /// </summary>
    public float FrequencyHz { get; set; } = 22f;

    /// <summary>
    ///     校验各项震屏配置参数合法性。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentOutOfRangeException">任一参数非法或非有限时抛出。</exception>
    public void Validate(string paramName = "options")
    {
        if (!float.IsFinite(MaxOffsetX) || MaxOffsetX < 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, MaxOffsetX, "MaxOffsetX must be finite and non-negative.");
        }

        if (!float.IsFinite(MaxOffsetY) || MaxOffsetY < 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, MaxOffsetY, "MaxOffsetY must be finite and non-negative.");
        }

        if (!float.IsFinite(MaxRotationRadians) || MaxRotationRadians < 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, MaxRotationRadians, "MaxRotationRadians must be finite and non-negative.");
        }

        if (!float.IsFinite(DecayPerSecond) || DecayPerSecond <= 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, DecayPerSecond, "DecayPerSecond must be a finite positive number.");
        }

        if (!float.IsFinite(ReducedMotionScale) || ReducedMotionScale < 0f || ReducedMotionScale > 1f)
        {
            throw new ArgumentOutOfRangeException(paramName, ReducedMotionScale, "ReducedMotionScale must be within [0, 1].");
        }

        if (!float.IsFinite(FrequencyHz) || FrequencyHz <= 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, FrequencyHz, "FrequencyHz must be a finite positive number.");
        }
    }
}
