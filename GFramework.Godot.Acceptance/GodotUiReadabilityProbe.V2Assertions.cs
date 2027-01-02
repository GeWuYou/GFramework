// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     <see cref="GodotUiReadabilityProbe" /> 的 v2 完整路径上报、亚像素安全边框、按钮九宫格适配、折叠换行标签与浮层几何校验扩展。
/// </summary>
public static partial class GodotUiReadabilityProbe
{
    private static readonly string[] ButtonChromeStyleStates = ["normal", "hover", "pressed", "disabled"];

    /// <summary>
    ///     获取节点的完整场景树路径；若节点尚未入树则回退拼接祖先链路径，避免仅上报裸节点名导致难以定位。
    /// </summary>
    /// <param name="node">目标节点。</param>
    /// <returns>规范化的完整层级路径字符串。</returns>
    public static string GetControlNodePath(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node.IsInsideTree())
        {
            var treePath = node.GetPath().ToString();
            if (!string.IsNullOrWhiteSpace(treePath))
            {
                return treePath;
            }
        }

        var segments = new List<string>();
        for (Node? current = node; current is not null; current = current.GetParent())
        {
            var name = current.Name.ToString();
            if (!string.IsNullOrEmpty(name))
            {
                segments.Add(name);
            }
        }

        if (segments.Count == 0)
        {
            return "<unnamed>";
        }

        segments.Reverse();
        return string.Join('/', segments);
    }

    /// <summary>
    ///     断言子树内所有带边框的可见控件在当前缩放倍率下均满足整像素边框与边界对齐要求。
    /// </summary>
    /// <param name="root">待检查的场景子树根节点。</param>
    /// <param name="contentScaleFactor">有效内容缩放系数（默认 <c>1f</c>）。</param>
    /// <param name="tolerancePx">允许的浮点误差容差（默认 <c>0.01f</c>）。</param>
    /// <param name="ignoredSubtreeNames">可选跳过检查的子树节点名集合。</param>
    /// <returns>发现的所有亚像素边框问题列表；通过时为空列表。</returns>
    public static IReadOnlyList<UiReadabilityIssue> AssertSubpixelSafeBorders(
        Node root,
        float contentScaleFactor = 1f,
        float tolerancePx = 0.01f,
        IReadOnlyCollection<string>? ignoredSubtreeNames = null)
    {
        ArgumentNullException.ThrowIfNull(root);
        var visibleRect = root.GetViewport()?.GetVisibleRect() ?? new Rect2(Vector2.Zero, new Vector2(1920f, 1080f));
        var controls = CollectVisibleControls(root, visibleRect, skipScrollClipped: true);
        var ignoredSubtrees = ignoredSubtreeNames is { Count: > 0 } ? BuildNameSet(ignoredSubtreeNames) : [];
        var issues = new List<UiReadabilityIssue>();
        AppendSubpixelBorderIssues(controls, ignoredSubtrees, contentScaleFactor, tolerancePx, issues);
        return issues;
    }

    /// <summary>
    ///     断言子树内所有可见交互按钮不存在九宫格/内容边距坍塌，且 <c>normal</c>/<c>hover</c>/<c>pressed</c>/<c>disabled</c> 样式边距保持一致。
    /// </summary>
    /// <param name="root">待检查的场景子树根节点。</param>
    /// <param name="marginParityTolerancePx">状态间边距差异容差（像素，默认 <c>0.5f</c>）。</param>
    /// <param name="ignoredSubtreeNames">可选跳过检查的子树节点名集合。</param>
    /// <returns>发现的所有按钮外观/边距异常问题列表；通过时为空列表。</returns>
    public static IReadOnlyList<UiReadabilityIssue> AssertButtonChromeFit(
        Node root,
        float marginParityTolerancePx = 0.5f,
        IReadOnlyCollection<string>? ignoredSubtreeNames = null)
    {
        ArgumentNullException.ThrowIfNull(root);
        var visibleRect = root.GetViewport()?.GetVisibleRect() ?? new Rect2(Vector2.Zero, new Vector2(1920f, 1080f));
        var controls = CollectVisibleControls(root, visibleRect, skipScrollClipped: true);
        var buttons = controls.OfType<BaseButton>().ToList();
        var ignoredSubtrees = ignoredSubtreeNames is { Count: > 0 } ? BuildNameSet(ignoredSubtreeNames) : [];
        var issues = new List<UiReadabilityIssue>();
        AppendButtonChromeFitIssues(buttons, ignoredSubtrees, marginParityTolerancePx, issues);
        return issues;
    }

    /// <summary>
    ///     断言子树内所有开启自动换行的可见 <see cref="Label" /> 与 <see cref="RichTextLabel" /> 均未发生宽度坍塌或垂直内容裁切。
    /// </summary>
    /// <param name="root">待检查的场景子树根节点。</param>
    /// <param name="minWrappedWidthPx">自动换行文本允许的最小宽度（像素，默认 <c>24f</c>）。</param>
    /// <param name="verticalClipTolerancePx">垂直裁切判定容差（像素，默认 <c>2f</c>）。</param>
    /// <param name="ignoredSubtreeNames">可选跳过检查的子树节点名集合。</param>
    /// <returns>发现的所有坍塌或垂直裁切问题列表；通过时为空列表。</returns>
    public static IReadOnlyList<UiReadabilityIssue> AssertNoCollapsedWrappedLabels(
        Node root,
        float minWrappedWidthPx = 24f,
        float verticalClipTolerancePx = 2f,
        IReadOnlyCollection<string>? ignoredSubtreeNames = null)
    {
        ArgumentNullException.ThrowIfNull(root);
        var visibleRect = root.GetViewport()?.GetVisibleRect() ?? new Rect2(Vector2.Zero, new Vector2(1920f, 1080f));
        var controls = CollectVisibleControls(root, visibleRect, skipScrollClipped: true);
        var labels = controls.OfType<Label>().ToList();
        var richLabels = controls.OfType<RichTextLabel>().ToList();
        var ignoredSubtrees = ignoredSubtreeNames is { Count: > 0 } ? BuildNameSet(ignoredSubtreeNames) : [];
        var issues = new List<UiReadabilityIssue>();
        AppendCollapsedWrappedLabelIssues(
            labels,
            richLabels,
            ignoredSubtrees,
            minWrappedWidthPx,
            verticalClipTolerancePx,
            issues);
        return issues;
    }

    /// <summary>
    ///     校验单个浮动气泡/悬浮卡片控件的几何健康度（重排膨胀、留白占比与视口边界）。
    /// </summary>
    /// <param name="popover">待检查的浮层根控件。</param>
    /// <param name="viewport">关联视口；为空时从 <paramref name="popover" /> 解析。</param>
    /// <param name="options">可选浮层几何校验阈值。</param>
    /// <returns>包含留白占比、长宽比与全部异常条目的结构化校验结果。</returns>
    public static FloatingPopoverGeometryResult ValidateFloatingPopoverGeometry(
        Control popover,
        Viewport? viewport = null,
        FloatingPopoverGeometryOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(popover);
        var effectiveViewport = viewport ?? popover.GetViewport();
        var viewportRect = effectiveViewport?.GetVisibleRect() ?? new Rect2(Vector2.Zero, new Vector2(1920f, 1080f));
        var popoverRect = popover.GetGlobalRect();
        var visibleChildren = CollectVisibleControls(popover, viewportRect, skipScrollClipped: true);
        var contentRects = new List<Rect2>(visibleChildren.Count);

        for (var i = 0; i < visibleChildren.Count; i++)
        {
            var child = visibleChildren[i];
            if (ReferenceEquals(child, popover))
            {
                continue;
            }

            if (child is Label or RichTextLabel or BaseButton or TextureRect or LineEdit or ProgressBar or HSeparator or VSeparator)
            {
                contentRects.Add(child.GetGlobalRect());
            }
        }

        return UiReadabilityAnalyzer.ValidateFloatingPopoverGeometry(
            GetControlNodePath(popover),
            popoverRect,
            contentRects,
            viewportRect,
            options);
    }

    private static void EvaluateOptInV2Assertions(
        List<Control> controls,
        List<Label> labels,
        List<RichTextLabel> richTextLabels,
        List<BaseButton> buttons,
        Rect2 visibleRect,
        Image image,
        UiReadabilityOptions options,
        List<UiReadabilityIssue> issues)
    {
        var ignoredSubtrees = BuildNameSet(options.IgnoredSubtreeNames);
        if (options.CheckSubpixelSafeBorders)
        {
            var scale = visibleRect.Size.X > 0f && image.GetWidth() > 0
                ? image.GetWidth() / visibleRect.Size.X
                : 1f;
            AppendSubpixelBorderIssues(controls, ignoredSubtrees, scale, options.SubpixelBorderTolerancePx, issues);
        }

        if (options.CheckButtonChromeFit)
        {
            AppendButtonChromeFitIssues(buttons, ignoredSubtrees, options.ButtonChromeMarginParityTolerancePx, issues);
        }

        if (options.CheckCollapsedWrappedLabels)
        {
            AppendCollapsedWrappedLabelIssues(
                labels,
                richTextLabels,
                ignoredSubtrees,
                options.MinWrappedLabelWidthPx,
                options.CollapsedLabelVerticalClipTolerancePx,
                issues);
        }

        if (options.MinLineHeightRatio is { } minLineHeightRatio)
        {
            AppendLineHeightIssues(labels, ignoredSubtrees, minLineHeightRatio, issues);
        }
    }

    /// <summary>将 UI 可读性审计问题列表格式化为便于 CI 与日志阅读的结构化诊断报告。</summary>
    /// <param name="issues">审计返回的问题集合。</param>
    /// <returns>人类可读的诊断报告文本。</returns>
    public static string FormatDiagnostics(IReadOnlyList<UiReadabilityIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(issues);
        if (issues.Count == 0)
        {
            return "GodotUiReadabilityProbe: PASS (0 issues)";
        }

        var sb = new StringBuilder(issues.Count * 80);
        sb.Append(CultureInfo.InvariantCulture, $"GodotUiReadabilityProbe: {issues.Count} issue(s)");
        for (var i = 0; i < issues.Count; i++)
        {
            var issue = issues[i];
            sb.AppendLine();
            sb.Append(CultureInfo.InvariantCulture, $"- [{issue.Severity}] ({issue.Category}) {issue.NodePath}: {issue.Message}");
        }

        return sb.ToString();
    }

    private static void AppendLineHeightIssues(
        List<Label> labels,
        HashSet<string> ignoredSubtrees,
        float minLineHeightRatio,
        List<UiReadabilityIssue> issues)
    {
        for (var i = 0; i < labels.Count; i++)
        {
            var label = labels[i];
            if (IsInsideNamedSubtree(label, ignoredSubtrees) ||
                string.IsNullOrWhiteSpace(label.Text) ||
                label.GetLineCount() <= 1)
            {
                continue;
            }

            var settings = label.LabelSettings;
            var effectiveFontSize = settings is { FontSize: > 0 }
                ? settings.FontSize
                : label.GetThemeFontSize("font_size");
            var effectiveFont = settings?.Font ?? label.GetThemeFont("font");
            var fontHeight = effectiveFont is not null && effectiveFontSize > 0
                ? effectiveFont.GetHeight(effectiveFontSize)
                : 0f;
            var measuredLineHeight = label.GetLineHeight();
            var effectiveLineSpacing = settings is not null
                ? settings.LineSpacing
                : label.GetThemeConstant("line_spacing");
            var effectiveLineHeight = UiReadabilityAnalyzer.ComputeEffectiveLineHeight(
                effectiveFontSize,
                measuredLineHeight,
                fontHeight,
                effectiveLineSpacing);
            var issue = UiReadabilityAnalyzer.CheckLineHeightRatio(
                GetControlNodePath(label),
                effectiveFontSize,
                effectiveLineHeight,
                minLineHeightRatio);
            if (issue is not null)
            {
                issues.Add(issue);
            }
        }
    }

    private static string ResolveCanvasLayerScopeKey(Node node)
    {
        for (Node? current = node.GetParent(); current is not null; current = current.GetParent())
        {
            if (current is CanvasLayer layer)
            {
                return string.Create(
                    CultureInfo.InvariantCulture,
                    $"CanvasLayer:{layer.Layer}:{layer.GetInstanceId()}");
            }
        }

        return "RootViewport";
    }

    private static void AppendSubpixelBorderIssues(
        List<Control> controls,
        HashSet<string> ignoredSubtrees,
        float contentScaleFactor,
        float tolerancePx,
        List<UiReadabilityIssue> issues)
    {
        for (var i = 0; i < controls.Count; i++)
        {
            var control = controls[i];
            if (IsInsideNamedSubtree(control, ignoredSubtrees))
            {
                continue;
            }

            if (TryReadFlatBorderMargins(control, out var borderMargins))
            {
                var found = UiReadabilityAnalyzer.CheckSubpixelSafeBorder(
                    GetControlNodePath(control),
                    control.GetGlobalRect(),
                    borderMargins,
                    contentScaleFactor,
                    tolerancePx);
                for (var f = 0; f < found.Count; f++)
                {
                    issues.Add(found[f]);
                }
            }
        }
    }

    private static void AppendButtonChromeFitIssues(
        List<BaseButton> buttons,
        HashSet<string> ignoredSubtrees,
        float marginParityTolerancePx,
        List<UiReadabilityIssue> issues)
    {
        for (var i = 0; i < buttons.Count; i++)
        {
            var button = buttons[i];
            if (IsInsideNamedSubtree(button, ignoredSubtrees) || button.MouseFilter == Control.MouseFilterEnum.Ignore)
            {
                continue;
            }

            if (button is not Button stdButton)
            {
                continue;
            }

            var normalStyle = stdButton.GetThemeStylebox("normal");
            if (normalStyle is null)
            {
                continue;
            }

            var normalMargins = ReadContentMargins(normalStyle);
            UiBoxMargins? patchMargins = normalStyle is StyleBoxTexture textureStyle
                ? new UiBoxMargins(
                    textureStyle.TextureMarginLeft,
                    textureStyle.TextureMarginTop,
                    textureStyle.TextureMarginRight,
                    textureStyle.TextureMarginBottom)
                : null;

            var stateMargins = new Dictionary<string, UiBoxMargins>(StringComparer.Ordinal);
            for (var s = 0; s < ButtonChromeStyleStates.Length; s++)
            {
                var stateName = ButtonChromeStyleStates[s];
                var stateStyle = stdButton.GetThemeStylebox(stateName);
                if (stateStyle is not null)
                {
                    stateMargins[stateName] = ReadContentMargins(stateStyle);
                }
            }

            var found = UiReadabilityAnalyzer.ValidateButtonChromeFit(
                GetControlNodePath(stdButton),
                stdButton.GetGlobalRect().Size,
                normalMargins,
                patchMargins,
                stateMargins,
                marginParityTolerancePx);
            for (var f = 0; f < found.Count; f++)
            {
                issues.Add(found[f]);
            }
        }
    }

    private static void AppendCollapsedWrappedLabelIssues(
        List<Label> labels,
        List<RichTextLabel> richLabels,
        HashSet<string> ignoredSubtrees,
        float minWrappedWidthPx,
        float verticalClipTolerancePx,
        List<UiReadabilityIssue> issues)
    {
        for (var i = 0; i < labels.Count; i++)
        {
            var label = labels[i];
            if (IsInsideNamedSubtree(label, ignoredSubtrees) || label.AutowrapMode == TextServer.AutowrapMode.Off)
            {
                continue;
            }

            var found = UiReadabilityAnalyzer.CheckCollapsedWrappedLabel(
                GetControlNodePath(label),
                label.Text,
                label.Size,
                label.GetCombinedMinimumSize().Y,
                label.GetThemeFontSize("font_size"),
                isAutowrapped: true,
                isScrollable: HasScrollContainerAncestor(label),
                minWrappedWidthPx,
                verticalClipTolerancePx);
            for (var f = 0; f < found.Count; f++)
            {
                issues.Add(found[f]);
            }
        }

        for (var i = 0; i < richLabels.Count; i++)
        {
            var rtl = richLabels[i];
            if (IsInsideNamedSubtree(rtl, ignoredSubtrees) || rtl.AutowrapMode == TextServer.AutowrapMode.Off)
            {
                continue;
            }

            var isScrollable = rtl.ScrollActive || HasScrollContainerAncestor(rtl);
            var found = UiReadabilityAnalyzer.CheckCollapsedWrappedLabel(
                GetControlNodePath(rtl),
                rtl.GetParsedText(),
                rtl.Size,
                rtl.GetContentHeight(),
                rtl.GetThemeFontSize("normal_font_size"),
                isAutowrapped: true,
                isScrollable,
                minWrappedWidthPx,
                verticalClipTolerancePx);
            for (var f = 0; f < found.Count; f++)
            {
                issues.Add(found[f]);
            }
        }
    }

    private static bool TryReadFlatBorderMargins(Control control, out UiBoxMargins margins)
    {
        margins = default;
        var styleName = control is Button ? "normal" : "panel";
        if (!control.HasThemeStylebox(styleName))
        {
            return false;
        }

        var style = control.GetThemeStylebox(styleName);
        if (style is not StyleBoxFlat flat)
        {
            return false;
        }

        margins = new UiBoxMargins(
            flat.BorderWidthLeft,
            flat.BorderWidthTop,
            flat.BorderWidthRight,
            flat.BorderWidthBottom);
        return true;
    }

    private static UiBoxMargins ReadContentMargins(StyleBox style)
    {
        return new UiBoxMargins(
            MathF.Max(0f, style.GetMargin(Side.Left)),
            MathF.Max(0f, style.GetMargin(Side.Top)),
            MathF.Max(0f, style.GetMargin(Side.Right)),
            MathF.Max(0f, style.GetMargin(Side.Bottom)));
    }
}
