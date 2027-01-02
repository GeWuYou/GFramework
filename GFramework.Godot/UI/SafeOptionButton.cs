// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     安全的 <see cref="OptionButton" /> 配置工具：默认关闭 <c>FitToLongestItem</c>、启用省略号截断、
///     限制弹出菜单高度在视口比例与像素上限内，并幂等地将选中项提示同步到 <see cref="Control.TooltipText" />（优先保留项级自定义提示），
///     从构造期根除长译文撑爆表单行与下拉列表越界问题。
/// </summary>
public static class SafeOptionButton
{
    private static readonly StringName PopupClampWiredMetaKey = new("gf_safe_option_popup_wired");
    private static readonly StringName TooltipSyncWiredMetaKey = new("gf_safe_option_tooltip_wired");
    private static readonly StringName MaxPopupRatioMetaKey = new("gf_safe_option_max_popup_ratio");
    private static readonly StringName MaxPopupHeightMetaKey = new("gf_safe_option_max_popup_height");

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

    /// <summary>
    ///     解析下拉框当前选中项应同步到按钮的提示文本（纯托管可测试辅助）：
    ///     优先使用该项通过 <c>GetItemTooltip</c> 配置的自定义提示，为空或纯空白时回退至项显示文本。
    /// </summary>
    /// <param name="itemTooltip">选中项自定义提示文本。</param>
    /// <param name="itemText">选中项展示文本。</param>
    /// <returns>最终写入 <see cref="Control.TooltipText" /> 的提示文本。</returns>
    internal static string ResolveSelectedTooltip(string? itemTooltip, string? itemText) =>
        !string.IsNullOrWhiteSpace(itemTooltip)
            ? itemTooltip
            : itemText ?? string.Empty;

    /// <summary>判定幂等配置路径是否需要首次挂接控件信号（纯托管可测试辅助）。</summary>
    /// <param name="alreadyWired">控件元数据是否已标记该信号已挂接。</param>
    /// <param name="requested">本次配置调用是否启用了该功能。</param>
    /// <returns>仅在启用且尚未挂接时返回 <see langword="true" />。</returns>
    internal static bool ShouldAttachSignal(bool alreadyWired, bool requested) => requested && !alreadyWired;

    /// <summary>对指定 <see cref="OptionButton" /> 幂等应用安全宽度、省略截断、弹窗高度夹取与选中项提示同步。</summary>
    /// <param name="option">目标下拉控件。</param>
    /// <param name="width">期望固定/最小宽度（像素，默认 <c>220f</c>）。</param>
    /// <param name="maxPopupViewportRatio">弹窗最大视口高度比例（默认 <c>0.45f</c>）。</param>
    /// <param name="maxPopupHeight">弹窗最大高度上限（像素，默认 <c>380f</c>）。</param>
    /// <param name="fitToLongestItem">是否随最长项自动撑宽（默认 <see langword="false" />）。</param>
    /// <param name="expandFill">是否横向拉伸占满容器（默认 <see langword="false" />，默认靠右/靠前受控收缩）。</param>
    /// <param name="syncSelectedTooltip">是否在配置末尾及选中项变更时将当前项提示同步写入 <see cref="Control.TooltipText" />。</param>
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

        option.SetMeta(MaxPopupRatioMetaKey, maxPopupViewportRatio);
        option.SetMeta(MaxPopupHeightMetaKey, maxPopupHeight);

        var popup = option.GetPopup();
        if (popup is not null && ShouldAttachSignal(option.HasMeta(PopupClampWiredMetaKey), requested: true))
        {
            option.SetMeta(PopupClampWiredMetaKey, value: true);

            void ClampPopup()
            {
                if (!GodotObject.IsInstanceValid(option) || !GodotObject.IsInstanceValid(popup))
                {
                    return;
                }

                var ratio = option.HasMeta(MaxPopupRatioMetaKey)
                    ? option.GetMeta(MaxPopupRatioMetaKey).AsSingle()
                    : 0.45f;
                var cap = option.HasMeta(MaxPopupHeightMetaKey)
                    ? option.GetMeta(MaxPopupHeightMetaKey).AsSingle()
                    : 380f;
                var vpSize = GodotUiLayoutMeasure.ResolveLogicalViewportSize(option);
                var maxH = ComputeMaxPopupHeight(vpSize.Y, ratio, cap);
                popup.MaxSize = new Vector2I(popup.MaxSize.X, maxH);
            }

            // PopupMenu 由 OptionButton 全生命周期拥有，元数据守卫确保重复 Configure 不叠挂信号。
            popup.AboutToPopup += ClampPopup;
        }

        if (syncSelectedTooltip)
        {
            if (ShouldAttachSignal(option.HasMeta(TooltipSyncWiredMetaKey), requested: true))
            {
                option.SetMeta(TooltipSyncWiredMetaKey, value: true);
                option.ItemSelected += _ => SyncSelectedItemTooltip(option);
            }

            SyncSelectedItemTooltip(option);
        }
    }

    /// <summary>将当前选中项的自定义提示（或回退至完整项文本）同步到 <see cref="Control.TooltipText" />，确保省略截断后仍可悬停查看全文。</summary>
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
            option.TooltipText = ResolveSelectedTooltip(
                option.GetItemTooltip(selected),
                option.GetItemText(selected));
        }
    }
}
