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
public static partial class GodotUiLayoutMeasure
{
    /// <summary>
    ///     按目标宽度通过两趟无棘轮（zero-ratchet）收敛策略同步测量 <see cref="RichTextLabel" /> 的内容高度，
    ///     消除隐藏态、初次赋值或宽度由窄变宽时残留 <c>CustomMinimumSize.Y</c> 引起的高度只增不减棘轮现象。
    /// </summary>
    /// <param name="label">目标富文本标签。</param>
    /// <param name="width">目标排版宽度（像素）。</param>
    /// <param name="minHeight">返回高度下限（像素）。</param>
    /// <returns>不小于 <paramref name="minHeight" /> 的收敛内容高度（像素）。</returns>
    public static float MeasureRichTextHeightForWidth(RichTextLabel label, float width, float minHeight = 0f)
    {
        ArgumentNullException.ThrowIfNull(label);
        if (!GodotObject.IsInstanceValid(label) || !label.IsInsideTree() || width <= 0.5f)
        {
            return minHeight;
        }

        var safeWidth = MathF.Max(1f, width);
        var previousCustomMin = label.CustomMinimumSize;
        if (previousCustomMin.Y > 0f)
        {
            // 先清除历史竖向最小尺寸，防止 GetContentHeight / 布局缓存沿用旧的过高棘轮值。
            label.CustomMinimumSize = new Vector2(previousCustomMin.X, 0f);
        }

        // 第一趟：在目标宽度下将高度复位为 0 触发完整重排。
        label.Size = new Vector2(safeWidth, 0f);
        var pass1Height = label.GetContentHeight();

        // 第二趟：按首趟收敛高度重新稳定排版（解决带滚动条/段落重折在单趟下未收敛的问题）。
        label.Size = new Vector2(safeWidth, MathF.Max(1f, pass1Height));
        var pass2Height = label.GetContentHeight();
        var converged = ComputeConvergedRichTextHeight(pass1Height, pass2Height, minHeight);
        label.Size = new Vector2(safeWidth, MathF.Max(1f, converged));
        return converged;
    }

    /// <summary>
    ///     根据两趟测量得到的 <see cref="RichTextLabel" /> 内容高度计算无棘轮收敛高度（纯托管数学函数）。
    ///     当第二趟返回有效高度时优先采纳第二趟结果（允许从过高的首趟估算自然收缩），否则回退首趟高度并应用 <paramref name="minHeight" />。
    /// </summary>
    /// <param name="pass1ContentHeight">第一趟重排后测得的内容高度（像素）。</param>
    /// <param name="pass2ContentHeight">第二趟稳定后测得的内容高度（像素）。</param>
    /// <param name="minHeight">允许的最小返回高度（像素，默认 <c>0f</c>）。</param>
    /// <returns>向上取整的收敛内容高度（像素）。</returns>
    public static float ComputeConvergedRichTextHeight(
        float pass1ContentHeight,
        float pass2ContentHeight,
        float minHeight = 0f)
    {
        var safeMin = float.IsFinite(minHeight) ? MathF.Max(0f, minHeight) : 0f;
        var safePass1 = float.IsFinite(pass1ContentHeight) && pass1ContentHeight > 0f ? pass1ContentHeight : 0f;
        var safePass2 = float.IsFinite(pass2ContentHeight) && pass2ContentHeight > 0f ? pass2ContentHeight : 0f;
        var resolved = safePass2 > 0f ? safePass2 : safePass1;
        return MathF.Max(safeMin, MathF.Ceiling(resolved));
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
        var safeMargin = float.IsFinite(margin) ? MathF.Max(0f, margin) : 0f;
        return ComputeClampedPopoverRectCore(
            anchorRect,
            contentSize,
            viewportRect,
            placement,
            safeMargin,
            safeMargin,
            safeMargin,
            safeMargin,
            gap);
    }

    /// <summary>
    ///     按指定停靠方向与逐边安全区留白（<see cref="SafeAreaInsets" />）计算锚定浮层矩形，
    ///     空间不足时沿对应轴自动翻转并严格夹取在逐边安全区内（纯托管数学函数）。
    /// </summary>
    /// <param name="anchorRect">锚点控件全局矩形。</param>
    /// <param name="contentSize">浮层内容尺寸。</param>
    /// <param name="viewportRect">可视视口矩形。</param>
    /// <param name="placement">首选停靠方向与自动翻转策略。</param>
    /// <param name="viewportInsets">四边独立安全区边距（左、上、右、下像素）。</param>
    /// <param name="gap">浮层与锚点之间的间距（像素，默认 <c>6f</c>）。</param>
    /// <returns>位于逐边安全区内的浮层矩形。</returns>
    public static Rect2 ComputeClampedPopoverRect(
        Rect2 anchorRect,
        Vector2 contentSize,
        Rect2 viewportRect,
        PopoverPlacement placement,
        SafeAreaInsets viewportInsets,
        float gap = 6f) =>
        ComputeClampedPopoverRectCore(
            anchorRect,
            contentSize,
            viewportRect,
            placement,
            Math.Max(0, viewportInsets.Left),
            Math.Max(0, viewportInsets.Top),
            Math.Max(0, viewportInsets.Right),
            Math.Max(0, viewportInsets.Bottom),
            gap);

    private static Rect2 ComputeClampedPopoverRectCore(
        Rect2 anchorRect,
        Vector2 contentSize,
        Rect2 viewportRect,
        PopoverPlacement placement,
        float insetLeft,
        float insetTop,
        float insetRight,
        float insetBottom,
        float gap)
    {
        var safeGap = float.IsFinite(gap) ? MathF.Max(0f, gap) : 0f;
        var maxWidth = MathF.Max(1f, viewportRect.Size.X - insetLeft - insetRight);
        var maxHeight = MathF.Max(1f, viewportRect.Size.Y - insetTop - insetBottom);
        var width = Math.Clamp(float.IsFinite(contentSize.X) ? MathF.Max(1f, contentSize.X) : 1f, 1f, maxWidth);
        var height = Math.Clamp(float.IsFinite(contentSize.Y) ? MathF.Max(1f, contentSize.Y) : 1f, 1f, maxHeight);

        var minX = viewportRect.Position.X + insetLeft;
        var maxX = MathF.Max(minX, viewportRect.End.X - insetRight - width);
        var minY = viewportRect.Position.Y + insetTop;
        var maxY = MathF.Max(minY, viewportRect.End.Y - insetBottom - height);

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
    ///     计算在视口逐边安全区内居中且受约束的模态弹窗矩形（纯托管数学函数）。
    /// </summary>
    /// <param name="viewportSize">视口像素尺寸。</param>
    /// <param name="preferredSize">期望弹窗尺寸。</param>
    /// <param name="viewportInsets">四边独立安全区留白（像素）。</param>
    /// <returns>在安全区内居中并夹取后的模态弹窗矩形。</returns>
    public static Rect2 ComputeCenteredModalRect(Vector2 viewportSize, Vector2 preferredSize, SafeAreaInsets viewportInsets)
    {
        var left = Math.Max(0, viewportInsets.Left);
        var top = Math.Max(0, viewportInsets.Top);
        var right = Math.Max(0, viewportInsets.Right);
        var bottom = Math.Max(0, viewportInsets.Bottom);
        var maxW = MathF.Max(1f, viewportSize.X - left - right);
        var maxH = MathF.Max(1f, viewportSize.Y - top - bottom);
        var w = Math.Clamp(MathF.Max(1f, preferredSize.X), 1f, maxW);
        var h = Math.Clamp(MathF.Max(1f, preferredSize.Y), 1f, maxH);
        var x = left + ((maxW - w) * 0.5f);
        var y = top + ((maxH - h) * 0.5f);
        return new Rect2(x, y, w, h);
    }

    /// <summary>
    ///     解析控件所在视口的逻辑 UI 尺寸（自动区分 <see cref="SubViewport" /> 与 <see cref="Window" />，
    ///     避免嵌套 <see cref="SubViewport" /> 误用宿主 <see cref="Window.Size" /> 与 <see cref="Window.ContentScaleFactor" />）。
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
        if (viewport is SubViewport subViewport && GodotObject.IsInstanceValid(subViewport))
        {
            return ComputeLogicalViewportSize(visibleRectSize, subViewport.Size, contentScaleFactor: 1f, isSubViewport: true);
        }

        var window = viewport as Window ?? control.GetWindow();
        var windowSize = window is not null && GodotObject.IsInstanceValid(window) ? window.Size : Vector2I.Zero;
        var scaleFactor = window is not null && GodotObject.IsInstanceValid(window) ? window.ContentScaleFactor : 1f;
        return ComputeLogicalViewportSize(visibleRectSize, windowSize, scaleFactor, isSubViewport: false);
    }

    /// <summary>
    ///     解析控件所在视口的逻辑 UI 可见矩形（考虑 <see cref="SubViewport" /> 隔离与 <see cref="Window.ContentScaleFactor" />）。
    /// </summary>
    /// <param name="control">场景树中的参考控件。</param>
    /// <returns>原点与逻辑尺寸对齐的视口矩形；不可用时回退为空矩形。</returns>
    public static Rect2 ResolveLogicalViewportRect(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);
        if (!GodotObject.IsInstanceValid(control) || !control.IsInsideTree())
        {
            return default;
        }

        var logicalSize = ResolveLogicalViewportSize(control);
        if (logicalSize.X > 0.5f && logicalSize.Y > 0.5f)
        {
            return new Rect2(Vector2.Zero, logicalSize);
        }

        return control.GetViewport()?.GetVisibleRect() ?? default;
    }

    /// <summary>
    ///     根据视口可见矩形、窗口物理尺寸与内容缩放因子计算逻辑 UI 视口尺寸（纯托管数学函数）。
    /// </summary>
    /// <param name="visibleRectSize"><c>Viewport.GetVisibleRect().Size</c>。</param>
    /// <param name="windowSize">窗口像素尺寸。</param>
    /// <param name="contentScaleFactor">窗口 <c>ContentScaleFactor</c>。</param>
    /// <returns>逻辑 UI 视口尺寸。</returns>
    public static Vector2 ComputeLogicalViewportSize(Vector2 visibleRectSize, Vector2I windowSize, float contentScaleFactor) =>
        ComputeLogicalViewportSize(visibleRectSize, windowSize, contentScaleFactor, isSubViewport: false);

    /// <summary>
    ///     根据视口可见矩形、目标视口像素尺寸、内容缩放因子与是否为 <see cref="SubViewport" /> 计算逻辑 UI 视口尺寸（纯托管数学函数）。
    ///     对 <see cref="SubViewport" /> 绝不套用外层窗口的 <paramref name="contentScaleFactor" />。
    /// </summary>
    /// <param name="visibleRectSize"><c>Viewport.GetVisibleRect().Size</c>。</param>
    /// <param name="viewportPixelSize"><see cref="SubViewport.Size" /> 或 <see cref="Window.Size" /> 像素尺寸。</param>
    /// <param name="contentScaleFactor">窗口 <c>ContentScaleFactor</c>（对 <see cref="SubViewport" /> 将被忽略）。</param>
    /// <param name="isSubViewport">当前控件所属视口是否为 <see cref="SubViewport" />。</param>
    /// <returns>逻辑 UI 视口尺寸。</returns>
    public static Vector2 ComputeLogicalViewportSize(
        Vector2 visibleRectSize,
        Vector2I viewportPixelSize,
        float contentScaleFactor,
        bool isSubViewport)
    {
        var safeScale = !isSubViewport && float.IsFinite(contentScaleFactor) && contentScaleFactor > 0.01f
            ? contentScaleFactor
            : 1f;
        if (visibleRectSize.X > 0.5f && visibleRectSize.Y > 0.5f &&
            float.IsFinite(visibleRectSize.X) && float.IsFinite(visibleRectSize.Y))
        {
            if (!isSubViewport &&
                MathF.Abs(safeScale - 1f) > 0.001f &&
                viewportPixelSize.X > 0 && viewportPixelSize.Y > 0 &&
                MathF.Abs(visibleRectSize.X - viewportPixelSize.X) <= 1.5f &&
                MathF.Abs(visibleRectSize.Y - viewportPixelSize.Y) <= 1.5f)
            {
                return new Vector2(visibleRectSize.X / safeScale, visibleRectSize.Y / safeScale);
            }

            return visibleRectSize;
        }

        if (viewportPixelSize.X > 0 && viewportPixelSize.Y > 0)
        {
            return new Vector2(viewportPixelSize.X / safeScale, viewportPixelSize.Y / safeScale);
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

        modal.Scale = Vector2.One;
        modal.PivotOffset = Vector2.Zero;
        // 在 ResetSize 清空尺寸前保留原始尺寸，供无子控件且无最小尺寸的普通 Control 兜底，防止坍缩为 1x1。
        var originalSize = modal.Size;

        var preMeasureWidth = ResolveModalPreMeasureWidth(
            viewportSize,
            preferredSize,
            originalSize.X,
            modal.CustomMinimumSize.X,
            margin);

        // 在测量最小尺寸前清理可能由上次夹取或前一次内容遗留的竖向最小尺寸与陈旧尺寸，防止高度只增不减棘轮。
        var resetCustomMin = ResetStaleModalCustomMinimumSize(modal.CustomMinimumSize, viewportSize, preferredSize, margin);
        if (resetCustomMin != modal.CustomMinimumSize)
        {
            modal.CustomMinimumSize = resetCustomMin;
        }

        if (preferredSize.Y <= 0.5f)
        {
            modal.ResetSize();
        }

        // 先按可用宽度同步预热子树内的自动换行标签，再读取 GetCombinedMinimumSize 避免未换行竖条高度爆炸。
        var clamped = MeasureAndClampModalRect(
            modal,
            viewportSize,
            preferredSize,
            originalSize,
            preMeasureWidth,
            margin,
            center);
        ApplyClampedModalRect(modal, clamped);
        modal.UpdateMinimumSize();
        PropagateQueueSortToAncestors(modal);
        return clamped;
    }

    private static Rect2 MeasureAndClampModalRect(
        Control modal,
        Vector2 viewportSize,
        Vector2 preferredSize,
        Vector2 originalSize,
        float preMeasureWidth,
        float margin,
        bool center)
    {
        SyncWrappedLabelWidthsCore(modal, preMeasureWidth, allowHiddenRoot: true);
        var measuredMinSize = modal.GetCombinedMinimumSize();
        var effectivePreferred = ResolveModalEffectivePreferredSize(preferredSize, measuredMinSize, originalSize);
        var clamped = ComputeClampedModalRect(viewportSize, effectivePreferred, modal.Position, margin, center);

        // 若最终夹取宽度与预热宽度存在明显差异，以最终宽度再收敛一次换行高度。
        if (MathF.Abs(clamped.Size.X - preMeasureWidth) > 0.5f)
        {
            SyncWrappedLabelWidthsCore(modal, clamped.Size.X, allowHiddenRoot: true);
            measuredMinSize = modal.GetCombinedMinimumSize();
            effectivePreferred = ResolveModalEffectivePreferredSize(preferredSize, measuredMinSize, originalSize);
            clamped = ComputeClampedModalRect(viewportSize, effectivePreferred, modal.Position, margin, center);
        }

        return clamped;
    }

    /// <summary>
    ///     按真实调用顺序模拟模态清理、重置尺寸、测量与兜底解析的纯托管流程（供单元测试直接覆盖调用顺序回归）。
    /// </summary>
    /// <param name="viewportSize">逻辑视口尺寸。</param>
    /// <param name="preferredSize">调用方期望尺寸。</param>
    /// <param name="initialSize">调用 <c>ResetSize()</c> 前的控件尺寸。</param>
    /// <param name="initialCustomMin">初始自定义最小尺寸。</param>
    /// <param name="measureAfterReset">重置后按目标换行宽度返回组合最小尺寸的测量回调。</param>
    /// <param name="margin">视口安全留白（像素）。</param>
    /// <returns>解析并夹取后的模态目标尺寸。</returns>
    internal static Vector2 SimulateClampModalSizeFlow(
        Vector2 viewportSize,
        Vector2 preferredSize,
        Vector2 initialSize,
        Vector2 initialCustomMin,
        Func<float, Vector2, Vector2> measureAfterReset,
        float margin = 24f)
    {
        ArgumentNullException.ThrowIfNull(measureAfterReset);
        var preMeasureWidth = ResolveModalPreMeasureWidth(viewportSize, preferredSize, initialSize.X, initialCustomMin.X, margin);
        var clearedMin = ResetStaleModalCustomMinimumSize(initialCustomMin, viewportSize, preferredSize, margin);
        var measured = measureAfterReset(preMeasureWidth, clearedMin);
        var effectivePreferred = ResolveModalEffectivePreferredSize(preferredSize, measured, initialSize);
        var clamped = ComputeCenteredModalRect(viewportSize, effectivePreferred, margin);
        if (MathF.Abs(clamped.Size.X - preMeasureWidth) > 0.5f)
        {
            measured = measureAfterReset(clamped.Size.X, clearedMin);
            effectivePreferred = ResolveModalEffectivePreferredSize(preferredSize, measured, initialSize);
            clamped = ComputeCenteredModalRect(viewportSize, effectivePreferred, margin);
        }

        return clamped.Size;
    }

    private static void ApplyClampedModalRect(Control modal, Rect2 clamped)
    {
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
    }

    /// <summary>
    ///     在调用 <see cref="Control.GetCombinedMinimumSize" /> 前计算用于预热模态内部自动换行标签的目标宽度（纯托管数学函数）。
    /// </summary>
    /// <param name="viewportSize">逻辑视口尺寸。</param>
    /// <param name="preferredSize">调用方期望模态尺寸。</param>
    /// <param name="currentSizeX">控件当前宽度。</param>
    /// <param name="currentCustomMinWidth">控件当前自定义最小宽度。</param>
    /// <param name="margin">四边最小留白（像素）。</param>
    /// <returns>受视口安全区约束的预测量目标宽度（像素）。</returns>
    internal static float ResolveModalPreMeasureWidth(
        Vector2 viewportSize,
        Vector2 preferredSize,
        float currentSizeX,
        float currentCustomMinWidth,
        float margin)
    {
        var safeMargin = float.IsFinite(margin) ? MathF.Max(0f, margin) : 0f;
        var maxViewportWidth = MathF.Max(1f, viewportSize.X - (safeMargin * 2f));
        if (float.IsFinite(preferredSize.X) && preferredSize.X > 0.5f)
        {
            return Math.Clamp(preferredSize.X, 1f, maxViewportWidth);
        }

        var safeCurrentX = float.IsFinite(currentSizeX) && currentSizeX > 0.5f ? currentSizeX : 0f;
        var safeMinX = float.IsFinite(currentCustomMinWidth) && currentCustomMinWidth > 0.5f ? currentCustomMinWidth : 0f;
        var candidate = MathF.Max(safeCurrentX, safeMinX);
        return candidate > 0.5f ? Math.Clamp(candidate, 1f, maxViewportWidth) : maxViewportWidth;
    }

    /// <summary>
    ///     计算在预测量前需要清理的陈旧自定义最小尺寸：当 <paramref name="preferredSize" /> 未固定高度时归零竖向最小尺寸以打破高度棘轮，
    ///     并将两轴钳制在视口安全上限内（纯托管数学函数）。
    /// </summary>
    /// <param name="currentCustomMin">当前 <c>CustomMinimumSize</c>。</param>
    /// <param name="viewportSize">逻辑视口尺寸。</param>
    /// <param name="preferredSize">调用方期望尺寸。</param>
    /// <param name="margin">四边最小留白（像素）。</param>
    /// <returns>清理陈旧棘轮后的自定义最小尺寸。</returns>
    internal static Vector2 ResetStaleModalCustomMinimumSize(
        Vector2 currentCustomMin,
        Vector2 viewportSize,
        Vector2 preferredSize,
        float margin)
    {
        var safeMargin = float.IsFinite(margin) ? MathF.Max(0f, margin) : 0f;
        var maxW = MathF.Max(1f, viewportSize.X - (safeMargin * 2f));
        var maxH = MathF.Max(1f, viewportSize.Y - (safeMargin * 2f));
        var nextX = float.IsFinite(currentCustomMin.X) && currentCustomMin.X > 0f
            ? MathF.Min(currentCustomMin.X, maxW)
            : 0f;
        var keepY = float.IsFinite(preferredSize.Y) && preferredSize.Y > 0.5f;
        var nextY = keepY && float.IsFinite(currentCustomMin.Y) && currentCustomMin.Y > 0f
            ? MathF.Min(currentCustomMin.Y, maxH)
            : 0f;
        return new Vector2(nextX, nextY);
    }

    /// <summary>
    ///     基于期望尺寸与换行预热后测得的最小尺寸解析最终模态尺寸（纯托管数学函数）。
    ///     当未显式指定某轴期望值且容器报告了有效最小尺寸时，直接采纳测得最小尺寸而非与陈旧 <paramref name="currentSize" /> 取最大值，
    ///     避免模态内容变短后高度卡死无法收缩的棘轮效应。
    /// </summary>
    /// <param name="preferredSize">调用方期望尺寸。</param>
    /// <param name="measuredMinSize">预热换行后测得的 <c>GetCombinedMinimumSize()</c>。</param>
    /// <param name="currentSize">控件当前尺寸（仅在无有效最小尺寸时作为兜底）。</param>
    /// <returns>无棘轮的有效期望尺寸。</returns>
    internal static Vector2 ResolveModalEffectivePreferredSize(
        Vector2 preferredSize,
        Vector2 measuredMinSize,
        Vector2 currentSize)
    {
        var x = float.IsFinite(preferredSize.X) && preferredSize.X > 0.5f
            ? preferredSize.X
            : float.IsFinite(measuredMinSize.X) && measuredMinSize.X > 0.5f
                ? measuredMinSize.X
                : float.IsFinite(currentSize.X) && currentSize.X > 0.5f
                    ? currentSize.X
                    : 1f;
        var y = float.IsFinite(preferredSize.Y) && preferredSize.Y > 0.5f
            ? preferredSize.Y
            : float.IsFinite(measuredMinSize.Y) && measuredMinSize.Y > 0.5f
                ? measuredMinSize.Y
                : float.IsFinite(currentSize.Y) && currentSize.Y > 0.5f
                    ? currentSize.Y
                    : 1f;
        return new Vector2(x, y);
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
    ///     获取指定 <see cref="ModalWidthTier" /> 对应的逻辑像素宽度推荐区间（纯托管数学函数）。
    /// </summary>
    /// <param name="tier">模态宽度档位预设。</param>
    /// <returns>该档位对应的 <c>(MinWidth, MaxWidth)</c> 逻辑像素范围。</returns>
    public static (float MinWidth, float MaxWidth) GetModalWidthBounds(ModalWidthTier tier) => tier switch
    {
        ModalWidthTier.Compact => (360f, 480f),
        ModalWidthTier.Wide => (720f, 920f),
        ModalWidthTier.ExtraWide => (920f, 1180f),
        _ => (520f, 680f),
    };

    /// <summary>
    ///     根据 <see cref="ModalWidthTier" />、当前逻辑视口宽度与四边安全留白解析响应式目标模态宽度（纯托管数学函数）。
    /// </summary>
    /// <param name="tier">模态宽度档位预设。</param>
    /// <param name="viewportWidth">逻辑视口宽度（像素）。</param>
    /// <param name="margin">左右安全留白（像素，默认 <c>24f</c>）。</param>
    /// <returns>严格落在视口安全宽度内的目标逻辑宽度（像素）。</returns>
    public static float ResolveModalTierWidth(ModalWidthTier tier, float viewportWidth, float margin = 24f)
    {
        var (minWidth, maxWidth) = GetModalWidthBounds(tier);
        var safeMargin = float.IsFinite(margin) ? MathF.Max(0f, margin) : 0f;
        if (!float.IsFinite(viewportWidth) || viewportWidth <= 1f)
        {
            return maxWidth;
        }

        var available = MathF.Max(1f, viewportWidth - (safeMargin * 2f));
        var desired = Math.Clamp(available, minWidth, maxWidth);
        return MathF.Min(desired, available);
    }

    /// <summary>
    ///     按指定 <see cref="ModalWidthTier" /> 宽度档位将模态面板夹取至当前逻辑视口安全区内并复位变换。
    /// </summary>
    /// <param name="modal">待夹取与复位的模态面板控件。</param>
    /// <param name="widthTier">响应式模态宽度档位预设。</param>
    /// <param name="preferredHeight">可选期望高度（像素）；不大于 0 时按换行测量自适应高度。</param>
    /// <param name="margin">距视口四边的安全留白（像素，默认 <c>24f</c>）。</param>
    /// <param name="center">是否居中定位（默认 <see langword="true" />）。</param>
    /// <returns>应用后的逻辑模态矩形；控件未入树或视口无效时返回空矩形。</returns>
    public static Rect2 ClampAndResetModal(
        Control modal,
        ModalWidthTier widthTier,
        float preferredHeight = 0f,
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

        var targetWidth = ResolveModalTierWidth(widthTier, viewportSize.X, margin);
        var safeHeight = float.IsFinite(preferredHeight) && preferredHeight > 0.5f ? preferredHeight : 0f;
        return ClampAndResetModal(modal, new Vector2(targetWidth, safeHeight), margin, center);
    }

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

        SyncWrappedLabelWidthsCore(panel, panelWidth, allowHiddenRoot: true);
        return MathF.Max(minHeight, MathF.Ceiling(panel.GetCombinedMinimumSize().Y));
    }

    /// <summary>
    ///     按指定可用宽度递归同步控件子树中可见自动换行 <see cref="Label" /> 的排版宽度，使父容器最小尺寸缓存立即生效。
    /// </summary>
    /// <param name="root">子树根控件。</param>
    /// <param name="availableWidth">当前节点可用宽度（像素）。</param>
    public static void SyncWrappedLabelWidths(Control root, float availableWidth) =>
        SyncWrappedLabelWidthsCore(root, availableWidth, allowHiddenRoot: false);

    /// <summary>
    ///     按指定可用宽度递归同步控件子树中自动换行 <see cref="Label" /> 与 <see cref="RichTextLabel" /> 的排版宽度，
    ///     可选允许根节点当前处于隐藏态（适用于首次展示前的预热测量）。
    /// </summary>
    /// <param name="root">子树根控件。</param>
    /// <param name="availableWidth">当前节点可用宽度（像素）。</param>
    /// <param name="includeHiddenRoot">为 <see langword="true" /> 时即使 <paramref name="root" /> 当前隐藏仍执行预热排版。</param>
    public static void SyncWrappedLabelWidths(Control root, float availableWidth, bool includeHiddenRoot) =>
        SyncWrappedLabelWidthsCore(root, availableWidth, allowHiddenRoot: includeHiddenRoot);

    private static void SyncWrappedLabelWidthsCore(Control root, float availableWidth, bool allowHiddenRoot)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (!root.IsInsideTree() || (!allowHiddenRoot && !root.Visible) || availableWidth <= 0.5f)
        {
            return;
        }

        switch (root)
        {
            case Label label:
                SyncWrappedLabelWidthCore(label, availableWidth, allowHidden: allowHiddenRoot);
                return;
            case RichTextLabel richText:
                if (richText.FitContent && richText.AutowrapMode != TextServer.AutowrapMode.Off)
                {
                    var convergedHeight = MeasureRichTextHeightForWidth(richText, availableWidth);
                    richText.CustomMinimumSize = new Vector2(richText.CustomMinimumSize.X, convergedHeight);
                    richText.UpdateMinimumSize();
                    PropagateQueueSortToAncestors(richText);
                }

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
    public static void SyncWrappedLabelWidth(Label label, float targetWidth) =>
        SyncWrappedLabelWidthCore(label, targetWidth, allowHidden: false);

    private static void SyncWrappedLabelWidthCore(Label label, float targetWidth, bool allowHidden)
    {
        ArgumentNullException.ThrowIfNull(label);
        if (!label.IsInsideTree() || (!allowHidden && !label.Visible) || label.AutowrapMode == TextServer.AutowrapMode.Off)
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
