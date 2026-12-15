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
