// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     统一 UI 边框、九宫格与空心聚焦环（<c>UIB001</c>–<c>UIB006</c>）运行态审计探针：
///     纯托管核心规则支持 NUnit 离线单元测试，场景树遍历入口可在 Godot 冒烟与视觉验收中直接调用。
/// </summary>
public static partial class UiBorderAuditProbe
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
        return EvaluateBorderBoxWithOptions(
            nodePath,
            globalRect,
            borderMargins,
            contentMargins,
            new UiBorderAuditOptions
            {
                ContentScaleFactor = contentScaleFactor,
                SubpixelTolerancePx = tolerancePx,
                CheckCornerRadiusOverflow = false,
            },
            patchMargins,
            cornerRadii: null,
            focusDrawsCenter);
    }

    /// <summary>
    ///     使用结构化 <see cref="UiBorderAuditOptions" /> 对单个控件的边框、圆角裁剪、九宫格切片与聚焦环执行纯托管规则校验。
    /// </summary>
    /// <param name="nodePath">控件完整路径。</param>
    /// <param name="globalRect">控件全局逻辑矩形。</param>
    /// <param name="borderMargins">边框宽度（<c>StyleBoxFlat</c>）。</param>
    /// <param name="contentMargins">内容内边距。</param>
    /// <param name="options">可选边框审计配置；为空时使用 <see cref="UiBorderAuditOptions.CreateDefault" />。</param>
    /// <param name="patchMargins">可选九宫格纹理切片边距（<c>StyleBoxTexture</c>）。</param>
    /// <param name="cornerRadii">可选四角圆角半径（<c>Left=TopLeft, Top=TopRight, Right=BottomRight, Bottom=BottomLeft</c>）。</param>
    /// <param name="focusDrawsCenter">聚焦样式是否错误开启了实心填充（<c>DrawCenter == true</c>）。</param>
    /// <returns>发现的所有边框、圆角与九宫格问题列表。</returns>
    public static IReadOnlyList<UiReadabilityIssue> EvaluateBorderBoxWithOptions(
        string nodePath,
        Rect2 globalRect,
        UiBoxMargins borderMargins,
        UiBoxMargins contentMargins,
        UiBorderAuditOptions? options = null,
        UiBoxMargins? patchMargins = null,
        UiBoxMargins? cornerRadii = null,
        bool focusDrawsCenter = false)
    {
        var opt = options ?? UiBorderAuditOptions.CreateDefault();
        var safePath = string.IsNullOrWhiteSpace(nodePath) ? "<unknown>" : nodePath;
        var issues = new List<UiReadabilityIssue>();

        if (opt.CheckSubpixelBorders)
        {
            var subpixel = UiReadabilityAnalyzer.CheckSubpixelSafeBorder(
                safePath,
                globalRect,
                borderMargins,
                opt.ContentScaleFactor,
                opt.SubpixelTolerancePx);
            for (var i = 0; i < subpixel.Count; i++)
            {
                issues.Add(subpixel[i]);
            }
        }

        CheckBorderAndMarginCollapse(safePath, globalRect, borderMargins, contentMargins, patchMargins, issues);

        if (opt.CheckCornerRadiusOverflow && cornerRadii is { } radii)
        {
            CheckCornerRadii(safePath, globalRect, radii, opt.MaxCornerRadiusRatio, issues);
        }

        if (opt.CheckFocusRingHollow && focusDrawsCenter)
        {
            issues.Add(new UiReadabilityIssue(
                "error",
                "focus_ring_filled_center",
                safePath,
                $"Control '{safePath}' focus StyleBox draws a solid center (UIB006); keep DrawCenter=false for hollow focus rings."));
        }

        return issues;
    }

    /// <summary>
    ///     检测同一渲染作用域内相邻带边框容器是否存在超出阈值的重叠冲突（纯托管可测试辅助）。
    /// </summary>
    /// <param name="borderedBoxes">带作用域键的边框面板候选集合。</param>
    /// <param name="options">可选边框审计配置。</param>
    /// <returns>发现的所有边框重叠问题列表。</returns>
    public static IReadOnlyList<UiReadabilityIssue> EvaluateSiblingBorderOverlaps(
        IReadOnlyList<UiOverlapCandidate<string>> borderedBoxes,
        UiBorderAuditOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(borderedBoxes);
        var opt = options ?? UiBorderAuditOptions.CreateDefault();
        if (!opt.CheckSiblingBorderOverlap || borderedBoxes.Count < 2)
        {
            return [];
        }

        var pairs = UiReadabilityAnalyzer.FindOverlappingPairs(borderedBoxes, opt.OverlapThreshold);
        if (pairs.Count == 0)
        {
            return [];
        }

        var issues = new List<UiReadabilityIssue>(pairs.Count);
        for (var i = 0; i < pairs.Count; i++)
        {
            var (first, second, ratio) = pairs[i];
            issues.Add(new UiReadabilityIssue(
                "warning",
                "border_box_overlap",
                first,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Bordered box '{first}' overlaps sibling '{second}' by {ratio * 100f:F1}%.")));
        }

        return issues;
    }

    private static void CheckBorderAndMarginCollapse(
        string safePath,
        Rect2 globalRect,
        UiBoxMargins borderMargins,
        UiBoxMargins contentMargins,
        UiBoxMargins? patchMargins,
        List<UiReadabilityIssue> issues)
    {
        if ((borderMargins.HorizontalTotal > 0f && borderMargins.HorizontalTotal >= globalRect.Size.X) ||
            (borderMargins.VerticalTotal > 0f && borderMargins.VerticalTotal >= globalRect.Size.Y))
        {
            issues.Add(new UiReadabilityIssue(
                "error",
                "border_stroke_collapse",
                safePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Control '{safePath}' border widths ({borderMargins.HorizontalTotal:F1}x{borderMargins.VerticalTotal:F1}) meet or exceed size ({globalRect.Size.X:F1}x{globalRect.Size.Y:F1}).")));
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
    }

    private static void CheckCornerRadii(
        string safePath,
        Rect2 globalRect,
        UiBoxMargins radii,
        float maxCornerRadiusRatio,
        List<UiReadabilityIssue> issues)
    {
        var minSide = MathF.Min(globalRect.Size.X, globalRect.Size.Y);
        if (minSide <= 0f)
        {
            return;
        }

        var maxAllowed = minSide * (float.IsFinite(maxCornerRadiusRatio) ? Math.Clamp(maxCornerRadiusRatio, 0.05f, 0.5f) : 0.5f);
        var maxRadius = MathF.Max(MathF.Max(radii.Left, radii.Top), MathF.Max(radii.Right, radii.Bottom));
        if (maxRadius > maxAllowed + 0.01f)
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "border_corner_radius_overflow",
                safePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Control '{safePath}' corner radius {maxRadius:F1}px exceeds {maxAllowed:F1}px limit for size ({globalRect.Size.X:F1}x{globalRect.Size.Y:F1}).")));
        }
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
        return Inspect(
            root,
            new UiBorderAuditOptions
            {
                ContentScaleFactor = contentScaleFactor,
                SubpixelTolerancePx = tolerancePx,
                IgnoredSubtreeNames = ignoredSubtreeNames ?? [],
                CheckCornerRadiusOverflow = false,
                CheckSiblingBorderOverlap = false,
            });
    }

    /// <summary>使用结构化 <see cref="UiBorderAuditOptions" /> 扫描场景子树内全部可见面板与按钮的边框、圆角、九宫格、聚焦环与重叠合规性。</summary>
    /// <param name="root">待检查场景子树根节点。</param>
    /// <param name="options">可选边框审计配置；为空时使用 <see cref="UiBorderAuditOptions.CreateDefault" />。</param>
    /// <returns>发现的所有边框合规问题列表。</returns>
    [ExcludeFromCodeCoverage(Justification = "Walks live Godot SceneTree Control and StyleBox resources.")]
    public static IReadOnlyList<UiReadabilityIssue> Inspect(Node root, UiBorderAuditOptions? options)
    {
        ArgumentNullException.ThrowIfNull(root);
        var opt = options ?? UiBorderAuditOptions.CreateDefault();
        var issues = new List<UiReadabilityIssue>();

        if (opt.CheckSubpixelBorders)
        {
            issues.AddRange(GodotUiReadabilityProbe.AssertSubpixelSafeBorders(
                root,
                opt.ContentScaleFactor,
                opt.SubpixelTolerancePx,
                opt.IgnoredSubtreeNames));
        }

        if (opt.CheckButtonChromeFit)
        {
            issues.AddRange(GodotUiReadabilityProbe.AssertButtonChromeFit(
                root,
                opt.ButtonMarginParityTolerancePx,
                opt.IgnoredSubtreeNames));
        }

        var ignored = opt.IgnoredSubtreeNames is { Count: > 0 }
            ? new HashSet<string>(opt.IgnoredSubtreeNames, StringComparer.Ordinal)
            : null;
        var siblingPanels = new List<UiOverlapCandidate<string>>();
        InspectPanelsAndFocusRingsRecursive(root, ignored, opt, siblingPanels, issues);
        if (opt.CheckSiblingBorderOverlap)
        {
            issues.AddRange(EvaluateSiblingBorderOverlaps(siblingPanels, opt));
        }

        if (opt.CheckStationaryClipOverflow)
        {
            issues.AddRange(InspectStationaryClipOverflow(root, opt));
        }

        return issues;
    }

    /// <summary>将边框审计问题列表格式化为便于 CI 与日志阅读的结构化诊断报告。</summary>
    /// <param name="issues">审计返回的问题集合。</param>
    /// <returns>人类可读的诊断报告文本。</returns>
    public static string FormatDiagnostics(IReadOnlyList<UiReadabilityIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(issues);
        if (issues.Count == 0)
        {
            return "UiBorderAuditProbe: PASS (0 issues)";
        }

        var sb = new StringBuilder(issues.Count * 80);
        sb.Append(CultureInfo.InvariantCulture, $"UiBorderAuditProbe: {issues.Count} issue(s)");
        for (var i = 0; i < issues.Count; i++)
        {
            var issue = issues[i];
            sb.AppendLine();
            sb.Append(CultureInfo.InvariantCulture, $"- [{issue.Severity}] ({issue.Category}) {issue.NodePath}: {issue.Message}");
        }

        return sb.ToString();
    }

    [ExcludeFromCodeCoverage(Justification = "Walks live Godot Control StyleBox resources.")]
    private static void InspectPanelsAndFocusRingsRecursive(
        Node node,
        HashSet<string>? ignoredSubtrees,
        UiBorderAuditOptions options,
        List<UiOverlapCandidate<string>> siblingPanels,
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
            InspectPanelCollapse(panel, options, siblingPanels, issues);
        }

        if (options.CheckFocusRingHollow &&
            node is Button button &&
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
            InspectPanelsAndFocusRingsRecursive(child, ignoredSubtrees, options, siblingPanels, issues);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot PanelContainer StyleBox margins.")]
    private static void InspectPanelCollapse(
        PanelContainer panel,
        UiBorderAuditOptions options,
        List<UiOverlapCandidate<string>> siblingPanels,
        List<UiReadabilityIssue> issues)
    {
        var style = panel.GetThemeStylebox("panel");
        if (style is null)
        {
            return;
        }

        ExtractStyleBoxGeometry(style, out var borderMargins, out var contentMargins, out var patchMargins, out var cornerRadii);
        var path = GodotUiReadabilityProbe.GetControlNodePath(panel);
        var rect = panel.GetGlobalRect();
        // AssertSubpixelSafeBorders 已覆盖所有控件的亚像素边框检查，面板塌缩与圆角检查不再重复执行亚像素检查。
        var panelOptions = new UiBorderAuditOptions
        {
            ContentScaleFactor = options.ContentScaleFactor,
            SubpixelTolerancePx = options.SubpixelTolerancePx,
            MaxCornerRadiusRatio = options.MaxCornerRadiusRatio,
            CheckSubpixelBorders = false,
            CheckButtonChromeFit = false,
            CheckFocusRingHollow = false,
            CheckCornerRadiusOverflow = options.CheckCornerRadiusOverflow,
            CheckSiblingBorderOverlap = false,
        };
        issues.AddRange(EvaluateBorderBoxWithOptions(
            path,
            rect,
            borderMargins,
            contentMargins,
            panelOptions,
            patchMargins,
            cornerRadii,
            focusDrawsCenter: false));

        if (ShouldTrackForBorderOverlap(borderMargins, style is StyleBoxFlat, style is StyleBoxEmpty))
        {
            var parentScope = panel.GetParent() is { } parent
                ? GodotUiReadabilityProbe.GetControlNodePath(parent)
                : "<root>";
            siblingPanels.Add(new UiOverlapCandidate<string>(path, parentScope, rect));
        }
    }

    /// <summary>判定面板样式是否具备可见边框从而应纳入同级带边框面板重叠审计（纯托管可测试辅助）。</summary>
    /// <param name="borderMargins">已提取的边框宽度。</param>
    /// <param name="isStyleBoxFlat">样式是否为 <see cref="StyleBoxFlat" />。</param>
    /// <param name="isStyleBoxEmpty">样式是否为 <see cref="StyleBoxEmpty" />。</param>
    /// <returns>应纳入带边框面板重叠检测时返回 <see langword="true" />。</returns>
    internal static bool ShouldTrackForBorderOverlap(
        UiBoxMargins borderMargins,
        bool isStyleBoxFlat,
        bool isStyleBoxEmpty)
    {
        if (isStyleBoxEmpty)
        {
            return false;
        }

        if (isStyleBoxFlat)
        {
            return borderMargins.Left > 0f ||
                   borderMargins.Top > 0f ||
                   borderMargins.Right > 0f ||
                   borderMargins.Bottom > 0f;
        }

        return true;
    }

    [ExcludeFromCodeCoverage(Justification = "Reads live Godot StyleBox properties.")]
    private static void ExtractStyleBoxGeometry(
        StyleBox style,
        out UiBoxMargins borderMargins,
        out UiBoxMargins contentMargins,
        out UiBoxMargins? patchMargins,
        out UiBoxMargins? cornerRadii)
    {
        contentMargins = new UiBoxMargins(
            MathF.Max(0f, style.GetMargin(Side.Left)),
            MathF.Max(0f, style.GetMargin(Side.Top)),
            MathF.Max(0f, style.GetMargin(Side.Right)),
            MathF.Max(0f, style.GetMargin(Side.Bottom)));
        patchMargins = style is StyleBoxTexture textureStyle
            ? new UiBoxMargins(
                textureStyle.TextureMarginLeft,
                textureStyle.TextureMarginTop,
                textureStyle.TextureMarginRight,
                textureStyle.TextureMarginBottom)
            : null;
        if (style is StyleBoxFlat flatStyle)
        {
            borderMargins = new UiBoxMargins(
                flatStyle.BorderWidthLeft,
                flatStyle.BorderWidthTop,
                flatStyle.BorderWidthRight,
                flatStyle.BorderWidthBottom);
            cornerRadii = new UiBoxMargins(
                flatStyle.CornerRadiusTopLeft,
                flatStyle.CornerRadiusTopRight,
                flatStyle.CornerRadiusBottomRight,
                flatStyle.CornerRadiusBottomLeft);
            return;
        }

        borderMargins = default;
        cornerRadii = null;
    }
}
