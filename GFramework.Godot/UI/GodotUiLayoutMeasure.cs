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
        float gap = 6f)
    {
        var safeMargin = MathF.Max(0f, margin);
        var safeGap = MathF.Max(0f, gap);
        var maxWidth = MathF.Max(1f, viewportRect.Size.X - (safeMargin * 2f));
        var maxHeight = MathF.Max(1f, viewportRect.Size.Y - (safeMargin * 2f));
        var width = Math.Clamp(MathF.Max(1f, contentSize.X), 1f, maxWidth);
        var height = Math.Clamp(MathF.Max(1f, contentSize.Y), 1f, maxHeight);

        var minX = viewportRect.Position.X + safeMargin;
        var maxX = viewportRect.End.X - safeMargin - width;
        var preferredX = anchorRect.Position.X;
        var x = Math.Clamp(preferredX, minX, MathF.Max(minX, maxX));

        var minY = viewportRect.Position.Y + safeMargin;
        var maxY = viewportRect.End.Y - safeMargin - height;
        var belowY = anchorRect.End.Y + safeGap;
        var aboveY = anchorRect.Position.Y - safeGap - height;
        float y;
        if (belowY <= maxY)
        {
            y = MathF.Max(minY, belowY);
        }
        else if (aboveY >= minY)
        {
            y = MathF.Min(maxY, aboveY);
        }
        else
        {
            y = Math.Clamp(belowY, minY, MathF.Max(minY, maxY));
        }

        return new Rect2(x, y, width, height);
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
                return;
            case MarginContainer margin:
                var padX = margin.GetThemeConstant("margin_left") + margin.GetThemeConstant("margin_right");
                SyncChildrenWidth(margin, MathF.Max(1f, availableWidth - padX));
                return;
            case HBoxContainer hbox:
                SyncHBoxChildrenWidths(hbox, availableWidth);
                return;
            default:
                SyncChildrenWidth(root, availableWidth);
                return;
        }
    }

    /// <summary>
    ///     将单个启用自动换行的 <see cref="Label" /> 同步重排至目标宽度，避免因旧宽度（常见为 0/1px）导致按单字符折行撑爆高度。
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

        var width = MathF.Max(1f, MathF.Max(targetWidth, label.CustomMinimumSize.X));
        if (MathF.Abs(label.Size.X - width) <= 0.5f)
        {
            return;
        }

        var savedWrap = label.AutowrapMode;
        var savedText = label.Text;
        label.AutowrapMode = TextServer.AutowrapMode.Off;
        label.Text = string.Empty;
        label.Size = new Vector2(width, 0f);
        label.AutowrapMode = savedWrap;
        label.Text = savedText;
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
