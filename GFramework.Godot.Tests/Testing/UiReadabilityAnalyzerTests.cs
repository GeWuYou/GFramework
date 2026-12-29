// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.RegularExpressions;
using GFramework.Godot.Input;
using GFramework.Godot.Acceptance;
using GFramework.Godot.UI;
using Godot;

namespace GFramework.Godot.Tests.Testing;

/// <summary>
///     验证 <see cref="UiReadabilityAnalyzer" />、<see cref="GodotKeyFormatting" /> 与 <see cref="GodotFpsOverlay.FormatFps" />
///     的纯托管计算与边界语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed partial class UiReadabilityAnalyzerTests
{
    /// <summary>验证控件重叠比例与视口裁切边界判定。</summary>
    [Test]
    public void OverlapAndViewportClip_Should_DetectViolationsAccurately()
    {
        var a = new Rect2(0, 0, 100, 100);
        var b = new Rect2(50, 0, 100, 100);
        var disjoint = new Rect2(200, 0, 100, 100);
        var viewport = new Rect2(0, 0, 1280, 720);

        Assert.Multiple(() =>
        {
            Assert.That(UiReadabilityAnalyzer.ComputeOverlapRatio(a, b), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(UiReadabilityAnalyzer.ComputeOverlapRatio(a, disjoint), Is.Zero);
            Assert.That(UiReadabilityAnalyzer.IsOutsideViewport(a, viewport, tolerancePx: 2f), Is.False);
            Assert.That(UiReadabilityAnalyzer.IsOutsideViewport(new Rect2(1200, 0, 100, 50), viewport, tolerancePx: 2f), Is.True);
            Assert.That(UiReadabilityAnalyzer.IsOutsideViewport(new Rect2(-1, 0, 50, 50), viewport, tolerancePx: 2f), Is.False);
        });
    }

    /// <summary>验证 WCAG 2.1 相对亮度与黑白极端对比度。</summary>
    [Test]
    public void WcagContrast_Should_MatchStandardBlackWhiteAndIdenticalRatios()
    {
        var blackLum = UiReadabilityAnalyzer.ComputeRelativeLuminance(Colors.Black);
        var whiteLum = UiReadabilityAnalyzer.ComputeRelativeLuminance(Colors.White);
        Assert.Multiple(() =>
        {
            Assert.That(blackLum, Is.EqualTo(0.0).Within(0.0001));
            Assert.That(whiteLum, Is.EqualTo(1.0).Within(0.0001));
            Assert.That(UiReadabilityAnalyzer.ComputeContrastRatio(whiteLum, blackLum), Is.EqualTo(21.0).Within(0.01));
            Assert.That(UiReadabilityAnalyzer.ComputeContrastRatio(whiteLum, whiteLum), Is.EqualTo(1.0).Within(0.001));
        });
    }

    /// <summary>验证空屏方差检测、未本地化键名匹配与 HUD 占屏并集估算。</summary>
    [Test]
    public void BlanknessTokensAndHudCoverage_Should_ReportExpectedMetrics()
    {
        var flatBlack = new Color[] { Colors.Black, Colors.Black, Colors.Black, Colors.Black };
        var varied = new Color[] { Colors.Black, Colors.White, Colors.Red, Colors.CornflowerBlue };

        var (IsNonBlank, LumaStdDev, NonBlackRatio, DistinctColors) = UiReadabilityAnalyzer.AnalyzePixelBlankness(flatBlack);
        var variedStats = UiReadabilityAnalyzer.AnalyzePixelBlankness(varied);
        var forbidden = new[] { "TODO", "{{" };
        var regexes = new[] { Regexes };

        var viewport = new Rect2(0, 0, 1000, 1000);
        // 两个完全重合的半屏区域并集占比应保持 50%，不能翻倍为 100%。
        var hudRects = new[] { new Rect2(0, 0, 500, 1000), new Rect2(0, 0, 500, 1000) };
        var coverage = UiReadabilityAnalyzer.ComputeHudCoveragePercent(hudRects, viewport);

        Assert.Multiple(() =>
        {
            Assert.That(IsNonBlank, Is.False);
            Assert.That(variedStats.IsNonBlank, Is.True);
            Assert.That(variedStats.DistinctColors, Is.EqualTo(4));
            Assert.That(UiReadabilityAnalyzer.FindForbiddenTextToken("Prefix l10n.menu.play", regexes, forbidden), Is.EqualTo("l10n.menu.play"));
            Assert.That(UiReadabilityAnalyzer.FindForbiddenTextToken("Work in TODO progress", regexes, forbidden), Is.EqualTo("TODO"));
            Assert.That(UiReadabilityAnalyzer.FindForbiddenTextToken("开始游戏", regexes, forbidden), Is.Null);
            Assert.That(coverage, Is.EqualTo(50.0).Within(1.0));
        });
    }

    /// <summary>验证按键帽标签格式化、修饰键/系统键判断及 FPS 格式化辅助。</summary>
    [Test]
    public void KeyFormattingAndFpsFormatting_Should_ProduceExpectedOutputs()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotKeyFormatting.FormatKey(Key.None, "Unbound", static _ => string.Empty), Is.EqualTo("Unbound"));
            Assert.That(GodotKeyFormatting.FormatKey(Key.Escape, "", static _ => string.Empty), Is.EqualTo("Esc"));
            Assert.That(GodotKeyFormatting.FormatKey(Key.Up, "", static _ => string.Empty), Is.EqualTo("↑"));
            Assert.That(GodotKeyFormatting.FormatKey(Key.W, "", static _ => string.Empty), Is.EqualTo("W"));
            Assert.That(GodotKeyFormatting.FormatKey(Key.Key5, "", static _ => string.Empty), Is.EqualTo("5"));
            Assert.That(GodotKeyFormatting.FormatKey(Key.F8, "", static _ => string.Empty), Is.EqualTo("F8"));
            Assert.That(GodotKeyFormatting.IsModifierKey(Key.Shift), Is.True);
            Assert.That(GodotKeyFormatting.IsModifierKey(Key.W), Is.False);
            Assert.That(GodotKeyFormatting.IsStandardSystemKey(Key.Escape), Is.True);
            Assert.That(GodotKeyFormatting.IsStandardSystemKey(Key.Space), Is.False);
            Assert.That(GodotFpsOverlay.FormatFps(59.6), Is.EqualTo("FPS 60"));
            Assert.That(GodotFpsOverlay.FormatFps(double.NaN), Is.EqualTo("FPS 0"));
        });
    }

    [GeneratedRegex(@"\bl10n\.[a-z0-9_.]+\b", RegexOptions.Compiled, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Regexes
    {
        get;
    }
}
