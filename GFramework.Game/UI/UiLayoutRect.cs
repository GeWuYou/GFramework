// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Game.UI;

/// <summary>
///     纯托管二维布局矩形值类型（无引擎依赖，供无头 UI 布局求解器复用）。
/// </summary>
/// <param name="X">左上角 X 坐标。</param>
/// <param name="Y">左上角 Y 坐标。</param>
/// <param name="Width">宽度。</param>
/// <param name="Height">高度。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct UiLayoutRect(float X, float Y, float Width, float Height)
{
    /// <summary>获取右边界 X 坐标。</summary>
    public float Right => X + Width;

    /// <summary>获取底边界 Y 坐标。</summary>
    public float Bottom => Y + Height;

    /// <summary>获取矩形是否为空或非正面积。</summary>
    public bool IsEmpty => !float.IsFinite(Width) || !float.IsFinite(Height) || Width <= 0f || Height <= 0f;

    /// <summary>判断当前矩形是否与另一个矩形存在正面积交集。</summary>
    /// <param name="other">另一个布局矩形。</param>
    /// <returns>相交且交集面积大于 0 时返回 <see langword="true" />。</returns>
    public bool Intersects(UiLayoutRect other) => IntersectionArea(other) > 0f;

    /// <summary>计算当前矩形与另一个矩形的交集面积。</summary>
    /// <param name="other">另一个布局矩形。</param>
    /// <returns>非负交集面积（像素平方）。</returns>
    public float IntersectionArea(UiLayoutRect other)
    {
        if (IsEmpty || other.IsEmpty)
        {
            return 0f;
        }

        var left = MathF.Max(X, other.X);
        var top = MathF.Max(Y, other.Y);
        var right = MathF.Min(Right, other.Right);
        var bottom = MathF.Min(Bottom, other.Bottom);
        if (right <= left || bottom <= top)
        {
            return 0f;
        }

        return (right - left) * (bottom - top);
    }
}
