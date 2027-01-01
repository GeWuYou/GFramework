// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     内置安全内边距的垂直滚动容器：始终在内部持有 <see cref="MarginContainer" />（默认右侧预留至少 12px 避免滚动条裁切边框与按钮）
///     与 <see cref="VBoxContainer" /> 内容宿主，并在尺寸变化时自动触发自动换行标签宽度同步（从构造期根除 <c>UIB004</c> 滚动条遮挡）。
/// </summary>
public sealed partial class UiSafeScroll : ScrollContainer
{
    private const int DefaultSafeRightPadding = 12;
    private const int DefaultSafeEdgePadding = 2;

    /// <summary>获取内部安全边距容器。</summary>
    public MarginContainer PaddingContainer { get; private set; } = null!;

    /// <summary>获取默认垂直内容容器（可直接向其挂载行控件）。</summary>
    public VBoxContainer Content { get; private set; } = null!;

    /// <summary>计算滚动容器扣除滚动条与左右安全留白后的可用内容宽度（纯托管数学函数）。</summary>
    /// <param name="scrollWidth">滚动容器总宽度（像素）。</param>
    /// <param name="scrollBarWidth">可见垂直滚动条宽度（像素）。</param>
    /// <param name="marginLeft">内部左边距（像素）。</param>
    /// <param name="marginRight">内部右边距（像素）。</param>
    /// <returns>不小于 <c>1f</c> 的安全内部排版宽度。</returns>
    public static float ComputeInnerContentWidth(
        float scrollWidth,
        float scrollBarWidth,
        int marginLeft,
        int marginRight)
    {
        var safeW = float.IsFinite(scrollWidth) ? MathF.Max(0f, scrollWidth) : 0f;
        var safeBar = float.IsFinite(scrollBarWidth) ? MathF.Max(0f, scrollBarWidth) : 0f;
        var safePad = Math.Max(0, marginLeft) + Math.Max(0, marginRight);
        return MathF.Max(1f, safeW - safeBar - safePad);
    }

    /// <summary>创建并装配一个遵循安全边距与换行重排契约的 <see cref="UiSafeScroll" /> 实例。</summary>
    /// <param name="marginVariation">可选边距容器主题变体（设置后优先使用主题边距，避免内联覆盖）。</param>
    /// <param name="contentVariation">可选内部 <see cref="VBoxContainer" /> 主题变体。</param>
    /// <param name="expandFill">是否横向与纵向同时展开填充父容器（默认 <see langword="true" />）。</param>
    /// <param name="safeRightPadding">未指定 <paramref name="marginVariation" /> 时的默认右安全边距（自动钳制至少 <c>12</c>）。</param>
    /// <returns>已完成内部节点树装配的 <see cref="UiSafeScroll" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot ScrollContainer and MarginContainer nodes.")]
    public static UiSafeScroll Create(
        StringName? marginVariation = null,
        StringName? contentVariation = null,
        bool expandFill = true,
        int safeRightPadding = DefaultSafeRightPadding)
    {
        var scroll = new UiSafeScroll
        {
            HorizontalScrollMode = ScrollMode.Disabled,
            ClipContents = true,
        };
        if (expandFill)
        {
            scroll.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        }

        var margin = new MarginContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        if (marginVariation is not null && !marginVariation.IsEmpty)
        {
            margin.ThemeTypeVariation = marginVariation;
        }
        else
        {
            var rightPad = Math.Max(DefaultSafeRightPadding, safeRightPadding);
            GodotUiThemeExtensions.ApplyMargins(
                margin,
                DefaultSafeEdgePadding,
                DefaultSafeEdgePadding,
                rightPad,
                DefaultSafeEdgePadding);
        }

        var content = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        if (contentVariation is not null && !contentVariation.IsEmpty)
        {
            content.ThemeTypeVariation = contentVariation;
        }

        margin.AddChild(content);
        scroll.AddChild(margin);
        scroll.PaddingContainer = margin;
        scroll.Content = content;
        scroll.Resized += scroll.SyncWrappedContentWidth;
        return scroll;
    }

    /// <summary>按当前可视宽度立即同步内部所有自动换行标签宽度。</summary>
    [ExcludeFromCodeCoverage(Justification = "Reads live Godot Control geometry and Theme constants.")]
    public void SyncWrappedContentWidth()
    {
        if (!IsInsideTree() || Content is null || !GodotObject.IsInstanceValid(Content))
        {
            return;
        }

        var vBar = GetVScrollBar();
        var barW = vBar is not null && GodotObject.IsInstanceValid(vBar) && vBar.Visible
            ? MathF.Max(0f, vBar.Size.X > 0.5f ? vBar.Size.X : vBar.GetCombinedMinimumSize().X)
            : 0f;
        var marginLeft = PaddingContainer.GetThemeConstant("margin_left");
        var marginRight = PaddingContainer.GetThemeConstant("margin_right");
        var innerWidth = ComputeInnerContentWidth(Size.X, barW, marginLeft, marginRight);
        GodotUiLayoutMeasure.SyncWrappedLabelWidths(Content, innerWidth);
    }
}
