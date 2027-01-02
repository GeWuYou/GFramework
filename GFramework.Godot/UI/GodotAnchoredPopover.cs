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
    private long _showGeneration;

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

    /// <summary>
    ///     获取或设置可选的 HUD 避让矩形注册表；非空时在即时布局与延迟二次夹取完成后自动避开已注册的常驻 HUD 区域（默认 <see langword="null" />）。
    /// </summary>
    public HudAvoidRectRegistry? AvoidRegistry
    {
        get;
        set;
    }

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

    /// <summary>
    ///     判断一次延迟二次夹取回调是否仍匹配最新显示代次且控件仍可见在树（纯托管可测试决策函数），
    ///     防止快速连续切换锚点或提前关闭后旧代次延迟回调覆写最新浮层几何。
    /// </summary>
    /// <param name="scheduledGeneration">排队延迟回调时采集的显示代次编号。</param>
    /// <param name="currentGeneration">浮层当前最新代次编号。</param>
    /// <param name="isVisible">浮层当前是否可见。</param>
    /// <param name="isInsideTree">浮层当前是否仍在场景树中。</param>
    /// <returns>应当执行延迟二次测量与夹取时返回 <see langword="true" />。</returns>
    internal static bool ShouldApplyDeferredReclamp(
        long scheduledGeneration,
        long currentGeneration,
        bool isVisible,
        bool isInsideTree) =>
        scheduledGeneration > 0 &&
        scheduledGeneration == currentGeneration &&
        isVisible &&
        isInsideTree;

    /// <summary>
    ///     计算浮层在视口安全区内可供内部自动换行标签使用的目标宽度（纯托管数学函数）。
    /// </summary>
    /// <param name="viewportRect">逻辑视口矩形。</param>
    /// <param name="viewportInsets">可选逐边安全区留白。</param>
    /// <param name="viewportMargin">统一安全留白（仅在 <paramref name="viewportInsets" /> 为空时使用）。</param>
    /// <param name="customMinWidth">浮层自定义最小宽度。</param>
    /// <returns>不小于 <c>1f</c> 的目标换行宽度（像素）。</returns>
    internal static float ComputeWrapAvailableWidth(
        Rect2 viewportRect,
        SafeAreaInsets? viewportInsets,
        float viewportMargin,
        float customMinWidth)
    {
        float insetLeft;
        float insetRight;
        if (viewportInsets is { } insets)
        {
            insetLeft = Math.Max(0, insets.Left);
            insetRight = Math.Max(0, insets.Right);
        }
        else
        {
            var safeMargin = float.IsFinite(viewportMargin) ? MathF.Max(0f, viewportMargin) : 0f;
            insetLeft = safeMargin;
            insetRight = safeMargin;
        }

        var maxWidth = MathF.Max(1f, viewportRect.Size.X - insetLeft - insetRight);
        if (float.IsFinite(customMinWidth) && customMinWidth > 0.5f)
        {
            return Math.Clamp(customMinWidth, 1f, maxWidth);
        }

        return maxWidth;
    }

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

    /// <summary>相对于指定全局矩形显示并自动定位浮层，并在首帧容器排序收敛后执行受代次保护的延迟二次夹取。</summary>
    /// <param name="anchorRect">锚点全局矩形。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control and Viewport runtime.")]
    public void ShowAtAnchorRect(Rect2 anchorRect)
    {
        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree())
        {
            return;
        }

        var generation = ++_showGeneration;
        Visible = true;
        ApplyAnchoredLayout(anchorRect);
        Callable.From(() => ReclampAfterLayoutPass(generation, anchorRect)).CallDeferred();
    }

    /// <summary>隐藏浮层并触发 <see cref="Dismissed" /> 事件。</summary>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control runtime.")]
    public void Dismiss()
    {
        _showGeneration++;
        if (!Visible)
        {
            return;
        }

        Visible = false;
        Dismissed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree runtime.")]
    public override void _ExitTree()
    {
        _showGeneration++;
        base._ExitTree();
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control and Viewport runtime.")]
    private void ReclampAfterLayoutPass(long scheduledGeneration, Rect2 anchorRect)
    {
        if (!GodotObject.IsInstanceValid(this) ||
            !ShouldApplyDeferredReclamp(scheduledGeneration, _showGeneration, Visible, IsInsideTree()))
        {
            return;
        }

        ApplyAnchoredLayout(anchorRect);
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control and Viewport runtime.")]
    private void ApplyAnchoredLayout(Rect2 anchorRect)
    {
        var viewportRect = GodotUiLayoutMeasure.ResolveLogicalViewportRect(this);
        if (viewportRect.Size.X <= 0.5f || viewportRect.Size.Y <= 0.5f)
        {
            viewportRect = GetViewport()?.GetVisibleRect() ?? new Rect2(Vector2.Zero, new Vector2(1280f, 720f));
        }

        var wrapWidth = ComputeWrapAvailableWidth(viewportRect, ViewportInsets, ViewportMargin, CustomMinimumSize.X);
        GodotUiLayoutMeasure.SyncWrappedLabelWidths(this, wrapWidth);
        ResetSize();

        var minSize = GetCombinedMinimumSize();
        var contentSize = new Vector2(
            MathF.Max(minSize.X, CustomMinimumSize.X),
            MathF.Max(minSize.Y, CustomMinimumSize.Y));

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
        placed = ApplyHudAvoidance(placed, viewportRect, ViewportInsets, ViewportMargin, AvoidRegistry);
        Position = placed.Position;
        Size = placed.Size;
        OnAfterAnchoredLayout();
    }

    /// <summary>
    ///     在锚定浮层完成视口夹取后，若配置了 <see cref="HudAvoidRectRegistry" /> 则在保留逐边安全区约束的前提下执行 HUD 避让（纯托管可测试辅助）。
    /// </summary>
    /// <param name="placedRect">已完成基础翻转与视口夹取的候选矩形。</param>
    /// <param name="viewportRect">逻辑视口矩形。</param>
    /// <param name="viewportInsets">可选逐边安全留白。</param>
    /// <param name="viewportMargin">统一安全留白。</param>
    /// <param name="avoidRegistry">可选 HUD 避让矩形注册表；为空时原样返回。</param>
    /// <returns>应用避让后的最终矩形。</returns>
    internal static Rect2 ApplyHudAvoidance(
        Rect2 placedRect,
        Rect2 viewportRect,
        SafeAreaInsets? viewportInsets,
        float viewportMargin,
        HudAvoidRectRegistry? avoidRegistry)
    {
        if (avoidRegistry is null)
        {
            return placedRect;
        }

        var safeMargin = float.IsFinite(viewportMargin) ? MathF.Max(0f, viewportMargin) : 8f;
        var effectiveViewport = viewportRect;
        if (viewportInsets is { } insets)
        {
            // 按实际逐边 ViewportInsets 收缩安全区后再向外补偿 safeMargin，
            // 使 ResolveAvoidedRect 在保持 obstacle 间距为 safeMargin 的同时严格按实际逐边 Insets 夹取视口边界。
            var insetLeft = Math.Max(0, insets.Left);
            var insetTop = Math.Max(0, insets.Top);
            var insetRight = Math.Max(0, insets.Right);
            var insetBottom = Math.Max(0, insets.Bottom);
            var safeWidth = MathF.Max(0f, viewportRect.Size.X - insetLeft - insetRight);
            var safeHeight = MathF.Max(0f, viewportRect.Size.Y - insetTop - insetBottom);
            effectiveViewport = new Rect2(
                viewportRect.Position + new Vector2(insetLeft - safeMargin, insetTop - safeMargin),
                new Vector2(safeWidth + (safeMargin * 2f), safeHeight + (safeMargin * 2f)));
        }

        return avoidRegistry.ResolveAvoidedRect(placedRect, effectiveViewport, safeMargin);
    }

    /// <summary>在即时布局与延迟二次夹取完成后调用的扩展点（供子类执行 HUD 避让等最终位置微调）。</summary>
    [ExcludeFromCodeCoverage(Justification = "Extension hook for live Godot anchored popover subclasses.")]
    protected virtual void OnAfterAnchoredLayout()
    {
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
