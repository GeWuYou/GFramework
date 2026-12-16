// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.InteropServices;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     归一化眼部椭圆区域描述，用于眨眼叠层的区域定位与校验。
/// </summary>
/// <param name="Cx">椭圆中心归一化 X 坐标。</param>
/// <param name="Cy">椭圆中心归一化 Y 坐标。</param>
/// <param name="Rx">椭圆水平半轴（必须为正数）。</param>
/// <param name="Ry">椭圆垂直半轴（必须为正数）。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct PortraitEyeEllipse(float Cx, float Cy, float Rx, float Ry)
{
    /// <summary>
    ///     校验眼部椭圆中心与半轴参数合法性。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentOutOfRangeException">坐标非有限或半轴非正时抛出。</exception>
    public void Validate(string paramName = "eyeEllipse")
    {
        if (!float.IsFinite(Cx) || !float.IsFinite(Cy) || !float.IsFinite(Rx) || !float.IsFinite(Ry))
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitEyeEllipse coordinates and radii must be finite.");
        }

        if (Rx <= 0f || Ry <= 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitEyeEllipse requires Rx > 0 and Ry > 0.");
        }
    }
}
