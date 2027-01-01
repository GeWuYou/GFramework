// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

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
        ArgumentNullException.ThrowIfNull(contentRects);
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
            CheckViewportClearance(safePath, modalCardRect, viewportRect, minViewportMarginPx, issues);
        }

        var popoverCheck = UiReadabilityAnalyzer.ValidateFloatingPopoverGeometry(
            safePath,
            modalCardRect,
            contentRects,
            viewportRect,
            new FloatingPopoverGeometryOptions
            {
                MaxBlankRatio = Math.Clamp(maxBlankRatio, 0.1f, 0.99f),
                MaxViewportWidthRatio = 1.0f,
                MaxViewportHeightRatio = 1.0f,
                MaxAspectRatio = 10f,
            });
        for (var i = 0; i < popoverCheck.Issues.Count; i++)
        {
            var issue = popoverCheck.Issues[i];
            if (string.Equals(issue.Category, "popover_excessive_blank_ratio", StringComparison.Ordinal))
            {
                issues.Add(new UiReadabilityIssue("warning", "modal_excessive_blank_ratio", safePath, issue.Message));
            }
        }

        return issues;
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
        CollectLeafContentRects(modalCard, modalCard, contentRects);
        return Evaluate(
            GodotUiReadabilityProbe.GetControlNodePath(modalCard),
            modalCard.GetGlobalRect(),
            contentRects,
            viewportRect,
            minViewportMarginPx,
            maxBlankRatio);
    }

    [ExcludeFromCodeCoverage(Justification = "Walks live Godot Control subtree.")]
    private static void CollectLeafContentRects(Node node, Control rootCard, List<Rect2> rects)
    {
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
            CollectLeafContentRects(child, rootCard, rects);
        }
    }
}
