// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     金属/晶面扫光着色器参数规范，对应立绘扫光材质的 uniform 契约。
/// </summary>
public sealed class PortraitGlintSpec
{
    /// <summary>
    ///     获取或设置扫光高光强度（范围 <c>[0, 2]</c>，默认 <c>0.6f</c>）。
    /// </summary>
    public float Strength { get; set; } = 0.6f;

    /// <summary>
    ///     获取或设置暗部提亮补偿（范围 <c>[0, 1]</c>，默认 <c>0.25f</c>）。
    /// </summary>
    public float DarkBoost { get; set; } = 0.25f;

    /// <summary>
    ///     获取或设置扫光方向向量 X 分量（默认 <c>0.75f</c>）。
    /// </summary>
    public float DirX { get; set; } = 0.75f;

    /// <summary>
    ///     获取或设置扫光方向向量 Y 分量（默认 <c>0.66f</c>）。
    /// </summary>
    public float DirY { get; set; } = 0.66f;

    /// <summary>
    ///     获取或设置扫光起始位置（默认 <c>-0.25f</c>）。
    /// </summary>
    public float SweepStart { get; set; } = -0.25f;

    /// <summary>
    ///     获取或设置扫光总行程跨度（必须为正数，默认 <c>1.5f</c>）。
    /// </summary>
    public float SweepSpan { get; set; } = 1.5f;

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
    ///     校验扫光强度、方向、跨度与周期倍率参数合法性。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentOutOfRangeException">参数越界、方向为零向量或周期倍率小于 1 时抛出。</exception>
    public void Validate(string paramName = "glint")
    {
        if (!float.IsFinite(Strength) || Strength < 0f || Strength > 2f)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitGlintSpec.Strength must lie within [0, 2].");
        }

        if (!float.IsFinite(DarkBoost) || DarkBoost < 0f || DarkBoost > 1f)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitGlintSpec.DarkBoost must lie within [0, 1].");
        }

        if (!float.IsFinite(DirX) || !float.IsFinite(DirY) || (DirX == 0f && DirY == 0f))
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitGlintSpec direction (DirX, DirY) must be a finite non-zero vector.");
        }

        if (!float.IsFinite(SweepStart) || !float.IsFinite(SweepSpan) || SweepSpan <= 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitGlintSpec requires finite SweepStart and SweepSpan > 0.");
        }

        if (PeriodMult < 1)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitGlintSpec.PeriodMult must be >= 1.");
        }

        if (!float.IsFinite(PhaseOffset))
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitGlintSpec.PhaseOffset must be finite.");
        }
    }
}
