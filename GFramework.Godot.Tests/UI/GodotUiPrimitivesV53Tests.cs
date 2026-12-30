// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.UI;
using GFramework.Godot.Scene;
using GFramework.Godot.UI;
using Godot;

namespace GFramework.Godot.Tests.UI;

/// <summary>
///     验证 v5.3.0 UI 原语与浮层增强能力：样式盒扩展规格与量化缓存、逐边安全区与 SubViewport 视口解析、
///     两趟无棘轮富文本收敛、浮层外部滚轮与取消键解耦、悬停自动祖先追踪与宽度下限、轻提示队列/走廊高度/退出占位槽、
///     确认框单按钮通知模式与焦点尊重、开屏模态挂起状态机以及方向焦点图连线。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotUiPrimitivesV53Tests
{
    /// <summary>验证扁平、九宫格纹理与空白样式盒规格规范化行为。</summary>
    [Test]
    public void StyleBoxSpecs_Should_NormalizeCornerDetailDrawCenterExpandMarginsAndNineSlice()
    {
        var flatNormalized = new GodotStyleBoxSpec
        {
            Background = new Color(0.1f, 0.2f, 0.3f, 1f),
            Border = Colors.White,
            BorderLeft = 2,
            CornerDetail = 0,
            DrawCenter = false,
            ExpandMarginLeft = float.NaN,
            ExpandMarginRight = 4.5f,
        }.Normalize();

        var textureNormalized = GodotStyleBoxTextureSpec.UniformNineSlice(
            texture: null,
            patchMargin: 12f,
            padX: 16f,
            padY: -5f,
            regionRect: new Rect2(4f, 8f, -10f, 32f),
            axisStretchHorizontal: StyleBoxTexture.AxisStretchMode.Tile,
            axisStretchVertical: StyleBoxTexture.AxisStretchMode.TileFit).Normalize();

        var emptyNormalized = GodotStyleBoxEmptySpec.Uniform(-3f, 6f).Normalize();

        Assert.Multiple(() =>
        {
            Assert.That(flatNormalized.CornerDetail, Is.EqualTo(1));
            Assert.That(flatNormalized.DrawCenter, Is.False);
            Assert.That(flatNormalized.ExpandMarginLeft, Is.EqualTo(0f));
            Assert.That(flatNormalized.ExpandMarginRight, Is.EqualTo(4.5f));
            Assert.That(textureNormalized.TextureMarginLeft, Is.EqualTo(12f));
            Assert.That(textureNormalized.PadLeft, Is.EqualTo(16f));
            Assert.That(textureNormalized.PadTop, Is.EqualTo(-1f));
            Assert.That(textureNormalized.RegionRect.Size, Is.EqualTo(new Vector2(0f, 32f)));
            Assert.That(textureNormalized.AxisStretchHorizontal, Is.EqualTo(StyleBoxTexture.AxisStretchMode.Tile));
            Assert.That(textureNormalized.AxisStretchVertical, Is.EqualTo(StyleBoxTexture.AxisStretchMode.TileFit));
            Assert.That(emptyNormalized.PadLeft, Is.EqualTo(0f));
            Assert.That(emptyNormalized.PadTop, Is.EqualTo(6f));
        });
    }

    /// <summary>验证扁平、九宫格纹理与空白样式盒量化缓存命中、区分与 FIFO 淘汰行为。</summary>
    [Test]
    public void StyleBoxQuantizedCaches_Should_DifferentiateAndEvictDeterministically()
    {
        var flatCache = new GodotStyleBoxCache.BoundedQuantizedCache<int>(capacity: 4, static _ => 1);
        _ = flatCache.GetOrCreate(new GodotStyleBoxSpec { CornerDetail = 8, DrawCenter = true, ExpandMarginLeft = 2f });
        _ = flatCache.GetOrCreate(new GodotStyleBoxSpec { CornerDetail = 8, DrawCenter = false, ExpandMarginLeft = 2f });
        _ = flatCache.GetOrCreate(new GodotStyleBoxSpec { CornerDetail = 4, DrawCenter = true, ExpandMarginLeft = 2f });
        _ = flatCache.GetOrCreate(new GodotStyleBoxSpec { CornerDetail = 8, DrawCenter = true, ExpandMarginLeft = 2.1f });

        var textureCache = new GodotStyleBoxCache.BoundedKeyedCache<
            GodotStyleBoxCache.QuantizedTextureKey,
            GodotStyleBoxTextureSpec,
            int>(
            capacity: 2,
            static spec => spec.Normalize(),
            static spec => GodotStyleBoxCache.QuantizedTextureKey.FromSpec(spec),
            static _ => 1);
        _ = textureCache.GetOrCreate(GodotStyleBoxTextureSpec.UniformNineSlice(texture: null, 8f));
        _ = textureCache.GetOrCreate(GodotStyleBoxTextureSpec.UniformNineSlice(texture: null, 8.1f));
        _ = textureCache.GetOrCreate(GodotStyleBoxTextureSpec.UniformNineSlice(texture: null, 12f));
        _ = textureCache.GetOrCreate(GodotStyleBoxTextureSpec.UniformNineSlice(texture: null, 16f));

        var emptyCache = new GodotStyleBoxCache.BoundedKeyedCache<
            GodotStyleBoxCache.QuantizedEmptyKey,
            GodotStyleBoxEmptySpec,
            int>(
            capacity: 2,
            static spec => spec.Normalize(),
            static spec => GodotStyleBoxCache.QuantizedEmptyKey.FromSpec(spec),
            static _ => 1);
        _ = emptyCache.GetOrCreate(GodotStyleBoxEmptySpec.Uniform(4f, 6f));
        _ = emptyCache.GetOrCreate(GodotStyleBoxEmptySpec.Uniform(4.1f, 6.1f));

        Assert.Multiple(() =>
        {
            Assert.That(flatCache.Misses, Is.EqualTo(3));
            Assert.That(flatCache.Hits, Is.EqualTo(1));
            Assert.That(textureCache.Misses, Is.EqualTo(3));
            Assert.That(textureCache.Hits, Is.EqualTo(1));
            Assert.That(textureCache.Count, Is.EqualTo(2));
            Assert.That(emptyCache.Misses, Is.EqualTo(1));
            Assert.That(emptyCache.Hits, Is.EqualTo(1));
        });
    }

    /// <summary>验证逐边安全区夹取、SubViewport 不受外层 ContentScaleFactor 污染及两趟无棘轮富文本收敛高度。</summary>
    [Test]
    public void LayoutMeasure_PerEdgeInsetsSubViewportAndRichTextConvergence_Should_BehaveAccurately()
    {
        var viewport = new Rect2(0f, 0f, 1280f, 720f);
        var insets = new SafeAreaInsets(Left: 40, Top: 80, Right: 20, Bottom: 60);
        var topAnchor = new Rect2(10f, 40f, 100f, 30f);
        var popover = GodotUiLayoutMeasure.ComputeClampedPopoverRect(
            topAnchor,
            new Vector2(200f, 100f),
            viewport,
            PopoverPlacement.AboveOrBelow,
            insets,
            gap: 8f);

        var modal = GodotUiLayoutMeasure.ComputeCenteredModalRect(
            new Vector2(1280f, 720f),
            new Vector2(400f, 200f),
            insets);

        // SubViewport 尺寸 640x360 不应被宿主窗口 2x ContentScaleFactor 除半。
        var subViewportLogical = GodotUiLayoutMeasure.ComputeLogicalViewportSize(
            new Vector2(640f, 360f),
            new Vector2I(640, 360),
            contentScaleFactor: 2f,
            isSubViewport: true);

        // Window 物理尺寸与可见矩形一致且 ContentScaleFactor = 2 时需折算为逻辑尺寸。
        var windowLogical = GodotUiLayoutMeasure.ComputeLogicalViewportSize(
            new Vector2(2560f, 1440f),
            new Vector2I(2560, 1440),
            contentScaleFactor: 2f,
            isSubViewport: false);

        // 两趟收敛允许第二趟从过高的首趟值自然收缩（无棘轮），且在第二趟为 0 时回退首趟。
        var shrunk = GodotUiLayoutMeasure.ComputeConvergedRichTextHeight(pass1ContentHeight: 180f, pass2ContentHeight: 92.2f);
        var fallback = GodotUiLayoutMeasure.ComputeConvergedRichTextHeight(pass1ContentHeight: 64.4f, pass2ContentHeight: 0f, minHeight: 40f);

        Assert.Multiple(() =>
        {
            Assert.That(popover.Position.X, Is.EqualTo(40f));
            Assert.That(popover.Position.Y, Is.GreaterThanOrEqualTo(80f));
            Assert.That(popover.End.Y, Is.LessThanOrEqualTo(720f - 60f));

            Assert.That(modal.Position.X, Is.EqualTo(40f + ((1280f - 40f - 20f - 400f) * 0.5f)));
            Assert.That(modal.Position.Y, Is.EqualTo(80f + ((720f - 80f - 60f - 200f) * 0.5f)));

            Assert.That(subViewportLogical, Is.EqualTo(new Vector2(640f, 360f)));
            Assert.That(windowLogical, Is.EqualTo(new Vector2(1280f, 720f)));

            Assert.That(shrunk, Is.EqualTo(93f));
            Assert.That(fallback, Is.EqualTo(65f));
        });
    }

    /// <summary>验证锚定浮层的外部滚轮不关闭默认策略以及取消键独立于外部点击开关的决策。</summary>
    [Test]
    public void GodotAnchoredPopover_ScrollAndCancelDecisions_Should_BeIndependent()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotAnchoredPopover.IsScrollWheelButton(MouseButton.WheelUp), Is.True);
            Assert.That(GodotAnchoredPopover.IsScrollWheelButton(MouseButton.WheelDown), Is.True);
            Assert.That(GodotAnchoredPopover.IsScrollWheelButton(MouseButton.WheelLeft), Is.True);
            Assert.That(GodotAnchoredPopover.IsScrollWheelButton(MouseButton.WheelRight), Is.True);
            Assert.That(GodotAnchoredPopover.IsScrollWheelButton(MouseButton.Left), Is.False);

            // 默认 DismissOnOutsideScroll=false 时，外部滚轮不应关闭，外部左键点击应关闭。
            Assert.That(
                GodotAnchoredPopover.ShouldDismissOnOutsideMouseButton(
                    MouseButton.WheelDown,
                    dismissOnOutsideClick: true,
                    dismissOnOutsideScroll: false),
                Is.False);
            Assert.That(
                GodotAnchoredPopover.ShouldDismissOnOutsideMouseButton(
                    MouseButton.WheelDown,
                    dismissOnOutsideClick: false,
                    dismissOnOutsideScroll: true),
                Is.True);
            Assert.That(
                GodotAnchoredPopover.ShouldDismissOnOutsideMouseButton(
                    MouseButton.Left,
                    dismissOnOutsideClick: true,
                    dismissOnOutsideScroll: false),
                Is.True);

            // 取消键/手柄 B 关闭独立于 DismissOnOutsideClick。
            Assert.That(GodotAnchoredPopover.ShouldDismissOnCancelInput(dismissOnCancel: true, isCancelInput: true), Is.True);
            Assert.That(GodotAnchoredPopover.ShouldDismissOnCancelInput(dismissOnCancel: false, isCancelInput: true), Is.False);
        });
    }

    /// <summary>验证悬停提示宽度下限解除 240px 强制、祖先自动悬停匹配与富文本标志状态机。</summary>
    [Test]
    public void GodotTooltipOverlay_WidthBoundsAutoHoverAndRichTextState_Should_WorkCleanly()
    {
        var (defaultMin, defaultMax) = GodotTooltipOverlay.ComputeTooltipWidthBounds(minWidth: 0f, maxWidth: 320f);
        var (customMin, clampedMax) = GodotTooltipOverlay.ComputeTooltipWidthBounds(minWidth: 400f, maxWidth: 260f);

        var root = new FakeNode("Root", parent: null);
        var button = new FakeNode("Button", parent: root);
        var icon = new FakeNode("Icon", parent: button);
        var registered = new HashSet<FakeNode> { button };

        var matched = GodotTooltipOverlay.FindMatchingAutoHoverTarget(
            icon,
            static n => n.Parent,
            n => registered.Contains(n));
        var unmatched = GodotTooltipOverlay.FindMatchingAutoHoverTarget(
            root,
            static n => n.Parent,
            n => registered.Contains(n));

        var sm = new TooltipHoverStateMachine(hoverDelaySeconds: 0.0, switchDelaySeconds: 0.0);
        var changed = sm.RequestShow("item", "[b]Sword[/b]", new Rect2(0f, 0f, 40f, 40f), "Weapon", isRichText: true);

        Assert.Multiple(() =>
        {
            Assert.That(defaultMin, Is.EqualTo(0f));
            Assert.That(defaultMax, Is.EqualTo(320f));
            Assert.That(customMin, Is.EqualTo(260f));
            Assert.That(clampedMax, Is.EqualTo(260f));
            Assert.That(matched, Is.SameAs(button));
            Assert.That(unmatched, Is.Null);
            Assert.That(changed, Is.True);
            Assert.That(sm.ActiveIsRichText, Is.True);
        });
    }

    /// <summary>验证轻提示六种对齐预设、溢出等待队列与退出动画占位槽行为。</summary>
    [Test]
    public void ToastQueueAndStack_AlignmentOverflowAndExitHold_Should_WorkTogether()
    {
        foreach (var alignment in Enum.GetValues<ToastAlignment>())
        {
            var (Preset, GrowHorizontal, GrowVertical, StackAlignment) = GodotToastStack.ResolveAlignmentLayout(alignment);
            Assert.That(Enum.IsDefined(Preset), Is.True);
        }

        var bottomCenter = GodotToastStack.ResolveAlignmentLayout(ToastAlignment.BottomCenter);
        var topLeft = GodotToastStack.ResolveAlignmentLayout(ToastAlignment.TopLeft);
        var controller = new ToastQueueController(maxVisible: 2, defaultDurationSeconds: 1.0)
        {
            MaxQueuedItems = 3,
            ExitHoldDurationSeconds = 0.5,
        };
        var first = controller.Enqueue("A", durationSeconds: 1.0)!;
        _ = controller.Enqueue("B", durationSeconds: 2.0)!;
        _ = controller.Enqueue("C", ToastSeverity.Info, durationSeconds: 1.0, priority: ToastPriority.Normal)!;
        var queuedHigh = controller.Enqueue("D", ToastSeverity.Warning, durationSeconds: 1.0, priority: ToastPriority.High)!;

        Assert.That(controller.Update(1.05), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(bottomCenter.Preset, Is.EqualTo(Control.LayoutPreset.CenterBottom));
            Assert.That(bottomCenter.GrowVertical, Is.EqualTo(Control.GrowDirection.Begin));
            Assert.That(topLeft.Preset, Is.EqualTo(Control.LayoutPreset.TopLeft));
            Assert.That(topLeft.GrowHorizontal, Is.EqualTo(Control.GrowDirection.End));
            Assert.That(controller.ActiveMessages, Has.Count.EqualTo(1));
            Assert.That(controller.ExitingMessages[0].Id, Is.EqualTo(first.Id));
            Assert.That(controller.OccupiedSlotCount, Is.EqualTo(2));
            Assert.That(controller.QueuedMessages, Has.Count.EqualTo(2));
        });

        Assert.That(controller.Update(0.55), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(controller.ExitingMessages, Is.Empty);
            Assert.That(controller.ActiveMessages, Has.Count.EqualTo(2));
            Assert.That(controller.ActiveMessages[1].Id, Is.EqualTo(queuedHigh.Id));
            Assert.That(controller.QueuedMessages, Has.Count.EqualTo(1));
        });
    }

    /// <summary>验证轻提示走廊像素高度预算控制与高度上报。</summary>
    [Test]
    public void ToastQueueController_CorridorHeightBudget_Should_QueueOverflowByMeasuredHeight()
    {
        var heightBudgeted = new ToastQueueController(maxVisible: 5, defaultDurationSeconds: 2.0)
        {
            MaxQueuedItems = 4,
            MaxCorridorHeightPx = 130f,
            DefaultEstimatedItemHeightPx = 60f,
            ItemSpacingPx = 8f,
        };
        var h1 = heightBudgeted.Enqueue("H1")!;
        heightBudgeted.ReportItemHeight(h1.Id, 60f);
        var h2 = heightBudgeted.Enqueue("H2")!;
        heightBudgeted.ReportItemHeight(h2.Id, 60f);
        _ = heightBudgeted.Enqueue("H3")!;

        Assert.Multiple(() =>
        {
            Assert.That(heightBudgeted.ActiveMessages, Has.Count.EqualTo(2));
            Assert.That(heightBudgeted.QueuedMessages, Has.Count.EqualTo(1));
            Assert.That(heightBudgeted.ComputeOccupiedCorridorHeightPx(), Is.EqualTo(128f));
        });
    }

    /// <summary>验证确认对话框单按钮通知参数、默认预设拷贝、焦点按钮尊重与独立手柄取消识别。</summary>
    [Test]
    public void GodotConfirmDialog_NoticePresetFocusRespectAndGamepadCancel_Should_WorkCorrectly()
    {
        var noticeArgs = ConfirmDialogArgs.Notice("Notice", "Saved to cloud", "Got it");
        var preset = new GodotConfirmDialogOptions { MinWidth = 480f, MaxWidth = 640f, OpenCueId = "ui_open" };
        var cloned = preset.Clone();
        cloned.MinWidth = 500f;

        Assert.Multiple(() =>
        {
            Assert.That(noticeArgs.HideCancelButton, Is.True);
            Assert.That(noticeArgs.ConfirmText, Is.EqualTo("Got it"));
            Assert.That(preset.MinWidth, Is.EqualTo(480f));
            Assert.That(cloned.OpenCueId, Is.EqualTo("ui_open"));
            Assert.That(
                GodotConfirmDialog.ResolveActionChoice(UiInputAction.Confirm, isDestructive: false, hideCancelButton: false, GodotConfirmDialog.FocusedDialogButton.Cancel),
                Is.EqualTo(ConfirmDialogChoice.Cancelled));
            Assert.That(
                GodotConfirmDialog.ResolveActionChoice(UiInputAction.Confirm, isDestructive: true, hideCancelButton: false, GodotConfirmDialog.FocusedDialogButton.Secondary),
                Is.EqualTo(ConfirmDialogChoice.Secondary));
            Assert.That(
                GodotConfirmDialog.ResolveActionChoice(UiInputAction.Confirm, isDestructive: true, hideCancelButton: false, GodotConfirmDialog.FocusedDialogButton.None),
                Is.Null);
            Assert.That(
                GodotConfirmDialog.ResolveActionChoice(UiInputAction.Confirm, isDestructive: true, hideCancelButton: false, GodotConfirmDialog.FocusedDialogButton.Confirm),
                Is.EqualTo(ConfirmDialogChoice.Confirmed));
            Assert.That(
                GodotConfirmDialog.ResolveActionChoice(UiInputAction.Cancel, isDestructive: false, hideCancelButton: true, GodotConfirmDialog.FocusedDialogButton.None),
                Is.EqualTo(ConfirmDialogChoice.Confirmed));
            Assert.That(GodotConfirmDialog.IsStandaloneCancelInput(isEscapePressed: false, isUiCancelActionPressed: false, isGamepadCancelPressed: true), Is.True);
            Assert.That(GodotConfirmDialog.IsStandaloneCancelInput(isEscapePressed: false, isUiCancelActionPressed: true, isGamepadCancelPressed: false), Is.True);
            Assert.That(GodotConfirmDialog.IsStandaloneCancelInput(isEscapePressed: false, isUiCancelActionPressed: false, isGamepadCancelPressed: false), Is.False);
        });
    }

    /// <summary>验证开屏覆盖层模态挂起状态机的嵌套计数、状态恢复与期间隐藏失效保护。</summary>
    [Test]
    public void GodotSplashOverlay_ModalSuspendState_Should_HandleNestingAndHideInvalidation()
    {
        var state = new GodotSplashOverlay.SplashModalSuspendState();
        var outerEntered = state.Enter(
            sessionVersion: 3,
            wasVisible: true,
            wasBlockingInput: true,
            wasBackdropVisible: true,
            backdropMouseFilter: Control.MouseFilterEnum.Stop);
        var innerEntered = state.Enter(
            sessionVersion: 3,
            wasVisible: false,
            wasBlockingInput: false,
            wasBackdropVisible: false,
            backdropMouseFilter: Control.MouseFilterEnum.Ignore);
        var innerExit = state.Exit(currentSessionVersion: 3);
        var outerExit = state.Exit(currentSessionVersion: 3);

        // 若挂起期间调用了 HideImmediately，退出挂起时绝不应误恢复遮罩。
        _ = state.Enter(4, wasVisible: true, wasBlockingInput: true, wasBackdropVisible: true, Control.MouseFilterEnum.Stop);
        state.InvalidateOnHide();
        var invalidatedExit = state.Exit(currentSessionVersion: 5);

        Assert.Multiple(() =>
        {
            Assert.That(outerEntered, Is.True);
            Assert.That(innerEntered, Is.False);
            Assert.That(innerExit.ShouldRestore, Is.False);
            Assert.That(outerExit.ShouldRestore, Is.True);
            Assert.That(outerExit.Visible, Is.True);
            Assert.That(outerExit.BlockInput, Is.True);
            Assert.That(outerExit.BackdropMouseFilter, Is.EqualTo(Control.MouseFilterEnum.Stop));
            Assert.That(invalidatedExit.ShouldRestore, Is.False);
            Assert.That(state.IsSuspended, Is.False);
        });
    }

    /// <summary>验证方向焦点链以及“标签栏+主体+页脚”与“纵向动作+页脚”焦点图连线拓扑。</summary>
    [Test]
    public void GodotFocusHelper_FocusGraphBuilders_Should_WireDeterministicNeighbors()
    {
        var tab1 = new FakeNode("Tab1", parent: null);
        var tab2 = new FakeNode("Tab2", parent: null);
        var body1 = new FakeNode("Body1", parent: null);
        var body2 = new FakeNode("Body2", parent: null);
        var footer1 = new FakeNode("Footer1", parent: null);
        var footer2 = new FakeNode("Footer2", parent: null);

        var tabGraph = GodotFocusHelper.ComputeHorizontalTabsAndFooterEdges(
            [tab1, tab2],
            [body1, body2],
            [footer1, footer2],
            wrapHorizontal: true);

        var verticalGraph = GodotFocusHelper.ComputeVerticalActionsAndFooterEdges(
            [body1, body2],
            [footer1, footer2],
            wrapVertical: true,
            wrapFooterHorizontal: false);

        Assert.Multiple(() =>
        {
            Assert.That(tabGraph, Does.Contain(new GodotFocusHelper.FocusNeighborEdge<FakeNode>(tab1, Side.Right, tab2)));
            Assert.That(tabGraph, Does.Contain(new GodotFocusHelper.FocusNeighborEdge<FakeNode>(tab2, Side.Right, tab1)));
            Assert.That(tabGraph, Does.Contain(new GodotFocusHelper.FocusNeighborEdge<FakeNode>(tab2, Side.Bottom, body1)));
            Assert.That(tabGraph, Does.Contain(new GodotFocusHelper.FocusNeighborEdge<FakeNode>(body1, Side.Top, tab1)));
            Assert.That(tabGraph, Does.Contain(new GodotFocusHelper.FocusNeighborEdge<FakeNode>(body2, Side.Bottom, footer1)));
            Assert.That(tabGraph, Does.Contain(new GodotFocusHelper.FocusNeighborEdge<FakeNode>(footer2, Side.Top, body2)));

            Assert.That(verticalGraph, Does.Contain(new GodotFocusHelper.FocusNeighborEdge<FakeNode>(body1, Side.Bottom, body2)));
            Assert.That(verticalGraph, Does.Contain(new GodotFocusHelper.FocusNeighborEdge<FakeNode>(body2, Side.Bottom, footer1)));
            Assert.That(verticalGraph, Does.Contain(new GodotFocusHelper.FocusNeighborEdge<FakeNode>(footer2, Side.Top, body2)));
            Assert.That(verticalGraph, Does.Contain(new GodotFocusHelper.FocusNeighborEdge<FakeNode>(body1, Side.Top, footer1)));
            Assert.That(verticalGraph, Does.Contain(new GodotFocusHelper.FocusNeighborEdge<FakeNode>(footer2, Side.Bottom, body1)));
            Assert.That(verticalGraph, Does.Not.Contain(new GodotFocusHelper.FocusNeighborEdge<FakeNode>(footer2, Side.Right, footer1)));
        });
    }

    /// <summary>验证离线子树中跨独立容器（如 Tabs 与 Footer）的公共祖先相对路径计算与无公共祖先回退。</summary>
    [Test]
    public void GodotFocusHelper_ComputeRelativeNodePath_Should_ResolveCrossContainerDetachedPaths()
    {
        var pageRoot = new FakeNode("PageRoot", parent: null);
        var tabsBox = new FakeNode("Tabs", parent: pageRoot);
        var tab1 = new FakeNode("Tab1", parent: tabsBox);
        var tab2 = new FakeNode("Tab2", parent: tabsBox);
        var footerBox = new FakeNode("Footer", parent: pageRoot);
        var okButton = new FakeNode("OkButton", parent: footerBox);
        var detachedOtherRoot = new FakeNode("OtherRoot", parent: null);

        var crossContainer = GodotFocusHelper.ComputeRelativeNodePath(
            tab1,
            okButton,
            static n => n.Parent,
            static n => n.Name);
        var sibling = GodotFocusHelper.ComputeRelativeNodePath(
            tab1,
            tab2,
            static n => n.Parent,
            static n => n.Name);
        var self = GodotFocusHelper.ComputeRelativeNodePath(
            tab1,
            tab1,
            static n => n.Parent,
            static n => n.Name);
        var unrelated = GodotFocusHelper.ComputeRelativeNodePath(
            tab1,
            detachedOtherRoot,
            static n => n.Parent,
            static n => n.Name);

        Assert.Multiple(() =>
        {
            Assert.That(crossContainer, Is.EqualTo("../../Footer/OkButton"));
            Assert.That(sibling, Is.EqualTo("../Tab2"));
            Assert.That(self, Is.EqualTo("."));
            Assert.That(unrelated, Is.Null);
        });
    }

    private sealed class FakeNode(string name, FakeNode? parent)
    {
        /// <summary>获取节点名称。</summary>
        public string Name { get; } = name;

        /// <summary>获取父节点引用。</summary>
        public FakeNode? Parent { get; } = parent;
    }
}
