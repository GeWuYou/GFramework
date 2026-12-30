// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Gameplay.Common.Commands;
using GFramework.Godot.Acceptance;
using GFramework.Godot.Typography;
using Godot;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Testing;

/// <summary>
///     验证 <see cref="GodotDebugConsoleOverlay" />（手柄切换、输入阻断、前缀保留补全与内置 <c>/help</c>/<c>/clear</c>）、
///     <see cref="UiReadabilityAnalyzer" /> v2 断言与 <see cref="UiAuditMatrix" /> 多分辨率×字号缩放矩阵辅助。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotDebugConsoleAndProbeV2Tests
{
    /// <summary>验证调试控制台手柄切换双键组合与单键模式判定。</summary>
    [Test]
    public void DebugConsole_GamepadToggleChord_Should_SupportChordAndSingleButton()
    {
        var heldButtons = new HashSet<JoyButton> { JoyButton.LeftStick };

        Assert.Multiple(() =>
        {
            Assert.That(
                GodotDebugConsoleOverlay.IsGamepadToggleChordTriggered(
                    JoyButton.RightStick,
                    JoyButton.LeftStick,
                    JoyButton.RightStick,
                    heldButtons.Contains),
                Is.True);
            Assert.That(
                GodotDebugConsoleOverlay.IsGamepadToggleChordTriggered(
                    JoyButton.LeftStick,
                    JoyButton.LeftStick,
                    JoyButton.RightStick,
                    heldButtons.Contains),
                Is.False);
            Assert.That(
                GodotDebugConsoleOverlay.IsGamepadToggleChordTriggered(
                    JoyButton.Back,
                    JoyButton.Back,
                    JoyButton.Invalid,
                    static _ => false),
                Is.True);
            Assert.That(
                GodotDebugConsoleOverlay.IsGamepadToggleChordTriggered(
                    JoyButton.A,
                    JoyButton.LeftStick,
                    JoyButton.RightStick,
                    static _ => true),
                Is.False);
            Assert.That(GodotDebugConsoleOverlay.ShouldConsumeOpenMouseButton(pressed: true, isInsideConsolePanel: false), Is.True);
            Assert.That(GodotDebugConsoleOverlay.ShouldConsumeOpenMouseButton(pressed: true, isInsideConsolePanel: true), Is.False);
            Assert.That(GodotDebugConsoleOverlay.ShouldConsumeOpenMouseButton(pressed: false, isInsideConsolePanel: false), Is.False);
        });
    }

    /// <summary>验证 ApplySuggestionText 保留前导斜杠与命令参数前缀，同时不对完整行建议重复拼接。</summary>
    [Test]
    public void DebugConsole_ApplySuggestionText_Should_PreserveCommandPrefixWithoutDuplication()
    {
        var bareCommand = GodotDebugConsoleOverlay.ApplySuggestionText(
            "/he",
            new GodotDebugConsoleSuggestion("help", AppendSpaceOnAccept: true));
        var slashCommand = GodotDebugConsoleOverlay.ApplySuggestionText(
            "/he",
            new GodotDebugConsoleSuggestion("/help", AppendSpaceOnAccept: true));
        var argToken = GodotDebugConsoleOverlay.ApplySuggestionText(
            "/spawn go",
            new GodotDebugConsoleSuggestion("goblin", AppendSpaceOnAccept: true));
        var trailingSpaceArg = GodotDebugConsoleOverlay.ApplySuggestionText(
            "/spawn ",
            new GodotDebugConsoleSuggestion("archer", AppendSpaceOnAccept: false));
        var fullLineRegistrySuggestion = GodotDebugConsoleOverlay.ApplySuggestionText(
            "/spawn go",
            new GodotDebugConsoleSuggestion("/spawn goblin", AppendSpaceOnAccept: true));
        var multiArgToken = GodotDebugConsoleOverlay.ApplySuggestionText(
            "/tp unit_1 we",
            new GodotDebugConsoleSuggestion("west_gate", AppendSpaceOnAccept: false));

        Assert.Multiple(() =>
        {
            Assert.That(bareCommand, Is.EqualTo("/help "));
            Assert.That(slashCommand, Is.EqualTo("/help "));
            Assert.That(argToken, Is.EqualTo("/spawn goblin "));
            Assert.That(trailingSpaceArg, Is.EqualTo("/spawn archer"));
            Assert.That(fullLineRegistrySuggestion, Is.EqualTo("/spawn goblin "));
            Assert.That(multiArgToken, Is.EqualTo("/tp unit_1 west_gate"));
        });
    }

    /// <summary>验证内置 /help 与 /clear 解析、帮助格式化、可见性过滤与默认补全合并。</summary>
    [Test]
    public void DebugConsole_BuiltInHelpAndClear_Should_ParseFormatAndComplete()
    {
        var registry = new SlashCommandRegistry();
        registry.Register(new SlashCommandDefinition(
            "spawn",
            "/spawn <id>",
            "Spawn an entity",
            static _ => SlashCommandResult.Ok("spawned")));
        registry.Register(new SlashCommandDefinition(
            "secret",
            "/secret",
            "Hidden admin command",
            static _ => SlashCommandResult.Ok("hidden"))
        {
            IsHidden = true,
        });

        var parsedClear = GodotDebugConsoleOverlay.TryParseBuiltInCommand("/clear", out var clearCmd, out var clearArg);
        var parsedHelpTopic = GodotDebugConsoleOverlay.TryParseBuiltInCommand("/help spawn", out var helpCmd, out var helpArg);
        var parsedOther = GodotDebugConsoleOverlay.TryParseBuiltInCommand("/spawn orc", out _, out _);

        var allHelp = GodotDebugConsoleOverlay.FormatBuiltInHelpText(registry);
        var topicHelp = GodotDebugConsoleOverlay.FormatBuiltInHelpText(registry, topic: "spawn");
        var unknownTopicHelp = GodotDebugConsoleOverlay.FormatBuiltInHelpText(registry, topic: "missing");
        var suggestions = GodotDebugConsoleOverlay.BuildDefaultSuggestions("/", registry, visibilityFilter: null, includeBuiltIns: true);

        Assert.Multiple(() =>
        {
            Assert.That(parsedClear, Is.True);
            Assert.That(clearCmd, Is.EqualTo("clear"));
            Assert.That(clearArg, Is.Null);
            Assert.That(parsedHelpTopic, Is.True);
            Assert.That(helpCmd, Is.EqualTo("help"));
            Assert.That(helpArg, Is.EqualTo("spawn"));
            Assert.That(parsedOther, Is.False);

            Assert.That(allHelp, Does.Contain("/help"));
            Assert.That(allHelp, Does.Contain("/clear"));
            Assert.That(allHelp, Does.Contain("/spawn <id>"));
            Assert.That(allHelp, Does.Not.Contain("secret"));
            Assert.That(topicHelp, Does.Contain("Spawn an entity"));
            Assert.That(unknownTopicHelp, Does.Contain("Unknown command '/missing'"));
            Assert.That(suggestions.Select(static s => s.InsertText), Is.EquivalentTo((string[])["/clear", "/help", "/spawn"]));
        });
    }

    /// <summary>验证按 CanvasLayer 作用域隔离重叠检测，不同层级的重叠不会产生误报。</summary>
    [Test]
    public void FindOverlappingPairs_Should_ScopeChecksPerCanvasLayer()
    {
        var candidates = new[]
        {
            new UiOverlapCandidate<string>("/Root/HudLayer/HpBar", "CanvasLayer:1:100", new Rect2(10, 10, 100, 40)),
            new UiOverlapCandidate<string>("/Root/HudLayer/MpBar", "CanvasLayer:1:100", new Rect2(30, 10, 100, 40)),
            new UiOverlapCandidate<string>("/Root/ModalLayer/DialogTitle", "CanvasLayer:50:200", new Rect2(10, 10, 100, 40)),
        };

        var pairs = UiReadabilityAnalyzer.FindOverlappingPairs(candidates, overlapThreshold: 0.15f);

        Assert.Multiple(() =>
        {
            Assert.That(pairs, Has.Count.EqualTo(1));
            Assert.That(pairs[0].First, Is.EqualTo("/Root/HudLayer/HpBar"));
            Assert.That(pairs[0].Second, Is.EqualTo("/Root/HudLayer/MpBar"));
        });
    }

    /// <summary>验证亚像素安全边框与按钮九宫格贴合及边距一致性检测。</summary>
    [Test]
    public void ProbeV2Assertions_Should_DetectSubpixelBordersAndChromeCollapse()
    {
        var cleanBorder = UiReadabilityAnalyzer.CheckSubpixelSafeBorder(
            "/Root/Panel",
            new Rect2(10, 20, 200, 100),
            new UiBoxMargins(1, 1, 1, 1),
            contentScaleFactor: 1f);
        var hairlineAndFractional = UiReadabilityAnalyzer.CheckSubpixelSafeBorder(
            "/Root/FractionalPanel",
            new Rect2(10.5f, 20f, 200f, 100f),
            new UiBoxMargins(1f, 0f, 0f, 0f),
            contentScaleFactor: 0.75f);

        var healthyChrome = UiReadabilityAnalyzer.ValidateButtonChromeFit(
            "/Root/OkButton",
            new Vector2(120, 40),
            new UiBoxMargins(12, 8, 12, 8),
            new UiBoxMargins(8, 8, 8, 8),
            new Dictionary<string, UiBoxMargins>(StringComparer.Ordinal)
            {
                ["hover"] = new(12, 8, 12, 8),
                ["pressed"] = new(12, 8, 12, 8),
            });
        var brokenChrome = UiReadabilityAnalyzer.ValidateButtonChromeFit(
            "/Root/BrokenButton",
            new Vector2(20, 16),
            new UiBoxMargins(12, 8, 12, 8),
            new UiBoxMargins(12, 10, 12, 10),
            new Dictionary<string, UiBoxMargins>(StringComparer.Ordinal)
            {
                ["hover"] = new(16, 8, 12, 8),
            });

        Assert.Multiple(() =>
        {
            Assert.That(cleanBorder, Is.Empty);
            Assert.That(hairlineAndFractional.Select(static i => i.Category), Does.Contain("subpixel_border_hairline"));
            Assert.That(hairlineAndFractional.Select(static i => i.Category), Does.Contain("subpixel_border_position"));
            Assert.That(healthyChrome, Is.Empty);
            Assert.That(brokenChrome.Select(static i => i.Category), Does.Contain("button_chrome_collapse"));
            Assert.That(brokenChrome.Select(static i => i.Category), Does.Contain("button_chrome_margin_parity"));
        });
    }

    /// <summary>验证自动换行标签坍塌宽度与非滚动垂直裁切检测。</summary>
    [Test]
    public void ProbeV2Assertions_Should_DetectCollapsedWrappedLabels()
    {
        var healthyWrapped = UiReadabilityAnalyzer.CheckCollapsedWrappedLabel(
            "/Root/BodyLabel",
            "A readable wrapped paragraph.",
            new Vector2(260, 80),
            requiredContentHeight: 60f,
            fontSizePx: 16,
            isAutowrapped: true);
        var collapsedWrapped = UiReadabilityAnalyzer.CheckCollapsedWrappedLabel(
            "/Root/NarrowLabel",
            "Collapsed paragraph text",
            new Vector2(12, 24),
            requiredContentHeight: 96f,
            fontSizePx: 16,
            isAutowrapped: true);
        var scrollableWrapped = UiReadabilityAnalyzer.CheckCollapsedWrappedLabel(
            "/Root/ScrollBody",
            "Long scrollable body text",
            new Vector2(240, 40),
            requiredContentHeight: 160f,
            fontSizePx: 16,
            isAutowrapped: true,
            isScrollable: true);

        Assert.Multiple(() =>
        {
            Assert.That(healthyWrapped, Is.Empty);
            Assert.That(collapsedWrapped.Select(static i => i.Category), Does.Contain("collapsed_wrapped_label"));
            Assert.That(collapsedWrapped.Select(static i => i.Category), Does.Contain("wrapped_label_vertical_clip"));
            Assert.That(scrollableWrapped, Is.Empty);
        });
    }

    /// <summary>验证 ValidateFloatingPopoverGeometry 检测正常浮层、过高留白占比与重排膨胀。</summary>
    [Test]
    public void ValidateFloatingPopoverGeometry_Should_DetectExcessiveBlankRatioAndReflowBloat()
    {
        var viewport = new Rect2(0, 0, 1280, 720);
        var compactPopover = new Rect2(100, 100, 220, 120);
        var compactContent = new[] { new Rect2(112, 112, 196, 96) };
        var validResult = UiReadabilityAnalyzer.ValidateFloatingPopoverGeometry(
            "/Root/Tooltip",
            compactPopover,
            compactContent,
            viewport);

        var bloatedPopover = new Rect2(100, 100, 100, 620);
        var tinyContent = new[] { new Rect2(108, 108, 84, 32) };
        var invalidResult = UiReadabilityAnalyzer.ValidateFloatingPopoverGeometry(
            "/Root/BloatedTooltip",
            bloatedPopover,
            tinyContent,
            viewport,
            new FloatingPopoverGeometryOptions { BaselineHeightPx = 180f });

        Assert.Multiple(() =>
        {
            Assert.That(validResult.IsValid, Is.True);
            Assert.That(validResult.BlankRatio, Is.LessThan(0.4f));
            Assert.That(invalidResult.IsValid, Is.False);
            Assert.That(invalidResult.BlankRatio, Is.GreaterThan(0.8f));
            Assert.That(invalidResult.Issues.Select(static i => i.Category), Does.Contain("popover_excessive_blank_ratio"));
            Assert.That(invalidResult.Issues.Select(static i => i.Category), Does.Contain("popover_reflow_bloat"));
        });
    }

    /// <summary>验证 UiAuditMatrix 生成多分辨率 × 文字缩放笛卡尔积并按序异步执行。</summary>
    [Test]
    public async Task UiAuditMatrix_Should_BuildCartesianMatrixAndExecuteInOrderAsync()
    {
        var matrix = UiAuditMatrix.BuildMatrix(
            [new Vector2I(1280, 720), new Vector2I(1920, 1080), new Vector2I(0, 720)],
            [GodotTextScalePreset.Standard, GodotTextScalePreset.ExtraLarge]);
        var floatMatrix = UiAuditMatrix.BuildMatrix(
            [new Vector2I(1280, 720)],
            [0.90f, 1.15f]);

        var results = await UiAuditMatrix.RunMatrixAsync(
            matrix,
            static (entry, _) => Task.FromResult(entry.Label)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(matrix, Has.Count.EqualTo(4));
            Assert.That(matrix[0].Label, Is.EqualTo("1280x720_Standard_1.00x"));
            Assert.That(matrix[3].Label, Is.EqualTo("1920x1080_ExtraLarge_1.30x"));
            Assert.That(floatMatrix, Has.Count.EqualTo(2));
            Assert.That(floatMatrix[0].TextScalePreset, Is.EqualTo(GodotTextScalePreset.Compact));
            Assert.That(floatMatrix[1].TextScalePreset, Is.EqualTo(GodotTextScalePreset.Large));
            Assert.That(results.Select(static r => r.Result), Is.EqualTo(matrix.Select(static m => m.Label)));
        });
    }

    /// <summary>验证 <see cref="UiAuditMatrix.RunMatrixAsync{TResult}" /> 保留调用方同步上下文，避免在 Godot 主线程执行后续组合时跌落到线程池。</summary>
    [Test]
    public async Task UiAuditMatrix_RunMatrixAsync_Should_PreserveCallerSynchronizationContext()
    {
        var matrix = UiAuditMatrix.BuildMatrix(
            [new Vector2I(1280, 720), new Vector2I(1920, 1080)],
            [GodotTextScalePreset.Standard]);

        var previousContext = SynchronizationContext.Current;
        var customContext = new InlineTrackingSynchronizationContext();
        var observedContexts = new List<SynchronizationContext?>();
        SynchronizationContext.SetSynchronizationContext(customContext);
        try
        {
            var results = await UiAuditMatrix.RunMatrixAsync(
                matrix,
                async (entry, _) =>
                {
                    observedContexts.Add(SynchronizationContext.Current);
                    await Task.Yield();
                    return entry.Label;
                }).ConfigureAwait(true);

            Assert.Multiple(() =>
            {
                Assert.That(results, Has.Count.EqualTo(2));
                Assert.That(observedContexts, Has.All.SameAs(customContext));
                Assert.That(customContext.PostCount, Is.GreaterThanOrEqualTo(2));
            });
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
        }
    }

    /// <summary>记录 Post 调度次数并就地保持同步上下文的轻量测试上下文。</summary>
    private sealed class InlineTrackingSynchronizationContext : SynchronizationContext
    {
        /// <summary>获取收到的 <see cref="Post" /> 回调次数。</summary>
        public int PostCount
        {
            get;
            private set;
        }

        /// <inheritdoc />
        public override void Post(SendOrPostCallback d, object? state)
        {
            PostCount++;
            var previous = Current;
            SetSynchronizationContext(this);
            try
            {
                d(state);
            }
            finally
            {
                SetSynchronizationContext(previous);
            }
        }
    }
}
