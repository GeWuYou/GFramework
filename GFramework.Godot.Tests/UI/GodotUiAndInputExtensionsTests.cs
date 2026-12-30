// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;
using GFramework.Godot.Input;
using GFramework.Godot.Acceptance;
using GFramework.Godot.Text;
using GFramework.Godot.Typography;
using GFramework.Godot.UI;
using Godot;

namespace GFramework.Godot.Tests.UI;

/// <summary>
///     验证 Wave 2C 新增的纯托管 UI 主题令牌、布局测量、轻提示队列、字号缩放、BBCode 转义、
///     打字机揭示、可读性可选断言以及 IME/键帽格式化/动作标签缓存/设备过滤契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotUiAndInputExtensionsTests
{
    /// <summary>验证默认深色与高对比度主题令牌以及文字缩放钳制行为。</summary>
    [Test]
    public void GodotThemeTokens_PresetsAndTextScale_Should_MaintainContrastAndBounds()
    {
        var dark = GodotThemeTokens.CreateDefaultDark();
        var hc = GodotThemeTokens.CreateHighContrast();
        var scaled = dark.WithTextScale(1.5f);
        var clampedLow = dark.WithTextScale(0.1f);

        Assert.Multiple(() =>
        {
            Assert.That(hc.BorderWidth, Is.GreaterThan(dark.BorderWidth));
            Assert.That(hc.TextPrimary, Is.EqualTo(Colors.White));
            Assert.That(scaled.FontSizeBody, Is.EqualTo(24));
            Assert.That(clampedLow.FontSizeCaption, Is.GreaterThanOrEqualTo(10));
        });
    }

    /// <summary>验证锚定浮层矩形在底部空间不足时自动翻转至上方并严格保持在视口留白内。</summary>
    [Test]
    public void GodotUiLayoutMeasure_PopoverAndModalRects_Should_FlipAndClampWithinViewport()
    {
        var viewport = new Rect2(0f, 0f, 1280f, 720f);
        var nearBottomRight = new Rect2(1180f, 670f, 80f, 32f);
        var popover = GodotUiLayoutMeasure.ComputeClampedPopoverRect(nearBottomRight, new Vector2(240f, 120f), viewport, margin: 8f, gap: 6f);
        var modal = GodotUiLayoutMeasure.ComputeCenteredModalRect(new Vector2(640f, 360f), new Vector2(900f, 500f), margin: 20f);

        Assert.Multiple(() =>
        {
            Assert.That(popover.End.X, Is.LessThanOrEqualTo(1272f));
            Assert.That(popover.End.Y, Is.LessThanOrEqualTo(nearBottomRight.Position.Y));
            Assert.That(popover.Position.Y, Is.GreaterThanOrEqualTo(8f));
            Assert.That(modal.Size.X, Is.EqualTo(600f));
            Assert.That(modal.Size.Y, Is.EqualTo(320f));
            Assert.That(modal.Position, Is.EqualTo(new Vector2(20f, 20f)));
        });
    }

    /// <summary>验证锚定浮层矩形在上下及左右四种 <see cref="PopoverPlacement" /> 模式下的首选停靠、自动翻转与越界夹取。</summary>
    [Test]
    public void GodotUiLayoutMeasure_PopoverPlacement_Should_SupportHorizontalAndVerticalModes()
    {
        var viewport = new Rect2(0f, 0f, 1280f, 720f);
        var content = new Vector2(240f, 120f);

        // LeftOrRight: right-rail anchor places popover to the left of the anchor
        var rightRailAnchor = new Rect2(1060f, 120f, 200f, 180f);
        var leftPlaced = GodotUiLayoutMeasure.ComputeClampedPopoverRect(
            rightRailAnchor, content, viewport, PopoverPlacement.LeftOrRight, margin: 12f, gap: 8f);

        // LeftOrRight near left edge flips to the right side of the anchor
        var leftEdgeAnchor = new Rect2(20f, 120f, 100f, 180f);
        var flippedRight = GodotUiLayoutMeasure.ComputeClampedPopoverRect(
            leftEdgeAnchor, content, viewport, PopoverPlacement.LeftOrRight, margin: 12f, gap: 8f);

        // RightOrLeft: left-rail anchor places popover to the right; near right edge flips to left
        var rightPlaced = GodotUiLayoutMeasure.ComputeClampedPopoverRect(
            leftEdgeAnchor, content, viewport, PopoverPlacement.RightOrLeft, margin: 12f, gap: 8f);
        var flippedLeft = GodotUiLayoutMeasure.ComputeClampedPopoverRect(
            rightRailAnchor, content, viewport, PopoverPlacement.RightOrLeft, margin: 12f, gap: 8f);

        // AboveOrBelow: places above when space exists, flips below near top edge
        var midAnchor = new Rect2(400f, 300f, 120f, 40f);
        var abovePlaced = GodotUiLayoutMeasure.ComputeClampedPopoverRect(
            midAnchor, content, viewport, PopoverPlacement.AboveOrBelow, margin: 8f, gap: 6f);
        var topEdgeAnchor = new Rect2(400f, 20f, 120f, 40f);
        var flippedBelow = GodotUiLayoutMeasure.ComputeClampedPopoverRect(
            topEdgeAnchor, content, viewport, PopoverPlacement.AboveOrBelow, margin: 8f, gap: 6f);

        // Tight viewport where neither left nor right fits still clamps strictly within safe margin
        var narrowViewport = new Rect2(0f, 0f, 300f, 200f);
        var centerAnchor = new Rect2(100f, 40f, 100f, 40f);
        var clampedHorizontal = GodotUiLayoutMeasure.ComputeClampedPopoverRect(
            centerAnchor, content, narrowViewport, PopoverPlacement.LeftOrRight, margin: 10f, gap: 6f);

        Assert.Multiple(() =>
        {
            Assert.That(leftPlaced.Position.X, Is.EqualTo(1060f - 8f - 240f));
            Assert.That(leftPlaced.Position.Y, Is.EqualTo(120f));
            Assert.That(flippedRight.Position.X, Is.EqualTo(leftEdgeAnchor.End.X + 8f));
            Assert.That(rightPlaced.Position.X, Is.EqualTo(leftEdgeAnchor.End.X + 8f));
            Assert.That(flippedLeft.Position.X, Is.EqualTo(1060f - 8f - 240f));
            Assert.That(abovePlaced.Position.Y, Is.EqualTo(300f - 6f - 120f));
            Assert.That(flippedBelow.Position.Y, Is.EqualTo(topEdgeAnchor.End.Y + 6f));
            Assert.That(clampedHorizontal.Position.X, Is.GreaterThanOrEqualTo(10f));
            Assert.That(clampedHorizontal.End.X, Is.LessThanOrEqualTo(290f));
        });
    }

    /// <summary>验证轻提示队列控制器的去重刷新、容量淘汰、倒计时过期与主动关闭。</summary>
    [Test]
    public void ToastQueueController_Should_DeduplicateEvictExpireAndDismiss()
    {
        var queue = new ToastQueueController(maxVisible: 2, defaultDurationSeconds: 2.0);
        var first = queue.Enqueue("Saved", ToastSeverity.Success, deduplicationKey: "save")!;
        var merged = queue.Enqueue("Saved again", ToastSeverity.Success, deduplicationKey: "save")!;
        var second = queue.Enqueue("Low mana", ToastSeverity.Warning, durationSeconds: 1.0)!;
        var third = queue.Enqueue("Connected", ToastSeverity.Info, durationSeconds: 3.0)!;

        Assert.Multiple(() =>
        {
            Assert.That(merged.Id, Is.EqualTo(first.Id));
            Assert.That(merged.RepeatCount, Is.EqualTo(2));
            Assert.That(queue.ActiveMessages, Has.Count.EqualTo(2));
            Assert.That(queue.ActiveMessages[0].Id, Is.EqualTo(second.Id));
            Assert.That(queue.ActiveMessages[1].Id, Is.EqualTo(third.Id));
        });

        Assert.That(queue.Update(1.1), Is.True);
        Assert.That(queue.ActiveMessages, Has.Count.EqualTo(1));
        Assert.That(queue.Dismiss(third.Id), Is.True);
        Assert.That(queue.ActiveMessages, Is.Empty);
    }

    /// <summary>验证字号缩放、语言家族规范化、BBCode 转义与打字机标点停顿/跳过逻辑。</summary>
    [Test]
    public void FontScaleBbcodeEscapeAndTypewriterState_Should_WorkDeterministically()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotLocaleFontStack.ComputeScaledFontSize(16, 1.25f), Is.EqualTo(20));
            Assert.That(GodotLocaleFontStack.ResolveLocaleFamily("zh_CN"), Is.EqualTo("zh"));
            Assert.That(GodotLocaleFontStack.ResolveLocaleFamily("en-US"), Is.EqualTo("en"));
            Assert.That(RichTextMarkup.EscapeBbcode("[color=red]Hi[/color]"), Is.EqualTo("[lb]color=red]Hi[lb]/color]"));
        });

        var typewriter = new TypewriterRevealState
        {
            CharactersPerSecond = 20.0,
            SentencePauseSeconds = 0.20,
        };
        typewriter.Start("Hi.Go");
        var r1 = typewriter.Advance(0.5);
        Assert.Multiple(() =>
        {
            Assert.That(r1, Is.EqualTo(3));
            Assert.That(typewriter.VisibleCharacters, Is.EqualTo(3));
            Assert.That(typewriter.IsCompleted, Is.False);
        });

        Assert.That(typewriter.Advance(0.10), Is.Zero);
        Assert.That(typewriter.Skip(), Is.True);
        Assert.That(typewriter.IsCompleted, Is.True);
    }

    /// <summary>验证可读性可选断言纯计算函数（HUD 占比上限、最小字号与单行最大字符数）。</summary>
    [Test]
    public void UiReadabilityAnalyzer_OptInAssertions_Should_DetectViolations()
    {
        Assert.Multiple(() =>
        {
            Assert.That(UiReadabilityAnalyzer.IsHudCoverageExceeded(40.0, 35.0), Is.True);
            Assert.That(UiReadabilityAnalyzer.IsHudCoverageExceeded(30.0, 35.0), Is.False);
            Assert.That(UiReadabilityAnalyzer.IsFontSizeTooSmall(10, 12), Is.True);
            Assert.That(UiReadabilityAnalyzer.IsFontSizeTooSmall(14, 12), Is.False);
            Assert.That(UiReadabilityAnalyzer.IsLineLengthExceeded("short\n123456789", 8), Is.True);
            Assert.That(UiReadabilityAnalyzer.IsLineLengthExceeded("1234\n5678", 8), Is.False);
        });
    }

    /// <summary>验证 IME 快捷键拦截、扩展键帽格式化、动作标签缓存失效与设备白名单过滤。</summary>
    [Test]
    public void InputHelpersAndLabelCache_Should_FilterImeFormatCombosAndInvalidateOnRebind()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotImeKeyHelper.ShouldIgnoreShortcut(Key.A, isEcho: false, hasCtrlOrAltOrMeta: false, isTextInputFocused: true, isImeComposing: false), Is.True);
            Assert.That(GodotImeKeyHelper.ShouldIgnoreShortcut(Key.Escape, isEcho: false, hasCtrlOrAltOrMeta: false, isTextInputFocused: true, isImeComposing: false), Is.False);
            Assert.That(GodotImeKeyHelper.ShouldIgnoreShortcut(Key.Escape, isEcho: false, hasCtrlOrAltOrMeta: false, isTextInputFocused: false, isImeComposing: true), Is.True);
            Assert.That(GodotImeKeyHelper.IsPrintableUnicode('A'), Is.True);
            Assert.That(GodotImeKeyHelper.IsPrintableUnicode('\n'), Is.False);
            Assert.That(GodotKeyFormatting.FormatKey(Key.Delete, "", static k => k.ToString()), Is.EqualTo("Del"));
            Assert.That(GodotKeyFormatting.FormatKey(Key.Kp7, "", static k => k.ToString()), Is.EqualTo("Num 7"));
            Assert.That(GodotKeyFormatting.FormatKeyCombo(Key.S, KeyModifierMask.MaskCtrl | KeyModifierMask.MaskShift, "", static k => k.ToString()), Is.EqualTo("Ctrl+Shift+S"));
            Assert.That(GodotKeyFormatting.FormatMouseButton(MouseButton.Right), Is.EqualTo("RMB"));
        });

        var keyE = GodotInputBindingStore.LogicalKey(Key.E);
        var keyQ = GodotInputBindingStore.LogicalKey(Key.Q);
        var gamepadBtn = new InputBindingDescriptor(InputDeviceKind.Gamepad, InputBindingKind.GamepadButton, "joy_btn:0", "A");
        var snapshot = new InputBindingSnapshot([new InputActionBinding("interact", [keyE])]);
        var store = new InputBindingStore(snapshot, new InputRebindOptions
        {
            AllowedDeviceKinds = [InputDeviceKind.KeyboardMouse],
        });

        using var cache = new GodotInputActionLabelCache(store);
        var invalidatedCount = 0;
        cache.Invalidated += (_, _) => invalidatedCount++;

        Assert.That(cache.GetPrimaryLabel("interact"), Is.EqualTo("E"));
        Assert.That(store.TrySetPrimaryBinding("interact", gamepadBtn).Changed, Is.False);
        Assert.That(store.TrySetPrimaryBinding("interact", keyQ).Changed, Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(invalidatedCount, Is.EqualTo(1));
            Assert.That(cache.GetPrimaryLabel("interact"), Is.EqualTo("Q"));
        });
    }

    /// <summary>验证 TypewriterRevealState 按 Unicode 标量值计数（匹配代理对 Emoji）以及 ToastQueueController.Changed 事件。</summary>
    [Test]
    public void TypewriterUnicodeRunesAndToastChangedEvent_Should_MatchExpectedBehavior()
    {
        var typewriter = new TypewriterRevealState
        {
            CharactersPerSecond = 10.0,
            SentencePauseSeconds = 0.0,
            ClausePauseSeconds = 0.0,
        };
        typewriter.Start("😀A");
        Assert.That(typewriter.TotalCharacters, Is.EqualTo(2));
        _ = typewriter.Advance(0.25);

        var toast = new ToastQueueController(maxVisible: 2, defaultDurationSeconds: 5.0);
        var changedEvents = 0;
        toast.Changed += (_, _) => changedEvents++;
        var msg = toast.Enqueue("hello");
        Assert.That(msg, Is.Not.Null);
        var dismissed = toast.Dismiss(msg!.Id);

        Assert.Multiple(() =>
        {
            Assert.That(typewriter.VisibleCharacters, Is.EqualTo(2));
            Assert.That(typewriter.IsCompleted, Is.True);
            Assert.That(dismissed, Is.True);
            Assert.That(changedEvents, Is.EqualTo(2));
            Assert.That(toast.ActiveMessages, Is.Empty);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotToastStack.SyncCardsCore{TCard}" /> 在 <see cref="ToastQueueController.PauseExpiration" />
    ///     切换悬停暂停状态时不销毁或重建已有卡片（修复悬停自毁），仅增量更新变更项或移除退出项。
    /// </summary>
    [Test]
    public void GodotToastStack_SyncCardsCore_OnPauseExpiration_ShouldKeepCardIntactWithoutDestroyingHover()
    {
        var controller = new ToastQueueController(maxVisible: 4, defaultDurationSeconds: 3.0);
        var msg = controller.Enqueue("Hover me", ToastSeverity.Info, deduplicationKey: "hover")!;
        var cards = new Dictionary<long, (FakeToastCard Card, ToastMessage VisualState)>();
        var createdCount = 0;
        var removedCount = 0;
        var updatedInPlaceCount = 0;

        void Sync() => GodotToastStack.SyncCardsCore(
            controller.ActiveMessages,
            cards,
            static card => !card.Freed,
            message =>
            {
                createdCount++;
                return new FakeToastCard(message.Id, message.Text);
            },
            (card, message) =>
            {
                updatedInPlaceCount++;
                card.Text = message.Text;
                return true;
            },
            card =>
            {
                removedCount++;
                card.Freed = true;
            },
            static (_, _) => { });

        Sync();
        var originalCard = cards[msg.Id].Card;

        // 悬停暂停与恢复倒计时不应销毁或重建原卡片。
        Assert.That(controller.PauseExpiration(msg.Id, paused: true), Is.True);
        Sync();
        Assert.That(controller.PauseExpiration(msg.Id, paused: false), Is.True);
        Sync();

        // 去重刷新文本时应原地更新默认卡片而不销毁节点。
        _ = controller.Enqueue("Hover me updated", ToastSeverity.Info, deduplicationKey: "hover");
        Sync();

        Assert.Multiple(() =>
        {
            Assert.That(createdCount, Is.EqualTo(1));
            Assert.That(removedCount, Is.Zero);
            Assert.That(updatedInPlaceCount, Is.EqualTo(1));
            Assert.That(cards[msg.Id].Card, Is.SameAs(originalCard));
            Assert.That(originalCard.Freed, Is.False);
            Assert.That(originalCard.Text, Is.EqualTo("Hover me updated"));
        });
    }

    private sealed class FakeToastCard(long id, string text)
    {
        /// <summary>获取卡片对应的消息 ID。</summary>
        public long Id { get; } = id;

        /// <summary>获取或设置卡片当前展示文案。</summary>
        public string Text { get; set; } = text;

        /// <summary>获取或设置卡片是否已被标记释放。</summary>
        public bool Freed
        {
            get; set;
        }
    }
}
