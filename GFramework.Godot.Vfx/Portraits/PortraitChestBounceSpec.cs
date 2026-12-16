// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     局部高斯呼吸起伏与轻微垂向惯性微弹规范，通过以 <see cref="Cx" />、<see cref="Cy" /> 为中心、
///     以 <see cref="Rx" />、<see cref="Ry" /> 为衰减半轴的高斯权重快速平滑衰减，显著降低对肩颈与外轮廓的牵连。
/// </summary>
public sealed class PortraitChestBounceSpec
{
    /// <summary>
    ///     获取或设置高斯影响区中心归一化 X 坐标（默认 <c>0.5f</c>）。
    /// </summary>
    public float Cx { get; set; } = 0.5f;

    /// <summary>
    ///     获取或设置高斯影响区中心归一化 Y 坐标（默认 <c>0.5f</c>）。
    /// </summary>
    public float Cy { get; set; } = 0.5f;

    /// <summary>
    ///     获取或设置高斯椭圆水平半轴（必须为正数，默认 <c>0.08f</c>）。
    /// </summary>
    public float Rx { get; set; } = 0.08f;

    /// <summary>
    ///     获取或设置高斯椭圆垂直半轴（必须为正数，默认 <c>0.06f</c>）。
    /// </summary>
    public float Ry { get; set; } = 0.06f;

    /// <summary>
    ///     获取或设置呼吸垂直抬升振幅（归一化画布坐标）。
    /// </summary>
    public float BreathLift
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置二次谐波微弹振幅（归一化画布坐标）。
    /// </summary>
    public float JiggleAmp
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置呼吸径向扩张系数（设为 <c>0f</c> 时不产生任何径向膨胀）。
    /// </summary>
    public float BreathSwell
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置主循环内的整数周期倍率（必须 <c>&gt;= 1</c>）。
    /// </summary>
    public int PeriodMult { get; set; } = 1;

    /// <summary>
    ///     校验高斯呼吸参数的有限性与正半轴约束。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentOutOfRangeException">任意浮点非有限、半轴非正或周期倍率小于 1 时抛出。</exception>
    public void Validate(string paramName = "chestBounce")
    {
        if (!float.IsFinite(Cx) || !float.IsFinite(Cy) ||
            !float.IsFinite(Rx) || !float.IsFinite(Ry) ||
            !float.IsFinite(BreathLift) || !float.IsFinite(JiggleAmp) || !float.IsFinite(BreathSwell))
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitChestBounceSpec numeric fields must be finite.");
        }

        if (Rx <= 0f || Ry <= 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitChestBounceSpec requires Rx > 0 and Ry > 0.");
        }

        if (PeriodMult < 1)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitChestBounceSpec.PeriodMult must be >= 1.");
        }
    }
}
