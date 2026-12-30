// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Input;
using GFramework.Gameplay.Common.Input;
using GFramework.Godot.Input;
using GFramework.Godot.Setting;
using Godot;
using Moq;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Input;

/// <summary>
///     验证 v5.3.0 Godot 输入与手柄扩展：鼠标绑定助手、次键冲突互换、受作用域保护的输入应用器、
///     4 手柄零分配轮询与扳机迟滞、设备切换迟滞与热插拔布局追踪、跨平台手柄/紧凑键帽格式化以及 <c>%ACTION%</c> 动态占位符替换。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotGamepadAndInputV53Tests
{
    /// <summary>验证鼠标绑定辅助方法支持合法鼠标按键无损往返，并拒绝 <see cref="MouseButton.None" /> 与非法编码。</summary>
    [Test]
    public void GodotInputBindingStore_MouseButtonHelpers_ShouldRoundTripAndValidate()
    {
        var left = GodotInputBindingStore.MouseButton(MouseButton.Left);
        var mb4 = GodotInputBindingStore.MouseButton(MouseButton.Xbutton1);

        Assert.Multiple(() =>
        {
            Assert.That(left.DeviceKind, Is.EqualTo(InputDeviceKind.KeyboardMouse));
            Assert.That(left.BindingKind, Is.EqualTo(InputBindingKind.MouseButton));
            Assert.That(GodotInputBindingStore.TryGetMouseButton(left, out var parsedLeft), Is.True);
            Assert.That(parsedLeft, Is.EqualTo(MouseButton.Left));
            Assert.That(GodotInputBindingStore.TryGetMouseButton(mb4, out var parsedMb4), Is.True);
            Assert.That(parsedMb4, Is.EqualTo(MouseButton.Xbutton1));
            Assert.Throws<ArgumentOutOfRangeException>(() => GodotInputBindingStore.MouseButton(MouseButton.None));
            Assert.That(GodotInputBindingStore.TryGetMouseButton(GodotInputBindingStore.LogicalKey(Key.Space), out _), Is.False);
            Assert.That(
                GodotInputBindingStore.TryGetMouseButton(
                    new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.MouseButton, "mouse:0", "None"),
                    out _),
                Is.False);
        });
    }

    /// <summary>验证 <see cref="ScopedInputBindingsApplicator" /> 与 <see cref="GodotInputBindingsSettings" /> 绝不覆盖或清空 <c>ui_accept</c> 等受保护内置动作。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task ScopedInputBindingsApplicator_ShouldNeverClobberUiAccept()
    {
        var enter = GodotInputBindingStore.LogicalKey(Key.Enter);
        var esc = GodotInputBindingStore.LogicalKey(Key.Escape);
        var keyE = GodotInputBindingStore.LogicalKey(Key.E);
        var keyF = GodotInputBindingStore.LogicalKey(Key.F);
        var keySpace = GodotInputBindingStore.LogicalKey(Key.Space);

        var store = new InputBindingStore(new InputBindingSnapshot(
        [
            new InputActionBinding("ui_accept", [enter]),
            new InputActionBinding("ui_cancel", [esc]),
            new InputActionBinding("interact", [keyE]),
        ]));

        var scopeOptions = new ScopedInputBindingsApplicatorOptions
        {
            AllowedActions = ["interact"],
        };
        var applicator = new ScopedInputBindingsApplicator(store, scopeOptions);

        // 合并快照中即使包含 ui_accept 也不得覆盖。
        var mergedCount = applicator.MergeSnapshot(new InputBindingSnapshot(
        [
            new InputActionBinding("ui_accept", [keySpace]),
            new InputActionBinding("interact", [keyF]),
        ]));

        Assert.Multiple(() =>
        {
            Assert.That(mergedCount, Is.EqualTo(1));
            Assert.That(store.GetBindings("ui_accept").Bindings[0].Code, Is.EqualTo(enter.Code));
            Assert.That(store.GetBindings("interact").Bindings[0].Code, Is.EqualTo(keyF.Code));
        });

        // 通过 GodotInputBindingsSettings 传入包含 ui_accept 的覆盖表时，ui_accept 保持完整受保护。
        var settingsData = new InputBindingsSettings();
        settingsData.Overrides["ui_accept"] = keySpace;
        settingsData.Overrides["interact"] = keySpace;
        var model = new Mock<ISettingsModel>(MockBehavior.Strict);
        model.Setup(static m => m.GetData<InputBindingsSettings>()).Returns(settingsData);

        var settingsApplicator = new GodotInputBindingsSettings(model.Object, store, scopeOptions);
        await settingsApplicator.ApplyAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(store.GetBindings("ui_accept").Bindings[0].Code, Is.EqualTo(enter.Code));
            Assert.That(store.GetBindings("interact").Bindings[0].Code, Is.EqualTo(keySpace.Code));
        });

        // ResetScopedActions 仅恢复作用域内动作，不触碰 ui_accept。
        store.MergeSnapshot(new InputBindingSnapshot([new InputActionBinding("ui_accept", [keyF])]));
        var resetCount = applicator.ResetScopedActions();
        Assert.Multiple(() =>
        {
            Assert.That(resetCount, Is.EqualTo(1));
            Assert.That(store.GetBindings("interact").Bindings[0].Code, Is.EqualTo(keyE.Code));
            Assert.That(store.GetBindings("ui_accept").Bindings[0].Code, Is.EqualTo(keyF.Code));
        });
    }

    /// <summary>验证 <see cref="ScopedInputBindingsApplicator.ApplyOverrides" /> 在有效与非法覆盖路径下均绝不产生受保护动作的瞬态重置或变更事件。</summary>
    [Test]
    public void ScopedInputBindingsApplicator_ShouldValidateBeforeMutationAndNeverEmitProtectedReset()
    {
        var enter = GodotInputBindingStore.LogicalKey(Key.Enter);
        var keyE = GodotInputBindingStore.LogicalKey(Key.E);
        var keyF = GodotInputBindingStore.LogicalKey(Key.F);
        var keySpace = GodotInputBindingStore.LogicalKey(Key.Space);

        var store = new InputBindingStore(new InputBindingSnapshot(
        [
            new InputActionBinding("ui_accept", [enter]),
            new InputActionBinding("interact", [keyE]),
        ]));
        // 先自定义 ui_accept 为 Space，验证作用域应用覆盖期间 ui_accept 绝不会被重置回 Enter。
        store.MergeSnapshot(new InputBindingSnapshot([new InputActionBinding("ui_accept", [keySpace])]));

        var applicator = new ScopedInputBindingsApplicator(
            store,
            new ScopedInputBindingsApplicatorOptions { AllowedActions = ["interact"] });

        var observedUiAcceptCodesDuringEvents = new List<string>();
        store.BindingsChanged += (_, _) =>
            observedUiAcceptCodesDuringEvents.Add(store.GetBindings("ui_accept").Bindings[0].Code);

        // 1. 合法覆盖：仅修改 interact，每次事件触发时 ui_accept 始终保持 Space（无瞬态重置回 Enter）。
        var applied = applicator.ApplyOverrides(new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal)
        {
            ["interact"] = keyF,
        });
        Assert.Multiple(() =>
        {
            Assert.That(applied, Is.EqualTo(1));
            Assert.That(observedUiAcceptCodesDuringEvents, Is.EqualTo((string[])[keySpace.Code]));
            Assert.That(store.GetBindings("interact").Bindings[0].Code, Is.EqualTo(keyF.Code));
        });

        // 2. 非法玩法绑定：在触碰底层存储前抛出异常，ui_accept 与 interact 均不受影响且不触发任何 BindingsChanged。
        observedUiAcceptCodesDuringEvents.Clear();
        var invalidOverrides = new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal)
        {
            ["interact"] = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:invalid", "Broken"),
        };
        _ = Assert.Throws<ArgumentException>(() => applicator.ApplyOverrides(invalidOverrides));
        Assert.Multiple(() =>
        {
            Assert.That(observedUiAcceptCodesDuringEvents, Is.Empty);
            Assert.That(store.GetBindings("ui_accept").Bindings[0].Code, Is.EqualTo(keySpace.Code));
            Assert.That(store.GetBindings("interact").Bindings[0].Code, Is.EqualTo(keyF.Code));
        });
    }

    /// <summary>验证 <see cref="ScopedInputBindingsApplicator" /> 保留底层存储的保留键策略，并在 <see cref="ScopedInputBindingsApplicator.ResetScopedActions" /> 时清理运行期新增的作用域内动作。</summary>
    [Test]
    public void ScopedInputBindingsApplicator_ShouldEnforceReservedKeysAndClearRuntimeScopedActionsOnReset()
    {
        var enter = GodotInputBindingStore.LogicalKey(Key.Enter);
        var esc = GodotInputBindingStore.LogicalKey(Key.Escape);
        var keyE = GodotInputBindingStore.LogicalKey(Key.E);
        var keyF = GodotInputBindingStore.LogicalKey(Key.F);
        var keyG = GodotInputBindingStore.LogicalKey(Key.G);
        var keySpace = GodotInputBindingStore.LogicalKey(Key.Space);

        var store = new InputBindingStore(
            new InputBindingSnapshot(
            [
                new InputActionBinding("ui_accept", [enter]),
                new InputActionBinding("interact", [keyE]),
            ]),
            new InputRebindOptions
            {
                ReservedBindings = [esc],
            });
        // 先自定义 ui_accept 与 interact，并添加运行期作用域内临时动作 runtime_emote。
        store.MergeSnapshot(new InputBindingSnapshot(
        [
            new InputActionBinding("ui_accept", [keySpace]),
            new InputActionBinding("interact", [keyF]),
            new InputActionBinding("runtime_emote", [keyG]),
        ]));

        var applicator = new ScopedInputBindingsApplicator(
            store,
            new ScopedInputBindingsApplicatorOptions { AllowedActions = ["interact", "runtime_emote"] });

        // 传入保留键 Escape 必须被底层存储的 ReservedBindings 策略拒绝，interact 保留原绑定 F，ui_accept 不受影响。
        _ = applicator.ApplyOverrides(new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal)
        {
            ["interact"] = esc,
        });
        Assert.Multiple(() =>
        {
            Assert.That(store.GetBindings("interact").Bindings[0].Code, Is.EqualTo(keyF.Code));
            Assert.That(store.GetBindings("ui_accept").Bindings[0].Code, Is.EqualTo(keySpace.Code));
        });

        // ResetScopedActions 必须恢复 interact 默认值并移除运行期新增的 runtime_emote，同时完整保留 ui_accept。
        var resetCount = applicator.ResetScopedActions();
        Assert.Multiple(() =>
        {
            Assert.That(resetCount, Is.EqualTo(2));
            Assert.That(store.GetBindings("interact").Bindings[0].Code, Is.EqualTo(keyE.Code));
            Assert.That(store.GetBindings("runtime_emote").Bindings, Is.Empty);
            Assert.That(store.GetBindings("ui_accept").Bindings[0].Code, Is.EqualTo(keySpace.Code));
        });
    }

    /// <summary>验证 4 槽位零分配手柄轮询辅助器能读取最强摇杆、八方向量化、按住状态与双阈值扳机迟滞边沿。</summary>
    [Test]
    public void GodotGamepadInputHelper_ShouldPollFourPadsAndEvaluateTriggerHysteresis()
    {
        var backend = new FakeGamepadBackend();
        backend.SetAxis(0, JoyAxis.LeftX, 0.10f);
        backend.SetAxis(0, JoyAxis.LeftY, 0.05f);
        backend.SetAxis(2, JoyAxis.LeftX, 0.85f);
        backend.SetAxis(2, JoyAxis.LeftY, -0.85f);
        backend.SetButton(3, JoyButton.A, pressed: true);

        var helper = new GodotGamepadInputHelper(backend, maxPads: 4);
        var strongest = helper.ReadStrongestStick(out var activeStickPad);
        var octant = helper.ReadStrongestStickOctant();
        var heldA = helper.IsJoyButtonHeld(JoyButton.A, out var activeButtonPad);
        var heldB = helper.IsJoyButtonHeld(JoyButton.B, out var inactivePad);

        Assert.Multiple(() =>
        {
            Assert.That(activeStickPad, Is.EqualTo(2));
            Assert.That(strongest.Length(), Is.EqualTo(1.0f).Within(1e-4f));
            Assert.That(octant, Is.EqualTo(new Vector2I(1, -1)));
            Assert.That(heldA, Is.True);
            Assert.That(activeButtonPad, Is.EqualTo(3));
            Assert.That(heldB, Is.False);
            Assert.That(inactivePad, Is.EqualTo(-1));
        });

        // 扳机迟滞：0.50 不触发 -> 0.60 上升沿 -> 0.40 保持 -> 0.25 下降沿。
        backend.SetAxis(1, JoyAxis.TriggerRight, 0.50f);
        var t1 = helper.PollRightTrigger();
        backend.SetAxis(1, JoyAxis.TriggerRight, 0.60f);
        var t2 = helper.PollRightTrigger();
        backend.SetAxis(1, JoyAxis.TriggerRight, 0.40f);
        var t3 = helper.PollRightTrigger();
        backend.SetAxis(1, JoyAxis.TriggerRight, 0.25f);
        var t4 = helper.PollRightTrigger();

        Assert.Multiple(() =>
        {
            Assert.That(t1, Is.EqualTo(new TriggerHysteresisResult(IsPressed: false, JustPressed: false, JustReleased: false)));
            Assert.That(t2, Is.EqualTo(new TriggerHysteresisResult(IsPressed: true, JustPressed: true, JustReleased: false)));
            Assert.That(t3, Is.EqualTo(new TriggerHysteresisResult(IsPressed: true, JustPressed: false, JustReleased: false)));
            Assert.That(t4, Is.EqualTo(new TriggerHysteresisResult(IsPressed: false, JustPressed: false, JustReleased: true)));
        });

        helper.ResetTriggerStates();
        Assert.That(helper.IsRightTriggerPressed, Is.False);
    }

    /// <summary>验证 KB+M 与手柄切换迟滞（0.35 摇杆 / 144px² 鼠标移动）及热插拔控制器家族追踪。</summary>
    [Test]
    public void GodotInputDeviceHysteresisTracker_ShouldFilterDriftAndTrackHotPlugFamilies()
    {
        var tracker = new GodotInputDeviceHysteresisTracker();
        var familyTransitions = new List<(ControllerGlyphFamily From, ControllerGlyphFamily To)>();
        tracker.ControllerFamilyChanged += (_, args) => familyTransitions.Add((args.PreviousFamily, args.CurrentFamily));

        // 低于 0.35f 的摇杆漂移不得从键鼠切到手柄。
        Assert.That(tracker.ProcessGamepadAxisMotion(0, 0.34f, "DualSense Wireless Controller"), Is.False);
        Assert.That(tracker.CurrentDevice.DeviceKind, Is.EqualTo(InputDeviceKind.KeyboardMouse));

        // 达到 0.35f 切换到手柄并识别 PlayStation 布局。
        Assert.That(tracker.ProcessGamepadAxisMotion(0, -0.35f, "DualSense Wireless Controller"), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(tracker.CurrentDevice.DeviceKind, Is.EqualTo(InputDeviceKind.Gamepad));
            Assert.That(tracker.ActiveControllerFamily, Is.EqualTo(ControllerGlyphFamily.PlayStation));
        });

        // 鼠标位移平方 8^2 + 8^2 = 128 < 144 不得切回键鼠。
        Assert.That(tracker.ProcessMouseMotion(8f, 8f), Is.False);
        Assert.That(tracker.CurrentDevice.DeviceKind, Is.EqualTo(InputDeviceKind.Gamepad));

        // 鼠标位移平方 12^2 + 0^2 = 144 >= 144 切回键鼠。
        Assert.That(tracker.ProcessMouseMotion(12f, 0f), Is.True);
        Assert.That(tracker.CurrentDevice.DeviceKind, Is.EqualTo(InputDeviceKind.KeyboardMouse));

        // 热插拔连接 Nintendo 手柄并拔出原 PlayStation 手柄后回退到剩余已连接手柄家族，同时更新 CurrentDevice 与观察者。
        var deviceEvents = new List<InputDeviceContext>();
        tracker.DeviceChanged += (_, args) => deviceEvents.Add(args.Device);

        tracker.HandleJoyConnectionChanged(1, connected: true, joyName: "Nintendo Switch Pro Controller");
        Assert.That(tracker.TryGetConnectedControllerFamily(1, out var pad1Family), Is.True);
        Assert.That(pad1Family, Is.EqualTo(ControllerGlyphFamily.Nintendo));

        tracker.ProcessGamepadButtonInput(0);
        tracker.HandleJoyConnectionChanged(0, connected: false);
        Assert.Multiple(() =>
        {
            Assert.That(tracker.CurrentDevice.DeviceKind, Is.EqualTo(InputDeviceKind.Gamepad));
            Assert.That(tracker.CurrentDevice.DeviceIndex, Is.EqualTo(1));
            Assert.That(tracker.ActiveControllerFamily, Is.EqualTo(ControllerGlyphFamily.Nintendo));
            Assert.That(deviceEvents[^1].DeviceIndex, Is.EqualTo(1));
            Assert.That(familyTransitions, Does.Contain((ControllerGlyphFamily.Xbox, ControllerGlyphFamily.PlayStation)));
            Assert.That(familyTransitions, Does.Contain((ControllerGlyphFamily.PlayStation, ControllerGlyphFamily.Nintendo)));
        });

        // 拔出最后一个手柄后应回退至 KeyboardMouse 并广播 DeviceChanged。
        tracker.HandleJoyConnectionChanged(1, connected: false);
        Assert.Multiple(() =>
        {
            Assert.That(tracker.CurrentDevice.DeviceKind, Is.EqualTo(InputDeviceKind.KeyboardMouse));
            Assert.That(tracker.CurrentDevice.DeviceIndex, Is.Null);
            Assert.That(deviceEvents[^1].DeviceKind, Is.EqualTo(InputDeviceKind.KeyboardMouse));
        });
    }

    /// <summary>验证 Xbox/PS/Nintendo 手柄提示格式化、紧凑键帽/鼠标格式化及 <c>%ACTION%</c> 动态占位符替换。</summary>
    [Test]
    public void GlyphFormatting_And_ActionTokenSubstitution_ShouldFormatPerDeviceAndFamily()
    {
        var joyA = new InputBindingDescriptor(InputDeviceKind.Gamepad, InputBindingKind.GamepadButton, "joy-button:0", "A");
        var joyRt = new InputBindingDescriptor(InputDeviceKind.Gamepad, InputBindingKind.GamepadAxis, "joy-axis:5:1", "TriggerRight Positive", 1f);
        var store = new InputBindingStore(new InputBindingSnapshot(
        [
            new InputActionBinding("jump", [GodotInputBindingStore.LogicalKey(Key.Space), joyA]),
            new InputActionBinding("attack", [GodotInputBindingStore.MouseButton(MouseButton.Left), joyRt]),
        ]));

        using var cache = new GodotInputActionLabelCache(store);

        Assert.Multiple(() =>
        {
            Assert.That(GodotKeyFormatting.FormatKeyCompact(Key.Space), Is.EqualTo("SPC"));
            Assert.That(GodotKeyFormatting.FormatKeyCompact(Key.Escape), Is.EqualTo("ESC"));
            Assert.That(GodotKeyFormatting.FormatMouseButtonCompact(MouseButton.WheelUp), Is.EqualTo("MW↑"));
            Assert.That(GodotGamepadGlyphFormatting.FormatJoyButton(JoyButton.A, ControllerGlyphFamily.Xbox), Is.EqualTo("A"));
            Assert.That(GodotGamepadGlyphFormatting.FormatJoyButton(JoyButton.A, ControllerGlyphFamily.PlayStation), Is.EqualTo("Cross"));
            Assert.That(GodotGamepadGlyphFormatting.FormatJoyButton(JoyButton.A, ControllerGlyphFamily.PlayStation, compact: true), Is.EqualTo("✕"));
            Assert.That(GodotGamepadGlyphFormatting.FormatJoyButton(JoyButton.A, ControllerGlyphFamily.Nintendo), Is.EqualTo("B"));
            Assert.That(GodotGamepadGlyphFormatting.FormatJoyAxis(JoyAxis.TriggerRight, 1f, ControllerGlyphFamily.PlayStation), Is.EqualTo("R2"));
            Assert.That(GodotGamepadGlyphFormatting.FormatJoyAxis(JoyAxis.TriggerRight, 1f, ControllerGlyphFamily.Nintendo), Is.EqualTo("ZR"));

            Assert.That(
                cache.SubstituteActionTokens("Press %jump% to leap or %attack% (100%%)!", InputDeviceKind.KeyboardMouse, compact: true),
                Is.EqualTo("Press SPC to leap or LMB (100%)!"));
            Assert.That(
                cache.SubstituteActionTokens("Press %jump% or %attack%", InputDeviceKind.Gamepad, ControllerGlyphFamily.PlayStation, compact: true),
                Is.EqualTo("Press ✕ or R2"));
            Assert.That(
                cache.SubstituteActionTokens("Press %jump% or %attack%", InputDeviceKind.Gamepad, ControllerGlyphFamily.Nintendo),
                Is.EqualTo("Press B or ZR"));
            Assert.That(
                cache.SubstituteActionTokens("Unclosed %jump and %missing%", unboundFallback: "?"),
                Is.EqualTo("Unclosed %jump and ?"));
        });

        // 自定义 formatter 委托在设备感知查询与 %ACTION% 替换中同样保持最高优先级。
        using var customFormattedCache = new GodotInputActionLabelCache(store, formatter: static _ => "Custom");
        Assert.Multiple(() =>
        {
            Assert.That(customFormattedCache.GetPrimaryLabel("jump", InputDeviceKind.Gamepad, ControllerGlyphFamily.PlayStation), Is.EqualTo("Custom"));
            Assert.That(customFormattedCache.SubstituteActionTokens("Press %jump%", InputDeviceKind.Gamepad, ControllerGlyphFamily.PlayStation), Is.EqualTo("Press Custom"));
        });
    }

    private sealed class FakeGamepadBackend : GodotGamepadInputHelper.IGodotGamepadBackend
    {
        private readonly Dictionary<(int Device, JoyAxis Axis), float> _axes = [];
        private readonly Dictionary<(int Device, JoyButton Button), bool> _buttons = [];

        /// <summary>设置模拟设备指定轴的值。</summary>
        /// <param name="device">设备槽位索引。</param>
        /// <param name="axis">手柄轴枚举。</param>
        /// <param name="value">轴模拟值。</param>
        public void SetAxis(int device, JoyAxis axis, float value) => _axes[(device, axis)] = value;

        /// <summary>设置模拟设备指定按键的按住状态。</summary>
        /// <param name="device">设备槽位索引。</param>
        /// <param name="button">手柄按键枚举。</param>
        /// <param name="pressed">是否按住。</param>
        public void SetButton(int device, JoyButton button, bool pressed) => _buttons[(device, button)] = pressed;

        /// <inheritdoc />
        public float GetJoyAxis(int device, JoyAxis axis) => _axes.GetValueOrDefault((device, axis), 0f);

        /// <inheritdoc />
        public bool IsJoyButtonPressed(int device, JoyButton button) => _buttons.GetValueOrDefault((device, button), defaultValue: false);
    }
}
