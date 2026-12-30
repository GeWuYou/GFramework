// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     在 Godot 场景树与渲染视口帧缓冲上执行自动化 UI 可读性审计：覆盖空屏、非祖先重叠、视口裁切、
///     文本截断、未本地化键名/禁用词、过小按钮目标、HUD 占屏比与 WCAG 2.1 像素对比度采样。
/// </summary>
/// <remarks>
///     场景树遍历与视口截图读取必须在 Godot 主线程执行；内部正则表达式缓存为线程安全且带上限（128 条）的不可变只读
///     <see cref="Regex" /> 实例集合，超出上限的模式会直接按需编译且不写入缓存，避免长生命周期内存增长。
/// </remarks>
[ExcludeFromCodeCoverage(Justification = "Traverses live Godot SceneTree Controls and Viewport framebuffer Images.")]
public static partial class GodotUiReadabilityProbe
{
    private const int ImageSampleAxis = 32;
    private const int MaxCachedRegexCount = 128;
    private static readonly ConcurrentDictionary<string, Regex> _regexCache = new(StringComparer.Ordinal);

    /// <summary>
    ///     对指定节点子树与当前视口图像执行完整可读性检查并返回结构化条目。
    /// </summary>
    /// <param name="auditRoot">待遍历的根节点（通常为宿主根或当前场景根）。</param>
    /// <param name="viewport">用于获取可见矩形与帧缓冲图像的视口。</param>
    /// <param name="screenId">画面唯一标识。</param>
    /// <param name="imagePath">可选的截图文件路径（用于统计文件体积与文件名）；为 <see langword="null" /> 或空白时表示仅执行内存视口检查且不对应磁盘 PNG。</param>
    /// <param name="options">可选的探针阈值与过滤配置。</param>
    /// <param name="title">可选的人类可读画面标题。</param>
    /// <param name="capturedImage">可选的已捕获视口图像；为空时从 <paramref name="viewport" /> 读取。</param>
    /// <param name="metadata">可选的领域附加键值对元数据。</param>
    /// <returns>包含所有检测指标与问题列表的审计条目。</returns>
    public static UiAuditScreenEntry InspectScreen(
        Node auditRoot,
        Viewport viewport,
        string screenId,
        string? imagePath,
        UiReadabilityOptions? options = null,
        string? title = null,
        Image? capturedImage = null,
        IReadOnlyDictionary<string, string>? metadata = null)
    {
        ArgumentNullException.ThrowIfNull(auditRoot);
        ArgumentNullException.ThrowIfNull(viewport);
        ArgumentException.ThrowIfNullOrWhiteSpace(screenId);

        var effectiveOptions = options ?? new UiReadabilityOptions();
        var visibleRect = viewport.GetVisibleRect();
        var ownsImage = capturedImage is null;
        var image = capturedImage ?? viewport.GetTexture().GetImage();
        try
        {
            return InspectCore(auditRoot, visibleRect, image, screenId, imagePath, title ?? screenId, effectiveOptions, metadata);
        }
        finally
        {
            if (ownsImage)
            {
                image.Dispose();
            }
        }
    }

    /// <summary>
    ///     将多画面审计结果序列化并写入目标目录下的 <c>audit_manifest.json</c>。
    /// </summary>
    /// <param name="outputDirectory">输出目录。</param>
    /// <param name="resolution">
    ///     渲染视口帧缓冲的像素尺寸（通常为 <c>viewport.GetTexture().GetImage().GetSize()</c>；
    ///     当 <see cref="Window.ContentScaleFactor" /> 为 <c>1</c> 时与逻辑视口尺寸一致）。
    ///     该值写入清单的 <c>Resolution</c>、<c>ViewportWidth</c> 与 <c>ViewportHeight</c> 字段。
    /// </param>
    /// <param name="screens">各画面审计结果列表。</param>
    /// <returns>落盘后的 <c>audit_manifest.json</c> 完整路径。</returns>
    /// <remarks>
    ///     <see cref="InspectScreen" /> 使用 <see cref="Viewport.GetVisibleRect" /> 的逻辑坐标检测控件重叠与越界，
    ///     并在采样帧缓冲像素对比度时自动按 <c>imageWidth / visibleRect.Size.X</c> 与 <c>imageHeight / visibleRect.Size.Y</c>
    ///     将逻辑矩形映射至帧缓冲像素坐标。
    /// </remarks>
    public static string WriteManifest(
        string outputDirectory,
        Vector2I resolution,
        IReadOnlyList<UiAuditScreenEntry> screens)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
        ArgumentNullException.ThrowIfNull(screens);

        Directory.CreateDirectory(outputDirectory);
        var totalErrors = 0;
        var totalWarnings = 0;
        var allNonBlankAndSaved = true;
        foreach (var screen in screens)
        {
            if (!screen.IsNonBlank || screen.FileSizeBytes <= 0)
            {
                allNonBlankAndSaved = false;
            }

            foreach (var issue in screen.Issues)
            {
                if (string.Equals(issue.Severity, "error", StringComparison.OrdinalIgnoreCase))
                {
                    totalErrors++;
                }
                else
                {
                    totalWarnings++;
                }
            }
        }

        var manifest = new UiAuditManifest(
            SchemaVersion: 1,
            Resolution: string.Create(CultureInfo.InvariantCulture, $"{resolution.X}x{resolution.Y}"),
            ViewportWidth: resolution.X,
            ViewportHeight: resolution.Y,
            GeneratedAtUtc: DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            OverallPass: totalErrors == 0 && allNonBlankAndSaved,
            TotalErrors: totalErrors,
            TotalWarnings: totalWarnings,
            Screens: screens);

        var manifestPath = Path.Combine(outputDirectory, "audit_manifest.json");
        var json = JsonSerializer.Serialize(manifest, UiAuditJsonContext.Default.UiAuditManifest);
        File.WriteAllText(manifestPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return manifestPath;
    }

    private static UiAuditScreenEntry InspectCore(
        Node auditRoot,
        Rect2 visibleRect,
        Image image,
        string screenId,
        string? imagePath,
        string title,
        UiReadabilityOptions options,
        IReadOnlyDictionary<string, string>? metadata)
    {
        var (fileName, fileSize) = ResolveImageFileMetadata(imagePath);
        var issues = new List<UiReadabilityIssue>();

        var sampledPixels = SampleGridPixels(image);
        var (isNonBlank, lumaStdDev, nonBlackRatio, distinctColors) = UiReadabilityAnalyzer.AnalyzePixelBlankness(
            sampledPixels, options.MinBlankLumaStdDev, options.MinNonBlackRatio);
        if (!isNonBlank)
        {
            issues.Add(new UiReadabilityIssue(
                "error",
                "blank_frame",
                "Viewport",
                string.Create(CultureInfo.InvariantCulture,
                    $"Frame appears blank or flat (lumaStdDev={lumaStdDev:F4}, nonBlack={nonBlackRatio:F3}, colors={distinctColors}).")));
        }

        var scopeRoot = ResolveActiveModalScope(auditRoot, options.ModalScopeNames);
        var ignored = BuildNameSet(options.IgnoredControlNames);
        var ignoredSubtrees = BuildNameSet(options.IgnoredSubtreeNames);
        var controls = CollectVisibleControls(scopeRoot, visibleRect, options.SkipScrollClippedControls);
        var labels = controls.OfType<Label>().ToList();
        var richTextLabels = controls.OfType<RichTextLabel>().ToList();
        var buttons = controls.OfType<BaseButton>().ToList();

        var overlaps = CheckOverlaps(controls, ignored, ignoredSubtrees, options, issues);
        var clips = CheckViewportClips(controls, ignored, ignoredSubtrees, visibleRect, options.ViewportClipTolerancePx, issues);
        var truncations = CheckLabelTruncations(labels, options.TruncationTolerancePx, issues);
        var unlocalized = CheckUnlocalizedAndForbiddenText(controls, options, issues);
        var smallButtons = CheckSmallButtons(buttons, options.MinButtonWidth, options.MinButtonHeight, issues);
        var contrast = EvaluateLabelContrast(labels, image, visibleRect, options, issues);
        var hudCoverage = ComputeHudCoverage(scopeRoot, visibleRect, options.HudRegionNames);
        EvaluateOptInReadabilityAssertions(labels, richTextLabels, buttons, hudCoverage, options, issues);
        EvaluateOptInV2Assertions(controls, labels, richTextLabels, buttons, visibleRect, image, options, issues);

        return new UiAuditScreenEntry(
            ScreenId: screenId,
            FileName: fileName,
            Title: title,
            Width: image.GetWidth(),
            Height: image.GetHeight(),
            FileSizeBytes: fileSize,
            IsNonBlank: isNonBlank,
            LumaStdDev: Math.Round(lumaStdDev, 4, MidpointRounding.ToEven),
            NonBlackRatio: Math.Round(nonBlackRatio, 4, MidpointRounding.ToEven),
            DistinctSampledColors: distinctColors,
            HudCoveragePercent: hudCoverage,
            VisibleControls: controls.Count,
            VisibleLabels: labels.Count,
            VisibleButtons: buttons.Count,
            OverlapCount: overlaps,
            ViewportClipCount: clips,
            LabelTruncationCount: truncations,
            UnlocalizedKeyCount: unlocalized,
            SmallButtonCount: smallButtons,
            Contrast: contrast,
            Issues: Array.AsReadOnly(issues.ToArray()),
            Metadata: metadata);
    }

    private static (string FileName, long FileSizeBytes) ResolveImageFileMetadata(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
        {
            return (string.Empty, 0L);
        }

        var fileInfo = new FileInfo(imagePath);
        return (Path.GetFileName(imagePath), fileInfo.Exists ? fileInfo.Length : 0L);
    }

    private static Color[] SampleGridPixels(Image image)
    {
        var width = image.GetWidth();
        var height = image.GetHeight();
        if (width <= 0 || height <= 0)
        {
            return [];
        }

        var samples = new Color[ImageSampleAxis * ImageSampleAxis];
        var idx = 0;
        for (var gy = 0; gy < ImageSampleAxis; gy++)
        {
            var py = Math.Clamp((int)(((gy + 0.5f) / ImageSampleAxis) * height), 0, height - 1);
            for (var gx = 0; gx < ImageSampleAxis; gx++)
            {
                var px = Math.Clamp((int)(((gx + 0.5f) / ImageSampleAxis) * width), 0, width - 1);
                samples[idx++] = image.GetPixel(px, py);
            }
        }

        return samples;
    }

    private static Node ResolveActiveModalScope(Node root, IReadOnlyCollection<string> modalNames)
    {
        if (modalNames.Count == 0)
        {
            return root;
        }

        foreach (var name in modalNames)
        {
            if (root.FindChild(name, recursive: true, owned: false) is Control candidate &&
                candidate.Visible &&
                candidate.IsVisibleInTree() &&
                candidate.Size.X > 4f &&
                candidate.Size.Y > 4f)
            {
                return candidate;
            }
        }

        return root;
    }

    private static List<Control> CollectVisibleControls(Node root, Rect2 visibleRect, bool skipScrollClipped)
    {
        var results = new List<Control>();
        CollectRecursive(root, visibleRect, skipScrollClipped, scrollClipRect: null, results);
        return results;
    }

    private static void CollectRecursive(
        Node node,
        Rect2 visibleRect,
        bool skipScrollClipped,
        Rect2? scrollClipRect,
        List<Control> results)
    {
        var activeClip = scrollClipRect;
        if (node is CanvasLayer { Visible: false })
        {
            return;
        }

        if (node is Control control)
        {
            if (!control.Visible || !control.IsVisibleInTree() || control.Modulate.A <= 0.01f)
            {
                return;
            }

            var rect = control.GetGlobalRect();
            if (skipScrollClipped && activeClip is { } clip && !clip.Intersects(rect))
            {
                return;
            }

            if (rect.Size.X >= 2f && rect.Size.Y >= 2f && ComputeEffectiveModulate(control).A > 0.01f)
            {
                results.Add(control);
            }

            if (control is ScrollContainer)
            {
                activeClip = activeClip is { } existing ? existing.Intersection(rect) : rect;
            }
        }

        var count = node.GetChildCount();
        for (var i = 0; i < count; i++)
        {
            CollectRecursive(node.GetChild(i), visibleRect, skipScrollClipped, activeClip, results);
        }
    }

    private static int CheckOverlaps(
        List<Control> controls,
        HashSet<string> ignoredNames,
        HashSet<string> ignoredSubtrees,
        UiReadabilityOptions options,
        List<UiReadabilityIssue> issues)
    {
        var leafControls = CollectOverlapCandidates(controls, ignoredNames, ignoredSubtrees, options.OverlapCandidateFilter);
        var scopedCandidates = new List<UiOverlapCandidate<Control>>(leafControls.Count);
        for (var i = 0; i < leafControls.Count; i++)
        {
            var control = leafControls[i];
            var scopeKey = options.ScopeOverlapsByCanvasLayer
                ? ResolveCanvasLayerScopeKey(control)
                : "global";
            scopedCandidates.Add(new UiOverlapCandidate<Control>(control, scopeKey, control.GetGlobalRect()));
        }

        var pairs = UiReadabilityAnalyzer.FindOverlappingPairs(
            scopedCandidates,
            options.OverlapThreshold,
            (a, b) => IsAncestorOrDescendant(a, b) || (options.OverlapExemption?.Invoke(a, b) ?? false));
        for (var i = 0; i < pairs.Count; i++)
        {
            var (first, second, ratio) = pairs[i];
            var firstPath = GetControlNodePath(first);
            var secondPath = GetControlNodePath(second);
            issues.Add(new UiReadabilityIssue(
                "error",
                "overlap",
                firstPath,
                string.Create(CultureInfo.InvariantCulture,
                    $"Control '{firstPath}' overlaps '{secondPath}' by {ratio * 100f:F1}%.")));
        }

        return pairs.Count;
    }

    private static List<Control> CollectOverlapCandidates(
        List<Control> controls,
        HashSet<string> ignoredNames,
        HashSet<string> ignoredSubtrees,
        Func<Control, bool>? candidateFilter)
    {
        var candidates = new List<Control>();
        foreach (var control in controls)
        {
            var isCandidate = candidateFilter is not null
                ? candidateFilter(control)
                : control is Label or BaseButton or LineEdit or OptionButton or Slider or SpinBox or RichTextLabel;
            if (isCandidate &&
                !ignoredNames.Contains(control.Name.ToString()) &&
                !IsInsideNamedSubtree(control, ignoredSubtrees))
            {
                candidates.Add(control);
            }
        }

        return candidates;
    }

    private static int CheckViewportClips(
        List<Control> controls,
        HashSet<string> ignoredNames,
        HashSet<string> ignoredSubtrees,
        Rect2 visibleRect,
        float tolerancePx,
        List<UiReadabilityIssue> issues)
    {
        var count = 0;
        foreach (var control in controls)
        {
            if (control is not (Label or BaseButton or LineEdit or OptionButton or RichTextLabel) ||
                ignoredNames.Contains(control.Name.ToString()) ||
                IsInsideNamedSubtree(control, ignoredSubtrees) ||
                HasScrollContainerAncestor(control))
            {
                continue;
            }

            var rect = control.GetGlobalRect();
            if (UiReadabilityAnalyzer.IsOutsideViewport(rect, visibleRect, tolerancePx))
            {
                count++;
                var path = GetControlNodePath(control);
                issues.Add(new UiReadabilityIssue(
                    "error",
                    "viewport_clip",
                    path,
                    string.Create(CultureInfo.InvariantCulture,
                        $"Control '{path}' rect ({rect.Position.X:F0},{rect.Position.Y:F0},{rect.End.X:F0},{rect.End.Y:F0}) exceeds viewport ({visibleRect.Size.X:F0}x{visibleRect.Size.Y:F0}).")));
            }
        }

        return count;
    }

    private static int CheckLabelTruncations(
        List<Label> labels,
        float tolerancePx,
        List<UiReadabilityIssue> issues)
    {
        var count = 0;
        foreach (var label in labels)
        {
            if (string.IsNullOrWhiteSpace(label.Text) ||
                label.ClipText ||
                label.TextOverrunBehavior != TextServer.OverrunBehavior.NoTrimming ||
                HasScrollContainerAncestor(label))
            {
                continue;
            }

            var minSize = label.GetCombinedMinimumSize();
            var actual = label.Size;
            var horizOverflow = label.AutowrapMode == TextServer.AutowrapMode.Off && minSize.X > actual.X + tolerancePx;
            var vertOverflow = minSize.Y > actual.Y + tolerancePx;
            if (horizOverflow || vertOverflow)
            {
                count++;
                var path = GetControlNodePath(label);
                issues.Add(new UiReadabilityIssue(
                    "warning",
                    "truncation",
                    path,
                    string.Create(CultureInfo.InvariantCulture,
                        $"Label '{path}' minSize ({minSize.X:F0}x{minSize.Y:F0}) exceeds actual ({actual.X:F0}x{actual.Y:F0}).")));
            }
        }

        return count;
    }

    private static int CheckUnlocalizedAndForbiddenText(
        List<Control> controls,
        UiReadabilityOptions options,
        List<UiReadabilityIssue> issues)
    {
        var regexes = CompileRegexes(options.RawKeyRegexPatterns);
        if (regexes.Count == 0 && options.ForbiddenSubstrings.Count == 0)
        {
            return 0;
        }

        var count = 0;
        foreach (var control in controls)
        {
            var raw = control switch
            {
                Label label => label.Text,
                Button button => button.Text,
                RichTextLabel rich => rich.GetParsedText(),
                _ => null,
            };
            var text = !string.IsNullOrWhiteSpace(raw) && control.CanAutoTranslate()
                ? control.Atr(raw)
                : raw;

            var token = UiReadabilityAnalyzer.FindForbiddenTextToken(text, regexes, options.ForbiddenSubstrings);
            if (token is not null)
            {
                count++;
                var path = GetControlNodePath(control);
                issues.Add(new UiReadabilityIssue(
                    "error",
                    "unlocalized",
                    path,
                    $"Control '{path}' contains raw/forbidden text token '{token}'."));
            }
        }

        return count;
    }

    private static int CheckSmallButtons(
        List<BaseButton> buttons,
        float minWidth,
        float minHeight,
        List<UiReadabilityIssue> issues)
    {
        var count = 0;
        foreach (var button in buttons)
        {
            if (button.Disabled || button.MouseFilter == Control.MouseFilterEnum.Ignore)
            {
                continue;
            }

            var size = button.GetGlobalRect().Size;
            if (size.X < minWidth || size.Y < minHeight)
            {
                count++;
                var path = GetControlNodePath(button);
                issues.Add(new UiReadabilityIssue(
                    "warning",
                    "small_target",
                    path,
                    string.Create(CultureInfo.InvariantCulture,
                        $"Button '{path}' target size ({size.X:F0}x{size.Y:F0}) is smaller than ({minWidth:F0}x{minHeight:F0}).")));
            }
        }

        return count;
    }

    private static UiContrastSummary EvaluateLabelContrast(
        List<Label> labels,
        Image image,
        Rect2 visibleRect,
        UiReadabilityOptions options,
        List<UiReadabilityIssue> issues)
    {
        var imgWidth = image.GetWidth();
        var imgHeight = image.GetHeight();
        if (imgWidth <= 0 || imgHeight <= 0 || visibleRect.Size.X <= 0f || visibleRect.Size.Y <= 0f)
        {
            return new UiContrastSummary(0, 0.0, 0.0, 0, 0);
        }

        var scaleX = imgWidth / visibleRect.Size.X;
        var scaleY = imgHeight / visibleRect.Size.Y;
        var evaluated = 0;
        var sumContrast = 0.0;
        var minContrast = double.MaxValue;
        var lowCount = 0;
        var criticalCount = 0;

        foreach (var label in labels)
        {
            if (!TrySampleLabelContrast(label, image, scaleX, scaleY, imgWidth, imgHeight, out var ratio))
            {
                continue;
            }

            evaluated++;
            sumContrast += ratio;
            minContrast = Math.Min(minContrast, ratio);
            if (ratio < options.MinWcagContrast)
            {
                lowCount++;
                if (ratio < options.CriticalWcagContrast)
                {
                    criticalCount++;
                }

                var path = GetControlNodePath(label);
                issues.Add(new UiReadabilityIssue(
                    "warning",
                    "contrast",
                    path,
                    string.Create(CultureInfo.InvariantCulture,
                        $"Label '{path}' contrast ratio {ratio:F2}:1 is below {options.MinWcagContrast:F1}:1.")));
            }
        }

        return evaluated == 0
            ? new UiContrastSummary(0, 0.0, 0.0, 0, 0)
            : new UiContrastSummary(evaluated, Math.Round(minContrast, 2, MidpointRounding.ToEven), Math.Round(sumContrast / evaluated, 2, MidpointRounding.ToEven), lowCount, criticalCount);
    }

    private static bool TrySampleLabelContrast(
        Label label,
        Image image,
        float scaleX,
        float scaleY,
        int imgWidth,
        int imgHeight,
        out double ratio)
    {
        ratio = 0.0;
        if (string.IsNullOrWhiteSpace(label.Text))
        {
            return false;
        }

        var rect = label.GetGlobalRect();
        if (rect.Size.X < 6f || rect.Size.Y < 6f)
        {
            return false;
        }

        var effectiveFg = label.GetThemeColor("font_color") * ComputeEffectiveModulate(label);
        var bgColor = SampleBorderBackgroundColor(image, rect, scaleX, scaleY, imgWidth, imgHeight);
        var alpha = Math.Clamp(effectiveFg.A, 0f, 1f);
        var blendedFg = new Color(
            (effectiveFg.R * alpha) + (bgColor.R * (1f - alpha)),
            (effectiveFg.G * alpha) + (bgColor.G * (1f - alpha)),
            (effectiveFg.B * alpha) + (bgColor.B * (1f - alpha)),
            1f);
        var fgLum = UiReadabilityAnalyzer.ComputeRelativeLuminance(blendedFg);
        var bgLum = UiReadabilityAnalyzer.ComputeRelativeLuminance(bgColor);
        ratio = UiReadabilityAnalyzer.ComputeContrastRatio(fgLum, bgLum);
        return true;
    }

    private static Color ComputeEffectiveModulate(Control control)
    {
        var effective = control.SelfModulate;
        for (Node? current = control; current is not null; current = current.GetParent())
        {
            if (current is CanvasItem item)
            {
                effective *= item.Modulate;
            }
        }

        return effective;
    }

    private static Color SampleBorderBackgroundColor(
        Image image,
        Rect2 rect,
        float scaleX,
        float scaleY,
        int imgWidth,
        int imgHeight)
    {
        var x0 = Math.Clamp((int)(rect.Position.X * scaleX), 0, imgWidth - 1);
        var x1 = Math.Clamp((int)((rect.End.X - 1f) * scaleX), 0, imgWidth - 1);
        var xm = Math.Clamp((int)((rect.Position.X + (rect.Size.X * 0.5f)) * scaleX), 0, imgWidth - 1);
        var y0 = Math.Clamp((int)(rect.Position.Y * scaleY), 0, imgHeight - 1);
        var y1 = Math.Clamp((int)((rect.End.Y - 1f) * scaleY), 0, imgHeight - 1);

        var samples = new[]
        {
            image.GetPixel(x0, y0),
            image.GetPixel(xm, y0),
            image.GetPixel(x1, y0),
            image.GetPixel(x0, y1),
            image.GetPixel(xm, y1),
            image.GetPixel(x1, y1),
        };

        Array.Sort(samples, static (a, b) =>
            UiReadabilityAnalyzer.ComputeRelativeLuminance(a)
                .CompareTo(UiReadabilityAnalyzer.ComputeRelativeLuminance(b)));
        return samples[samples.Length / 2];
    }

    private static double ComputeHudCoverage(Node scopeRoot, Rect2 visibleRect, IReadOnlyCollection<string> hudRegionNames)
    {
        if (hudRegionNames.Count == 0)
        {
            return 0.0;
        }

        var rects = new List<Rect2>();
        foreach (var name in hudRegionNames)
        {
            if (scopeRoot.FindChild(name, recursive: true, owned: false) is Control control &&
                control.Visible &&
                control.IsVisibleInTree())
            {
                var rect = control.GetGlobalRect();
                if (rect.Size.X > 1f && rect.Size.Y > 1f)
                {
                    rects.Add(rect);
                }
            }
        }

        return UiReadabilityAnalyzer.ComputeHudCoveragePercent(rects, visibleRect);
    }

    private static void EvaluateOptInReadabilityAssertions(
        List<Label> labels,
        List<RichTextLabel> richTextLabels,
        List<BaseButton> buttons,
        double hudCoverage,
        UiReadabilityOptions options,
        List<UiReadabilityIssue> issues)
    {
        if (UiReadabilityAnalyzer.IsHudCoverageExceeded(hudCoverage, options.MaxHudCoveragePercent))
        {
            issues.Add(new UiReadabilityIssue(
                "error",
                "hud_coverage_exceeded",
                "HUD",
                string.Create(CultureInfo.InvariantCulture,
                    $"HUD coverage {hudCoverage:F2}% exceeds maximum allowed {options.MaxHudCoveragePercent:F2}%.")));
        }

        EvaluateLabelOptInAssertions(labels, options, issues);
        EvaluateRichTextOptInAssertions(richTextLabels, options, issues);
        EvaluateButtonOptInAssertions(buttons, options, issues);
    }

    private static void EvaluateRichTextOptInAssertions(
        List<RichTextLabel> richTextLabels,
        UiReadabilityOptions options,
        List<UiReadabilityIssue> issues)
    {
        for (var i = 0; i < richTextLabels.Count; i++)
        {
            var rtl = richTextLabels[i];
            var parsed = rtl.GetParsedText();
            if (string.IsNullOrWhiteSpace(parsed))
            {
                continue;
            }

            if (options.MinFontSizePx is not null)
            {
                var minObserved = ResolveApplicableRichTextMinFontSize(rtl);
                if (minObserved < int.MaxValue && UiReadabilityAnalyzer.IsFontSizeTooSmall(minObserved, options.MinFontSizePx))
                {
                    var path = GetControlNodePath(rtl);
                    issues.Add(new UiReadabilityIssue(
                        "warning",
                        "font_too_small",
                        path,
                        string.Create(CultureInfo.InvariantCulture,
                            $"RichTextLabel '{path}' font size {minObserved}px is below minimum {options.MinFontSizePx}px.")));
                }
            }

            if (rtl.AutowrapMode == TextServer.AutowrapMode.Off &&
                UiReadabilityAnalyzer.IsLineLengthExceeded(parsed, options.MaxTextLineLengthChars))
            {
                var path = GetControlNodePath(rtl);
                issues.Add(new UiReadabilityIssue(
                    "warning",
                    "line_too_long",
                    path,
                    string.Create(CultureInfo.InvariantCulture,
                        $"RichTextLabel '{path}' unwrapped line exceeds {options.MaxTextLineLengthChars} characters.")));
            }
        }
    }

    private static int ResolveApplicableRichTextMinFontSize(RichTextLabel rtl)
    {
        var minObserved = int.MaxValue;
        var normal = rtl.GetThemeFontSize("normal_font_size");
        if (normal > 0)
        {
            minObserved = normal;
        }

        if (!rtl.BbcodeEnabled || string.IsNullOrEmpty(rtl.Text))
        {
            return minObserved;
        }

        var raw = rtl.Text;
        var hasBold = raw.Contains("[b]", StringComparison.OrdinalIgnoreCase);
        var hasItalic = raw.Contains("[i]", StringComparison.OrdinalIgnoreCase);
        if (hasBold)
        {
            var size = rtl.GetThemeFontSize("bold_font_size");
            if (size > 0 && size < minObserved)
            {
                minObserved = size;
            }
        }

        if (hasItalic)
        {
            var size = rtl.GetThemeFontSize("italics_font_size");
            if (size > 0 && size < minObserved)
            {
                minObserved = size;
            }
        }

        if (hasBold && hasItalic)
        {
            var size = rtl.GetThemeFontSize("bold_italics_font_size");
            if (size > 0 && size < minObserved)
            {
                minObserved = size;
            }
        }

        if (raw.Contains("[code]", StringComparison.OrdinalIgnoreCase))
        {
            var size = rtl.GetThemeFontSize("mono_font_size");
            if (size > 0 && size < minObserved)
            {
                minObserved = size;
            }
        }

        return minObserved;
    }

    private static void EvaluateLabelOptInAssertions(
        List<Label> labels,
        UiReadabilityOptions options,
        List<UiReadabilityIssue> issues)
    {
        for (var i = 0; i < labels.Count; i++)
        {
            var label = labels[i];
            if (string.IsNullOrWhiteSpace(label.Text))
            {
                continue;
            }

            if (options.MinFontSizePx is not null)
            {
                var fontSize = label.GetThemeFontSize("font_size");
                if (UiReadabilityAnalyzer.IsFontSizeTooSmall(fontSize, options.MinFontSizePx))
                {
                    var path = GetControlNodePath(label);
                    issues.Add(new UiReadabilityIssue(
                        "warning",
                        "font_too_small",
                        path,
                        string.Create(CultureInfo.InvariantCulture,
                            $"Label '{path}' font size {fontSize}px is below minimum {options.MinFontSizePx}px.")));
                }
            }

            if (label.AutowrapMode == TextServer.AutowrapMode.Off &&
                UiReadabilityAnalyzer.IsLineLengthExceeded(label.Text, options.MaxTextLineLengthChars))
            {
                var path = GetControlNodePath(label);
                issues.Add(new UiReadabilityIssue(
                    "warning",
                    "line_too_long",
                    path,
                    string.Create(CultureInfo.InvariantCulture,
                        $"Label '{path}' unwrapped line exceeds {options.MaxTextLineLengthChars} characters.")));
            }
        }
    }

    private static void EvaluateButtonOptInAssertions(
        List<BaseButton> buttons,
        UiReadabilityOptions options,
        List<UiReadabilityIssue> issues)
    {
        for (var i = 0; i < buttons.Count; i++)
        {
            var button = buttons[i];
            if (button.Disabled || button.MouseFilter == Control.MouseFilterEnum.Ignore)
            {
                continue;
            }

            if (options.RequireFocusVisibleOnInteractive && button.FocusMode == Control.FocusModeEnum.None)
            {
                var path = GetControlNodePath(button);
                issues.Add(new UiReadabilityIssue(
                    "warning",
                    "missing_focus_mode",
                    path,
                    $"Interactive button '{path}' has FocusMode.None."));
            }

            if (button is Button stdButton)
            {
                if (options.DisallowEmptyInteractiveLabels &&
                    string.IsNullOrWhiteSpace(stdButton.Text) &&
                    stdButton.Icon is null)
                {
                    var path = GetControlNodePath(stdButton);
                    issues.Add(new UiReadabilityIssue(
                        "warning",
                        "empty_button_label",
                        path,
                        $"Interactive button '{path}' has neither text nor icon."));
                }

                if (options.MinFontSizePx is not null && !string.IsNullOrWhiteSpace(stdButton.Text))
                {
                    var fontSize = stdButton.GetThemeFontSize("font_size");
                    if (UiReadabilityAnalyzer.IsFontSizeTooSmall(fontSize, options.MinFontSizePx))
                    {
                        var path = GetControlNodePath(stdButton);
                        issues.Add(new UiReadabilityIssue(
                            "warning",
                            "font_too_small",
                            path,
                            string.Create(CultureInfo.InvariantCulture,
                                $"Button '{path}' font size {fontSize}px is below minimum {options.MinFontSizePx}px.")));
                    }
                }
            }
        }
    }

    private static List<Regex> CompileRegexes(IReadOnlyList<string> patterns)
    {
        var list = new List<Regex>(patterns.Count);
        for (var i = 0; i < patterns.Count; i++)
        {
            var pattern = patterns[i];
            if (!string.IsNullOrWhiteSpace(pattern))
            {
                list.Add(GetOrCompileRegex(pattern));
            }
        }

        return list;
    }

    private static Regex GetOrCompileRegex(string pattern)
    {
        if (_regexCache.TryGetValue(pattern, out var cached))
        {
            return cached;
        }

        var compiled = new Regex(pattern, RegexOptions.Compiled, TimeSpan.FromSeconds(1));
        if (_regexCache.Count < MaxCachedRegexCount)
        {
            _regexCache.TryAdd(pattern, compiled);
        }

        return compiled;
    }

    private static HashSet<string> BuildNameSet(IReadOnlyCollection<string> names)
    {
        return names.Count == 0 ? [] : new HashSet<string>(names, StringComparer.Ordinal);
    }

    private static bool IsAncestorOrDescendant(Node a, Node b)
    {
        return a.IsAncestorOf(b) || b.IsAncestorOf(a);
    }

    private static bool IsInsideNamedSubtree(Node node, HashSet<string> subtreeNames)
    {
        if (subtreeNames.Count == 0)
        {
            return false;
        }

        for (var current = node; current is not null; current = current.GetParent())
        {
            if (subtreeNames.Contains(current.Name.ToString()))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasScrollContainerAncestor(Node node)
    {
        var parent = node.GetParent();
        while (parent is not null)
        {
            if (parent is ScrollContainer)
            {
                return true;
            }

            parent = parent.GetParent();
        }

        return false;
    }
}
