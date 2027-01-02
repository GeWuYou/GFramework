// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Localization;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;
using GFramework.Gameplay.Common.Input;
using GFramework.Godot.Input;
using GFramework.Godot.Localization;
using GFramework.Godot.UI;
using Godot;

namespace GFramework.Godot.Tests.Input;

/// <summary>
///     验证 Wave 1 PR-W1B 分片 2B 交付：
///     <see cref="GodotLocalizedControlBinder" /> 离树挂起与重入树恢复订阅/防重复订阅与 <see cref="Func{TResult}" /> 动态重载、
///     <see cref="UiReactiveBindingExtensions" /> 动态格式化参数与 <see cref="RichTextLabel" /> 契约、
///     以及 <see cref="GodotInputPromptFormatter" /> 跨键盘/鼠标/Xbox/PlayStation/Nintendo 短标签格式化与令牌展开。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave1LocalizationAndInputPromptTests
{
    /// <summary>验证控件离树后挂起且退订、离树期语言切换不刷新、重入树后幂等恢复订阅且立即刷新并防止重复订阅。</summary>
    [Test]
    public void GodotLocalizedControlBinder_TreeExitedAndReentered_ShouldSuspendResubscribeOnceAndRefresh()
    {
        var localization = CreateLocalizationService();
        using var binder = new GodotLocalizedControlBinder(localization);
        var control = new FakeTreeControl();
        BindFakeTreeControl(binder, control, static () => "ui.play");

        Assert.Multiple(() =>
        {
            Assert.That(control.Text, Is.EqualTo("Play"));
            Assert.That(control.ApplyCount, Is.EqualTo(1));
            Assert.That(binder.BindingCount, Is.EqualTo(1));
            Assert.That(binder.ActiveBindingCount, Is.EqualTo(1));
            Assert.That(binder.IsLocaleSubscribed, Is.True);
        });

        control.EmitTreeExited();
        localization.SetLocale("zh_CN");
        Assert.Multiple(() =>
        {
            Assert.That(binder.ActiveBindingCount, Is.Zero);
            Assert.That(binder.IsLocaleSubscribed, Is.False);
            Assert.That(control.Text, Is.EqualTo("Play"));
            Assert.That(control.ApplyCount, Is.EqualTo(1));
        });

        control.EmitTreeEntered();
        Assert.That(control.Text, Is.EqualTo("开始游戏"));
        Assert.That(control.ApplyCount, Is.EqualTo(2));

        control.EmitTreeEntered();
        localization.SetLocale("ja");
        Assert.Multiple(() =>
        {
            Assert.That(binder.ActiveBindingCount, Is.EqualTo(1));
            Assert.That(binder.IsLocaleSubscribed, Is.True);
            Assert.That(control.Text, Is.EqualTo("プレイ"));
            Assert.That(control.ApplyCount, Is.EqualTo(4));
        });

        binder.Unbind(control);
        control.EmitTreeEntered();
        localization.SetLocale("en");
        Assert.Multiple(() =>
        {
            Assert.That(binder.BindingCount, Is.Zero);
            Assert.That(binder.IsLocaleSubscribed, Is.False);
            Assert.That(control.TreeEnteredHandlerCount, Is.Zero);
            Assert.That(control.TreeExitedHandlerCount, Is.Zero);
            Assert.That(control.Text, Is.EqualTo("プレイ"));
        });
    }

    /// <summary>验证 GodotLocalizedControlBinder 的 Func&lt;string&gt; 动态键与动态文本重载与既有重载共存。</summary>
    [Test]
    public void GodotLocalizedControlBinder_FuncStringOverload_ShouldResolveDynamicKeysAndFormattedText()
    {
        var localization = CreateLocalizationService();
        using var binder = new GodotLocalizedControlBinder(localization);

        var keyTarget = new FakeTreeControl();
        var formattedTarget = new FakeTreeControl();
        var isMuted = false;
        var wave = 2;

        binder.BindCustom(
            keyTarget,
            () => isMuted ? "audio.muted" : "audio.unmuted",
            text => keyTarget.Apply(text),
            () => keyTarget.IsAlive);
        binder.BindCustom(
            formattedTarget,
            () => $"{localization.Get("ui.wave", wave)} [{{raw}}]",
            text => formattedTarget.Apply(text),
            () => formattedTarget.IsAlive);

        Assert.Multiple(() =>
        {
            Assert.That(keyTarget.Text, Is.EqualTo("Unmuted"));
            Assert.That(formattedTarget.Text, Is.EqualTo("Wave 2 [{raw}]"));
        });

        isMuted = true;
        wave = 9;
        localization.SetLocale("zh_CN");

        Assert.Multiple(() =>
        {
            Assert.That(keyTarget.Text, Is.EqualTo("已静音"));
            Assert.That(formattedTarget.Text, Is.EqualTo("第 9 波 [{raw}]"));
        });
    }

    /// <summary>验证 UiReactiveBindingExtensions 动态格式化参数在首次挂载、语言切换与作用域重绑时重新求值并校验空参。</summary>
    [Test]
    public void UiReactiveBindingExtensions_DynamicArgsAndValidation_ShouldEvaluateOnLocaleChangeAndRebind()
    {
        var localization = CreateLocalizationService();
        using var scope = new UiSubscriptionScope();
        var applied = string.Empty;
        var currentWave = 1;
        var totalWaves = 10;

        UiReactiveBindingExtensions.BindLocalizedTargetCore(
            scope,
            localization,
            static () => true,
            "ui.progress",
            text => applied = text,
            () => [currentWave, totalWaves]);

        Assert.That(applied, Is.EqualTo("Wave 1/10"));

        currentWave = 4;
        localization.SetLocale("zh_CN");
        Assert.That(applied, Is.EqualTo("第 4/10 波"));

        scope.DetachActive();
        currentWave = 7;
        localization.SetLocale("en");
        Assert.That(applied, Is.EqualTo("第 4/10 波"));

        scope.Rebind();
        Assert.That(applied, Is.EqualTo("Wave 7/10"));

        var nullArgsApplied = string.Empty;
        UiReactiveBindingExtensions.BindLocalizedTargetCore(
            scope,
            localization,
            static () => true,
            "ui.play",
            text => nullArgsApplied = text,
            static () => null!);

        Assert.Multiple(() =>
        {
            Assert.That(nullArgsApplied, Is.EqualTo("Play"));
            Assert.Throws<ArgumentNullException>(() => scope.BindLocalizedText(localization, (Label)null!, "ui.play", static () => []));
            Assert.Throws<ArgumentNullException>(() => scope.BindLocalizedText(localization, (Button)null!, "ui.play", static () => []));
            Assert.Throws<ArgumentNullException>(() => scope.BindLocalizedText(localization, (RichTextLabel)null!, "ui.play"));
            Assert.Throws<ArgumentNullException>(() => scope.BindLocalizedText(localization, (RichTextLabel)null!, "ui.play", static () => []));
            Assert.Throws<ArgumentNullException>(() => scope.BindLocalizedTooltip(localization, (Control)null!, "ui.play", static () => []));
        });
    }

    /// <summary>验证 GodotInputPromptFormatter 跨键盘、鼠标、Xbox、PlayStation 与 Nintendo 手柄风格的统一短标签格式化。</summary>
    [Test]
    public void GodotInputPromptFormatter_ShouldFormatAllInputKindsAcrossControllerFamilies()
    {
        var chordCode = new GodotKeyboardBinding(
            Key.S,
            GodotKeyboardBinding.MatchMode.Logical,
            KeyModifierMask.MaskCtrl | KeyModifierMask.MaskShift).ToCode();
        var keyChord = new InputBindingDescriptor(
            InputDeviceKind.KeyboardMouse,
            InputBindingKind.Key,
            chordCode,
            "Ctrl+Shift+S");
        var spaceKey = GodotInputBindingStore.LogicalKey(Key.Space);
        var mouseWheel = GodotInputBindingStore.MouseButton(MouseButton.WheelUp);
        var joyA = CreateJoyButtonBinding(JoyButton.A, "A");
        var joyLb = CreateJoyButtonBinding(JoyButton.LeftShoulder, "LB");
        var joyLt = CreateJoyAxisBinding(JoyAxis.TriggerLeft, 1f, "LT");
        var joyStickLeft = CreateJoyAxisBinding(JoyAxis.LeftX, -1f, "LS Left");

        Assert.Multiple(() =>
        {
            Assert.That(GodotInputPromptFormatter.FormatBinding(spaceKey, compact: true), Is.EqualTo("SPC"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(spaceKey, compact: false), Is.EqualTo("Space"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(keyChord, compact: true), Is.EqualTo("CTRL+SHF+S"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(keyChord, compact: false), Is.EqualTo("Ctrl+Shift+S"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(mouseWheel, compact: true), Is.EqualTo("MW↑"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(mouseWheel, compact: false), Is.EqualTo("Wheel Up"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyA, ControllerGlyphFamily.Xbox, compact: true), Is.EqualTo("A"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyA, ControllerGlyphFamily.PlayStation, compact: true), Is.EqualTo("✕"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyA, ControllerGlyphFamily.PlayStation, compact: false), Is.EqualTo("Cross"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyA, ControllerGlyphFamily.Nintendo, compact: true), Is.EqualTo("B"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyLb, ControllerGlyphFamily.Xbox), Is.EqualTo("LB"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyLb, ControllerGlyphFamily.PlayStation), Is.EqualTo("L1"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyLb, ControllerGlyphFamily.Nintendo), Is.EqualTo("L"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyLt, ControllerGlyphFamily.Xbox), Is.EqualTo("LT"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyLt, ControllerGlyphFamily.PlayStation), Is.EqualTo("L2"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyLt, ControllerGlyphFamily.Nintendo), Is.EqualTo("ZL"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyStickLeft, ControllerGlyphFamily.Xbox), Is.EqualTo("LS ←"));
            Assert.That(GodotInputPromptFormatter.FormatInputEvent(inputEvent: null, unboundText: "--"), Is.EqualTo("--"));
        });
    }

    /// <summary>验证 GodotInputPromptFormatter 桥接 InputBindingStore 与迟滞设备追踪器实现动态设备与手柄家族切换。</summary>
    [Test]
    public void GodotInputPromptFormatter_WithStoreAndHysteresisTracker_ShouldSwitchPromptsDynamically()
    {
        var defaults = new InputBindingSnapshot(
        [
            new InputActionBinding(
                "interact",
                [
                    GodotInputBindingStore.LogicalKey(Key.E),
                    CreateJoyButtonBinding(JoyButton.A, "A"),
                ]),
            new InputActionBinding(
                "dash",
                [
                    GodotInputBindingStore.LogicalKey(Key.Space),
                    CreateJoyAxisBinding(JoyAxis.TriggerLeft, 1f, "LT"),
                ]),
        ]);

        var store = new InputBindingStore(defaults);
        var tracker = new GodotInputDeviceHysteresisTracker();
        var expander = new InputPromptTokenExpander(new InputPromptTokenOptions
        {
            PromptDecorator = static (_, label, ctx) =>
                ctx.DeviceKind == InputDeviceKind.Gamepad ? $"[b]({label})[/b]" : $"[b][{label}][/b]",
        });
        var formatter = new GodotInputPromptFormatter(store, tracker, expander, compact: true);

        tracker.ProcessKeyboardOrMouseButtonInput();
        var kbPrompt = formatter.ExpandPrompt("Press {action:interact} or {action:dash}");

        tracker.ProcessGamepadButtonInput(0, "DualSense Wireless Controller");
        var psPrompt = formatter.ExpandPrompt("Press {action:interact} or {action:dash}");

        tracker.ProcessGamepadButtonInput(0, "Nintendo Switch Pro Controller");
        var nintendoPrompt = formatter.ExpandPrompt("Press {action:interact} or {action:dash}");

        store.TrySetPrimaryBinding("interact", GodotInputBindingStore.LogicalKey(Key.F));
        tracker.ProcessKeyboardOrMouseButtonInput();
        var reboundPrompt = formatter.ExpandPrompt("Press {action:interact} / {action:missing}");

        Assert.Multiple(() =>
        {
            Assert.That(kbPrompt, Is.EqualTo("Press [b][E][/b] or [b][SPC][/b]"));
            Assert.That(psPrompt, Is.EqualTo("Press [b](✕)[/b] or [b](L2)[/b]"));
            Assert.That(nintendoPrompt, Is.EqualTo("Press [b](B)[/b] or [b](ZL)[/b]"));
            Assert.That(reboundPrompt, Is.EqualTo("Press [b][F][/b] / {action:missing}"));
            Assert.Throws<ArgumentNullException>(() => _ = new GodotInputPromptFormatter((IInputBindingStore)null!));
            Assert.Throws<ArgumentException>(() => _ = formatter.FormatAction("   "));
        });
    }

    private static void BindFakeTreeControl(
        GodotLocalizedControlBinder binder,
        FakeTreeControl control,
        Func<string> textProvider)
    {
        binder.BindWithTreeLifecycle(
            control,
            textProvider,
            text => control.Apply(text),
            () => control.IsAlive,
            initiallyInTree: true,
            control.SubscribeTreeExited,
            control.UnsubscribeTreeExited,
            control.SubscribeTreeEntered,
            control.UnsubscribeTreeEntered);
    }

    private static InputBindingDescriptor CreateJoyButtonBinding(JoyButton button, string displayName) =>
        new(
            InputDeviceKind.Gamepad,
            InputBindingKind.GamepadButton,
            string.Create(CultureInfo.InvariantCulture, $"joy-button:{(int)button}"),
            displayName);

    private static InputBindingDescriptor CreateJoyAxisBinding(JoyAxis axis, float direction, string displayName) =>
        new(
            InputDeviceKind.Gamepad,
            InputBindingKind.GamepadAxis,
            string.Create(CultureInfo.InvariantCulture, $"joy-axis:{(int)axis}:{direction}"),
            displayName,
            direction);

    private static GodotLocalizationService CreateLocalizationService()
    {
        var backend = new InMemoryTranslationBackend();
        backend.SetTranslation("en", "ui.play", "Play");
        backend.SetTranslation("zh_CN", "ui.play", "开始游戏");
        backend.SetTranslation("ja", "ui.play", "プレイ");
        backend.SetTranslation("en", "audio.muted", "Muted");
        backend.SetTranslation("zh_CN", "audio.muted", "已静音");
        backend.SetTranslation("en", "audio.unmuted", "Unmuted");
        backend.SetTranslation("zh_CN", "audio.unmuted", "未静音");
        backend.SetTranslation("en", "ui.wave", "Wave {0}");
        backend.SetTranslation("zh_CN", "ui.wave", "第 {0} 波");
        backend.SetTranslation("en", "ui.progress", "Wave {0}/{1}");
        backend.SetTranslation("zh_CN", "ui.progress", "第 {0}/{1} 波");
        return new GodotLocalizationService(new GodotLocalizationOptions { DefaultLocale = "en" }, backend);
    }

    private sealed class FakeTreeControl
    {
        private readonly List<Action> _treeExitedHandlers = [];
        private readonly List<Action> _treeEnteredHandlers = [];

        public string Text
        {
            get;
            private set;
        } = string.Empty;

        public int ApplyCount
        {
            get;
            private set;
        }

        public bool IsAlive
        {
            get;
            set;
        } = true;

        public int TreeExitedHandlerCount => _treeExitedHandlers.Count;

        public int TreeEnteredHandlerCount => _treeEnteredHandlers.Count;

        public void Apply(string text)
        {
            Text = text;
            ApplyCount++;
        }

        public void SubscribeTreeExited(Action handler) => _treeExitedHandlers.Add(handler);

        public void UnsubscribeTreeExited(Action handler) => _treeExitedHandlers.Remove(handler);

        public void SubscribeTreeEntered(Action handler) => _treeEnteredHandlers.Add(handler);

        public void UnsubscribeTreeEntered(Action handler) => _treeEnteredHandlers.Remove(handler);

        public void EmitTreeExited()
        {
            Action[] snapshot = [.. _treeExitedHandlers];
            foreach (var handler in snapshot)
            {
                handler();
            }
        }

        public void EmitTreeEntered()
        {
            Action[] snapshot = [.. _treeEnteredHandlers];
            foreach (var handler in snapshot)
            {
                handler();
            }
        }
    }

    private sealed class InMemoryTranslationBackend : IGodotTranslationBackend
    {
        private readonly Dictionary<(string Locale, string Key), string> _entries = [];
        private string _locale = "en";

        public void SetTranslation(string locale, string key, string value) => _entries[(locale, key)] = value;

        public string GetLocale() => _locale;

        public void SetLocale(string locale) => _locale = locale;

        public string Translate(string key) =>
            _entries.TryGetValue((_locale, key), out var value) ? value : key;

        public string TranslatePlural(string singularKey, string pluralKey, int count) =>
            Translate(count == 1 ? singularKey : pluralKey);
    }
}
