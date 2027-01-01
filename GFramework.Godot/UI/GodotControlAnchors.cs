// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     原子化四角固定锚点辅助工具：一步同步写入全部四个锚点与偏移量，
///     彻底避免裸调用 <c>Control.SetAnchorsPreset</c> 遗留过期偏移量导致的控件坍缩或错位。
/// </summary>
public static class GodotControlAnchors
{
    /// <summary>计算锚定到左上角所需的锚点与偏移量（纯托管数学函数）。</summary>
    /// <param name="size">目标控件尺寸（宽高负值将钳制为 0）。</param>
    /// <param name="marginX">距左边缘水平留白（像素）。</param>
    /// <param name="marginY">距上边缘垂直留白（像素）。</param>
    /// <returns>完整锚点与偏移布局。</returns>
    public static ControlAnchorLayout ComputeTopLeft(Vector2 size, float marginX = 0f, float marginY = 0f)
    {
        var (w, h, mx, my) = Sanitize(size, marginX, marginY);
        return new ControlAnchorLayout(0f, 0f, 0f, 0f, mx, my, mx + w, my + h);
    }

    /// <summary>计算锚定到右上角所需的锚点与偏移量（纯托管数学函数）。</summary>
    /// <param name="size">目标控件尺寸（宽高负值将钳制为 0）。</param>
    /// <param name="marginX">距右边缘水平留白（像素）。</param>
    /// <param name="marginY">距上边缘垂直留白（像素）。</param>
    /// <returns>完整锚点与偏移布局。</returns>
    public static ControlAnchorLayout ComputeTopRight(Vector2 size, float marginX = 0f, float marginY = 0f)
    {
        var (w, h, mx, my) = Sanitize(size, marginX, marginY);
        return new ControlAnchorLayout(1f, 0f, 1f, 0f, -mx - w, my, -mx, my + h);
    }

    /// <summary>计算锚定到左下角所需的锚点与偏移量（纯托管数学函数）。</summary>
    /// <param name="size">目标控件尺寸（宽高负值将钳制为 0）。</param>
    /// <param name="marginX">距左边缘水平留白（像素）。</param>
    /// <param name="marginY">距下边缘垂直留白（像素）。</param>
    /// <returns>完整锚点与偏移布局。</returns>
    public static ControlAnchorLayout ComputeBottomLeft(Vector2 size, float marginX = 0f, float marginY = 0f)
    {
        var (w, h, mx, my) = Sanitize(size, marginX, marginY);
        return new ControlAnchorLayout(0f, 1f, 0f, 1f, mx, -my - h, mx + w, -my);
    }

    /// <summary>计算锚定到右下角所需的锚点与偏移量（纯托管数学函数）。</summary>
    /// <param name="size">目标控件尺寸（宽高负值将钳制为 0）。</param>
    /// <param name="marginX">距右边缘水平留白（像素）。</param>
    /// <param name="marginY">距下边缘垂直留白（像素）。</param>
    /// <returns>完整锚点与偏移布局。</returns>
    public static ControlAnchorLayout ComputeBottomRight(Vector2 size, float marginX = 0f, float marginY = 0f)
    {
        var (w, h, mx, my) = Sanitize(size, marginX, marginY);
        return new ControlAnchorLayout(1f, 1f, 1f, 1f, -mx - w, -my - h, -mx, -my);
    }

    /// <summary>将控件原子锚定到父容器左上角并同步设置偏移量与增长方向。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="size">控件期望尺寸。</param>
    /// <param name="marginX">距左边缘留白（像素）。</param>
    /// <param name="marginY">距上边缘留白（像素）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control layout properties.")]
    public static void PinTopLeft(Control control, Vector2 size, float marginX = 0f, float marginY = 0f)
    {
        ArgumentNullException.ThrowIfNull(control);
        Apply(control, ComputeTopLeft(size, marginX, marginY), Control.GrowDirection.End, Control.GrowDirection.End);
    }

    /// <summary>将控件原子锚定到父容器右上角并同步设置偏移量与增长方向。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="size">控件期望尺寸。</param>
    /// <param name="marginX">距右边缘留白（像素）。</param>
    /// <param name="marginY">距上边缘留白（像素）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control layout properties.")]
    public static void PinTopRight(Control control, Vector2 size, float marginX = 0f, float marginY = 0f)
    {
        ArgumentNullException.ThrowIfNull(control);
        Apply(control, ComputeTopRight(size, marginX, marginY), Control.GrowDirection.Begin, Control.GrowDirection.End);
    }

    /// <summary>将控件原子锚定到父容器左下角并同步设置偏移量与增长方向。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="size">控件期望尺寸。</param>
    /// <param name="marginX">距左边缘留白（像素）。</param>
    /// <param name="marginY">距下边缘留白（像素）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control layout properties.")]
    public static void PinBottomLeft(Control control, Vector2 size, float marginX = 0f, float marginY = 0f)
    {
        ArgumentNullException.ThrowIfNull(control);
        Apply(control, ComputeBottomLeft(size, marginX, marginY), Control.GrowDirection.End, Control.GrowDirection.Begin);
    }

    /// <summary>将控件原子锚定到父容器右下角并同步设置偏移量与增长方向。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="size">控件期望尺寸。</param>
    /// <param name="marginX">距右边缘留白（像素）。</param>
    /// <param name="marginY">距下边缘留白（像素）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control layout properties.")]
    public static void PinBottomRight(Control control, Vector2 size, float marginX = 0f, float marginY = 0f)
    {
        ArgumentNullException.ThrowIfNull(control);
        Apply(control, ComputeBottomRight(size, marginX, marginY), Control.GrowDirection.Begin, Control.GrowDirection.Begin);
    }

    /// <summary>将控件尺寸规格化为非负有限像素尺寸（纯托管数学函数）。</summary>
    /// <param name="size">期望控件尺寸。</param>
    /// <returns>非负有限尺寸向量。</returns>
    public static Vector2 SanitizeSize(Vector2 size)
    {
        var (w, h, _, _) = Sanitize(size, 0f, 0f);
        return new Vector2(w, h);
    }

    /// <summary>将控件原子锚定到父容器左上角，并同步写入 <c>CustomMinimumSize</c> 与 <c>Size</c> 以防止 <c>ClipContents</c> 父容器在首帧前发生裁切。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="size">控件固定尺寸。</param>
    /// <param name="marginX">距左边缘留白（像素）。</param>
    /// <param name="marginY">距上边缘留白（像素）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control layout properties.")]
    public static void PinTopLeftFixed(Control control, Vector2 size, float marginX = 0f, float marginY = 0f)
    {
        ArgumentNullException.ThrowIfNull(control);
        ApplyFixedSize(control, size);
        Apply(control, ComputeTopLeft(size, marginX, marginY), Control.GrowDirection.End, Control.GrowDirection.End);
    }

    /// <summary>将控件原子锚定到父容器右上角，并同步写入 <c>CustomMinimumSize</c> 与 <c>Size</c> 以防止 <c>ClipContents</c> 父容器在首帧前发生裁切。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="size">控件固定尺寸。</param>
    /// <param name="marginX">距右边缘留白（像素）。</param>
    /// <param name="marginY">距上边缘留白（像素）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control layout properties.")]
    public static void PinTopRightFixed(Control control, Vector2 size, float marginX = 0f, float marginY = 0f)
    {
        ArgumentNullException.ThrowIfNull(control);
        ApplyFixedSize(control, size);
        Apply(control, ComputeTopRight(size, marginX, marginY), Control.GrowDirection.Begin, Control.GrowDirection.End);
    }

    /// <summary>将控件原子锚定到父容器左下角，并同步写入 <c>CustomMinimumSize</c> 与 <c>Size</c> 以防止 <c>ClipContents</c> 父容器在首帧前发生裁切。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="size">控件固定尺寸。</param>
    /// <param name="marginX">距左边缘留白（像素）。</param>
    /// <param name="marginY">距下边缘留白（像素）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control layout properties.")]
    public static void PinBottomLeftFixed(Control control, Vector2 size, float marginX = 0f, float marginY = 0f)
    {
        ArgumentNullException.ThrowIfNull(control);
        ApplyFixedSize(control, size);
        Apply(control, ComputeBottomLeft(size, marginX, marginY), Control.GrowDirection.End, Control.GrowDirection.Begin);
    }

    /// <summary>将控件原子锚定到父容器右下角，并同步写入 <c>CustomMinimumSize</c> 与 <c>Size</c> 以防止 <c>ClipContents</c> 父容器在首帧前发生裁切。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="size">控件固定尺寸。</param>
    /// <param name="marginX">距右边缘留白（像素）。</param>
    /// <param name="marginY">距下边缘留白（像素）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control layout properties.")]
    public static void PinBottomRightFixed(Control control, Vector2 size, float marginX = 0f, float marginY = 0f)
    {
        ArgumentNullException.ThrowIfNull(control);
        ApplyFixedSize(control, size);
        Apply(control, ComputeBottomRight(size, marginX, marginY), Control.GrowDirection.Begin, Control.GrowDirection.Begin);
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control layout properties.")]
    private static void ApplyFixedSize(Control control, Vector2 size)
    {
        var safeSize = SanitizeSize(size);
        control.CustomMinimumSize = safeSize;
        control.Size = safeSize;
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control layout properties.")]
    private static void Apply(
        Control control,
        in ControlAnchorLayout layout,
        Control.GrowDirection growH,
        Control.GrowDirection growV)
    {
        control.AnchorLeft = layout.AnchorLeft;
        control.AnchorTop = layout.AnchorTop;
        control.AnchorRight = layout.AnchorRight;
        control.AnchorBottom = layout.AnchorBottom;
        control.OffsetLeft = layout.OffsetLeft;
        control.OffsetTop = layout.OffsetTop;
        control.OffsetRight = layout.OffsetRight;
        control.OffsetBottom = layout.OffsetBottom;
        control.GrowHorizontal = growH;
        control.GrowVertical = growV;
    }

    private static (float Width, float Height, float MarginX, float MarginY) Sanitize(
        Vector2 size,
        float marginX,
        float marginY)
    {
        var w = float.IsFinite(size.X) ? MathF.Max(0f, size.X) : 0f;
        var h = float.IsFinite(size.Y) ? MathF.Max(0f, size.Y) : 0f;
        var mx = float.IsFinite(marginX) ? marginX : 0f;
        var my = float.IsFinite(marginY) ? marginY : 0f;
        return (w, h, mx, my);
    }
}
