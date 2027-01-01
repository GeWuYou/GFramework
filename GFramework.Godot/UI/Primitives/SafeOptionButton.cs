// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     安全的 <see cref="OptionButton" /> 配置工具：默认关闭 <c>FitToLongestItem</c>、启用省略号截断、
///     限制弹出菜单高度在视口比例与像素上限内，并自动将选中项文本同步到 <see cref="Control.TooltipText" />，
///     从构造期根除长译文撑爆表单行与下拉列表越界问题。
/// </summary>
public static class SafeOptionButton
{
    /// <summary>计算下拉弹出菜单允许的最大逻辑像素高度（纯托管数学函数）。</summary>
    /// <param name="viewportHeight">当前逻辑视口高度（像素）。</param>
    /// <param name="viewportRatio">允许占视口高度的最大比例（夹取至 <c>[0.1, 0.9]</c>，默认 <c>0.45f</c>）。</param>
    /// <param name="maxHeightPx">硬像素上限（最小 <c>96f</c>，默认 <c>380f</c>）。</param>
    /// <returns>最终弹出菜单最大高度（整数像素）。</returns>
    public static int ComputeMaxPopupHeight(
        float viewportHeight,
        float viewportRatio = 0.45f,
        float maxHeightPx = 380f)
    {
        var safeCap = float.IsFinite(maxHeightPx) ? MathF.Max(96f, maxHeightPx) : 380f;
        if (!float.IsFinite(viewportHeight) || viewportHeight <= 0f)
        {
            return (int)MathF.Floor(safeCap);
        }

        var safeRatio = float.IsFinite(viewportRatio) ? Math.Clamp(viewportRatio, 0.1f, 0.9f) : 0.45f;
        var scaled = MathF.Max(96f, viewportHeight * safeRatio);
        return (int)MathF.Floor(MathF.Min(scaled, safeCap));
    }

    /// <summary>对指定 <see cref="OptionButton" /> 应用安全宽度、省略截断、弹窗高度夹取与选中项提示同步。</summary>
    /// <param name="option">目标下拉控件。</param>
    /// <param name="width">期望固定/最小宽度（像素，默认 <c>220f</c>）。</param>
    /// <param name="maxPopupViewportRatio">弹窗最大视口高度比例（默认 <c>0.45f</c>）。</param>
    /// <param name="maxPopupHeight">弹窗最大高度上限（像素，默认 <c>380f</c>）。</param>
    /// <param name="fitToLongestItem">是否随最长项自动撑宽（默认 <see langword="false" />）。</param>
    /// <param name="expandFill">是否横向拉伸占满容器（默认 <see langword="false" />，默认靠右/靠前受控收缩）。</param>
    /// <param name="syncSelectedTooltip">是否在选中项变更时将当前项完整文本写入 <see cref="Control.TooltipText" />。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot OptionButton and PopupMenu controls.")]
    public static void Configure(
        OptionButton option,
        float width = 220f,
        float maxPopupViewportRatio = 0.45f,
        float maxPopupHeight = 380f,
        bool fitToLongestItem = false,
        bool expandFill = false,
        bool syncSelectedTooltip = true)
    {
        ArgumentNullException.ThrowIfNull(option);
        var safeWidth = float.IsFinite(width) ? MathF.Max(80f, width) : 220f;
        option.FitToLongestItem = fitToLongestItem;
        option.ClipText = true;
        option.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        option.CustomMinimumSize = new Vector2(safeWidth, option.CustomMinimumSize.Y);
        option.SizeFlagsHorizontal = expandFill
            ? Control.SizeFlags.ExpandFill
            : Control.SizeFlags.ShrinkEnd;

        var popup = option.GetPopup();
        if (popup is not null)
        {
            void ClampPopup()
            {
                if (!GodotObject.IsInstanceValid(option) || !GodotObject.IsInstanceValid(popup))
                {
                    return;
                }

                var vpSize = GodotUiLayoutMeasure.ResolveLogicalViewportSize(option);
                var maxH = ComputeMaxPopupHeight(vpSize.Y, maxPopupViewportRatio, maxPopupHeight);
                popup.MaxSize = new Vector2I(popup.MaxSize.X, maxH);
            }

            popup.AboutToPopup += ClampPopup;
            option.TreeExiting += () =>
            {
                if (GodotObject.IsInstanceValid(popup))
                {
                    popup.AboutToPopup -= ClampPopup;
                }
            };
        }

        if (syncSelectedTooltip)
        {
            option.ItemSelected += _ => SyncSelectedItemTooltip(option);
        }
    }

    /// <summary>将当前选中项的完整文本同步到 <see cref="Control.TooltipText" />，确保省略截断后仍可悬停查看全文。</summary>
    /// <param name="option">目标下拉控件。</param>
    [ExcludeFromCodeCoverage(Justification = "Reads live Godot OptionButton items.")]
    public static void SyncSelectedItemTooltip(OptionButton option)
    {
        ArgumentNullException.ThrowIfNull(option);
        if (!GodotObject.IsInstanceValid(option))
        {
            return;
        }

        var selected = option.Selected;
        if (selected >= 0 && selected < option.ItemCount)
        {
            option.TooltipText = option.GetItemText(selected);
        }
    }
}
