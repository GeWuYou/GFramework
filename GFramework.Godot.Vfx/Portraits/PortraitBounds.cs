// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.InteropServices;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     归一化立绘图层包围盒（坐标范围 <c>[0, 1]</c>，要求 <c>X1 &gt; X0</c> 且 <c>Y1 &gt; Y0</c>）。
/// </summary>
/// <param name="X0">左边界归一化 X 坐标。</param>
/// <param name="Y0">上边界归一化 Y 坐标。</param>
/// <param name="X1">右边界归一化 X 坐标。</param>
/// <param name="Y1">下边界归一化 Y 坐标。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct PortraitBounds(float X0, float Y0, float X1, float Y1)
{
    /// <summary>
    ///     使用完整画布范围 <c>(0, 0, 1, 1)</c> 初始化包围盒。
    /// </summary>
    public PortraitBounds()
        : this(0f, 0f, 1f, 1f)
    {
    }

    /// <summary>
    ///     获取覆盖整幅画布的默认归一化包围盒 <c>(0, 0, 1, 1)</c>。
    /// </summary>
    public static PortraitBounds Full => new(0f, 0f, 1f, 1f);

    /// <summary>
    ///     校验包围盒边界是否为有限数、落在 <c>[0, 1]</c> 且满足正面积约束。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentOutOfRangeException">边界值非法或面积非正时抛出。</exception>
    public void Validate(string paramName = "bounds")
    {
        if (!float.IsFinite(X0) || !float.IsFinite(Y0) || !float.IsFinite(X1) || !float.IsFinite(Y1))
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitBounds coordinates must be finite numbers.");
        }

        if (X0 < 0f || X0 > 1f || Y0 < 0f || Y0 > 1f || X1 < 0f || X1 > 1f || Y1 < 0f || Y1 > 1f)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitBounds coordinates must lie within [0, 1].");
        }

        if (X1 <= X0 || Y1 <= Y0)
        {
            throw new ArgumentOutOfRangeException(paramName, "PortraitBounds requires X1 > X0 and Y1 > Y0.");
        }
    }
}
