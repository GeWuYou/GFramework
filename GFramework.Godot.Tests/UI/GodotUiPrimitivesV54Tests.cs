// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.Runtime;
using GFramework.Game.UI;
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
    private static readonly string[] ExpectedEvictedActiveToasts = ["high", "critical"];
    private static readonly string[] ExpectedShrunkActiveToasts = ["third"];
    private static readonly SampleFontRole[] ExpectedFontRoles = [SampleFontRole.Display, SampleFontRole.Mono];
    private static readonly string[] ExpectedGraphemes = ["A", "🚀", "e\u0301", "B"];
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

    private static readonly string[] ExpectedOpenRefreshOrder = ["localized", "refresh"];

    /// <summary>验证 <see cref="GodotSettingsShell.ExecuteOpenRefreshCore" /> 在打开时先刷新本地化选项再同步源数据，防止动态选项控件丢失已保存选中项。</summary>
    [Test]
    public void SettingsShell_OpenRefreshOrder_ShouldRefreshLocalizedTextsBeforeSyncingSourceValues()
    {
        using var controller = new SettingsShellController();
        var section = new DeferredOptionsStubSection("display", persistedOptionId: 2);
        controller.RegisterSection(section);

        GodotSettingsShell.ExecuteOpenRefreshCore(controller.RefreshLocalizedTexts, controller.RefreshAll);

        Assert.Multiple(() =>
        {
            Assert.That(section.CallOrder, Is.EqualTo(ExpectedOpenRefreshOrder));
            Assert.That(section.SelectedOptionId, Is.EqualTo(2));
            Assert.That(section.IsDirty, Is.False);
            Assert.That(controller.HasUnsavedChanges, Is.False);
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
        var (defaultLayer, defaultScrim, defaultDismiss) = GodotConfirmDialog.ResolveStandaloneOverlaySettings(options: null);

        defaults.StandaloneLayer = 220;
        defaults.StandaloneScrimColor = new Color(0.05f, 0.08f, 0.12f, 0.8f);
        defaults.DismissOnScrimClick = true;
        var clone = defaults.Clone();
        defaults.StandaloneLayer = 100;
        defaults.DismissOnScrimClick = false;

        var (customLayer, customScrim, customDismiss) = GodotConfirmDialog.ResolveStandaloneOverlaySettings(clone);
        Assert.Multiple(() =>
        {
            Assert.That(defaultLayer, Is.EqualTo(100));
            Assert.That(defaultScrim.A, Is.EqualTo(0.55f).Within(1e-4f));
            Assert.That(defaultDismiss, Is.False);
            Assert.That(customLayer, Is.EqualTo(220));
            Assert.That(customScrim.A, Is.EqualTo(0.8f).Within(1e-4f));
            Assert.That(customDismiss, Is.True);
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
        var fromNull = GodotTooltipOverlay.FindGlobalTooltipTarget<FakeTreeNode>(hovered: null, static n => n.Parent, static n => n.Tooltip);

        Assert.Multiple(() =>
        {
            Assert.That(anchor, Is.EqualTo(new Rect2(200f, 150f, 14f, 18f)));
            Assert.That(sanitized, Is.EqualTo(new Rect2(0f, 10f, 0f, 0f)));
            Assert.That(GodotTooltipOverlay.ShouldDismissTooltipOnInput(dismissOnInput: true, isVisible: true, isDismissingEvent: true), Is.True);
            Assert.That(GodotTooltipOverlay.ShouldDismissTooltipOnInput(dismissOnInput: false, isVisible: true, isDismissingEvent: true), Is.False);
            Assert.That(GodotTooltipOverlay.ShouldDismissTooltipOnInput(dismissOnInput: true, isVisible: false, isDismissingEvent: true), Is.False);
            Assert.That(GodotTooltipOverlay.ShouldDismissTooltipOnInput(dismissOnInput: true, isVisible: true, isDismissingEvent: false), Is.False);
            Assert.That(GodotTooltipOverlay.ShouldSuppressHoverForDragOrMouseHold(dismissWhileDragging: true, isGuiDragging: true, pressedMouseButtons: default), Is.True);
            Assert.That(GodotTooltipOverlay.ShouldSuppressHoverForDragOrMouseHold(dismissWhileDragging: true, isGuiDragging: false, pressedMouseButtons: MouseButtonMask.Left), Is.True);
            Assert.That(GodotTooltipOverlay.ShouldSuppressHoverForDragOrMouseHold(dismissWhileDragging: true, isGuiDragging: false, pressedMouseButtons: default), Is.False);
            Assert.That(GodotTooltipOverlay.ShouldSuppressHoverForDragOrMouseHold(dismissWhileDragging: false, isGuiDragging: true, pressedMouseButtons: MouseButtonMask.Left), Is.False);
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
            Assert.That(evictController.ActiveMessages.Select(static m => m.Text), Is.EqualTo(ExpectedEvictedActiveToasts));
            Assert.That(changeEvents, Is.GreaterThan(beforeShrink));
            Assert.Throws<ArgumentOutOfRangeException>(() => evictController.MaxVisible = 0);
            Assert.That(activeAfterShrink, Is.EqualTo(ExpectedShrunkActiveToasts));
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
            Assert.That(GodotUiThemeExtensions.TryParseHexColor(hex: null, out _), Is.False);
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
            Assert.That(requestedFontRoles, Is.EqualTo(ExpectedFontRoles));
            Assert.Throws<ArgumentException>(() => coordinator.RegisterThemeFontSizeProperty(" ", "bold_font_size", SampleSizeTier.Body));
            Assert.Throws<ArgumentException>(() => coordinator.RegisterThemeFontRole("Label", SampleFontRole.Regular, " "));
            Assert.Throws<ArgumentNullException>(() => coordinator.Inner.RegisterThemeSyncHook(null!));
        });

        // 编译期无歧义守卫：验证旧版位置参数 Apply(control, 16, null) 不与 ApplyWithFontProvider 冲突。
#pragma warning disable MA0003 // Deliberately verifies legacy positional null argument overload resolution.
        static void LegacyCall(GodotTextScaleCoordinator<SampleSizeTier, SampleTextPreset> inner, Control ctrl) =>
            inner.Apply(ctrl, 16, null);
#pragma warning restore MA0003
        static void ProviderCall(GodotTextScaleCoordinator<SampleSizeTier, SampleTextPreset> inner, Control ctrl) =>
            inner.ApplyWithFontProvider(ctrl, 16, fontProvider: null);
        Assert.Multiple(() =>
        {
            Assert.That((object?)(Action<GodotTextScaleCoordinator<SampleSizeTier, SampleTextPreset>, Control>)LegacyCall, Is.Not.Null);
            Assert.That((object?)(Action<GodotTextScaleCoordinator<SampleSizeTier, SampleTextPreset>, Control>)ProviderCall, Is.Not.Null);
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

    /// <summary>
    ///     验证 <see cref="GodotUiInputBridge.FocusPolicyModeTracker{TControl}" /> 在键鼠启动即禁用默认 <c>FocusMode.All</c> 按钮、
    ///     切入手柄时启用激活控件并跳过被覆盖的非激活视图、退出策略时精确恢复各控件原始焦点模式。
    /// </summary>
    [Test]
    public void FocusPolicyModeTracker_ShouldDisableAllButtonsOnKbmSkipInactiveAndRestoreOriginals()
    {
        var tracker = new GodotUiInputBridge.FocusPolicyModeTracker<FakeFocusableControl>();
        var normalButton = new FakeFocusableControl(Control.FocusModeEnum.All);
        var clickButton = new FakeFocusableControl(Control.FocusModeEnum.Click);
        var coveredButton = new FakeFocusableControl(Control.FocusModeEnum.None) { IsInInactiveView = true };

        tracker.ApplyKeyboardMouse(
            [normalButton, clickButton, coveredButton],
            static c => c.IsAlive,
            static c => c.IsInInactiveView,
            static c => c.FocusMode,
            static (c, mode) => c.FocusMode = mode);

        var kbmNormal = normalButton.FocusMode;
        var kbmClick = clickButton.FocusMode;
        var kbmCovered = coveredButton.FocusMode;

        tracker.ApplyGamepad(
            [normalButton, clickButton, coveredButton],
            static c => c.IsAlive,
            static c => c.IsInInactiveView,
            static c => c.FocusMode,
            static (c, mode) => c.FocusMode = mode);

        var padNormal = normalButton.FocusMode;
        var padCovered = coveredButton.FocusMode;

        tracker.ApplyKeyboardMouse(
            [normalButton, clickButton],
            static c => c.IsAlive,
            static c => c.IsInInactiveView,
            static c => c.FocusMode,
            static (c, mode) => c.FocusMode = mode);
        var kbmAfterReturn = normalButton.FocusMode;

        tracker.RestoreAll(
            static c => c.IsAlive,
            static c => c.IsInInactiveView,
            static (c, mode) => c.FocusMode = mode);

        Assert.Multiple(() =>
        {
            Assert.That(kbmNormal, Is.EqualTo(Control.FocusModeEnum.None));
            Assert.That(kbmClick, Is.EqualTo(Control.FocusModeEnum.None));
            Assert.That(kbmCovered, Is.EqualTo(Control.FocusModeEnum.None));
            Assert.That(padNormal, Is.EqualTo(Control.FocusModeEnum.All));
            Assert.That(padCovered, Is.EqualTo(Control.FocusModeEnum.None));
            Assert.That(kbmAfterReturn, Is.EqualTo(Control.FocusModeEnum.None));
            Assert.That(normalButton.FocusMode, Is.EqualTo(Control.FocusModeEnum.All));
            Assert.That(clickButton.FocusMode, Is.EqualTo(Control.FocusModeEnum.Click));
            Assert.That(tracker.TrackedCount, Is.Zero);
        });
    }

    /// <summary>验证手柄模式下 <see cref="GodotUiInputBridge.FocusPolicyModeTracker{TControl}.ApplyGamepad" /> 也会清理失效控件，防止纯手柄会话内存滞留。</summary>
    [Test]
    public void FocusPolicyModeTracker_ApplyGamepad_ShouldPruneDeadControls()
    {
        var tracker = new GodotUiInputBridge.FocusPolicyModeTracker<FakeFocusableControl>();
        var staying = new FakeFocusableControl(Control.FocusModeEnum.All);
        var closedViewButton = new FakeFocusableControl(Control.FocusModeEnum.All);

        tracker.ApplyGamepad(
            [staying, closedViewButton],
            static c => c.IsAlive,
            static c => c.IsInInactiveView,
            static c => c.FocusMode,
            static (c, mode) => c.FocusMode = mode);

        var countWhileAlive = tracker.TrackedCount;
        closedViewButton.IsAlive = false;

        tracker.ApplyGamepad(
            [staying],
            static c => c.IsAlive,
            static c => c.IsInInactiveView,
            static c => c.FocusMode,
            static (c, mode) => c.FocusMode = mode);

        Assert.Multiple(() =>
        {
            Assert.That(countWhileAlive, Is.EqualTo(2));
            Assert.That(tracker.TrackedCount, Is.EqualTo(1));
        });
    }

    /// <summary>验证 <see cref="GodotUiRoot.SelectActiveFocusRoot{TControl}" /> 锁定最顶层激活模态并排除被覆盖的非激活视图。</summary>
    [Test]
    public void GodotUiRoot_SelectActiveFocusRoot_ShouldPreferTopActiveModalAndIgnoreInactiveViews()
    {
        var basePage = new object();
        var modalDialog = new object();
        var hiddenModal = new object();

        var selectedModal = GodotUiRoot.SelectActiveFocusRoot([
            (basePage, IsModal: false, IsActive: false, IsVisible: true, Layer: 0, Order: 1L),
            (modalDialog, IsModal: true, IsActive: true, IsVisible: true, Layer: 10, Order: 2L),
            (hiddenModal, IsModal: true, IsActive: true, IsVisible: false, Layer: 20, Order: 3L),
        ]);
        var selectedNone = GodotUiRoot.SelectActiveFocusRoot([
            (basePage, IsModal: false, IsActive: false, IsVisible: true, Layer: 0, Order: 1L),
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(selectedModal, Is.SameAs(modalDialog));
            Assert.That(selectedNone, Is.Null);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotSettingsShell.SettingsShellCloseCoordinator" /> 在取消动作内将未保存确认解耦至
    ///     <see cref="UiService" /> 队列外部，使确认回调可安全调用 <see cref="IUiService.ShowDialogAsync{TResult}" /> 而不触发重入异常。
    /// </summary>
    [Test]
    public async Task SettingsShellCloseCoordinator_ShouldDecoupleConfirmDialogOutsideUiServiceQueue()
    {
        using var shellController = new SettingsShellController();
        var section = new StubSection("audio");
        shellController.RegisterSection(section);
        section.MarkDirty(dirty: true);

        var closeCoordinator = new GodotSettingsShell.SettingsShellCloseCoordinator();
        var closeRequestedCount = 0;
        Func<CancellationToken, Task<bool>>? scheduledDetached = null;

        var confirmRoute = new UiDialogRoute<bool>("confirm_unsaved", new UiRouteOptions { Kind = UiRouteKind.Window, Modal = true, AllowBack = true });
        var settingsRoute = new UiRoute<string>("settings", new UiRouteOptions { Kind = UiRouteKind.Window, Modal = true, CapturedActions = UiInputActionMask.Cancel });
        var dialogOpened = new TaskCompletionSource<UiDialogContext<bool>>(TaskCreationOptions.RunContinuationsAsynchronously);
        IUiService? serviceRef = null;

        var registry = new UiRegistry()
            .Register(confirmRoute, (ctx, _) =>
            {
                dialogOpened.TrySetResult(ctx);
                return Task.FromResult<IUiView>(new StubPlainView());
            })
            .Register(settingsRoute, (_, _, _) => Task.FromResult<IUiView>(new StubActionView(
                action => action == UiInputAction.Cancel
                    ? closeCoordinator.HandleCancelActionAsync(
                        shellController,
                        revertUnsavedChangesOnCancel: true,
                        async () =>
                        {
                            var decision = await serviceRef!.ShowDialogAsync(confirmRoute).ConfigureAwait(false);
                            return decision.Accepted && decision.Value ? SettingsCloseDecision.SaveAndClose : SettingsCloseDecision.Cancel;
                        },
                        () => closeRequestedCount++,
                        detached => scheduledDetached = detached)
                    : Task.FromResult(false))));

        await using var uiService = new UiService(registry, new StubUiHost(), new InlineGameDispatcher());
        serviceRef = uiService;
        _ = await uiService.ShowAsync(settingsRoute, "open").ConfigureAwait(false);

        var cancelConsumed = await uiService.DispatchActionAsync(UiInputAction.Cancel).ConfigureAwait(false);
        Assert.That(cancelConsumed, Is.True);
        Assert.That((object?)scheduledDetached, Is.Not.Null);

        var detachedTask = scheduledDetached!(CancellationToken.None);
        var activeDialogContext = await dialogOpened.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        await activeDialogContext.CompleteAsync(result: true).ConfigureAwait(false);
        var closeAllowed = await detachedTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(closeAllowed, Is.True);
            Assert.That(closeRequestedCount, Is.EqualTo(1));
            Assert.That(section.ApplyCalls, Is.EqualTo(1));
            Assert.That(closeCoordinator.IsCloseConfirmationPending, Is.False);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotSettingsShell.SettingsShellCloseCoordinator" /> 对并发关闭请求去重共享唯一在途确认任务，
    ///     并在确认期间忽略重复 Cancel 输入。
    /// </summary>
    [Test]
    public async Task SettingsShellCloseCoordinator_ShouldDeduplicateConcurrentCloseRequestsAndIgnoreRepeatCancel()
    {
        using var shellController = new SettingsShellController();
        var section = new StubSection("audio");
        shellController.RegisterSection(section);
        section.MarkDirty(dirty: true);

        var closeCoordinator = new GodotSettingsShell.SettingsShellCloseCoordinator();
        var confirmGate = new TaskCompletionSource<SettingsCloseDecision>(TaskCreationOptions.RunContinuationsAsynchronously);
        var confirmCalls = 0;
        var closeRequestedCount = 0;

        var firstRequest = closeCoordinator.RequestCloseAsync(
            shellController,
            revertUnsavedChangesOnCancel: true,
            () =>
            {
                confirmCalls++;
                return confirmGate.Task;
            },
            () => closeRequestedCount++,
            CancellationToken.None);

        var duplicateRequest = closeCoordinator.RequestCloseAsync(
            shellController,
            revertUnsavedChangesOnCancel: true,
            () =>
            {
                confirmCalls++;
                return Task.FromResult(SettingsCloseDecision.DiscardAndClose);
            },
            () => closeRequestedCount++,
            CancellationToken.None);

        var repeatCancelConsumed = await closeCoordinator.HandleCancelActionAsync(
            shellController,
            revertUnsavedChangesOnCancel: true,
            () => Task.FromResult(SettingsCloseDecision.DiscardAndClose),
            () => closeRequestedCount++,
            _ => Assert.Fail("Duplicate close must not be scheduled while confirmation is pending.")).ConfigureAwait(false);

        confirmGate.TrySetResult(SettingsCloseDecision.SaveAndClose);
        var firstAllowed = await firstRequest.ConfigureAwait(false);
        var duplicateAllowed = await duplicateRequest.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(duplicateRequest, Is.SameAs(firstRequest));
            Assert.That(repeatCancelConsumed, Is.True);
            Assert.That(firstAllowed, Is.True);
            Assert.That(duplicateAllowed, Is.True);
            Assert.That(confirmCalls, Is.EqualTo(1));
            Assert.That(closeRequestedCount, Is.EqualTo(1));
            Assert.That(section.ApplyCalls, Is.EqualTo(1));
            Assert.That(closeCoordinator.IsCloseConfirmationPending, Is.False);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotSettingsShell.SettingsShellCloseCoordinator.CancelPendingClose" /> 允许宿主在确认框打开时
    ///     立即通过 <see cref="IUiService.CloseByRouteKeyAsync" /> 关闭设置界面而不死锁，并丢弃后续过时确认决策。
    /// </summary>
    [Test]
    public async Task SettingsShellCloseCoordinator_CancelPendingClose_ShouldUnblockHostCloseAndIgnoreLateDecision()
    {
        using var shellController = new SettingsShellController();
        var section = new StubSection("audio");
        shellController.RegisterSection(section);
        section.MarkDirty(dirty: true);

        var closeCoordinator = new GodotSettingsShell.SettingsShellCloseCoordinator();
        var confirmGate = new TaskCompletionSource<SettingsCloseDecision>(TaskCreationOptions.RunContinuationsAsynchronously);
        var closeRequestedCount = 0;

        var settingsRoute = new UiRoute<string>("settings", new UiRouteOptions { Kind = UiRouteKind.Window, Modal = true });
        var registry = new UiRegistry().Register(settingsRoute, (_, _, _) =>
            Task.FromResult<IUiView>(new StubCloseCallbackView(closeCoordinator.CancelPendingClose)));

        await using var uiService = new UiService(registry, new StubUiHost(), new InlineGameDispatcher());
        _ = await uiService.ShowAsync(settingsRoute, "open").ConfigureAwait(false);

        var pendingClose = closeCoordinator.RequestCloseAsync(
            shellController,
            revertUnsavedChangesOnCancel: true,
            () => confirmGate.Task,
            () => closeRequestedCount++,
            CancellationToken.None);

        var hostClose = await uiService.CloseByRouteKeyAsync("settings").WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        confirmGate.TrySetResult(SettingsCloseDecision.SaveAndClose);
        var lateResult = await pendingClose.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(hostClose.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(lateResult, Is.False);
            Assert.That(section.ApplyCalls, Is.Zero);
            Assert.That(closeRequestedCount, Is.Zero);
            Assert.That(closeCoordinator.IsCloseConfirmationPending, Is.False);
        });
    }

    /// <summary>
    ///     验证脏状态下 <see cref="GodotSettingsShell.SettingsShellCloseCoordinator.HandleCancelActionAsync" />
    ///     仅派发一次 <c>HandleCancelInput</c> 与 <c>CancelRequested</c>，不在延迟确认路径中二次触发。
    /// </summary>
    [Test]
    public async Task SettingsShellCloseCoordinator_HandleCancelAction_ShouldInvokeCancelInputExactlyOnce()
    {
        using var shellController = new SettingsShellController();
        var section = new StubSection("audio");
        shellController.RegisterSection(section);
        section.MarkDirty(dirty: true);

        var cancelRequestedEvents = 0;
        shellController.CancelRequested += (_, _) => cancelRequestedEvents++;

        var closeCoordinator = new GodotSettingsShell.SettingsShellCloseCoordinator();
        Func<CancellationToken, Task<bool>>? scheduled = null;
        var closeRequestedCount = 0;

        var consumed = await closeCoordinator.HandleCancelActionAsync(
            shellController,
            revertUnsavedChangesOnCancel: true,
            () => Task.FromResult(SettingsCloseDecision.SaveAndClose),
            () => closeRequestedCount++,
            detached => scheduled = detached).ConfigureAwait(false);

        var closeAllowed = await scheduled!(CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(consumed, Is.True);
            Assert.That(closeAllowed, Is.True);
            Assert.That(section.HandleCancelCalls, Is.EqualTo(1));
            Assert.That(cancelRequestedEvents, Is.EqualTo(1));
            Assert.That(closeRequestedCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotSettingsShell.SettingsShellCloseCoordinator" /> 将关闭确认后的保存工作纳入
    ///     <see cref="GodotSettingsShell.SettingsShellOperationTracker" />，宿主中途关闭时先取消令牌并等待保存完全收尾后再返回；
    ///     同时验证普通操作被取消后，重新开启会话会分配全新的未取消操作令牌。
    /// </summary>
    [Test]
    public async Task SettingsShellOperationTracker_CancelAndDrainAndReopen_ShouldTrackCloseSaveCancelInFlightAndRefreshToken()
    {
        using var shellController = new SettingsShellController();
        var applyStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var applyRelease = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var applySawCancel = false;
        var section = new StubSection("audio")
        {
            OnApplyAsync = async ct =>
            {
                applyStarted.TrySetResult();
                await using (ct.Register(() => applySawCancel = true).ConfigureAwait(false))
                {
                    await applyRelease.Task.ConfigureAwait(false);
                }

                ct.ThrowIfCancellationRequested();
            },
        };
        shellController.RegisterSection(section);
        section.MarkDirty(dirty: true);

        using var operations = new GodotSettingsShell.SettingsShellOperationTracker();
        operations.BeginSession();
        var closeCoordinator = new GodotSettingsShell.SettingsShellCloseCoordinator();
        var closeRequestedCount = 0;
        var closeTask = closeCoordinator.RequestCloseAsync(
            shellController,
            revertUnsavedChangesOnCancel: true,
            () => Task.FromResult(SettingsCloseDecision.SaveAndClose),
            () => closeRequestedCount++,
            CancellationToken.None,
            (work, ct) => operations.TrackAsync(work, ct));

        await applyStarted.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        closeCoordinator.CancelPendingClose();
        var drainTask = operations.CancelAndDrainAsync();
        var drainedBeforeApplyFinished = drainTask.IsCompleted;
        applyRelease.TrySetResult();
        await drainTask.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        var closeAllowed = await closeTask.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        operations.BeginSession();
        var reopenedTokenCancelled = await operations.TrackAsync(
            static ct => Task.FromResult(ct.IsCancellationRequested)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(applySawCancel, Is.True);
            Assert.That(drainedBeforeApplyFinished, Is.False);
            Assert.That(closeAllowed, Is.False);
            Assert.That(closeRequestedCount, Is.Zero);
            Assert.That(reopenedTokenCancelled, Is.False);
        });
    }

    /// <summary>
    ///     验证传统不接收取消令牌且永不完成的确认回调在调用 <see cref="GodotSettingsShell.SettingsShellCloseCoordinator.CancelPendingClose" /> 后
    ///     立即解除等待、允许重开后的新一轮关闭正常完成，并隔离旧回调晚到结果。
    /// </summary>
    [Test]
    public async Task SettingsShellCloseCoordinator_CancelPendingClose_ShouldUnblockHangingConfirmAndAllowReopenedClose()
    {
        using var shellController = new SettingsShellController();
        var section = new StubSection("audio");
        shellController.RegisterSection(section);
        section.MarkDirty(dirty: true);

        var closeCoordinator = new GodotSettingsShell.SettingsShellCloseCoordinator();
        var hangingConfirm = new TaskCompletionSource<SettingsCloseDecision>(TaskCreationOptions.RunContinuationsAsynchronously);
        var closeRequestedCount = 0;

        var firstClose = closeCoordinator.RequestCloseAsync(
            shellController,
            revertUnsavedChangesOnCancel: true,
            () => hangingConfirm.Task,
            () => closeRequestedCount++,
            CancellationToken.None);

        closeCoordinator.CancelPendingClose();
        var firstResult = await firstClose.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        var reopenedResult = await closeCoordinator.RequestCloseAsync(
            shellController,
            revertUnsavedChangesOnCancel: true,
            () => Task.FromResult(SettingsCloseDecision.DiscardAndClose),
            () => closeRequestedCount++,
            CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        hangingConfirm.TrySetResult(SettingsCloseDecision.SaveAndClose);

        Assert.Multiple(() =>
        {
            Assert.That(firstResult, Is.False);
            Assert.That(reopenedResult, Is.True);
            Assert.That(section.ApplyCalls, Is.Zero);
            Assert.That(section.RevertCalls, Is.EqualTo(1));
            Assert.That(closeRequestedCount, Is.EqualTo(1));
        });
    }

    /// <summary>验证 <see cref="GodotInputGlyphResolver" /> 支持统一 <see cref="ControllerGlyphFamily" /> 无弃用注册与解析重载。</summary>
    [Test]
    public void InputGlyphResolver_ControllerGlyphFamilyOverloads_ShouldResolveWithoutObsoleteTypes()
    {
        var resolver = new GodotInputGlyphResolver()
            .RegisterGlyph("ui_accept", ControllerGlyphFamily.PlayStation, "ps.cross")
            .RegisterGlyph("ui_accept", ControllerGlyphFamily.Nintendo, "nintendo.b")
            .RegisterDefaultGlyph("ui_accept", "kbm.enter");

        Assert.Multiple(() =>
        {
            Assert.That(resolver.ResolveGlyphKey("ui_accept", ControllerGlyphFamily.PlayStation), Is.EqualTo("ps.cross"));
            Assert.That(resolver.ResolveGlyphKey("ui_accept", ControllerGlyphFamily.Nintendo), Is.EqualTo("nintendo.b"));
            Assert.That(resolver.ResolveGlyphKey("ui_accept", ControllerGlyphFamily.Xbox), Is.EqualTo("kbm.enter"));
        });
    }

    /// <summary>
    ///     验证注册统一 <see cref="ControllerGlyphFamily.Xbox" /> 图标键后，Steam Deck 与通用手柄自动回退复用 Xbox 图标键，
    ///     同时保留对旧版显式家族覆写的最高优先级。
    /// </summary>
    [Test]
    public void InputGlyphResolver_SteamDeckAndGenericGamepad_ShouldFallbackToXboxAndPreserveLegacyOverride()
    {
#pragma warning disable GF_GODOT_0618 // Verifies compatibility fallback for legacy SteamDeck and GenericGamepad families.
        var controller = new GodotUiInputBridgeController();
        controller.GlyphResolver
            .RegisterDefaultGlyph("ui_accept", "kbm.enter")
            .RegisterGlyph("ui_accept", ControllerGlyphFamily.Xbox, "xbox.a");

        _ = controller.ProcessGamepadAxisMotion(0, 0.8f, "Steam Virtual Gamepad");
        var steamDeckViaBridge = controller.ResolveGlyphKey("ui_accept");
        var steamDeckDirect = controller.GlyphResolver.ResolveGlyphKey("ui_accept", GodotControllerFamily.SteamDeck);
        var genericDirect = controller.GlyphResolver.ResolveGlyphKey("ui_accept", GodotControllerFamily.GenericGamepad);
        var kbmDirect = controller.GlyphResolver.ResolveGlyphKey("ui_accept", GodotControllerFamily.KeyboardMouse);

        controller.GlyphResolver.RegisterGlyph("ui_accept", GodotControllerFamily.SteamDeck, "deck.a");
        var steamDeckExplicit = controller.GlyphResolver.ResolveGlyphKey("ui_accept", GodotControllerFamily.SteamDeck);
        var genericStillXbox = controller.GlyphResolver.ResolveGlyphKey("ui_accept", GodotControllerFamily.GenericGamepad);
#pragma warning restore GF_GODOT_0618

        Assert.Multiple(() =>
        {
            Assert.That(steamDeckViaBridge, Is.EqualTo("xbox.a"));
            Assert.That(steamDeckDirect, Is.EqualTo("xbox.a"));
            Assert.That(genericDirect, Is.EqualTo("xbox.a"));
            Assert.That(kbmDirect, Is.EqualTo("kbm.enter"));
            Assert.That(steamDeckExplicit, Is.EqualTo("deck.a"));
            Assert.That(genericStillXbox, Is.EqualTo("xbox.a"));
        });
    }

    /// <summary>验证从键鼠切换到默认 Xbox 手柄时，<see cref="GodotUiInputBridgeController.DeviceChanged" /> 回调内立即解析出 Xbox 图标键。</summary>
    [Test]
    public void UiInputBridgeController_DeviceChangedToXbox_ShouldResolveGamepadGlyphImmediately()
    {
        var controller = new GodotUiInputBridgeController();
        controller.GlyphResolver
            .RegisterDefaultGlyph("ui_accept", "kbm.enter")
            .RegisterGlyph("ui_accept", ControllerGlyphFamily.Xbox, "xbox.a");

        string? glyphObservedInEvent = null;
        controller.DeviceChanged += (_, _) => glyphObservedInEvent = controller.ResolveGlyphKey("ui_accept");

        var switched = controller.ProcessGamepadAxisMotion(0, 0.8f, "Xbox Series X Controller");

        Assert.Multiple(() =>
        {
            Assert.That(switched, Is.True);
            Assert.That(glyphObservedInEvent, Is.EqualTo("xbox.a"));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotUiRegistrationExtensions.MountExternalControlCoreAsync{TControl}" />
    ///     在修改可见性前拦截同一控件的重复挂载，并在守卫拒绝或卸载后立即释放独占占位。
    /// </summary>
    [Test]
    public async Task MountExternalControlCoreAsync_ShouldRejectDuplicateBeforeTouchingVisibilityAndReleaseOnExit()
    {
        var registry = new GodotUiRegistrationExtensions.MountedControlRegistry<object>();
        var control = new object();
        var visible = true;
        var touchedOnDuplicate = false;

        var firstHandle = await GodotUiRegistrationExtensions.MountExternalControlCoreAsync(
            registry,
            control,
            () => visible,
            v => visible = v,
            ownsControl: false,
            _ => (Task.FromResult<IAsyncDisposable>(new NoOpDisposable()), static () => true)).ConfigureAwait(false);

        _ = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            GodotUiRegistrationExtensions.MountExternalControlCoreAsync(
                registry,
                control,
                () =>
                {
                    touchedOnDuplicate = true;
                    return visible;
                },
                v =>
                {
                    touchedOnDuplicate = true;
                    visible = v;
                },
                ownsControl: false,
                _ => (Task.FromResult<IAsyncDisposable>(new NoOpDisposable()), static () => true))).ConfigureAwait(false);

        await firstHandle.DisposeAsync().ConfigureAwait(false);
        var mountedAfterDispose = registry.IsMounted(control);

        // 守卫拒绝挂载（didOpen == false）应立即释放占位，不阻塞后续重试挂载。
        _ = await GodotUiRegistrationExtensions.MountExternalControlCoreAsync(
            registry,
            control,
            () => visible,
            v => visible = v,
            ownsControl: false,
            _ => (Task.FromResult<IAsyncDisposable>(new NoOpDisposable()), static () => false)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(touchedOnDuplicate, Is.False);
            Assert.That(visible, Is.True);
            Assert.That(mountedAfterDispose, Is.False);
            Assert.That(registry.IsMounted(control), Is.False);
        });
    }

    /// <summary>验证 <see cref="GodotUiInputBridge.ScrollTrackingLeaseRegistry{TScroll}" /> 在滚动容器离树时自动移除并释放句柄，重新入树后可重新挂接。</summary>
    [Test]
    public void ScrollTrackingLeaseRegistry_ShouldEvictOnTreeExitingAndAllowReattach()
    {
        var registry = new GodotUiInputBridge.ScrollTrackingLeaseRegistry<object>();
        var scroll = new object();
        var attachCount = 0;
        var disposeCount = 0;
        Action? exitSignal = null;

        var firstAttached = registry.TryAttach(
            scroll,
            _ =>
            {
                attachCount++;
                return new CallbackSyncDisposable(() => disposeCount++);
            },
            (_, cb) => exitSignal += cb,
            (_, cb) => exitSignal -= cb);
        var duplicateAttached = registry.TryAttach(
            scroll,
            _ => new CallbackSyncDisposable(() => disposeCount++),
            (_, cb) => exitSignal += cb,
            (_, cb) => exitSignal -= cb);

        exitSignal?.Invoke();
        var countAfterExit = registry.Count;

        var reattached = registry.TryAttach(
            scroll,
            _ =>
            {
                attachCount++;
                return new CallbackSyncDisposable(() => disposeCount++);
            },
            (_, cb) => exitSignal += cb,
            (_, cb) => exitSignal -= cb);
        registry.DisposeAll();

        Assert.Multiple(() =>
        {
            Assert.That(firstAttached, Is.True);
            Assert.That(duplicateAttached, Is.False);
            Assert.That(countAfterExit, Is.Zero);
            Assert.That(reattached, Is.True);
            Assert.That(attachCount, Is.EqualTo(2));
            Assert.That(disposeCount, Is.EqualTo(2));
            Assert.That(registry.Count, Is.Zero);
            Assert.That((object?)exitSignal, Is.Null);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotTooltipOverlay.NativeTooltipPopupSuppressor{TPopup}" /> 以非破坏方式隐藏原生 <c>TooltipPanel</c> 弹窗，
    ///     全程不改写控件 <c>TooltipText</c>，从而实时响应悬停期间的动态更新与清空，且离树/停用时完整解绑。
    /// </summary>
    [Test]
    public void NativeTooltipPopupSuppressor_ShouldHideNativePopupWithoutMutatingTooltipTextAndRespectClear()
    {
        var suppressor = new GodotTooltipOverlay.NativeTooltipPopupSuppressor<FakePopupPanel>();
        var existingTip = new FakePopupPanel("TooltipPanel", visible: true);
        var regularPopup = new FakePopupPanel("MenuPopup", visible: true);
        var lateTip = new FakePopupPanel(themeVariation: string.Empty, visible: false);

        suppressor.Activate(
            [existingTip, regularPopup],
            static p => p.Visible && string.Equals(p.ThemeTypeVariation, "TooltipPanel", StringComparison.Ordinal),
            static p => p.Hide(),
            static (p, cb) => p.SubscribeVisibility(cb),
            static (p, cb) => p.UnsubscribeVisibility(cb),
            static (p, cb) => p.SubscribeExit(cb),
            static (p, cb) => p.UnsubscribeExit(cb));

        suppressor.TrackCandidate(
            lateTip,
            static p => p.Visible && string.Equals(p.ThemeTypeVariation, "TooltipPanel", StringComparison.Ordinal),
            static p => p.Hide(),
            static (p, cb) => p.SubscribeVisibility(cb),
            static (p, cb) => p.UnsubscribeVisibility(cb),
            static (p, cb) => p.SubscribeExit(cb),
            static (p, cb) => p.UnsubscribeExit(cb));

        lateTip.ThemeTypeVariation = "TooltipPanel";
        lateTip.Show();
        var lateTipHiddenOnShow = !lateTip.Visible;
        lateTip.SimulateExitTree();

        var control = new FakeTooltipControl("Fireball");
        var initialTip = GodotTooltipOverlay.FindGlobalTooltipTarget(control, static _ => null, static c => c.TooltipText);
        control.TooltipText = "Fireball Lv.2";
        var updatedTip = GodotTooltipOverlay.FindGlobalTooltipTarget(control, static _ => null, static c => c.TooltipText);
        control.TooltipText = string.Empty;
        var clearedTip = GodotTooltipOverlay.FindGlobalTooltipTarget(control, static _ => null, static c => c.TooltipText);

        suppressor.Deactivate();
        existingTip.Show();

        Assert.Multiple(() =>
        {
            Assert.That(existingTip.HideCalls, Is.EqualTo(1));
            Assert.That(regularPopup.Visible, Is.True);
            Assert.That(lateTipHiddenOnShow, Is.True);
            Assert.That(lateTip.HasListeners, Is.False);
            Assert.That(suppressor.TrackedCount, Is.Zero);
            Assert.That(existingTip.Visible, Is.True);
            Assert.That(existingTip.HasListeners, Is.False);
            Assert.That(initialTip.Text, Is.EqualTo("Fireball"));
            Assert.That(updatedTip.Text, Is.EqualTo("Fireball Lv.2"));
            Assert.That(clearedTip.Target, Is.Null);
            Assert.That(control.TooltipText, Is.Empty);
        });
    }

    /// <summary>
    ///     验证退出 <see cref="UiFocusPolicy.GamepadOnly" /> 时，被模态覆盖的控件不会被提前启用且原始焦点模式不会被丢弃：
    ///     支持移交至非激活 <see cref="GodotUiView" /> 恢复缓存，或在未移交时保留至覆盖解除后恢复。
    /// </summary>
    [Test]
    public void FocusPolicyModeTracker_RestoreAll_ShouldRetainOrHandoffCoveredControlsUntilModalCloses()
    {
        var tracker = new GodotUiInputBridge.FocusPolicyModeTracker<FakeFocusableControl>();
        var retainedCovered = new FakeFocusableControl(Control.FocusModeEnum.All);
        var handedOffStop = new FakeFocusableControl(Control.FocusModeEnum.All);
        var handedOffIgnore = new FakeFocusableControl(Control.FocusModeEnum.All);

        tracker.ApplyKeyboardMouse(
            [retainedCovered, handedOffStop, handedOffIgnore],
            static c => c.IsAlive,
            static c => c.IsInInactiveView,
            static c => c.FocusMode,
            static (c, mode) => c.FocusMode = mode);

        retainedCovered.IsInInactiveView = true;
        handedOffStop.IsInInactiveView = true;
        handedOffIgnore.IsInInactiveView = true;

        var viewInputCache = new Dictionary<FakeFocusableControl, (Control.MouseFilterEnum Mouse, Control.FocusModeEnum Focus)>
        {
            [handedOffStop] = (Control.MouseFilterEnum.Stop, Control.FocusModeEnum.None),
        };

        tracker.RestoreAll(
            static c => c.IsAlive,
            static c => c.IsInInactiveView,
            static (c, mode) => c.FocusMode = mode,
            (ctrl, original) => (ReferenceEquals(ctrl, handedOffStop) || ReferenceEquals(ctrl, handedOffIgnore))
                && GodotUiView.UpdateSavedFocusMode(viewInputCache, ctrl, Control.MouseFilterEnum.Ignore, original));

        var stillNoneWhileCovered = retainedCovered.FocusMode == Control.FocusModeEnum.None
            && handedOffStop.FocusMode == Control.FocusModeEnum.None
            && handedOffIgnore.FocusMode == Control.FocusModeEnum.None;
        var pendingAfterHandoff = tracker.TrackedCount;

        retainedCovered.IsInInactiveView = false;
        tracker.RestoreAll(
            static c => c.IsAlive,
            static c => c.IsInInactiveView,
            static (c, mode) => c.FocusMode = mode);

        Assert.Multiple(() =>
        {
            Assert.That(stillNoneWhileCovered, Is.True);
            Assert.That(pendingAfterHandoff, Is.EqualTo(1));
            Assert.That(viewInputCache[handedOffStop], Is.EqualTo((Control.MouseFilterEnum.Stop, Control.FocusModeEnum.All)));
            Assert.That(viewInputCache[handedOffIgnore], Is.EqualTo((Control.MouseFilterEnum.Ignore, Control.FocusModeEnum.All)));
            Assert.That(retainedCovered.FocusMode, Is.EqualTo(Control.FocusModeEnum.All));
            Assert.That(tracker.TrackedCount, Is.Zero);
        });
    }

    /// <summary>验证 <see cref="TechStackSplashCanvas" /> 按完整字素簇拆分（不破坏代理项对/组合音标），零字距时单次整段测量。</summary>
    [Test]
    public void TechStackSplashCanvas_TrackedText_ShouldPreserveGraphemeClustersAndSingleRunWhenZeroTracking()
    {
        const string sample = "A🚀e\u0301B";
        var elements = TechStackSplashCanvas.SplitTextElements(sample);

        var singleRunSegments = new List<string>();
        var zeroTrackingWidth = TechStackSplashCanvas.ComputeTrackedWidth(
            sample,
            tracking: 0f,
            seg =>
            {
                singleRunSegments.Add(seg);
                return 40f;
            });

        var trackedSegments = new List<string>();
        var trackedWidth = TechStackSplashCanvas.ComputeTrackedWidth(
            sample,
            tracking: 4f,
            seg =>
            {
                trackedSegments.Add(seg);
                return 10f;
            });

        Assert.Multiple(() =>
        {
            Assert.That(elements, Is.EqualTo(ExpectedGraphemes));
            Assert.That(singleRunSegments, Has.Count.EqualTo(1));
            Assert.That(singleRunSegments[0], Is.EqualTo(sample));
            Assert.That(zeroTrackingWidth, Is.EqualTo(40f).Within(1e-5f));
            Assert.That(trackedSegments, Is.EqualTo(ExpectedGraphemes));
            Assert.That(trackedWidth, Is.EqualTo(52f).Within(1e-5f));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotUiRegistrationExtensions.MountExternalViewWithVisibilityGuardAsync" />
    ///     在挂载被拒绝或取消时不提前隐藏控件，在非托管挂载中途抛错时恢复原始可见状态。
    /// </summary>
    [Test]
    public async Task MountExternalViewWithVisibilityGuardAsync_ShouldPreserveVisibilityOnRejectionAndRestoreOnFailure()
    {
        var visible = true;
        var handle = await GodotUiRegistrationExtensions.MountExternalViewWithVisibilityGuardAsync(
            () => visible,
            v => visible = v,
            ownsControl: false,
            () => Task.FromResult<IAsyncDisposable>(new NoOpDisposable())).ConfigureAwait(false);
        await handle.DisposeAsync().ConfigureAwait(false);
        var visibleAfterNoOp = visible;

        _ = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            GodotUiRegistrationExtensions.MountExternalViewWithVisibilityGuardAsync(
                () => visible,
                v => visible = v,
                ownsControl: false,
                () =>
                {
                    visible = false;
                    return Task.FromException<IAsyncDisposable>(new InvalidOperationException("Mid-open failure"));
                })).ConfigureAwait(false);
        var restoredForNonOwned = visible;

        var ownedVisible = true;
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            GodotUiRegistrationExtensions.MountExternalViewWithVisibilityGuardAsync(
                () => ownedVisible,
                v => ownedVisible = v,
                ownsControl: true,
                () =>
                {
                    ownedVisible = false;
                    return Task.FromException<IAsyncDisposable>(new InvalidOperationException("Mid-open failure"));
                })).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(visibleAfterNoOp, Is.True);
            Assert.That(restoredForNonOwned, Is.True);
            Assert.That(ownedVisible, Is.False);
        });
    }

    private sealed class FakeFocusableControl(Control.FocusModeEnum focusMode)
    {
        public Control.FocusModeEnum FocusMode { get; set; } = focusMode;

        public bool IsAlive { get; set; } = true;

        public bool IsInInactiveView
        {
            get; set;
        }
    }

    private sealed class StubPlainView : IUiView
    {
        public bool IsAlive => true;

        public Task OpenAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task CloseAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void SetVisible(bool visible)
        {
        }

        public void SetActive(bool active)
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class StubActionView(Func<UiInputAction, Task<bool>> onAction) : IUiView, IUiActionTarget
    {
        public bool IsAlive => true;

        public Task OpenAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task CloseAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void SetVisible(bool visible)
        {
        }

        public void SetActive(bool active)
        {
        }

        public Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken = default) =>
            onAction(action);

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class StubUiHost : IUiHost
    {
        public void Attach(IUiView view, int layer, long order)
        {
        }

        public void Detach(IUiView view)
        {
        }

        public object? CaptureFocus() => null;

        public void Focus(IUiView view)
        {
        }

        public void RestoreFocus(object? bookmark)
        {
        }
    }

    private sealed class NoOpDisposable : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeTooltipControl(string tooltipText)
    {
        public string TooltipText { get; set; } = tooltipText;
    }

    private sealed class FakePopupPanel(string themeVariation, bool visible)
    {
        private Action? _visibilityChanged;
        private Action? _treeExiting;

        public string ThemeTypeVariation { get; set; } = themeVariation;

        public bool Visible { get; private set; } = visible;

        public int HideCalls
        {
            get; private set;
        }

        public bool HasListeners => _visibilityChanged is not null || _treeExiting is not null;

        public void SubscribeVisibility(Action callback) => _visibilityChanged += callback;

        public void UnsubscribeVisibility(Action callback) => _visibilityChanged -= callback;

        public void SubscribeExit(Action callback) => _treeExiting += callback;

        public void UnsubscribeExit(Action callback) => _treeExiting -= callback;

        public void Show()
        {
            Visible = true;
            _visibilityChanged?.Invoke();
        }

        public void Hide()
        {
            HideCalls++;
            Visible = false;
            _visibilityChanged?.Invoke();
        }

        public void SimulateExitTree() => _treeExiting?.Invoke();
    }

    private sealed class CallbackSyncDisposable(Action onDispose) : IDisposable
    {
        public void Dispose() => onDispose();
    }

    private sealed class StubCloseCallbackView(Action onClose) : IUiView
    {
        public bool IsAlive => true;

        public Task OpenAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task CloseAsync(CancellationToken cancellationToken = default)
        {
            onClose();
            return Task.CompletedTask;
        }

        public void SetVisible(bool visible)
        {
        }

        public void SetActive(bool active)
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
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

        public Func<CancellationToken, Task>? OnApplyAsync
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

        public int HandleCancelCalls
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

        public bool HandleCancelInput()
        {
            HandleCancelCalls++;
            return ConsumeCancelInput;
        }

        public async Task ApplyAsync(CancellationToken cancellationToken = default)
        {
            ApplyCalls++;
            if (OnApplyAsync is not null)
            {
                await OnApplyAsync(cancellationToken).ConfigureAwait(false);
            }

            if (FailApply)
            {
                throw new InvalidOperationException("Simulated apply failure.");
            }

            MarkDirty(dirty: false);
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

    private sealed class DeferredOptionsStubSection(string sectionId, int persistedOptionId) : IGameSettingsSection
    {
        private readonly List<int> _availableOptions = [];

        public string SectionId { get; } = sectionId;

        public string Title => SectionId;

        public int Order => 0;

        public bool IsDirty => SelectedOptionId != persistedOptionId;

        public int SelectedOptionId
        {
            get; private set;
        }

        public List<string> CallOrder { get; } = [];

        public event EventHandler? DirtyStateChanged
        {
            add
            {
            }
            remove
            {
            }
        }

        public Control BuildContent(SettingsRowFactory rows) => throw new NotSupportedException();

        public void RefreshLocalizedTexts()
        {
            CallOrder.Add("localized");
            _availableOptions.Clear();
            _availableOptions.AddRange([0, 1, 2]);
            if (!_availableOptions.Contains(SelectedOptionId))
            {
                SelectedOptionId = _availableOptions[0];
            }
        }

        public void RefreshFromSource()
        {
            CallOrder.Add("refresh");
            if (_availableOptions.Contains(persistedOptionId))
            {
                SelectedOptionId = persistedOptionId;
            }
        }

        public bool HandleCancelInput() => false;

        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task RevertAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task ResetToDefaultsAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
