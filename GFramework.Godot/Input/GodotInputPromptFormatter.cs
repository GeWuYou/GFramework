// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;
using GFramework.Gameplay.Common.Input;

namespace GFramework.Godot.Input;

/// <summary>
///     Godot 输入提示符格式化器与令牌展开桥接器：
///     将 Godot <see cref="InputMap" />、<see cref="GodotInputBindingStore" />、<see cref="IInputBindingStore" />
///     及活跃设备/手柄家族追踪器桥接到无头 <see cref="InputPromptTokenExpander" />，并将 <see cref="InputEventKey" />、
///     <see cref="InputEventMouseButton" />、<see cref="InputEventJoypadButton" /> 与 <see cref="InputEventJoypadMotion" />
///     统一格式化为兼容键盘、Xbox、PlayStation 与 Nintendo 风格的短标签。
/// </summary>
public sealed class GodotInputPromptFormatter
{
    private readonly Func<string, IReadOnlyList<InputBindingDescriptor>>? _bindingLookup;
    private readonly bool _useLiveInputMap;
    private readonly IInputDeviceTracker? _deviceTracker;

    /// <summary>
    ///     初始化直接读取 Godot 原生 <see cref="InputMap" /> 的输入提示符格式化器。
    /// </summary>
    /// <param name="deviceTracker">可选活跃输入设备追踪器（支持 <see cref="GodotInputDeviceHysteresisTracker" /> 与 <see cref="GodotInputBindingStore" /> 自动识别手柄家族）。</param>
    /// <param name="expander">可选无头令牌展开器；为空时使用 <see cref="InputPromptTokenExpander.Default" />。</param>
    /// <param name="compact">是否优先输出紧凑键帽与手柄短标签（默认 <see langword="true" />）。</param>
    /// <param name="unboundText">动作未绑定或事件不可识别时返回的回退文本（默认空字符串）。</param>
    public GodotInputPromptFormatter(
        IInputDeviceTracker? deviceTracker = null,
        InputPromptTokenExpander? expander = null,
        bool compact = true,
        string unboundText = "")
    {
        _useLiveInputMap = true;
        _deviceTracker = deviceTracker;
        Expander = expander ?? InputPromptTokenExpander.Default;
        Compact = compact;
        UnboundText = unboundText ?? string.Empty;
    }

    /// <summary>
    ///     初始化桥接 <see cref="GodotInputBindingStore" /> 的输入提示符格式化器，自动复用该存储的活跃设备与手柄布局追踪状态，
    ///     并消除同时实现 <see cref="IInputBindingStore" /> 与 <see cref="IInputDeviceTracker" /> 带来的单参数构造歧义。
    /// </summary>
    /// <param name="bindingStore">Godot 输入绑定存储实例。</param>
    /// <param name="expander">可选无头令牌展开器；为空时使用 <see cref="InputPromptTokenExpander.Default" />。</param>
    /// <param name="compact">是否优先输出紧凑键帽与手柄短标签（默认 <see langword="true" />）。</param>
    /// <param name="unboundText">动作未绑定时返回的回退文本（默认空字符串）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="bindingStore" /> 为 <see langword="null" /> 时抛出。</exception>
    public GodotInputPromptFormatter(
        GodotInputBindingStore bindingStore,
        InputPromptTokenExpander? expander = null,
        bool compact = true,
        string unboundText = "")
        : this((IInputBindingStore)bindingStore, bindingStore, expander, compact, unboundText)
    {
    }

    /// <summary>
    ///     初始化桥接 <see cref="IInputBindingStore" /> 与活跃设备追踪器的输入提示符格式化器（实时反映运行期改键）。
    /// </summary>
    /// <param name="bindingStore">输入绑定存储（如 <see cref="GodotInputBindingStore" /> 或纯内存 <see cref="InputBindingStore" />）。</param>
    /// <param name="deviceTracker">
    ///     可选活跃输入设备追踪器；若未提供且 <paramref name="bindingStore" /> 本身实现 <see cref="IInputDeviceTracker" /> 则自动复用。
    /// </param>
    /// <param name="expander">可选无头令牌展开器；为空时使用 <see cref="InputPromptTokenExpander.Default" />。</param>
    /// <param name="compact">是否优先输出紧凑键帽与手柄短标签（默认 <see langword="true" />）。</param>
    /// <param name="unboundText">动作未绑定时返回的回退文本（默认空字符串）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="bindingStore" /> 为 <see langword="null" /> 时抛出。</exception>
    public GodotInputPromptFormatter(
        IInputBindingStore bindingStore,
        IInputDeviceTracker? deviceTracker = null,
        InputPromptTokenExpander? expander = null,
        bool compact = true,
        string unboundText = "")
        : this(
            CreateStoreLookup(bindingStore),
            deviceTracker ?? bindingStore as IInputDeviceTracker,
            expander,
            compact,
            unboundText)
    {
    }

    /// <summary>使用自定义绑定查询委托初始化可无原生引擎单测的提示符格式化器。</summary>
    /// <param name="bindingLookup">根据动作名返回绑定列表的查询委托。</param>
    /// <param name="deviceTracker">可选活跃输入设备追踪器。</param>
    /// <param name="expander">可选无头令牌展开器。</param>
    /// <param name="compact">是否使用紧凑短标签格式。</param>
    /// <param name="unboundText">未绑定回退文本。</param>
    internal GodotInputPromptFormatter(
        Func<string, IReadOnlyList<InputBindingDescriptor>> bindingLookup,
        IInputDeviceTracker? deviceTracker = null,
        InputPromptTokenExpander? expander = null,
        bool compact = true,
        string unboundText = "")
    {
        _bindingLookup = bindingLookup ?? throw new ArgumentNullException(nameof(bindingLookup));
        _useLiveInputMap = false;
        _deviceTracker = deviceTracker;
        Expander = expander ?? InputPromptTokenExpander.Default;
        Compact = compact;
        UnboundText = unboundText ?? string.Empty;
    }

    /// <summary>获取关联的无头令牌展开器。</summary>
    public InputPromptTokenExpander Expander
    {
        get;
    }

    /// <summary>获取是否默认输出紧凑短标签。</summary>
    public bool Compact
    {
        get;
    }

    /// <summary>获取动作未绑定时使用的默认回退文本。</summary>
    public string UnboundText
    {
        get;
    }

    /// <summary>
    ///     将单个 Godot 原生输入事件（<see cref="InputEventKey" />、<see cref="InputEventMouseButton" />、
    ///     <see cref="InputEventJoypadButton" /> 或 <see cref="InputEventJoypadMotion" />）格式化为统一短标签。
    /// </summary>
    /// <param name="inputEvent">待格式化的原生输入事件。</param>
    /// <param name="family">目标手柄布局家族（Xbox / PlayStation / Nintendo）。</param>
    /// <param name="compact">为 <see langword="true" /> 时使用紧凑键帽与手柄符号短标签。</param>
    /// <param name="unboundText">事件为空或不受支持时返回的回退文本。</param>
    /// <returns>统一格式化的可读短标签。</returns>
    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot InputEvent subtypes and OS keycode helpers.")]
    public static string FormatInputEvent(
        InputEvent? inputEvent,
        ControllerGlyphFamily family = ControllerGlyphFamily.Xbox,
        bool compact = true,
        string unboundText = "")
    {
        return inputEvent switch
        {
            InputEventKey keyEvent => FormatKeyEvent(keyEvent, compact, unboundText),
            InputEventMouseButton mouseEvent => compact
                ? GodotKeyFormatting.FormatMouseButtonCompact(mouseEvent.ButtonIndex, unboundText)
                : GodotKeyFormatting.FormatMouseButton(mouseEvent.ButtonIndex, unboundText),
            InputEventJoypadButton joyButtonEvent =>
                GodotGamepadGlyphFormatting.FormatJoyButton(joyButtonEvent.ButtonIndex, family, compact, unboundText),
            InputEventJoypadMotion joyMotionEvent =>
                GodotGamepadGlyphFormatting.FormatJoyAxis(joyMotionEvent.Axis, joyMotionEvent.AxisValue, family),
            _ => unboundText,
        };
    }

    /// <summary>
    ///     将框架输入绑定描述（键盘、鼠标按键、手柄按键或手柄轴）格式化为统一短标签，
    ///     兼容键盘（含跨平台 <see cref="KeyModifierMask.MaskCmdOrCtrl" />）及 Xbox/PlayStation/Nintendo 手柄风格。
    /// </summary>
    /// <param name="binding">框架输入绑定描述。</param>
    /// <param name="family">目标手柄布局家族。</param>
    /// <param name="compact">是否使用紧凑键帽与手柄符号短标签。</param>
    /// <param name="unboundText">未绑定时返回的回退文本。</param>
    /// <returns>格式化后的统一短标签。</returns>
    public static string FormatBinding(
        InputBindingDescriptor? binding,
        ControllerGlyphFamily family = ControllerGlyphFamily.Xbox,
        bool compact = true,
        string unboundText = "")
    {
        return FormatBinding(binding, family, compact, unboundText, OperatingSystem.IsMacOS());
    }

    /// <summary>
    ///     使用显式平台标记格式化绑定描述（供无平台依赖的单元测试覆盖 macOS 与非 macOS 下的
    ///     <see cref="KeyModifierMask.MaskCmdOrCtrl" /> 分支）。
    /// </summary>
    /// <param name="binding">框架输入绑定描述。</param>
    /// <param name="family">目标手柄布局家族。</param>
    /// <param name="compact">是否使用紧凑键帽与手柄符号短标签。</param>
    /// <param name="unboundText">未绑定回退文本。</param>
    /// <param name="isMacOs">是否按 macOS 平台将 <see cref="KeyModifierMask.MaskCmdOrCtrl" /> 解析为 <see cref="KeyModifierMask.MaskMeta" />。</param>
    /// <returns>格式化后的统一短标签。</returns>
    internal static string FormatBinding(
        InputBindingDescriptor? binding,
        ControllerGlyphFamily family,
        bool compact,
        string unboundText,
        bool isMacOs)
    {
        if (binding is { BindingKind: InputBindingKind.Key })
        {
            return FormatKeyboardDescriptor(binding, compact, unboundText, isMacOs);
        }

        return GodotGamepadGlyphFormatting.FormatBinding(binding, family, compact, unboundText);
    }

    /// <summary>
    ///     将平台中立修饰键 <see cref="KeyModifierMask.MaskCmdOrCtrl" /> 解析为目标平台具体修饰键
    ///     （macOS 为 <see cref="KeyModifierMask.MaskMeta" />，其余平台为 <see cref="KeyModifierMask.MaskCtrl" />）。
    /// </summary>
    /// <param name="modifiers">原始修饰键掩码。</param>
    /// <param name="isMacOs">目标平台是否为 macOS。</param>
    /// <returns>展开后的修饰键掩码。</returns>
    internal static KeyModifierMask ResolvePlatformModifiers(KeyModifierMask modifiers, bool isMacOs)
    {
        if (!modifiers.HasFlag(KeyModifierMask.MaskCmdOrCtrl))
        {
            return modifiers;
        }

        var resolved = modifiers & ~KeyModifierMask.MaskCmdOrCtrl;
        return resolved | (isMacOs ? KeyModifierMask.MaskMeta : KeyModifierMask.MaskCtrl);
    }

    /// <summary>
    ///     按目标输入设备与手柄布局家族解析指定动作的统一短标签（优先匹配同设备族绑定，未命中时回退至首个有效绑定）。
    /// </summary>
    /// <param name="actionName">动作名称。</param>
    /// <param name="deviceKind">可选目标设备族；为 <see langword="null" /> 时读取关联设备追踪器或默认键鼠。</param>
    /// <param name="family">可选手柄布局家族；为 <see langword="null" /> 时自动从设备追踪器推导或默认 Xbox。</param>
    /// <returns>动作对应的短标签；不存在有效绑定时返回 <see cref="UnboundText" />。</returns>
    /// <exception cref="ArgumentException"><paramref name="actionName" /> 为空或空白时抛出。</exception>
    public string FormatAction(
        string actionName,
        InputDeviceKind? deviceKind = null,
        ControllerGlyphFamily? family = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
        var effectiveContext = ResolveDeviceContext(deviceKind);
        var effectiveFamily = family ?? ResolveControllerFamily(effectiveContext, hasExplicitContext: false);
        return FormatActionCore(actionName, effectiveContext.DeviceKind, effectiveFamily);
    }

    /// <summary>
    ///     展开本地化文案模板中的所有输入提示符占位符（默认 <c>{action:&lt;name&gt;}</c>）为目标设备与手柄风格的短标签。
    /// </summary>
    /// <param name="template">待展开的本地化模板文案。</param>
    /// <param name="deviceKind">可选目标设备族；为空时自动读取关联设备追踪器。</param>
    /// <param name="family">可选手柄布局家族；为空时自动从设备追踪器推导。</param>
    /// <returns>展开后的展示文本。</returns>
    public string ExpandPrompt(
        string? template,
        InputDeviceKind? deviceKind = null,
        ControllerGlyphFamily? family = null)
    {
        var context = ResolveDeviceContext(deviceKind);
        var effectiveFamily = family ?? ResolveControllerFamily(context, hasExplicitContext: false);
        return ExpandPromptCore(template, context, effectiveFamily);
    }

    /// <summary>
    ///     使用显式 <see cref="InputDeviceContext" /> 与手柄布局家族展开本地化文案模板中的输入提示符占位符；
    ///     当显式上下文包含可识别的手柄名称且未显式指定 <paramref name="family" /> 时优先依据该上下文推断手柄布局家族。
    /// </summary>
    /// <param name="template">待展开的本地化模板文案。</param>
    /// <param name="deviceContext">目标设备上下文；为 <see langword="null" /> 时自动读取关联设备追踪器。</param>
    /// <param name="family">可选手柄布局家族；为空时优先依据显式设备上下文推断，再回退到关联设备追踪器。</param>
    /// <returns>展开后的展示文本。</returns>
    public string ExpandPrompt(
        string? template,
        InputDeviceContext? deviceContext,
        ControllerGlyphFamily? family = null)
    {
        var hasExplicitContext = deviceContext is not null;
        var effectiveContext = deviceContext ?? ResolveDeviceContext(deviceKind: null);
        var effectiveFamily = family ?? ResolveControllerFamily(effectiveContext, hasExplicitContext);
        return ExpandPromptCore(template, effectiveContext, effectiveFamily);
    }

    private string ExpandPromptCore(string? template, InputDeviceContext context, ControllerGlyphFamily family)
    {
        return Expander.Expand(
            template,
            context,
            (actionName, ctx) => FormatActionCore(actionName, ctx.DeviceKind, family));
    }

    private string FormatActionCore(string actionName, InputDeviceKind deviceKind, ControllerGlyphFamily family)
    {
        var preferred = deviceKind == InputDeviceKind.Unknown ? InputDeviceKind.KeyboardMouse : deviceKind;
        if (_useLiveInputMap)
        {
            return FormatFromLiveInputMap(actionName, preferred, family);
        }

        var bindings = _bindingLookup!(actionName);
        var selected = SelectBestBinding(bindings, preferred);
        return selected is null ? UnboundText : FormatBinding(selected, family, Compact, UnboundText);
    }

    private InputDeviceContext ResolveDeviceContext(InputDeviceKind? deviceKind)
    {
        if (deviceKind.HasValue)
        {
            var tracked = _deviceTracker?.CurrentDevice;
            if (tracked is not null && tracked.DeviceKind == deviceKind.Value)
            {
                return tracked;
            }

            return new InputDeviceContext(deviceKind.Value);
        }

        return _deviceTracker?.CurrentDevice ?? new InputDeviceContext(InputDeviceKind.KeyboardMouse);
    }

    private ControllerGlyphFamily ResolveControllerFamily(InputDeviceContext context, bool hasExplicitContext)
    {
        if (hasExplicitContext && HasRecognizableControllerName(context.DeviceName))
        {
            return GamepadStickMath.DetectControllerFamily(context.DeviceName);
        }

        if (_deviceTracker is GodotInputDeviceHysteresisTracker hysteresisTracker)
        {
            return hysteresisTracker.ActiveControllerFamily;
        }

        if (_deviceTracker is GodotInputBindingStore godotStore)
        {
            return godotStore.ActiveControllerFamily;
        }

        if (!string.IsNullOrWhiteSpace(context.DeviceName))
        {
            return GamepadStickMath.DetectControllerFamily(context.DeviceName);
        }

        return ControllerGlyphFamily.Xbox;
    }

    private static bool HasRecognizableControllerName(string? deviceName)
    {
        if (string.IsNullOrWhiteSpace(deviceName))
        {
            return false;
        }

        return !string.Equals(deviceName.Trim(), "gamepad", StringComparison.OrdinalIgnoreCase);
    }

    private static string FormatKeyboardDescriptor(
        InputBindingDescriptor binding,
        bool compact,
        string unboundText,
        bool isMacOs)
    {
        try
        {
            var parsed = GodotKeyboardBinding.Parse(binding.Code);
            var modifiers = ResolvePlatformModifiers(parsed.Modifiers, isMacOs);
            if (compact)
            {
                return GodotKeyFormatting.FormatKeyComboCompact(
                    parsed.Code,
                    modifiers,
                    unboundText,
                    static k => k.ToString());
            }

            return GodotKeyFormatting.FormatKeyCombo(
                parsed.Code,
                modifiers,
                unboundText,
                static k => k.ToString());
        }
        catch (ArgumentException)
        {
            return string.IsNullOrWhiteSpace(binding.DisplayName) ? binding.Code : binding.DisplayName;
        }
    }

    private static Func<string, IReadOnlyList<InputBindingDescriptor>> CreateStoreLookup(IInputBindingStore bindingStore)
    {
        ArgumentNullException.ThrowIfNull(bindingStore);
        return actionName => bindingStore.GetBindings(actionName).Bindings;
    }

    private static InputBindingDescriptor? SelectBestBinding(
        IReadOnlyList<InputBindingDescriptor> bindings,
        InputDeviceKind preferredDevice)
    {
        InputBindingDescriptor? fallback = null;
        for (var i = 0; i < bindings.Count; i++)
        {
            var candidate = bindings[i];
            if (candidate.BindingKind == InputBindingKind.Unbound)
            {
                continue;
            }

            if (candidate.DeviceKind == preferredDevice)
            {
                return candidate;
            }

            fallback ??= candidate;
        }

        return fallback;
    }

    [ExcludeFromCodeCoverage(Justification = "Queries live Godot InputMap singleton and native InputEvent instances.")]
    private string FormatFromLiveInputMap(string actionName, InputDeviceKind preferredDevice, ControllerGlyphFamily family)
    {
        if (!InputMap.HasAction(actionName))
        {
            return UnboundText;
        }

        var events = InputMap.ActionGetEvents(actionName);
        InputEvent? fallback = null;
        for (var i = 0; i < events.Count; i++)
        {
            var ev = events[i];
            var evDevice = ClassifyEventDevice(ev);
            if (evDevice == InputDeviceKind.Unknown)
            {
                continue;
            }

            if (evDevice == preferredDevice)
            {
                return FormatInputEvent(ev, family, Compact, UnboundText);
            }

            fallback ??= ev;
        }

        return fallback is null ? UnboundText : FormatInputEvent(fallback, family, Compact, UnboundText);
    }

    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot InputEventKey native properties.")]
    private static string FormatKeyEvent(InputEventKey keyEvent, bool compact, string unboundText)
    {
        if (!GodotKeyboardBinding.TryRead(keyEvent, out var keyboardBinding))
        {
            return unboundText;
        }

        var modifiers = ResolvePlatformModifiers(keyboardBinding.Modifiers, OperatingSystem.IsMacOS());
        return compact
            ? GodotKeyFormatting.FormatKeyComboCompact(keyboardBinding.Code, modifiers, unboundText)
            : GodotKeyFormatting.FormatKeyCombo(keyboardBinding.Code, modifiers, unboundText);
    }

    [ExcludeFromCodeCoverage(Justification = "Classifies live Godot InputEvent subtypes.")]
    private static InputDeviceKind ClassifyEventDevice(InputEvent? inputEvent) => inputEvent switch
    {
        InputEventKey or InputEventMouseButton => InputDeviceKind.KeyboardMouse,
        InputEventJoypadButton or InputEventJoypadMotion => InputDeviceKind.Gamepad,
        _ => InputDeviceKind.Unknown,
    };
}
