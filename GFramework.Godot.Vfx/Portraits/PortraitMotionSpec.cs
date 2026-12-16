// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     图层刚性/半刚性周期运动规范，支持绕锚定根点的钟摆旋转与轻微垂直漂浮。
/// </summary>
public sealed class PortraitMotionSpec
{
    /// <summary>
    ///     获取或设置钟摆最大摆角（角度制）。
    /// </summary>
    public float PendulumDeg
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置主循环内的整数周期倍率（必须 <c>&gt;= 1</c>）。
    /// </summary>
    public int PeriodMult { get; set; } = 1;

    /// <summary>
    ///     获取或设置归一化相位偏移。
    /// </summary>
    public float PhaseOffset
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置是否启用轻微垂直悬浮位移。
    /// </summary>
    public bool FloatEnabled
    {
        get; set;
    }

    /// <summary>
    ///     校验运动参数的数值合法性。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentOutOfRangeException">摆角、相位偏移非有限或周期倍率小于 1 时抛出。</exception>
    public void Validate(string paramName = "motion")
    {
        if (!float.IsFinite(PendulumDeg) || !float.IsFinite(PhaseOffset))
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitMotionSpec.PendulumDeg and PhaseOffset must be finite.");
        }

        if (PeriodMult < 1)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitMotionSpec.PeriodMult must be >= 1.");
        }
    }
}
