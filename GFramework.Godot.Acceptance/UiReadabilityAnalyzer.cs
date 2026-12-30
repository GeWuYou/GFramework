// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.RegularExpressions;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     纯托管 UI 可读性几何与像素指标计算内核，与原生场景树解耦，便于单元测试与跨工程复用。
/// </summary>
public static partial class UiReadabilityAnalyzer
{
    private const double NonBlackLumaThreshold = 0.015;
    private const int HudSampleGridAxis = 40;

    /// <summary>
    ///     计算两个矩形的交集面积占较小矩形面积的比例（范围 <c>[0, 1]</c>）。
    /// </summary>
    /// <param name="first">第一个矩形。</param>
    /// <param name="second">第二个矩形。</param>
    /// <returns>重叠比例；任一矩形面积非正或无交集时返回 <c>0</c>。</returns>
    public static float ComputeOverlapRatio(Rect2 first, Rect2 second)
    {
        var areaFirst = first.Size.X * first.Size.Y;
        var areaSecond = second.Size.X * second.Size.Y;
        if (areaFirst <= 0f || areaSecond <= 0f)
        {
            return 0f;
        }

        var intersection = first.Intersection(second);
        var overlapArea = intersection.Size.X * intersection.Size.Y;
        if (overlapArea <= 0f)
        {
            return 0f;
        }

        return overlapArea / MathF.Min(areaFirst, areaSecond);
    }

    /// <summary>
    ///     判断控件矩形是否超出视口可见边界（允许指定像素容差）。
    /// </summary>
    /// <param name="controlRect">控件全局屏幕矩形。</param>
    /// <param name="viewportRect">视口可见矩形。</param>
    /// <param name="tolerancePx">边界容差像素数。</param>
    /// <returns>超出任一边界时返回 <see langword="true" />。</returns>
    public static bool IsOutsideViewport(Rect2 controlRect, Rect2 viewportRect, float tolerancePx = 2f)
    {
        var tol = MathF.Max(0f, tolerancePx);
        return controlRect.Position.X < viewportRect.Position.X - tol ||
               controlRect.Position.Y < viewportRect.Position.Y - tol ||
               controlRect.End.X > viewportRect.End.X + tol ||
               controlRect.End.Y > viewportRect.End.Y + tol;
    }

    /// <summary>
    ///     按 WCAG 2.1 定义将 sRGB 颜色转换为线性相对亮度（范围 <c>[0, 1]</c>）。
    /// </summary>
    /// <param name="color">待计算的 sRGB 颜色。</param>
    /// <returns>相对亮度值。</returns>
    public static double ComputeRelativeLuminance(Color color)
    {
        var r = LinearizeChannel(color.R);
        var g = LinearizeChannel(color.G);
        var b = LinearizeChannel(color.B);
        return (0.2126 * r) + (0.7152 * g) + (0.0722 * b);
    }

    /// <summary>
    ///     按 WCAG 2.1 公式计算两种相对亮度之间的对比度比值（范围 <c>[1, 21]</c>）。
    /// </summary>
    /// <param name="luminanceA">相对亮度 A。</param>
    /// <param name="luminanceB">相对亮度 B。</param>
    /// <returns>对比度比值。</returns>
    public static double ComputeContrastRatio(double luminanceA, double luminanceB)
    {
        var lighter = Math.Max(luminanceA, luminanceB);
        var darker = Math.Min(luminanceA, luminanceB);
        return (lighter + 0.05) / (darker + 0.05);
    }

    /// <summary>
    ///     统计抽样像素的亮度标准差、非黑像素占比与量化色数，用于判定渲染帧是否为空屏或纯黑屏。
    /// </summary>
    /// <param name="sampledPixels">从渲染视口均匀采样的像素集合。</param>
    /// <param name="minLumaStdDev">最低亮度标准差阈值。</param>
    /// <param name="minNonBlackRatio">最低非黑像素比例阈值。</param>
    /// <returns>包含非空判定、亮度标准差、非黑比例与量化色数的元组。</returns>
    public static (bool IsNonBlank, double LumaStdDev, double NonBlackRatio, int DistinctColors) AnalyzePixelBlankness(
        ReadOnlySpan<Color> sampledPixels,
        double minLumaStdDev = 0.008,
        double minNonBlackRatio = 0.01)
    {
        if (sampledPixels.IsEmpty)
        {
            return (false, 0.0, 0.0, 0);
        }

        var sum = 0.0;
        var sumSq = 0.0;
        var nonBlack = 0;
        var quantizedColors = new HashSet<int>();

        for (var i = 0; i < sampledPixels.Length; i++)
        {
            var pixel = sampledPixels[i];
            var luma = (0.2126 * pixel.R) + (0.7152 * pixel.G) + (0.0722 * pixel.B);
            sum += luma;
            sumSq += luma * luma;
            if (luma > NonBlackLumaThreshold)
            {
                nonBlack++;
            }

            var key = ((int)(Math.Clamp(pixel.R, 0f, 1f) * 15f) << 8) |
                      ((int)(Math.Clamp(pixel.G, 0f, 1f) * 15f) << 4) |
                      (int)(Math.Clamp(pixel.B, 0f, 1f) * 15f);
            quantizedColors.Add(key);
        }

        var mean = sum / sampledPixels.Length;
        var variance = Math.Max(0.0, (sumSq / sampledPixels.Length) - (mean * mean));
        var stdDev = Math.Sqrt(variance);
        var nonBlackRatio = (double)nonBlack / sampledPixels.Length;
        var isNonBlank = stdDev >= minLumaStdDev && nonBlackRatio >= minNonBlackRatio;
        return (isNonBlank, stdDev, nonBlackRatio, quantizedColors.Count);
    }

    /// <summary>
    ///     检查可见文本是否命中未本地化键名正则或禁用子串。
    /// </summary>
    /// <param name="text">待检查的文本。</param>
    /// <param name="rawKeyRegexes">已编译的原始键名正则集合。</param>
    /// <param name="forbiddenSubstrings">禁止出现的子串集合。</param>
    /// <returns>命中的首个违规标记；未命中时返回 <see langword="null" />。</returns>
    public static string? FindForbiddenTextToken(
        string? text,
        IReadOnlyList<Regex> rawKeyRegexes,
        IReadOnlyList<string> forbiddenSubstrings)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        for (var i = 0; i < rawKeyRegexes.Count; i++)
        {
            var match = rawKeyRegexes[i].Match(text);
            if (match.Success)
            {
                return match.Value;
            }
        }

        for (var i = 0; i < forbiddenSubstrings.Count; i++)
        {
            var token = forbiddenSubstrings[i];
            if (!string.IsNullOrEmpty(token) && text.Contains(token, StringComparison.Ordinal))
            {
                return token;
            }
        }

        return null;
    }

    /// <summary>
    ///     通过均匀网格并集采样估算一组 HUD 区域占据视口面积的百分比（避免重叠面板重复计数）。
    /// </summary>
    /// <param name="hudRects">可见 HUD 区域矩形列表。</param>
    /// <param name="viewportRect">视口可见矩形。</param>
    /// <returns>HUD 覆盖百分比（<c>0..100</c>）。</returns>
    public static double ComputeHudCoveragePercent(IReadOnlyList<Rect2> hudRects, Rect2 viewportRect)
    {
        if (hudRects.Count == 0 || viewportRect.Size.X <= 0f || viewportRect.Size.Y <= 0f)
        {
            return 0.0;
        }

        var covered = 0;
        var total = HudSampleGridAxis * HudSampleGridAxis;
        for (var gy = 0; gy < HudSampleGridAxis; gy++)
        {
            var py = viewportRect.Position.Y + (((gy + 0.5f) / HudSampleGridAxis) * viewportRect.Size.Y);
            for (var gx = 0; gx < HudSampleGridAxis; gx++)
            {
                var px = viewportRect.Position.X + (((gx + 0.5f) / HudSampleGridAxis) * viewportRect.Size.X);
                var point = new Vector2(px, py);
                for (var r = 0; r < hudRects.Count; r++)
                {
                    if (hudRects[r].HasPoint(point))
                    {
                        covered++;
                        break;
                    }
                }
            }
        }

        return Math.Round((covered * 100.0) / total, 2, MidpointRounding.ToEven);
    }

    /// <summary>判定 HUD 占屏百分比是否超过可选上限阈值。</summary>
    /// <param name="coveragePercent">实际 HUD 占屏百分比。</param>
    /// <param name="maxCoveragePercent">可选阈值上限。</param>
    /// <returns>超过上限时返回 <see langword="true" />。</returns>
    public static bool IsHudCoverageExceeded(double coveragePercent, double? maxCoveragePercent) =>
        maxCoveragePercent is { } limit && double.IsFinite(limit) && limit > 0.0 && coveragePercent > limit;

    /// <summary>判定文本控件有效字号是否低于可选最小可读字号下限。</summary>
    /// <param name="effectiveFontSizePx">实际有效字号（像素）。</param>
    /// <param name="minFontSizePx">可选最小字号下限。</param>
    /// <returns>低于下限时返回 <see langword="true" />。</returns>
    public static bool IsFontSizeTooSmall(int effectiveFontSizePx, int? minFontSizePx) =>
        minFontSizePx is { } min && min > 0 && effectiveFontSizePx > 0 && effectiveFontSizePx < min;

    /// <summary>判定未自动换行的单行文本是否超过可选最大行长上限。</summary>
    /// <param name="text">文本内容。</param>
    /// <param name="maxLineLengthChars">可选最大字符长度。</param>
    /// <returns>任一行超过上限时返回 <see langword="true" />。</returns>
    public static bool IsLineLengthExceeded(string? text, int? maxLineLengthChars)
    {
        if (string.IsNullOrEmpty(text) || maxLineLengthChars is not { } maxLen || maxLen <= 0)
        {
            return false;
        }

        var current = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] is '\r' or '\n')
            {
                current = 0;
                continue;
            }

            current++;
            if (current > maxLen)
            {
                return true;
            }
        }

        return false;
    }

    private static double LinearizeChannel(float channel)
    {
        var c = Math.Clamp((double)channel, 0.0, 1.0);
        return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }
}
