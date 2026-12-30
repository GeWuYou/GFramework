// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;
using GFramework.Gameplay.Common.Input;
using GFramework.Godot.Input;
using GFramework.Godot.Scene;
using GFramework.Godot.Typography;
using GFramework.Godot.UI;
using GFramework.Godot.UI.Settings;
using Godot;

namespace GFramework.Godot.Tests.UI;

/// <summary>
///     验证 v5.4.0 UI、输入桥接焦点策略、设置外壳关闭决策、弹窗宽度档位、浮层原语、
///     正交字号/字体缩放协调器、主题扩展与技术栈开屏画布纯托管逻辑。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotUiPrimitivesV54Tests
{
    private enum SampleSizeTier
    {
        Micro,
        Body,
        Title,
    }

    private enum SampleFontRole
    {
        Regular,
        Display,
        Mono,
    }

    private enum SampleTextPreset
    {
        Compact,
        Standard,
        Large,
    }

    /// <summary>
    ///     验证 <see cref="GodotUiInputBridgeController" /> 统一底层 <see cref="GodotInputDeviceHysteresisTracker" />、
    ///     鼠标/摇杆迟滞阈值、热插拔回退与追踪器替换事件保活。
    /// </summary>
    [Test]
    public void UiInputBridgeController_ShouldUnifyHysteresisTrackingAndHotPlug()
    {
        var tracker = new GodotInputDeviceHysteresisTracker();
        var controller = new GodotUiInputBridgeController(glyphResolver: null, tracker);
        var deviceEvents = new List<InputDeviceKind>();
        var familyEvents = new List<ControllerGlyphFamily>();
        controller.DeviceChanged += (_, args) => deviceEvents.Add(args.Device.DeviceKind);
        controller.ActiveControllerFamilyChanged += (_, args) => familyEvents.Add(args.CurrentFamily);

        var axisDriftIgnored = controller.ProcessGamepadAxisMotion(0, 0.20f, "DualSense Wireless Controller");
        var axisSwitched = controller.ProcessGamepadAxisMotion(0, 0.65f, "DualSense Wireless Controller");
        var mouseJitterIgnored = controller.ProcessMouseMotion(3f, 4f);
        var mouseSwitched = controller.ProcessMouseMotion(12f, 0f);

        controller.HandleJoyConnectionChanged(0, connected: true, "Nintendo Switch Pro Controller");
        _ = controller.ProcessGamepadAxisMotion(0, 0.80f, "Nintendo Switch Pro Controller");
        var familyAfterSwitch = controller.ActiveControllerFamily;
        controller.HandleJoyConnectionChanged(0, connected: false);
        var deviceAfterDisconnect = controller.CurrentDevice.DeviceKind;

        var customTracker = new GodotInputDeviceHysteresisTracker(new GodotInputDeviceSwitchOptions
        {
            GamepadAxisThreshold = 0.5f,
            MouseMotionDistanceSquared = 400f,
        });
        controller.ReplaceDeviceTracker(customTracker);
        var belowCustomAxis = controller.ProcessGamepadAxisMotion(1, 0.40f, "Xbox Series X Controller");
        var aboveCustomAxis = controller.ProcessGamepadAxisMotion(1, 0.75f, "Xbox Series X Controller");

        Assert.Multiple(() =>
        {
            Assert.That(axisDriftIgnored, Is.False);
            Assert.That(axisSwitched, Is.True);
            Assert.That(mouseJitterIgnored, Is.False);
            Assert.That(mouseSwitched, Is.True);
            Assert.That(familyAfterSwitch, Is.EqualTo(ControllerGlyphFamily.Nintendo));
            Assert.That(deviceAfterDisconnect, Is.EqualTo(InputDeviceKind.KeyboardMouse));
            Assert.That(belowCustomAxis, Is.False);
            Assert.That(aboveCustomAxis, Is.True);
            Assert.That(controller.DeviceTracker, Is.SameAs(customTracker));
            Assert.That(deviceEvents, Contains.Item(InputDeviceKind.Gamepad));
            Assert.That(deviceEvents, Contains.Item(InputDeviceKind.KeyboardMouse));
            Assert.That(familyEvents, Contains.Item(ControllerGlyphFamily.PlayStation));
            Assert.That(familyEvents, Contains.Item(ControllerGlyphFamily.Nintendo));
        });
    }

    /// <summary>验证 <see cref="UiFocusPolicy" /> 纯判定逻辑与 <see cref="GodotUiInputBridgeOptions" /> 默认值与深拷贝。</summary>
    [Test]
    public void UiFocusPolicy_And_InputBridgeOptions_ShouldRespectDefaultsAndClone()
    {
        var options = new GodotUiInputBridgeOptions();
        var defaultFocusPolicy = options.FocusPolicy;
        options.FocusPolicy = UiFocusPolicy.GamepadOnly;
        options.DeviceSwitchOptions = new GodotInputDeviceSwitchOptions
        {
            GamepadAxisThreshold = 0.45f,
            MouseMotionDistanceSquared = 225f,
        };
        var clone = options.Clone();
        options.FocusPolicy = UiFocusPolicy.Always;

        Assert.Multiple(() =>
        {
            Assert.That(defaultFocusPolicy, Is.EqualTo(UiFocusPolicy.Always));
            Assert.That(clone.FocusPolicy, Is.EqualTo(UiFocusPolicy.GamepadOnly));
            Assert.That(clone.DeviceSwitchOptions?.GamepadAxisThreshold, Is.EqualTo(0.45f));
            Assert.That(clone.DeviceSwitchOptions?.MouseMotionDistanceSquared, Is.EqualTo(225f));
            Assert.That(GodotUiInputBridgeController.ShouldEnableInteractiveFocus(UiFocusPolicy.Always, InputDeviceKind.KeyboardMouse), Is.True);
            Assert.That(GodotUiInputBridgeController.ShouldEnableInteractiveFocus(UiFocusPolicy.GamepadOnly, InputDeviceKind.KeyboardMouse), Is.False);
            Assert.That(GodotUiInputBridgeController.ShouldEnableInteractiveFocus(UiFocusPolicy.GamepadOnly, InputDeviceKind.Gamepad), Is.True);
            Assert.That(GodotUiInputBridgeController.ShouldRecoverFocusOnNavigation(UiFocusPolicy.GamepadOnly, InputDeviceKind.KeyboardMouse, enableFocusRecovery: true), Is.False);
            Assert.That(GodotUiInputBridgeController.ShouldRecoverFocusOnNavigation(UiFocusPolicy.GamepadOnly, InputDeviceKind.Gamepad, enableFocusRecovery: true), Is.True);
            Assert.That(GodotUiInputBridgeController.ShouldRecoverFocusOnNavigation(UiFocusPolicy.Always, InputDeviceKind.KeyboardMouse, enableFocusRecovery: false), Is.False);
        });
    }

    /// <summary>验证 <see cref="GodotSettingsShellOptions" /> 默认值及无确认回调时的取消/回滚路径。</summary>
    [Test]
    public async Task SettingsShell_CleanSectionAndLegacyRevertPaths_ShouldRespectOptions()
    {
        var defaults = new GodotSettingsShellOptions();
        using var controller = new SettingsShellController();
        var section = new StubSection("audio");
        controller.RegisterSection(section);

        var closeCount = 0;
        var cleanConsumed = await GodotSettingsShell.EvaluateCancelActionCoreAsync(
            controller,
            revertUnsavedChangesOnCancel: true,
            confirmUnsavedChangesAsync: null,
            () => closeCount++,
            CancellationToken.None);

        section.ConsumeCancelInput = true;
        var sectionConsumed = await GodotSettingsShell.EvaluateCancelActionCoreAsync(
            controller,
            revertUnsavedChangesOnCancel: true,
            confirmUnsavedChangesAsync: () => Task.FromResult(SettingsCloseDecision.DiscardAndClose),
            () => closeCount++,
            CancellationToken.None);
        section.ConsumeCancelInput = false;

        section.MarkDirty(dirty: true);
        var legacyRevertConsumed = await GodotSettingsShell.EvaluateCancelActionCoreAsync(
            controller,
            revertUnsavedChangesOnCancel: true,
            confirmUnsavedChangesAsync: null,
            () => closeCount++,
            CancellationToken.None);

        section.MarkDirty(dirty: true);
        var allowDirectCloseConsumed = await GodotSettingsShell.EvaluateCancelActionCoreAsync(
            controller,
            revertUnsavedChangesOnCancel: false,
            confirmUnsavedChangesAsync: null,
            () => closeCount++,
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(defaults.ScrollPaddingRight, Is.EqualTo(14));
            Assert.That(defaults.ShowCloseButton, Is.False);
            Assert.That(defaults.CloseButtonText, Is.EqualTo("Close"));
            Assert.That(defaults.ClampToViewport, Is.False);
            Assert.That(defaults.ViewportMargin, Is.EqualTo(24f));
            Assert.That(defaults.CenterInViewport, Is.True);
            Assert.That(cleanConsumed, Is.False);
            Assert.That(sectionConsumed, Is.True);
            Assert.That(legacyRevertConsumed, Is.True);
            Assert.That(allowDirectCloseConsumed, Is.False);
            Assert.That(closeCount, Is.EqualTo(2));
            Assert.That(section.RevertCalls, Is.EqualTo(1));
        });
    }

    /// <summary>验证 <see cref="GodotSettingsShell.EvaluateCancelActionCoreAsync" /> 三态未保存确认与应用失败拦截。</summary>
    [Test]
    public async Task SettingsShell_ThreeWayUnsavedConfirm_ShouldHandleCancelSaveFailSaveAndDiscard()
    {
        using var controller = new SettingsShellController();
        var section = new StubSection("audio");
        controller.RegisterSection(section);
        var closeCount = 0;

        section.MarkDirty(dirty: true);
        var confirmCancelConsumed = await GodotSettingsShell.EvaluateCancelActionCoreAsync(
            controller,
            revertUnsavedChangesOnCancel: true,
            confirmUnsavedChangesAsync: () => Task.FromResult(SettingsCloseDecision.Cancel),
            () => closeCount++,
            CancellationToken.None);

        section.FailApply = true;
        var saveFailedConsumed = await GodotSettingsShell.EvaluateCancelActionCoreAsync(
            controller,
            revertUnsavedChangesOnCancel: true,
            confirmUnsavedChangesAsync: () => Task.FromResult(SettingsCloseDecision.SaveAndClose),
            () => closeCount++,
            CancellationToken.None);
        section.FailApply = false;

        var saveSucceededConsumed = await GodotSettingsShell.EvaluateCancelActionCoreAsync(
            controller,
            revertUnsavedChangesOnCancel: true,
            confirmUnsavedChangesAsync: () => Task.FromResult(SettingsCloseDecision.SaveAndClose),
            () => closeCount++,
            CancellationToken.None);

        section.MarkDirty(dirty: true);
        var discardSucceededConsumed = await GodotSettingsShell.EvaluateCancelActionCoreAsync(
            controller,
            revertUnsavedChangesOnCancel: true,
            confirmUnsavedChangesAsync: () => Task.FromResult(SettingsCloseDecision.DiscardAndClose),
            () => closeCount++,
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(confirmCancelConsumed, Is.True);
            Assert.That(saveFailedConsumed, Is.True);
            Assert.That(saveSucceededConsumed, Is.False);
            Assert.That(discardSucceededConsumed, Is.False);
            Assert.That(closeCount, Is.EqualTo(2));
            Assert.That(section.ApplyCalls, Is.EqualTo(2));
            Assert.That(section.RevertCalls, Is.EqualTo(1));
        });
    }

    /// <summary>验证 <see cref="ModalWidthTier" /> 边界定义与不同视口宽度下的夹取收敛。</summary>
    [Test]
    public void LayoutMeasure_ModalWidthTiers_ShouldResolveBoundsAndClampToViewport()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotUiLayoutMeasure.GetModalWidthBounds(ModalWidthTier.Compact), Is.EqualTo((360f, 480f)));
            Assert.That(GodotUiLayoutMeasure.GetModalWidthBounds(ModalWidthTier.Standard), Is.EqualTo((520f, 680f)));
            Assert.That(GodotUiLayoutMeasure.GetModalWidthBounds(ModalWidthTier.Wide), Is.EqualTo((720f, 920f)));
            Assert.That(GodotUiLayoutMeasure.GetModalWidthBounds(ModalWidthTier.ExtraWide), Is.EqualTo((920f, 1180f)));
            Assert.That(GodotUiLayoutMeasure.ResolveModalTierWidth(ModalWidthTier.Standard, viewportWidth: 1920f), Is.EqualTo(680f));
            Assert.That(GodotUiLayoutMeasure.ResolveModalTierWidth(ModalWidthTier.Wide, viewportWidth: 848f, margin: 24f), Is.EqualTo(800f));
            Assert.That(GodotUiLayoutMeasure.ResolveModalTierWidth(ModalWidthTier.Wide, viewportWidth: 400f, margin: 24f), Is.EqualTo(352f));
            Assert.That(GodotUiLayoutMeasure.ResolveModalTierWidth(ModalWidthTier.Compact, viewportWidth: 0f), Is.EqualTo(480f));
            Assert.That(GodotUiLayoutMeasure.ResolveModalTierWidth(ModalWidthTier.ExtraWide, viewportWidth: float.NaN), Is.EqualTo(1180f));
        });
    }

    /// <summary>验证确认框独立遮罩配置默认值、克隆隔离与背景点击关闭选择解析。</summary>
    [Test]
    public void ConfirmDialog_StandaloneOverlayOptionsAndScrimClick_ShouldRespectDefaultsAndClone()
    {
        var defaults = new GodotConfirmDialogOptions();
        var (defaultLayer, defaultScrim, defaultDismiss) = GodotConfirmDialog.ResolveStandaloneOverlaySettings(null);

        defaults.StandaloneLayer = 220;
        defaults.StandaloneScrimColor = new Color(0.05f, 0.08f, 0.12f, 0.8f);
        defaults.DismissOnScrimClick = true;
        var clone = defaults.Clone();
        defaults.StandaloneLayer = 100;
        defaults.DismissOnScrimClick = false;

        var custom = GodotConfirmDialog.ResolveStandaloneOverlaySettings(clone);
        Assert.Multiple(() =>
        {
            Assert.That(defaultLayer, Is.EqualTo(100));
            Assert.That(defaultScrim.A, Is.EqualTo(0.55f).Within(1e-4f));
            Assert.That(defaultDismiss, Is.False);
            Assert.That(custom.Layer, Is.EqualTo(220));
            Assert.That(custom.ScrimColor.A, Is.EqualTo(0.8f).Within(1e-4f));
            Assert.That(custom.DismissOnScrimClick, Is.True);
            Assert.That(GodotConfirmDialog.ResolveScrimClickChoice(dismissOnScrimClick: false, hideCancelButton: false), Is.Null);
            Assert.That(GodotConfirmDialog.ResolveScrimClickChoice(dismissOnScrimClick: true, hideCancelButton: false), Is.EqualTo(ConfirmDialogChoice.Cancelled));
            Assert.That(GodotConfirmDialog.ResolveScrimClickChoice(dismissOnScrimClick: true, hideCancelButton: true), Is.EqualTo(ConfirmDialogChoice.Confirmed));
        });
    }

    /// <summary>验证提示浮层光标锚点计算、输入消隐判定与全局 <c>TooltipText</c> 祖先链查找。</summary>
    [Test]
    public void TooltipOverlay_CursorAnchorDismissOnInputAndGlobalAncestorWalk_ShouldBeDeterministic()
    {
        var anchor = GodotTooltipOverlay.ComputeCursorAnchorRect(new Vector2(200f, 150f), new Vector2(14f, 18f));
        var sanitized = GodotTooltipOverlay.ComputeCursorAnchorRect(new Vector2(float.NaN, 10f), new Vector2(-5f, float.PositiveInfinity));

        var root = new FakeTreeNode(parent: null, tooltip: "Root tooltip");
        var middle = new FakeTreeNode(parent: root, tooltip: "   ");
        var leaf = new FakeTreeNode(parent: middle, tooltip: null);
        var selfWithTip = new FakeTreeNode(parent: root, tooltip: "Leaf tip");

        var fromLeaf = GodotTooltipOverlay.FindGlobalTooltipTarget(leaf, static n => n.Parent, static n => n.Tooltip);
        var fromSelf = GodotTooltipOverlay.FindGlobalTooltipTarget(selfWithTip, static n => n.Parent, static n => n.Tooltip);
        var fromNull = GodotTooltipOverlay.FindGlobalTooltipTarget<FakeTreeNode>(null, static n => n.Parent, static n => n.Tooltip);

        Assert.Multiple(() =>
        {
            Assert.That(anchor, Is.EqualTo(new Rect2(200f, 150f, 14f, 18f)));
            Assert.That(sanitized, Is.EqualTo(new Rect2(0f, 10f, 0f, 0f)));
            Assert.That(GodotTooltipOverlay.ShouldDismissTooltipOnInput(true, true, true), Is.True);
            Assert.That(GodotTooltipOverlay.ShouldDismissTooltipOnInput(false, true, true), Is.False);
            Assert.That(GodotTooltipOverlay.ShouldDismissTooltipOnInput(true, false, true), Is.False);
            Assert.That(GodotTooltipOverlay.ShouldDismissTooltipOnInput(true, true, false), Is.False);
            Assert.That(fromLeaf.Target, Is.SameAs(root));
            Assert.That(fromLeaf.Text, Is.EqualTo("Root tooltip"));
            Assert.That(fromSelf.Target, Is.SameAs(selfWithTip));
            Assert.That(fromSelf.Text, Is.EqualTo("Leaf tip"));
            Assert.That(fromNull.Target, Is.Null);
            Assert.That(fromNull.Text, Is.Empty);
        });
    }

    /// <summary>验证轻提示队列运行期动态调整 <see cref="ToastQueueController.MaxVisible" /> 与自定义卡片原地更新器。</summary>
    [Test]
    public void ToastQueueController_And_ToastStack_RuntimeMaxVisibleAndCardUpdater_ShouldWorkInPlace()
    {
        var evictController = new ToastQueueController(maxVisible: 3);
        var changeEvents = 0;
        evictController.Changed += (_, _) => changeEvents++;
        _ = evictController.Enqueue("low", ToastSeverity.Info, priority: ToastPriority.Low);
        _ = evictController.Enqueue("high", ToastSeverity.Warning, priority: ToastPriority.High);
        _ = evictController.Enqueue("critical", ToastSeverity.Error, priority: ToastPriority.Critical);
        var beforeShrink = changeEvents;

        evictController.MaxVisible = 2;

        var queueController = new ToastQueueController(maxVisible: 3) { MaxQueuedItems = 4 };
        _ = queueController.Enqueue("first", ToastSeverity.Info, priority: ToastPriority.Low);
        _ = queueController.Enqueue("second", ToastSeverity.Info, priority: ToastPriority.Normal);
        _ = queueController.Enqueue("third", ToastSeverity.Warning, priority: ToastPriority.High);

        queueController.MaxVisible = 1;
        var activeAfterShrink = queueController.ActiveMessages.Select(static m => m.Text).ToArray();
        var queuedAfterShrink = queueController.QueuedMessages.Count;

        queueController.MaxVisible = 3;
        var activeAfterExpand = queueController.ActiveMessages.Count;
        var queuedAfterExpand = queueController.QueuedMessages.Count;

        var sampleMsg = queueController.ActiveMessages[0];
        var updatedCardText = string.Empty;
        var updatedInPlace = GodotToastStack.TryApplyCustomCardUpdater(
            "card-handle",
            sampleMsg,
            (card, msg) => updatedCardText = $"{card}:{msg.Text}");
        var fallbackWithoutUpdater = GodotToastStack.TryApplyCustomCardUpdater(
            "card-handle",
            sampleMsg,
            updater: null);

        Assert.Multiple(() =>
        {
            Assert.That(evictController.ActiveMessages.Select(static m => m.Text), Is.EqualTo(new[] { "high", "critical" }));
            Assert.That(changeEvents, Is.GreaterThan(beforeShrink));
            Assert.Throws<ArgumentOutOfRangeException>(() => evictController.MaxVisible = 0);
            Assert.That(activeAfterShrink, Is.EqualTo(new[] { "third" }));
            Assert.That(queuedAfterShrink, Is.EqualTo(2));
            Assert.That(activeAfterExpand, Is.EqualTo(3));
            Assert.That(queuedAfterExpand, Is.EqualTo(0));
            Assert.That(updatedInPlace, Is.True);
            Assert.That(updatedCardText, Is.EqualTo($"card-handle:{sampleMsg.Text}"));
            Assert.That(fallbackWithoutUpdater, Is.False);
        });
    }

    /// <summary>验证零缩放亮度反馈数学公式对静息、悬停、聚焦、按压与非法参数的正确处理。</summary>
    [Test]
    public void ButtonFeedback_ComputeLuminanceModulate_ShouldScaleRgbPreserveAlphaAndSanitize()
    {
        var baseColor = new Color(0.5f, 0.4f, 0.2f, 0.75f);
        var resting = GodotButtonFeedback.ComputeLuminanceModulate(baseColor, hovered: false, focused: false, pressed: false);
        var hovered = GodotButtonFeedback.ComputeLuminanceModulate(baseColor, hovered: true, focused: false, pressed: false, hoverBrightness: 1.2f);
        var focused = GodotButtonFeedback.ComputeLuminanceModulate(baseColor, hovered: false, focused: true, pressed: false, hoverBrightness: 1.2f);
        var pressed = GodotButtonFeedback.ComputeLuminanceModulate(baseColor, hovered: true, focused: true, pressed: true, hoverBrightness: 1.2f, pressedBrightness: 0.8f);
        var sanitized = GodotButtonFeedback.ComputeLuminanceModulate(baseColor, hovered: true, focused: false, pressed: false, hoverBrightness: float.NaN, pressedBrightness: -1f);

        Assert.Multiple(() =>
        {
            Assert.That(resting, Is.EqualTo(baseColor));
            Assert.That(hovered.R, Is.EqualTo(0.6f).Within(1e-5f));
            Assert.That(hovered.A, Is.EqualTo(0.75f).Within(1e-5f));
            Assert.That(focused, Is.EqualTo(hovered));
            Assert.That(pressed.R, Is.EqualTo(0.4f).Within(1e-5f));
            Assert.That(pressed.A, Is.EqualTo(0.75f).Within(1e-5f));
            Assert.That(sanitized.R, Is.EqualTo(0.5f * 1.12f).Within(1e-5f));
        });
    }

    /// <summary>验证十六进制颜色编码（含钳制/NaN 保护）与 3/4/6/8 位十六进制解析辅助。</summary>
    [Test]
    public void UiThemeExtensions_HexColorConversion_ShouldEncodeAndParseAllValidFormats()
    {
        var rgbHex = new Color(1f, 0.5019608f, 0f, 0.5f).ToHex();
        var rgbaHex = new Color(1f, 0.5019608f, 0f, 0.5019608f).ToHex(includeAlpha: true);
        var clampedHex = new Color(1.5f, -0.2f, float.NaN, 2f).ToHex(includeAlpha: true);

        var ok3 = GodotUiThemeExtensions.TryParseHexColor(" #f80 ", out var color3);
        var ok4 = GodotUiThemeExtensions.TryParseHexColor("0f08", out var color4);
        var ok6 = GodotUiThemeExtensions.TryParseHexColor("#112233", out var color6);
        var ok8 = GodotUiThemeExtensions.TryParseHexColor("#112233CC", out var color8);

        Assert.Multiple(() =>
        {
            Assert.That(rgbHex, Is.EqualTo("#FF8000"));
            Assert.That(rgbaHex, Is.EqualTo("#FF800080"));
            Assert.That(clampedHex, Is.EqualTo("#FF0000FF"));
            Assert.That(ok3, Is.True);
            Assert.That(color3.R, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(color3.G, Is.EqualTo(136f / 255f).Within(1e-4f));
            Assert.That(color3.B, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(color3.A, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(ok4, Is.True);
            Assert.That(color4.G, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(color4.A, Is.EqualTo(136f / 255f).Within(1e-4f));
            Assert.That(ok6, Is.True);
            Assert.That(color6.ToHex(), Is.EqualTo("#112233"));
            Assert.That(ok8, Is.True);
            Assert.That(color8.ToHex(includeAlpha: true), Is.EqualTo("#112233CC"));
            Assert.That(GodotUiThemeExtensions.TryParseHexColor(null, out _), Is.False);
            Assert.That(GodotUiThemeExtensions.TryParseHexColor("", out _), Is.False);
            Assert.That(GodotUiThemeExtensions.TryParseHexColor("#12345", out _), Is.False);
            Assert.That(GodotUiThemeExtensions.TryParseHexColor("#GGGGGG", out _), Is.False);
        });
    }

    /// <summary>验证文字缩放协调器特殊主题属性/角色注册、钩子注销以及三泛型正交字号/字体协调器。</summary>
    [Test]
    public void TextScaleCoordinator_ThemeHooksAndOrthogonalCoordinator_ShouldResolveIndependently()
    {
        var requestedFontRoles = new List<SampleFontRole>();
        using var coordinator = new GodotTextScaleCoordinator<SampleSizeTier, SampleFontRole, SampleTextPreset>(
            SampleTextPreset.Standard,
            SampleSizeTier.Body,
            ResolveNonLinearSampleSize,
            fontRoleResolver: role =>
            {
                requestedFontRoles.Add(role);
                return null;
            });

        var presetChanges = 0;
        coordinator.TextSizeChanged += (_, _) => presetChanges++;

        coordinator.RegisterThemeFontSizeProperty("RichTextLabel", "bold_font_size", SampleSizeTier.Title);
        coordinator.RegisterThemeFontSizeProperty("RichTextLabel", "bold_font_size", SampleSizeTier.Body);
        using var fontRoleHandle = coordinator.RegisterThemeFontRole("ConfirmDialogTitle", SampleFontRole.Display);
        using var hookHandle = coordinator.Inner.RegisterThemeSyncHook(static (_, _) => { });
        coordinator.Inner.RegisterThemeFontRole("ConfirmDialogTitle", SampleSizeTier.Title);

        var microStandard = coordinator.ResolveSize(SampleSizeTier.Micro);
        coordinator.SetPreset(SampleTextPreset.Large, applyToSceneTree: false);
        var microLarge = coordinator.ResolveSize(SampleSizeTier.Micro);
        var titleLarge = coordinator.ResolveSize(SampleSizeTier.Title);
        _ = coordinator.ResolveFont(SampleFontRole.Display);
        _ = coordinator.ResolveFont(SampleFontRole.Mono);

        hookHandle.Dispose();
        hookHandle.Dispose();
        fontRoleHandle.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(microStandard, Is.EqualTo(12));
            Assert.That(microLarge, Is.EqualTo(15));
            Assert.That(titleLarge, Is.EqualTo(32));
            Assert.That(coordinator.CurrentPreset, Is.EqualTo(SampleTextPreset.Large));
            Assert.That(coordinator.CurrentScaleFactor, Is.EqualTo(20f / 16f).Within(1e-4f));
            Assert.That(presetChanges, Is.EqualTo(1));
            Assert.That(requestedFontRoles, Is.EqualTo(new[] { SampleFontRole.Display, SampleFontRole.Mono }));
            Assert.Throws<ArgumentException>(() => coordinator.RegisterThemeFontSizeProperty(" ", "bold_font_size", SampleSizeTier.Body));
            Assert.Throws<ArgumentException>(() => coordinator.RegisterThemeFontRole("Label", SampleFontRole.Regular, " "));
            Assert.Throws<ArgumentNullException>(() => coordinator.Inner.RegisterThemeSyncHook(null!));
        });
    }

    private static int ResolveNonLinearSampleSize(SampleSizeTier tier, SampleTextPreset preset) => (tier, preset) switch
    {
        (SampleSizeTier.Micro, SampleTextPreset.Compact) => 11,
        (SampleSizeTier.Micro, SampleTextPreset.Standard) => 12,
        (SampleSizeTier.Micro, SampleTextPreset.Large) => 15,
        (SampleSizeTier.Body, SampleTextPreset.Compact) => 14,
        (SampleSizeTier.Body, SampleTextPreset.Standard) => 16,
        (SampleSizeTier.Body, SampleTextPreset.Large) => 20,
        (SampleSizeTier.Title, SampleTextPreset.Compact) => 22,
        (SampleSizeTier.Title, SampleTextPreset.Standard) => 26,
        _ => 32,
    };

    /// <summary>验证 <see cref="TechStackSplashCanvas" /> 响应式缩放、入场位移、主题配色映射与幻灯片构造。</summary>
    [Test]
    public void TechStackSplashCanvas_And_Options_ShouldComputeLayoutAndCreateSlide()
    {
        var scaleBaseline = TechStackSplashCanvas.ComputeLayoutScale(new Vector2(1280f, 720f));
        var scaleMin = TechStackSplashCanvas.ComputeLayoutScale(new Vector2(640f, 360f));
        var scaleMax = TechStackSplashCanvas.ComputeLayoutScale(new Vector2(3840f, 2160f));
        var scaleInvalid = TechStackSplashCanvas.ComputeLayoutScale(new Vector2(0f, float.NaN));

        var fadeStart = TechStackSplashCanvas.ComputeEntranceOffsetY(
            new SplashSlideProgress(0, 1, SplashSlidePhase.FadeIn, 0f, 0f, 0f, ReducedMotion: false),
            scale: 1f);
        var fadeMid = TechStackSplashCanvas.ComputeEntranceOffsetY(
            new SplashSlideProgress(0, 1, SplashSlidePhase.FadeIn, 0.5f, 0.5f, 0.25f, ReducedMotion: false),
            scale: 1f);
        var holdOffset = TechStackSplashCanvas.ComputeEntranceOffsetY(
            new SplashSlideProgress(0, 1, SplashSlidePhase.Hold, 0.5f, 1f, 0.5f, ReducedMotion: false),
            scale: 1f);
        var reducedOffset = TechStackSplashCanvas.ComputeEntranceOffsetY(
            new SplashSlideProgress(0, 1, SplashSlidePhase.FadeIn, 0f, 0f, 0f, ReducedMotion: true),
            scale: 1f);

        var tokens = GodotThemeTokens.CreateDefaultDark();
        var themeOptions = TechStackSplashOptions.FromThemeTokens(tokens);
        var slide = TechStackSplashCanvas.CreateSlide(options: themeOptions);

        Assert.Multiple(() =>
        {
            Assert.That(scaleBaseline, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(scaleMin, Is.EqualTo(0.75f).Within(1e-5f));
            Assert.That(scaleMax, Is.EqualTo(1.65f).Within(1e-5f));
            Assert.That(scaleInvalid, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(fadeStart, Is.EqualTo(4.5f).Within(1e-5f));
            Assert.That(fadeMid, Is.EqualTo(0.5625f).Within(1e-5f));
            Assert.That(holdOffset, Is.EqualTo(0f));
            Assert.That(reducedOffset, Is.EqualTo(0f));
            Assert.That(themeOptions.PrimaryTextColor, Is.EqualTo(tokens.TextPrimary));
            Assert.That(themeOptions.SubtitleTextColor, Is.EqualTo(tokens.TextMuted));
            Assert.That(themeOptions.DividerColor.A, Is.EqualTo(0.72f).Within(1e-4f));
            Assert.That(themeOptions.SeparatorText, Is.EqualTo("×"));
            Assert.That(slide.Timing, Is.EqualTo(SplashSlideTiming.Quick));
            Assert.That(slide.AllowSkip, Is.True);
            Assert.That((object?)slide.CreateContent, Is.Not.Null);
            Assert.That((object?)slide.OnUpdate, Is.Not.Null);
            Assert.Throws<ArgumentNullException>(() => TechStackSplashOptions.FromThemeTokens(null!));
        });
    }

    private sealed class FakeTreeNode(FakeTreeNode? parent, string? tooltip)
    {
        public FakeTreeNode? Parent { get; } = parent;

        public string? Tooltip { get; } = tooltip;
    }

    private sealed class StubSection(string sectionId) : IGameSettingsSection
    {
        public string SectionId { get; } = sectionId;

        public string Title => SectionId;

        public int Order => 0;

        public bool IsDirty
        {
            get; private set;
        }

        public bool ConsumeCancelInput
        {
            get; set;
        }

        public bool FailApply
        {
            get; set;
        }

        public int ApplyCalls
        {
            get; private set;
        }

        public int RevertCalls
        {
            get; private set;
        }

        public event EventHandler? DirtyStateChanged;

        public void MarkDirty(bool dirty)
        {
            IsDirty = dirty;
            DirtyStateChanged?.Invoke(this, EventArgs.Empty);
        }

        public Control BuildContent(SettingsRowFactory rows) => throw new NotSupportedException();

        public void RefreshFromSource()
        {
        }

        public void RefreshLocalizedTexts()
        {
        }

        public bool HandleCancelInput() => ConsumeCancelInput;

        public Task ApplyAsync(CancellationToken cancellationToken = default)
        {
            ApplyCalls++;
            if (FailApply)
            {
                throw new InvalidOperationException("Simulated apply failure.");
            }

            MarkDirty(dirty: false);
            return Task.CompletedTask;
        }

        public Task RevertAsync(CancellationToken cancellationToken = default)
        {
            RevertCalls++;
            MarkDirty(dirty: false);
            return Task.CompletedTask;
        }

        public Task ResetToDefaultsAsync(CancellationToken cancellationToken = default)
        {
            MarkDirty(dirty: false);
            return Task.CompletedTask;
        }
    }
}
