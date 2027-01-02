// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;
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
///     <see cref="GodotLocalizedControlBinder" /> 弱引用追踪、离树挂起、销毁立即解绑、初始异常回滚、重入树幂等恢复订阅与
///     <see cref="Func{TResult}" /> 动态重载、<see cref="UiReactiveBindingExtensions" /> 动态格式化参数与
///     <see cref="RichTextLabel" /> 契约，以及 <see cref="GodotInputPromptFormatter" /> 跨平台修饰键与跨设备短标签格式化。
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

    /// <summary>验证因 QueueFree 离树（IsQueuedForDeletion 为真）时立即彻底解绑清理不滞留，同时普通移出树仍挂起可重入恢复。</summary>
    [Test]
    public void GodotLocalizedControlBinder_TreeExitedWhenQueuedForDeletion_ShouldUnbindImmediately()
    {
        var localization = CreateLocalizationService();
        using var binder = new GodotLocalizedControlBinder(localization);
        var freedControl = new FakeTreeControl();
        var retainedControl = new FakeTreeControl();
        BindFakeTreeControl(binder, freedControl, static () => "ui.play");
        BindFakeTreeControl(binder, retainedControl, static () => "audio.muted");

        freedControl.IsQueuedForDeletion = true;
        freedControl.EmitTreeExited();
        retainedControl.EmitTreeExited();
        localization.SetLocale("zh_CN");

        Assert.Multiple(() =>
        {
            Assert.That(binder.BindingCount, Is.EqualTo(1));
            Assert.That(binder.ActiveBindingCount, Is.Zero);
            Assert.That(binder.IsLocaleSubscribed, Is.False);
            Assert.That(freedControl.TreeExitedHandlerCount, Is.Zero);
            Assert.That(freedControl.TreeEnteredHandlerCount, Is.Zero);
            Assert.That(retainedControl.TreeEnteredHandlerCount, Is.EqualTo(1));
        });

        freedControl.EmitTreeEntered();
        retainedControl.EmitTreeEntered();

        Assert.Multiple(() =>
        {
            Assert.That(binder.BindingCount, Is.EqualTo(1));
            Assert.That(binder.ActiveBindingCount, Is.EqualTo(1));
            Assert.That(binder.IsLocaleSubscribed, Is.True);
            Assert.That(freedControl.Text, Is.EqualTo("Play"));
            Assert.That(retainedControl.Text, Is.EqualTo("已静音"));
        });
    }

    /// <summary>验证离树后才被 QueueFree 或被外部丢弃的控件不会被强引用滞留，且 BindingCount 会即时裁剪计数。</summary>
    [Test]
    public void GodotLocalizedControlBinder_OffTreeFreedOrCollected_ShouldPruneAndNotPin()
    {
        var localization = CreateLocalizationService();
        using var binder = new GodotLocalizedControlBinder(localization);

        var offTreeQueued = new FakeTreeControl();
        BindFakeTreeControl(binder, offTreeQueued, static () => "ui.play");
        offTreeQueued.EmitTreeExited();
        offTreeQueued.IsQueuedForDeletion = true;

        Assert.Multiple(() =>
        {
            Assert.That(binder.BindingCount, Is.Zero);
            Assert.That(binder.ActiveBindingCount, Is.Zero);
            Assert.That(offTreeQueued.TreeExitedHandlerCount, Is.Zero);
            Assert.That(offTreeQueued.TreeEnteredHandlerCount, Is.Zero);
        });

        var weakRef = BindAndDetachEphemeralControl(binder);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.Multiple(() =>
        {
            Assert.That(weakRef.TryGetTarget(out _), Is.False);
            Assert.That(binder.BindingCount, Is.Zero);
            Assert.That(binder.IsLocaleSubscribed, Is.False);
        });
    }

    /// <summary>验证初始文本解析或应用抛异常时完整回滚绑定与生命周期订阅，且初始应用期间同步触发离树不会丢状态。</summary>
    [Test]
    public void GodotLocalizedControlBinder_InitialApplyThrowOrSyncExit_ShouldRollbackOrTrackCleanly()
    {
        var localization = CreateLocalizationService();
        using var binder = new GodotLocalizedControlBinder(localization);

        var providerFailControl = new FakeTreeControl();
        Assert.Throws<InvalidOperationException>(() =>
            BindFakeTreeControl(binder, providerFailControl, static () => throw new InvalidOperationException("provider boom")));

        var applyFailControl = new FakeTreeControl();
        Assert.Throws<InvalidOperationException>(() =>
            binder.BindWithTreeLifecycle(
                applyFailControl,
                static () => "ui.play",
                static (_, _) => throw new InvalidOperationException("apply boom"),
                IsFakeControlAlive,
                initiallyInTree: true,
                SubscribeFakeTreeExited,
                UnsubscribeFakeTreeExited,
                SubscribeFakeTreeEntered,
                UnsubscribeFakeTreeEntered));

        var syncExitControl = new FakeTreeControl();
        binder.BindWithTreeLifecycle(
            syncExitControl,
            static () => "ui.play",
            static (target, text) =>
            {
                var ctrl = (FakeTreeControl)target;
                ctrl.Apply(text);
                ctrl.EmitTreeExited();
            },
            IsFakeControlAlive,
            initiallyInTree: true,
            SubscribeFakeTreeExited,
            UnsubscribeFakeTreeExited,
            SubscribeFakeTreeEntered,
            UnsubscribeFakeTreeEntered);

        Assert.Multiple(() =>
        {
            Assert.That(providerFailControl.TreeExitedHandlerCount, Is.Zero);
            Assert.That(providerFailControl.TreeEnteredHandlerCount, Is.Zero);
            Assert.That(applyFailControl.TreeExitedHandlerCount, Is.Zero);
            Assert.That(applyFailControl.TreeEnteredHandlerCount, Is.Zero);
            Assert.That(binder.BindingCount, Is.EqualTo(1));
            Assert.That(binder.ActiveBindingCount, Is.Zero);
            Assert.That(binder.IsLocaleSubscribed, Is.False);
            Assert.That(syncExitControl.Text, Is.EqualTo("Play"));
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

    /// <summary>验证 GodotInputPromptFormatter 跨键盘、鼠标、跨平台 MaskCmdOrCtrl 及三大家族手柄的短标签格式化。</summary>
    [Test]
    public void GodotInputPromptFormatter_ShouldFormatAllInputKindsAndPlatformCmdOrCtrlModifiers()
    {
        var chordCode = new GodotKeyboardBinding(
            Key.S,
            GodotKeyboardBinding.MatchMode.Logical,
            KeyModifierMask.MaskCtrl | KeyModifierMask.MaskShift).ToCode();
        var cmdOrCtrlCode = new GodotKeyboardBinding(
            Key.S,
            GodotKeyboardBinding.MatchMode.Logical,
            KeyModifierMask.MaskCmdOrCtrl | KeyModifierMask.MaskShift).ToCode();
        var keyChord = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, chordCode, "Ctrl+Shift+S");
        var cmdOrCtrl = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, cmdOrCtrlCode, "CmdOrCtrl+Shift+S");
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
            Assert.That(GodotInputPromptFormatter.FormatBinding(cmdOrCtrl, ControllerGlyphFamily.Xbox, compact: true, unboundText: string.Empty, isMacOs: false), Is.EqualTo("CTRL+SHF+S"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(cmdOrCtrl, ControllerGlyphFamily.Xbox, compact: false, unboundText: string.Empty, isMacOs: false), Is.EqualTo("Ctrl+Shift+S"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(cmdOrCtrl, ControllerGlyphFamily.Xbox, compact: true, unboundText: string.Empty, isMacOs: true), Is.EqualTo("SHF+META+S"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(cmdOrCtrl, ControllerGlyphFamily.Xbox, compact: false, unboundText: string.Empty, isMacOs: true), Is.EqualTo("Shift+Meta+S"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(mouseWheel, compact: true), Is.EqualTo("MW↑"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(mouseWheel, compact: false), Is.EqualTo("Wheel Up"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyA, ControllerGlyphFamily.Xbox, compact: true), Is.EqualTo("A"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyA, ControllerGlyphFamily.PlayStation, compact: true), Is.EqualTo("✕"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyA, ControllerGlyphFamily.PlayStation, compact: false), Is.EqualTo("Cross"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyA, ControllerGlyphFamily.Nintendo, compact: true), Is.EqualTo("B"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyLb, ControllerGlyphFamily.PlayStation), Is.EqualTo("L1"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyLt, ControllerGlyphFamily.Nintendo), Is.EqualTo("ZL"));
            Assert.That(GodotInputPromptFormatter.FormatBinding(joyStickLeft, ControllerGlyphFamily.Xbox), Is.EqualTo("LS ←"));
            Assert.That(GodotInputPromptFormatter.FormatInputEvent(inputEvent: null, unboundText: "--"), Is.EqualTo("--"));
        });
    }

    /// <summary>验证 GodotInputPromptFormatter 显式上下文优先于追踪器、支持单参 GodotInputBindingStore 构造且响应动态改键。</summary>
    [Test]
    public void GodotInputPromptFormatter_WithStoreTrackerAndExplicitContext_ShouldResolvePriorityAndOverloadUnambiguously()
    {
        var defaults = CreateSamplePromptSnapshot();
        var store = new InputBindingStore(defaults);
        var tracker = new GodotInputDeviceHysteresisTracker();
        var expander = new InputPromptTokenExpander(new InputPromptTokenOptions
        {
            PromptDecorator = static (_, label, ctx) =>
                ctx.DeviceKind == InputDeviceKind.Gamepad ? $"[b]({label})[/b]" : $"[b][{label}][/b]",
        });
        var formatter = new GodotInputPromptFormatter(store, tracker, expander, compact: true);

        tracker.ProcessGamepadButtonInput(0, "DualSense Wireless Controller");
        var psFromTracker = formatter.ExpandPrompt("Press {action:interact} or {action:dash}");
        var nintendoOverride = formatter.ExpandPrompt(
            "Press {action:interact} or {action:dash}",
            new InputDeviceContext(InputDeviceKind.Gamepad, deviceIndex: 1, deviceName: "Nintendo Switch Pro Controller"));
        var xboxOverride = formatter.ExpandPrompt(
            "Press {action:interact} or {action:dash}",
            new InputDeviceContext(InputDeviceKind.Gamepad, deviceIndex: 2, deviceName: "Xbox Wireless Controller"));
        var unnamedFallsBackToTracker = formatter.ExpandPrompt(
            "Press {action:interact}",
            new InputDeviceContext(InputDeviceKind.Gamepad));

        var godotStore = new GodotInputBindingStore(new FakeInputMapBackend(defaults));
        var godotStorePrompt = new GodotInputPromptFormatter(godotStore).ExpandPrompt("Use {action:interact}");

        store.TrySetPrimaryBinding("interact", GodotInputBindingStore.LogicalKey(Key.F));
        tracker.ProcessKeyboardOrMouseButtonInput();
        var reboundPrompt = formatter.ExpandPrompt("Press {action:interact} / {action:missing}");

        Assert.Multiple(() =>
        {
            Assert.That(psFromTracker, Is.EqualTo("Press [b](✕)[/b] or [b](L2)[/b]"));
            Assert.That(nintendoOverride, Is.EqualTo("Press [b](B)[/b] or [b](ZL)[/b]"));
            Assert.That(xboxOverride, Is.EqualTo("Press [b](A)[/b] or [b](LT)[/b]"));
            Assert.That(unnamedFallsBackToTracker, Is.EqualTo("Press [b](✕)[/b]"));
            Assert.That(godotStorePrompt, Is.EqualTo("Use E"));
            Assert.That(reboundPrompt, Is.EqualTo("Press [b][F][/b] / {action:missing}"));
            Assert.Throws<ArgumentNullException>(() => _ = new GodotInputPromptFormatter((GodotInputBindingStore)null!));
            Assert.Throws<ArgumentNullException>(() => _ = new GodotInputPromptFormatter((IInputBindingStore)null!));
            Assert.Throws<ArgumentException>(() => _ = formatter.FormatAction("   "));
        });
    }

    private static InputBindingSnapshot CreateSamplePromptSnapshot() =>
        new(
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

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<FakeTreeControl> BindAndDetachEphemeralControl(GodotLocalizedControlBinder binder)
    {
        var control = new FakeTreeControl();
        BindFakeTreeControl(binder, control, static () => "ui.play");
        control.EmitTreeExited();
        return new WeakReference<FakeTreeControl>(control);
    }

    private static void BindFakeTreeControl(
        GodotLocalizedControlBinder binder,
        FakeTreeControl control,
        Func<string> textProvider)
    {
        binder.BindWithTreeLifecycle(
            control,
            textProvider,
            ApplyFakeControlText,
            IsFakeControlAlive,
            initiallyInTree: true,
            SubscribeFakeTreeExited,
            UnsubscribeFakeTreeExited,
            SubscribeFakeTreeEntered,
            UnsubscribeFakeTreeEntered);
    }

    private static void ApplyFakeControlText(object target, string text) => ((FakeTreeControl)target).Apply(text);

    private static bool IsFakeControlAlive(object target)
    {
        var control = (FakeTreeControl)target;
        return control.IsAlive && !control.IsQueuedForDeletion;
    }

    private static void SubscribeFakeTreeExited(object target, Action handler) =>
        ((FakeTreeControl)target).SubscribeTreeExited(handler);

    private static void UnsubscribeFakeTreeExited(object target, Action handler) =>
        ((FakeTreeControl)target).UnsubscribeTreeExited(handler);

    private static void SubscribeFakeTreeEntered(object target, Action handler) =>
        ((FakeTreeControl)target).SubscribeTreeEntered(handler);

    private static void UnsubscribeFakeTreeEntered(object target, Action handler) =>
        ((FakeTreeControl)target).UnsubscribeTreeEntered(handler);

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

        public bool IsQueuedForDeletion
        {
            get;
            set;
        }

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

    private sealed class FakeInputMapBackend : IGodotInputMapBackend
    {
        private readonly Dictionary<string, IReadOnlyList<InputBindingDescriptor>> _bindings = new(StringComparer.Ordinal);

        public FakeInputMapBackend(InputBindingSnapshot snapshot)
        {
            foreach (var action in snapshot.Actions)
            {
                _bindings[action.ActionName] = action.Bindings;
            }
        }

        public IReadOnlyList<string> GetActionNames() => [.. _bindings.Keys];

        public IReadOnlyList<InputBindingDescriptor> GetBindings(string actionName) =>
            _bindings.TryGetValue(actionName, out var list) ? list : [];

        public void SetBindings(string actionName, IReadOnlyList<InputBindingDescriptor> bindings) =>
            _bindings[actionName] = bindings;

        public void ResetAction(string actionName)
        {
        }

        public void ResetAll()
        {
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
