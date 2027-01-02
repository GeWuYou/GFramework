// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     <see cref="UiReadabilityAnalyzer" /> 的 v2 纯托管几何判定、CanvasLayer 分组重叠与浮层留白比例分析扩展。
/// </summary>
public static partial class UiReadabilityAnalyzer
{
    private const int PopoverSampleGridAxis = 24;

    /// <summary>
    ///     仅在同一渲染层/可见分组作用域键（<see cref="UiOverlapCandidate{TTag}.ScopeKey" />）内部检测重叠超过阈值的控件对（纯托管可测试辅助）。
    /// </summary>
    /// <typeparam name="TTag">候选控件标识类型。</typeparam>
    /// <param name="candidates">带作用域键的重叠候选列表。</param>
    /// <param name="overlapThreshold">触发重叠判定的最小交集面积占比阈值。</param>
    /// <param name="isExempt">可选豁免谓词；返回 <see langword="true" /> 时跳过该控件对。</param>
    /// <returns>命中的重叠对及其交集占比列表。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="candidates" /> 为 <see langword="null" /> 时抛出。</exception>
    public static IReadOnlyList<(TTag First, TTag Second, float OverlapRatio)> FindOverlappingPairs<TTag>(
        IReadOnlyList<UiOverlapCandidate<TTag>> candidates,
        float overlapThreshold = 0.15f,
        Func<TTag, TTag, bool>? isExempt = null)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        var threshold = float.IsFinite(overlapThreshold) ? MathF.Max(0f, overlapThreshold) : 0.15f;
        var results = new List<(TTag First, TTag Second, float OverlapRatio)>();

        for (var i = 0; i < candidates.Count; i++)
        {
            var a = candidates[i];
            for (var j = i + 1; j < candidates.Count; j++)
            {
                var b = candidates[j];
                if (!string.Equals(a.ScopeKey, b.ScopeKey, StringComparison.Ordinal))
                {
                    continue;
                }

                if (isExempt is not null && isExempt(a.Tag, b.Tag))
                {
                    continue;
                }

                var ratio = ComputeOverlapRatio(a.Rect, b.Rect);
                if (ratio > threshold)
                {
                    results.Add((a.Tag, b.Tag, ratio));
                }
            }
        }

        return results;
    }

    /// <summary>
    ///     检查控件全局矩形与四边边框宽度在指定缩放因子下是否保持整像素安全（避免 1px 细线消失或亚像素模糊，纯托管可测试辅助）。
    /// </summary>
    /// <param name="nodePath">控件完整节点路径。</param>
    /// <param name="globalRect">控件全局逻辑矩形。</param>
    /// <param name="borderMargins">四边边框宽度（左、上、右、下）。</param>
    /// <param name="contentScaleFactor">有效内容/像素缩放系数（默认 <c>1f</c>）。</param>
    /// <param name="tolerancePx">允许的浮点误差容差（默认 <c>0.01f</c>）。</param>
    /// <returns>发现的亚像素边框问题列表；通过时为空列表。</returns>
    public static IReadOnlyList<UiReadabilityIssue> CheckSubpixelSafeBorder(
        string nodePath,
        Rect2 globalRect,
        UiBoxMargins borderMargins,
        float contentScaleFactor = 1f,
        float tolerancePx = 0.01f)
    {
        var safePath = string.IsNullOrWhiteSpace(nodePath) ? "<unknown>" : nodePath;
        var scale = float.IsFinite(contentScaleFactor) && contentScaleFactor > 0f ? contentScaleFactor : 1f;
        var tol = float.IsFinite(tolerancePx) && tolerancePx >= 0f ? tolerancePx : 0.01f;
        var issues = new List<UiReadabilityIssue>();

        var hasAnyBorder = borderMargins.Left > 0f ||
                           borderMargins.Top > 0f ||
                           borderMargins.Right > 0f ||
                           borderMargins.Bottom > 0f;
        if (!hasAnyBorder)
        {
            return issues;
        }

        CheckScaledBorderSide(safePath, "left", borderMargins.Left, scale, tol, issues);
        CheckScaledBorderSide(safePath, "top", borderMargins.Top, scale, tol, issues);
        CheckScaledBorderSide(safePath, "right", borderMargins.Right, scale, tol, issues);
        CheckScaledBorderSide(safePath, "bottom", borderMargins.Bottom, scale, tol, issues);

        if (IsFractional(globalRect.Position.X * scale, tol) ||
            IsFractional(globalRect.Position.Y * scale, tol) ||
            IsFractional(globalRect.Size.X * scale, tol) ||
            IsFractional(globalRect.Size.Y * scale, tol))
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "subpixel_border_position",
                safePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Bordered control '{safePath}' has fractional scaled bounds ({globalRect.Position.X * scale:F2}, {globalRect.Position.Y * scale:F2}, {globalRect.Size.X * scale:F2}x{globalRect.Size.Y * scale:F2}).")));
        }

        return issues;
    }

    /// <summary>
    ///     检查按钮尺寸与九宫格贴图/内容边距是否发生坍塌，并校验 <c>normal</c> 与其它交互状态样式盒的边距一致性（纯托管可测试辅助）。
    /// </summary>
    /// <param name="nodePath">按钮完整节点路径。</param>
    /// <param name="buttonSize">按钮实际尺寸（像素）。</param>
    /// <param name="normalContentMargins"><c>normal</c> 状态样式盒内容边距。</param>
    /// <param name="patchMargins">可选九宫格贴图补丁边距（如 <c>StyleBoxTexture</c> 的 TextureMargin）。</param>
    /// <param name="stateContentMargins">可选其它状态（如 <c>hover</c>、<c>pressed</c>、<c>disabled</c>）的内容边距映射。</param>
    /// <param name="marginParityTolerancePx">状态间内容边距差异允许容差（像素，默认 <c>0.5f</c>）。</param>
    /// <returns>发现的按钮边框/九宫格异常列表；通过时为空列表。</returns>
    public static IReadOnlyList<UiReadabilityIssue> ValidateButtonChromeFit(
        string nodePath,
        Vector2 buttonSize,
        UiBoxMargins normalContentMargins,
        UiBoxMargins? patchMargins = null,
        IReadOnlyDictionary<string, UiBoxMargins>? stateContentMargins = null,
        float marginParityTolerancePx = 0.5f)
    {
        var safePath = string.IsNullOrWhiteSpace(nodePath) ? "<unknown>" : nodePath;
        var tol = float.IsFinite(marginParityTolerancePx) && marginParityTolerancePx >= 0f ? marginParityTolerancePx : 0.5f;
        var issues = new List<UiReadabilityIssue>();

        CheckMarginCollapse(safePath, "content", buttonSize, normalContentMargins, issues);
        if (patchMargins is { } patches)
        {
            CheckMarginCollapse(safePath, "nine_slice", buttonSize, patches, issues);
        }

        if (stateContentMargins is not null)
        {
            foreach (var pair in stateContentMargins)
            {
                if (string.Equals(pair.Key, "normal", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var other = pair.Value;
                if (MathF.Abs(other.Left - normalContentMargins.Left) > tol ||
                    MathF.Abs(other.Top - normalContentMargins.Top) > tol ||
                    MathF.Abs(other.Right - normalContentMargins.Right) > tol ||
                    MathF.Abs(other.Bottom - normalContentMargins.Bottom) > tol)
                {
                    issues.Add(new UiReadabilityIssue(
                        "warning",
                        "button_chrome_margin_parity",
                        safePath,
                        string.Create(
                            CultureInfo.InvariantCulture,
                            $"Button '{safePath}' style '{pair.Key}' margins ({other.Left:F1},{other.Top:F1},{other.Right:F1},{other.Bottom:F1}) differ from normal ({normalContentMargins.Left:F1},{normalContentMargins.Top:F1},{normalContentMargins.Right:F1},{normalContentMargins.Bottom:F1}).")));
                }
            }
        }

        return issues;
    }

    /// <summary>
    ///     检查开启自动换行的文本控件是否发生宽度坍塌（零宽或单字竖排）或垂直方向内容裁切（纯托管可测试辅助）。
    /// </summary>
    /// <param name="nodePath">控件完整节点路径。</param>
    /// <param name="text">可见纯文本内容。</param>
    /// <param name="actualSize">控件实际渲染尺寸。</param>
    /// <param name="requiredContentHeight">排版所需内容高度（像素）。</param>
    /// <param name="fontSizePx">有效字号（像素）。</param>
    /// <param name="isAutowrapped">是否启用自动换行。</param>
    /// <param name="isScrollable">是否位于可滚动容器或自身启用滚动（启用滚动时豁免垂直裁切告警）。</param>
    /// <param name="minWrappedWidthPx">自动换行控件允许的最小宽度（默认 <c>24f</c>）。</param>
    /// <param name="verticalClipTolerancePx">垂直裁切判定容差（默认 <c>2f</c>）。</param>
    /// <returns>发现的坍塌或垂直裁切问题列表；通过时为空列表。</returns>
    public static IReadOnlyList<UiReadabilityIssue> CheckCollapsedWrappedLabel(
        string nodePath,
        string? text,
        Vector2 actualSize,
        float requiredContentHeight,
        int fontSizePx,
        bool isAutowrapped,
        bool isScrollable = false,
        float minWrappedWidthPx = 24f,
        float verticalClipTolerancePx = 2f)
    {
        var issues = new List<UiReadabilityIssue>();
        if (!isAutowrapped || string.IsNullOrWhiteSpace(text))
        {
            return issues;
        }

        var safePath = string.IsNullOrWhiteSpace(nodePath) ? "<unknown>" : nodePath;
        var trimmedLength = text.Trim().Length;
        var minWidth = MathF.Max(
            float.IsFinite(minWrappedWidthPx) && minWrappedWidthPx > 0f ? minWrappedWidthPx : 24f,
            fontSizePx > 0 ? fontSizePx * 1.5f : 16f);

        if (actualSize.X <= 1f || (trimmedLength >= 2 && actualSize.X < minWidth))
        {
            issues.Add(new UiReadabilityIssue(
                "error",
                "collapsed_wrapped_label",
                safePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Wrapped label '{safePath}' collapsed to width {actualSize.X:F1}px (minimum expected {minWidth:F1}px for text length {trimmedLength}).")));
        }

        var clipTol = float.IsFinite(verticalClipTolerancePx) && verticalClipTolerancePx >= 0f ? verticalClipTolerancePx : 2f;
        if (!isScrollable && float.IsFinite(requiredContentHeight) && requiredContentHeight > actualSize.Y + clipTol)
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "wrapped_label_vertical_clip",
                safePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Wrapped label '{safePath}' required height {requiredContentHeight:F1}px exceeds actual height {actualSize.Y:F1}px.")));
        }

        return issues;
    }

    /// <summary>
    ///     校验浮动气泡/悬浮卡片（Tooltip、右键菜单、检查卡）的几何质量，检测重排膨胀、过高留白占比与视口越界（纯托管可测试辅助）。
    /// </summary>
    /// <param name="nodePath">浮层完整节点路径。</param>
    /// <param name="popoverRect">浮层外框全局矩形。</param>
    /// <param name="contentRects">浮层内部可见内容控件全局矩形集合。</param>
    /// <param name="viewportRect">当前视口可见矩形。</param>
    /// <param name="options">可选几何校验阈值配置。</param>
    /// <returns>包含留白占比、长宽比与全部异常条目的结构化结果。</returns>
    public static FloatingPopoverGeometryResult ValidateFloatingPopoverGeometry(
        string nodePath,
        Rect2 popoverRect,
        IReadOnlyList<Rect2> contentRects,
        Rect2 viewportRect,
        FloatingPopoverGeometryOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(contentRects);
        var safePath = string.IsNullOrWhiteSpace(nodePath) ? "<unknown>" : nodePath;
        var opt = options ?? new FloatingPopoverGeometryOptions();
        var issues = new List<UiReadabilityIssue>();

        if (popoverRect.Size.X <= 1f || popoverRect.Size.Y <= 1f)
        {
            issues.Add(new UiReadabilityIssue(
                "error",
                "popover_collapsed",
                safePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Floating popover '{safePath}' has degenerate size ({popoverRect.Size.X:F1}x{popoverRect.Size.Y:F1}).")));
            return new FloatingPopoverGeometryResult(IsValid: false, BlankRatio: 1f, AspectRatio: 0f, issues);
        }

        var aspectRatio = MathF.Max(popoverRect.Size.X, popoverRect.Size.Y) /
                          MathF.Min(popoverRect.Size.X, popoverRect.Size.Y);
        var blankRatio = ComputeBlankRatio(popoverRect, contentRects);

        CheckPopoverViewportAndBloat(safePath, popoverRect, viewportRect, aspectRatio, opt, issues);
        if (blankRatio > opt.MaxBlankRatio)
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "popover_excessive_blank_ratio",
                safePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Floating popover '{safePath}' blank ratio {blankRatio * 100f:F1}% exceeds maximum {opt.MaxBlankRatio * 100f:F1}%.")));
        }

        return new FloatingPopoverGeometryResult(
            IsValid: issues.Count == 0,
            BlankRatio: MathF.Round(blankRatio, 4, MidpointRounding.ToEven),
            AspectRatio: MathF.Round(aspectRatio, 3, MidpointRounding.ToEven),
            Issues: issues);
    }

    private static void CheckScaledBorderSide(
        string nodePath,
        string sideName,
        float borderWidth,
        float scale,
        float tolerancePx,
        List<UiReadabilityIssue> issues)
    {
        if (borderWidth <= 0f)
        {
            return;
        }

        var scaled = borderWidth * scale;
        if (scaled < 1f - tolerancePx)
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "subpixel_border_hairline",
                nodePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Control '{nodePath}' {sideName} border scales to {scaled:F2}px (< 1px) and may disappear on rasterization.")));
            return;
        }

        if (IsFractional(scaled, tolerancePx))
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "subpixel_border_width",
                nodePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Control '{nodePath}' {sideName} border scales to fractional width {scaled:F2}px.")));
        }
    }

    private static void CheckMarginCollapse(
        string nodePath,
        string marginKind,
        Vector2 buttonSize,
        UiBoxMargins margins,
        List<UiReadabilityIssue> issues)
    {
        if (margins.HorizontalTotal >= buttonSize.X || margins.VerticalTotal >= buttonSize.Y)
        {
            issues.Add(new UiReadabilityIssue(
                "error",
                "button_chrome_collapse",
                nodePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Button '{nodePath}' {marginKind} margins ({margins.HorizontalTotal:F1}x{margins.VerticalTotal:F1}) meet or exceed button size ({buttonSize.X:F1}x{buttonSize.Y:F1}).")));
        }
    }

    private static void CheckPopoverViewportAndBloat(
        string nodePath,
        Rect2 popoverRect,
        Rect2 viewportRect,
        float aspectRatio,
        FloatingPopoverGeometryOptions opt,
        List<UiReadabilityIssue> issues)
    {
        if (viewportRect.Size.X > 0f && viewportRect.Size.Y > 0f)
        {
            if (IsOutsideViewport(popoverRect, viewportRect, opt.ViewportClipTolerancePx))
            {
                issues.Add(new UiReadabilityIssue(
                    "error",
                    "popover_viewport_clip",
                    nodePath,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"Floating popover '{nodePath}' extends outside viewport ({viewportRect.Size.X:F0}x{viewportRect.Size.Y:F0}).")));
            }

            if (popoverRect.Size.X > viewportRect.Size.X * opt.MaxViewportWidthRatio ||
                popoverRect.Size.Y > viewportRect.Size.Y * opt.MaxViewportHeightRatio)
            {
                issues.Add(new UiReadabilityIssue(
                    "warning",
                    "popover_reflow_bloat",
                    nodePath,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"Floating popover '{nodePath}' size ({popoverRect.Size.X:F0}x{popoverRect.Size.Y:F0}) exceeds viewport budget ({opt.MaxViewportWidthRatio * 100f:F0}%x{opt.MaxViewportHeightRatio * 100f:F0}%).")));
            }
        }

        if (opt.MaxAspectRatio > 1f && aspectRatio > opt.MaxAspectRatio)
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "popover_reflow_bloat",
                nodePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Floating popover '{nodePath}' aspect ratio {aspectRatio:F2} exceeds maximum {opt.MaxAspectRatio:F2}.")));
        }

        if (opt.BaselineHeightPx is { } baseline && baseline > 0f &&
            popoverRect.Size.Y > baseline * opt.MaxReflowHeightRatio)
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "popover_reflow_bloat",
                nodePath,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Floating popover '{nodePath}' height {popoverRect.Size.Y:F1}px bloated beyond {opt.MaxReflowHeightRatio:F2}x baseline ({baseline:F1}px).")));
        }
    }

    private static float ComputeBlankRatio(Rect2 popoverRect, IReadOnlyList<Rect2> contentRects)
    {
        if (contentRects.Count == 0)
        {
            return 1f;
        }

        var covered = 0;
        var total = PopoverSampleGridAxis * PopoverSampleGridAxis;
        for (var gy = 0; gy < PopoverSampleGridAxis; gy++)
        {
            var py = popoverRect.Position.Y + (((gy + 0.5f) / PopoverSampleGridAxis) * popoverRect.Size.Y);
            for (var gx = 0; gx < PopoverSampleGridAxis; gx++)
            {
                var px = popoverRect.Position.X + (((gx + 0.5f) / PopoverSampleGridAxis) * popoverRect.Size.X);
                var point = new Vector2(px, py);
                for (var c = 0; c < contentRects.Count; c++)
                {
                    if (contentRects[c].HasPoint(point))
                    {
                        covered++;
                        break;
                    }
                }
            }
        }

        return Math.Clamp(1f - ((float)covered / total), 0f, 1f);
    }

    /// <summary>
    ///     基于实测渲染行高（优先 <c>Label.GetLineHeight()</c>，次选 <c>Font.GetHeight(fontSize)</c>，最后回退字号）与有效行间距，
    ///     计算多行文本控件的真实基线行高（纯托管可测试辅助）。
    /// </summary>
    /// <param name="effectiveFontSizePx">有效字号（优先取 <c>LabelSettings.FontSize</c>，其次取主题 <c>font_size</c>）。</param>
    /// <param name="measuredLineHeightPx">控件实测单行像素高度（如 <c>Label.GetLineHeight()</c>）。</param>
    /// <param name="fontHeightPx">字体固有总高度（ascent + descent，如 <c>Font.GetHeight(fontSize)</c>）。</param>
    /// <param name="lineSpacingPx">额外行间距像素值（可为负数，来自 <c>LabelSettings.LineSpacing</c> 或主题 <c>line_spacing</c>）。</param>
    /// <returns>真实渲染行高（像素）；无法解析有效基准高度时返回 <c>0f</c>。</returns>
    public static float ComputeEffectiveLineHeight(
        int effectiveFontSizePx,
        float measuredLineHeightPx,
        float fontHeightPx,
        float lineSpacingPx)
    {
        var baseHeight = float.IsFinite(measuredLineHeightPx) && measuredLineHeightPx > 0f
            ? measuredLineHeightPx
            : (float.IsFinite(fontHeightPx) && fontHeightPx > 0f
                ? fontHeightPx
                : (effectiveFontSizePx > 0 ? effectiveFontSizePx : 0f));
        if (baseHeight <= 0f)
        {
            return 0f;
        }

        var spacing = float.IsFinite(lineSpacingPx) ? lineSpacingPx : 0f;
        return MathF.Max(0f, baseHeight + spacing);
    }

    /// <summary>
    ///     检查多行文本控件的有效行高与字号比值是否低于可读性下限（纯托管可测试辅助）。
    /// </summary>
    /// <param name="nodePath">文本控件完整节点路径。</param>
    /// <param name="fontSizePx">有效字号（像素）。</param>
    /// <param name="lineHeightPx">有效渲染行高（通常为控件实测行高 <c>Label.GetLineHeight()</c> 或字体高度与有效行间距之和，像素）。</param>
    /// <param name="minLineHeightRatio">可选最小行高/字号比下限（如 <c>1.15f</c>）。</param>
    /// <returns>发现行距过紧时返回告警条目；否则返回 <see langword="null" />。</returns>
    public static UiReadabilityIssue? CheckLineHeightRatio(
        string nodePath,
        int fontSizePx,
        float lineHeightPx,
        float? minLineHeightRatio)
    {
        if (minLineHeightRatio is not { } minRatio ||
            !float.IsFinite(minRatio) ||
            minRatio <= 0f ||
            fontSizePx <= 0 ||
            !float.IsFinite(lineHeightPx))
        {
            return null;
        }

        var actualRatio = lineHeightPx / fontSizePx;
        if (actualRatio + 0.001f >= minRatio)
        {
            return null;
        }

        var safePath = string.IsNullOrWhiteSpace(nodePath) ? "<unknown>" : nodePath;
        return new UiReadabilityIssue(
            "warning",
            "line_height_too_tight",
            safePath,
            string.Create(
                CultureInfo.InvariantCulture,
                $"Label '{safePath}' line-height ratio {actualRatio:F2}x ({lineHeightPx:F1}px / {fontSizePx}px) is below minimum {minRatio:F2}x."));
    }

    private static bool IsFractional(float value, float tolerancePx)
    {
        if (!float.IsFinite(value))
        {
            return true;
        }

        return MathF.Abs(value - MathF.Round(value, MidpointRounding.ToEven)) > tolerancePx;
    }
}
