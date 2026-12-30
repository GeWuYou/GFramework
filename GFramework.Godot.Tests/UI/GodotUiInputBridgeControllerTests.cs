// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;
using GFramework.Godot.UI;
using Godot;

namespace GFramework.Godot.Tests.UI;

#pragma warning disable CS0618, GF_GODOT_0618 // Deliberately verifies v5.x obsolete GodotControllerFamily and GodotStickDeadzoneShaper compatibility.
/// <summary>
///     验证 <see cref="GodotControllerFamilyDetector" />、<see cref="GodotInputGlyphResolver" />、
///     <see cref="GodotStickDeadzoneShaper" /> 与 <see cref="GodotUiInputBridgeController" /> 的纯逻辑行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotUiInputBridgeControllerTests
{
    /// <summary>验证各类主流手柄名称与 GUID 能准确归类到对应的控制器家族。</summary>
    [Test]
    public void DetectFromJoyName_ShouldClassifyMajorControllerFamilies()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotControllerFamilyDetector.DetectFromJoyName("Xbox Series X Controller"), Is.EqualTo(GodotControllerFamily.Xbox));
            Assert.That(GodotControllerFamilyDetector.DetectFromJoyName("Xbox Wireless Controller"), Is.EqualTo(GodotControllerFamily.Xbox));
            Assert.That(GodotControllerFamilyDetector.DetectFromJoyName("DualSense Wireless Controller"), Is.EqualTo(GodotControllerFamily.PlayStation));
            Assert.That(GodotControllerFamilyDetector.DetectFromJoyName("Wireless Controller"), Is.EqualTo(GodotControllerFamily.PlayStation));
            Assert.That(GodotControllerFamilyDetector.DetectFromJoyName("Wireless Controller", "030000005e040000fd020000"), Is.EqualTo(GodotControllerFamily.Xbox));
            Assert.That(GodotControllerFamilyDetector.DetectFromJoyName("Wireless Controller", "030000004c050000e60c0000"), Is.EqualTo(GodotControllerFamily.PlayStation));
            Assert.That(GodotControllerFamilyDetector.DetectFromJoyName("Wireless Controller", "03000000341200005e04000000000000"), Is.EqualTo(GodotControllerFamily.PlayStation));
            Assert.That(GodotControllerFamilyDetector.DetectFromJoyName(string.Empty, "03000000341200004c05000000000000"), Is.EqualTo(GodotControllerFamily.GenericGamepad));
            Assert.That(GodotControllerFamilyDetector.DetectFromJoyName("Nintendo Switch Pro Controller"), Is.EqualTo(GodotControllerFamily.Nintendo));
            Assert.That(GodotControllerFamilyDetector.DetectFromJoyName("Nintendo Switch Wireless Controller"), Is.EqualTo(GodotControllerFamily.Nintendo));
            Assert.That(GodotControllerFamilyDetector.DetectFromJoyName("Steam Deck Virtual Gamepad"), Is.EqualTo(GodotControllerFamily.SteamDeck));
            Assert.That(GodotControllerFamilyDetector.DetectFromJoyName("Unknown USB Pad"), Is.EqualTo(GodotControllerFamily.GenericGamepad));
            Assert.That(GodotControllerFamilyDetector.DetectFromJoyName(string.Empty, "030000004c050000e60c0000"), Is.EqualTo(GodotControllerFamily.PlayStation));
            Assert.That(GodotControllerFamilyDetector.DetectFromJoyName(string.Empty, "03000000de28000005120000"), Is.EqualTo(GodotControllerFamily.SteamDeck));
        });
    }

    /// <summary>验证动态图标解析遵循家族覆写 > 默认动作覆写 > 规范化前缀回退优先级。</summary>
    [Test]
    public void GlyphResolver_ShouldRespectOverridePrecedenceAndFamilyPrefixes()
    {
        var resolver = new GodotInputGlyphResolver()
            .RegisterDefaultGlyph("ui_accept", "common.confirm")
            .RegisterGlyph("ui_accept", GodotControllerFamily.PlayStation, "ps.cross");

        Assert.Multiple(() =>
        {
            Assert.That(resolver.ResolveGlyphKey("ui_accept", GodotControllerFamily.PlayStation), Is.EqualTo("ps.cross"));
            Assert.That(resolver.ResolveGlyphKey("ui_accept", GodotControllerFamily.Xbox), Is.EqualTo("common.confirm"));
            Assert.That(resolver.ResolveGlyphKey("ui_cancel", GodotControllerFamily.KeyboardMouse), Is.EqualTo("kbm.ui_cancel"));
            Assert.That(resolver.ResolveGlyphKey("ui_cancel", GodotControllerFamily.Nintendo), Is.EqualTo("nintendo.ui_cancel"));
            Assert.That(resolver.ResolveGlyphKey("ui_cancel", GodotControllerFamily.SteamDeck), Is.EqualTo("steamdeck.ui_cancel"));
            Assert.That(resolver.ResolveGlyphKey("ui_cancel", GodotControllerFamily.GenericGamepad), Is.EqualTo("gamepad.ui_cancel"));
        });
    }

    /// <summary>验证单轴与二维径向死区裁剪、外圈饱和重映射、响应曲线以及非法输入保护。</summary>
    [Test]
    public void DeadzoneShaper_ShouldShapeAxesAndRadialStickCorrectly()
    {
        var insideStick = GodotStickDeadzoneShaper.ShapeStick(new Vector2(0.1f, 0.1f), innerDeadzone: 0.2f);
        var halfAxis = GodotStickDeadzoneShaper.ShapeAxis(0.6f, innerDeadzone: 0.2f, outerThreshold: 1.0f, responseExponent: 1.0f);
        var curvedAxis = GodotStickDeadzoneShaper.ShapeAxis(-0.6f, innerDeadzone: 0.2f, outerThreshold: 1.0f, responseExponent: 2.0f);
        var diagonalStick = GodotStickDeadzoneShaper.ShapeStick(new Vector2(0.6f, 0.0f), innerDeadzone: 0.2f, outerThreshold: 1.0f, responseExponent: 1.0f);
        var nanAxis = GodotStickDeadzoneShaper.ShapeAxis(float.NaN);

        Assert.Multiple(() =>
        {
            Assert.That(insideStick, Is.EqualTo(Vector2.Zero));
            Assert.That(halfAxis, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(curvedAxis, Is.EqualTo(-0.25f).Within(1e-5f));
            Assert.That(diagonalStick.X, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(diagonalStick.Y, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(nanAxis, Is.EqualTo(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => GodotStickDeadzoneShaper.ShapeAxis(0.5f, innerDeadzone: 1.0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => GodotStickDeadzoneShaper.ShapeAxis(0.5f, innerDeadzone: 0.5f, outerThreshold: 0.4f));
            Assert.Throws<ArgumentOutOfRangeException>(() => GodotStickDeadzoneShaper.ShapeAxis(0.5f, responseExponent: 0f));
        });
    }

    /// <summary>验证控制器家族切换事件、设备上下文更新、焦点恢复回退链与输入缓冲/土狼时间钩子。</summary>
    [Test]
    public void Controller_ShouldTrackFamilyRecoverFocusAndInvokeTimingHooks()
    {
        var controller = new GodotUiInputBridgeController();
        var transitions = new List<(GodotControllerFamily From, GodotControllerFamily To)>();
        var buffered = new List<(string Action, double Time)>();
        var dispatched = new List<string>();
        var allowCoyote = true;

        controller.ControllerFamilyChanged += (_, args) => transitions.Add((args.PreviousFamily, args.CurrentFamily));
        controller.RecordBufferedInput = (action, time) => buffered.Add((action, time));
        controller.ShouldAllowCoyoteAction = _ => allowCoyote;
        controller.OnActionDispatched = (action, _) => dispatched.Add(action);

        var switchedToPs = controller.NotifyGamepadInput(0, "DualSense Wireless Controller");
        var repeatedPs = controller.NotifyGamepadInput(0, "DualSense Wireless Controller");
        var switchedToKbm = controller.NotifyKeyboardMouseInput();

        var allowed = controller.NotifyActionPressed("jump", 1.25);
        allowCoyote = false;
        var blocked = controller.NotifyActionPressed("jump", 1.50);

        var recoveredSkip = GodotUiInputBridgeController.TryRecoverFocus(hasActiveFocus: true, () => true);
        var recoveredFallback = GodotUiInputBridgeController.TryRecoverFocus(hasActiveFocus: false, () => false, () => true);

        Assert.Multiple(() =>
        {
            Assert.That(switchedToPs, Is.True);
            Assert.That(repeatedPs, Is.False);
            Assert.That(switchedToKbm, Is.True);
            Assert.That(controller.CurrentDevice.DeviceKind, Is.EqualTo(InputDeviceKind.KeyboardMouse));
            Assert.That(transitions, Is.EqualTo(
            [
                (GodotControllerFamily.KeyboardMouse, GodotControllerFamily.PlayStation),
                (GodotControllerFamily.PlayStation, GodotControllerFamily.KeyboardMouse),
            ]));
            Assert.That(allowed, Is.True);
            Assert.That(blocked, Is.False);
            Assert.That(buffered, Has.Count.EqualTo(2));
            Assert.That(dispatched, Is.EqualTo((string[])["jump"]));
            Assert.That(recoveredSkip, Is.False);
            Assert.That(recoveredFallback, Is.True);
        });
    }

    /// <summary>
    ///     验证当 <c>CancelAction</c> 同时配置在 <c>BufferedActions</c> 中时，单次物理按下在 <c>_Input</c> 与
    ///     <c>_UnhandledInput</c> 之间仅触发一次输入缓冲与状态化土狼时间判定，且保留取消分发结果。
    /// </summary>
    [Test]
    public void ActionPressCoordinator_WhenCancelIsBuffered_ShouldInvokeTimingHooksOncePerPress()
    {
        var controller = new GodotUiInputBridgeController();
        var coordinator = new GodotUiInputBridge.ActionPressCoordinator();
        var buffered = new List<(string Action, double Time)>();
        var dispatched = new List<string>();
        var coyoteChecks = 0;
        var remainingCoyoteAllowances = 1;

        controller.RecordBufferedInput = (action, time) => buffered.Add((action, time));
        controller.ShouldAllowCoyoteAction = _ =>
        {
            coyoteChecks++;
            return remainingCoyoteAllowances-- > 0;
        };
        controller.OnActionDispatched = (action, _) => dispatched.Add(action);

        string[] bufferedActions = ["ui_cancel", " ui_cancel "];
        static bool IsCancelPressed(string action) => string.Equals(action.Trim(), "ui_cancel", StringComparison.Ordinal);

        var firstPressEvent = new object();
        coordinator.ForwardBufferedActions(controller, firstPressEvent, bufferedActions, IsCancelPressed, 1.25);
        var shouldDispatchFirst = coordinator.ShouldDispatchUnhandledAction(controller, firstPressEvent, "ui_cancel", 1.25);

        var secondPressEvent = new object();
        coordinator.ForwardBufferedActions(controller, secondPressEvent, bufferedActions, IsCancelPressed, 1.50);
        var shouldDispatchSecond = coordinator.ShouldDispatchUnhandledAction(controller, secondPressEvent, "ui_cancel", 1.50);

        remainingCoyoteAllowances = 1;
        var unbufferedCancelEvent = new object();
        coordinator.ForwardBufferedActions(controller, unbufferedCancelEvent, ["jump"], _ => false, 1.75);
        var shouldDispatchUnbuffered = coordinator.ShouldDispatchUnhandledAction(controller, unbufferedCancelEvent, "ui_cancel", 1.75);

        (string Action, double Time)[] expectedBuffered = [("ui_cancel", 1.25), ("ui_cancel", 1.50), ("ui_cancel", 1.75)];
        Assert.Multiple(() =>
        {
            Assert.That(shouldDispatchFirst, Is.True);
            Assert.That(shouldDispatchSecond, Is.False);
            Assert.That(shouldDispatchUnbuffered, Is.True);
            Assert.That(coyoteChecks, Is.EqualTo(3));
            Assert.That(buffered, Is.EqualTo(expectedBuffered));
            Assert.That(dispatched, Is.EqualTo((string[])["ui_cancel", "ui_cancel"]));
        });
    }
}
#pragma warning restore CS0618, GF_GODOT_0618
