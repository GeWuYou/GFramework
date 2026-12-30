// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     锚定于目标控件矩形旁的自动防越界浮层容器（<see cref="PanelContainer" />）：
///     使用 <see cref="GodotUiLayoutMeasure.ComputeClampedPopoverRect(Rect2, Vector2, Rect2, PopoverPlacement, SafeAreaInsets, float)" />
///     与 <see cref="GodotUiLayoutMeasure.ResolveLogicalViewportRect" /> 按 <see cref="Placement" /> 自动翻转上下或左右停靠位置并夹取在视口安全区内，
///     支持逐边安全边距、独立的 <c>ui_cancel</c>/手柄 B 关闭策略，以及区分外部点击与外部滚轮滚动的关闭控制。
/// </summary>
public partial class GodotAnchoredPopover : PanelContainer
{
    private static readonly StringName UiCancelAction = new("ui_cancel");

    /// <summary>获取或设置浮层与视口边缘之间的统一安全留白（像素，默认 <c>8f</c>；当设置 <see cref="ViewportInsets" /> 时由逐边边距优先接管）。</summary>
    public float ViewportMargin { get; set; } = 8f;

    /// <summary>获取或设置可选的逐边视口安全留白；为空时回退使用四边相等的 <see cref="ViewportMargin" />。</summary>
    public SafeAreaInsets? ViewportInsets
    {
        get;
        set;
    }

    /// <summary>获取或设置浮层与锚点控件之间的间距（像素，默认 <c>6f</c>）。</summary>
    public float AnchorGap { get; set; } = 6f;

    /// <summary>获取或设置浮层相对于锚点的首选停靠方向与空间不足时的翻转策略（默认 <see cref="PopoverPlacement.BelowOrAbove" />）。</summary>
    public PopoverPlacement Placement { get; set; } = PopoverPlacement.BelowOrAbove;

    /// <summary>获取或设置是否在点击浮层外部区域时自动关闭（默认 <see langword="true" />；不影响取消键/手柄 B 关闭）。</summary>
    public bool DismissOnOutsideClick { get; set; } = true;

    /// <summary>获取或设置是否在浮层外部滚动鼠标滚轮时自动关闭（默认 <see langword="false" />，避免滚动列表时误关浮层）。</summary>
    public bool DismissOnOutsideScroll
    {
        get;
        set;
    }

    /// <summary>获取或设置是否响应 Escape / <c>ui_cancel</c> / 手柄 B 取消输入自动关闭（默认 <see langword="true" />，独立于 <see cref="DismissOnOutsideClick" />）。</summary>
    public bool DismissOnCancel { get; set; } = true;

    /// <summary>当浮层被关闭隐藏时触发。</summary>
    public event EventHandler? Dismissed;

    /// <summary>判断鼠标按键是否为滚轮滚动事件（纯托管辅助）。</summary>
    /// <param name="button">鼠标按键枚举值。</param>
    /// <returns>属于上下左右滚轮时返回 <see langword="true" />。</returns>
    public static bool IsScrollWheelButton(MouseButton button) =>
        button is MouseButton.WheelUp or MouseButton.WheelDown or MouseButton.WheelLeft or MouseButton.WheelRight;

    /// <summary>
    ///     判断浮层外部的鼠标按键事件是否应触发关闭（纯托管可测试决策函数）。
    ///     滚轮事件受 <paramref name="dismissOnOutsideScroll" /> 控制，其余按键受 <paramref name="dismissOnOutsideClick" /> 控制。
    /// </summary>
    /// <param name="button">按下的鼠标按键。</param>
    /// <param name="dismissOnOutsideClick">是否允许外部点击关闭。</param>
    /// <param name="dismissOnOutsideScroll">是否允许外部滚轮滚动关闭。</param>
    /// <returns>应关闭浮层时返回 <see langword="true" />。</returns>
    public static bool ShouldDismissOnOutsideMouseButton(
        MouseButton button,
        bool dismissOnOutsideClick,
        bool dismissOnOutsideScroll) =>
        IsScrollWheelButton(button) ? dismissOnOutsideScroll : dismissOnOutsideClick;

    /// <summary>
    ///     评估键盘/手柄取消输入是否应关闭浮层（纯托管可测试决策函数），与 <see cref="DismissOnOutsideClick" /> 解耦。
    /// </summary>
    /// <param name="dismissOnCancel">是否启用取消关闭。</param>
    /// <param name="isCancelInput">当前输入是否为 Escape / <c>ui_cancel</c> / 手柄 B。</param>
    /// <returns>应关闭浮层时返回 <see langword="true" />。</returns>
    public static bool ShouldDismissOnCancelInput(bool dismissOnCancel, bool isCancelInput) =>
        dismissOnCancel && isCancelInput;

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Control runtime.")]
    public override void _Ready()
    {
        TopLevel = true;
        Visible = false;
        MouseFilter = MouseFilterEnum.Stop;
    }

    /// <summary>相对于指定锚点控件显示并自动定位浮层；锚点已释放或未入树时安全忽略。</summary>
    /// <param name="anchor">锚点控件。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control and SceneTree runtime.")]
    public void ShowAnchoredTo(Control anchor)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        if (!GodotObject.IsInstanceValid(anchor) || anchor.IsQueuedForDeletion() || !anchor.IsInsideTree())
        {
            return;
        }

        ShowAtAnchorRect(anchor.GetGlobalRect());
    }

    /// <summary>相对于指定全局矩形显示并自动定位浮层。</summary>
    /// <param name="anchorRect">锚点全局矩形。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control and Viewport runtime.")]
    public void ShowAtAnchorRect(Rect2 anchorRect)
    {
        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree())
        {
            return;
        }

        Visible = true;
        var minSize = GetCombinedMinimumSize();
        var contentSize = new Vector2(
            MathF.Max(minSize.X, CustomMinimumSize.X),
            MathF.Max(minSize.Y, CustomMinimumSize.Y));
        var viewportRect = GodotUiLayoutMeasure.ResolveLogicalViewportRect(this);
        if (viewportRect.Size.X <= 0.5f || viewportRect.Size.Y <= 0.5f)
        {
            viewportRect = GetViewport()?.GetVisibleRect() ?? new Rect2(Vector2.Zero, new Vector2(1280f, 720f));
        }

        var placed = ViewportInsets is { } insets
            ? GodotUiLayoutMeasure.ComputeClampedPopoverRect(
                anchorRect,
                contentSize,
                viewportRect,
                Placement,
                insets,
                AnchorGap)
            : GodotUiLayoutMeasure.ComputeClampedPopoverRect(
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
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control runtime.")]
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
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot InputEvent and Viewport runtime.")]
    public override void _Input(InputEvent @event)
    {
        if (!Visible)
        {
            return;
        }

        var isCancelInput =
            (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }) ||
            (@event is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.B }) ||
            (@event.IsActionPressed(UiCancelAction) && !@event.IsEcho());

        if (ShouldDismissOnCancelInput(DismissOnCancel, isCancelInput))
        {
            Dismiss();
            GetViewport()?.SetInputAsHandled();
            return;
        }

        if (@event is InputEventMouseButton { Pressed: true } mouse &&
            ShouldDismissOnOutsideMouseButton(mouse.ButtonIndex, DismissOnOutsideClick, DismissOnOutsideScroll) &&
            !GetGlobalRect().HasPoint(mouse.Position))
        {
            Dismiss();
        }
    }
}
