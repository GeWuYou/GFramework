// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     模态卡片紧致度与视口安全边距审计探针：
///     检测弹窗在 <c>720p + ExtraLarge</c> / <c>1280×800</c> 等紧凑视口下是否溢出、贴边过紧或出现过大空白浪费。
/// </summary>
public static class ModalTightnessAudit
{
    /// <summary>纯托管评估单个模态卡片的视口边距、越界裁切与内容留白占比。</summary>
    /// <param name="nodePath">模态卡片节点路径。</param>
    /// <param name="modalCardRect">模态卡片全局矩形。</param>
    /// <param name="contentRects">卡片内可见内容控件全局矩形集合。</param>
    /// <param name="viewportRect">逻辑视口矩形。</param>
    /// <param name="minViewportMarginPx">卡片四边距离视口边缘的最低建议留白（像素，默认 <c>16f</c>）。</param>
    /// <param name="maxBlankRatio">卡片内部允许的最大留白占比（<c>0..1</c>，默认 <c>0.72f</c>）。</param>
    /// <returns>发现的所有紧致度或越界问题列表。</returns>
    public static IReadOnlyList<UiReadabilityIssue> Evaluate(
        string nodePath,
        Rect2 modalCardRect,
        IReadOnlyList<Rect2> contentRects,
        Rect2 viewportRect,
        float minViewportMarginPx = 16f,
        float maxBlankRatio = 0.72f)
    {
        return Evaluate(
            nodePath,
            modalCardRect,
            contentRects,
            viewportRect,
            new ModalTightnessAuditOptions
            {
                MinViewportMarginPx = minViewportMarginPx,
                MaxBlankRatio = maxBlankRatio,
            });
    }

    /// <summary>使用结构化 <see cref="ModalTightnessAuditOptions" /> 纯托管评估单个模态卡片的紧致度、占屏比例与内容覆盖率。</summary>
    /// <param name="nodePath">模态卡片节点路径。</param>
    /// <param name="modalCardRect">模态卡片全局矩形。</param>
    /// <param name="contentRects">卡片内可见内容控件全局矩形集合。</param>
    /// <param name="viewportRect">逻辑视口矩形。</param>
    /// <param name="options">可选模态紧致度审计配置；为空时使用 <see cref="ModalTightnessAuditOptions.CreateDefault" />。</param>
    /// <returns>发现的所有紧致度、占屏比例或越界问题列表。</returns>
    public static IReadOnlyList<UiReadabilityIssue> Evaluate(
        string nodePath,
        Rect2 modalCardRect,
        IReadOnlyList<Rect2> contentRects,
        Rect2 viewportRect,
        ModalTightnessAuditOptions? options)
    {
        ArgumentNullException.ThrowIfNull(contentRects);
        var opt = options ?? ModalTightnessAuditOptions.CreateDefault();
        var safePath = string.IsNullOrWhiteSpace(nodePath) ? "<unknown>" : nodePath;
        var issues = new List<UiReadabilityIssue>();

        if (modalCardRect.Size.X <= 1f || modalCardRect.Size.Y <= 1f)
        {
            issues.Add(new UiReadabilityIssue(
                "error",
                "modal_card_collapsed",
                safePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Modal card '{safePath}' has degenerate size ({modalCardRect.Size.X:F1}x{modalCardRect.Size.Y:F1}).")));
            return issues;
        }

        if (viewportRect.Size.X > 0f && viewportRect.Size.Y > 0f)
        {
            CheckViewportClearance(safePath, modalCardRect, viewportRect, opt.MinViewportMarginPx, issues);
            CheckViewportRatios(safePath, modalCardRect, viewportRect, opt, issues);
        }

        var maxBlank = float.IsFinite(opt.MaxBlankRatio) ? Math.Clamp(opt.MaxBlankRatio, 0f, 1f) : 0.72f;
        var popoverCheck = UiReadabilityAnalyzer.ValidateFloatingPopoverGeometry(
            safePath,
            modalCardRect,
            contentRects,
            viewportRect,
            new FloatingPopoverGeometryOptions
            {
                MaxBlankRatio = maxBlank,
                MaxViewportWidthRatio = 1.0f,
                MaxViewportHeightRatio = 1.0f,
                MaxAspectRatio = 10f,
            });
        AppendBlankAndCoverageIssues(safePath, popoverCheck, opt, issues);
        return issues;
    }

    private static void CheckViewportRatios(
        string safePath,
        Rect2 modalCardRect,
        Rect2 viewportRect,
        ModalTightnessAuditOptions options,
        List<UiReadabilityIssue> issues)
    {
        var widthRatio = modalCardRect.Size.X / viewportRect.Size.X;
        var heightRatio = modalCardRect.Size.Y / viewportRect.Size.Y;
        var maxW = float.IsFinite(options.MaxViewportWidthRatio) ? Math.Clamp(options.MaxViewportWidthRatio, 0f, 1.0f) : 1.0f;
        var maxH = float.IsFinite(options.MaxViewportHeightRatio) ? Math.Clamp(options.MaxViewportHeightRatio, 0f, 1.0f) : 1.0f;

        if (maxW < 1.0f && widthRatio > maxW)
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "modal_viewport_width_ratio_exceeded",
                safePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Modal card '{safePath}' width occupies {widthRatio * 100f:F1}% of viewport (max {maxW * 100f:F0}%).")));
        }

        if (maxH < 1.0f && heightRatio > maxH)
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "modal_viewport_height_ratio_exceeded",
                safePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Modal card '{safePath}' height occupies {heightRatio * 100f:F1}% of viewport (max {maxH * 100f:F0}%).")));
        }
    }

    private static void AppendBlankAndCoverageIssues(
        string safePath,
        FloatingPopoverGeometryResult popoverCheck,
        ModalTightnessAuditOptions options,
        List<UiReadabilityIssue> issues)
    {
        for (var i = 0; i < popoverCheck.Issues.Count; i++)
        {
            var issue = popoverCheck.Issues[i];
            if (string.Equals(issue.Category, "popover_excessive_blank_ratio", StringComparison.Ordinal))
            {
                issues.Add(new UiReadabilityIssue("warning", "modal_excessive_blank_ratio", safePath, issue.Message));
            }
        }

        var minCoverage = float.IsFinite(options.MinContentCoverageRatio) ? Math.Clamp(options.MinContentCoverageRatio, 0f, 1f) : 0f;
        if (minCoverage > 0f)
        {
            var coverage = Math.Clamp(1f - popoverCheck.BlankRatio, 0f, 1f);
            if (coverage < minCoverage)
            {
                issues.Add(new UiReadabilityIssue(
                    "warning",
                    "modal_low_content_coverage",
                    safePath,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"Modal card '{safePath}' content coverage {coverage * 100f:F1}% is below minimum {minCoverage * 100f:F0}%.")));
            }
        }
    }

    private static void CheckViewportClearance(
        string safePath,
        Rect2 modalCardRect,
        Rect2 viewportRect,
        float minViewportMarginPx,
        List<UiReadabilityIssue> issues)
    {
        var left = modalCardRect.Position.X - viewportRect.Position.X;
        var top = modalCardRect.Position.Y - viewportRect.Position.Y;
        var right = viewportRect.End.X - modalCardRect.End.X;
        var bottom = viewportRect.End.Y - modalCardRect.End.Y;
        var minEdge = MathF.Min(MathF.Min(left, right), MathF.Min(top, bottom));
        if (minEdge < -1f)
        {
            issues.Add(new UiReadabilityIssue(
                "error",
                "modal_viewport_overflow",
                safePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Modal card '{safePath}' overflows viewport by {MathF.Abs(minEdge):F1}px.")));
        }
        else if (minEdge < minViewportMarginPx)
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "modal_viewport_margin_tight",
                safePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Modal card '{safePath}' clearance {minEdge:F1}px is below recommended {minViewportMarginPx:F1}px.")));
        }
    }

    /// <summary>检查实时模态卡片控件在当前视口下的紧致度与安全边距。</summary>
    /// <param name="modalCard">模态卡片根控件。</param>
    /// <param name="viewport">可选视口；为空时从 <paramref name="modalCard" /> 解析。</param>
    /// <param name="minViewportMarginPx">四边最低建议留白（像素，默认 <c>16f</c>）。</param>
    /// <param name="maxBlankRatio">允许的最大留白占比（默认 <c>0.72f</c>）。</param>
    /// <returns>发现的所有紧致度问题列表。</returns>
    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot Control hierarchy and Viewport rects.")]
    public static IReadOnlyList<UiReadabilityIssue> Inspect(
        Control modalCard,
        Viewport? viewport = null,
        float minViewportMarginPx = 16f,
        float maxBlankRatio = 0.72f)
    {
        ArgumentNullException.ThrowIfNull(modalCard);
        var effectiveViewport = viewport ?? modalCard.GetViewport();
        var viewportRect = effectiveViewport?.GetVisibleRect() ?? new Rect2(Vector2.Zero, new Vector2(1920f, 1080f));
        var contentRects = new List<Rect2>();
        CollectLeafContentRects(modalCard, modalCard, ignoredNames: null, contentRects);
        return Evaluate(
            GodotUiReadabilityProbe.GetControlNodePath(modalCard),
            modalCard.GetGlobalRect(),
            contentRects,
            viewportRect,
            minViewportMarginPx,
            maxBlankRatio);
    }

    /// <summary>使用结构化 <see cref="ModalTightnessAuditOptions" /> 检查实时模态卡片控件在当前视口下的紧致度与安全边距。</summary>
    /// <param name="modalCard">模态卡片根控件。</param>
    /// <param name="options">可选模态紧致度审计配置；为空时使用 <see cref="ModalTightnessAuditOptions.CreateDefault" />。</param>
    /// <param name="viewport">可选视口；为空时从 <paramref name="modalCard" /> 解析。</param>
    /// <returns>发现的所有紧致度问题列表。</returns>
    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot Control hierarchy and Viewport rects.")]
    public static IReadOnlyList<UiReadabilityIssue> InspectWithOptions(
        Control modalCard,
        ModalTightnessAuditOptions? options = null,
        Viewport? viewport = null)
    {
        ArgumentNullException.ThrowIfNull(modalCard);
        var opt = options ?? ModalTightnessAuditOptions.CreateDefault();
        var effectiveViewport = viewport ?? modalCard.GetViewport();
        var viewportRect = effectiveViewport?.GetVisibleRect() ?? new Rect2(Vector2.Zero, new Vector2(1920f, 1080f));
        var ignored = opt.IgnoredControlNames is { Count: > 0 }
            ? new HashSet<string>(opt.IgnoredControlNames, StringComparer.Ordinal)
            : null;
        var contentRects = new List<Rect2>();
        CollectLeafContentRects(modalCard, modalCard, ignored, contentRects);
        return Evaluate(
            GodotUiReadabilityProbe.GetControlNodePath(modalCard),
            modalCard.GetGlobalRect(),
            contentRects,
            viewportRect,
            opt);
    }

    /// <summary>将模态紧致度审计问题列表格式化为便于 CI 与日志阅读的结构化诊断报告。</summary>
    /// <param name="issues">审计返回的问题集合。</param>
    /// <returns>人类可读的诊断报告文本。</returns>
    public static string FormatDiagnostics(IReadOnlyList<UiReadabilityIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(issues);
        if (issues.Count == 0)
        {
            return "ModalTightnessAudit: PASS (0 issues)";
        }

        var sb = new StringBuilder(issues.Count * 80);
        sb.Append(CultureInfo.InvariantCulture, $"ModalTightnessAudit: {issues.Count} issue(s)");
        for (var i = 0; i < issues.Count; i++)
        {
            var issue = issues[i];
            sb.AppendLine();
            sb.Append(CultureInfo.InvariantCulture, $"- [{issue.Severity}] ({issue.Category}) {issue.NodePath}: {issue.Message}");
        }

        return sb.ToString();
    }

    [ExcludeFromCodeCoverage(Justification = "Walks live Godot Control subtree.")]
    private static void CollectLeafContentRects(
        Node node,
        Control rootCard,
        HashSet<string>? ignoredNames,
        List<Rect2> rects)
    {
        if (ignoredNames is not null && ignoredNames.Contains(node.Name.ToString()))
        {
            return;
        }

        if (node is Control control)
        {
            if (!control.IsVisibleInTree())
            {
                return;
            }

            if (!ReferenceEquals(control, rootCard) &&
                control is Label or RichTextLabel or BaseButton or TextureRect or LineEdit or global::Godot.Range or HSeparator)
            {
                rects.Add(control.GetGlobalRect());
            }
        }

        foreach (var child in node.GetChildren())
        {
            CollectLeafContentRects(child, rootCard, ignoredNames, rects);
        }
    }
}
