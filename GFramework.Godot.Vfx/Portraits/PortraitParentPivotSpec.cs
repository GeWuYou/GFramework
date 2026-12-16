// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.InteropServices;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     父级联动枢轴规范：使子图层整体跟随父部件枢轴做刚性钟摆旋转。
/// </summary>
/// <param name="X">父级枢轴归一化 X 坐标。</param>
/// <param name="Y">父级枢轴归一化 Y 坐标。</param>
/// <param name="PendulumDeg">父级钟摆最大摆角（角度制）。</param>
/// <param name="PeriodMult">主循环内的整数周期倍率（必须 <c>&gt;= 1</c>）。</param>
/// <param name="PhaseOffset">归一化相位偏移。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct PortraitParentPivotSpec(
    float X,
    float Y,
    float PendulumDeg,
    int PeriodMult = 1,
    float PhaseOffset = 0f)
{
    /// <summary>
    ///     校验父级枢轴坐标、摆角与周期倍率合法性。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentOutOfRangeException">任意浮点值非有限或 <c>PeriodMult &lt; 1</c> 时抛出。</exception>
    public void Validate(string paramName = "parentPivot")
    {
        if (!float.IsFinite(X) || !float.IsFinite(Y) || !float.IsFinite(PendulumDeg) || !float.IsFinite(PhaseOffset))
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitParentPivotSpec numeric fields must be finite.");
        }

        if (PeriodMult < 1)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitParentPivotSpec.PeriodMult must be >= 1.");
        }
    }
}
