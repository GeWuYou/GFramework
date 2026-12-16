// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     图层柔性摆动参数规范，控制形变模式、振幅、波频、整数周期倍率及发束散布度。
/// </summary>
public sealed class PortraitSwaySpec
{
    /// <summary>
    ///     获取或设置网格形变模式（默认 <see cref="PortraitDeformMode.Rigid" />）。
    /// </summary>
    public PortraitDeformMode Mode { get; set; } = PortraitDeformMode.Rigid;

    /// <summary>
    ///     获取或设置归一化摆动振幅（必须非负）。
    /// </summary>
    public float Amplitude
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置空间波频（必须非负，默认 <c>1f</c>）。
    /// </summary>
    public float WaveFreq { get; set; } = 1f;

    /// <summary>
    ///     获取或设置主循环内的整数周期倍率（必须 <c>&gt;= 1</c> 以保证无缝循环）。
    /// </summary>
    public int PeriodMult { get; set; } = 1;

    /// <summary>
    ///     获取或设置归一化相位偏移（<c>1.0</c> 表示一个完整周期）。
    /// </summary>
    public float PhaseOffset
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置主行波方向角（角度制）。
    /// </summary>
    public float DirectionDeg
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置高次谐波扰动不规则度（范围 <c>[0, 1]</c>）。
    /// </summary>
    public float Irregularity
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置发束横向相位散布系数（范围 <c>[0, 3]</c>，默认 <c>1f</c>）。
    /// </summary>
    public float StrandSpread { get; set; } = 1f;

    /// <summary>
    ///     校验摆动参数的枚举合法性与数值边界。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentOutOfRangeException">枚举值非法或数值越界时抛出。</exception>
    public void Validate(string paramName = "sway")
    {
        if (!Enum.IsDefined(Mode))
        {
            throw new ArgumentOutOfRangeException(paramName, "Unsupported PortraitDeformMode value.");
        }

        if (!float.IsFinite(Amplitude) || Amplitude < 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitSwaySpec.Amplitude must be finite and >= 0.");
        }

        if (!float.IsFinite(WaveFreq) || WaveFreq < 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitSwaySpec.WaveFreq must be finite and >= 0.");
        }

        if (PeriodMult < 1)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitSwaySpec.PeriodMult must be >= 1.");
        }

        if (!float.IsFinite(PhaseOffset) || !float.IsFinite(DirectionDeg))
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitSwaySpec.PhaseOffset and DirectionDeg must be finite.");
        }

        if (!float.IsFinite(Irregularity) || Irregularity < 0f || Irregularity > 1f)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitSwaySpec.Irregularity must lie within [0, 1].");
        }

        if (!float.IsFinite(StrandSpread) || StrandSpread < 0f || StrandSpread > 3f)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitSwaySpec.StrandSpread must lie within [0, 3].");
        }
    }
}
