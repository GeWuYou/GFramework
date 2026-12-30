// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.Abstractions.Input;
using GFramework.Gameplay.Common.Input;
using GFramework.Godot.Input;

namespace GFramework.Godot.UI;

#pragma warning disable CS0618 // Maintains v5.x GodotControllerFamily / GodotStickDeadzoneShaper compatibility over unified GodotInputDeviceHysteresisTracker.
/// <summary>
///     <see cref="GodotUiInputBridge" /> 的纯托管状态与策略控制器：
///     统一底层 <see cref="GodotInputDeviceHysteresisTracker" /> 维护带迟滞滤波的活跃设备与手柄布局家族、
///     动态图标键解析、焦点策略判定（<see cref="UiFocusPolicy" />）、摇杆死区参数以及输入缓冲/土狼时间桥接回调。
/// </summary>
public sealed class GodotUiInputBridgeController : IInputDeviceTracker
{
    private GodotInputDeviceHysteresisTracker _deviceTracker;
    private GodotControllerFamily _currentFamily = GodotControllerFamily.KeyboardMouse;

    /// <summary>
    ///     使用可选图标解析器初始化控制器。
    /// </summary>
    /// <param name="glyphResolver">可选的按键图标解析器；留空时创建默认解析器。</param>
    public GodotUiInputBridgeController(GodotInputGlyphResolver? glyphResolver = null)
        : this(glyphResolver, deviceTracker: null)
    {
    }

    /// <summary>
    ///     使用可选图标解析器与统一输入设备迟滞追踪器初始化控制器。
    /// </summary>
    /// <param name="glyphResolver">可选的按键图标解析器；留空时创建默认解析器。</param>
    /// <param name="deviceTracker">可选共享的 <see cref="GodotInputDeviceHysteresisTracker" />；留空时创建默认实例。</param>
    public GodotUiInputBridgeController(
        GodotInputGlyphResolver? glyphResolver,
        GodotInputDeviceHysteresisTracker? deviceTracker)
    {
        GlyphResolver = glyphResolver ?? new GodotInputGlyphResolver();
        _deviceTracker = deviceTracker ?? new GodotInputDeviceHysteresisTracker();
        _deviceTracker.DeviceChanged += OnTrackerDeviceChanged;
        _deviceTracker.ControllerFamilyChanged += OnTrackerControllerFamilyChanged;
    }

    /// <summary>获取底层统一的带迟滞输入设备与热插拔手柄布局追踪器。</summary>
    public GodotInputDeviceHysteresisTracker DeviceTracker => _deviceTracker;

    /// <summary>获取当前活跃的手柄按键提示布局家族（委托自 <see cref="DeviceTracker" />）。</summary>
    public ControllerGlyphFamily ActiveControllerFamily => _deviceTracker.ActiveControllerFamily;

    /// <summary>获取当前活跃的控制器家族（保留 v5.x 兼容；新代码建议优先读取 <see cref="ActiveControllerFamily" /> 与 <see cref="CurrentDevice" />）。</summary>
    public GodotControllerFamily CurrentControllerFamily => _currentFamily;

    /// <inheritdoc />
    public InputDeviceContext CurrentDevice => _deviceTracker.CurrentDevice;

    /// <summary>获取关联的动态按键图标键解析器。</summary>
    public GodotInputGlyphResolver GlyphResolver
    {
        get;
    }

    /// <summary>获取或设置交互控件焦点策略（默认 <see cref="UiFocusPolicy.Always" />）。</summary>
    public UiFocusPolicy FocusPolicy { get; set; } = UiFocusPolicy.Always;

    /// <summary>获取或设置摇杆内圈死区阈值，默认 <c>0.2</c>。</summary>
    public float StickInnerDeadzone { get; set; } = GodotStickDeadzoneShaper.DefaultInnerDeadzone;

    /// <summary>获取或设置摇杆外圈饱和阈值，默认 <c>1.0</c>。</summary>
    public float StickOuterThreshold { get; set; } = GodotStickDeadzoneShaper.DefaultOuterThreshold;

    /// <summary>获取或设置摇杆响应曲线指数，默认 <c>1.0</c>。</summary>
    public float StickResponseExponent { get; set; } = GodotStickDeadzoneShaper.DefaultResponseExponent;

    /// <summary>
    ///     获取或设置输入缓冲记录回调（参数依次为动作名与单调时间戳秒数），
    ///     用于在无需引入额外包依赖的前提下桥接外部输入缓冲队列。
    /// </summary>
    public Action<string, double>? RecordBufferedInput
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置土狼时间（Coyote Timing）或动作窗口准入判定钩子；返回 <see langword="false" /> 时跳过本次动作分发。
    /// </summary>
    public Func<string, bool>? ShouldAllowCoyoteAction
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置动作通过准入检查并分发后的观察回调。
    /// </summary>
    public Action<string, GodotControllerFamily>? OnActionDispatched
    {
        get;
        set;
    }

    /// <summary>当底层 <see cref="DeviceTracker" /> 检测到活跃输入设备切换时触发。</summary>
    public event EventHandler<InputDeviceChangedEventArgs>? DeviceChanged;

    /// <summary>当底层 <see cref="DeviceTracker" /> 检测到活跃手柄键位布局家族变化时触发。</summary>
    public event EventHandler<ControllerGlyphFamilyChangedEventArgs>? ActiveControllerFamilyChanged;

    /// <summary>当活跃控制器家族发生变化时触发（兼容 v5.x）。</summary>
    public event EventHandler<GodotControllerFamilyChangedEventArgs>? ControllerFamilyChanged;

    /// <summary>
    ///     判定给定焦点策略与当前输入设备下是否应启用交互控件焦点（纯托管静态判定辅助）。
    /// </summary>
    /// <param name="policy">配置的 UI 焦点策略。</param>
    /// <param name="deviceKind">当前活跃输入设备类型。</param>
    /// <returns>允许交互控件持有焦点返回 <see langword="true" />。</returns>
    public static bool ShouldEnableInteractiveFocus(UiFocusPolicy policy, InputDeviceKind deviceKind) =>
        policy == UiFocusPolicy.Always || deviceKind == InputDeviceKind.Gamepad;

    /// <summary>
    ///     判定给定焦点策略、当前输入设备与焦点恢复开关下，导航动作是否应触发自动焦点恢复（纯托管静态判定辅助）。
    /// </summary>
    /// <param name="policy">配置的 UI 焦点策略。</param>
    /// <param name="deviceKind">当前活跃输入设备类型。</param>
    /// <param name="enableFocusRecovery">是否开启自动焦点恢复。</param>
    /// <returns>允许触发焦点恢复返回 <see langword="true" />。</returns>
    public static bool ShouldRecoverFocusOnNavigation(
        UiFocusPolicy policy,
        InputDeviceKind deviceKind,
        bool enableFocusRecovery) =>
        enableFocusRecovery && ShouldEnableInteractiveFocus(policy, deviceKind);

    /// <summary>
    ///     记录一次键盘或鼠标输入，经由统一 <see cref="DeviceTracker" /> 切换设备并在控制器家族变化时触发 <see cref="ControllerFamilyChanged" />。
    /// </summary>
    /// <returns>若控制器家族实际发生变化返回 <see langword="true" />。</returns>
    public bool NotifyKeyboardMouseInput()
    {
        var before = _currentFamily;
        _ = _deviceTracker.ProcessKeyboardOrMouseButtonInput();
        _ = UpdateLegacyFamily(GodotControllerFamily.KeyboardMouse, deviceIndex: null, deviceName: string.Empty);
        return _currentFamily != before;
    }

    /// <summary>
    ///     处理鼠标相对位移并应用 <see cref="DeviceTracker" /> 的 <c>MouseMotionDistanceSquared</c> 迟滞阈值。
    /// </summary>
    /// <param name="relativeX">相对水平位移（像素）。</param>
    /// <param name="relativeY">相对垂直位移（像素）。</param>
    /// <returns>位移达到阈值并引起设备或控制器家族切换返回 <see langword="true" />。</returns>
    public bool ProcessMouseMotion(float relativeX, float relativeY)
    {
        var switched = _deviceTracker.ProcessMouseMotion(relativeX, relativeY);
        if (!switched)
        {
            return false;
        }

        _ = UpdateLegacyFamily(GodotControllerFamily.KeyboardMouse, deviceIndex: null, deviceName: string.Empty);
        return true;
    }

    /// <summary>
    ///     记录一次手柄输入，经由统一 <see cref="DeviceTracker" /> 更新设备上下文与手柄布局家族，并在家族变化时触发事件。
    /// </summary>
    /// <param name="deviceIndex">手柄设备索引。</param>
    /// <param name="joyName">手柄展示名称。</param>
    /// <param name="joyGuid">可选手柄 GUID。</param>
    /// <returns>若控制器家族实际发生变化返回 <see langword="true" />。</returns>
    public bool NotifyGamepadInput(int deviceIndex, string? joyName, string? joyGuid = null)
    {
        var before = _currentFamily;
        _ = _deviceTracker.ProcessGamepadButtonInput(deviceIndex, joyName, joyGuid);
        var family = GodotControllerFamilyDetector.DetectFromJoyName(joyName, joyGuid);
        _ = UpdateLegacyFamily(family, deviceIndex, joyName ?? string.Empty);
        return _currentFamily != before;
    }

    /// <summary>
    ///     处理手柄模拟轴输入并应用 <see cref="DeviceTracker" /> 的 <c>GamepadAxisThreshold</c> 迟滞阈值。
    /// </summary>
    /// <param name="deviceIndex">手柄设备索引。</param>
    /// <param name="axisValue">轴原始数值。</param>
    /// <param name="joyName">可选手柄展示名称。</param>
    /// <param name="joyGuid">可选手柄 SDL GUID。</param>
    /// <returns>轴幅度达到阈值并引起设备或家族切换返回 <see langword="true" />。</returns>
    public bool ProcessGamepadAxisMotion(int deviceIndex, float axisValue, string? joyName = null, string? joyGuid = null)
    {
        var changed = _deviceTracker.ProcessGamepadAxisMotion(deviceIndex, axisValue, joyName, joyGuid);
        if (!changed)
        {
            return false;
        }

        var family = ResolveLegacyFamilyFromTracker(joyName, joyGuid);
        _ = UpdateLegacyFamily(family, deviceIndex, _deviceTracker.CurrentDevice.DeviceName);
        return true;
    }

    /// <summary>
    ///     将手柄热插拔事件转发给统一 <see cref="DeviceTracker" /> 并同步兼容控制器家族状态。
    /// </summary>
    /// <param name="device">手柄设备索引。</param>
    /// <param name="connected">连接为 <see langword="true" />，断开为 <see langword="false" />。</param>
    /// <param name="joyName">连接时的手柄展示名称。</param>
    /// <param name="joyGuid">连接时的可选 SDL GUID。</param>
    public void HandleJoyConnectionChanged(long device, bool connected, string? joyName = null, string? joyGuid = null)
    {
        _deviceTracker.HandleJoyConnectionChanged(device, connected, joyName, joyGuid);
        var next = _deviceTracker.CurrentDevice.DeviceKind == InputDeviceKind.Gamepad
            ? ResolveLegacyFamilyFromTracker(joyName: connected ? joyName : _deviceTracker.CurrentDevice.DeviceName, joyGuid: connected ? joyGuid : null)
            : GodotControllerFamily.KeyboardMouse;
        _ = UpdateLegacyFamily(
            next,
            _deviceTracker.CurrentDevice.DeviceIndex,
            _deviceTracker.CurrentDevice.DeviceName);
    }

    /// <summary>
    ///     使用统一 <see cref="DeviceTracker" /> 处理 Godot 原生 <see cref="InputEvent" />（自动应用键鼠位移与摇杆迟滞阈值）。
    /// </summary>
    /// <param name="inputEvent">原生输入事件。</param>
    /// <returns>若触发设备切换或控制器家族更新返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Inspects native Godot InputEvent instances and Input.GetJoyName/GetJoyGuid.")]
    public bool ProcessInputEvent(InputEvent inputEvent)
    {
        ArgumentNullException.ThrowIfNull(inputEvent);
        var before = _currentFamily;
        var changed = _deviceTracker.ProcessInputEvent(inputEvent);
        var device = _deviceTracker.CurrentDevice;
        GodotControllerFamily nextFamily;
        if (device.DeviceKind == InputDeviceKind.Gamepad)
        {
            string? joyName = null;
            string? joyGuid = null;
            if (device.DeviceIndex is { } padIndex)
            {
                joyName = global::Godot.Input.GetJoyName(padIndex);
                joyGuid = global::Godot.Input.GetJoyGuid(padIndex);
            }

            nextFamily = ResolveLegacyFamilyFromTracker(joyName, joyGuid);
        }
        else
        {
            nextFamily = GodotControllerFamily.KeyboardMouse;
        }

        _ = UpdateLegacyFamily(nextFamily, device.DeviceIndex, device.DeviceName);
        return changed || _currentFamily != before;
    }

    /// <summary>
    ///     按当前活跃控制器家族解析指定动作的按键图标键。
    /// </summary>
    /// <param name="actionName">输入动作名称。</param>
    /// <returns>解析得到的图标键。</returns>
    public string ResolveGlyphKey(string actionName) => GlyphResolver.ResolveGlyphKey(actionName, _currentFamily);

    /// <summary>
    ///     使用当前配置的死区与响应曲线参数整形单轴摇杆输入。
    /// </summary>
    /// <param name="rawValue">原始轴值。</param>
    /// <returns>整形后的轴值。</returns>
    public float ShapeAxis(float rawValue) =>
        GodotStickDeadzoneShaper.ShapeAxis(rawValue, StickInnerDeadzone, StickOuterThreshold, StickResponseExponent);

    /// <summary>
    ///     使用当前配置的死区与响应曲线参数整形二维摇杆向量。
    /// </summary>
    /// <param name="rawInput">原始二维摇杆输入。</param>
    /// <returns>整形后的二维摇杆向量。</returns>
    public Vector2 ShapeStick(Vector2 rawInput) =>
        GodotStickDeadzoneShaper.ShapeStick(rawInput, StickInnerDeadzone, StickOuterThreshold, StickResponseExponent);

    /// <summary>
    ///     在当前视口失去焦点时执行确定性焦点恢复：先尝试恢复首选目标（如最近聚焦控件），失败时再尝试回退目标。
    /// </summary>
    /// <param name="hasActiveFocus">视口当前是否已存在有效焦点控件。</param>
    /// <param name="tryFocusPreferred">尝试将焦点恢复到首选控件的回调。</param>
    /// <param name="tryFocusFallback">可选的回退聚焦回调（例如当前页初始焦点控件）。</param>
    /// <returns>成功执行焦点恢复返回 <see langword="true" />；已有焦点或无可用目标时返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tryFocusPreferred" /> 为 <see langword="null" /> 时抛出。</exception>
    public static bool TryRecoverFocus(
        bool hasActiveFocus,
        Func<bool> tryFocusPreferred,
        Func<bool>? tryFocusFallback = null)
    {
        ArgumentNullException.ThrowIfNull(tryFocusPreferred);
        if (hasActiveFocus)
        {
            return false;
        }

        if (tryFocusPreferred())
        {
            return true;
        }

        return tryFocusFallback?.Invoke() ?? false;
    }

    /// <summary>
    ///     处理一次非重复动作按下：先记录到可选的输入缓冲钩子，再经可选的土狼时间/窗口准入钩子判定是否分发动作。
    /// </summary>
    /// <param name="actionName">被按下的动作名称。</param>
    /// <param name="timestampSeconds">事件单调时间戳（秒）。</param>
    /// <returns>动作被允许分发时返回 <see langword="true" />；被土狼/窗口准入钩子拒绝时返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentException"><paramref name="actionName" /> 为空或空白时抛出。</exception>
    public bool NotifyActionPressed(string actionName, double timestampSeconds)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
        var normalized = actionName.Trim();
        RecordBufferedInput?.Invoke(normalized, timestampSeconds);

        if (ShouldAllowCoyoteAction is not null && !ShouldAllowCoyoteAction(normalized))
        {
            return false;
        }

        OnActionDispatched?.Invoke(normalized, _currentFamily);
        return true;
    }

    /// <summary>
    ///     在保持控制器实例及所有已订阅事件处理器不变的前提下，替换底层输入设备迟滞追踪器。
    /// </summary>
    /// <param name="tracker">新的统一输入设备迟滞追踪器。</param>
    /// <exception cref="ArgumentNullException"><paramref name="tracker" /> 为 <see langword="null" /> 时抛出。</exception>
    internal void ReplaceDeviceTracker(GodotInputDeviceHysteresisTracker tracker)
    {
        ArgumentNullException.ThrowIfNull(tracker);
        if (ReferenceEquals(_deviceTracker, tracker))
        {
            return;
        }

        _deviceTracker.DeviceChanged -= OnTrackerDeviceChanged;
        _deviceTracker.ControllerFamilyChanged -= OnTrackerControllerFamilyChanged;
        _deviceTracker = tracker;
        _deviceTracker.DeviceChanged += OnTrackerDeviceChanged;
        _deviceTracker.ControllerFamilyChanged += OnTrackerControllerFamilyChanged;

        if (_deviceTracker.CurrentDevice.DeviceKind != InputDeviceKind.Gamepad)
        {
            _currentFamily = GodotControllerFamily.KeyboardMouse;
        }
    }

    private void OnTrackerDeviceChanged(object? sender, InputDeviceChangedEventArgs e)
    {
        if (e.Device.DeviceKind == InputDeviceKind.Gamepad)
        {
            var mapped = MapGlyphFamilyToLegacy(_deviceTracker.ActiveControllerFamily, e.Device.DeviceName);
            _ = UpdateLegacyFamily(mapped, e.Device.DeviceIndex, e.Device.DeviceName);
        }
        else
        {
            _ = UpdateLegacyFamily(GodotControllerFamily.KeyboardMouse, deviceIndex: null, deviceName: string.Empty);
        }

        DeviceChanged?.Invoke(this, e);
    }

    private void OnTrackerControllerFamilyChanged(object? sender, ControllerGlyphFamilyChangedEventArgs e)
    {
        if (_deviceTracker.CurrentDevice.DeviceKind == InputDeviceKind.Gamepad)
        {
            var mapped = MapGlyphFamilyToLegacy(e.CurrentFamily, e.DeviceName);
            _ = UpdateLegacyFamily(mapped, e.DeviceIndex, e.DeviceName);
        }

        ActiveControllerFamilyChanged?.Invoke(this, e);
    }

    private GodotControllerFamily ResolveLegacyFamilyFromTracker(string? joyName, string? joyGuid)
    {
        if (!string.IsNullOrWhiteSpace(joyName) || !string.IsNullOrWhiteSpace(joyGuid))
        {
            return GodotControllerFamilyDetector.DetectFromJoyName(joyName, joyGuid);
        }

        return MapGlyphFamilyToLegacy(_deviceTracker.ActiveControllerFamily, _deviceTracker.CurrentDevice.DeviceName);
    }

    private static GodotControllerFamily MapGlyphFamilyToLegacy(ControllerGlyphFamily family, string? deviceName)
    {
        if (!string.IsNullOrWhiteSpace(deviceName))
        {
            var detected = GodotControllerFamilyDetector.DetectFromJoyName(deviceName);
            if (detected != GodotControllerFamily.GenericGamepad)
            {
                return detected;
            }
        }

        return family switch
        {
            ControllerGlyphFamily.PlayStation => GodotControllerFamily.PlayStation,
            ControllerGlyphFamily.Nintendo => GodotControllerFamily.Nintendo,
            _ => GodotControllerFamily.Xbox,
        };
    }

    private bool UpdateLegacyFamily(
        GodotControllerFamily nextFamily,
        int? deviceIndex,
        string deviceName)
    {
        var previous = _currentFamily;
        if (previous == nextFamily)
        {
            return false;
        }

        _currentFamily = nextFamily;
        ControllerFamilyChanged?.Invoke(
            this,
            new GodotControllerFamilyChangedEventArgs(previous, nextFamily, deviceIndex, deviceName));
        return true;
    }
}
#pragma warning restore CS0618
