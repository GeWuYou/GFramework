// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     Godot 4 自动换行标签与容器的同步布局测量工具：
///     在调用 <see cref="Control.GetCombinedMinimumSize" /> 之前按目标可用宽度预热子树内所有启用自动换行的 <see cref="Label" />，
///     规避隐藏态首次显示或宽度变化时容器延后排布导致的单字符竖条高度爆炸。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Traverses live Godot Control hierarchy and Theme metrics.")]
public static class GodotUiLayoutMeasure
{
    /// <summary>
    ///     按目标宽度同步测量 <see cref="RichTextLabel" /> 的内容高度，避免隐藏或刚赋值时取到过期高度。
    /// </summary>
    /// <param name="label">目标富文本标签。</param>
    /// <param name="width">目标排版宽度（像素）。</param>
    /// <param name="minHeight">返回高度下限（像素）。</param>
    /// <returns>不小于 <paramref name="minHeight" /> 的内容高度（像素）。</returns>
    public static float MeasureRichTextHeightForWidth(RichTextLabel label, float width, float minHeight = 0f)
    {
        ArgumentNullException.ThrowIfNull(label);
        if (!label.IsInsideTree() || width <= 0.5f)
        {
            return minHeight;
        }

        var safeWidth = MathF.Max(1f, width);
        label.Size = new Vector2(safeWidth, label.Size.Y);
        var contentHeight = MathF.Max(label.GetContentHeight(), label.GetCombinedMinimumSize().Y);
        return MathF.Max(minHeight, MathF.Ceiling(contentHeight));
    }

    /// <summary>
    ///     计算锚定在目标控件矩形旁的浮层矩形，优先置于下方（空间不足时自动翻转至上方），并夹取在视口安全边距内（纯托管数学函数）。
    /// </summary>
    /// <param name="anchorRect">锚点控件全局矩形。</param>
    /// <param name="contentSize">浮层内容尺寸。</param>
    /// <param name="viewportRect">可视视口矩形。</param>
    /// <param name="margin">距视口边缘的最小留白（像素，默认 <c>8f</c>）。</param>
    /// <param name="gap">浮层与锚点之间的间距（像素，默认 <c>6f</c>）。</param>
    /// <returns>位于视口安全区内的浮层矩形。</returns>
    public static Rect2 ComputeClampedPopoverRect(
        Rect2 anchorRect,
        Vector2 contentSize,
        Rect2 viewportRect,
        float margin = 8f,
        float gap = 6f) =>
        ComputeClampedPopoverRect(anchorRect, contentSize, viewportRect, PopoverPlacement.BelowOrAbove, margin, gap);

    /// <summary>
    ///     按指定停靠方向计算锚定在目标控件矩形旁的浮层矩形，空间不足时沿对应轴自动翻转，并夹取在视口安全边距内（纯托管数学函数）。
    /// </summary>
    /// <param name="anchorRect">锚点控件全局矩形。</param>
    /// <param name="contentSize">浮层内容尺寸。</param>
    /// <param name="viewportRect">可视视口矩形。</param>
    /// <param name="placement">首选停靠方向与自动翻转策略。</param>
    /// <param name="margin">距视口边缘的最小留白（像素，默认 <c>8f</c>）。</param>
    /// <param name="gap">浮层与锚点之间的间距（像素，默认 <c>6f</c>）。</param>
    /// <returns>位于视口安全区内的浮层矩形。</returns>
    public static Rect2 ComputeClampedPopoverRect(
        Rect2 anchorRect,
        Vector2 contentSize,
        Rect2 viewportRect,
        PopoverPlacement placement,
        float margin = 8f,
        float gap = 6f)
    {
        var safeMargin = MathF.Max(0f, margin);
        var safeGap = MathF.Max(0f, gap);
        var maxWidth = MathF.Max(1f, viewportRect.Size.X - (safeMargin * 2f));
        var maxHeight = MathF.Max(1f, viewportRect.Size.Y - (safeMargin * 2f));
        var width = Math.Clamp(MathF.Max(1f, contentSize.X), 1f, maxWidth);
        var height = Math.Clamp(MathF.Max(1f, contentSize.Y), 1f, maxHeight);

        var minX = viewportRect.Position.X + safeMargin;
        var maxX = MathF.Max(minX, viewportRect.End.X - safeMargin - width);
        var minY = viewportRect.Position.Y + safeMargin;
        var maxY = MathF.Max(minY, viewportRect.End.Y - safeMargin - height);

        if (placement is PopoverPlacement.LeftOrRight or PopoverPlacement.RightOrLeft)
        {
            var leftX = anchorRect.Position.X - safeGap - width;
            var rightX = anchorRect.End.X + safeGap;
            var x = ResolveAxisWithFlip(
                preferPrimary: placement == PopoverPlacement.LeftOrRight,
                primaryCoord: leftX,
                secondaryCoord: rightX,
                primaryFits: leftX >= minX,
                secondaryFits: rightX <= maxX,
                minCoord: minX,
                maxCoord: maxX);
            var y = Math.Clamp(anchorRect.Position.Y, minY, maxY);
            return new Rect2(x, y, width, height);
        }

        var clampedX = Math.Clamp(anchorRect.Position.X, minX, maxX);
        var belowY = anchorRect.End.Y + safeGap;
        var aboveY = anchorRect.Position.Y - safeGap - height;
        var resolvedY = ResolveAxisWithFlip(
            preferPrimary: placement != PopoverPlacement.AboveOrBelow,
            primaryCoord: belowY,
            secondaryCoord: aboveY,
            primaryFits: belowY <= maxY,
            secondaryFits: aboveY >= minY,
            minCoord: minY,
            maxCoord: maxY);
        return new Rect2(clampedX, resolvedY, width, height);
    }

    /// <summary>
    ///     沿单一布局轴在首选方向与翻转方向间选择可完整落入安全区内的坐标：
    ///     若首选侧满足边界则采纳首选侧；否则若对侧满足边界则翻转至对侧；若两侧均超出安全区，则保守保留首选侧并将其钳制在
    ///     <c>[minCoord, maxCoord]</c> 内，保证浮层始终可见且不溢出视口留白。
    /// </summary>
    private static float ResolveAxisWithFlip(
        bool preferPrimary,
        float primaryCoord,
        float secondaryCoord,
        bool primaryFits,
        bool secondaryFits,
        float minCoord,
        float maxCoord)
    {
        var first = preferPrimary ? primaryCoord : secondaryCoord;
        var second = preferPrimary ? secondaryCoord : primaryCoord;
        var firstFits = preferPrimary ? primaryFits : secondaryFits;
        var secondFits = preferPrimary ? secondaryFits : primaryFits;

        if (firstFits)
        {
            return Math.Clamp(first, minCoord, maxCoord);
        }

        if (secondFits)
        {
            return Math.Clamp(second, minCoord, maxCoord);
        }

        return Math.Clamp(first, minCoord, maxCoord);
    }

    /// <summary>
    ///     计算在视口内居中且受安全留白约束的模态弹窗矩形（纯托管数学函数）。
    /// </summary>
    /// <param name="viewportSize">视口像素尺寸。</param>
    /// <param name="preferredSize">期望弹窗尺寸。</param>
    /// <param name="margin">四边最小留白（像素，默认 <c>24f</c>）。</param>
    /// <returns>居中并夹取后的模态弹窗矩形。</returns>
    public static Rect2 ComputeCenteredModalRect(Vector2 viewportSize, Vector2 preferredSize, float margin = 24f)
    {
        var safeMargin = MathF.Max(0f, margin);
        var maxW = MathF.Max(1f, viewportSize.X - (safeMargin * 2f));
        var maxH = MathF.Max(1f, viewportSize.Y - (safeMargin * 2f));
        var w = Math.Clamp(MathF.Max(1f, preferredSize.X), 1f, maxW);
        var h = Math.Clamp(MathF.Max(1f, preferredSize.Y), 1f, maxH);
        return new Rect2((viewportSize.X - w) * 0.5f, (viewportSize.Y - h) * 0.5f, w, h);
    }

    /// <summary>
    ///     解析控件所在视口的逻辑 UI 尺寸（自动考虑 <see cref="Window.ContentScaleFactor" />，避免物理像素与逻辑像素混用）。
    /// </summary>
    /// <param name="control">场景树中的参考控件。</param>
    /// <returns>逻辑视口尺寸；未入树或不可用时返回 <see cref="Vector2.Zero" />。</returns>
    public static Vector2 ResolveLogicalViewportSize(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);
        if (!GodotObject.IsInstanceValid(control) || !control.IsInsideTree())
        {
            return Vector2.Zero;
        }

        var viewport = control.GetViewport();
        var visibleRectSize = viewport?.GetVisibleRect().Size ?? Vector2.Zero;
        var window = viewport as Window ?? control.GetWindow();
        var windowSize = window is not null && GodotObject.IsInstanceValid(window) ? window.Size : Vector2I.Zero;
        var scaleFactor = window is not null && GodotObject.IsInstanceValid(window) ? window.ContentScaleFactor : 1f;
        return ComputeLogicalViewportSize(visibleRectSize, windowSize, scaleFactor);
    }

    /// <summary>
    ///     根据视口可见矩形、窗口物理尺寸与内容缩放因子计算逻辑 UI 视口尺寸（纯托管数学函数）。
    /// </summary>
    /// <param name="visibleRectSize"><c>Viewport.GetVisibleRect().Size</c>。</param>
    /// <param name="windowSize">窗口像素尺寸。</param>
    /// <param name="contentScaleFactor">窗口 <c>ContentScaleFactor</c>。</param>
    /// <returns>逻辑 UI 视口尺寸。</returns>
    public static Vector2 ComputeLogicalViewportSize(Vector2 visibleRectSize, Vector2I windowSize, float contentScaleFactor)
    {
        var safeScale = float.IsFinite(contentScaleFactor) && contentScaleFactor > 0.01f ? contentScaleFactor : 1f;
        if (visibleRectSize.X > 0.5f && visibleRectSize.Y > 0.5f &&
            float.IsFinite(visibleRectSize.X) && float.IsFinite(visibleRectSize.Y))
        {
            if (MathF.Abs(safeScale - 1f) > 0.001f &&
                windowSize.X > 0 && windowSize.Y > 0 &&
                MathF.Abs(visibleRectSize.X - windowSize.X) <= 1.5f &&
                MathF.Abs(visibleRectSize.Y - windowSize.Y) <= 1.5f)
            {
                return new Vector2(visibleRectSize.X / safeScale, visibleRectSize.Y / safeScale);
            }

            return visibleRectSize;
        }

        if (windowSize.X > 0 && windowSize.Y > 0)
        {
            return new Vector2(windowSize.X / safeScale, windowSize.Y / safeScale);
        }

        return Vector2.Zero;
    }

    /// <summary>
    ///     将模态面板夹取至当前逻辑视口安全区内，复位缩放/枢轴，并同步重排内部自动换行标签与父容器布局。
    /// </summary>
    /// <param name="modal">待夹取与复位的模态面板控件。</param>
    /// <param name="preferredSize">期望模态尺寸；某维度不大于 0 时回退使用控件当前最小尺寸或现有尺寸。</param>
    /// <param name="margin">距视口四边的安全留白（像素，默认 <c>24f</c>）。</param>
    /// <param name="center">为 <see langword="true" /> 时在视口内居中；否则保持当前位置并仅夹取防越界。</param>
    /// <returns>应用后的逻辑模态矩形；控件未入树或视口无效时返回空矩形。</returns>
    public static Rect2 ClampAndResetModal(
        Control modal,
        Vector2 preferredSize,
        float margin = 24f,
        bool center = true)
    {
        ArgumentNullException.ThrowIfNull(modal);
        if (!GodotObject.IsInstanceValid(modal) || !modal.IsInsideTree())
        {
            return default;
        }

        var viewportSize = ResolveLogicalViewportSize(modal);
        if (viewportSize.X <= 1f || viewportSize.Y <= 1f)
        {
            return default;
        }

        var fallbackSize = modal.GetCombinedMinimumSize();
        var effectivePreferred = new Vector2(
            preferredSize.X > 0.5f ? preferredSize.X : MathF.Max(modal.Size.X, fallbackSize.X),
            preferredSize.Y > 0.5f ? preferredSize.Y : MathF.Max(modal.Size.Y, fallbackSize.Y));

        var clamped = ComputeClampedModalRect(viewportSize, effectivePreferred, modal.Position, margin, center);
        modal.Scale = Vector2.One;
        modal.PivotOffset = Vector2.Zero;
        if (modal.CustomMinimumSize.X > clamped.Size.X || modal.CustomMinimumSize.Y > clamped.Size.Y)
        {
            modal.CustomMinimumSize = new Vector2(
                MathF.Min(modal.CustomMinimumSize.X, clamped.Size.X),
                MathF.Min(modal.CustomMinimumSize.Y, clamped.Size.Y));
        }

        if (modal.TopLevel || modal.GetParent() is not Container)
        {
            modal.Position = clamped.Position;
            modal.Size = clamped.Size;
        }
        else
        {
            modal.CustomMinimumSize = clamped.Size;
        }

        SyncWrappedLabelWidths(modal, clamped.Size.X);
        modal.UpdateMinimumSize();
        PropagateQueueSortToAncestors(modal);
        return clamped;
    }

    /// <summary>
    ///     使用控件当前组合最小尺寸/现有尺寸将模态面板夹取至逻辑视口安全区并复位变换。
    /// </summary>
    /// <param name="modal">待夹取与复位的模态面板控件。</param>
    /// <param name="margin">距视口四边的安全留白（像素，默认 <c>24f</c>）。</param>
    /// <param name="center">是否居中定位（默认 <see langword="true" />）。</param>
    /// <returns>应用后的逻辑模态矩形。</returns>
    public static Rect2 ClampAndResetModal(Control modal, float margin = 24f, bool center = true) =>
        ClampAndResetModal(modal, Vector2.Zero, margin, center);

    /// <summary>
    ///     计算受逻辑视口安全区约束的模态矩形（支持居中或保持当前位置夹取，纯托管数学函数）。
    /// </summary>
    /// <param name="viewportSize">逻辑视口尺寸。</param>
    /// <param name="preferredSize">期望模态尺寸。</param>
    /// <param name="currentPosition">当前位置（仅在 <paramref name="center" /> 为 <see langword="false" /> 时使用）。</param>
    /// <param name="margin">四边最小留白（像素）。</param>
    /// <param name="center">是否居中定位。</param>
    /// <returns>夹取后的模态矩形。</returns>
    public static Rect2 ComputeClampedModalRect(
        Vector2 viewportSize,
        Vector2 preferredSize,
        Vector2 currentPosition,
        float margin = 24f,
        bool center = true)
    {
        var centered = ComputeCenteredModalRect(viewportSize, preferredSize, margin);
        if (center)
        {
            return centered;
        }

        var safeMargin = MathF.Max(0f, margin);
        var maxX = MathF.Max(safeMargin, viewportSize.X - safeMargin - centered.Size.X);
        var maxY = MathF.Max(safeMargin, viewportSize.Y - safeMargin - centered.Size.Y);
        var x = Math.Clamp(float.IsFinite(currentPosition.X) ? currentPosition.X : centered.Position.X, safeMargin, maxX);
        var y = Math.Clamp(float.IsFinite(currentPosition.Y) ? currentPosition.Y : centered.Position.Y, safeMargin, maxY);
        return new Rect2(x, y, centered.Size.X, centered.Size.Y);
    }

    /// <summary>
    ///     按目标面板总宽度同步预热面板子树内自动换行标签，并返回不小于 <paramref name="minHeight" /> 的精确容器高度。
    /// </summary>
    /// <param name="panel">待测量的面板容器。</param>
    /// <param name="panelWidth">目标面板总宽度（像素）。</param>
    /// <param name="minHeight">返回高度下限（像素）。</param>
    /// <returns>预热后的面板最小高度（像素）。</returns>
    public static float MeasurePanelHeightForWidth(PanelContainer panel, float panelWidth, float minHeight = 0f)
    {
        ArgumentNullException.ThrowIfNull(panel);
        if (!panel.IsInsideTree())
        {
            return minHeight;
        }

        SyncWrappedLabelWidths(panel, panelWidth);
        return MathF.Max(minHeight, MathF.Ceiling(panel.GetCombinedMinimumSize().Y));
    }

    /// <summary>
    ///     按指定可用宽度递归同步控件子树中可见自动换行 <see cref="Label" /> 的排版宽度，使父容器最小尺寸缓存立即生效。
    /// </summary>
    /// <param name="root">子树根控件。</param>
    /// <param name="availableWidth">当前节点可用宽度（像素）。</param>
    public static void SyncWrappedLabelWidths(Control root, float availableWidth)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (!root.IsInsideTree() || !root.Visible || availableWidth <= 0.5f)
        {
            return;
        }

        switch (root)
        {
            case Label label:
                SyncWrappedLabelWidth(label, availableWidth);
                return;
            case PanelContainer panel:
                var style = panel.GetThemeStylebox("panel");
                var panelInnerW = MathF.Max(1f, availableWidth - (style?.GetMinimumSize().X ?? 0f));
                SyncChildrenWidth(panel, panelInnerW);
                panel.QueueSort();
                return;
            case MarginContainer margin:
                var padX = margin.GetThemeConstant("margin_left") + margin.GetThemeConstant("margin_right");
                SyncChildrenWidth(margin, MathF.Max(1f, availableWidth - padX));
                margin.QueueSort();
                return;
            case GridContainer grid:
                SyncGridChildrenWidths(grid, availableWidth);
                grid.QueueSort();
                return;
            case ScrollContainer scroll:
                SyncScrollChildrenWidths(scroll, availableWidth);
                scroll.QueueSort();
                return;
            case HBoxContainer hbox:
                SyncHBoxChildrenWidths(hbox, availableWidth);
                hbox.QueueSort();
                return;
            case Container container:
                SyncChildrenWidth(container, availableWidth);
                container.QueueSort();
                return;
            default:
                SyncChildrenWidth(root, availableWidth);
                return;
        }
    }

    /// <summary>
    ///     将单个启用自动换行的 <see cref="Label" /> 同步重排至目标宽度，同时保留有效高度且不清空文本，
    ///     避免首帧 Y 轴坍缩与抖动；更新后调用 <see cref="Control.UpdateMinimumSize" /> 并向上游祖先容器传播 <see cref="Container.QueueSort" />。
    /// </summary>
    /// <param name="label">目标标签控件。</param>
    /// <param name="targetWidth">目标宽度（像素）。</param>
    public static void SyncWrappedLabelWidth(Label label, float targetWidth)
    {
        ArgumentNullException.ThrowIfNull(label);
        if (!label.IsInsideTree() || !label.Visible || label.AutowrapMode == TextServer.AutowrapMode.Off)
        {
            return;
        }

        var width = ComputeWrappedWidth(targetWidth, label.CustomMinimumSize.X, label.Scale.X);
        if (MathF.Abs(label.Size.X - width) <= 0.5f)
        {
            return;
        }

        // 绝不将 Size.Y 置零或清空 Text，保留当前有效高度以防止首帧高度坍缩/布局抖动。
        var preservedY = ComputePreservedHeight(
            label.Size.Y,
            label.CustomMinimumSize.Y,
            label.GetCombinedMinimumSize().Y);
        label.Size = new Vector2(width, preservedY);
        label.UpdateMinimumSize();
        PropagateQueueSortToAncestors(label);
    }

    /// <summary>
    ///     根据目标可用宽度、自定义最小宽度与局部水平缩放计算安全的自动换行标签局部宽度（纯托管数学函数）。
    /// </summary>
    /// <param name="targetWidth">父容器可用宽度（像素）。</param>
    /// <param name="customMinWidth">标签自定义最小宽度（像素）。</param>
    /// <param name="scaleX">标签局部水平缩放（默认 <c>1f</c>）。</param>
    /// <returns>不小于 <c>1f</c> 的目标局部宽度。</returns>
    public static float ComputeWrappedWidth(float targetWidth, float customMinWidth, float scaleX = 1f)
    {
        var safeTarget = float.IsFinite(targetWidth) ? MathF.Max(0f, targetWidth) : 0f;
        var safeScale = float.IsFinite(scaleX) && scaleX > 0.01f ? scaleX : 1f;
        var scaledTarget = MathF.Abs(safeScale - 1f) > 0.001f ? safeTarget / safeScale : safeTarget;
        var safeMin = float.IsFinite(customMinWidth) ? MathF.Max(0f, customMinWidth) : 0f;
        return MathF.Max(1f, MathF.Max(scaledTarget, safeMin));
    }

    /// <summary>
    ///     计算在宽度同步重排期间应保留的有效非零高度，避免设置 <c>Size.Y = 0</c> 导致首帧坍缩（纯托管数学函数）。
    /// </summary>
    /// <param name="currentHeight">控件当前高度。</param>
    /// <param name="customMinHeight">控件自定义最小高度。</param>
    /// <param name="combinedMinHeight">控件当前组合最小高度。</param>
    /// <returns>不小于 <c>1f</c> 的安全保留高度。</returns>
    public static float ComputePreservedHeight(float currentHeight, float customMinHeight, float combinedMinHeight)
    {
        var safeCurrent = float.IsFinite(currentHeight) ? MathF.Max(0f, currentHeight) : 0f;
        var safeCustomMin = float.IsFinite(customMinHeight) ? MathF.Max(0f, customMinHeight) : 0f;
        var safeCombinedMin = float.IsFinite(combinedMinHeight) ? MathF.Max(0f, combinedMinHeight) : 0f;
        return MathF.Max(1f, MathF.Max(safeCurrent, MathF.Max(safeCustomMin, safeCombinedMin)));
    }

    /// <summary>沿父链向上为所有祖先 <see cref="Container" />（含 <see cref="GridContainer" /> 与 <see cref="ScrollContainer" />）触发 <see cref="Container.QueueSort" />。</summary>
    /// <param name="node">起始节点。</param>
    private static void PropagateQueueSortToAncestors(Node node)
    {
        var current = node.GetParent();
        while (current is not null && GodotObject.IsInstanceValid(current))
        {
            if (current is Container container)
            {
                container.QueueSort();
            }

            current = current.GetParent();
        }
    }

    private static void SyncGridChildrenWidths(GridContainer grid, float availableWidth)
    {
        var columns = Math.Max(1, grid.Columns);
        var hSep = Math.Max(0, grid.GetThemeConstant("h_separation"));
        var cellWidth = MathF.Max(1f, (availableWidth - ((columns - 1) * hSep)) / columns);
        SyncChildrenWidth(grid, cellWidth);
    }

    private static void SyncScrollChildrenWidths(ScrollContainer scroll, float availableWidth)
    {
        var vBar = scroll.GetVScrollBar();
        var barWidth = vBar is not null && GodotObject.IsInstanceValid(vBar) && vBar.Visible
            ? MathF.Max(0f, vBar.Size.X > 0.5f ? vBar.Size.X : vBar.GetCombinedMinimumSize().X)
            : 0f;
        SyncChildrenWidth(scroll, MathF.Max(1f, availableWidth - barWidth));
    }

    private static void SyncChildrenWidth(Control container, float innerWidth)
    {
        var count = container.GetChildCount();
        for (var i = 0; i < count; i++)
        {
            if (container.GetChild(i) is Control child && child.Visible)
            {
                SyncWrappedLabelWidths(child, innerWidth);
            }
        }
    }

    private static void SyncHBoxChildrenWidths(HBoxContainer hbox, float availableWidth)
    {
        var visible = CollectVisibleChildren(hbox);
        if (visible.Count == 0)
        {
            return;
        }

        var sep = hbox.GetThemeConstant("separation");
        var fixedW = MathF.Max(0, visible.Count - 1) * sep;
        var totalRatio = 0f;
        for (var i = 0; i < visible.Count; i++)
        {
            var child = visible[i];
            if (child.SizeFlagsHorizontal.HasFlag(Control.SizeFlags.Expand))
            {
                totalRatio += MathF.Max(0.01f, child.SizeFlagsStretchRatio);
            }
            else
            {
                fixedW += child.GetCombinedMinimumSize().X;
            }
        }

        var remaining = MathF.Max(1f, availableWidth - fixedW);
        var ratioDenom = MathF.Max(0.01f, totalRatio);
        for (var i = 0; i < visible.Count; i++)
        {
            var child = visible[i];
            var childW = child.SizeFlagsHorizontal.HasFlag(Control.SizeFlags.Expand)
                ? MathF.Max(1f, remaining * (MathF.Max(0.01f, child.SizeFlagsStretchRatio) / ratioDenom))
                : MathF.Max(1f, child.GetCombinedMinimumSize().X);
            SyncWrappedLabelWidths(child, childW);
        }
    }

    private static List<Control> CollectVisibleChildren(Control container)
    {
        var count = container.GetChildCount();
        var visible = new List<Control>(count);
        for (var i = 0; i < count; i++)
        {
            if (container.GetChild(i) is Control child && child.Visible)
            {
                visible.Add(child);
            }
        }

        return visible;
    }
}
