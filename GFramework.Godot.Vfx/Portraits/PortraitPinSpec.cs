// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.InteropServices;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     图层锚定骨骼/钉点定义：由根点 <c>(X0, Y0)</c> 指向末端 <c>(X1, Y1)</c>，并指定完全锁定半径与过渡影响半径。
/// </summary>
/// <param name="X0">锚定根点归一化 X 坐标。</param>
/// <param name="Y0">锚定根点归一化 Y 坐标。</param>
/// <param name="X1">锚定轴向末端归一化 X 坐标。</param>
/// <param name="Y1">锚定轴向末端归一化 Y 坐标。</param>
/// <param name="FixedRadius">根部完全锁定半径（归一化距离，默认 <c>0.05f</c>）。</param>
/// <param name="InfluenceRadius">平滑过渡至满权重的影响半径（归一化距离，默认 <c>0.25f</c>）。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct PortraitPinSpec(
    float X0,
    float Y0,
    float X1,
    float Y1,
    float FixedRadius = 0.05f,
    float InfluenceRadius = 0.25f)
{
    /// <summary>
    ///     校验锚点坐标与半径参数的有限性与顺序约束。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentOutOfRangeException">任意字段非有限、半径为负或 <c>InfluenceRadius &lt; FixedRadius</c> 时抛出。</exception>
    public void Validate(string paramName = "pin")
    {
        if (!float.IsFinite(X0) || !float.IsFinite(Y0) || !float.IsFinite(X1) || !float.IsFinite(Y1))
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitPinSpec coordinates must be finite numbers.");
        }

        if (!float.IsFinite(FixedRadius) || !float.IsFinite(InfluenceRadius) || FixedRadius < 0f || InfluenceRadius < FixedRadius)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                "PortraitPinSpec requires finite FixedRadius >= 0 and InfluenceRadius >= FixedRadius.");
        }
    }
}
