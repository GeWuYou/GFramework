// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     锚定于目标控件矩形旁的自动防越界浮层容器（<see cref="PanelContainer" />）：
///     使用 <see cref="GodotUiLayoutMeasure.ComputeClampedPopoverRect(Rect2, Vector2, Rect2, PopoverPlacement, float, float)" />
///     按 <see cref="Placement" /> 自动翻转上下或左右停靠位置并夹取在视口边界内，
///     支持点击外部区域或按 Escape 自动关闭。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree, Control, and Input runtime.")]
public partial class GodotAnchoredPopover : PanelContainer
{
    /// <summary>获取或设置浮层与视口边缘之间的安全留白（像素，默认 <c>8f</c>）。</summary>
    public float ViewportMargin { get; set; } = 8f;

    /// <summary>获取或设置浮层与锚点控件之间的间距（像素，默认 <c>6f</c>）。</summary>
    public float AnchorGap { get; set; } = 6f;

    /// <summary>获取或设置浮层相对于锚点的首选停靠方向与空间不足时的翻转策略（默认 <see cref="PopoverPlacement.BelowOrAbove" />）。</summary>
    public PopoverPlacement Placement { get; set; } = PopoverPlacement.BelowOrAbove;

    /// <summary>获取或设置是否在点击浮层外部或按下 Escape 时自动关闭（默认 <see langword="true" />）。</summary>
    public bool DismissOnOutsideClick { get; set; } = true;

    /// <summary>当浮层被关闭隐藏时触发。</summary>
    public event EventHandler? Dismissed;

    /// <inheritdoc />
    public override void _Ready()
    {
        TopLevel = true;
        Visible = false;
        MouseFilter = MouseFilterEnum.Stop;
    }

    /// <summary>相对于指定锚点控件显示并自动定位浮层。</summary>
    /// <param name="anchor">锚点控件。</param>
    public void ShowAnchoredTo(Control anchor)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        if (!anchor.IsInsideTree())
        {
            return;
        }

        ShowAtAnchorRect(anchor.GetGlobalRect());
    }

    /// <summary>相对于指定全局矩形显示并自动定位浮层。</summary>
    /// <param name="anchorRect">锚点全局矩形。</param>
    public void ShowAtAnchorRect(Rect2 anchorRect)
    {
        if (!IsInsideTree())
        {
            return;
        }

        Visible = true;
        var minSize = GetCombinedMinimumSize();
        var contentSize = new Vector2(
            MathF.Max(minSize.X, CustomMinimumSize.X),
            MathF.Max(minSize.Y, CustomMinimumSize.Y));
        var viewportRect = GetViewport().GetVisibleRect();
        var placed = GodotUiLayoutMeasure.ComputeClampedPopoverRect(
            anchorRect,
            contentSize,
            viewportRect,
            Placement,
            ViewportMargin,
            AnchorGap);
        Position = placed.Position;
        Size = placed.Size;
    }

    /// <summary>隐藏浮层并触发 <see cref="Dismissed" /> 事件。</summary>
    public void Dismiss()
    {
        if (!Visible)
        {
            return;
        }

        Visible = false;
        Dismissed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (!Visible || !DismissOnOutsideClick)
        {
            return;
        }

        if (@event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            Dismiss();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (@event is InputEventMouseButton { Pressed: true } mouse &&
            !GetGlobalRect().HasPoint(mouse.Position))
        {
            Dismiss();
        }
    }
}
