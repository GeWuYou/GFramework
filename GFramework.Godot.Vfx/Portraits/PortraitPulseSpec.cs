// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     图层周期透明度脉冲规范，常用于自发光与呼吸微光图层。
/// </summary>
public sealed class PortraitPulseSpec
{
    /// <summary>
    ///     获取或设置最低透明度（范围 <c>[0, 1]</c>，默认 <c>0.5f</c>）。
    /// </summary>
    public float MinOpacity { get; set; } = 0.5f;

    /// <summary>
    ///     获取或设置最高透明度（范围 <c>[0, 1]</c> 且不得小于 <see cref="MinOpacity" />，默认 <c>1f</c>）。
    /// </summary>
    public float MaxOpacity { get; set; } = 1f;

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
    ///     校验脉冲透明度上下限与周期倍率合法性。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentOutOfRangeException">透明度越界、上下限倒置或周期倍率小于 1 时抛出。</exception>
    public void Validate(string paramName = "pulse")
    {
        if (!float.IsFinite(MinOpacity) || !float.IsFinite(MaxOpacity) ||
            MinOpacity < 0f || MinOpacity > 1f ||
            MaxOpacity < 0f || MaxOpacity > 1f ||
            MaxOpacity < MinOpacity)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                "PortraitPulseSpec requires 0 <= MinOpacity <= MaxOpacity <= 1.");
        }

        if (PeriodMult < 1)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitPulseSpec.PeriodMult must be >= 1.");
        }

        if (!float.IsFinite(PhaseOffset))
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitPulseSpec.PhaseOffset must be finite.");
        }
    }
}
