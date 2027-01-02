// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     Godot 模态焦点陷阱与焦点保存/恢复辅助工具：
///     支持在活动模态子树内循环 Tab / Shift+Tab 焦点、在打开前保存当前焦点控件，
///     并在关闭时按“先前焦点 -> 下层活动 UI -> <c>SceneMountRoot</c> 下 HUD 控件”顺序安全恢复焦点。
/// </summary>
public static partial class GodotFocusHelper
{
    private static readonly StringName UiFocusNextAction = new("ui_focus_next");
    private static readonly StringName UiFocusPrevAction = new("ui_focus_prev");
    private static readonly StringName UiUpAction = new("ui_up");
    private static readonly StringName UiDownAction = new("ui_down");
    private static readonly StringName UiLeftAction = new("ui_left");
    private static readonly StringName UiRightAction = new("ui_right");

    /// <summary>
    ///     检查节点及其所有祖先节点链中是否存在隐藏的 <see cref="CanvasLayer" />（纯托管可测试辅助）。
    ///     Godot <see cref="CanvasItem.IsVisibleInTree" /> 仅遍历 <see cref="CanvasItem" /> 链而忽略 <see cref="CanvasLayer.Visible" />。
    /// </summary>
    /// <typeparam name="TNode">节点抽象类型。</typeparam>
    /// <param name="start">起始节点。</param>
    /// <param name="getParent">获取父节点的委托。</param>
    /// <param name="isHiddenCanvasLayer">判定节点是否为隐藏 <see cref="CanvasLayer" /> 的谓词。</param>
    /// <returns>所有祖先画布层均可见时返回 <see langword="true" />。</returns>
    internal static bool AreAncestorCanvasLayersVisible<TNode>(
        TNode? start,
        Func<TNode, TNode?> getParent,
        Func<TNode, bool> isHiddenCanvasLayer)
        where TNode : class
    {
        ArgumentNullException.ThrowIfNull(getParent);
        ArgumentNullException.ThrowIfNull(isHiddenCanvasLayer);
        for (var cursor = start; cursor is not null; cursor = getParent(cursor))
        {
            if (isHiddenCanvasLayer(cursor))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     方向导航输入在模态焦点陷阱中的处理决策（纯托管可测试辅助枚举）。
    /// </summary>
    internal enum DirectionalFocusTrapAction
    {
        /// <summary>不拦截事件，交由当前控件原生 <c>_GuiInput</c> 或引擎模态内焦点导航处理。</summary>
        PassThrough,

        /// <summary>拦截事件并将焦点显式拉回或循环至模态子树内的目标控件。</summary>
        TrapToTarget,
    }

    /// <summary>
    ///     指示当前聚焦控件自身会原生消费哪些方向键输入（纯托管可测试辅助枚举）。
    /// </summary>
    internal enum DirectionalInputConsumerKind
    {
        /// <summary>普通按钮或容器，不原生消费方向键。</summary>
        None,

        /// <summary>水平交互控件（如 <see cref="HSlider" />、<see cref="HScrollBar" />、<see cref="LineEdit" />、<see cref="TabBar" />），消费左右方向键。</summary>
        Horizontal,

        /// <summary>垂直交互控件（如 <see cref="VSlider" />、<see cref="VScrollBar" />），消费上下方向键。</summary>
        Vertical,

        /// <summary>全方向交互控件（如 <see cref="TextEdit" />、<see cref="Tree" />、<see cref="ItemList" />、<see cref="SpinBox" /> 或自定义 <see cref="global::Godot.Range" />），消费全部方向键。</summary>
        All,
    }

    /// <summary>
    ///     判定指定方向键类别是否会被给定控件消费类别原生消费（纯托管可测试辅助）。
    /// </summary>
    /// <param name="consumerKind">控件方向消费类别。</param>
    /// <param name="side">触发的方向边。</param>
    /// <returns>应透传给控件原生 <c>_GuiInput</c> 而不拦截时返回 <see langword="true" />。</returns>
    internal static bool ConsumesDirection(DirectionalInputConsumerKind consumerKind, Side side) => consumerKind switch
    {
        DirectionalInputConsumerKind.All => true,
        DirectionalInputConsumerKind.Horizontal => side is Side.Left or Side.Right,
        DirectionalInputConsumerKind.Vertical => side is Side.Top or Side.Bottom,
        _ => false,
    };

    /// <summary>
    ///     评估模态焦点陷阱对方向导航输入的处理决策（纯托管可测试辅助）：
    ///     若当前焦点位于模态内且控件会原生消费该方向键，或引擎原生邻居解析结果仍位于模态子树内，则透传不拦截；
    ///     仅当焦点缺失/落在模态外，或原生邻居为空/将逃逸到模态外时才拦截并在模态内循环焦点。
    /// </summary>
    /// <typeparam name="TControl">控件抽象类型。</typeparam>
    /// <param name="focusables">模态子树内按前序收集的可聚焦控件列表。</param>
    /// <param name="current">当前持有焦点的控件（可为空或位于模态外）。</param>
    /// <param name="nativeNeighbor">引擎方向邻居探测结果（可为空或位于模态外）。</param>
    /// <param name="side">触发导航的方向边。</param>
    /// <param name="currentConsumesDirection">当前聚焦控件是否原生消费该方向键。</param>
    /// <returns>处理决策及拦截时的目标控件。</returns>
    internal static (DirectionalFocusTrapAction Action, TControl? Target) EvaluateDirectionalFocusTrap<TControl>(
        IReadOnlyList<TControl> focusables,
        TControl? current,
        TControl? nativeNeighbor,
        Side side,
        bool currentConsumesDirection)
        where TControl : class
    {
        ArgumentNullException.ThrowIfNull(focusables);
        if (focusables.Count == 0)
        {
            return (DirectionalFocusTrapAction.PassThrough, null);
        }

        var currentIndex = FindControlIndex(focusables, current);
        if (currentIndex >= 0)
        {
            if (currentConsumesDirection)
            {
                return (DirectionalFocusTrapAction.PassThrough, null);
            }

            if (FindControlIndex(focusables, nativeNeighbor) >= 0)
            {
                return (DirectionalFocusTrapAction.PassThrough, null);
            }
        }

        var backwards = side is Side.Top or Side.Left;
        var nextIndex = ComputeNextFocusIndex(currentIndex, focusables.Count, backwards);
        return nextIndex >= 0
            ? (DirectionalFocusTrapAction.TrapToTarget, focusables[nextIndex])
            : (DirectionalFocusTrapAction.PassThrough, null);
    }

    private static int FindControlIndex<TControl>(IReadOnlyList<TControl> focusables, TControl? target)
        where TControl : class
    {
        if (target is null)
        {
            return -1;
        }

        for (var i = 0; i < focusables.Count; i++)
        {
            if (ReferenceEquals(focusables[i], target))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    ///     计算循环焦点列表中下一个焦点目标的索引（纯托管数学函数）。
    /// </summary>
    /// <param name="currentIndex">当前聚焦控件在候选列表中的索引；不在列表中时传 <c>-1</c>。</param>
    /// <param name="count">候选可聚焦控件总数。</param>
    /// <param name="backwards">为 <see langword="true" /> 时向后循环（Shift+Tab）；否则向前循环（Tab）。</param>
    /// <returns>下一个焦点索引；候选列表为空时返回 <c>-1</c>。</returns>
    public static int ComputeNextFocusIndex(int currentIndex, int count, bool backwards)
    {
        if (count <= 0)
        {
            return -1;
        }

        if (currentIndex < 0 || currentIndex >= count)
        {
            return backwards ? count - 1 : 0;
        }

        return (currentIndex + (backwards ? -1 : 1) + count) % count;
    }

    /// <summary>
    ///     从一组候选焦点索引中选出首个仍可接收焦点的项，体现“先前焦点 -> 回退视图 -> SceneMountRoot HUD”的确定性优先级（纯托管辅助）。
    /// </summary>
    /// <typeparam name="TControl">控件或测试替身类型。</typeparam>
    /// <param name="previousOwner">打开前保存的原焦点控件。</param>
    /// <param name="fallbackControls">次选回退焦点控件序列（如当前最前活动视图内控件）。</param>
    /// <param name="sceneHudControls">末选场景 HUD 控件序列（如 <c>SceneMountRoot</c> 子树内控件）。</param>
    /// <param name="canFocus">判定控件当前是否有效且可聚焦的谓词。</param>
    /// <returns>选中的焦点目标；无可用目标时返回 <see langword="null" />。</returns>
    public static TControl? SelectRestorableFocusTarget<TControl>(
        TControl? previousOwner,
        IEnumerable<TControl>? fallbackControls,
        IEnumerable<TControl>? sceneHudControls,
        Func<TControl, bool> canFocus)
        where TControl : class
    {
        ArgumentNullException.ThrowIfNull(canFocus);
        if (previousOwner is not null && canFocus(previousOwner))
        {
            return previousOwner;
        }

        if (fallbackControls is not null)
        {
            foreach (var candidate in fallbackControls)
            {
                if (candidate is not null && canFocus(candidate))
                {
                    return candidate;
                }
            }
        }

        if (sceneHudControls is not null)
        {
            foreach (var candidate in sceneHudControls)
            {
                if (candidate is not null && canFocus(candidate))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    /// <summary>
    ///     判断控件当前是否有效、在场景树内可见（含全部祖先 <see cref="CanvasLayer.Visible" />）、未被禁用且允许接收焦点。
    /// </summary>
    /// <param name="control">待检查控件。</param>
    /// <returns>可安全调用 <see cref="Control.GrabFocus()" /> 时返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot Control and SceneTree state.")]
    public static bool CanReceiveFocus(Control? control) =>
        control is not null &&
        GodotObject.IsInstanceValid(control) &&
        control.IsInsideTree() &&
        control.IsVisibleInTree() &&
        AreAncestorCanvasLayersVisible<Node>(
            control.GetParent(),
            static node => node.GetParent(),
            static node => node is CanvasLayer { Visible: false }) &&
        !control.IsQueuedForDeletion() &&
        control.GetFocusModeWithOverride() != Control.FocusModeEnum.None &&
        control is not BaseButton { Disabled: true };

    /// <summary>
    ///     按前序遍历收集子树内所有可键盘聚焦的控件列表。
    /// </summary>
    /// <param name="root">子树根节点。</param>
    /// <param name="includeClickOnly">为 <see langword="true" /> 时同时包含 <see cref="Control.FocusModeEnum.Click" /> 控件；默认仅收集 <see cref="Control.FocusModeEnum.All" />。</param>
    /// <returns>可聚焦控件只读列表。</returns>
    [ExcludeFromCodeCoverage(Justification = "Traverses live Godot Node hierarchy.")]
    public static IReadOnlyList<Control> CollectFocusableControls(Node root, bool includeClickOnly = false)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (!GodotObject.IsInstanceValid(root))
        {
            return [];
        }

        var results = new List<Control>();
        foreach (var control in GodotUiView.EnumerateControls(root))
        {
            if (!CanReceiveFocus(control))
            {
                continue;
            }

            var mode = control.GetFocusModeWithOverride();
            if (mode == Control.FocusModeEnum.All || (includeClickOnly && mode != Control.FocusModeEnum.None))
            {
                results.Add(control);
            }
        }

        return results;
    }

    /// <summary>
    ///     在模态子树内将焦点向前（Tab）或向后（Shift+Tab）循环移动一个位置；若当前焦点落在子树外则强制拉回子树首/末控件。
    /// </summary>
    /// <param name="modalRoot">活动模态根节点。</param>
    /// <param name="backwards">是否反向循环（Shift+Tab）。</param>
    /// <returns>成功将焦点移动至子树内有效控件时返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Interacts with live Godot Viewport focus APIs.")]
    public static bool TryCycleFocusInSubtree(Node modalRoot, bool backwards)
    {
        ArgumentNullException.ThrowIfNull(modalRoot);
        if (!GodotObject.IsInstanceValid(modalRoot) || !modalRoot.IsInsideTree())
        {
            return false;
        }

        var focusables = CollectFocusableControls(modalRoot);
        if (focusables.Count == 0)
        {
            focusables = CollectFocusableControls(modalRoot, includeClickOnly: true);
        }

        if (focusables.Count == 0)
        {
            return false;
        }

        var current = modalRoot.GetViewport()?.GuiGetFocusOwner();
        var currentIndex = -1;
        if (current is not null)
        {
            for (var i = 0; i < focusables.Count; i++)
            {
                if (ReferenceEquals(focusables[i], current))
                {
                    currentIndex = i;
                    break;
                }
            }
        }

        var nextIndex = ComputeNextFocusIndex(currentIndex, focusables.Count, backwards);
        if (nextIndex < 0)
        {
            return false;
        }

        focusables[nextIndex].GrabFocus();
        return true;
    }

    /// <summary>
    ///     拦截模态子树内的 Tab / Shift+Tab（<c>ui_focus_next</c> / <c>ui_focus_prev</c>）以及方向焦点导航
    ///     （<c>ui_up</c> / <c>ui_down</c> / <c>ui_left</c> / <c>ui_right</c>）输入事件并执行焦点陷阱约束。
    /// </summary>
    /// <param name="modalRoot">活动模态根节点。</param>
    /// <param name="inputEvent">原生输入事件。</param>
    /// <returns>已消费该事件并在模态内保持焦点时返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Interacts with live Godot InputEvent and Viewport APIs.")]
    public static bool HandleFocusTrapInput(Node modalRoot, InputEvent inputEvent)
    {
        ArgumentNullException.ThrowIfNull(modalRoot);
        ArgumentNullException.ThrowIfNull(inputEvent);
        if (!GodotObject.IsInstanceValid(modalRoot) || !modalRoot.IsInsideTree() || inputEvent.IsEcho())
        {
            return false;
        }

        bool? backwards = null;
        if (inputEvent is InputEventKey { Pressed: true, Keycode: Key.Tab } keyEvent)
        {
            backwards = keyEvent.ShiftPressed;
        }
        else if (inputEvent.IsActionPressed(UiFocusPrevAction))
        {
            backwards = true;
        }
        else if (inputEvent.IsActionPressed(UiFocusNextAction))
        {
            backwards = false;
        }

        if (backwards is not null)
        {
            var cycled = TryCycleFocusInSubtree(modalRoot, backwards.Value);
            if (cycled)
            {
                modalRoot.GetViewport()?.SetInputAsHandled();
            }

            return cycled;
        }

        var direction = TryResolveDirectionalAction(inputEvent);
        if (direction is null)
        {
            return false;
        }

        var moved = TryMoveDirectionalFocusInSubtree(modalRoot, direction.Value);
        if (moved)
        {
            modalRoot.GetViewport()?.SetInputAsHandled();
        }

        return moved;
    }

    [ExcludeFromCodeCoverage(Justification = "Interacts with live Godot InputEvent action predicates.")]
    private static Side? TryResolveDirectionalAction(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed(UiUpAction))
        {
            return Side.Top;
        }

        if (inputEvent.IsActionPressed(UiDownAction))
        {
            return Side.Bottom;
        }

        if (inputEvent.IsActionPressed(UiLeftAction))
        {
            return Side.Left;
        }

        if (inputEvent.IsActionPressed(UiRightAction))
        {
            return Side.Right;
        }

        return null;
    }

    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot Control types for native directional GUI input handling.")]
    private static DirectionalInputConsumerKind ClassifyDirectionalInputConsumer(Control? control) => control switch
    {
        HSlider or HScrollBar or LineEdit or TabBar => DirectionalInputConsumerKind.Horizontal,
        VSlider or VScrollBar => DirectionalInputConsumerKind.Vertical,
        TextEdit or Tree or ItemList or SpinBox or global::Godot.Range => DirectionalInputConsumerKind.All,
        _ => DirectionalInputConsumerKind.None,
    };

    [ExcludeFromCodeCoverage(Justification = "Interacts with live Godot Viewport and Control focus APIs.")]
    private static bool TryMoveDirectionalFocusInSubtree(Node modalRoot, Side side)
    {
        var focusables = CollectFocusableControls(modalRoot);
        if (focusables.Count == 0)
        {
            focusables = CollectFocusableControls(modalRoot, includeClickOnly: true);
        }

        if (focusables.Count == 0)
        {
            return false;
        }

        var current = modalRoot.GetViewport()?.GuiGetFocusOwner();
        var isCurrentValid = current is not null && GodotObject.IsInstanceValid(current);
        var currentConsumesDirection = isCurrentValid &&
                                       ConsumesDirection(ClassifyDirectionalInputConsumer(current), side);
        var nativeNeighbor = isCurrentValid ? current!.FindValidFocusNeighbor(side) : null;
        var (action, target) = EvaluateDirectionalFocusTrap(
            focusables,
            isCurrentValid ? current : null,
            nativeNeighbor,
            side,
            currentConsumesDirection);
        if (action != DirectionalFocusTrapAction.TrapToTarget || target is null)
        {
            return false;
        }

        target.GrabFocus();
        return true;
    }

    /// <summary>
    ///     捕获当前视口中有效的焦点持有控件，供模态打开前保存。
    /// </summary>
    /// <param name="contextNode">场景树中的参考节点。</param>
    /// <returns>当前有效焦点控件；无焦点或未入树时返回 <see langword="null" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Interacts with live Godot Viewport focus APIs.")]
    public static Control? CaptureFocusOwner(Node? contextNode)
    {
        if (contextNode is null || !GodotObject.IsInstanceValid(contextNode) || !contextNode.IsInsideTree())
        {
            return null;
        }

        var owner = contextNode.GetViewport()?.GuiGetFocusOwner();
        return owner is not null && GodotObject.IsInstanceValid(owner) && !owner.IsQueuedForDeletion()
            ? owner
            : null;
    }

    /// <summary>
    ///     将焦点聚焦到指定子树的首选初始控件或首个可聚焦控件。
    /// </summary>
    /// <param name="root">目标子树根节点。</param>
    /// <returns>成功聚焦到某个控件返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Interacts with live Godot Control focus APIs.")]
    public static bool FocusFirstControl(Node root)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (!GodotObject.IsInstanceValid(root) || !root.IsInsideTree())
        {
            return false;
        }

        if (root is IGodotUiInitialFocus initialFocus &&
            initialFocus.GetInitialFocusControl() is { } preferred &&
            CanReceiveFocus(preferred))
        {
            preferred.GrabFocus();
            return true;
        }

        var allControls = CollectFocusableControls(root);
        if (allControls.Count > 0)
        {
            allControls[0].GrabFocus();
            return true;
        }

        var clickControls = CollectFocusableControls(root, includeClickOnly: true);
        if (clickControls.Count > 0)
        {
            clickControls[0].GrabFocus();
            return true;
        }

        return false;
    }

    /// <summary>
    ///     判定在焦点切换或恢复至目标控件时是否应主动关闭窗口级 IME（目标不是文本输入控件时返回 <see langword="true" />，纯托管可测）。
    /// </summary>
    /// <param name="isTextInputControl">目标焦点控件是否为文本输入控件（<see cref="LineEdit" />、<see cref="TextEdit" /> 或 <see cref="CodeEdit" />）。</param>
    /// <returns>应关闭窗口 IME 返回 <see langword="true" />。</returns>
    internal static bool ShouldDeactivateImeForFocusTarget(bool isTextInputControl) => !isTextInputControl;

    /// <summary>
    ///     在模态关闭后尝试恢复先前焦点；若原焦点已失效或不可见，依次回退至 <paramref name="fallbackRoot" /> 与
    ///     <paramref name="sceneMountRoot" />（例如挂载于玩法场景根节点下的 HUD 控件），全部不可用时释放残留无效焦点。
    ///     当焦点离开文本输入控件时同步在非无头环境下关闭窗口 IME，防止残余输入法状态拦截后续快捷键。
    /// </summary>
    /// <param name="previousOwner">打开前保存的原焦点控件。</param>
    /// <param name="fallbackRoot">可选下层活动 UI 子树根节点。</param>
    /// <param name="sceneMountRoot">可选场景挂载根节点（用于恢复玩法 HUD 焦点）。</param>
    /// <param name="viewportContext">用于释放无效焦点的场景树参考节点。</param>
    /// <returns>成功恢复到有效焦点控件返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Interacts with live Godot Viewport and Control focus APIs.")]
    public static bool RestoreFocusOrFallback(
        Control? previousOwner,
        Node? fallbackRoot = null,
        Node? sceneMountRoot = null,
        Node? viewportContext = null)
    {
        var fallbackList = fallbackRoot is not null && GodotObject.IsInstanceValid(fallbackRoot) && fallbackRoot.IsInsideTree()
            ? CollectFocusableControls(fallbackRoot)
            : null;
        var sceneList = sceneMountRoot is not null && GodotObject.IsInstanceValid(sceneMountRoot) && sceneMountRoot.IsInsideTree()
            ? CollectFocusableControls(sceneMountRoot)
            : null;

        var selected = SelectRestorableFocusTarget(previousOwner, fallbackList, sceneList, CanReceiveFocus);
        if (selected is not null)
        {
            selected.GrabFocus();
            var actualOwner = selected.GetViewport()?.GuiGetFocusOwner() ?? selected;
            if (ShouldDeactivateImeForFocusTarget(actualOwner is LineEdit or TextEdit or CodeEdit))
            {
                var windowId = actualOwner.GetWindow()?.GetWindowId()
                               ?? selected.GetWindow()?.GetWindowId()
                               ?? (int)DisplayServer.MainWindowId;
                _ = GFramework.Godot.Input.GodotImeKeyHelper.TryDeactivateWindowIme(windowId);
            }

            return true;
        }

        var context = viewportContext ?? fallbackRoot ?? sceneMountRoot;
        var currentOwnerIsText = false;
        var fallbackWindowId = (int)DisplayServer.MainWindowId;
        if (context is not null && GodotObject.IsInstanceValid(context) && context.IsInsideTree())
        {
            fallbackWindowId = context.GetWindow()?.GetWindowId() ?? (int)DisplayServer.MainWindowId;
            var currentOwner = context.GetViewport()?.GuiGetFocusOwner();
            if (currentOwner is null || !CanReceiveFocus(currentOwner))
            {
                context.GetViewport()?.GuiReleaseFocus();
            }
            else
            {
                currentOwnerIsText = currentOwner is LineEdit or TextEdit or CodeEdit;
            }
        }

        if (ShouldDeactivateImeForFocusTarget(currentOwnerIsText))
        {
            _ = GFramework.Godot.Input.GodotImeKeyHelper.TryDeactivateWindowIme(fallbackWindowId);
        }

        return false;
    }
}
