// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     统一 UI 边框、九宫格与空心聚焦环（<c>UIB001</c>–<c>UIB006</c>）运行态审计探针：
///     纯托管核心规则支持 NUnit 离线单元测试，场景树遍历入口可在 Godot 冒烟与视觉验收中直接调用。
/// </summary>
public static class UiBorderAuditProbe
{
    /// <summary>
    ///     对单个控件的边框、九宫格切片与聚焦环样式执行纯托管规则校验（覆盖亚像素边宽、九宫格坍塌与实心聚焦遮挡 <c>UIB006</c>）。
    /// </summary>
    /// <param name="nodePath">控件完整路径。</param>
    /// <param name="globalRect">控件全局逻辑矩形。</param>
    /// <param name="borderMargins">边框宽度（<c>StyleBoxFlat</c>）。</param>
    /// <param name="contentMargins">内容内边距。</param>
    /// <param name="patchMargins">可选九宫格纹理切片边距（<c>StyleBoxTexture</c>）。</param>
    /// <param name="focusDrawsCenter">聚焦样式是否错误开启了实心填充（<c>DrawCenter == true</c>）。</param>
    /// <param name="contentScaleFactor">有效内容缩放系数（默认 <c>1f</c>）。</param>
    /// <param name="tolerancePx">浮点容差（像素，默认 <c>0.01f</c>）。</param>
    /// <returns>发现的所有边框与九宫格问题列表。</returns>
    public static IReadOnlyList<UiReadabilityIssue> EvaluateBorderBox(
        string nodePath,
        Rect2 globalRect,
        UiBoxMargins borderMargins,
        UiBoxMargins contentMargins,
        UiBoxMargins? patchMargins = null,
        bool focusDrawsCenter = false,
        float contentScaleFactor = 1f,
        float tolerancePx = 0.01f)
    {
        var safePath = string.IsNullOrWhiteSpace(nodePath) ? "<unknown>" : nodePath;
        var issues = new List<UiReadabilityIssue>();

        var subpixel = UiReadabilityAnalyzer.CheckSubpixelSafeBorder(
            safePath,
            globalRect,
            borderMargins,
            contentScaleFactor,
            tolerancePx);
        for (var i = 0; i < subpixel.Count; i++)
        {
            issues.Add(subpixel[i]);
        }

        if (contentMargins.HorizontalTotal >= globalRect.Size.X || contentMargins.VerticalTotal >= globalRect.Size.Y)
        {
            issues.Add(new UiReadabilityIssue(
                "error",
                "border_content_collapse",
                safePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Control '{safePath}' content margins ({contentMargins.HorizontalTotal:F1}x{contentMargins.VerticalTotal:F1}) meet or exceed size ({globalRect.Size.X:F1}x{globalRect.Size.Y:F1}).")));
        }

        if (patchMargins is { } patch &&
            (patch.HorizontalTotal >= globalRect.Size.X || patch.VerticalTotal >= globalRect.Size.Y))
        {
            issues.Add(new UiReadabilityIssue(
                "error",
                "nine_slice_patch_collapse",
                safePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Control '{safePath}' 9-slice texture margins ({patch.HorizontalTotal:F1}x{patch.VerticalTotal:F1}) meet or exceed size ({globalRect.Size.X:F1}x{globalRect.Size.Y:F1}).")));
        }

        if (focusDrawsCenter)
        {
            issues.Add(new UiReadabilityIssue(
                "error",
                "focus_ring_filled_center",
                safePath,
                $"Control '{safePath}' focus StyleBox draws a solid center (UIB006); keep DrawCenter=false for hollow focus rings."));
        }

        return issues;
    }

    /// <summary>扫描场景子树内全部可见面板与按钮，综合检测亚像素边框、九宫格坍塌与实心聚焦框（<c>UIB006</c>）。</summary>
    /// <param name="root">待检查场景子树根节点。</param>
    /// <param name="contentScaleFactor">有效内容缩放系数（默认 <c>1f</c>）。</param>
    /// <param name="tolerancePx">亚像素误差容差（像素，默认 <c>0.01f</c>）。</param>
    /// <param name="ignoredSubtreeNames">可选跳过检查的子树节点名称列表。</param>
    /// <returns>发现的所有边框合规问题列表。</returns>
    [ExcludeFromCodeCoverage(Justification = "Walks live Godot SceneTree Control and StyleBox resources.")]
    public static IReadOnlyList<UiReadabilityIssue> Inspect(
        Node root,
        float contentScaleFactor = 1f,
        float tolerancePx = 0.01f,
        IReadOnlyCollection<string>? ignoredSubtreeNames = null)
    {
        ArgumentNullException.ThrowIfNull(root);
        var issues = new List<UiReadabilityIssue>();
        issues.AddRange(GodotUiReadabilityProbe.AssertSubpixelSafeBorders(
            root,
            contentScaleFactor,
            tolerancePx,
            ignoredSubtreeNames));
        issues.AddRange(GodotUiReadabilityProbe.AssertButtonChromeFit(
            root,
            marginParityTolerancePx: 0.5f,
            ignoredSubtreeNames));

        var ignored = ignoredSubtreeNames is { Count: > 0 }
            ? new HashSet<string>(ignoredSubtreeNames, StringComparer.Ordinal)
            : null;
        InspectPanelsAndFocusRingsRecursive(root, ignored, issues);
        return issues;
    }

    [ExcludeFromCodeCoverage(Justification = "Walks live Godot Control StyleBox resources.")]
    private static void InspectPanelsAndFocusRingsRecursive(
        Node node,
        HashSet<string>? ignoredSubtrees,
        List<UiReadabilityIssue> issues)
    {
        if (ignoredSubtrees is not null && ignoredSubtrees.Contains(node.Name.ToString()))
        {
            return;
        }

        if (node is Control control && !control.IsVisibleInTree())
        {
            return;
        }

        if (node is PanelContainer panel && panel.HasThemeStylebox("panel"))
        {
            InspectPanelCollapse(panel, issues);
        }

        if (node is Button button &&
            button.FocusMode != Control.FocusModeEnum.None &&
            button.HasThemeStylebox("focus") &&
            button.GetThemeStylebox("focus") is StyleBoxFlat { DrawCenter: true })
        {
            var path = GodotUiReadabilityProbe.GetControlNodePath(button);
            issues.Add(new UiReadabilityIssue(
                "error",
                "focus_ring_filled_center",
                path,
                $"Button '{path}' focus StyleBoxFlat has DrawCenter=true (UIB006)."));
        }

        foreach (var child in node.GetChildren())
        {
            InspectPanelsAndFocusRingsRecursive(child, ignoredSubtrees, issues);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot PanelContainer StyleBox margins.")]
    private static void InspectPanelCollapse(PanelContainer panel, List<UiReadabilityIssue> issues)
    {
        var style = panel.GetThemeStylebox("panel");
        if (style is null)
        {
            return;
        }

        var contentMargins = new UiBoxMargins(
            MathF.Max(0f, style.GetMargin(Side.Left)),
            MathF.Max(0f, style.GetMargin(Side.Top)),
            MathF.Max(0f, style.GetMargin(Side.Right)),
            MathF.Max(0f, style.GetMargin(Side.Bottom)));
        UiBoxMargins? patchMargins = style is StyleBoxTexture textureStyle
            ? new UiBoxMargins(
                textureStyle.TextureMarginLeft,
                textureStyle.TextureMarginTop,
                textureStyle.TextureMarginRight,
                textureStyle.TextureMarginBottom)
            : null;
        var found = EvaluateBorderBox(
            GodotUiReadabilityProbe.GetControlNodePath(panel),
            panel.GetGlobalRect(),
            borderMargins: default,
            contentMargins,
            patchMargins,
            focusDrawsCenter: false);
        issues.AddRange(found);
    }
}
